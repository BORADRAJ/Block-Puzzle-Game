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

        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void OnEnable()
        {
            rectTransform = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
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

            lastSafeArea = safe;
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

            rectTransform.anchorMin = min;
            rectTransform.anchorMax = max;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
