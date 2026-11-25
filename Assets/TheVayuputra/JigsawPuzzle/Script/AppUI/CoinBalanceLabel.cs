using TMPro;
using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>Shows the player's live coin balance (CurrencyManager) and updates when it changes.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class CoinBalanceLabel : MonoBehaviour
    {
        private TMP_Text label;

        private void Awake()
        {
            label = GetComponent<TMP_Text>();
            ApplyGlobalCoinTypography();
        }

        private void OnEnable()
        {
            ApplyGlobalCoinTypography();
            CoinCollectionManager.DisplayChanged += Show;
            Show(CoinCollectionManager.DisplayBalance);
        }

        private void OnDisable()
        {
            CoinCollectionManager.DisplayChanged -= Show;
        }

        private void Show(int balance)
        {
            if (label != null)
                label.text = balance.ToString("N0");
        }

        private void ApplyGlobalCoinTypography()
        {
            if (label == null || UiKit.BoldFont == null)
                return;

            label.font = UiKit.BoldFont;
            label.fontSharedMaterial = UiKit.BoldFont.material;
            label.fontStyle = FontStyles.Normal;
        }
    }
}
