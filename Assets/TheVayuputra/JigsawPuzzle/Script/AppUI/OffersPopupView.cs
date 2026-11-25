using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class OffersPopupView : MonoBehaviour
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button coinPacksButton;
        [SerializeField] private Button noAdsButton;
        [SerializeField] private Button vipButton;

        private void Awake()
        {
            Bind(closeButton, Close);
            Bind(coinPacksButton, () => Open(AppPopupId.CoinPacks));
            Bind(noAdsButton, () => Open(AppPopupId.NoAds));
            Bind(vipButton, () => Open(AppPopupId.Vip));
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private static void Open(AppPopupId id)
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.Open(id);
        }

        private static void Close()
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
            {
                AppPopupHost host = AppNavigator.Instance.PopupHost;
                host.Close(AppPopupId.Offers);
            }
        }
    }
}
