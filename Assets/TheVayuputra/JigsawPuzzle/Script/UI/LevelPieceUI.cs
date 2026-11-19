using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;

namespace JigsawPuzzleGame
{
    public class LevelPieceUI : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private RawImage revealedImage;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private Mask mask;
        [SerializeField] private Image lineFrame;

        private int levelNo;
        private bool isRevealed;

        private Image backCard;
        private Image currentGlow;
        private bool numberStyled;

        private static readonly Color NumberInk = new Color32(30, 92, 168, 255);

        public Vector2 TargetPosition { get; set; }

        public void Setup(int levelNo, Texture texture, Rect uvRect)
        {
            this.levelNo = levelNo;
            StyleNumber();
            mask.enabled = true;
            lineFrame.enabled = true;
            numberText.text = levelNo.ToString();
            revealedImage.texture = texture;
            revealedImage.uvRect = uvRect;
            SetRevealed(false, false);
            SetStateVisual(GameData.CurrentLevel);
        }

        // Blue outlined number in the game font, matching the level-screen design.
        private void StyleNumber()
        {
            if (numberStyled || numberText == null)
                return;
            numberStyled = true;
            var font = Resources.Load<TMP_FontAsset>("Fonts/Baloo2-Regular SDF");
            if (font != null)
                numberText.font = font;
            numberText.fontStyle = FontStyles.Bold;
            numberText.color = NumberInk;
            numberText.outlineWidth = 0.28f;
            numberText.outlineColor = Color.white;
            numberText.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.16f);
            numberText.alignment = TextAlignmentOptions.Center;
            numberText.enableAutoSizing = true;
            numberText.fontSizeMin = 24f;
            numberText.fontSizeMax = 56f;
        }

        /// <summary>Locked tiles are dimmed, the level to play next gets a pulsing highlight.</summary>
        public void SetStateVisual(int currentLevel)
        {
            if (backCard == null)
            {
                Transform t = transform.Find("BackCard");
                if (t != null)
                    backCard = t.GetComponent<Image>();
                if (backCard != null)
                {
                    Sprite tile = Resources.Load<Sprite>("UI/LevelScreen/tile");
                    if (tile != null)
                    {
                        backCard.sprite = tile;
                        backCard.type = Image.Type.Sliced;
                        backCard.pixelsPerUnitMultiplier = 1.8f;
                    }
                }
            }

            bool locked = levelNo > currentLevel;
            bool current = levelNo == currentLevel;

            if (backCard != null)
                backCard.color = locked ? new Color(0.86f, 0.92f, 0.98f, 1f) : Color.white;
            if (numberText != null)
            {
                Color c = NumberInk;
                c.a = locked ? 0.8f : 1f;
                numberText.color = c;
            }

            SetCurrentGlow(current);
        }

        private void SetCurrentGlow(bool on)
        {
            if (currentGlow == null)
            {
                if (!on)
                    return;

                GameObject go = new GameObject("CurrentGlow", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                RectTransform rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(2f, 2f);
                rt.offsetMax = new Vector2(-2f, -2f);
                currentGlow = go.GetComponent<Image>();
                currentGlow.sprite = JigsawPuzzleGame.AppUI.UiKit.Rounded("tile_glow", 64, 22, Color.clear, Color.clear,
                    new Color32(255, 170, 30, 255), 7, false);
                currentGlow.type = Image.Type.Sliced;
                currentGlow.raycastTarget = false;
                go.transform.SetAsLastSibling();
            }

            currentGlow.DOKill();
            currentGlow.gameObject.SetActive(on);
            if (on)
            {
                currentGlow.color = new Color(1f, 1f, 1f, 1f);
                currentGlow.DOFade(0.25f, 0.7f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            }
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

        // Tapping a tile opens that level. Only levels the player has already
        // reached can be opened; BeginPlayLevel keeps saved progress untouched
        // when an earlier level is replayed.
        public void OnPointerClick(PointerEventData eventData)
        {
            if (levelNo <= 0 || levelNo > GameData.CurrentLevel)
                return;
            if (GameExit.BlocksBackgroundInput || ScenceHandler.Instance == null)
                return;

            GameData.BeginPlayLevel(levelNo);
            ScenceHandler.Instance.LoadScene(SceneName.GamePlay);
        }
    }
}