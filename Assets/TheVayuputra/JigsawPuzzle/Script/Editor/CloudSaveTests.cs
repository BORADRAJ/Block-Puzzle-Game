// End-to-end tests of cloud saving against the local Firebase emulator (auth + Firestore with the real security rules).
// Several simulated devices share one account. Your own save is set aside before and put back after the run.
//   1. cd CloudSave && firebase emulators:start --project demo-puzzle --only auth,firestore
//   2. Tools/Jigsaw/Cloud Save/Run Emulator Tests (not in Play mode)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using JigsawPuzzleGame;
using JigsawPuzzleGame.Cloud;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

internal static class CloudSaveTests
{
    private const string P = "JigsawPuzzleGame_";
    private static readonly string[] IntKeys =
    {
        P + "CurrentLevel", P + "CompletedLevel", P + "Coins", P + "HintCount", P + "MusicOn", P + "SfxOn", P + "VibrationOn",
        P + "DailyReward_LastClaimDay", P + "DailyReward_Streak", P + "Events_AdCoinsDay", P + "Events_AdCoinsCount",
        P + "Events_FreeSpinDay", P + "Playtime_Day", P + "Playtime_Claimed", P + "Piggy_Levels", P + "Piggy_Claimed",
    };
    private static readonly string[] StringKeys = { P + "Events_FreeCoinsAt", P + "Cloud_State", "BP_Language" };
    private static readonly string[] FloatKeys = { P + "Playtime_Seconds" };
    private const string SessionKey = P + "Cloud_Session";

    private sealed class Device
    {
        public string name;
        public readonly Dictionary<string, object> prefs = new Dictionary<string, object>();
        public string session = string.Empty;
        public string folder;
    }

    private static Device active;
    private static string root;
    private static StringBuilder report;
    private static int passed, failed;

    public const string ReportKey = "BP_CloudTestReport";

