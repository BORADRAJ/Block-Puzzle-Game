using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using JigsawPuzzleGame.Cloud;
using TheVayuputra.Core;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Firebase Remote Config for the game: the single source of every ad switch and timing value
    /// (see <see cref="RemoteAdConfig"/> for what each parameter controls).
    ///
    /// The project has no Firebase Unity SDK: like cloud save, this talks to Firebase's REST services with the
    /// project, API key and app ID in <see cref="CloudConfig"/> (imported from google-services.json):
    ///   1. Firebase Installations gives the app an installation ID and auth token (kept between launches);
    ///   2. the Remote Config fetch endpoint returns this app's values, with conditions evaluated by Firebase.
    ///
    /// Values, in priority order: debug overrides (Editor / development builds only) &gt; activated remote values
    /// (saved, so they also work offline) &gt; the in-app defaults in Resources/RemoteConfig/remote_config_defaults.json,
    /// the same file that is imported into the Firebase Console.
    ///
    /// Lifecycle: created before the first scene; fetches at launch and when the app returns from the background
    /// (never more often than <see cref="MinimumFetchIntervalSeconds"/>, never while a level is being played).
    /// Fetched values are activated at once, except while a full-screen ad is on screen: then they wait until it
    /// closes. Network calls are asynchronous and never block the main thread.
    /// </summary>
    public sealed class FirebaseRemoteConfigManager : MonoBehaviour
    {
        // ------------------------------------------------------------------ parameter keys (exact Console spelling)

        public static class Keys
        {
            public const string IntertitialTimeInSec = "IntertitialTimeInSec";
            public const string FirsttimeAppOpenAd = "firsttime_AppOpen_ad";
            public const string FirsttimeIntertitialAd = "firsttime_intertitial_ad";
            public const string BannerAdShow = "banner_ad_show";
            public const string IntRwInternal = "int_rw_internal";
            public const string StartIntertitialAd = "start_intertitial_ad";
            public const string IntertitialAdShow = "intertitial_ad_show";
            public const string BuildVersion = "build_version";
            public const string StartingAdFlow = "starting_ad_flow";
            public const string AppOpenAd = "appOpen_ad";
            public const string PlayAreaCountingAd = "playareacountingad";
            public const string WaitTimeInSec = "waitTimeInSec";
            public const string StartNative = "start_native";

            public static readonly string[] All =
            {
                IntertitialTimeInSec, FirsttimeAppOpenAd, FirsttimeIntertitialAd, BannerAdShow, IntRwInternal,
                StartIntertitialAd, IntertitialAdShow, BuildVersion, StartingAdFlow, AppOpenAd, PlayAreaCountingAd,
                WaitTimeInSec, StartNative
            };
        }

        public enum ValueSource { Default, Remote, Override }

        // ------------------------------------------------------------------ settings

        private const string DefaultsResource = "RemoteConfig/remote_config_defaults";
        private const string SdkVersion = "unity-rest:1.0.0";

        /// <summary>
        /// Minimum time between two fetches. Release builds: 1 hour (well inside Firebase's fetch quota; Console
        /// changes reach players within the hour or on the next launch). Editor and development builds: 30 seconds,
        /// so Console changes can be tested quickly.
        /// </summary>
        public static float MinimumFetchIntervalSeconds =>
            Application.isEditor || Debug.isDebugBuild ? DevelopmentFetchIntervalSeconds : ReleaseFetchIntervalSeconds;
        public const float ReleaseFetchIntervalSeconds = 3600f;
        public const float DevelopmentFetchIntervalSeconds = 30f;
        /// <summary>After Firebase answers "too many requests", wait this long before asking again.</summary>
        private const float ThrottledBackoffSeconds = 900f;

        // Saved state (PlayerPrefs).
        private const string PrefActive = "RC_ActiveValues";
        private const string PrefTemplateVersion = "RC_TemplateVersion";
        private const string PrefLastFetch = "RC_LastFetchUnix";
        private const string PrefFid = "RC_Fid";
        private const string PrefRefreshToken = "RC_FisRefresh";
        private const string PrefAuthToken = "RC_FisAuth";
        private const string PrefAuthExpires = "RC_FisAuthExpiresUnix";
        private const string PrefLaunchCount = "RC_LaunchCount";

        // ------------------------------------------------------------------ state

        public static FirebaseRemoteConfigManager Instance { get; private set; }

        /// <summary>Raised after new values are activated (and after the ad configuration was refreshed).</summary>
        public static event Action ConfigActivated;

        private static readonly Dictionary<string, string> defaults = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> valueTypes = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> active = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> overrides = new Dictionary<string, string>();
        private static Dictionary<string, string> fetched; // fetched, not yet activated
        private static bool loaded;
        private static bool hasActivatedRemote;
        private static int launchCount;
        private static bool? firstSession;

        private bool fetchInFlight;
        private bool fetchWhenGameplayEnds;
        private float backoffUntil = float.NegativeInfinity;

        public static string LastFetchStatus { get; private set; } = "not fetched yet";
        public static string TemplateVersion => PlayerPrefs.GetString(PrefTemplateVersion, string.Empty);
        public static DateTime? LastFetchUtc
        {
            get
            {
                long unix = long.TryParse(PlayerPrefs.GetString(PrefLastFetch, "0"), out long v) ? v : 0;
                return unix > 0 ? DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime : (DateTime?)null;
            }
        }
        /// <summary>True once a fetch finished this launch (successfully or not).</summary>
        public static bool FirstFetchFinished { get; private set; }

        // ------------------------------------------------------------------ bootstrap

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Enter Play Mode without a domain reload keeps statics; start every play session fresh.
            Instance = null;
            ConfigActivated = null;
            defaults.Clear(); valueTypes.Clear(); active.Clear(); overrides.Clear();
            fetched = null;
            loaded = false;
            hasActivatedRemote = false;
            launchCount = 0;
            firstSession = null;
            LastFetchStatus = "not fetched yet";
            FirstFetchFinished = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Instance != null)
                return;
            GameObject go = new GameObject("FirebaseRemoteConfigManager");
            DontDestroyOnLoad(go);
            go.AddComponent<FirebaseRemoteConfigManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            launchCount = PlayerPrefs.GetInt(PrefLaunchCount, 0) + 1;
            PlayerPrefs.SetInt(PrefLaunchCount, launchCount);

            InitializeRemoteConfig();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>Loads the defaults and the last activated values, applies them, then starts the launch fetch.</summary>
        public void InitializeRemoteConfig()
        {
            EnsureLoaded();
            if (CloudConfig.HasRemoteConfig)
                Log("Firebase initialized.");
            else
                Debug.LogWarning("[RemoteConfig] Firebase app ID / API key missing in CloudConfig; using in-app defaults only. " +
                                 "Run Tools > Jigsaw > Cloud Save > Import google-services.json.");
            Log(hasActivatedRemote ? "Using the last activated values until the fetch finishes." : "Using the in-app default values.");
            RefreshAdConfiguration();
            _ = FetchAndActivate(force: true);
        }

        private static void EnsureLoaded()
        {
            if (loaded)
                return;
            loaded = true;
            SetDefaultValues();
            LoadActivatedValues();
#if UNITY_EDITOR
            // Editor test overrides last until cleared, so startup flags can be tried from the very first frame.
            Dictionary<string, object> saved = CloudJson.ParseObject(UnityEditor.EditorPrefs.GetString(EditorOverridesPref, string.Empty));
            if (saved != null)
                foreach (KeyValuePair<string, object> entry in saved)
                    if (entry.Value is string s)
                        overrides[entry.Key] = s;
#endif
        }

