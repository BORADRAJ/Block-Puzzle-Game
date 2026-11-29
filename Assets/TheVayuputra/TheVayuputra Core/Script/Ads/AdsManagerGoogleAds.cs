#define IS_ADMOB_PLUGIN_SETUP
// Enable the above define after completing AdMob plugin setup or add from player setting

using System;
using System.Collections;
using UnityEngine;
using GoogleMobileAds.Api;

namespace TheVayuputra.Core
{
    public class AdsManagerGoogleAds : AdsManagerBase
    {
        #region Settings

        [Header("Debug")]
        [SerializeField] private bool enableLog = true;

        [Header("Editor / Simulator")]
        [Tooltip("The Google Mobile Ads SDK shows nothing in the Unity Editor. When on, visible placeholder " +
                 "test ads (banner, native, interstitial, rewarded) are drawn instead. Ignored on devices.")]
        [SerializeField] private bool useMockAdsInEditor = true;

        [Header("Test Ads")]
        [Tooltip("Use Google's test ad units even in a release build. Leave off: release builds always use the live " +
                 "units below; the Editor and Development Builds use test units automatically.")]
        [SerializeField] private bool forceTestAds = false;

        [Header("Banner Ad")]
        [SerializeField] private bool enableBannerAds = true;
        // The play area reserves its footer for the banner.
        private AdPosition bannerPosition = AdPosition.Bottom;
        [SerializeField] private string bannerIOSId = "ca-app-pub-3940256099942544/2934735716";

        [Header("Native Overlay Ad")]
        [SerializeField] private bool enableNativeOverlayAds = true;
        [SerializeField] private string nativeOverlayIOSId = "ca-app-pub-3940256099942544/3986624511";

        [Header("Interstitial Ad ")]
        [SerializeField] private bool enableInterstitialAds = true;
        [SerializeField] private string interstitialIOSId = "ca-app-pub-3940256099942544/4411468910";

        [Header("App Open Ad")]
        [SerializeField] private bool enableAppOpenAds = true;
        [SerializeField] private string appOpenIOSId = "ca-app-pub-3940256099942544/5575463023";

        [Header("Rewarded Ad ")]
        [SerializeField] private bool enableRewardedAds = true;
        [SerializeField] private string rewardedIOSId = "ca-app-pub-3940256099942544/1712485313";

        // ---- Android ad units ----
        // Live units of the AdMob app ca-app-pub-5185325381231289~1423768978 (Picture Puzzle SolitaireJigsaw).
        // Constants on purpose: the start screen creates this manager in code, and no scene value can swap them.
        private const string LiveBannerAndroid = "ca-app-pub-5185325381231289/1348495787";
        private const string LiveInterstitialAndroid = "ca-app-pub-5185325381231289/7877410962";
        private const string LiveRewardedAndroid = "ca-app-pub-5185325381231289/9035414119";
        private const string LiveNativeAndroid = "ca-app-pub-5185325381231289/6409250771";
        private const string LiveAppOpenAndroid = "ca-app-pub-5185325381231289/2637526724";

        // Google's official test units, for testing only (never earn, safe to click).
        private const string TestBannerAndroid = "ca-app-pub-3940256099942544/9214589741";
        private const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
        private const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";
        private const string TestNativeAndroid = "ca-app-pub-3940256099942544/2247696110";
        private const string TestAppOpenAndroid = "ca-app-pub-3940256099942544/9257395921";

        /// <summary>Test units in the Editor, in Development Builds, or when forced; live units everywhere else.</summary>
        public bool UsesTestAds => Application.isEditor || Debug.isDebugBuild || forceTestAds;

        private string bannerAndroidId => UsesTestAds ? TestBannerAndroid : LiveBannerAndroid;
        private string interstitialAndroidId => UsesTestAds ? TestInterstitialAndroid : LiveInterstitialAndroid;
        private string rewardedAndroidId => UsesTestAds ? TestRewardedAndroid : LiveRewardedAndroid;
        private string nativeOverlayAndroidId => UsesTestAds ? TestNativeAndroid : LiveNativeAndroid;
        private string appOpenAndroidId => UsesTestAds ? TestAppOpenAndroid : LiveAppOpenAndroid;

