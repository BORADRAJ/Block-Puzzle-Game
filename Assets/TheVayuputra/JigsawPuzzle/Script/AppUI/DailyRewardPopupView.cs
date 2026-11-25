using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Shows the 7-day daily reward cycle from DailyRewardService and claims today's reward.
    /// Closing stays with SimplePopupView on the same popup.
    /// </summary>
    public class DailyRewardPopupView : MonoBehaviour
    {
        [Serializable]
        public class DayTile
        {
            public Image background;
            public TextMeshProUGUI dayLabel;
            public TextMeshProUGUI amountLabel;
            public GameObject rewardIcon;
            [Tooltip("Optional check shown when claimed (Day 7 has no claimed sprite of its own).")]
            public GameObject claimedMark;
            [Tooltip("Optional badge shown behind the label on today's tile (e.g. the blue \"Today\" tag).")]
            public GameObject todayTag;
        }

        [SerializeField] private DayTile[] days = new DayTile[EconomySettings.DailyRewardDays];
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite todaySprite;
        [SerializeField] private Sprite claimedSprite;
        [SerializeField] private Button claimButton;
        [SerializeField] private TextMeshProUGUI claimLabel;
        [SerializeField] private string claimText = "Claim";
        [SerializeField] private string claimedText = "Come back tomorrow";
        [SerializeField] private Color dayTextColor = new Color32(0x5A, 0x1E, 0x0E, 0xFF);
        [SerializeField] private Color todayTextColor = new Color32(0x1D, 0x7A, 0x1D, 0xFF);

        private Tween punch;

        private void Awake()
        {
            if (claimButton != null)
                claimButton.onClick.AddListener(OnClaimClicked);
        }

        private void OnDestroy()
        {
            if (claimButton != null)
                claimButton.onClick.RemoveListener(OnClaimClicked);
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void OnDisable()
        {
            punch?.Kill(true);
            punch = null;
        }

        public void Refresh()
        {
            DailyRewardService.Status status = DailyRewardService.GetStatus();
            for (int i = 0; i < days.Length; i++)
                RefreshTile(i, status);

            if (claimButton != null)
                claimButton.interactable = status.CanClaim;
            if (claimLabel != null)
                claimLabel.text = status.CanClaim ? claimText : claimedText;
        }

        private void RefreshTile(int index, DailyRewardService.Status status)
        {
            DayTile tile = days[index];
            if (tile == null)
                return;

            bool claimed = status.IsClaimed(index);
            bool today = index == status.TodayIndex && status.CanClaim;
            bool isLast = index == days.Length - 1;
            EconomySettings.DailyReward reward = EconomySettings.GetDailyReward(index);

            // Day 7 keeps its own special frame; days 1-6 swap between normal / today / claimed.
            if (tile.background != null && !isLast)
                tile.background.sprite = claimed ? claimedSprite : today ? todaySprite : normalSprite;

            if (tile.dayLabel != null && !isLast)
            {
                tile.dayLabel.text = today ? "Today" : "Day " + (index + 1);
                tile.dayLabel.color = today ? todayTextColor : dayTextColor;
            }

            if (tile.amountLabel != null)
            {
                tile.amountLabel.gameObject.SetActive(!claimed || isLast);
                tile.amountLabel.text = isLast ? FormatMega(reward) : reward.coins.ToString("N0");
            }
            if (tile.rewardIcon != null)
                tile.rewardIcon.SetActive(!claimed || isLast);
            if (tile.claimedMark != null)
                tile.claimedMark.SetActive(claimed);
            if (tile.todayTag != null)
                tile.todayTag.SetActive(today);
        }

        private static string FormatMega(EconomySettings.DailyReward reward)
        {
            string text = "Mega Gift\n+" + reward.coins.ToString("N0") + " Coins";
            if (reward.hints > 0)
                text += " + " + reward.hints + (reward.hints == 1 ? " hint" : " hints");
            return text;
        }

        private void OnClaimClicked()
        {
            DailyRewardService.Status before = DailyRewardService.GetStatus();
            if (!before.CanClaim)
                return;

            // Disable first so a double tap in the same frame cannot reach the service twice.
            if (claimButton != null)
                claimButton.interactable = false;
            DayTile today = days[before.TodayIndex];
            RectTransform from = today != null && today.background != null ? today.background.rectTransform : (RectTransform)claimButton.transform;
            if (!DailyRewardService.TryClaim(out _, from))
            {
                Refresh();
                return;
            }

            Refresh();
            DayTile tile = days[before.TodayIndex];
            if (tile != null && tile.background != null)
            {
                punch?.Kill(true);
                punch = tile.background.rectTransform.DOPunchScale(Vector3.one * 0.15f, 0.35f, 6, 0.6f).SetUpdate(true);
            }
        }
    }
}
