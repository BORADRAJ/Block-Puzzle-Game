using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>Event Center rows: Lucky Spin, Daily Reward, Free Coins, Watch AD (n/5) and Playtime bonus.</summary>
    public class EventCenterView : MonoBehaviour
    {
        [SerializeField] private Button spinButton;
        [SerializeField] private Button dailyButton;
        [SerializeField] private Button freeCoinsButton;
        [SerializeField] private TextMeshProUGUI freeCoinsLabel;
        [SerializeField] private Button watchAdButton;
        [SerializeField] private TextMeshProUGUI watchAdLabel;
        [SerializeField] private TextMeshProUGUI adProgressLabel;
        [SerializeField] private RectTransform adProgressFill;
        [SerializeField] private Button playtimeButton;
        [SerializeField] private CanvasGroup notice;
        [SerializeField] private TextMeshProUGUI noticeLabel;

        private bool adPending;
        private float noticeUntil;

        private void Awake()
        {
            spinButton.onClick.AddListener(() => Open(AppPopupId.LuckySpin));
            dailyButton.onClick.AddListener(() => Open(AppPopupId.DailyReward));
            freeCoinsButton.onClick.AddListener(OnFreeCoins);
            watchAdButton.onClick.AddListener(OnWatchAd);
            playtimeButton.onClick.AddListener(() => ShowNotice("Playtime bonus is coming soon!"));
            EventRewardService.Changed += Refresh;
        }

        private void OnDestroy() => EventRewardService.Changed -= Refresh;
        private void OnEnable() => Refresh();

        private void Update()
        {
            if (notice != null && notice.alpha > 0f && Time.unscaledTime > noticeUntil)
                notice.alpha = Mathf.MoveTowards(notice.alpha, 0f, Time.unscaledDeltaTime * 4f);
        }

        private void Refresh()
        {
            bool free = EventRewardService.CanClaimFreeCoins;
            freeCoinsButton.interactable = free;
            freeCoinsLabel.text = free ? "Collect" : "Claimed";

            int watched = EventRewardService.AdCoinsWatchedToday;
            adProgressLabel.text = $"{watched}/{EventRewardService.AdCoinsDailyLimit}";
            if (adProgressFill != null)
            {
                float f = (float)watched / EventRewardService.AdCoinsDailyLimit;
                adProgressFill.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
                adProgressFill.gameObject.SetActive(watched > 0);
            }
            watchAdButton.interactable = EventRewardService.CanWatchAdForCoins && !adPending;
            watchAdLabel.text = EventRewardService.CanWatchAdForCoins ? "Free" : "Done";
        }

        private void OnFreeCoins()
        {
            if (EventRewardService.TryClaimFreeCoins((RectTransform)freeCoinsButton.transform))
                ShowNotice($"+{EventRewardService.FreeCoinsAmount} coins!");
        }

        private void OnWatchAd()
        {
            if (adPending || !EventRewardService.CanWatchAdForCoins) return;
            if (AdsManagerBase.Instance == null || !AdsManagerBase.Instance.IsReadyRewarded())
            {
                ShowNotice("No ads available right now!");
                return;
            }
            adPending = true;
            bool rewarded = false;
            Refresh();
            bool started = AdsManagerBase.Instance.ShowRewarded(() => rewarded = true, () =>
            {
                adPending = false;
                if (rewarded && EventRewardService.GrantAdCoins((RectTransform)watchAdButton.transform))
                    ShowNotice($"+{EventRewardService.AdCoinsAmount} coins!");
                Refresh();
            });
            if (!started)
            {
                adPending = false;
                ShowNotice("No ads available right now!");
                Refresh();
            }
        }

        private void ShowNotice(string message)
        {
            if (notice == null) return;
            noticeLabel.text = message;
            notice.alpha = 1f;
            noticeUntil = Time.unscaledTime + 1.6f;
        }

        private static void Open(AppPopupId id)
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.Open(id);
        }
    }
}
