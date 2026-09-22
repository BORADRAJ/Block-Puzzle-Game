using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class HomeScreenController : MonoBehaviour
    {
        [SerializeField] private Button jigsawSlideButton;
        [SerializeField] private Button selectCategoryButton;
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
            Bind(jigsawSlideButton, OnJigsawSlide);
            Bind(selectCategoryButton, OnSelectCategory);
            Bind(settingsButton, () => OpenPopup(AppPopupId.Settings));
            Bind(offersButton, () => OpenPopup(AppPopupId.Offers));
            Bind(noAdsButton, () => OpenPopup(AppPopupId.NoAds));
            Bind(vipButton, () => OpenPopup(AppPopupId.Vip));
            Bind(dailyTaskButton, () => OpenPopup(AppPopupId.DailyReward));
            Bind(challengeButton, () => OpenPopup(AppPopupId.Challenge));
            Bind(piggyBankButton, () => OpenPopup(AppPopupId.PiggyBank));
            if (currencyBar != null && currencyBar.AddButton != null)
                Bind(currencyBar.AddButton, () => AppNavigator.Instance?.GoTo(AppScreenId.Shop));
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

        private void OnJigsawSlide()
        {
            GameplayLauncher.PlayFrontierLevel();
        }

        private void OnSelectCategory()
        {
            AppNavigator.Instance?.GoTo(AppScreenId.Category);
        }

        private static void OpenPopup(AppPopupId id)
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.Open(id);
        }
    }
}
