using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    public class BottomNavController : MonoBehaviour
    {
        [SerializeField] private BottomNavItem[] items;
        [SerializeField] private CanvasGroup canvasGroup;

        private void Awake()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (items == null || items.Length == 0)
                items = GetComponentsInChildren<BottomNavItem>(true);
        }

        public void SetVisible(bool visible)
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }

        public void SetSelected(AppScreenId screenId)
        {
            if (items == null)
                return;

            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null)
                    continue;
                items[i].SetSelected(items[i].ScreenId == screenId);
            }
        }
    }
}
