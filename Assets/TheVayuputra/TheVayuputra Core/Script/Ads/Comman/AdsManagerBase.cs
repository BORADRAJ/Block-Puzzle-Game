using UnityEngine;
namespace TheVayuputra.Core
{
    public abstract class AdsManagerBase : MonoBehaviour, IAdsManager
    {
        public static IAdsManager Instance { get; private set; }

        protected virtual void Awake()
        {
            if (Instance != null && (Object)Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        protected virtual void Start()
        {
            Initialize();
        }

        public abstract void Initialize();

        // ---- Banner ----
        public abstract bool IsReadyBanner();
        public abstract bool ShowBanner();
        public abstract bool HideBanner();
        /// <summary>Height of the banner on screen right now, in screen pixels (0: hidden or not loaded).</summary>
        public virtual float VisibleBannerHeightPixels => 0f;

        // ---- Native Overlay ----
        public abstract bool IsReadyNativeOverlay();
        public abstract bool ShowNativeOverlay();
        public abstract bool HideNativeOverlay();

        public event System.Action NativeOverlayLoaded;
        public event System.Action<string> NativeOverlayFailed;
        protected void RaiseNativeOverlayLoaded() { NativeOverlayLoaded?.Invoke(); }
        protected void RaiseNativeOverlayFailed(string error) { NativeOverlayFailed?.Invoke(error); }
        public virtual bool IsNativeOverlayLoaded => false;
        public virtual bool IsNativeOverlayLoading => false;
        public virtual bool RequestNativeOverlay() { RaiseNativeOverlayFailed("unsupported"); return false; }
        public virtual bool ShowNativeOverlayInArea(float topNormalized, float heightNormalized) { return ShowNativeOverlay(); }
        /// <summary>
        /// Smallest on-screen height, in pixels, a native-ad slot needs so the whole ad template (media, headline
        /// and install button) fits without being cut off. 0 when the format has no minimum.
        /// </summary>
        public virtual float NativeOverlayMinHeightPixels => 0f;

        // ---- Interstitial ----
        public abstract bool IsReadyInterstitial();
        public abstract bool ShowInterstitial(System.Action onClosed = null);

        // ---- App Open ----
        public virtual bool IsReadyAppOpen() => false;
        /// <summary>True while an App Open ad request is in flight (it may become ready shortly).</summary>
        public virtual bool IsAppOpenLoading => false;
        public virtual bool ShowAppOpen(System.Action onClosed = null) { onClosed?.Invoke(); return false; }

        // ---- Ad switches: Remote Config (all on until it says otherwise) AND the player's "Remove Ads" purchase ----
        static bool s_RemoteBanner = true, s_RemoteInterstitial = true, s_RemoteAppOpen = true, s_RemoteNative = true;
        public static bool BannerAllowed => s_RemoteBanner && !AdsRemoved;
        public static bool InterstitialAllowed => s_RemoteInterstitial && !AdsRemoved;
        public static bool AppOpenAllowed => s_RemoteAppOpen && !AdsRemoved;
        /// <summary>The startup native ad (only used by the launch screen's ad flow).</summary>
        public static bool NativeOverlayAllowed => s_RemoteNative && !AdsRemoved;
        /// <summary>Raised when any switch changes (remote or Remove Ads), so the manager can load or release ads.</summary>
        public static event System.Action RemoteAdFlagsChanged;

        public static void SetRemoteAdFlags(bool banner, bool interstitial, bool appOpen, bool nativeOverlay)
        {
            if (banner == s_RemoteBanner && interstitial == s_RemoteInterstitial && appOpen == s_RemoteAppOpen &&
                nativeOverlay == s_RemoteNative)
                return;
            s_RemoteBanner = banner;
            s_RemoteInterstitial = interstitial;
            s_RemoteAppOpen = appOpen;
            s_RemoteNative = nativeOverlay;
            RemoteAdFlagsChanged?.Invoke();
        }

        // ---- Remove Ads (bought in the shop): banner, interstitial, app open and native ads stop for good.
        // Rewarded ads stay: the player chooses to watch them for a reward.
        const string k_AdsRemovedKey = "JigsawPuzzleGame_AdsRemoved";
        static bool s_AdsRemovedLoaded, s_AdsRemoved;

        public static bool AdsRemoved
        {
            get
            {
                if (!s_AdsRemovedLoaded)
                {
                    s_AdsRemovedLoaded = true;
                    s_AdsRemoved = PlayerPrefs.GetInt(k_AdsRemovedKey, 0) == 1;
                }
                return s_AdsRemoved;
            }
        }

        /// <summary>Saved at once; the manager releases any loaded banner / interstitial / app open ad.</summary>
        public static void SetAdsRemoved(bool removed)
        {
            if (removed == AdsRemoved)
                return;
            s_AdsRemoved = removed;
            PlayerPrefs.SetInt(k_AdsRemovedKey, removed ? 1 : 0);
            PlayerPrefs.Save();
            RemoteAdFlagsChanged?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRemoteAdFlags()
        {
            s_RemoteBanner = s_RemoteInterstitial = s_RemoteAppOpen = s_RemoteNative = true;
            s_AdsRemovedLoaded = false;
            RemoteAdFlagsChanged = null;
        }

        // ---- Full-screen ad tracking (shared by all formats) ----
        /// <summary>True while an interstitial, rewarded or app open ad covers the screen.</summary>
        public static bool IsFullscreenAdShowing { get; private set; }
        /// <summary>Realtime (seconds since startup) when the last full-screen ad closed.</summary>
        public static float LastFullscreenClosedAt { get; private set; } = float.NegativeInfinity;
        protected static void MarkFullscreenOpened() { IsFullscreenAdShowing = true; }
        protected static void MarkFullscreenClosed()
        {
            IsFullscreenAdShowing = false;
            LastFullscreenClosedAt = Time.realtimeSinceStartup;
        }
        /// <summary>Wraps a close callback so the shared tracker knows when the ad closed (exactly once).</summary>
        protected static System.Action TrackClose(System.Action onClosed)
        {
            bool done = false;
            return () =>
            {
                if (done) return;
                done = true;
                MarkFullscreenClosed();
                onClosed?.Invoke();
            };
        }

        // ---- Rewarded ----
        public abstract bool IsReadyRewarded();
        public abstract bool ShowRewarded(System.Action onRewarded = null, System.Action onClosed = null);
    }
}