        private string bannerAdUnitId
        {
            get
            {
#if UNITY_ANDROID
                return bannerAndroidId;
#elif UNITY_IOS
                return bannerIOSId;
#else
                return string.Empty;
#endif
            }
        }
        private string interstitialAdUnitId
        {
            get
            {
#if UNITY_ANDROID
                return interstitialAndroidId;
#elif UNITY_IOS
                return interstitialIOSId;
#else
                return string.Empty;
#endif
            }
        }
        private string appOpenAdUnitId
        {
            get
            {
#if UNITY_ANDROID
                return appOpenAndroidId;
#elif UNITY_IOS
                return appOpenIOSId;
#else
                return string.Empty;
#endif
            }
        }
        private string rewardedAdUnitId
        {
            get
            {
#if UNITY_ANDROID
                return rewardedAndroidId;
#elif UNITY_IOS
                return rewardedIOSId;
#else
                return string.Empty;
#endif
            }
        }
        private string nativeOverlayAdUnitId
        {
            get
            {
#if UNITY_ANDROID
                return nativeOverlayAndroidId;
#elif UNITY_IOS
                return nativeOverlayIOSId;
#else
                return string.Empty;
#endif
            }
        }

        /// <summary>True in the Editor when visible placeholder ads should replace the SDK's invisible ones.</summary>
        private bool UseMock
        {
            get
            {
#if UNITY_EDITOR
                return useMockAdsInEditor;
#else
                return false;
#endif
            }
        }

        // Mock native ad lifecycle (Editor only).
        private bool mockNativeLoaded;
        private bool mockNativeLoading;
        #endregion

        #region Ads Objects

        private BannerView bannerView;
        // The banner is only on screen while a screen has asked for it.
        private bool bannerVisibleRequested;
        // Real height of the loaded banner in screen pixels (adaptive banners differ per device; 0 until loaded).
        private float bannerHeightPixels;
        private NativeOverlayAd nativeOverlayAd;
        private bool nativeOverlayLoading;
        private bool nativeOverlayVisibleRequested;
        private bool mobileAdsInitialized;
        private InterstitialAd interstitialAd;
        private RewardedAd rewardedAd;
        private AppOpenAd appOpenAd;
        private DateTime appOpenLoadedAt;
        private bool appOpenLoading;
        // Google: an app open ad must not be shown more than 4 hours after it loaded.
        private static readonly TimeSpan AppOpenLifetime = TimeSpan.FromHours(4);

        #endregion

        #region Unity / Init

        private void OnDestroy()
        {
            RemoteAdFlagsChanged -= OnRemoteAdFlagsChanged;
        }

        /// <summary>
        /// Remote Config changed a switch: release what is now off, load what is now on. An ad that is already on
        /// screen is never closed or destroyed.
        /// </summary>
        private void OnRemoteAdFlagsChanged()
        {
            Log("Remote switches: banner " + BannerAllowed + ", interstitial " + InterstitialAllowed + ", app open " + AppOpenAllowed);

            if (!BannerAllowed)
            {
                if (UseMock)
                {
                    if (MockAdOverlay.HasInstance)
                        MockAdOverlay.Instance.SetBannerVisible(false);
                }
                else if (bannerView != null)
                {
                    bannerView.Destroy();
                    bannerView = null;
                    Log("Banner released (banner_ad_show off)");
                }
                bannerHeightPixels = 0f;
            }
            else if (bannerVisibleRequested)
            {
                ShowBanner(); // loads it first on a device
            }
            else if (!UseMock && bannerView == null && enableBannerAds)
            {
                LoadBanner(); // preloaded hidden, ready for the play area
            }

            if (!UseMock && !IsFullscreenAdShowing)
            {
                if (!InterstitialAllowed && interstitialAd != null)
                {
                    interstitialAd.Destroy();
                    interstitialAd = null;
                }
                if (!AppOpenAllowed && appOpenAd != null)
                {
                    appOpenAd.Destroy();
                    appOpenAd = null;
                }
            }
            if (InterstitialAllowed && enableInterstitialAds && interstitialAd == null)
                LoadInterstitial();
            if (AppOpenAllowed && enableAppOpenAds)
                LoadAppOpen();
        }

