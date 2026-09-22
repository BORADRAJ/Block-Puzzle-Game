using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class BottomNavItem : MonoBehaviour
    {
        [SerializeField] private AppScreenId screenId;
        [SerializeField] private RectTransform root;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private Image selectedBackground;
        [SerializeField] private Button button;
        [SerializeField] private float selectedScale = 1.28f;

        public AppScreenId ScreenId => screenId;

        private void Awake()
        {
            if (root == null)
                root = transform as RectTransform;
            if (button == null)
                button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveListener(OnClicked);
                button.onClick.AddListener(OnClicked);
            }
        }

        private void OnClicked()
        {
            AppNavigator.Instance?.GoTo(screenId);
        }

        public void SetSelected(bool selected)
        {
            if (selectedBackground != null)
                selectedBackground.enabled = selected;
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.fontSize = selected ? 26f : 22f;
                label.fontStyle = FontStyles.Bold;
            }
            if (root != null)
                root.localScale = Vector3.one * (selected ? selectedScale : 1f);
        }
    }
}
