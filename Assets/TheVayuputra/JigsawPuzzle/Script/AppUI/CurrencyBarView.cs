using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class CurrencyBarView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI amountLabel;
        [SerializeField] private Button addButton;

        public Button AddButton => addButton;

        private void Awake()
        {
            ApplyGlobalCoinTypography();
        }

        /// <summary>Makes the whole coin label tappable (same action as the "+" button).</summary>
        public void BindTap(UnityEngine.Events.UnityAction action)
        {
            Image hit = GetComponent<Image>();
            if (hit == null)
                return;
            hit.raycastTarget = true;
            Button button = GetComponent<Button>();
            if (button == null)
            {
                button = gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void OnEnable()
        {
            ApplyGlobalCoinTypography();
            CoinCollectionManager.DisplayChanged += OnBalanceChanged;
            CoinCollectionManager.RegisterTarget((RectTransform)transform); // collected coins fly here
            SetAmount(CoinCollectionManager.DisplayBalance);
        }

        private void OnDisable()
        {
            CoinCollectionManager.DisplayChanged -= OnBalanceChanged;
            CoinCollectionManager.UnregisterTarget((RectTransform)transform);
        }

        public void SetAmount(int amount)
        {
            SetDisplay(amount.ToString());
        }

        public void SetDisplay(string text)
        {
            if (amountLabel != null)
                amountLabel.text = text;
        }

        private void OnBalanceChanged(int amount)
        {
            SetAmount(amount);
        }

        /// <summary>
        /// Currency is part of the permanent HUD, so it uses the same display face as the
        /// rest of the game's branded UI rather than a prefab-specific regular font.
        /// </summary>
        private void ApplyGlobalCoinTypography()
        {
            if (amountLabel == null || UiKit.BoldFont == null)
                return;

            amountLabel.font = UiKit.BoldFont;
            amountLabel.fontSharedMaterial = UiKit.BoldFont.material;
            // BoldFont is already an ExtraBold face; avoid applying synthetic bold on top.
            amountLabel.fontStyle = FontStyles.Normal;
        }
    }
}
