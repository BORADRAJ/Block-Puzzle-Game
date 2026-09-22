#define IS_ADMOB_PLUGIN_SETUP
// Enable the above define after completing AdMob plugin setup or add from player setting

using System;
using UnityEngine;

#if IS_ADMOB_PLUGIN_SETUP
using GoogleMobileAds.Api;
#endif

namespace TheVayuputra.Core
{
    public class AdsManagerGoogleAds : AdsManagerBase
    {
        #region Settings

        [Header("Debug")]
        [SerializeField] private bool enableLog = true;

        [Header("Banner Ad")]
        [SerializeField] private bool enableBannerAds = true;
#if IS_ADMOB_PLUGIN_SETUP
        private AdPosition bannerPosition = AdPosition.Bottom;
#endif
        [SerializeField] private string bannerAndroidId = "ca-app-pub-3940256099942544/6300978111";
        [SerializeField] private string bannerIOSId = "ca-app-pub-3940256099942544/2934735716";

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
        #endregion

#if IS_ADMOB_PLUGIN_SETUP
        #region Ads Objects

        private BannerView bannerView;
        private InterstitialAd interstitialAd;
        private RewardedAd rewardedAd;

        #endregion

        #region Unity / Init

        public override void Initialize()
        {
            Log("Initializing Google Mobile Ads");

            MobileAds.Initialize(status =>
            {
                Log("Google Mobile Ads Initialized");

                if (enableBannerAds)
                    LoadBanner();

                if (enableInterstitialAds)
                    LoadInterstitial();

                if (enableRewardedAds)
                    LoadRewarded();
            });
        }

        #endregion

        #region Banner

        public override bool IsReadyBanner()
        {
            if (!enableBannerAds)
                return false;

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
            if (!IsReadyBanner())
                return false;

            bannerView.Show();
            Log("Banner Shown");
            return true;
        }

        public override bool HideBanner()
        {
            if (bannerView == null)
                return false;

            bannerView?.Hide();
            Log("Banner Hidden");
            return true;
        }

        private void LoadBanner()
        {
            if (string.IsNullOrEmpty(bannerAdUnitId))
                return;

            bannerView?.Destroy(); // ✅ important
            bannerView = null;

            bannerView = new BannerView(
                bannerAdUnitId,
                AdSize.Banner,
                bannerPosition
            );

            bannerView.LoadAd(new AdRequest());
            Log("Banner Loaded");
        }


        #endregion

        #region Interstitial

        public override bool IsReadyInterstitial()
        {
            if (!enableInterstitialAds)
                return false;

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

            interstitialAd.Show();
            interstitialAd.OnAdFullScreenContentClosed += () =>
            {
                onClosed?.Invoke();
                LoadInterstitial();
            };

            Log("Interstitial Shown");
            return true;
        }

        private void LoadInterstitial()
        {
            if (string.IsNullOrEmpty(interstitialAdUnitId))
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

            if (rewardedAd == null)
            {
                Log("Rewarded not found, loading...");
                LoadRewarded();
                return false;
            }

            return rewardedAd.CanShowAd();
        }


        public override bool ShowRewarded(Action onRewarded = null)
        {
            if (!IsReadyRewarded())
                return false;

            rewardedAd.Show(reward =>
            {
                onRewarded?.Invoke(); // reward earned
                LoadRewarded();
            });

            Log("Rewarded Shown");
            return true;
        }


        private void LoadRewarded()
        {
            if (string.IsNullOrEmpty(rewardedAdUnitId))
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
#else
        public override void Initialize() { }
        public override bool IsReadyBanner() { return true; }
        public override bool ShowBanner() { return true; }
        public override bool HideBanner() { return true; }
        private void LoadBanner() { }
        public override bool IsReadyInterstitial() { return true; }
        public override bool ShowInterstitial(Action onClosed = null)
        {
            Log("REQUIRED GOOGLE AD MOB IN PROJECT");
            onClosed?.Invoke();
            return true;
        }
        private void LoadInterstitial() { }
        public override bool IsReadyRewarded() { return true; }
        public override bool ShowRewarded(Action onRewarded = null)
        {
            Log("REQUIRED GOOGLE AD MOB IN PROJECT");
            onRewarded?.Invoke(); // reward earned
            return true;
        }
        private void LoadRewarded() { }
#endif
        private void Log(string message)
        {
            if (!enableLog)
                return;

            Debug.Log($"[AdsManagerGoogleAds] {message}");
        }
    }
}