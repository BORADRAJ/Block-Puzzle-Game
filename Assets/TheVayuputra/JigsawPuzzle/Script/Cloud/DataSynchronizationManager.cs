using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JigsawPuzzleGame.Cloud
{
    public enum SyncStatus { Guest, NotConfigured, Idle, Saving, Syncing, Saved, Synced, Offline, Failed, Cancelled, UpdateNeeded }

    /// <summary>
    /// Keeps the local game and the account's cloud copy the same.
    ///
    /// One round: read the cloud copy, merge it with the local game (<see cref="CloudMerge"/>), write the result only if
    /// the cloud did not change meanwhile, then put the result in place here. Every write carries an id that is stored with
    /// it, so a write whose answer got lost is recognised and never applied twice. Nothing is ever uploaded without first
    /// reading what is there.
    ///
    /// Runs on its own: after sign-in, shortly after any change, on the home screen, when the app is paused or returns,
    /// when the connection comes back, and every few minutes.
    /// </summary>
    public sealed class DataSynchronizationManager : MonoBehaviour
    {
        private const int MaxConflicts = 6;
        private const float CheckEvery = 2f, QuietTime = 4f, LongestWait = 20f, PeriodicPull = 300f;
        private const float FirstRetry = 5f, LastRetry = 300f;

        private static DataSynchronizationManager instance;
        private static Task<SyncStatus> running;

        public static SyncStatus Status { get; private set; }
        public static event Action StatusChanged;
        /// <summary>Unix seconds of the last confirmed sync on this device (0: never).</summary>
        public static long LastSyncUtc => LocalSaveManager.State.lastSyncUtc;

        /// <summary>The signed-in account's public player number (0: not known yet).</summary>
        public static long PlayerId => AuthenticationManager.IsSignedIn ? LocalSaveManager.State.playerId : 0;

        private float nextCheck, changedAt = -1f, firstChangeAt = -1f, nextPull, retryAt, retryDelay = FirstRetry;
        private PlayerData lastSeen;
        private bool wasReachable = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            running = null;
            LocalSaveManager.FinishInterrupted();
            if (instance != null)
                return;
            GameObject go = new GameObject("CloudSync");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DataSynchronizationManager>();
        }

        private void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SetIdleStatus();
            nextPull = Time.unscaledTime + 1f; // recognise the account and pick up its latest game after launch
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // ---------------------------------------------------------------- buttons

        /// <summary>Save Progress: signs in first if needed, then uploads. Saved only after the cloud confirmed it.</summary>
        public static Task<SyncStatus> SaveProgress() => ByPlayer(SyncStatus.Saving, SyncStatus.Saved);

        /// <summary>Sync Data: signs in first if needed, then brings cloud and device together.</summary>
        public static Task<SyncStatus> SyncData() => ByPlayer(SyncStatus.Syncing, SyncStatus.Synced);

        private static async Task<SyncStatus> ByPlayer(SyncStatus during, SyncStatus success)
        {
            if (!CloudConfig.IsConfigured)
                return SetStatus(SyncStatus.NotConfigured);
            if (!AuthenticationManager.IsSignedIn)
            {
                SignInResult signIn = await AuthenticationManager.SignIn();
                switch (signIn)
                {
                    case SignInResult.Success: break;
                    case SignInResult.Cancelled: return SetStatus(SyncStatus.Cancelled);
                    case SignInResult.Offline: return SetStatus(SyncStatus.Offline);
                    case SignInResult.NotAvailable: return SetStatus(SyncStatus.NotConfigured);
                    default: return SetStatus(SyncStatus.Failed);
                }
            }
            // A round already under way may have read the game before the player's latest change: let it finish first.
            while (running != null && !running.IsCompleted)
                await running;
            return await Run(during, success);
        }

        /// <summary>
        /// Signs out after a last sync. The local game belongs to the account, so a fresh guest game takes its place (a
        /// backup is kept). Refused while changes could not be uploaded, so nothing is lost.
        /// </summary>
        public static async Task<bool> SignOut()
        {
            while (running != null && !running.IsCompleted)
                await running;
            if (AuthenticationManager.IsSignedIn)
            {
                SyncStatus result = await Run(SyncStatus.Saving, SyncStatus.Saved);
                if (result != SyncStatus.Saved && result != SyncStatus.Synced && AuthenticationManager.IsSignedIn)
                    return false;
            }
            if (!LocalSaveManager.Backup(PlayerDataManager.Capture(), "sign out"))
                return false;
            AuthenticationManager.SignOut();
            GameData.ClearActivePlayLevel();
            LocalSaveManager.ClearOwner();
            LocalSaveManager.Replace(PlayerDataManager.NewGuest());
            SetIdleStatus();
            return true;
        }

        /// <summary>Ask for a sync soon (for moments that are important even without a visible change).</summary>
        public static void Request()
        {
            if (instance != null)
                instance.nextPull = Mathf.Min(instance.nextPull, Time.unscaledTime);
        }

        // ---------------------------------------------------------------- automatic

        private void Update()
        {
            if (Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + CheckEvery;
            if (!CloudConfig.IsConfigured || !AuthenticationManager.IsSignedIn || (running != null && !running.IsCompleted))
                return;

            bool reachable = Application.internetReachability != NetworkReachability.NotReachable;
            if (reachable && !wasReachable)
            {
                retryAt = 0f; // back online: send what is waiting now
                nextPull = Mathf.Min(nextPull, Time.unscaledTime);
            }
            wasReachable = reachable;

            PlayerData now = PlayerDataManager.Capture();
            if (now.DiffersFrom(lastSeen))
            {
                lastSeen = now;
                changedAt = Time.unscaledTime;
                if (firstChangeAt < 0f)
                    firstChangeAt = Time.unscaledTime;
            }
            bool waiting = HasUnsavedChanges(now);
            if (!waiting)
                firstChangeAt = -1f;

            bool settled = waiting && (Time.unscaledTime - changedAt >= QuietTime ||
                (firstChangeAt >= 0f && Time.unscaledTime - firstChangeAt >= LongestWait));
            if ((settled || Time.unscaledTime >= nextPull) && Time.unscaledTime >= retryAt)
                RunAutomatic();
        }

        private static bool HasUnsavedChanges(PlayerData now)
        {
            SyncState state = LocalSaveManager.State;
            return state.pendingOp.Length > 0 || now.DiffersFrom(state.baseData) || state.ownerUid != AuthenticationManager.Uid;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu")
                Request();
        }

        private void OnApplicationPause(bool paused)
        {
            PlayerPrefs.Save(); // the local game first: the upload below is not guaranteed to finish
            retryAt = 0f;
            if (paused)
            {
                if (CloudConfig.IsConfigured && AuthenticationManager.IsSignedIn && (running == null || running.IsCompleted) &&
                    HasUnsavedChanges(PlayerDataManager.Capture()))
                    RunAutomatic();
            }
            else
            {
                Request();
            }
        }

        private void OnApplicationQuit() => PlayerPrefs.Save();

        private async void RunAutomatic()
        {
            nextPull = Time.unscaledTime + PeriodicPull;
            SyncStatus result = await Run(SyncStatus.Syncing, SyncStatus.Synced);
            if (this == null)
                return;
            if (result == SyncStatus.Synced)
            {
                retryDelay = FirstRetry;
                retryAt = 0f;
                firstChangeAt = -1f;
            }
            else
            {
                retryAt = Time.unscaledTime + retryDelay;
                nextPull = Mathf.Min(nextPull, retryAt);
                retryDelay = Mathf.Min(retryDelay * 2f, LastRetry);
            }
        }

        // ---------------------------------------------------------------- one round

        private static Task<SyncStatus> Run(SyncStatus during, SyncStatus success)
        {
            if (running == null || running.IsCompleted)
                running = Guarded(during, success);
            return running;
        }

        private static async Task<SyncStatus> Guarded(SyncStatus during, SyncStatus success)
        {
            SetStatus(during);
            try
            {
                return SetStatus(await Round(success));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return SetStatus(SyncStatus.Failed);
            }
        }

        private static async Task<SyncStatus> Round(SyncStatus success)
        {
            string uid = AuthenticationManager.Uid;
            SyncState state = LocalSaveManager.State;
            string refusedAt = null;

            for (int attempt = 0; attempt < MaxConflicts; attempt++)
            {
                if (attempt > 0)
                    await Task.Delay(UnityEngine.Random.Range(150, 400) * attempt);

                (CloudResponse read, CloudCopy cloud) = await CloudSaveManager.Read(uid);
                if (!read.Ok)
                    return Problem(read);
                if (uid != AuthenticationManager.Uid)
                    return SyncStatus.Failed; // signed out while waiting
                if (cloud.schema > PlayerData.SchemaVersion)
                    return SyncStatus.UpdateNeeded; // written by a newer game: never overwrite it

                // The local game belongs to someone else who was signed in here: keep it aside, do not mix accounts.
                if (state.ownerUid.Length > 0 && state.ownerUid != uid)
                {
                    if (!LocalSaveManager.Backup(PlayerDataManager.Capture(), "other account"))
                        return SyncStatus.Failed;
                    LocalSaveManager.ClearOwner();
                    LocalSaveManager.Replace(cloud.data ?? PlayerDataManager.NewGuest());
                }

                // An upload whose answer was lost: did it arrive?
                if (state.pendingOp.Length > 0)
                {
                    if (cloud.data != null && cloud.LastOpOf(state.deviceId) == state.pendingOp)
                        Settle(state, state.pendingSnapshot, state.pendingGrants);
                    LocalSaveManager.ClearPending();
                    LocalSaveManager.SaveState();
                }

                PlayerData snapshot = PlayerDataManager.Capture();
                int grants = state.grants.Count;
                PlayerData merged = CloudMerge.Merge(state.baseData, snapshot, cloud.data, state.grants);

                bool upload = cloud.data == null || merged.DiffersFrom(cloud.data) || merged.playSeconds != cloud.data.playSeconds;
                if (upload)
                {
                    state.pendingOp = Guid.NewGuid().ToString("N");
                    state.pendingSnapshot = snapshot;
                    state.pendingGrants = grants;
                    LocalSaveManager.SaveState(); // before sending: after a crash or lost answer we can still tell

                    CloudResponse write = await CloudSaveManager.Write(uid, AuthenticationManager.DisplayName, merged, cloud,
                        state.deviceId, state.pendingOp);
                    if (write.error == CloudError.Conflict)
                        continue; // another device was faster: read again and merge with its result
                    if (write.error == CloudError.Forbidden && refusedAt != (cloud.updateTime ?? string.Empty))
                    {
                        // The rules look at the revision before Firestore compares versions, so a save from another
                        // device in between also ends here. Read again; the same copy refused twice is a real refusal.
                        refusedAt = cloud.updateTime ?? string.Empty;
                        continue;
                    }
                    if (!write.Ok)
                    {
                        if (write.error == CloudError.Forbidden || write.error == CloudError.Failed)
                        {
                            LocalSaveManager.ClearPending(); // refused, so certainly not applied
                            LocalSaveManager.SaveState();
                        }
                        return Problem(write);
                    }
                    if (uid != AuthenticationManager.Uid)
                        return SyncStatus.Failed;
                }

                Finish(state, uid, snapshot, merged, grants);
                await KeepPlayerId(state, uid, cloud);
                return success;
            }
            return SyncStatus.Failed;
        }

        /// <summary>The account keeps its number for ever: read it from the profile, or claim one the first time.</summary>
        private static async Task KeepPlayerId(SyncState state, string uid, CloudCopy cloud)
        {
            long id = cloud.data != null ? cloud.PlayerId : 0;
            if (id <= 0)
                id = await CloudSaveManager.ClaimPlayerId(uid);
            if (id <= 0 || uid != AuthenticationManager.Uid || id == state.playerId)
                return;
            state.playerId = id;
            LocalSaveManager.SaveState();
            StatusChanged?.Invoke();
        }

        /// <summary>The cloud now holds <paramref name="merged"/>: put it in place together with whatever changed meanwhile.</summary>
        private static void Finish(SyncState state, string uid, PlayerData snapshot, PlayerData merged, int grants)
        {
            PlayerData now = PlayerDataManager.Capture();
            PlayerData result = CloudMerge.Merge(snapshot, now, merged, null);

            bool replace = result.DiffersFrom(now) || result.playSeconds > now.playSeconds + 5;
            if (replace)
                LocalSaveManager.Backup(now, "sync");

            state.ownerUid = uid;
            state.baseData = merged.Clone();
            state.grants.RemoveRange(0, Mathf.Min(grants, state.grants.Count));
            LocalSaveManager.ClearPending();
            state.lastSyncUtc = LocalSaveManager.UtcSeconds();
            if (replace)
                LocalSaveManager.Replace(result);
            else
                LocalSaveManager.SaveState();
            if (instance != null)
                instance.lastSeen = PlayerDataManager.Capture();
        }

        /// <summary>A lost upload did arrive: continue as if its answer had come.</summary>
        private static void Settle(SyncState state, PlayerData snapshot, int grants)
        {
            state.baseData = snapshot;
            state.grants.RemoveRange(0, Mathf.Min(grants, state.grants.Count));
        }

        private static SyncStatus Problem(CloudResponse r)
        {
            if (r.error != CloudError.Offline)
                Debug.LogWarning("[CloudSave] " + r.error + " " + r.code + " " + r.message);
            switch (r.error)
            {
                case CloudError.Offline: return SyncStatus.Offline;
                case CloudError.Unauthorized: return AuthenticationManager.IsSignedIn ? SyncStatus.Failed : SyncStatus.Guest;
                default: return SyncStatus.Failed;
            }
        }

        // ---------------------------------------------------------------- status

        private static void SetIdleStatus()
        {
            SetStatus(!CloudConfig.IsConfigured ? SyncStatus.NotConfigured : AuthenticationManager.IsSignedIn ? SyncStatus.Idle : SyncStatus.Guest);
        }

        private static SyncStatus SetStatus(SyncStatus status)
        {
            Status = status;
            StatusChanged?.Invoke();
            return status;
        }
    }
}