        public override void Initialize()
        {
            RemoteAdFlagsChanged -= OnRemoteAdFlagsChanged;
            RemoteAdFlagsChanged += OnRemoteAdFlagsChanged;

            if (UseMock)
            {
                Log("[Mock] Editor test ads are on: banner, native, interstitial and rewarded placeholders will be drawn.");
                mobileAdsInitialized = true;
                return;
            }

            Log("Initializing Google Mobile Ads");
            // Always logged, so any build can be checked with: adb logcat -s Unity | grep "Ad units"
            Debug.Log("[AdsManagerGoogleAds] Ad units: " + (UsesTestAds ? "TEST (Google test ads)" : "LIVE") +
                      ", app open " + appOpenAdUnitId);

            // Ad callbacks otherwise arrive on a background thread on Android,
            // where Unity objects and coroutines must not be touched.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            MobileAds.Initialize(status =>
            {
                Log("Google Mobile Ads Initialized");
                mobileAdsInitialized = true;

                // Formats switched off by Remote Config are not even loaded.
                if (enableBannerAds && BannerAllowed)
                    LoadBanner();

                if (enableNativeOverlayAds && NativeOverlayAllowed)
                    LoadNativeOverlay();

                if (enableInterstitialAds && InterstitialAllowed)
                    LoadInterstitial();

                if (enableRewardedAds)
                    LoadRewarded();

                if (enableAppOpenAds && AppOpenAllowed)
                    LoadAppOpen();
            });
        }

        private IEnumerator MockNativeLoad()
        {
            mockNativeLoading = true;
            yield return new WaitForSecondsRealtime(1.2f);
            mockNativeLoading = false;
            mockNativeLoaded = true;
            Log("[Mock] Native overlay loaded");
            RaiseNativeOverlayLoaded();
        }

        #endregion

        #region Banner

        public override bool IsReadyBanner()
        {
            if (!enableBannerAds || !BannerAllowed)
                return false;

            if (UseMock)
                return true;

            if (bannerView == null)
            {
                Log("Banner not found, loading...");
                LoadBanner();
                return false;
            }

            return true;
        }

        public override bool ShowBanner()
        {
            // Remembered even while the banner is switched off, so it appears if Remote Config turns it back on.
            bannerVisibleRequested = true;
            if (UseMock)
            {
                if (!enableBannerAds || !BannerAllowed)
                    return false;
                MockAdOverlay.Instance.SetBannerVisible(true);
                Log("[Mock] Banner shown");
                return true;
            }

            if (!IsReadyBanner())
                return false;

            bannerView.Show();
            Log("Banner Shown");
            return true;
        }

        public override bool HideBanner()
        {
            bannerVisibleRequested = false;
            if (UseMock)
            {
                if (MockAdOverlay.HasInstance)
                    MockAdOverlay.Instance.SetBannerVisible(false);
                return true;
            }

            if (bannerView == null)
                return false;

            bannerView.Hide();
            Log("Banner Hidden");
            return true;
        }

        public override float VisibleBannerHeightPixels
        {
            get
            {
                if (!enableBannerAds || !BannerAllowed || !bannerVisibleRequested)
                    return 0f;
                if (UseMock)
                    return MockAdOverlay.HasInstance ? MockAdOverlay.Instance.BannerHeightPixels : 0f;
                return bannerView != null ? bannerHeightPixels : 0f;
            }
        }

        /// <summary>Reads the loaded banner's height once per load / refresh, converted to Unity screen pixels.</summary>
        private void MeasureBanner()
        {
            float native = bannerView != null ? bannerView.GetHeightInPixels() : 0f;
            float nativeWidth = Display.main != null ? Display.main.systemWidth : Screen.width;
            float scale = nativeWidth > 0f ? Screen.width / nativeWidth : 1f;
            bannerHeightPixels = Mathf.Max(0f, native * scale);
            Log("Banner height " + bannerHeightPixels + " px");
        }

        private void LoadBanner()
        {
            if (string.IsNullOrEmpty(bannerAdUnitId) || !mobileAdsInitialized || !BannerAllowed)
                return;

            bannerView?.Destroy();
            bannerView = null;
            bannerHeightPixels = 0f;

            // Full-width banner sized for the device.
            AdSize adaptiveSize =
                AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);

