using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace JigsawPuzzleGame
{
    public class LevelPieceUI : MonoBehaviour
    {
        [SerializeField] private RawImage revealedImage;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private Mask mask;
        [SerializeField] private Image lineFrame;

        private int levelNo;
        private bool isRevealed;

        public Vector2 TargetPosition { get; set; }

        public void Setup(int levelNo, Texture texture, Rect uvRect)
        {
            this.levelNo = levelNo;
            mask.enabled = true;
            lineFrame.enabled = true;
            numberText.text = levelNo.ToString();
            revealedImage.texture = texture;
            revealedImage.uvRect = uvRect;
            SetRevealed(false, false);
        }

        public void SetRevealed(bool revealed, bool animate = true)
        {
            if (revealed == isRevealed)
                return;

            if (revealed && animate)
            {
                FlipReveal();
            }
            else
            {
                ApplyState(revealed);
            }

            isRevealed = revealed;
        }

        void FlipReveal()
        {
            transform.DOScaleX(0f, 0.2f).OnComplete(() =>
            {
                ApplyState(true);
                transform.DOScaleX(1f, 0.2f);
            });
            SoundManager.Instance.PlayPieceDropSound();
        }

        void ApplyState(bool revealed)
        {
            if (revealedImage != null)
                revealedImage.enabled = revealed;

            if (lockOverlay != null)
                lockOverlay.SetActive(!revealed);

            if (numberText != null)
                numberText.gameObject.SetActive(!revealed);
        }

        public void PlayCompleteAnimation()
        {
            mask.enabled = false;
            lineFrame.enabled = false;

            transform.DOScale(1.25f, 0.25f)
                .SetEase(Ease.OutBack)
                .OnComplete(() =>
                {
                    transform.DOScale(1f, 0.2f);
                });
        }

        public int GetLevelNo() => levelNo;
    }
}