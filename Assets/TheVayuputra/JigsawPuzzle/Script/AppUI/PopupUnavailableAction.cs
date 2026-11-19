using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Placeholder behaviour for a popup call-to-action whose backend does not exist yet
    /// (IAP store, daily reward, challenge, piggy bank). It never grants coins or pretends a
    /// purchase succeeded: it only shows an inline notice and keeps the popup open.
    /// TODO: replace with the real service call once IAP / reward systems are added.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PopupUnavailableAction : MonoBehaviour
    {
        [SerializeField] private CanvasGroup notice;
        [SerializeField] private TextMeshProUGUI noticeLabel;
        [SerializeField] private string message = "Coming soon!";
        [SerializeField] private float visibleSeconds = 1.6f;

        private Button button;
        private Sequence sequence;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClicked);
            HideNotice();
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(OnClicked);
        }

        private void OnDisable()
        {
            sequence?.Kill();
            sequence = null;
            HideNotice();
        }

        private void OnClicked()
        {
            // Double-tap guard: ignore taps while the notice is already showing.
            if (notice == null || (sequence != null && sequence.IsActive()))
                return;

            if (noticeLabel != null)
                noticeLabel.text = message;
            notice.alpha = 0f;
            notice.gameObject.SetActive(true);
            sequence = DOTween.Sequence().SetUpdate(true)
                .Append(notice.DOFade(1f, 0.15f))
                .AppendInterval(visibleSeconds)
                .Append(notice.DOFade(0f, 0.25f))
                .OnComplete(HideNotice);
        }

        private void HideNotice()
        {
            if (notice != null)
                notice.gameObject.SetActive(false);
        }
    }
}
