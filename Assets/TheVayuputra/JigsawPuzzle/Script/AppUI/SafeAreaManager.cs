using System;
using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// The one place that knows the screen's safe area: the part not covered by the status bar, the navigation bar
    /// (gesture or three-button), the display cutout (notch) and rounded corners, as Android reports them to Unity.
    ///
    /// On Android it also turns on edge-to-edge the way Google Play asks for apps targeting SDK 35+
    /// (AndroidX EdgeToEdge.enable through the CloudSave plugin). Backgrounds may draw edge to edge; interactive UI
    /// stays inside <see cref="Normalized"/> (SafeAreaFitter, popups, the play area and the loading screen use it).
    ///
    /// The safe area is re-read a few times a second and when the app regains focus (rotation, window resize, a
    /// navigation mode change), not every frame, and <see cref="Changed"/> is raised only when it really changed.
    /// </summary>
    public sealed class SafeAreaManager : MonoBehaviour
    {
        private const float CheckInterval = 0.25f;

        /// <summary>The safe area or the screen size changed.</summary>
        public static event Action Changed;

        /// <summary>Safe area in screen pixels (clamped to the screen).</summary>
        public static Rect Pixels { get; private set; }

        /// <summary>Safe area as 0..1 of the screen; use for anchors (anchorMin = position, anchorMax = max).</summary>
        public static Rect Normalized { get; private set; } = new Rect(0f, 0f, 1f, 1f);

        private static SafeAreaManager instance;
        private static Vector2Int lastScreen;
        private static Rect lastSafe;
        private float nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (instance != null)
                return;
            var go = new GameObject("SafeAreaManager");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SafeAreaManager>();
            EnableEdgeToEdge();
            Refresh(true);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + CheckInterval;
            Refresh(false);
        }

        private void OnApplicationFocus(bool focus)
        {
            if (focus)
                Refresh(false);
        }

        /// <summary>Re-reads the safe area; raises <see cref="Changed"/> when it differs.</summary>
        public static void Refresh(bool force)
        {
            int w = Screen.width, h = Screen.height;
            if (w < 2 || h < 2)
                return;
            Rect safe = Screen.safeArea;
            if (!force && safe == lastSafe && w == lastScreen.x && h == lastScreen.y)
                return;
            lastSafe = safe;
            lastScreen = new Vector2Int(w, h);

            // Clamp to the screen (the Editor's Device Simulator can briefly report another device's area).
            float xMin = Mathf.Clamp(safe.xMin, 0f, w), yMin = Mathf.Clamp(safe.yMin, 0f, h);
            float xMax = Mathf.Clamp(safe.xMax, xMin, w), yMax = Mathf.Clamp(safe.yMax, yMin, h);
            if (xMax - xMin < w * 0.5f || yMax - yMin < h * 0.5f)
            {
                xMin = yMin = 0f;
                xMax = w;
                yMax = h;
            }
            Pixels = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            Normalized = Rect.MinMaxRect(xMin / w, yMin / h, xMax / w, yMax / h);
            Debug.Log("[SafeArea] screen " + w + "x" + h + ", safe " + Pixels + " (top inset " + (h - yMax) +
                      " px, bottom " + yMin + " px)");
            Changed?.Invoke();
        }

        /// <summary>Usable canvas size for a popup on a canvas of <paramref name="canvasSize"/>.</summary>
        public static Vector2 SafeSize(Vector2 canvasSize) =>
            new Vector2(canvasSize.x * Normalized.width, canvasSize.y * Normalized.height);

        /// <summary>Offset that moves something centred on the canvas to the centre of the safe area.</summary>
        public static Vector2 CentreOffset(Vector2 canvasSize) =>
            new Vector2((Normalized.center.x - 0.5f) * canvasSize.x, (Normalized.center.y - 0.5f) * canvasSize.y);

        private static void EnableEdgeToEdge()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var java = new AndroidJavaClass("com.playcity.cloudsave.EdgeToEdgeSupport"))
                    java.CallStatic("enable", activity);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[SafeArea] Edge-to-edge: " + e.Message);
            }
#endif
        }
    }
}