            bannerView = new BannerView(
                bannerAdUnitId,
                adaptiveSize,
                bannerPosition
            );

            // A banner shows itself as soon as it loads. Keep it hidden unless a
            // screen (the play area) has asked for it.
            bannerView.OnBannerAdLoaded += () =>
            {
                Log("Banner Loaded");
                MeasureBanner();
                if (!bannerVisibleRequested)
                    bannerView?.Hide();
            };
            bannerView.OnBannerAdLoadFailed += error => Log("Banner failed to load: " + error);

            bannerView.LoadAd(new AdRequest());
            if (!bannerVisibleRequested)
                bannerView.Hide();
        }

        #endregion

        #region Native Overlay

        public override bool IsNativeOverlayLoaded => UseMock ? mockNativeLoaded : nativeOverlayAd != null;
        public override bool IsNativeOverlayLoading => UseMock ? mockNativeLoading : nativeOverlayLoading;

        public override bool IsReadyNativeOverlay()
        {
            if (!enableNativeOverlayAds || !NativeOverlayAllowed)
                return false;

            if (UseMock)
                return true;

            if (nativeOverlayAd == null)
            {
                LoadNativeOverlay();
                return false;
            }

            return true;
        }

        /// <summary>Starts at most one native overlay request and reports the result through the events.</summary>
        public override bool RequestNativeOverlay()
        {
            if (!enableNativeOverlayAds || !NativeOverlayAllowed)
            {
                RaiseNativeOverlayFailed(AdsRemoved ? "ads removed (purchase)" : "native ads disabled");
                return false;
            }

            if (UseMock)
            {
                if (mockNativeLoaded)
                    RaiseNativeOverlayLoaded();
                else if (!mockNativeLoading)
                    StartCoroutine(MockNativeLoad());
                return true;
            }

            if (nativeOverlayAd != null)
            {
                RaiseNativeOverlayLoaded();
                return true;
            }

            if (nativeOverlayLoading || !mobileAdsInitialized)
                return true; // Loads as soon as the SDK finishes initializing.

            LoadNativeOverlay();
            return true;
        }

        public override bool ShowNativeOverlay()
        {
            return ShowNativeOverlayInArea(0f, 0f);
        }

        // Height of the plugin's Medium native template (gnt_medium_template_view: NativeAdView 350dp, fixed).
        private const float NativeMediumTemplateDp = 350f;
        // Gap between the ad and the edges of the game's slot card.
        private const float NativeInsetDp = 8f;

        public override float NativeOverlayMinHeightPixels =>
            (NativeMediumTemplateDp + NativeInsetDp * 2f) * DeviceScale();

        /// <summary>Android display density (pixels per dp). The editor's mock uses the simulated screen's dpi.</summary>
        private float DeviceScale()
        {
            if (UseMock)
                return Screen.dpi > 0f ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            return Mathf.Max(0.1f, MobileAds.Utils.GetDeviceScale());
        }

        /// <summary>Shows the loaded native ad inside a vertical band of the screen (fractions measured from the top).</summary>
        public override bool ShowNativeOverlayInArea(float topNormalized, float heightNormalized)
        {
            if (!NativeOverlayAllowed)
                return false;
            nativeOverlayVisibleRequested = true;

            if (UseMock)
            {
                if (!enableNativeOverlayAds)
                    return false;
                float h = heightNormalized > 0f ? heightNormalized : 0.5f;
                MockAdOverlay.Instance.ShowNative(topNormalized, h);
                Log("[Mock] Native overlay shown");
                return true;
            }

            if (!IsReadyNativeOverlay())
                return false;

            NativeTemplateStyle style = new NativeTemplateStyle
            {
                TemplateId = NativeTemplateId.Medium,
                MainBackgroundColor = Color.white,
                CallToActionText = new NativeTemplateTextStyle
                {
                    BackgroundColor = new Color(0.12f, 0.65f, 0.10f),
                    TextColor = Color.white,
                    FontSize = 16,
                    Style = NativeTemplateFontStyle.Bold
                }
            };

            if (heightNormalized > 0f)
            {
                // Fill the requested band, inset slightly so the game's rounded card frames the ad.
                // The Android plugin converts the x/y offset from dp to pixels but uses the AdSize width and
                // height as raw pixels (no conversion), so the size is given in pixels here. Passing dp made the
                // ad ~2.5x too small on phones and clipped the 350dp template down to its media image.
                float scale = DeviceScale();
                float insetPx = NativeInsetDp * scale;
                float bandTopPx = Screen.height * topNormalized;
                float bandHeightPx = Screen.height * heightNormalized;

                int widthPx = Mathf.RoundToInt(Screen.width - insetPx * 2f);
                // Never shorter than the template itself, or its install button is cut off.
                int heightPx = Mathf.RoundToInt(Mathf.Max(bandHeightPx - insetPx * 2f, NativeMediumTemplateDp * scale));
                int xDp = Mathf.RoundToInt(insetPx / scale);
                int yDp = Mathf.RoundToInt((bandTopPx + insetPx) / scale);
                nativeOverlayAd.RenderTemplate(style, new AdSize(widthPx, heightPx), xDp, yDp);
            }
            else
            {
                nativeOverlayAd.RenderTemplate(style, AdPosition.Top);
            }

            nativeOverlayAd.Show();
            Log("Native overlay shown");
            return true;
        }

        public override bool HideNativeOverlay()
        {
            nativeOverlayVisibleRequested = false;
            if (UseMock)
            {
                if (MockAdOverlay.HasInstance)
                    MockAdOverlay.Instance.HideNative();
                return true;
            }

            if (nativeOverlayAd == null)
                return false;

            nativeOverlayAd.Hide();
            return true;
        }

        private void LoadNativeOverlay()
        {
            if (string.IsNullOrEmpty(nativeOverlayAdUnitId) || nativeOverlayLoading || !mobileAdsInitialized)
                return;

            nativeOverlayAd?.Destroy();
            nativeOverlayAd = null;
            nativeOverlayLoading = true;

            NativeAdOptions options = new NativeAdOptions
            {
                MediaAspectRatio = MediaAspectRatio.Any
            };

            NativeOverlayAd.Load(nativeOverlayAdUnitId, new AdRequest(), options, (ad, error) =>
            {
                nativeOverlayLoading = false;
                if (error != null || ad == null)
                {
                    string message = error != null ? error.ToString() : "no ad returned";
                    Log("Native overlay failed to load: " + message);
                    RaiseNativeOverlayFailed(message);
                    return;
                }

                nativeOverlayAd = ad;
                Log("Native overlay loaded");
                RaiseNativeOverlayLoaded();
                if (nativeOverlayVisibleRequested)
                    ShowNativeOverlay();
            });
        }

        #endregion

        #region Interstitial

        public override bool IsReadyInterstitial()
        {
            if (!enableInterstitialAds || !InterstitialAllowed)
                return false;

            if (UseMock)
                return true;

            if (interstitialAd == null)
            {
                Log("Interstitial not found, loading...");
                LoadInterstitial();
                return false;
            }

            return interstitialAd.CanShowAd();
        }

        public override bool ShowInterstitial(Action onClosed = null)
        {
            if (!IsReadyInterstitial())
                return false;

            if (UseMock)
            {
                Log("[Mock] Interstitial shown");
                MarkFullscreenOpened();
                MockAdOverlay.Instance.ShowInterstitial(TrackClose(onClosed));
                return true;
            }

            Action closeInterstitial = TrackClose(onClosed);
            interstitialAd.OnAdFullScreenContentClosed += () =>
            {
                closeInterstitial();
                LoadInterstitial();
            };
            interstitialAd.OnAdFullScreenContentFailed += error =>
            {
                Log($"Interstitial failed to show: {error}");
                closeInterstitial();
                LoadInterstitial();
            };
            MarkFullscreenOpened();
            interstitialAd.Show();

            Log("Interstitial Shown");
            return true;
        }

        private void LoadInterstitial()
        {
            if (string.IsNullOrEmpty(interstitialAdUnitId) || !mobileAdsInitialized || !InterstitialAllowed)
                return;

            InterstitialAd.Load(interstitialAdUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null)
                {
                    Log($"Interstitial Load Failed: {error}");
                    return;
                }

                interstitialAd = ad;
                Log("Interstitial Loaded");
            });
        }

        #endregion

        #region Rewarded

        public override bool IsReadyRewarded()
        {
            if (!enableRewardedAds)
                return false;

            if (UseMock)
                return true;

            if (rewardedAd == null)
            {
                Log("Rewarded not found, loading...");
                LoadRewarded();
                return false;
            }

            return rewardedAd.CanShowAd();
        }

        public override bool ShowRewarded(Action onRewarded = null, Action onClosed = null)
        {
            if (!IsReadyRewarded())
                return false;

            if (UseMock)
            {
                Log("[Mock] Rewarded shown");
                MarkFullscreenOpened();
                MockAdOverlay.Instance.ShowRewarded(onRewarded, TrackClose(onClosed));
                return true;
            }

            // A rewarded ad object is one-use. Reload it even when the player
            // closes/skips the video, otherwise future reward requests get stuck.
            Action closeRewarded = TrackClose(onClosed);
            rewardedAd.OnAdFullScreenContentClosed += () =>
            {
                closeRewarded();
                LoadRewarded();
            };
            rewardedAd.OnAdFullScreenContentFailed += error =>
            {
                Log($"Rewarded failed to show: {error}");
                closeRewarded();
                LoadRewarded();
            };
            MarkFullscreenOpened();
            rewardedAd.Show(reward =>
            {
                onRewarded?.Invoke(); // reward earned
            });

            Log("Rewarded Shown");
            return true;
        }

        private void LoadRewarded()
        {
            if (string.IsNullOrEmpty(rewardedAdUnitId) || !mobileAdsInitialized)
                return;

            RewardedAd.Load(rewardedAdUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null)
                {
                    Log($"Rewarded Load Failed: {error}");
                    return;
                }

                rewardedAd = ad;
                Log("Rewarded Loaded");
            });
        }

        #endregion

        #region App Open

        public override bool IsAppOpenLoading => enableAppOpenAds && !UseMock && appOpenLoading;

        public override bool IsReadyAppOpen()
        {
            if (!enableAppOpenAds || !AppOpenAllowed)
                return false;
            if (UseMock)
                return true;
            if (appOpenAd == null || !appOpenAd.CanShowAd())
            {
                LoadAppOpen();
                return false;
            }
            if (DateTime.UtcNow - appOpenLoadedAt > AppOpenLifetime)
            {
                Log("App open ad expired; loading a fresh one");
                appOpenAd.Destroy();
                appOpenAd = null;
                LoadAppOpen();
                return false;
            }
            return true;
        }

        public override bool ShowAppOpen(Action onClosed = null)
        {
            if (IsFullscreenAdShowing || !IsReadyAppOpen())
            {
                onClosed?.Invoke();
                return false;
            }

            if (UseMock)
            {
                Log("[Mock] App open shown");
                MarkFullscreenOpened();
                MockAdOverlay.Instance.ShowAppOpen(TrackClose(onClosed));
                return true;
            }

            // One-use: hand the ad over and preload the next one when it closes.
            AppOpenAd ad = appOpenAd;
            appOpenAd = null;
            Action close = TrackClose(onClosed);
            ad.OnAdFullScreenContentClosed += () =>
            {
                close();
                ad.Destroy();
                LoadAppOpen();
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                Log($"App open failed to show: {error}");
                close();
                ad.Destroy();
                LoadAppOpen();
            };
            MarkFullscreenOpened();
            ad.Show();
            Log("App open shown");
            return true;
        }

        private void LoadAppOpen()
        {
            if (!enableAppOpenAds || !AppOpenAllowed || UseMock || appOpenLoading || appOpenAd != null ||
                string.IsNullOrEmpty(appOpenAdUnitId) || !mobileAdsInitialized)
                return;

            appOpenLoading = true;
            AppOpenAd.Load(appOpenAdUnitId, new AdRequest(), (ad, error) =>
            {
                appOpenLoading = false;
                if (error != null || ad == null)
                {
                    Log($"App open load failed: {error}");
                    return;
                }
                appOpenAd = ad;
                appOpenLoadedAt = DateTime.UtcNow;
                Log("App open loaded");
            });
        }

        #endregion

        private void Log(string message)
        {
            if (!enableLog)
                return;

            Debug.Log($"[AdsManagerGoogleAds] {message}");
        }
    }
}
