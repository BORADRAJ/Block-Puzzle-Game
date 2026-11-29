using UnityEngine;
using K = JigsawPuzzleGame.FirebaseRemoteConfigManager.Keys;
using RC = JigsawPuzzleGame.FirebaseRemoteConfigManager;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// What every Remote Config parameter does in this game. All ad code asks here; nothing else hard-codes an ad
    /// switch. Values are read live, so a newly activated configuration applies on the next decision.
    /// The fallbacks below are only used if the bundled defaults file were missing; they equal its values.
    ///
    ///   intertitial_ad_show      Global switch for every interstitial (next level, level exit, time's up,
    ///                            play-time countdown, game start).
    ///   IntertitialTimeInSec     Minimum seconds between two interstitials, and after any other full-screen ad.
    ///   firsttime_intertitial_ad Whether interstitials may show during a new player's first launch.
    ///   start_intertitial_ad     The interstitial after Play on the startup screen.
    ///   starting_ad_flow         The whole startup ad sequence: the native ad on the loading screen and the
    ///                            game-start interstitial. (The startup screen has no banner.)
    ///   start_native             The native ad on the startup (loading) screen only. Off: no native ad is requested
    ///                            or shown there and the screen does not wait for one; the game-start interstitial
    ///                            is unaffected. (starting_ad_flow = false also turns it off.)
    ///   waitTimeInSec            Longest wait for a startup ad: the native ad on the loading screen, and the
    ///                            game-start interstitial after Play.
    ///   playareacountingad       The play-time "Ad is loading 3-2-1" interstitial during a level.
    ///   banner_ad_show           Banner in the play area (the only screen with a banner); off releases it.
    ///   appOpen_ad               Global switch for App Open ads (launch and return from background).
    ///   firsttime_AppOpen_ad     Whether App Open ads may show during a new player's first launch.
    ///   int_rw_internal          Read and shown in the debug view; this game has no matching ad logic yet.
    ///   build_version            Read and shown in the debug view as the Console's configuration reference.
    /// </summary>
    public static class RemoteAdConfig
    {
        // ---- raw parameters ----
        public static bool InterstitialEnabled => RC.GetBooleanValue(K.IntertitialAdShow, true);
        public static float InterstitialIntervalSeconds => Mathf.Max(0f, RC.GetFloatValue(K.IntertitialTimeInSec, 10f));
        public static bool FirstTimeInterstitialEnabled => RC.GetBooleanValue(K.FirsttimeIntertitialAd, true);
        public static bool StartInterstitialEnabled => RC.GetBooleanValue(K.StartIntertitialAd, true);
        public static bool StartingAdFlowEnabled => RC.GetBooleanValue(K.StartingAdFlow, true);
        public static bool StartNativeEnabled => RC.GetBooleanValue(K.StartNative, true);
        public static float WaitTimeSeconds => Mathf.Max(0f, RC.GetFloatValue(K.WaitTimeInSec, 10f));
        public static bool PlayAreaCountingAdEnabled => RC.GetBooleanValue(K.PlayAreaCountingAd, false);
        public static bool BannerEnabled => RC.GetBooleanValue(K.BannerAdShow, true);
        public static bool AppOpenEnabled => RC.GetBooleanValue(K.AppOpenAd, true);
        public static bool FirstTimeAppOpenEnabled => RC.GetBooleanValue(K.FirsttimeAppOpenAd, false);
        public static string IntRwInternal => RC.GetStringValue(K.IntRwInternal, "1");
        public static string BuildVersion => RC.GetStringValue(K.BuildVersion, "0.4.3");

        // ---- combined rules used by the ad code ----

        /// <summary>The player bought Remove Ads (or the Starter Bundle): no banner, interstitial, App Open or native ads.</summary>
        public static bool AdsRemovedByPurchase => TheVayuputra.Core.AdsManagerBase.AdsRemoved;

        // What Remote Config alone allows (the ads manager applies the Remove Ads purchase on top by itself).
        public static bool RemoteInterstitialAllowed => InterstitialEnabled && (FirstTimeInterstitialEnabled || !RC.IsFirstSession);
        public static bool RemoteAppOpenAllowed => AppOpenEnabled && (FirstTimeAppOpenEnabled || !RC.IsFirstSession);

        /// <summary>Interstitials may show in this launch (purchase, global switch, and the first-launch rule).</summary>
        public static bool InterstitialAllowed => !AdsRemovedByPurchase && RemoteInterstitialAllowed;

        /// <summary>App Open ads may show in this launch (purchase, global switch, and the first-launch rule).</summary>
        public static bool AppOpenAllowed => !AdsRemovedByPurchase && RemoteAppOpenAllowed;

        public static bool BannerAllowed => !AdsRemovedByPurchase && BannerEnabled;

        /// <summary>The startup native ad (loading screen) may be requested.</summary>
        public static bool StartupNativeAdAllowed => !AdsRemovedByPurchase && StartingAdFlowEnabled && StartNativeEnabled;

        /// <summary>The game-start interstitial after Play may show (before the usual interstitial rules).</summary>
        public static bool StartupInterstitialAllowed => StartingAdFlowEnabled && StartInterstitialEnabled && InterstitialAllowed;

        /// <summary>The play-time countdown interstitial may run during a level.</summary>
        public static bool PlayAreaCountingAdAllowed => PlayAreaCountingAdEnabled && InterstitialAllowed;

        /// <summary>Why interstitials are off right now (null when they are on).</summary>
        public static string InterstitialBlockReason =>
            AdsRemovedByPurchase ? "ads removed (purchase)"
            : !InterstitialEnabled ? "intertitial_ad_show = false"
            : !InterstitialAllowed ? "first launch and firsttime_intertitial_ad = false"
            : null;

        /// <summary>Why App Open ads are off right now (null when they are on).</summary>
        public static string AppOpenBlockReason =>
            AdsRemovedByPurchase ? "ads removed (purchase)"
            : !AppOpenEnabled ? "appOpen_ad = false"
            : !AppOpenAllowed ? "first launch and firsttime_AppOpen_ad = false"
            : null;
    }
}
