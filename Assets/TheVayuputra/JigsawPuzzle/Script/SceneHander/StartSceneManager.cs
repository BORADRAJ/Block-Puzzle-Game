using JigsawPuzzleGame;
using System;
using System.Collections;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Startup flow: (optional splash, off by default) -> animated loading screen with native ad -> START -> second loading screen ->
/// level selection (MainMenu scene). Uses the shared LoadingScreenController and the existing ads manager.
/// </summary>
public class StartSceneManager : MonoBehaviour
{
    public StartSceneHandler startSceneHandler;
    [Tooltip("Show the PlayCity splash image before the loading screen. Off: startup opens the loading screen directly.")]
    [SerializeField] private bool showSplash = false;
    [SerializeField, Min(0f)] private float splashDuration = 1.5f;

    [Header("Native Ad")]
    [Tooltip("Maximum time to wait for the native ad callback before continuing without it.")]
    [SerializeField, Min(1f)] private float nativeAdTimeoutSeconds = 25f;
    [Tooltip("Seconds to let the ad SDK finish initializing before this screen starts its own request.")]
    [SerializeField, Min(0f)] private float adInitGraceSeconds = 4f;

    // The game-start interstitial, the native ad and their waiting time are controlled by Remote Config
    // (start_intertitial_ad, starting_ad_flow, waitTimeInSec): see RemoteAdConfig.

    /// <summary>Longest wait at launch for this launch's Remote Config fetch before the ad decisions are made.</summary>
    private const float RemoteConfigWaitSeconds = 3f;

    private GameObject startupCanvas;
    private bool isStarting;
    private bool startPressed;

