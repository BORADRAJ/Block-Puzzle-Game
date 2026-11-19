using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Level Completed popup: shows the finished picture, grants 20 coins on CLAIM or 3x (60) after a rewarded ad,
    /// exactly once per completion, then continues with the existing CanvasUIManager.OnContinue flow.
    /// </summary>
    public class LevelCompleteRewardView : MonoBehaviour
    {
        [SerializeField] private CanvasUIManager manager;
        [SerializeField] private Image picture;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button rewardAdButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private TextMeshProUGUI amountLabel;
        [SerializeField] private TextMeshProUGUI claimAmountLabel;
        [SerializeField] private TextMeshProUGUI adAmountLabel;
        [SerializeField] private TextMeshProUGUI balanceLabel;

        private bool granted;
        private bool adPending;

        private void Awake()
        {
            claimButton.onClick.AddListener(OnClaim);
            rewardAdButton.onClick.AddListener(OnRewardAd);
            if (homeButton != null) homeButton.onClick.AddListener(OnHome);
            CurrencyManager.BalanceChanged += ShowBalance;
        }

        private void OnDestroy() => CurrencyManager.BalanceChanged -= ShowBalance;

        private void OnEnable() => Prepare();

        /// <summary>Resets the one-time grant and shows this completion's picture, reward and balance.</summary>
        public void Prepare()
        {
            granted = false;
            adPending = false;
            int coins = EventRewardService.LevelCompleteCoins;
            amountLabel.text = coins.ToString();
            claimAmountLabel.text = coins.ToString();
            adAmountLabel.text = (coins * EventRewardService.LevelCompleteAdMultiplier).ToString();
            claimButton.interactable = rewardAdButton.interactable = true;
            ShowBalance(CurrencyManager.Balance);
            ShowPicture();
        }

        private void ShowPicture()
        {
            if (picture == null || LevelManager.Instance == null) return;
            if (LevelManager.Instance.LastCompletedPlayLevel <= 0)
            {
                picture.enabled = false; // nothing finished yet (popup object is active at scene load)
                return;
            }
            Level level = LevelManager.Instance.GetLevel(LevelManager.Instance.LastCompletedPlayLevel);
            Sprite sprite = level != null ? level.GetSourceImage() : null;
            picture.sprite = sprite;
            picture.enabled = sprite != null;
            // Fill the frame without stretching: the envelope fitter crops the overflow via the parent mask.
            AspectRatioFitter cover = picture.GetComponent<AspectRatioFitter>();
            if (cover != null && sprite != null)
                cover.aspectRatio = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
        }

        private void ShowBalance(int balance)
        {
            if (balanceLabel != null) balanceLabel.text = balance.ToString("N0");
        }

        private void Grant(int coins)
        {
            if (granted) return;
            granted = true;
            claimButton.interactable = rewardAdButton.interactable = false;
            CurrencyManager.AddCoins(coins);
            GameData.Flush();
        }

        private void OnClaim()
        {
            if (granted || adPending) return;
            Grant(EventRewardService.LevelCompleteCoins);
            manager.OnContinue();
        }

        private void OnRewardAd()
        {
            if (granted || adPending) return;
            if (AdsManagerBase.Instance == null || !AdsManagerBase.Instance.IsReadyRewarded())
            {
                manager.ShowToast("No ads available right now!");
                return;
            }
            adPending = true;
            bool rewarded = false;
            bool started = AdsManagerBase.Instance.ShowRewarded(() => rewarded = true, () =>
            {
                adPending = false;
                if (!rewarded) return;
                Grant(EventRewardService.LevelCompleteCoins * EventRewardService.LevelCompleteAdMultiplier);
                manager.OnContinue();
            });
            if (!started)
            {
                adPending = false;
                manager.ShowToast("No ads available right now!");
            }
        }

        /// <summary>Home: keeps the base reward, then returns to the home screen.</summary>
        private void OnHome()
        {
            if (adPending) return;
            Grant(EventRewardService.LevelCompleteCoins);
            manager.OnBackHomeAfterWin();
        }
    }
}
