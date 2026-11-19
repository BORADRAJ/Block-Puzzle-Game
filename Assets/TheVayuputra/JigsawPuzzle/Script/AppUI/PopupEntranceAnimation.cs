using DG.Tweening;
using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Fits an AppPopupHost popup inside its (safe-area) parent and plays a short scale-and-fade entrance,
    /// plus a subtle idle "breathing" on the hero illustration. Runs on unscaled time and cleans up its
    /// tweens when the popup closes.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PopupEntranceAnimation : MonoBehaviour
    {
        [SerializeField] private RectTransform card;
        [SerializeField] private RectTransform hero;
        [SerializeField] private float duration = 0.28f;
        [SerializeField] private float startScale = 0.86f;
        [SerializeField] private float heroPulse = 1.04f;

        [Header("Fit inside parent (safe area)")]
        [Tooltip("Space kept on the left/right; also covers the close button that overhangs the corner.")]
        [SerializeField] private float horizontalMargin = 44f;
        [SerializeField] private float verticalMargin = 60f;
        [Tooltip("Extra space kept free at the bottom for the banner ad.")]
        [SerializeField] private float bottomReserve = 110f;

        private CanvasGroup group;
        private Vector3 heroBaseScale = Vector3.one;
        private Sequence entrance;
        private Tween idle;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (card == null)
                card = (RectTransform)transform;
            if (hero != null)
                heroBaseScale = hero.localScale;
        }

        private void OnEnable()
        {
            KillTweens();
            float fit = FitScale();
            card.localScale = Vector3.one * (fit * startScale);
            group.alpha = 0f;
            entrance = DOTween.Sequence().SetUpdate(true)
                .Append(card.DOScale(fit, duration).SetEase(Ease.OutBack))
                .Join(group.DOFade(1f, duration * 0.7f))
                .OnComplete(StartIdle);
        }

        private void OnDisable()
        {
            KillTweens();
            card.localScale = Vector3.one * FitScale();
            group.alpha = 1f;
            if (hero != null)
                hero.localScale = heroBaseScale;
        }

        /// <summary>Uniform scale (≤ 1) that keeps the card plus margins inside its parent rect.</summary>
        public float FitScale()
        {
            RectTransform parent = card.parent as RectTransform;
            Vector2 size = card.rect.size;
            if (parent == null || size.x <= 0f || size.y <= 0f)
                return 1f;
            Vector2 available = parent.rect.size - new Vector2(horizontalMargin * 2f, verticalMargin * 2f + bottomReserve);
            return Mathf.Clamp(Mathf.Min(available.x / size.x, available.y / size.y), 0.5f, 1f);
        }

        private void StartIdle()
        {
            if (hero == null)
                return;
            idle = hero.DOScale(heroBaseScale * heroPulse, 1.1f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void KillTweens()
        {
            entrance?.Kill();
            idle?.Kill();
            entrance = null;
            idle = null;
        }
    }
}