    // Native ad outcome, captured from the real SDK callbacks.
    private bool adResolved;
    private bool adLoaded;
    private string adFailure;
    private IAdsManager subscribedAds;
    private bool ignoreSdkEvents; // editor test modes only

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        StartCoroutine(RunStartupFlow());
    }

    private void OnDestroy()
    {
        UnsubscribeAds();
    }

    private IEnumerator RunStartupFlow()
    {
        // The legacy progress UI remains in the scene for compatibility, but this controller owns the sequence.
        if (startSceneHandler != null)
            startSceneHandler.gameObject.SetActive(false);

        EnsureAdsManager();
        SubscribeAds();

        // Step 1 - the PlayCity splash screen is no longer shown: go straight to the loading screen
        // with the native ad slot. (Set showSplash to bring it back.)
        if (showSplash)
        {
            CreateStartupCanvas();
            CreateFullscreenImage("SplashBackground", "SplashScreen");
            yield return new WaitForSecondsRealtime(splashDuration);
        }

        // Step 2 - loading screen with the native ad slot (laid out from the last known Remote Config).
        LoadingScreenController loading = LoadingScreenController.Ensure();
        bool slotShown = RemoteAdConfig.StartupNativeAdAllowed;
        loading.Show(LoadingKind.Startup, slotShown, "Loading...");
        if (startupCanvas != null)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            Destroy(startupCanvas);
        }

        // Give this launch's Remote Config fetch a moment, so Console changes apply right away.
        float configWait = 0f;
        while (!FirebaseRemoteConfigManager.FirstFetchFinished && configWait < RemoteConfigWaitSeconds)
        {
            configWait += Time.unscaledDeltaTime;
            yield return null;
        }

        // Step 3 - Remote Config "starting_ad_flow": wait for the real ad callback (success / failure / timeout),
        // or skip the native ad entirely.
        if (RemoteAdConfig.StartupNativeAdAllowed)
        {
            if (!slotShown)
                loading.Show(LoadingKind.Startup, true, "Loading..."); // the fetch just turned the flow on
            yield return WaitForNativeAd(loading);
        }
        else
        {
            Debug.Log("[Startup] Startup ad flow is off (starting_ad_flow = false): no native ad.");
            adResolved = true;
            adLoaded = false;
        }

        // No ad to show (failure or timeout): drop the empty slot so the screen still looks complete.
        if (!adLoaded)
            loading.UseCompactLayout();

        // Finish the bar, then offer START.
        loading.SetMessage(adLoaded ? "Ready to play!" : "Ready!", false);
        loading.SetProgress(1f);
        while (loading.DisplayedProgress < 0.995f)
            yield return null;

        startPressed = false;
        loading.ShowStartButton(() => startPressed = true);
        while (!startPressed)
            yield return null;

        // Step 4 - START tapped: hide the ad and run the second loading sequence.
        isStarting = true;
        UnsubscribeAds();
        AdsManagerBase.Instance?.HideNativeOverlay();

        // Remote Config "start_intertitial_ad" (with "starting_ad_flow", "intertitial_ad_show" and the first-launch
        // rule): the game-start interstitial, behind this loading screen.
        if (RemoteAdConfig.StartupInterstitialAllowed)
            yield return ShowStartInterstitial(loading);
        else
            Debug.Log("[Startup] Game-start interstitial off by Remote Config.");

        // The ad is gone once Play is tapped: collapse its slot so the logo settles into the centre.
        loading.UseCompactLayout();
        loading.ResetProgress();
        loading.SetMessage(LoadingHints.MessageFor(LoadingKind.GameStart));
        loading.ShowHint(LoadingHints.NextHint());

        // MainMenu initializes the persistent game managers and presents the home screen. A failed request is
        // retried a few times instead of leaving the player on a frozen screen.
        AsyncOperation operation = null;
        for (int attempt = 0; attempt < 3 && operation == null; attempt++)
        {
            if (attempt > 0)
            {
                Debug.LogWarning("[Startup] MainMenu load request failed; retrying (" + attempt + ").");
                loading.SetMessage("Retrying...");
                yield return new WaitForSecondsRealtime(1f);
            }
            operation = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        }

        if (operation == null)
        {
            Debug.LogError("[Startup] MainMenu could not be loaded. Is it in Build Settings?");
            loading.SetMessage("Unable to load. Please restart the game.", false);
            yield break;
        }

        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
        {
            loading.SetProgress(operation.progress / 0.9f * 0.85f);
            yield return null;
        }

        loading.SetProgress(0.9f);
        operation.allowSceneActivation = true;
        while (!operation.isDone)
            yield return null;

        for (int i = 0; i < 3; i++)
            yield return null;

        yield return loading.Dismiss();
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ native ad

    /// <summary>
    /// After Play: waits up to "waitTimeInSec" for an interstitial to finish loading (never when offline), then
    /// shows it if every interstitial rule allows it and waits until it closes. Never blocks for longer.
    /// </summary>
    private IEnumerator ShowStartInterstitial(LoadingScreenController loading)
    {
        float wait = RemoteAdConfig.WaitTimeSeconds;
        float waited = 0f;
        while (!InterstitialAds.IsAvailable() && InterstitialAds.LastSkipReason == "no interstitial loaded" &&
               waited < wait && Application.internetReachability != NetworkReachability.NotReachable)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return InterstitialAds.ShowAndWait("game_start");
    }

    private IEnumerator WaitForNativeAd(LoadingScreenController loading)
    {
        // Remote Config "waitTimeInSec": the longest wait for the startup native ad.
        float timeout = RemoteAdConfig.WaitTimeSeconds > 0f ? RemoteAdConfig.WaitTimeSeconds : nativeAdTimeoutSeconds;
        float elapsed = 0f;
        bool requested = false;
        bool simulate = false;
        float simulateAt = 0f;
        bool ignoreSdk = false;

#if UNITY_EDITOR
        // Editor-only switches used to test every outcome: 0 = real SDK, 1 = fail, 2 = timeout, 3 = success.
        int mode = UnityEditor.EditorPrefs.GetInt("BP_StartupAdTest", 0);
        float overrideTimeout = UnityEditor.EditorPrefs.GetFloat("BP_StartupAdTimeout", 0f);
        if (overrideTimeout > 0f)
            timeout = overrideTimeout;
        if (mode == 1) { simulate = true; simulateAt = 1.5f; ignoreSdk = true; adFailure = "simulated failure"; }
        else if (mode == 2) { ignoreSdk = true; }
        else if (mode == 3) { simulate = true; simulateAt = 2f; ignoreSdk = true; adLoaded = true; }
        ignoreSdkEvents = ignoreSdk;
        if (mode != 0)
            Debug.Log("[Startup] Editor ad test mode " + mode + ", timeout " + timeout + "s");
#endif

        IAdsManager ads = AdsManagerBase.Instance;
        if (ads == null)
        {
            Debug.LogWarning("[Startup] No ads manager; continuing without a native ad.");
            adResolved = true;
        }
        else if (!AdsManagerBase.NativeOverlayAllowed && !simulate)
        {
            // Remove Ads bought (or native ads switched off remotely): no slot to wait for.
            adResolved = true;
        }

        while (!adResolved || (simulate && elapsed < simulateAt))
        {
            elapsed += Time.unscaledDeltaTime;

            if (simulate)
            {
                if (elapsed >= simulateAt)
                {
                    adResolved = true;
                    break;
                }
            }
            else if (!ignoreSdk && !requested && ads != null)
            {
                // The ad SDK starts its own request once it has initialized. Only start one here if that
                // has not happened after the grace period, and never while one is in flight.
                if (ads.IsNativeOverlayLoading || ads.IsNativeOverlayLoaded)
                    requested = true;
                else if (elapsed >= adInitGraceSeconds)
                {
                    requested = true;
                    ads.RequestNativeOverlay();
                }
            }

            if (elapsed >= timeout)
                break;

            // Progress eases toward 92% over the wait; real completion pushes it to 100%.
            loading.SetProgress(0.92f * (1f - Mathf.Exp(-elapsed / (timeout * 0.3f))));
            yield return null;
        }

        if (adResolved && adLoaded)
        {
            float top, height;
            loading.GetAdAreaNormalized(out top, out height);
            if (ads != null && !ignoreSdk)
                ads.ShowNativeOverlayInArea(top, height);
            Debug.Log("[Startup] Native ad loaded after " + elapsed.ToString("F1") + "s.");
        }
        else if (adResolved)
        {
            Debug.Log("[Startup] Native ad failed (continuing): " + adFailure);
        }
        else
        {
            Debug.Log("[Startup] Native ad timed out after " + elapsed.ToString("F1") + "s (continuing).");
            adFailure = "timeout";
        }
    }

    private void SubscribeAds()
    {
        if (subscribedAds != null || AdsManagerBase.Instance == null)
            return;

        subscribedAds = AdsManagerBase.Instance;
        subscribedAds.NativeOverlayLoaded += OnNativeLoaded;
        subscribedAds.NativeOverlayFailed += OnNativeFailed;
        // The SDK may already have finished before this screen subscribed.
        if (subscribedAds.IsNativeOverlayLoaded)
            OnNativeLoaded();
    }

    private void UnsubscribeAds()
    {
        if (subscribedAds == null)
            return;

        subscribedAds.NativeOverlayLoaded -= OnNativeLoaded;
        subscribedAds.NativeOverlayFailed -= OnNativeFailed;
        subscribedAds = null;
    }

    private void OnNativeLoaded()
    {
        if (ignoreSdkEvents)
            return;
        adLoaded = true;
        adResolved = true;
    }

    private void OnNativeFailed(string error)
    {
        if (ignoreSdkEvents)
            return;
        if (adLoaded)
            return;
        adFailure = error;
        adResolved = true;
    }

    private void EnsureAdsManager()
    {
        if (AdsManagerBase.Instance != null)
            return;

        GameObject ads = new GameObject("AdsManager");
        ads.AddComponent<AdsManagerGoogleAds>();
    }

    // ------------------------------------------------------------------ splash

    private void CreateStartupCanvas()
    {
        startupCanvas = new GameObject("StartupFlow", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(startupCanvas);

        Canvas canvas = startupCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = startupCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void CreateFullscreenImage(string name, string resourceName)
    {
        GameObject background = new GameObject(name, typeof(RectTransform), typeof(Image));
        background.transform.SetParent(startupCanvas.transform, false);
        RectTransform rect = background.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        Image image = background.GetComponent<Image>();
        image.sprite = Resources.Load<Sprite>(resourceName);
        image.preserveAspect = false;
        image.color = Color.white;
    }
}
