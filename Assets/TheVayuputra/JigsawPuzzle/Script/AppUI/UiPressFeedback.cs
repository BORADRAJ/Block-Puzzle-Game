using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JigsawPuzzleGame.AppUI
{
    public class UiPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float pressedScale = 0.94f;
        [SerializeField] private float duration = 0.08f;

        private Vector3 baseScale = Vector3.one;
        private Tween tween;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            AnimateTo(baseScale * pressedScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            AnimateTo(baseScale);
        }

        private void AnimateTo(Vector3 scale)
        {
            tween?.Kill();
            tween = transform.DOScale(scale, duration).SetEase(Ease.OutQuad).SetUpdate(true);
        }
    }
}
