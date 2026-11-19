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

        // ---- Rewarded ----
        public abstract bool IsReadyRewarded();
        public abstract bool ShowRewarded(System.Action onRewarded = null, System.Action onClosed = null);
    }
}