#if UNITY_EDITOR
        private const string EditorOverridesPref = "RC_EditorOverrides";

        private static void SaveEditorOverrides()
        {
            Dictionary<string, object> save = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> entry in overrides)
                save[entry.Key] = entry.Value;
            UnityEditor.EditorPrefs.SetString(EditorOverridesPref, CloudJson.Write(save));
        }
#endif

        // ------------------------------------------------------------------ defaults

        /// <summary>Reads the in-app defaults (parameter values and types) from the bundled Remote Config template.</summary>
        public static void SetDefaultValues()
        {
            defaults.Clear();
            valueTypes.Clear();
            TextAsset file = Resources.Load<TextAsset>(DefaultsResource);
            Dictionary<string, object> template = file != null ? CloudJson.ParseObject(file.text) : null;
            Dictionary<string, object> parameters = CloudJson.Map(template, "parameters");
            if (parameters == null)
            {
                Debug.LogError("[RemoteConfig] Resources/" + DefaultsResource + ".json is missing or invalid; typed fallbacks apply.");
                return;
            }
            foreach (KeyValuePair<string, object> parameter in parameters)
            {
                Dictionary<string, object> definition = parameter.Value as Dictionary<string, object>;
                defaults[parameter.Key] = CloudJson.Str(CloudJson.Map(definition, "defaultValue"), "value");
                valueTypes[parameter.Key] = CloudJson.Str(definition, "valueType", "STRING");
            }
        }

        private static void LoadActivatedValues()
        {
            active.Clear();
            Dictionary<string, object> saved = CloudJson.ParseObject(PlayerPrefs.GetString(PrefActive, string.Empty));
            hasActivatedRemote = saved != null;
            if (saved == null)
                return;
            foreach (KeyValuePair<string, object> entry in saved)
                if (entry.Value is string s)
                    active[entry.Key] = s;
        }

        // ------------------------------------------------------------------ typed access

        public static string GetStringValue(string key, string fallback = "")
        {
            EnsureLoaded();
            if (overrides.TryGetValue(key, out string o)) return o;
            if (active.TryGetValue(key, out string a)) return a;
            if (defaults.TryGetValue(key, out string d)) return d;
            return fallback;
        }

        public static bool GetBooleanValue(string key, bool fallback = false)
        {
            string value = GetStringValue(key, null);
            if (value == null)
                return fallback;
            // Same words the Firebase SDKs accept.
            switch (value.Trim().ToLowerInvariant())
            {
                case "1": case "true": case "t": case "yes": case "y": case "on": return true;
                case "0": case "false": case "f": case "no": case "n": case "off": case "": return false;
                default: return fallback;
            }
        }

        public static float GetFloatValue(string key, float fallback = 0f)
        {
            string value = GetStringValue(key, null);
            return value != null && float.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float f)
                ? f : fallback;
        }

        public static int GetIntegerValue(string key, int fallback = 0)
        {
            string value = GetStringValue(key, null);
            if (value == null)
                return fallback;
            if (long.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long l))
                return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, l));
            return double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)
                ? (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, Math.Floor(d))) : fallback;
        }

        public static ValueSource GetSource(string key)
        {
            EnsureLoaded();
            if (overrides.ContainsKey(key)) return ValueSource.Override;
            return active.ContainsKey(key) ? ValueSource.Remote : ValueSource.Default;
        }

        public static string GetDefaultValue(string key) { EnsureLoaded(); return defaults.TryGetValue(key, out string v) ? v : string.Empty; }
        public static string GetValueType(string key) { EnsureLoaded(); return valueTypes.TryGetValue(key, out string v) ? v : "STRING"; }

        /// <summary>
        /// True during the first launch of a new player (first app start on this device with no level progress).
        /// Decided once per launch: an existing player updating to this build is never "first time".
        /// </summary>
        public static bool IsFirstSession
        {
            get
            {
                if (!firstSession.HasValue)
                {
                    int launches = launchCount > 0 ? launchCount : PlayerPrefs.GetInt(PrefLaunchCount, 1);
                    firstSession = launches <= 1 && GameData.CurrentLevel <= 1;
                }
                return firstSession.Value;
            }
        }

        // ------------------------------------------------------------------ fetch / activate

        /// <summary>Fetches (if due) and activates in one step.</summary>
        public async Task<bool> FetchAndActivate(bool force = false)
        {
            bool ok = await FetchRemoteConfig(force);
            FirstFetchFinished = true;
            if (ok)
                ActivateRemoteConfig();
            return ok;
        }

        /// <summary>
        /// Downloads this app's current values from Firebase. They take effect on <see cref="ActivateRemoteConfig"/>.
        /// Skipped while one is running, before the minimum interval has passed (unless forced at launch), or while
        /// Firebase asked to slow down. On failure the activated (or default) values stay in use.
        /// </summary>
        public async Task<bool> FetchRemoteConfig(bool force = false)
        {
            if (!CloudConfig.HasRemoteConfig || fetchInFlight)
                return false;
            float now = Time.realtimeSinceStartup;
            if (now < backoffUntil)
            {
                LastFetchStatus = "throttled by Firebase; waiting";
                return false;
            }
            if (!force && SecondsSinceLastFetch() < MinimumFetchIntervalSeconds)
                return false;

            fetchInFlight = true;
            try
            {
                string token = await GetInstallationToken(false);
                if (token == null)
                {
                    Fail("Configuration fetch failed. Using cached values. (no installation token)");
                    return false;
                }

                CloudResponse response = await SendFetch(token);
                if (response.code == 401 || response.code == 403)
                {
                    // The installation token was revoked or expired early: get a new one and try once more.
                    token = await GetInstallationToken(true);
                    if (token != null)
                        response = await SendFetch(token);
                }

                if (!response.Ok)
                {
                    if (response.error == CloudError.Busy && response.code == 429)
                        backoffUntil = Time.realtimeSinceStartup + ThrottledBackoffSeconds;
                    Fail("Configuration fetch failed. Using cached values. (" +
                         (response.error == CloudError.Offline ? "offline" : "HTTP " + response.code) + ")");
                    return false;
                }

                string state = CloudJson.Str(response.json, "state");
                Dictionary<string, string> values = new Dictionary<string, string>();
                if (state == "NO_CHANGE")
                {
                    foreach (KeyValuePair<string, string> entry in active)
                        values[entry.Key] = entry.Value;
                }
                else
                {
                    // UPDATE: the published values. NO_TEMPLATE / EMPTY_CONFIG: nothing published, so defaults apply.
                    Dictionary<string, object> entries = CloudJson.Map(response.json, "entries");
                    if (entries != null)
                        foreach (KeyValuePair<string, object> entry in entries)
                            if (entry.Value is string s)
                                values[entry.Key] = s;
                }

                fetched = values;
                string version = CloudJson.Str(response.json, "templateVersion");
                if (version.Length > 0)
                    PlayerPrefs.SetString(PrefTemplateVersion, version);
                PlayerPrefs.SetString(PrefLastFetch, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
                LastFetchStatus = "fetched (" + (state.Length > 0 ? state : "UPDATE") + ")";
                Log("Fetch successful. State " + (state.Length > 0 ? state : "UPDATE") +
                    (state == "NO_TEMPLATE" ? ": nothing is published in the Firebase Console yet; defaults apply." : "."));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Fail("Configuration fetch failed. Using cached values. (" + e.GetType().Name + ")");
                return false;
            }
            finally
            {
                fetchInFlight = false;
            }
        }

        /// <summary>
        /// Makes the last fetched values the active ones, saves them for offline launches and re-applies the ad
        /// configuration. While a full-screen ad is on screen it waits until the ad has closed.
        /// </summary>
        public bool ActivateRemoteConfig()
        {
            if (fetched == null)
                return false;
            if (AdsManagerBase.IsFullscreenAdShowing)
            {
                pendingActivation = true;
                return false;
            }

            pendingActivation = false;
            active.Clear();
            foreach (KeyValuePair<string, string> entry in fetched)
                active[entry.Key] = entry.Value;
            fetched = null;
            hasActivatedRemote = true;

            Dictionary<string, object> save = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> entry in active)
                save[entry.Key] = entry.Value;
            PlayerPrefs.SetString(PrefActive, CloudJson.Write(save));
            PlayerPrefs.Save();

            Log("Configuration activated.");
            RefreshAdConfiguration();
            ConfigActivated?.Invoke();
            return true;
        }

        private bool pendingActivation;

        /// <summary>Pushes the current values to the ads manager and logs the resulting ad configuration.</summary>
        public static void RefreshAdConfiguration()
        {
            EnsureLoaded();
            // Remote Config's part only: the ads manager adds the Remove Ads purchase itself.
            AdsManagerBase.SetRemoteAdFlags(
                RemoteAdConfig.BannerEnabled,
                RemoteAdConfig.RemoteInterstitialAllowed,
                RemoteAdConfig.RemoteAppOpenAllowed,
                RemoteAdConfig.StartingAdFlowEnabled && RemoteAdConfig.StartNativeEnabled);

            Log("Interstitial enabled: " + Lower(RemoteAdConfig.InterstitialEnabled) + ".");
            Log("Interstitial interval: " + RemoteAdConfig.InterstitialIntervalSeconds.ToString(CultureInfo.InvariantCulture) + ".");
            Log("App Open enabled: " + Lower(RemoteAdConfig.AppOpenEnabled) + ".");
            Log("Banner enabled: " + Lower(RemoteAdConfig.BannerEnabled) + ".");
            Log("Start native enabled: " + Lower(RemoteAdConfig.StartNativeEnabled) + ".");
            if (VerboseLogs)
            {
                foreach (string key in Keys.All)
                    Log("  " + key + " = " + GetStringValue(key) + " (" + GetSource(key).ToString().ToLowerInvariant() + ")");
                Log("  first session: " + Lower(IsFirstSession));
            }
        }

        // ------------------------------------------------------------------ lifecycle triggers

        private void Update()
        {
            if (pendingActivation && !AdsManagerBase.IsFullscreenAdShowing)
                ActivateRemoteConfig();

            if (fetchWhenGameplayEnds && !GameplaySession.IsActive)
            {
                fetchWhenGameplayEnds = false;
                _ = FetchAndActivate();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                return;
            // Back from the background: refresh if due, but never in the middle of a level.
            if (GameplaySession.IsActive)
                fetchWhenGameplayEnds = SecondsSinceLastFetch() >= MinimumFetchIntervalSeconds;
            else
                _ = FetchAndActivate();
        }

        private static double SecondsSinceLastFetch()
        {
            DateTime? last = LastFetchUtc;
            return last.HasValue ? (DateTime.UtcNow - last.Value).TotalSeconds : double.MaxValue;
        }

        // ------------------------------------------------------------------ Firebase REST

        private static async Task<CloudResponse> SendFetch(string installationToken)
        {
            Dictionary<string, object> body = new Dictionary<string, object>
            {
                ["appInstanceId"] = PlayerPrefs.GetString(PrefFid, string.Empty),
                ["appInstanceIdToken"] = installationToken,
                ["appId"] = CloudConfig.FirebaseAppId,
                ["sdkVersion"] = SdkVersion,
                ["appVersion"] = Application.version,
                ["languageCode"] = CultureInfo.CurrentCulture.Name.Length > 0 ? CultureInfo.CurrentCulture.Name : "en",
                ["platformVersion"] = SystemInfo.operatingSystem,
            };
            string url = CloudConfig.RemoteConfigFetchUrl + "?key=" + CloudConfig.FirebaseApiKey;
            return await CloudHttp.Send("POST", url, CloudJson.Write(body), "application/json", null);
        }

        /// <summary>A valid Firebase Installations auth token, registering this installation the first time.</summary>
        private static async Task<string> GetInstallationToken(bool forceRefresh)
        {
            string fid = PlayerPrefs.GetString(PrefFid, string.Empty);
            string refresh = PlayerPrefs.GetString(PrefRefreshToken, string.Empty);
            string auth = PlayerPrefs.GetString(PrefAuthToken, string.Empty);
            long expires = long.TryParse(PlayerPrefs.GetString(PrefAuthExpires, "0"), out long e) ? e : 0;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            if (!forceRefresh && fid.Length > 0 && auth.Length > 0 && expires - now > 3600)
                return auth;

            Dictionary<string, string> headers = new Dictionary<string, string>
            {
                ["x-goog-api-key"] = CloudConfig.FirebaseApiKey
            };

            if (fid.Length > 0 && refresh.Length > 0)
            {
                headers["Authorization"] = "FIS_v2 " + refresh;
                Dictionary<string, object> body = new Dictionary<string, object>
                {
                    ["installation"] = new Dictionary<string, object> { ["sdkVersion"] = SdkVersion, ["appId"] = CloudConfig.FirebaseAppId }
                };
                CloudResponse renewed = await CloudHttp.Send("POST",
                    CloudConfig.InstallationsUrl + "/" + fid + "/authTokens:generate",
                    CloudJson.Write(body), "application/json", null, headers);
                if (renewed.Ok && SaveAuthToken(renewed.json))
                    return PlayerPrefs.GetString(PrefAuthToken);
                if (renewed.error == CloudError.Offline)
                    return auth.Length > 0 ? auth : null;
                headers.Remove("Authorization");
                // 401 / 404: this installation is gone; register a new one below.
            }

            string newFid = NewFid();
            Dictionary<string, object> register = new Dictionary<string, object>
            {
                ["fid"] = newFid,
                ["appId"] = CloudConfig.FirebaseAppId,
                ["authVersion"] = "FIS_v2",
                ["sdkVersion"] = SdkVersion,
            };
            CloudResponse created = await CloudHttp.Send("POST", CloudConfig.InstallationsUrl,
                CloudJson.Write(register), "application/json", null, headers);
            if (!created.Ok)
                return null;

            PlayerPrefs.SetString(PrefFid, CloudJson.Str(created.json, "fid", newFid));
            PlayerPrefs.SetString(PrefRefreshToken, CloudJson.Str(created.json, "refreshToken"));
            return SaveAuthToken(CloudJson.Map(created.json, "authToken")) ? PlayerPrefs.GetString(PrefAuthToken) : null;
        }

        private static bool SaveAuthToken(Dictionary<string, object> authToken)
        {
            string token = CloudJson.Str(authToken, "token");
            if (token.Length == 0)
                return false;
            string expiresIn = CloudJson.Str(authToken, "expiresIn", "3600s").TrimEnd('s');
            long seconds = long.TryParse(expiresIn, NumberStyles.Integer, CultureInfo.InvariantCulture, out long s) ? s : 3600;
            PlayerPrefs.SetString(PrefAuthToken, token);
            PlayerPrefs.SetString(PrefAuthExpires,
                (DateTimeOffset.UtcNow.ToUnixTimeSeconds() + seconds).ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>A Firebase installation ID: 17 random bytes, first 4 bits 0111, base64url, 22 characters.</summary>
        private static string NewFid()
        {
            byte[] bytes = new byte[17];
            using (System.Security.Cryptography.RandomNumberGenerator rng = System.Security.Cryptography.RandomNumberGenerator.Create())
                rng.GetBytes(bytes);
            bytes[0] = (byte)(0x70 | (bytes[0] & 0x0F));
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=').Substring(0, 22);
        }

        // ------------------------------------------------------------------ debug overrides (never in release builds)

        /// <summary>Editor / development builds: forces a value locally (null clears it). Ignored in release builds.</summary>
        public static void SetDebugOverride(string key, string value)
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
                return;
            EnsureLoaded();
            if (value == null)
                overrides.Remove(key);
            else
                overrides[key] = value;
#if UNITY_EDITOR
            SaveEditorOverrides();
#endif
            RefreshAdConfiguration();
            ConfigActivated?.Invoke();
        }

        public static void ClearDebugOverrides()
        {
            overrides.Clear();
#if UNITY_EDITOR
            SaveEditorOverrides();
#endif
            RefreshAdConfiguration();
            ConfigActivated?.Invoke();
        }

        /// <summary>Editor tools: forgets activated values and fetch state, as on a fresh install.</summary>
        public static void ClearSavedState()
        {
            foreach (string pref in new[] { PrefActive, PrefTemplateVersion, PrefLastFetch })
                PlayerPrefs.DeleteKey(pref);
            active.Clear();
            fetched = null;
            hasActivatedRemote = false;
            RefreshAdConfiguration();
            ConfigActivated?.Invoke();
        }

        // ------------------------------------------------------------------ logging

        /// <summary>Per-parameter values are logged in the Editor and development builds only.</summary>
        private static bool VerboseLogs => Application.isEditor || Debug.isDebugBuild;

        private static void Log(string message) => Debug.Log("[RemoteConfig] " + message);

        private static void Fail(string message)
        {
            LastFetchStatus = message;
            Debug.LogWarning("[RemoteConfig] " + message);
        }

        private static string Lower(bool value) => value ? "true" : "false";
    }
}
