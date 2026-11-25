using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using TheVayuputra.Core;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The one place that decides when an App Open ad shows:
    ///  - when the player returns to the app from the background, on any menu, screen or popup;
    ///  - once on launch, when the home screen first appears (optional);
    ///  - never while in the play area (<see cref="GameplaySession"/>), during a loading / scene transition, while
    ///    another full-screen ad is open, or right after one closed (closing an ad also "resumes" the app).
    /// Resume is detected with the SDK's AppStateEventNotifier, a single foreground signal (no duplicate ads from
    /// OnApplicationPause + OnApplicationFocus). Rewarded, interstitial and banner ads are not touched.
    /// </summary>
    public sealed class AppOpenAdController : MonoBehaviour
    {
        [Tooltip("Show one App Open ad when the home screen first appears after launch.")]
        [SerializeField] private bool showOnLaunch = true;
        [Tooltip("Ignore very short trips to the background (system dialogs, notification shade).")]
        [SerializeField] private float minBackgroundSeconds = 2f;
        [Tooltip("Quiet period after any full-screen ad closes.")]
        [SerializeField] private float secondsAfterOtherAd = 30f;
        [Tooltip("Minimum time between two App Open ads.")]
        [SerializeField] private float secondsBetweenAppOpen = 30f;

        private static AppOpenAdController instance;
        private float backgroundedAt = -1f;
        private bool adWasOpenWhenBackgrounded;
        private bool launchAdDone;
        private float lastShownAt = float.NegativeInfinity;
        private bool pendingShow;
        private float pendingUntil;

        public static string LastDecision { get; private set; } = "none";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null)
                return;
            GameObject go = new GameObject("AppOpenAdController");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AppOpenAdController>();
        }

        private void OnEnable()
        {
            AppStateEventNotifier.AppStateChanged += OnAppStateChanged;
        }

        private void OnDisable()
        {
            AppStateEventNotifier.AppStateChanged -= OnAppStateChanged;
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

#if UNITY_EDITOR
        // The SDK's app-state notifier only reports on devices; in the editor, pausing play mode stands in for it.
        private void OnApplicationPause(bool paused)
        {
            OnAppStateChanged(paused ? AppState.Background : AppState.Foreground);
        }

        /// <summary>Editor testing: behave as if the app went to the background and came back.</summary>
        public static void SimulateResume(float secondsAway = 5f)
        {
            if (instance == null)
                return;
            instance.OnAppStateChanged(AppState.Background);
            instance.backgroundedAt -= secondsAway;
            instance.OnAppStateChanged(AppState.Foreground);
        }
#endif

        // ------------------------------------------------------------------ lifecycle

        private void OnAppStateChanged(AppState state)
        {
            if (state == AppState.Background)
            {
                backgroundedAt = Time.realtimeSinceStartup;
                // Opening a full-screen ad sends the app to the background too; its return must not trigger another.
                adWasOpenWhenBackgrounded = AdsManagerBase.IsFullscreenAdShowing;
                return;
            }

            if (backgroundedAt < 0f)
                return;
            float away = Time.realtimeSinceStartup - backgroundedAt;
            backgroundedAt = -1f;

            if (adWasOpenWhenBackgrounded)
            {
                LastDecision = "skip: returning from an ad";
                return;
            }
            if (away < minBackgroundSeconds)
            {
                LastDecision = "skip: background too short";
                return;
            }
            // Show on the next frames, once the app is fully in the foreground again.
            Request(1.5f);
        }

        private void Update()
        {
            if (showOnLaunch && !launchAdDone && IsHomeReady())
            {
                launchAdDone = true;
                Request(3f);
            }

            if (!pendingShow)
                return;
            if (Time.realtimeSinceStartup > pendingUntil)
            {
                pendingShow = false;
                return;
            }
            if (Time.frameCount % 5 == 0)
                TryShow();
        }

        private void Request(float window)
        {
            pendingShow = true;
            pendingUntil = Time.realtimeSinceStartup + window;
            TryShow();
        }

        // ------------------------------------------------------------------ decision

        private void TryShow()
        {
            string reason = BlockReason();
            if (reason != null)
            {
                LastDecision = "skip: " + reason;
                // Gameplay / ad blocks are final for this resume; a loading transition may finish within the window.
                if (reason != "loading transition")
                    pendingShow = false;
                return;
            }

            AdsManagerBase ads = AdsManagerBase.Instance as AdsManagerBase;
            if (ads == null || !ads.IsReadyAppOpen())
            {
                // Not loaded yet: the SDK preloads one now; nothing is shown this time.
                LastDecision = "skip: no ad loaded";
                pendingShow = false;
                return;
            }

            pendingShow = false;
            lastShownAt = Time.realtimeSinceStartup;
            LastDecision = "shown";
            ads.ShowAppOpen();
        }

        /// <summary>Why an App Open ad must not show right now (null = it may).</summary>
        private string BlockReason()
        {
            if (GameplaySession.IsActive)
                return "in gameplay";
            if (AdsManagerBase.IsFullscreenAdShowing)
                return "another ad is open";
            float now = Time.realtimeSinceStartup;
            if (now - AdsManagerBase.LastFullscreenClosedAt < secondsAfterOtherAd)
                return "an ad closed moments ago";
            if (now - lastShownAt < secondsBetweenAppOpen)
                return "frequency cap";
            LoadingScreenController loading = LoadingScreenController.Instance;
            if ((loading != null && loading.IsVisible) || (ScenceHandler.Instance != null && ScenceHandler.Instance.IsLoading))
                return "loading transition";
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "StartScene")
                return "startup screen";
            return null;
        }

        private static bool IsHomeReady()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu" || GameplaySession.IsActive)
                return false;
            LoadingScreenController loading = LoadingScreenController.Instance;
            return loading == null || !loading.IsVisible;
        }
    }
}
