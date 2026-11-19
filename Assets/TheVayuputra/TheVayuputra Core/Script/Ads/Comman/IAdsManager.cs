namespace TheVayuputra.Core
{
    public interface IAdsManager
    {
        void Initialize();

        bool IsReadyBanner();
        bool ShowBanner();
        bool HideBanner();

        bool IsReadyNativeOverlay();
        bool ShowNativeOverlay();
        bool HideNativeOverlay();

        // Native overlay loading lifecycle (used by the startup loading screen).
        event System.Action NativeOverlayLoaded;
        event System.Action<string> NativeOverlayFailed;
        bool IsNativeOverlayLoaded { get; }
        bool IsNativeOverlayLoading { get; }
        /// <summary>Starts at most one native overlay request. Raises Loaded/Failed when finished.</summary>
        bool RequestNativeOverlay();
        /// <summary>Shows the loaded native overlay inside a vertical band of the screen (0..1 from the top).</summary>
        bool ShowNativeOverlayInArea(float topNormalized, float heightNormalized);

        bool IsReadyInterstitial();
        bool ShowInterstitial(System.Action onClosed = null);

        bool IsReadyRewarded();
        bool ShowRewarded(System.Action onRewarded = null, System.Action onClosed = null);
    }
}
