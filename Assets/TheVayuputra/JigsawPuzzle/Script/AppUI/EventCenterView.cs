using System;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Event Center rows: Lucky Spin, Daily Reward, Free Coins (every 20 minutes), Watch AD and Playtime bonus.
    /// The screen has its own canvas, which needs its own raycaster: without it no button here receives taps.
    /// </summary>
    [RequireComponent(typeof(GraphicRaycaster))]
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
        private float nextRefresh;
        private float fullBarUntil;

        private void Awake()
        {
            spinButton.onClick.AddListener(() => Open(AppPopupId.LuckySpin));
            dailyButton.onClick.AddListener(() => Open(AppPopupId.DailyReward));
            freeCoinsButton.onClick.AddListener(OnFreeCoins);
            watchAdButton.onClick.AddListener(OnWatchAd);
            playtimeButton.onClick.AddListener(() => PlaytimeBonusPopup.Show(Host));
            EventRewardService.Changed += Refresh;
        }

        private void OnDestroy() => EventRewardService.Changed -= Refresh;
        private void OnEnable() => Refresh();

        private void Update()
        {
            if (Time.unscaledTime >= nextRefresh)
                Refresh(); // free-coins countdown

            if (notice != null && notice.alpha > 0f && Time.unscaledTime > noticeUntil)
                notice.alpha = Mathf.MoveTowards(notice.alpha, 0f, Time.unscaledDeltaTime * 4f);
        }

        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + 0.5f;

            TimeSpan wait = EventRewardService.TimeToNextFreeCoins;
            bool free = wait <= TimeSpan.Zero;
            freeCoinsButton.interactable = free;
            int seconds = (int)Math.Ceiling(wait.TotalSeconds);
            freeCoinsLabel.text = free ? "Collect" : $"{seconds / 60:00}:{seconds % 60:00}";

            // The bar fills over five ads, shows 5/5 for a moment and starts again.
            int steps = EventRewardService.AdCoinsBarSteps;
            int watched = EventRewardService.AdCoinsWatchedToday % steps;
            if (watched == 0 && Time.unscaledTime < fullBarUntil)
                watched = steps;
            adProgressLabel.text = $"{watched}/{steps}";
            if (adProgressFill != null)
            {
                adProgressFill.anchorMax = new Vector2((float)watched / steps, 1f);
                adProgressFill.gameObject.SetActive(watched > 0);
            }
            watchAdButton.interactable = !adPending;
            watchAdLabel.text = "Free";
        }

        private void OnFreeCoins()
        {
            if (EventRewardService.TryClaimFreeCoins((RectTransform)freeCoinsButton.transform))
                ShowNotice($"+{EventRewardService.FreeCoinsAmount} coins!");
        }

        private void OnWatchAd()
        {
            if (adPending) return;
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
                if (rewarded)
                {
                    fullBarUntil = Time.unscaledTime + 2f;
                    EventRewardService.GrantAdCoins((RectTransform)watchAdButton.transform);
                    ShowNotice($"+{EventRewardService.AdCoinsAmount} coins!");
                }
                else
                {
                    ShowNotice("Watch the full video to get coins.");
                }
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

        private static AppPopupHost Host => AppNavigator.Instance != null ? AppNavigator.Instance.PopupHost : null;

        private static void Open(AppPopupId id)
        {
            if (Host != null)
                Host.Open(id);
        }
    }
}
