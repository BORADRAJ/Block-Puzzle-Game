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
        }

        private void OnEnable()
        {
            CurrencyManager.BalanceChanged += Show;
            Show(CurrencyManager.Balance);
        }

        private void OnDisable()
        {
            CurrencyManager.BalanceChanged -= Show;
        }

        private void Show(int balance)
        {
            if (label != null)
                label.text = balance.ToString("N0");
        }
    }
}
