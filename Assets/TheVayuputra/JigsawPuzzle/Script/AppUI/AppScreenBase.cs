using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class AppScreenBase : MonoBehaviour, IAppScreen
    {
        [SerializeField] private AppScreenId screenId;
        [SerializeField] private bool usesBottomNav = true;

        private CanvasGroup canvasGroup;

        public AppScreenId ScreenId => screenId;
        public bool UsesBottomNav => usesBottomNav;

        protected virtual void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        public virtual void Hide()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
        }
    }
}
