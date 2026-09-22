using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    [RequireComponent(typeof(Button))]
    public class StyledUiButton : MonoBehaviour
    {
        [SerializeField] private UiButtonColor color = UiButtonColor.Green;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private bool applyOnEnable = true;

        public Button Button { get; private set; }

        private void Awake()
        {
            Button = GetComponent<Button>();
            if (background == null)
                background = GetComponent<Image>();
            if (label == null)
                label = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        private void OnEnable()
        {
            if (applyOnEnable)
                ApplyTheme();
        }

        public void SetLabel(string text)
        {
            if (label == null)
                label = GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.text = text;
        }

        public void ApplyTheme(UITheme theme = null)
        {
            theme ??= UITheme.Active;
            if (theme == null)
                return;

            if (background == null)
                background = GetComponent<Image>();
            if (background != null)
                background.color = theme.GetButtonColor(color);

            if (label == null)
                label = GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.color = Color.white;
                if (theme.titleFont != null)
                    label.font = theme.titleFont;
                label.fontSize = theme.buttonSize;
            }

            RectTransform rect = transform as RectTransform;
            if (rect != null)
            {
                Vector2 size = rect.sizeDelta;
                size.x = Mathf.Max(size.x, theme.minTouchSize);
                size.y = Mathf.Max(size.y, theme.minTouchSize * 0.7f);
                rect.sizeDelta = size;
            }
        }
    }
}
