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

        // ---- Interstitial ----
        public abstract bool IsReadyInterstitial();
        public abstract bool ShowInterstitial(System.Action onClosed = null);

        // ---- App Open ----
        public virtual bool IsReadyAppOpen() => false;
        public virtual bool ShowAppOpen(System.Action onClosed = null) { onClosed?.Invoke(); return false; }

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
