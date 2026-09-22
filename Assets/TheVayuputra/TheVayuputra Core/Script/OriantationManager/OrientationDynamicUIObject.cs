using UnityEngine;
namespace TheVayuputra.Core
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class OrientationDynamicUIObject : MonoBehaviour
    {
        [System.Serializable]
        public struct RectData
        {
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            public Vector2 pivot;
            public Vector2 anchoredPosition;
        }

        [Header("Portrait")]
        public RectData portrait;

        [Header("Landscape")]
        public RectData landscape;

        RectTransform rect;

        void OnEnable()
        {
            rect = GetComponent<RectTransform>();
            if(Application.isPlaying)
            {                
                OrientationManager.Instance.OnOrientationChanged += ApplyOrientationChanged;
                ApplyOrientationChanged(OrientationManager.Instance.IsPortrait);
            }
        }

        void OnDisable()
        {
            if(Application.isPlaying)
            {  
                OrientationManager.Instance.OnOrientationChanged -= ApplyOrientationChanged;
            }
        }

        void ApplyOrientationChanged(bool isPortrait)
        {
            RectData data = isPortrait ? portrait : landscape;

            rect.anchorMin = data.anchorMin;
            rect.anchorMax = data.anchorMax;
            rect.pivot = data.pivot;
            rect.anchoredPosition = data.anchoredPosition;
        }
        #if UNITY_EDITOR
                void Update()
                {
                    if(!Application.isPlaying)
                    {
                        ApplyOrientationChanged( Screen.height > Screen.width);
                    }
                }
        #endif
    }
}