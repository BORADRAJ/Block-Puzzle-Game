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

        [Header("Banner Ad")]
        [SerializeField] private bool enableBannerAds = true;
        // The play area reserves its footer for the banner.
        private AdPosition bannerPosition = AdPosition.Bottom;
        [SerializeField] private string bannerAndroidId = "ca-app-pub-3940256099942544/9214589741";
        [SerializeField] private string bannerIOSId = "ca-app-pub-3940256099942544/2934735716";

        [Header("Native Overlay Ad")]
        [SerializeField] private bool enableNativeOverlayAds = true;
        [SerializeField] private string nativeOverlayAndroidId = "ca-app-pub-3940256099942544/2247696110";
        [SerializeField] private string nativeOverlayIOSId = "ca-app-pub-3940256099942544/3986624511";

        [Header("Interstitial Ad ")]
        [SerializeField] private bool enableInterstitialAds = true;
        [SerializeField] private string interstitialAndroidId = "ca-app-pub-3940256099942544/1033173712";
        [SerializeField] private string interstitialIOSId = "ca-app-pub-3940256099942544/4411468910";

        [Header("Rewarded Ad ")]
        [SerializeField] private bool enableRewardedAds = true;
        [SerializeField] private string rewardedAndroidId = "ca-app-pub-3940256099942544/5224354917";
        [SerializeField] private string rewardedIOSId = "ca-app-pub-3940256099942544/1712485313";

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
        private NativeOverlayAd nativeOverlayAd;
        private bool nativeOverlayLoading;
        private bool nativeOverlayVisibleRequested;
        private bool mobileAdsInitialized;
        private InterstitialAd interstitialAd;
        private RewardedAd rewardedAd;

        #endregion

        #region Unity / Init

        public override void Initialize()
        {
            if (UseMock)
            {
                Log("[Mock] Editor test ads are on: banner, native, interstitial and rewarded placeholders will be drawn.");
                mobileAdsInitialized = true;
                return;
            }

            Log("Initializing Google Mobile Ads");

            // Ad callbacks otherwise arrive on a background thread on Android,
            // where Unity objects and coroutines must not be touched.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            MobileAds.Initialize(status =>
            {
                Log("Google Mobile Ads Initialized");
                mobileAdsInitialized = true;

                if (enableBannerAds)
                    LoadBanner();

                if (enableNativeOverlayAds)
                    LoadNativeOverlay();

                if (enableInterstitialAds)
                    LoadInterstitial();

                if (enableRewardedAds)
                    LoadRewarded();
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
            if (!enableBannerAds)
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
            bannerVisibleRequested = true;
            if (UseMock)
            {
                if (!enableBannerAds)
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

        private void LoadBanner()
        {
            if (string.IsNullOrEmpty(bannerAdUnitId) || !mobileAdsInitialized)
                return;

            bannerView?.Destroy();
            bannerView = null;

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
            if (!enableNativeOverlayAds)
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
            if (!enableNativeOverlayAds)
            {
                RaiseNativeOverlayFailed("native ads disabled");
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

        /// <summary>Shows the loaded native ad inside a vertical band of the screen (fractions measured from the top).</summary>
        public override bool ShowNativeOverlayInArea(float topNormalized, float heightNormalized)
        {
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
                // Place the template inside the requested band (units are dp).
                float scale = Mathf.Max(0.1f, MobileAds.Utils.GetDeviceScale());
                float widthDp = Screen.width / scale;
                float heightDp = Screen.height / scale;
                int adWidth = Mathf.RoundToInt(Mathf.Min(widthDp - 32f, 420f));
                int adHeight = Mathf.RoundToInt(heightDp * heightNormalized);
                int x = Mathf.RoundToInt((widthDp - adWidth) * 0.5f);
                int y = Mathf.RoundToInt(heightDp * topNormalized);
                nativeOverlayAd.RenderTemplate(style, new AdSize(adWidth, adHeight), x, y);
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
            if (!enableInterstitialAds)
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
                MockAdOverlay.Instance.ShowInterstitial(onClosed);
                return true;
            }

            interstitialAd.OnAdFullScreenContentClosed += () =>
            {
                onClosed?.Invoke();
                LoadInterstitial();
            };
            interstitialAd.OnAdFullScreenContentFailed += error =>
            {
                Log($"Interstitial failed to show: {error}");
                onClosed?.Invoke();
                LoadInterstitial();
            };
            interstitialAd.Show();

            Log("Interstitial Shown");
            return true;
        }

        private void LoadInterstitial()
        {
            if (string.IsNullOrEmpty(interstitialAdUnitId) || !mobileAdsInitialized)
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
                MockAdOverlay.Instance.ShowRewarded(onRewarded, onClosed);
                return true;
            }

            // A rewarded ad object is one-use. Reload it even when the player
            // closes/skips the video, otherwise future reward requests get stuck.
            rewardedAd.OnAdFullScreenContentClosed += () =>
            {
                onClosed?.Invoke();
                LoadRewarded();
            };
            rewardedAd.OnAdFullScreenContentFailed += error =>
            {
                Log($"Rewarded failed to show: {error}");
                onClosed?.Invoke();
                LoadRewarded();
            };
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

        private void Log(string message)
        {
            if (!enableLog)
                return;

            Debug.Log($"[AdsManagerGoogleAds] {message}");
        }
    }
}
