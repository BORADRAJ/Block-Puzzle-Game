using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.IAP
{
    /// <summary>
    /// A shop price button bound to one product: shows Google Play's localized price ("..." while loading,
    /// "Owned" for a one-time product already bought), is disabled while the store is unavailable or a purchase
    /// is running, and starts the purchase. Rewards are delivered by <see cref="IAPManager"/>, never here.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class IAPButton : MonoBehaviour
    {
        [SerializeField] private string productId;
        [SerializeField] private TMP_Text priceLabel;

        private Button button;

        public string ProductId => productId;

        public void Configure(string id, TMP_Text label)
        {
            productId = id;
            priceLabel = label;
            Refresh();
        }

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClicked);
        }

        private void OnEnable()
        {
            IAPManager.Changed += Refresh;
            IAPManager.PurchaseFinished += OnPurchaseFinished;
            LanguageManager.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            IAPManager.Changed -= Refresh;
            IAPManager.PurchaseFinished -= OnPurchaseFinished;
            LanguageManager.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (button == null)
                button = GetComponent<Button>();
            bool interactable;
            string text;
            if (IAPManager.IsOwned(productId) && IAPCatalog.Find(productId)?.Type == UnityEngine.Purchasing.ProductType.NonConsumable)
            {
                text = LanguageManager.T("iap_owned_label");
                interactable = false;
            }
            else if (IAPManager.State == IAPManager.StoreState.Connecting)
            {
                text = "...";
                interactable = false;
            }
            else if (IAPManager.IsAvailable(productId))
            {
                text = IAPManager.PriceOf(productId);
                interactable = !IAPManager.IsBusy;
            }
            else
            {
                text = "—"; // billing unavailable or product not set up in Play Console
                interactable = true; // a tap explains why and retries the connection
            }
            if (priceLabel != null)
                priceLabel.text = text;
            button.interactable = interactable;
        }

        private void OnClicked()
        {
            IAPManager.Result result = IAPManager.Buy(productId, (RectTransform)transform);
            if (result != IAPManager.Result.Success)
                Notify(result); // started purchases report through PurchaseFinished
        }

        private void OnPurchaseFinished(string id, IAPManager.Result result, IAPReward reward)
        {
            if (id == productId)
                Notify(result);
        }

        private static void Notify(IAPManager.Result result)
        {
            switch (result)
            {
                case IAPManager.Result.Success: IAPToast.Show(LanguageManager.T("iap_success"), true); break;
                case IAPManager.Result.Cancelled: IAPToast.Show(LanguageManager.T("iap_cancelled"), false); break;
                case IAPManager.Result.Pending: IAPToast.Show(LanguageManager.T("iap_pending"), false); break;
                case IAPManager.Result.AlreadyOwned: IAPToast.Show(LanguageManager.T("iap_owned"), false); break;
                case IAPManager.Result.Busy: IAPToast.Show(LanguageManager.T("iap_busy"), false); break;
                case IAPManager.Result.Unavailable: IAPToast.Show(LanguageManager.T("iap_unavailable"), false); break;
                default: IAPToast.Show(LanguageManager.T("iap_failed"), false); break;
            }
        }
    }
}
