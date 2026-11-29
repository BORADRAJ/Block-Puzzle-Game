using JigsawPuzzleGame.IAP;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// A Shop "Watch Ad" button: plays a rewarded video and, only when the ad network reports the reward as earned,
    /// adds <see cref="hints"/> Hints to the player's booster storage (the same inventory the play-area Hint and
    /// Magic Hint buttons use). Closing the video early gives nothing. One video at a time; each video rewards once.
    /// Rewarded ads keep working after Remove Ads is bought, as they are the player's own choice.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class RewardedHintButton : MonoBehaviour
    {
        [SerializeField, Min(1)] private int hints = 5;
        [SerializeField] private TMP_Text label;

        /// <summary>True while any rewarded Shop video is playing (blocks a second tap anywhere in the Shop).</summary>
        private static bool adPlaying;

        private Button button;

        public int Hints => hints;

        public void Configure(int amount, TMP_Text buttonLabel)
        {
            hints = Mathf.Max(1, amount);
            label = buttonLabel;
            RefreshLabel();
        }

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClicked);
        }

        private void OnEnable()
        {
            LanguageManager.Changed += RefreshLabel;
            RefreshLabel();
        }

        private void OnDisable()
        {
            LanguageManager.Changed -= RefreshLabel;
        }

        private void RefreshLabel()
        {
            if (label != null)
                label.text = LanguageManager.T("watch_ad_button");
        }

        private void OnClicked()
        {
            if (adPlaying || AdsManagerBase.IsFullscreenAdShowing)
                return;

            IAdsManager ads = AdsManagerBase.Instance;
            if (ads == null || !ads.IsReadyRewarded())
            {
                IAPToast.Show(LanguageManager.T("ad_not_ready"), false);
                GameManager.Instance?.ReportEvent("NO_REWARDS_ADS_FOR_SHOP_HINTS");
                return;
            }

            adPlaying = true;
            bool granted = false;
            int amount = hints;
            bool started = ads.ShowRewarded(
                () =>
                {
                    // Reward callbacks can repeat for one video: grant once.
                    if (granted)
                        return;
                    granted = true;
                    GrantHints(amount);
                },
                () =>
                {
                    adPlaying = false;
                    if (granted)
                        IAPToast.Show(string.Format(LanguageManager.T("hints_added"), amount), true);
                    else
                        IAPToast.Show(LanguageManager.T("ad_watch_full_hints"), false);
                });

            if (!started)
            {
                adPlaying = false;
                IAPToast.Show(LanguageManager.T("ad_not_ready"), false);
            }
        }

        private static void GrantHints(int amount)
        {
            GameData.Hint.Value += amount;
            GameData.Flush();
            Cloud.DataSynchronizationManager.Request(); // back up to the cloud when signed in
            GameManager.Instance?.ReportEvent("GET_HINTS_BY_SHOP_REWARDED_AD",
                new System.Collections.Generic.Dictionary<string, string> { { "Hints", amount.ToString() } });
            Debug.Log("[Shop] +" + amount + " Hints from a rewarded video");
        }
    }
}