    [MenuItem("Tools/Jigsaw/Cloud Save/Run Emulator Tests")]
    public static async void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[CloudSaveTests] Stop Play mode first.");
            return;
        }
        SessionState.SetString(ReportKey, "running");
        report = new StringBuilder();
        passed = failed = 0;
        root = Path.Combine(Path.GetTempPath(), "cloudsave_" + Guid.NewGuid().ToString("N"));
        Device own = new Device { name = "own", folder = string.Empty };
        string oldHost = EditorPrefs.GetString(CloudConfig.EmulatorPref, string.Empty);
        string oldUser = EditorPrefs.GetString(GoogleSignInBridge.TestUserPref, string.Empty);
        active = own;
        Store(own);
        // A second copy on disk, in case the editor is closed during the run.
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "own_save.json"), CloudJson.Write(Plain(own.prefs)));
        EditorPrefs.SetString(CloudConfig.EmulatorPref, "127.0.0.1");
        try
        {
            await All();
        }
        catch (Exception e)
        {
            failed++;
            report.AppendLine("EXCEPTION " + e);
        }
        finally
        {
            CloudHttp.OfflineForTesting = false;
            CloudHttp.LoseAnswersForTesting = 0;
            EditorPrefs.SetString(CloudConfig.EmulatorPref, oldHost);
            EditorPrefs.SetString(GoogleSignInBridge.TestUserPref, oldUser);
            Use(own, false);
            PlayerPrefs.Save();
        }
        report.Insert(0, passed + " passed, " + failed + " failed\n");
        SessionState.SetString(ReportKey, report.ToString());
        Debug.Log("[CloudSaveTests] " + report);
    }

    // ------------------------------------------------------------------ tests

    private static async Task All()
    {
        await Wipe();

        Head("1 New guest signs in");
        Device a = New("A");
        Set(6, 2000, 5);
        LocalSaveManager.RecordGrant("level:5", 20, 0);
        Check("guest is not signed in", !AuthenticationManager.IsSignedIn);
        string uidOne;
        SignInAs("one");
        Check("Save Progress confirms", await DataSynchronizationManager.SaveProgress() == SyncStatus.Saved);
        uidOne = AuthenticationManager.Uid;
        Check("UID is not the e-mail or name", uidOne.Length > 10 && !uidOne.Contains("@"));
        Dictionary<string, object> doc = await Cloud(uidOne);
        Check("cloud has 6 / 2000 / 5", CloudIs(doc, 6, 2000, 5), Show(doc));
        Check("local unchanged 6 / 2000 / 5", Is(6, 2000, 5), Show());
        Check("server stamps and revision", Meta(doc, "revision") == 1 && Text(doc).Contains("updatedAt") && Text(doc).Contains("createdAt"));
        Check("first player gets Player ID #1", DataSynchronizationManager.PlayerId == 1 && ProfileId(doc) == 1 && await NumberOwner(1) == uidOne,
            DataSynchronizationManager.PlayerId + " / " + ProfileId(doc));

        Head("2 Reinstall");
        Device a2 = New("A reinstalled");
        Check("starts fresh", Is(1, EconomySettings.GetStartingCoinBalance(), 3), Show());
        SignInAs("one");
        Check("Sync Data confirms", await DataSynchronizationManager.SyncData() == SyncStatus.Synced);
        Check("everything restored 6 / 2000 / 5", Is(6, 2000, 5), Show());
        Check("same account", AuthenticationManager.Uid == uidOne);
        Check("a backup of the local game was kept", Directory.GetFiles(LocalSaveManager.BackupFolder, "backup_*.json").Length > 0);
        doc = await Cloud(uidOne);
        Check("cloud not overwritten by the empty install", CloudIs(doc, 6, 2000, 5), Show(doc));
        Check("same Player ID after reinstall", DataSynchronizationManager.PlayerId == 1 && ProfileId(doc) == 1);

        Head("3 Two devices");
        Use(a);
        Change(5, 500, 0);
        Check("A saves", await DataSynchronizationManager.SaveProgress() == SyncStatus.Saved);
        Use(a2);
        await DataSynchronizationManager.SyncData();
        Check("B gets A's progress 11 / 2500 / 5", Is(11, 2500, 5), Show());
        Change(3, -200, 2);
        await DataSynchronizationManager.SyncData();
        Use(a);
        await DataSynchronizationManager.SyncData();
        Check("A gets B's progress 14 / 2300 / 7", Is(14, 2300, 7), Show());
        // both changed since the last sync
        Change(1, 100, 0);
        Use(a2);
        await DataSynchronizationManager.SyncData();
        Change(0, 50, -1);
        await DataSynchronizationManager.SyncData();
        Use(a);
        await DataSynchronizationManager.SyncData();
        Check("both changes kept, not doubled 15 / 2450 / 6", Is(15, 2450, 6), Show());
        Use(a2);
        await DataSynchronizationManager.SyncData();
        Check("B ends the same", Is(15, 2450, 6), Show());

        Head("4 Offline");
        Use(a);
        await DataSynchronizationManager.SyncData();
        CloudHttp.OfflineForTesting = true;
        Change(1, 20, 1);
        Check("reports no internet", await DataSynchronizationManager.SaveProgress() == SyncStatus.Offline);
        Check("local game kept", Is(16, 2470, 7), Show());
        CloudHttp.OfflineForTesting = false;
        Check("uploads when back", await DataSynchronizationManager.SaveProgress() == SyncStatus.Saved);
        doc = await Cloud(uidOne);
        Check("once in the cloud 16 / 2470 / 7", CloudIs(doc, 16, 2470, 7), Show(doc));
        await DataSynchronizationManager.SaveProgress();
        await DataSynchronizationManager.SyncData();
        doc = await Cloud(uidOne);
        Check("repeating changes nothing", CloudIs(doc, 16, 2470, 7) && Is(16, 2470, 7), Show(doc));

        Head("4b Upload arrives but its answer is lost");
        CloudHttp.LoseAnswersForTesting = 1;
        Change(0, 100, 0);
        Check("not shown as saved", await DataSynchronizationManager.SaveProgress() == SyncStatus.Offline);
        Change(0, 30, 0); // more before the retry
        RestartApp();
        Check("retry succeeds", await DataSynchronizationManager.SaveProgress() == SyncStatus.Saved);
        doc = await Cloud(uidOne);
        Check("counted once 16 / 2600 / 7", CloudIs(doc, 16, 2600, 7) && Is(16, 2600, 7), Show(doc) + " local " + Show());

        Head("4c Answer lost, another device saves in between");
        CloudHttp.LoseAnswersForTesting = 1;
        Change(0, 100, 0);
        await DataSynchronizationManager.SaveProgress();
        Use(a2);
        await DataSynchronizationManager.SyncData();
        Change(2, 10, 0);
        await DataSynchronizationManager.SyncData();
        Use(a);
        await DataSynchronizationManager.SyncData();
        doc = await Cloud(uidOne);
        Check("all once 18 / 2710 / 7", CloudIs(doc, 18, 2710, 7) && Is(18, 2710, 7), Show(doc) + " local " + Show());

        Head("5 Existing account on a device with a guest game");
        Device c = New("C");
        Set(3, 150, 1);
        SignInAs("one");
        await DataSynchronizationManager.SyncData();
        Check("cloud profile restored 18 / 2710 / 7", Is(18, 2710, 7), Show());
        doc = await Cloud(uidOne);
        Check("cloud not lowered or doubled", CloudIs(doc, 18, 2710, 7), Show(doc));

        Head("6 Same reward on two devices while offline");
        Use(a); await DataSynchronizationManager.SyncData();
        Use(a2); await DataSynchronizationManager.SyncData();
        int today = (int)(DateTime.Now.Date - DateTime.MinValue).TotalDays;
        Use(a); Daily(today, 1, 30, 1);
        await DataSynchronizationManager.SyncData();
        Use(a2); Daily(today, 1, 30, 1);
        await DataSynchronizationManager.SyncData();
        Check("daily reward counted once 2740 / 8", Is(18, 2740, 8), Show());
        Use(a); await DataSynchronizationManager.SyncData();
        Check("same on the first device", Is(18, 2740, 8), Show());
        Use(a); Finish(18, 20);
        await DataSynchronizationManager.SyncData();
        Use(a2); Finish(18, 60);
        await DataSynchronizationManager.SyncData();
        Check("same level reward counted once 19 / 2760", Is(19, 2760, 8), Show());
        Finish(19, 20);
        await DataSynchronizationManager.SyncData();
        Check("a new level still counts 20 / 2780", Is(20, 2780, 8), Show());
        Use(a); await DataSynchronizationManager.SyncData();
        Check("and reaches the other device", Is(20, 2780, 8), Show());
        Use(c);
        PlayerPrefs.SetInt(P + "DailyReward_LastClaimDay", today - 5);
        await DataSynchronizationManager.SyncData();
        Check("claimed day reaches a third device", PlayerPrefs.GetInt(P + "DailyReward_LastClaimDay") == today && Is(20, 2780, 8), Show());

        Head("7 Settings");
        Use(a);
        GameData.MusicOn.Value = false;
        await DataSynchronizationManager.SyncData();
        Use(a2);
        LanguageManager.SetByCode("fr");
        await DataSynchronizationManager.SyncData();
        Check("B keeps its language, takes A's music", !GameData.MusicOn.Value && LanguageManager.Current.Code == "fr");
        Use(a);
        await DataSynchronizationManager.SyncData();
        Check("A takes B's language", !GameData.MusicOn.Value && LanguageManager.Current.Code == "fr");

        Head("8 Accounts are kept apart");
        Use(a);
        Check("sign out", await DataSynchronizationManager.SignOut());
        Check("fresh guest after sign out", Is(1, EconomySettings.GetStartingCoinBalance(), 3) && !AuthenticationManager.IsSignedIn, Show());
        SignInAs("two");
        await DataSynchronizationManager.SaveProgress();
        string uidTwo = AuthenticationManager.Uid;
        doc = await Cloud(uidTwo);
        Check("second account did not get the first one's game", uidTwo != uidOne && CloudIs(doc, 1, EconomySettings.GetStartingCoinBalance(), 3), Show(doc));
        Check("second account gets Player ID #2", DataSynchronizationManager.PlayerId == 2 && ProfileId(doc) == 2, DataSynchronizationManager.PlayerId.ToString());
        // the session ends (revoked) and another account signs in without signing out first
        Use(c);
        AuthenticationManager.SignOut();
        SignInAs("two");
        await DataSynchronizationManager.SyncData();
        Check("another account's local game is not mixed in", Is(1, EconomySettings.GetStartingCoinBalance(), 3), Show());
        doc = await Cloud(uidOne);
        Check("first account untouched", CloudIs(doc, 20, 2780, 8), Show(doc));
        Use(a2);
        CloudHttp.OfflineForTesting = true;
        Change(0, 5, 0);
        Check("sign out refused while changes cannot be saved", !await DataSynchronizationManager.SignOut() && Is(20, 2785, 8), Show());
        CloudHttp.OfflineForTesting = false;
        await DataSynchronizationManager.SyncData();

        Head("8b Another device saves between this one's read and write");
        doc = await Cloud(uidOne);
        int level = Level(doc), money = Coins(doc), revision = Meta(doc, "revision");
        CloudHttp.BeforeCommitForTesting = () => Admin("PATCH", uidOne + "?updateMask.fieldPaths=Currency.coins&updateMask.fieldPaths=SyncMetadata.revision",
            "{\"fields\":{\"Currency\":{\"mapValue\":{\"fields\":{\"coins\":{\"integerValue\":\"" + (money + 10) + "\"}}}}," +
            "\"SyncMetadata\":{\"mapValue\":{\"fields\":{\"revision\":{\"integerValue\":\"" + (revision + 1) + "\"}}}}}}");
        Change(0, 25, 0);
        Check("merges and saves", await DataSynchronizationManager.SaveProgress() == SyncStatus.Saved);
        doc = await Cloud(uidOne);
        Check("both kept", Coins(doc) == money + 35 && Level(doc) == level && GameData.Coins.Value == money + 35, Show(doc) + " local " + Show());
        Change(0, -35, 0);
        await DataSynchronizationManager.SyncData();

        Head("8c Player numbers");
        // Another player registers between this one's reading of the counter and its claim.
        New("E");
        SignInAs("three");
        // The first write creates the profile; the competitor strikes just before the second one, the number claim.
        int commits = 0;
        Func<Task> competitor = null;
        competitor = async () =>
        {
            if (++commits == 1)
            {
                CloudHttp.BeforeCommitForTesting = competitor;
                return;
            }
            await OtherPlayerClaims();
        };
        CloudHttp.BeforeCommitForTesting = competitor;
        await DataSynchronizationManager.SaveProgress();
        CloudHttp.BeforeCommitForTesting = null;
        string uidThree = AuthenticationManager.Uid;
        doc = await Cloud(uidThree);
        long three = DataSynchronizationManager.PlayerId;
        Check("number taken meanwhile is skipped, no duplicate", three >= 3 && await NumberOwner(three) == uidThree && await NumberOwner(3) != string.Empty,
            "got #" + three + ", #3 owner " + await NumberOwner(3));
        Check("counter moved past every number", await Counter() == three + 1, "counter " + await Counter());
        await DataSynchronizationManager.SyncData();
        Check("syncing keeps the number", DataSynchronizationManager.PlayerId == three && ProfileId(await Cloud(uidThree)) == three);

        // Cheating attempts, made as player three with the game's own credentials.
        (CloudResponse _, CloudCopy threeCopy) = await CloudSaveManager.Read(uidThree);
        ((Dictionary<string, object>)threeCopy.raw["Profile"])["playerId"] = 1L;
        Check("cannot change its number", (await CloudSaveManager.Write(uidThree, "x", threeCopy.data, threeCopy, "d", "op")).error == CloudError.Forbidden);
        Check("cannot take a second number", !(await RawCommit(ClaimBody(uidThree, await Counter(), true))).Ok);
        Check("cannot take another player's number", !(await RawCommit(ClaimBody(uidThree, 1, false))).Ok);
        Check("cannot reset the counter", !(await RawCommit(CounterBody(1))).Ok);
        Check("number 1 still belongs to the first player", await NumberOwner(1) == uidOne && await NumberOwner(2) == uidTwo);

        // Sign out and back in: the same number comes back from the cloud.
        Check("sign out", await DataSynchronizationManager.SignOut());
        Check("no number shown while signed out", DataSynchronizationManager.PlayerId == 0);
        SignInAs("three");
        await DataSynchronizationManager.SyncData();
        Check("same number after signing in again", DataSynchronizationManager.PlayerId == three, DataSynchronizationManager.PlayerId.ToString());
        Use(a2);

        Head("9 Protection");
        (CloudResponse _, CloudCopy stale) = await CloudSaveManager.Read(uidOne);
        Change(0, 5, 0);
        await DataSynchronizationManager.SyncData();
        CloudResponse late = await CloudSaveManager.Write(uidOne, "x", stale.data, stale, "other", "op");
        Check("a write based on an old copy is refused", !late.Ok, late.error + " " + late.message);
        (CloudResponse other, CloudCopy _) = await CloudSaveManager.Read(uidTwo);
        Check("reading another player is refused", other.error == CloudError.Forbidden, other.error.ToString());
        (CloudResponse _, CloudCopy fresh) = await CloudSaveManager.Read(uidOne);
        PlayerData cheat = fresh.data.Clone();
        cheat.coins += 999999;
        Check("impossible coin jump is refused", (await CloudSaveManager.Write(uidOne, "x", cheat, fresh, "d", "op")).error == CloudError.Forbidden);
        PlayerData back = fresh.data.Clone();
        back.currentLevel = 1;
        Check("lowering progress is refused", (await CloudSaveManager.Write(uidOne, "x", back, fresh, "d", "op")).error == CloudError.Forbidden);
        CloudCopy bought = (await CloudSaveManager.Read(uidOne)).copy;
        ((Dictionary<string, object>)bought.raw["Currency"])["purchasedCoins"] = 500L;
        Check("the game cannot write purchased coins", (await CloudSaveManager.Write(uidOne, "x", bought.data, bought, "d", "op")).error == CloudError.Forbidden);
        CloudResponse twoWrite = await CloudSaveManager.Write(uidTwo, "x", fresh.data, new CloudCopy(), "d", "op");
        Check("writing another player is refused", twoWrite.error == CloudError.Forbidden || twoWrite.error == CloudError.Conflict, twoWrite.error.ToString());
        doc = await Cloud(uidOne);
        Check("cloud intact after the attempts 20 / 2790 / 8", CloudIs(doc, 20, 2790, 8), Show(doc));

        Head("10 Session");
        RestartApp();
        Check("account recognised after a restart", AuthenticationManager.IsSignedIn && AuthenticationManager.Uid == uidOne);
        CloudResponse token = await AuthenticationManager.GetToken(true);
        Check("token refreshes", token.Ok && token.message.Length > 20, token.error + " " + token.message);

        Head("11 Crash while replacing the local game");
        PlayerData half = PlayerDataManager.Capture();
        half.coins += 7;
        half.currentLevel += 1;
        LocalSaveManager.State.applying = half;
        LocalSaveManager.State.baseData = half.Clone();
        LocalSaveManager.SaveState(); // crash here: stored, but not put in place
        RestartApp();
        LocalSaveManager.FinishInterrupted();
        Check("finished on the next start 21 / 2797", Is(21, 2797, 8), Show());
        await DataSynchronizationManager.SyncData();
        doc = await Cloud(uidOne);
        Check("cloud level follows, coins not doubled", CloudIs(doc, 21, 2790, 8) && Is(21, 2790, 8), Show(doc) + " local " + Show());

        Head("12 App data restored from a phone backup");
        await DataSynchronizationManager.SyncData();
        int coins = GameData.Coins.Value;
        Device old = Copy(active, "old backup");
        Change(0, 40, 0);
        await DataSynchronizationManager.SyncData();
        Change(0, 40, 0);
        await DataSynchronizationManager.SyncData();
        Use(old);
        Check("the old agreement is dropped", LocalSaveManager.State.baseData == null);
        await DataSynchronizationManager.SyncData();
        Check("cloud restored, nothing added twice", GameData.Coins.Value == coins + 80, Show());

        Head("13 Newer game version");
        await Admin("PATCH", uidOne + "?updateMask.fieldPaths=SyncMetadata.schemaVersion",
            "{\"fields\":{\"SyncMetadata\":{\"mapValue\":{\"fields\":{\"schemaVersion\":{\"integerValue\":\"99\"}}}}}}");
        Change(0, 9, 0);
        Check("asks to update", await DataSynchronizationManager.SyncData() == SyncStatus.UpdateNeeded);
        doc = await Cloud(uidOne);
        Check("cloud not overwritten", Coins(doc) == coins + 80, Show(doc));
        Check("local kept", GameData.Coins.Value == coins + 89, Show());
        await Admin("PATCH", uidOne + "?updateMask.fieldPaths=SyncMetadata.schemaVersion",
            "{\"fields\":{\"SyncMetadata\":{\"mapValue\":{\"fields\":{\"schemaVersion\":{\"integerValue\":\"1\"}}}}}}");

        Head("14 Account removed");
        await Send("DELETE", "http://127.0.0.1:9099/emulator/v1/projects/demo-puzzle/accounts", null);
        RestartApp();
        await AuthenticationManager.GetToken(true);
        Check("signed out, local game kept", !AuthenticationManager.IsSignedIn && GameData.Coins.Value == coins + 89, Show());

        Head("15 Cancelled sign-in");
        New("D");
        SignInAs(string.Empty);
        SyncStatus none = await DataSynchronizationManager.SaveProgress();
        Check("nothing saved without sign-in", none != SyncStatus.Saved && none != SyncStatus.Synced && !AuthenticationManager.IsSignedIn, none.ToString());
    }

    // ------------------------------------------------------------------ the player

    private static void Set(int level, int coins, int hints)
    {
        GameData.CurrentLevel = level;
        GameData.Coins.Value = coins;
        GameData.Hint.Value = hints;
    }

    private static void Change(int levels, int coins, int hints) =>
        Set(GameData.CurrentLevel + levels, GameData.Coins.Value + coins, GameData.Hint.Value + hints);

    private static void Daily(int day, int streak, int coins, int hints)
    {
        PlayerPrefs.SetInt(P + "DailyReward_LastClaimDay", day);
        PlayerPrefs.SetInt(P + "DailyReward_Streak", streak);
        LocalSaveManager.RecordGrant("daily:" + day, coins, hints);
        Change(0, coins, hints);
    }

    private static void Finish(int level, int coins)
    {
        GameData.CurrentLevel = Math.Max(GameData.CurrentLevel, level + 1);
        LocalSaveManager.RecordGrant("level:" + level, coins, 0);
        Change(0, coins, 0);
    }

    private static bool Is(int level, int coins, int hints) =>
        GameData.CurrentLevel == level && GameData.Coins.Value == coins && GameData.Hint.Value == hints;

    private static string Show() => GameData.CurrentLevel + " / " + GameData.Coins.Value + " / " + GameData.Hint.Value;

    private static void SignInAs(string user) => EditorPrefs.SetString(GoogleSignInBridge.TestUserPref, user);

    // ------------------------------------------------------------------ devices

    private static Device New(string name)
    {
        Device d = new Device { name = name, folder = Path.Combine(root, Guid.NewGuid().ToString("N")) };
        Directory.CreateDirectory(d.folder);
        Use(d);
        return d;
    }

    /// <summary>The same app data on another phone: preferences copied, session and install marker not.</summary>
    private static Device Copy(Device from, string name)
    {
        Store(from);
        Device d = new Device { name = name, folder = Path.Combine(root, Guid.NewGuid().ToString("N")), session = from.session };
        Directory.CreateDirectory(d.folder);
        foreach (KeyValuePair<string, object> pair in from.prefs)
            d.prefs[pair.Key] = pair.Value;
        return d;
    }

    private static void RestartApp()
    {
        Store(active);
        Use(active, false);
    }

    private static void Use(Device d, bool storeCurrent = true)
    {
        if (storeCurrent)
            Store(active);
        active = d;
        foreach (string key in IntKeys) PlayerPrefs.DeleteKey(key);
        foreach (string key in StringKeys) PlayerPrefs.DeleteKey(key);
        foreach (string key in FloatKeys) PlayerPrefs.DeleteKey(key);
        foreach (KeyValuePair<string, object> pair in d.prefs)
        {
            if (pair.Value is int n) PlayerPrefs.SetInt(pair.Key, n);
            else if (pair.Value is float f) PlayerPrefs.SetFloat(pair.Key, f);
            else PlayerPrefs.SetString(pair.Key, (string)pair.Value);
        }
        SessionState.SetString(SessionKey, d.session);

        // What the game keeps in memory follows the swapped values.
        typeof(LanguageManager).GetField("index", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, -1);
        typeof(PlaytimeBonusService).GetField("day", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, int.MinValue);
        typeof(LocalSaveManager).Assembly.GetType("JigsawPuzzleGame.Cloud.InstallMarker")
            .GetField("FolderForTesting", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, d.folder);
        SetQuietly(GameData.Coins, PlayerPrefs.GetInt(P + "Coins", EconomySettings.GetStartingCoinBalance()));
        SetQuietly(GameData.Hint, PlayerPrefs.GetInt(P + "HintCount", 3));
        SetQuietly(GameData.MusicOn, PlayerPrefs.GetInt(P + "MusicOn", 1) == 1);
        SetQuietly(GameData.SfxOn, PlayerPrefs.GetInt(P + "SfxOn", 1) == 1);
        SetQuietly(GameData.VibrationOn, PlayerPrefs.GetInt(P + "VibrationOn", 1) == 1);
        LocalSaveManager.ReloadForTesting();
        AuthenticationManager.ReloadForTesting();
    }

    private static void SetQuietly<T>(TheVayuputra.Core.ObservableValue<T> value, T now) =>
        typeof(TheVayuputra.Core.ObservableValue<T>).GetField("_value", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(value, now);

    private static void Store(Device d)
    {
        d.prefs.Clear();
        foreach (string key in IntKeys) if (PlayerPrefs.HasKey(key)) d.prefs[key] = PlayerPrefs.GetInt(key);
        foreach (string key in FloatKeys) if (PlayerPrefs.HasKey(key)) d.prefs[key] = PlayerPrefs.GetFloat(key);
        foreach (string key in StringKeys) if (PlayerPrefs.HasKey(key)) d.prefs[key] = PlayerPrefs.GetString(key);
        d.session = SessionState.GetString(SessionKey, string.Empty);
    }

    private static Dictionary<string, object> Plain(Dictionary<string, object> prefs)
    {
        Dictionary<string, object> map = new Dictionary<string, object>();
        foreach (KeyValuePair<string, object> pair in prefs)
            map[pair.Key] = pair.Value is float f ? (object)(double)f : pair.Value;
        return map;
    }

    // ------------------------------------------------------------------ the emulator, seen from outside the game

    private static async Task Wipe()
    {
        await Send("DELETE", "http://127.0.0.1:8080/emulator/v1/projects/demo-puzzle/databases/(default)/documents", null);
        await Send("DELETE", "http://127.0.0.1:9099/emulator/v1/projects/demo-puzzle/accounts", null);
    }

    private static Task<Dictionary<string, object>> Cloud(string uid) => Admin("GET", uid, null);

    private static Task<Dictionary<string, object>> Admin(string method, string path, string body) =>
        Send(method, "http://127.0.0.1:8080/v1/projects/demo-puzzle/databases/(default)/documents/Players/" + path, body);

    private static async Task<Dictionary<string, object>> Send(string method, string url, string body)
    {
        using (UnityWebRequest r = new UnityWebRequest(url, method))
        {
            r.downloadHandler = new DownloadHandlerBuffer();
            r.SetRequestHeader("Authorization", "Bearer owner"); // emulator administrator
            if (body != null)
            {
                r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                r.SetRequestHeader("Content-Type", "application/json");
            }
            TaskCompletionSource<bool> done = new TaskCompletionSource<bool>();
            r.SendWebRequest().completed += _ => done.TrySetResult(true);
            await done.Task;
            if (r.responseCode == 0)
                throw new Exception("The Firebase emulator is not running: " + r.error);
            return CloudJson.ParseObject(r.downloadHandler.text);
        }
    }

    private static string Field(Dictionary<string, object> doc, string group, string field)
    {
        Dictionary<string, object> f = CloudJson.Map(CloudJson.Map(CloudJson.Map(CloudJson.Map(doc, "fields"), group), "mapValue"), "fields");
        return CloudJson.Str(CloudJson.Map(f, field), "integerValue", "-1");
    }

    private static int Level(Dictionary<string, object> doc) => int.Parse(Field(doc, "GameProgress", "currentLevel"));
    private static int Coins(Dictionary<string, object> doc) => int.Parse(Field(doc, "Currency", "coins"));
    // ------------------------------------------------------------------ player numbers

    private static long ProfileId(Dictionary<string, object> doc)
    {
        string v = Field(doc, "Profile", "playerId");
        return long.TryParse(v, out long n) ? n : 0;
    }

    private static async Task<string> NumberOwner(long number)
    {
        Dictionary<string, object> d = await Send("GET", "http://127.0.0.1:8080/v1/projects/demo-puzzle/databases/(default)/documents/PlayerIds/" + number, null);
        return CloudJson.Str(CloudJson.Map(CloudJson.Map(d, "fields"), "uid"), "stringValue");
    }

    private static async Task<long> Counter()
    {
        Dictionary<string, object> d = await Send("GET", "http://127.0.0.1:8080/v1/projects/demo-puzzle/databases/(default)/documents/Meta/players", null);
        return long.TryParse(CloudJson.Str(CloudJson.Map(CloudJson.Map(d, "fields"), "next"), "integerValue"), out long n) ? n : 0;
    }

    /// <summary>Another player's claim, written directly as administrator.</summary>
    private static async Task OtherPlayerClaims()
    {
        long n = await Counter();
        string root = "http://127.0.0.1:8080/v1/projects/demo-puzzle/databases/(default)/documents/";
        await Send("PATCH", root + "PlayerIds/" + n, "{\"fields\":{\"uid\":{\"stringValue\":\"someone-else\"}}}");
        await Send("PATCH", root + "Meta/players", "{\"fields\":{\"next\":{\"integerValue\":\"" + (n + 1) + "\"}}}");
    }

    private static string Doc(string path) => "projects/demo-puzzle/databases/(default)/documents/" + path;

    private static string ClaimBody(string uid, long number, bool moveCounter)
    {
        var writes = new List<object>
        {
            new Dictionary<string, object>
            {
                ["update"] = new Dictionary<string, object>
                {
                    ["name"] = Doc("PlayerIds/" + number),
                    ["fields"] = new Dictionary<string, object> { ["uid"] = new Dictionary<string, object> { ["stringValue"] = uid } },
                },
            },
            new Dictionary<string, object>
            {
                ["update"] = new Dictionary<string, object>
                {
                    ["name"] = Doc("Players/" + uid),
                    ["fields"] = new Dictionary<string, object> { ["Profile"] = new Dictionary<string, object> { ["mapValue"] = new Dictionary<string, object>
                    { ["fields"] = new Dictionary<string, object> { ["playerId"] = new Dictionary<string, object> { ["integerValue"] = number.ToString() } } } } },
                },
                ["updateMask"] = new Dictionary<string, object> { ["fieldPaths"] = new List<object> { "Profile.playerId" } },
            },
        };
        if (moveCounter)
            writes.Add(CounterWrite(number + 1));
        return CloudJson.Write(new Dictionary<string, object> { ["writes"] = writes });
    }

    private static Dictionary<string, object> CounterWrite(long next) => new Dictionary<string, object>
    {
        ["update"] = new Dictionary<string, object>
        {
            ["name"] = Doc("Meta/players"),
            ["fields"] = new Dictionary<string, object> { ["next"] = new Dictionary<string, object> { ["integerValue"] = next.ToString() } },
        },
    };

    private static string CounterBody(long next) =>
        CloudJson.Write(new Dictionary<string, object> { ["writes"] = new List<object> { CounterWrite(next) } });

    /// <summary>A write sent with the signed-in player's own token, as a modified game could.</summary>
    private static async Task<CloudResponse> RawCommit(string body)
    {
        CloudResponse token = await AuthenticationManager.GetToken();
        return await CloudHttp.Send("POST", CloudConfig.StoreUrl + ":commit", body, "application/json", token.message);
    }

    private static int Meta(Dictionary<string, object> doc, string field) => int.Parse(Field(doc, "SyncMetadata", field));
    private static string Text(Dictionary<string, object> doc) => CloudJson.Write(doc);

    private static bool CloudIs(Dictionary<string, object> doc, int level, int coins, int hints) =>
        Level(doc) == level && Coins(doc) == coins && Field(doc, "Boosters", "hint") == hints.ToString();

    private static string Show(Dictionary<string, object> doc) =>
        "cloud " + Level(doc) + " / " + Coins(doc) + " / " + Field(doc, "Boosters", "hint");

    // ------------------------------------------------------------------ report

    private static void Head(string text) => report.AppendLine(text);

    private static void Check(string what, bool ok, string details = "")
    {
        if (ok) passed++; else failed++;
        report.AppendLine((ok ? "   ok    " : "   FAIL  ") + what + (details.Length > 0 && !ok ? "  [" + details + "]" : string.Empty));
    }
}
