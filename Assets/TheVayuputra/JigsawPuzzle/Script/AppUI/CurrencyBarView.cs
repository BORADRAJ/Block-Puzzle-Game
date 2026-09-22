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

        private void OnEnable()
        {
            CurrencyManager.BalanceChanged += OnBalanceChanged;
            SetAmount(CurrencyManager.Balance);
        }

        private void OnDisable()
        {
            CurrencyManager.BalanceChanged -= OnBalanceChanged;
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
    }
}
