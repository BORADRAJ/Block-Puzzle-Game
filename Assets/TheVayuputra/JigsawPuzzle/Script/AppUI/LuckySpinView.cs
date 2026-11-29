using DG.Tweening;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Lucky-spin wheel: one free spin per day, then spins via rewarded ad. The prize is chosen first
    /// (EventRewardService.PickSpinIndex) and the wheel is animated to land on it; the reward is granted once.
    /// </summary>
    public class LuckySpinView : MonoBehaviour
    {
        [SerializeField] private RectTransform wheel;
        [SerializeField] private Button spinButton;
        [SerializeField] private GameObject adIcon;
        [SerializeField] private TextMeshProUGUI spinLabel;
        [SerializeField] private TextMeshProUGUI timerLabel;
        [SerializeField] private GameObject timerRow;
        [SerializeField] private Button infoButton;
        [SerializeField] private CanvasGroup notice;
        [SerializeField] private TextMeshProUGUI noticeLabel;

        private bool spinning;
        private float noticeUntil;
        private int shownMinutes = -1;
        private Tween spinTween;

        private void Awake()
        {
            spinButton.onClick.AddListener(OnSpin);
            if (infoButton != null)
                infoButton.onClick.AddListener(() =>
                    ShowNotice("1 free spin every day. Watch an ad for more spins!"));
        }

        private void OnEnable() => Refresh();

        private void OnDisable()
        {
            // A spin cut short (popup closed) still finishes instantly so its reward is never lost.
            spinTween?.Complete();
            spinTween = null;
        }

        private void Update()
        {
            if (timerRow != null && timerRow.activeSelf)
            {
                var t = EventRewardService.TimeToNextFreeSpin;
                int minutes = (int)t.TotalMinutes;
                if (minutes != shownMinutes) // a new text once a minute, not every frame
                {
                    shownMinutes = minutes;
                    timerLabel.text = $"{(int)t.TotalHours}h {t.Minutes:00}m";
                }
                if (EventRewardService.HasFreeSpin) Refresh();
            }
            if (notice != null && notice.alpha > 0f && Time.unscaledTime > noticeUntil)
                notice.alpha = Mathf.MoveTowards(notice.alpha, 0f, Time.unscaledDeltaTime * 4f);
        }

        private void Refresh()
        {
            bool free = EventRewardService.HasFreeSpin;
            if (adIcon != null) adIcon.SetActive(!free);
            if (timerRow != null) timerRow.SetActive(!free);
            spinButton.interactable = !spinning;
        }

        private void OnSpin()
        {
            if (spinning) return;
            if (EventRewardService.HasFreeSpin)
            {
                Spin(true);
                return;
            }
            if (AdsManagerBase.Instance == null || !AdsManagerBase.Instance.IsReadyRewarded())
            {
                ShowNotice("No ads available right now!");
                return;
            }
            spinning = true;
            Refresh();
            bool rewarded = false;
            bool started = AdsManagerBase.Instance.ShowRewarded(() => rewarded = true, () =>
            {
                spinning = false;
                if (rewarded) Spin(false);
                else Refresh();
            });
            if (!started)
            {
                spinning = false;
                ShowNotice("No ads available right now!");
                Refresh();
            }
        }

        private void Spin(bool free)
        {
            int index = EventRewardService.PickSpinIndex();
            spinning = true;
            Refresh();
            int n = EventRewardService.Wheel.Length;
            float segment = 360f / n;
            // Segment i is centred at -i*segment (clockwise from the top); rotating the wheel by +i*segment
            // brings it under the pointer. Add whole turns plus a small random offset inside the segment.
            float jitter = Random.Range(-segment * 0.3f, segment * 0.3f);
            float target = 360f * 5f + index * segment + jitter;
            float start = wheel.localEulerAngles.z % 360f;
            wheel.localEulerAngles = new Vector3(0f, 0f, start);
            spinTween = wheel.DOLocalRotate(new Vector3(0f, 0f, start + target - start % 360f), 3.2f, RotateMode.FastBeyond360)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    spinTween = null;
                    EventRewardService.GrantSpin(index, free, wheel);
                    spinning = false;
                    EventRewardService.SpinPrize prize = EventRewardService.Wheel[index];
                    if (prize.hints > 0)
                        BoosterCollectionFX.Play(BoosterCollectionFX.HintIcon, prize.hints == 1 ? "HINT" : "HINTS",
                            prize.hints, null, wheel);
                    ShowNotice("You won " + EventRewardService.Describe(EventRewardService.Wheel[index]) + "!");
                    Refresh();
                });
        }

        private void ShowNotice(string message)
        {
            if (notice == null) return;
            noticeLabel.text = message;
            notice.alpha = 1f;
            noticeUntil = Time.unscaledTime + 2f;
        }
    }
}
