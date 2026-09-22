using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    [RequireComponent(typeof(Image))]
    public class UiCard : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private bool applyOnEnable = true;

        private void OnEnable()
        {
            if (applyOnEnable)
                ApplyTheme();
        }

        public void ApplyTheme(UITheme theme = null)
        {
            theme ??= UITheme.Active;
            if (theme == null)
                return;
            if (background == null)
                background = GetComponent<Image>();
            if (background != null)
                background.color = theme.cardFill;
        }
    }
}
