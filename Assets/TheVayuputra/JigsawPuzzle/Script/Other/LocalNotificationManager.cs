using System;
using System.Collections;
using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using JigsawPuzzleGame.Cloud;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Three daily local reminders at 10:00, 12:00 and 19:00 device time (Android alarms through the CloudSave plugin:
    /// they fire with the game closed or the phone locked, and are not shown while the game is on screen).
    /// On by default; the Settings toggle turns all three on or off together. The Android 13+ permission is asked once,
    /// the first time the player reaches the home screen, and again only when the player turns reminders on.
    /// </summary>
    public sealed class LocalNotificationManager : MonoBehaviour
    {
        public enum Status { On, Off, Blocked }

        private struct Slot
        {
            public int id, hour, minute;
            public Slot(int id, int hour, int minute) { this.id = id; this.hour = hour; this.minute = minute; }
        }

        // Unique ids: also the Android notification and alarm ids.
        private static readonly Slot[] Slots = { new Slot(101, 10, 0), new Slot(102, 12, 0), new Slot(103, 19, 0) };

        private const string PrefEnabled = "daily_notifications_enabled";
        private const string PrefAsked = "daily_notifications_asked";
        private const string PostPermission = "android.permission.POST_NOTIFICATIONS";
        private const string Plugin = "com.playcity.cloudsave.DailyNotifications";

        public static LocalNotificationManager Instance { get; private set; }

        /// <summary>Raised when the on/off choice or the system permission changes (Settings shows it).</summary>
        public static event Action Changed;

        /// <summary>The player's own choice (Settings toggle); the system may still block notifications.</summary>
        public static bool PlayerEnabled
        {
            get => PlayerPrefs.GetInt(PrefEnabled, 1) == 1;
            private set { PlayerPrefs.SetInt(PrefEnabled, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static Status CurrentStatus => !PlayerEnabled ? Status.Off : SystemAllows() ? Status.On : Status.Blocked;

        private bool lastSystemAllows;
        private float requestedAt = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null)
                return;
            GameObject go = new GameObject("LocalNotificationManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LocalNotificationManager>();
        }

        // ------------------------------------------------------------------ lifecycle

        private void Start()
        {
            CallPlugin("init");
            lastSystemAllows = SystemAllows();
            // Every launch refreshes the schedule (and its texts) without creating duplicates.
            RescheduleNotifications();
            HandleNotificationOpened();
            SceneManager.sceneLoaded += OnSceneLoaded;
            LanguageManager.Changed += OnLanguageChanged;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            LanguageManager.Changed -= OnLanguageChanged;
            if (Instance == this)
                Instance = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                return;
            // Back from the background: a reminder tap, or a permission changed in system settings.
            HandleNotificationOpened();
            bool allows = SystemAllows();
            if (allows != lastSystemAllows)
            {
                lastSystemAllows = allows;
                if (allows && PlayerEnabled)
                    ScheduleDailyNotifications();
                Changed?.Invoke();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Ask once, the first time the player reaches the home screen (never during play or the loading screen).
            if (scene.name == "MainMenu" && PlayerEnabled && PlayerPrefs.GetInt(PrefAsked, 0) == 0 && NeedsPermission())
                StartCoroutine(AskOnceOnHome());
        }

        private void OnLanguageChanged()
        {
            if (PlayerEnabled)
                ScheduleDailyNotifications(); // reminders in the new language
        }

        private IEnumerator AskOnceOnHome()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            // Never on top of the launch App Open ad or its loading screen: wait until that sequence is over.
            float waitUntil = Time.realtimeSinceStartup + 60f;
            while ((AppOpenAdController.IsBusy || TheVayuputra.Core.AdsManagerBase.IsFullscreenAdShowing) &&
                   Time.realtimeSinceStartup < waitUntil)
                yield return null;
            if (AppOpenAdController.IsBusy || TheVayuputra.Core.AdsManagerBase.IsFullscreenAdShowing)
                yield break; // ask on a later visit instead
            yield return new WaitForSecondsRealtime(1f);
            if (SceneManager.GetActiveScene().name != "MainMenu" || PlayerPrefs.GetInt(PrefAsked, 0) == 1)
                yield break;
            PlayerPrefs.SetInt(PrefAsked, 1);
            PlayerPrefs.Save();
            RequestNotificationPermission(null);
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Arms all three daily reminders (replacing any earlier schedule).</summary>
        public void ScheduleDailyNotifications()
        {
            bool ok = CallPlugin("schedule", BuildConfig());
            Debug.Log("[Notifications] Daily reminders scheduled: " + ok + " " + Describe());
        }

        /// <summary>Cancels every scheduled reminder and removes any that is showing.</summary>
        public void CancelAllNotifications()
        {
            CallPlugin("cancelAll");
            Debug.Log("[Notifications] Daily reminders cancelled");
        }

        /// <summary>Applies the player's choice: schedules when on, cancels when off.</summary>
        public void RescheduleNotifications()
        {
            if (PlayerEnabled)
                ScheduleDailyNotifications();
            else
                CancelAllNotifications();
        }

        /// <summary>Asks for the Android 13+ permission. <paramref name="done"/> gets whether notifications may be shown.</summary>
        public void RequestNotificationPermission(Action<bool> done)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!NeedsPermission())
            {
                done?.Invoke(SystemAllows());
                return;
            }
            requestedAt = Time.realtimeSinceStartup;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ =>
            {
                lastSystemAllows = SystemAllows();
                if (PlayerEnabled)
                    ScheduleDailyNotifications();
                Changed?.Invoke();
                done?.Invoke(true);
            };
            callbacks.PermissionDenied += _ =>
            {
                Changed?.Invoke();
                done?.Invoke(false);
            };
            Permission.RequestUserPermission(PostPermission, callbacks);
#else
            done?.Invoke(SystemAllows());
#endif
        }

        /// <summary>
        /// A reminder was tapped: the game is already open on the existing session (Android brings the same copy
        /// forward). On the home scene it switches to the Home tab; a level in progress is left as it is.
        /// </summary>
        public void HandleNotificationOpened()
        {
            int slot = CallPluginInt("consumeOpened");
            if (slot == 0)
                return;
            Debug.Log("[Notifications] Opened from reminder " + slot);
            if (SceneManager.GetActiveScene().name == "MainMenu" && AppNavigator.Instance != null)
                AppNavigator.Instance.GoTo(AppScreenId.Home);
            // StartScene continues to Home by itself; Gameplay keeps the player's puzzle.
        }

        // ------------------------------------------------------------------ Settings toggle

        /// <summary>
        /// Settings toggle: turns the three reminders off, or on (asking for the permission, or opening the system
        /// page when Android will no longer ask). <paramref name="toast"/> gets a localization key to show.
        /// </summary>
        public static void Toggle(Action<string> toast)
        {
            if (Instance == null)
                return;
            if (PlayerEnabled && SystemAllows())
            {
                PlayerEnabled = false;
                Instance.CancelAllNotifications();
                Changed?.Invoke();
                toast?.Invoke("notifications_off");
                return;
            }

            PlayerEnabled = true;
            Instance.ScheduleDailyNotifications();
            Changed?.Invoke();
            if (SystemAllows())
            {
                toast?.Invoke("notifications_on");
                return;
            }

            Instance.RequestNotificationPermission(granted =>
            {
                if (granted)
                {
                    toast?.Invoke("notifications_on");
                    return;
                }
                // Denied without a dialog (Android stopped asking, or notifications are off in system settings):
                // send the player to the app's notification page.
                if (Time.realtimeSinceStartup - Instance.requestedAt < 0.6f || !NeedsPermission())
                    CallPlugin("openSystemSettings");
                toast?.Invoke("notifications_blocked");
            });
        }

        // ------------------------------------------------------------------ helpers

        private static string BuildConfig()
        {
            int lang = Mathf.Clamp(LanguageManager.Index, 0, NotificationMessages.Table.Length - 1);
            var slots = new List<object>();
            for (int i = 0; i < Slots.Length; i++)
            {
                var messages = new List<object>();
                foreach (string[] m in NotificationMessages.Table[lang][i])
                    messages.Add(new List<object> { m[0], m[1] });
                slots.Add(new Dictionary<string, object>
                {
                    ["id"] = (long)Slots[i].id, ["hour"] = (long)Slots[i].hour, ["minute"] = (long)Slots[i].minute,
                    ["messages"] = messages,
                });
            }
            return CloudJson.Write(new Dictionary<string, object>
            {
                ["channelName"] = LanguageManager.T("notifications_channel"),
                ["channelDescription"] = LanguageManager.T("notifications_channel_info"),
                ["slots"] = slots,
            });
        }

        /// <summary>Next planned time of each reminder, for logs and checks.</summary>
        public static string Describe()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string json = CallPluginString("describe");
            var parsed = CloudJson.ParseObject(json);
            var parts = new List<string>();
            foreach (Slot s in Slots)
            {
                long ms = CloudJson.Long(parsed, s.id.ToString());
                parts.Add(s.id + "=" + (ms > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("ddd HH:mm") : "none"));
            }
            return string.Join(", ", parts);
#else
            return "editor: 10:00, 12:00, 19:00 (" + (PlayerEnabled ? "on" : "off") + ")";
#endif
        }

        private static bool NeedsPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    if (version.GetStatic<int>("SDK_INT") < 33)
                        return false;
            }
            catch (AndroidJavaException)
            {
                return false;
            }
            return !Permission.HasUserAuthorizedPermission(PostPermission);
#else
            return false;
#endif
        }

        private static bool SystemAllows()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var java = new AndroidJavaClass(Plugin))
                    return java.CallStatic<bool>("systemAllows", activity);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[Notifications] " + e.Message);
                return false;
            }
#else
            return true;
#endif
        }

        private static bool CallPlugin(string method, params object[] extra)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var java = new AndroidJavaClass(Plugin))
                {
                    var args = new object[extra.Length + 1];
                    args[0] = activity;
                    extra.CopyTo(args, 1);
                    if (method == "schedule")
                        return java.CallStatic<bool>(method, args);
                    java.CallStatic(method, args);
                    return true;
                }
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[Notifications] " + method + ": " + e.Message);
                return false;
            }
#else
            return false;
#endif
        }

        private static int CallPluginInt(string method)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var java = new AndroidJavaClass(Plugin))
                    return java.CallStatic<int>(method, activity);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[Notifications] " + method + ": " + e.Message);
            }
#endif
            return 0;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string CallPluginString(string method)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var java = new AndroidJavaClass(Plugin))
                    return java.CallStatic<string>(method, activity);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[Notifications] " + method + ": " + e.Message);
                return "{}";
            }
        }
#endif
    }
}
