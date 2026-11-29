using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool applyTop = true;
        [SerializeField] private bool applyBottom = true;
        [SerializeField] private bool applyLeft = true;
        [SerializeField] private bool applyRight = true;

        // Screen.safeArea must lie inside the screen. Allow one pixel of rounding.
        private const float PixelTolerance = 1f;

        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void OnEnable()
        {
            rectTransform = GetComponent<RectTransform>();
            if (Application.isPlaying)
                SafeAreaManager.Changed += Apply; // the manager watches the screen; no per-frame check here
            Apply();
        }

        private void OnDisable()
        {
            SafeAreaManager.Changed -= Apply;
        }

        private void Update()
        {
            // While playing, SafeAreaManager reports changes. In Edit mode (Device Simulator) keep watching here.
            if (Application.isPlaying)
                return;
            if (Screen.safeArea != lastSafeArea ||
                Screen.width != lastScreenSize.x ||
                Screen.height != lastScreenSize.y)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();

            float screenW = Screen.width;
            float screenH = Screen.height;
            if (screenW < 2f || screenH < 2f)
                return;

            Rect safe = Screen.safeArea;
            if (safe.width < 2f || safe.height < 2f)
                safe = new Rect(0f, 0f, screenW, screenH);

            // In the Editor (not playing), Screen.safeArea can describe the Device
            // Simulator while Screen.width/height describe another view. Dividing one
            // by the other gives anchors above 1 and pushes the UI off screen.
            // The same happens in the Game view while a Simulator window is open.
            // Never apply such a pair: use the full screen until a consistent one arrives.
            bool consistent =
                safe.xMin >= -PixelTolerance &&
                safe.yMin >= -PixelTolerance &&
                safe.xMax <= screenW + PixelTolerance &&
                safe.yMax <= screenH + PixelTolerance;

            if (!consistent)
            {
                SetAnchors(Vector2.zero, Vector2.one);
                return;
            }

            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int((int)screenW, (int)screenH);

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= screenW;
            min.y /= screenH;
            max.x /= screenW;
            max.y /= screenH;

            if (!applyLeft) min.x = 0f;
            if (!applyBottom) min.y = 0f;
            if (!applyRight) max.x = 1f;
            if (!applyTop) max.y = 1f;

            if (float.IsNaN(min.x) || float.IsNaN(min.y) || float.IsNaN(max.x) || float.IsNaN(max.y))
                return;

            min.x = Mathf.Clamp01(min.x);
            min.y = Mathf.Clamp01(min.y);
            max.x = Mathf.Clamp01(max.x);
            max.y = Mathf.Clamp01(max.y);

            SetAnchors(min, max);
        }

        // Only writes values that actually changed, so the scene is not marked
        // dirty in Edit mode when nothing moved.
        private void SetAnchors(Vector2 min, Vector2 max)
        {
            if (rectTransform.anchorMin != min)
                rectTransform.anchorMin = min;
            if (rectTransform.anchorMax != max)
                rectTransform.anchorMax = max;
            if (rectTransform.offsetMin != Vector2.zero)
                rectTransform.offsetMin = Vector2.zero;
            if (rectTransform.offsetMax != Vector2.zero)
                rectTransform.offsetMax = Vector2.zero;
        }
    }
}
