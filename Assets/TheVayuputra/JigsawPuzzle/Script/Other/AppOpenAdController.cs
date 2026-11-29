using System.Collections;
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
    /// The ad never appears directly: the "Loading Advertisement..." screen (the launch screen's look) comes first,
    /// the ad shows over it, and the screen fades away when the ad closes, leaving the player where they were.
    /// A small state machine (Idle -> Preparing -> Showing -> Closing) keeps it to one ad and one loading screen.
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
        [Tooltip("How long the Loading Advertisement screen shows before the ad (never less, so it does not flash).")]
        [SerializeField] private float loadingScreenSeconds = 1.2f;
        [Tooltip("Longest wait for an ad that is still loading; then the screen closes and play continues.")]
        [SerializeField] private float adLoadTimeoutSeconds = 4f;

        private enum Flow { Idle, Preparing, Showing, Closing }
        private Flow flow = Flow.Idle;
        public static bool IsBusy => instance != null && instance.flow != Flow.Idle;

        private static AppOpenAdController instance;
        // Google Mobile Ads 11.7+ reports app state changes on an Android thread, where Unity's clock and objects
        // must not be touched: the event only records the moment (thread-safe clock) and the return is handled on
        // Unity's main thread in Update.
        private static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        private long backgroundedAtMs = -1;
        private volatile bool adWasOpenWhenBackgrounded;
        private volatile bool resumePending;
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
            instance.backgroundedAtMs -= (long)(secondsAway * 1000f);
            instance.OnAppStateChanged(AppState.Foreground);
        }
#endif

        // ------------------------------------------------------------------ lifecycle

        // May run on an Android thread: no Unity API here.
        private void OnAppStateChanged(AppState state)
        {
            if (state == AppState.Foreground)
            {
                resumePending = true; // handled on the main thread in Update
                return;
            }
            if (state == AppState.Background)
            {
                System.Threading.Interlocked.Exchange(ref backgroundedAtMs, clock.ElapsedMilliseconds);
                // Opening a full-screen ad sends the app to the background too; its return must not trigger another.
                adWasOpenWhenBackgrounded = AdsManagerBase.IsFullscreenAdShowing;
            }
        }

        /// <summary>The app came back from the background (one SDK signal per return).</summary>
        private void OnApplicationResumed()
        {
            long since = System.Threading.Interlocked.Exchange(ref backgroundedAtMs, -1);
            if (since < 0)
                return;
            float away = (clock.ElapsedMilliseconds - since) / 1000f;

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
            if (resumePending)
            {
                resumePending = false;
                OnApplicationResumed();
            }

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
            if (flow != Flow.Idle)
            {
                // Already preparing or showing one: never a second ad or loading screen.
                pendingShow = false;
                return;
            }
            string reason = CheckAppOpenAdEligibility();
            if (reason != null)
            {
                LastDecision = "skip: " + reason;
                // Gameplay / ad blocks are final for this resume; a loading transition may finish within the window.
                if (reason != "loading transition")
                    pendingShow = false;
                return;
            }

            AdsManagerBase ads = AdsManagerBase.Instance as AdsManagerBase;
            // IsReadyAppOpen also starts a request when none is loaded or loading.
            if (ads == null || (!ads.IsReadyAppOpen() && !ads.IsAppOpenLoading))
            {
                // Nothing loaded or on its way: no loading screen, the player just continues.
                LastDecision = "skip: no ad loaded";
                pendingShow = false;
                return;
            }

            pendingShow = false;
            StartCoroutine(RunAdSequence(ads));
        }

        // ------------------------------------------------------------------ sequence

        private IEnumerator RunAdSequence(AdsManagerBase ads)
        {
            flow = Flow.Preparing;
            LastDecision = "preparing";
            float start = Time.realtimeSinceStartup;
            LoadingScreenController loading = ShowAdLoadingScreen();

            bool ready = false;
            yield return WaitForAppOpenAdReady(ads, loading, start, r => ready = r);
            while (Time.realtimeSinceStartup - start < loadingScreenSeconds)
                yield return null;

            // The player cannot act behind the screen, but another full-screen ad could have opened meanwhile.
            if (!ready || AdsManagerBase.IsFullscreenAdShowing)
            {
                LastDecision = ready ? "skip: another ad is open" : "skip: ad not ready in time";
                yield return RestorePreviousGameState(loading);
                yield break;
            }

            loading.SetProgress(1f);
            yield return new WaitForSecondsRealtime(0.15f);
            bool closed = false;
            flow = Flow.Showing;
            if (DisplayAppOpenAd(ads, () => closed = true))
            {
                // Wait for the ad to close; if the SDK never reports it, the shared tracker still does.
                float shownAt = Time.realtimeSinceStartup;
                while (!closed && (AdsManagerBase.IsFullscreenAdShowing || Time.realtimeSinceStartup - shownAt < 1f))
                    yield return null;
            }
            yield return RestorePreviousGameState(loading);
        }

        private LoadingScreenController ShowAdLoadingScreen()
        {
            LoadingScreenController loading = LoadingScreenController.Ensure();
            loading.Show(LoadingKind.Advertisement, false, LanguageManager.T("ad_loading"));
            loading.ShowHint(LanguageManager.T("ad_preparing"), false, true);
            loading.SetProgress(0.35f);
            return loading;
        }

        /// <summary>Waits while a requested ad is still loading, up to the timeout. Reports whether one is ready.</summary>
        private IEnumerator WaitForAppOpenAdReady(AdsManagerBase ads, LoadingScreenController loading, float start,
            System.Action<bool> result)
        {
            while (ads.IsAppOpenLoading && Time.realtimeSinceStartup - start < adLoadTimeoutSeconds)
            {
                loading.SetProgress(Mathf.Lerp(0.35f, 0.85f,
                    (Time.realtimeSinceStartup - start) / adLoadTimeoutSeconds));
                yield return null;
            }
            loading.SetProgress(0.9f);
            // Asked once: when the request failed this starts a single new one for next time, never a loop.
            result(!ads.IsAppOpenLoading && ads.IsReadyAppOpen());
        }

        private bool DisplayAppOpenAd(AdsManagerBase ads, System.Action onClosed)
        {
            lastShownAt = Time.realtimeSinceStartup;
            bool shown = ads.ShowAppOpen(onClosed);
            LastDecision = shown ? "shown" : "skip: ad failed to show";
            return shown;
        }

        /// <summary>Fades the loading screen out over the screen the player left; nothing else is touched.</summary>
        private IEnumerator RestorePreviousGameState(LoadingScreenController loading)
        {
            flow = Flow.Closing;
            yield return HideAdLoadingScreen(loading);
            flow = Flow.Idle;
        }

        private static IEnumerator HideAdLoadingScreen(LoadingScreenController loading)
        {
            if (loading != null && loading.IsVisible && loading.CurrentKind == LoadingKind.Advertisement)
                yield return loading.FadeOut();
        }

        /// <summary>Why an App Open ad must not show right now (null = it may).</summary>
        private string CheckAppOpenAdEligibility()
        {
            // Remote Config: "appOpen_ad" (global) and "firsttime_AppOpen_ad" (a new player's first launch).
            string remoteBlock = RemoteAdConfig.AppOpenBlockReason;
            if (remoteBlock != null)
                return remoteBlock;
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
