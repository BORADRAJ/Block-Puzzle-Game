using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>
    /// What this device knows about syncing: who owns the local game, the last state agreed with the cloud, an upload whose
    /// answer is still unknown, and rewards granted since. The game itself stays in the PlayerPrefs it always used
    /// (see <see cref="PlayerDataManager"/>): this is not a second save. Both are written by the same PlayerPrefs.Save.
    /// </summary>
    public sealed class SyncState
    {
        public string deviceId = string.Empty;
        public string installId = string.Empty;
        public string ownerUid = string.Empty;       // empty: a guest's game
        public PlayerData baseData;                  // agreed with the cloud at the last sync
        public string pendingOp = string.Empty;      // an upload that may or may not have arrived
        public PlayerData pendingSnapshot;           // the local game when that upload was made
        public int pendingGrants;                    // how many of the grants it contained
        public PlayerData applying;                  // being put in place; finished after a crash
        public long lastSyncUtc;                     // unix seconds, 0: never
        public long playerId;                        // the account's public player number, 0: not known yet
        public List<RewardGrant> grants = new List<RewardGrant>();
    }

    public static class LocalSaveManager
    {
        private const string StateKey = "JigsawPuzzleGame_Cloud_State";
        private const int MaxBackups = 5, MaxGrants = 300;

        private static SyncState state;

        public static SyncState State => state ?? (state = Load());

        /// <summary>
        /// Records a reward that may be taken once per account, so a second device cannot add it again. The coins or
        /// boosters themselves are granted as always.
        /// </summary>
        public static void RecordGrant(string id, int coins, int hints)
        {
            State.grants.Add(new RewardGrant { id = id, coins = coins, hints = hints, at = UtcSeconds() });
            if (State.pendingOp.Length == 0 && State.grants.Count > MaxGrants) // a guest never syncs
                State.grants.RemoveAt(0);
            SaveState();
        }

        public static void SaveState()
        {
            PlayerPrefs.SetString(StateKey, CloudJson.Write(ToMap(State)));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Replaces the local game. Call with the sync state already changed but not saved: both are stored together
        /// first, so a crash at any point is finished on the next start instead of leaving half of it.
        /// </summary>
        public static void Replace(PlayerData data)
        {
            State.applying = data;
            SaveState();
            PlayerDataManager.Apply(data);
            State.applying = null;
            SaveState();
        }

        /// <summary>Finishes a replacement that a crash interrupted.</summary>
        public static void FinishInterrupted()
        {
            if (State.applying != null)
                Replace(State.applying);
        }

        /// <summary>Forgets the account this game belonged to (not saved yet, see <see cref="Replace"/>).</summary>
        public static void ClearOwner()
        {
            State.ownerUid = string.Empty;
            State.baseData = null;
            ClearPending();
            State.grants.Clear();
            State.lastSyncUtc = 0;
            State.playerId = 0;
        }

        public static void ClearPending()
        {
            State.pendingOp = string.Empty;
            State.pendingSnapshot = null;
            State.pendingGrants = 0;
        }

        public static long UtcSeconds() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // ---------------------------------------------------------------- safety copies

        public static string BackupFolder => Path.Combine(Application.persistentDataPath, "CloudBackups");

        /// <summary>Keeps a copy of the local game before it is replaced. Returns false if it could not be written.</summary>
        public static bool Backup(PlayerData data, string reason)
        {
            try
            {
                Directory.CreateDirectory(BackupFolder);
                Dictionary<string, object> map = new Dictionary<string, object>
                {
                    ["schemaVersion"] = (long)PlayerData.SchemaVersion,
                    ["reason"] = reason,
                    ["ownerUid"] = State.ownerUid,
                    ["savedAt"] = UtcSeconds(),
                    ["data"] = data.ToMap(),
                };
                string path = Path.Combine(BackupFolder, "backup_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff") + ".json");
                string temp = path + ".tmp";
                File.WriteAllText(temp, CloudJson.Write(map));
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(temp, path); // a half-written copy never looks like a backup

                string[] files = Directory.GetFiles(BackupFolder, "backup_*.json");
                Array.Sort(files, StringComparer.Ordinal);
                for (int i = 0; i < files.Length - MaxBackups; i++)
                    File.Delete(files[i]);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[CloudSave] Backup failed: " + e.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------- storage

        private static SyncState Load()
        {
            SyncState s = new SyncState();
            Dictionary<string, object> map = CloudJson.ParseObject(PlayerPrefs.GetString(StateKey, string.Empty));
            if (map != null)
            {
                s.deviceId = CloudJson.Str(map, "deviceId");
                s.installId = CloudJson.Str(map, "installId");
                s.ownerUid = CloudJson.Str(map, "ownerUid");
                s.baseData = PlayerData.FromMap(CloudJson.Map(map, "base"));
                s.pendingOp = CloudJson.Str(map, "pendingOp");
                s.pendingSnapshot = PlayerData.FromMap(CloudJson.Map(map, "pendingSnapshot"));
                s.pendingGrants = CloudJson.Int(map, "pendingGrants");
                s.applying = PlayerData.FromMap(CloudJson.Map(map, "applying"));
                s.lastSyncUtc = CloudJson.Long(map, "lastSyncUtc");
                s.playerId = CloudJson.Long(map, "playerId");
                if (map.TryGetValue("grants", out object list) && list is List<object> items)
                    foreach (object item in items)
                        if (item is Dictionary<string, object> g)
                            s.grants.Add(new RewardGrant
                            {
                                id = CloudJson.Str(g, "id"),
                                coins = CloudJson.Int(g, "coins"),
                                hints = CloudJson.Int(g, "hints"),
                                at = CloudJson.Long(g, "at"),
                            });
            }

            // App data restored by Android backup (or copied to a new phone) carries an old agreement with the cloud. The
            // marker lives where backups do not reach: without it, that old agreement is not used for coin changes.
            if (string.IsNullOrEmpty(s.deviceId) || string.IsNullOrEmpty(s.installId) || InstallMarker.Read() != s.installId)
            {
                s.deviceId = Guid.NewGuid().ToString("N");
                s.installId = Guid.NewGuid().ToString("N");
                s.baseData = null;
                s.pendingOp = string.Empty;
                s.pendingSnapshot = null;
                s.pendingGrants = 0;
                s.grants.Clear();
                InstallMarker.Write(s.installId);
                PlayerPrefs.SetString(StateKey, CloudJson.Write(ToMap(s)));
                PlayerPrefs.Save();
            }
            return s;
        }

        private static Dictionary<string, object> ToMap(SyncState s)
        {
            List<object> grants = new List<object>();
            foreach (RewardGrant g in s.grants)
                grants.Add(new Dictionary<string, object>
                {
                    ["id"] = g.id, ["coins"] = (long)g.coins, ["hints"] = (long)g.hints, ["at"] = g.at,
                });
            return new Dictionary<string, object>
            {
                ["deviceId"] = s.deviceId,
                ["installId"] = s.installId,
                ["ownerUid"] = s.ownerUid,
                ["base"] = s.baseData != null ? s.baseData.ToMap() : null,
                ["pendingOp"] = s.pendingOp,
                ["pendingSnapshot"] = s.pendingSnapshot != null ? s.pendingSnapshot.ToMap() : null,
                ["pendingGrants"] = (long)s.pendingGrants,
                ["applying"] = s.applying != null ? s.applying.ToMap() : null,
                ["lastSyncUtc"] = s.lastSyncUtc,
                ["playerId"] = s.playerId,
                ["grants"] = grants,
            };
        }

#if UNITY_EDITOR
        /// <summary>Tests only: read the state again after the saved values were swapped.</summary>
        public static void ReloadForTesting() => state = null;
#endif
    }

    /// <summary>A small file in the app's no-backup folder: present only on the install that wrote it.</summary>
    internal static class InstallMarker
    {
#if UNITY_EDITOR
        /// <summary>Tests only: another folder stands for another device.</summary>
        internal static string FolderForTesting;
#endif
        private static string FilePath
        {
            get
            {
                string folder = Application.persistentDataPath;
#if UNITY_EDITOR
                if (!string.IsNullOrEmpty(FolderForTesting))
                    folder = FolderForTesting;
#elif UNITY_ANDROID
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject dir = activity.Call<AndroidJavaObject>("getNoBackupFilesDir"))
                    folder = dir.Call<string>("getAbsolutePath");
#endif
                return Path.Combine(folder, "install.id");
            }
        }

        public static string Read()
        {
            try { return File.Exists(FilePath) ? File.ReadAllText(FilePath) : string.Empty; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return string.Empty; }
        }

        public static void Write(string id)
        {
            try { File.WriteAllText(FilePath, id); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[CloudSave] Install marker not written: " + e.Message);
            }
        }
    }
}
