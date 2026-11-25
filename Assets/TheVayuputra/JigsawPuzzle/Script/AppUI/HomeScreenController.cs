using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class HomeScreenController : MonoBehaviour
    {
        
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button offersButton;
        [SerializeField] private Button noAdsButton;
        [SerializeField] private Button vipButton;
        [SerializeField] private Button dailyTaskButton;
        [SerializeField] private Button challengeButton;
        [SerializeField] private Button piggyBankButton;
        [SerializeField] private CurrencyBarView currencyBar;
        [SerializeField] private RectTransform brandingRoot;
        [SerializeField] private RectTransform actionRow;

        private void Awake()
        {
            Bind(settingsButton, SettingsPopupController.Show);
            Bind(offersButton, () => OpenPopup(AppPopupId.Offers));
            Bind(noAdsButton, () => OpenPopup(AppPopupId.NoAds));
            Bind(vipButton, () => OpenPopup(AppPopupId.Vip));
            Bind(dailyTaskButton, () => OpenPopup(AppPopupId.DailyReward));
            Bind(challengeButton, () => OpenPopup(AppPopupId.Challenge));
            Bind(piggyBankButton, () => OpenPopup(AppPopupId.PiggyBank));
            if (currencyBar != null)
            {
                Bind(currencyBar.AddButton, AppNavigator.OpenShop); // "+" -> the shared Shop popup
                currencyBar.BindTap(AppNavigator.OpenShop);         // tapping the coin label opens it too
            }
        }

        private void OnEnable()
        {
            PlayEntrance();
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void PlayEntrance()
        {
            if (brandingRoot != null)
            {
                brandingRoot.localScale = Vector3.one * 0.86f;
                brandingRoot.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true);
            }

            if (actionRow != null)
            {
                Vector2 pos = actionRow.anchoredPosition;
                actionRow.anchoredPosition = pos + new Vector2(0f, -80f);
                actionRow.DOAnchorPos(pos, 0.3f).SetEase(Ease.OutCubic).SetUpdate(true);
            }
        }

        
        private static void OpenPopup(AppPopupId id)
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.Open(id);
        }
    }
}
