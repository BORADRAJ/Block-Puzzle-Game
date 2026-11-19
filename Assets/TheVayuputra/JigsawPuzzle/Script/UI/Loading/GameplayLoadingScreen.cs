using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Shown when a level is opened from home / the level list: lavender background, purple logo, a tilted jigsaw
    /// picture with its missing piece hovering beside it, "Loading..." with a purple bar, and cycling gameplay tips.
    /// </summary>
    public class GameplayLoadingScreen : LoadingPresentation
    {
        protected static readonly Color32 Ink = new Color32(88, 40, 160, 255);
        protected static readonly Color32 TipInk = new Color32(76, 38, 140, 255);

        private RectTransform logoBox;
        private RectTransform logoArt;
        private RectTransform pictureBox;
        private RectTransform pictureArt;
        private RectTransform pieceBox;
        private RectTransform pieceArt;
        private RectTransform burst;
        private RectTransform messageBox;
        private RectTransform hintBox;
        private RectTransform tipMarker;
        private RectTransform drifters;

        protected override void BuildBackground(RectTransform full)
        {
            Cover("Background", full, Art("Gameplay/gameplay_bg"), new Color32(214, 196, 255, 255), new Color32(236, 226, 255, 255));

            drifters = UiKit.NewRect("Drifters", full);
            UiKit.Stretch(drifters);
            Drifter(drifters, "Pink", Art("Gameplay/piece_pink"), new Color32(255, 120, 190, 200), new Vector2(0.08f, 0.62f), 110f, -18f, 0.85f);
            Drifter(drifters, "Blue", Art("Gameplay/piece_blue"), new Color32(90, 170, 255, 200), new Vector2(0.92f, 0.5f), 96f, 22f, 0.85f);
            Drifter(drifters, "Green", Art("Gameplay/piece_green"), new Color32(110, 210, 90, 200), new Vector2(0.9f, 0.9f), 84f, -10f, 0.7f);
            Drifter(drifters, "Pink2", Art("Gameplay/piece_pink"), new Color32(255, 120, 190, 200), new Vector2(0.1f, 0.27f), 72f, 30f, 0.6f);
        }

        protected override void BuildContent(RectTransform safe)
        {
            logoBox = UiKit.NewRect("Logo", safe);
            Image logo = Picture("Art", logoBox, Art("Gameplay/logo_purple"), Color.white);
            logoArt = logo.rectTransform;
            UiKit.Stretch(logoArt);
            if (Art("Gameplay/logo_purple") == null)
            {
                logo.enabled = false;
                TextMeshProUGUI title = Label("Title", logoBox, 120f, 60f, new Color32(255, 210, 60, 255), Ink, 0.25f);
                title.text = "Picture Puzzle\n<size=60%>Solitaire Jigsaw</size>";
            }

            pictureBox = UiKit.NewRect("Picture", safe);
            pictureArt = Picture("Art", pictureBox, Art("Gameplay/puzzle_picture"), new Color32(255, 255, 255, 255)).rectTransform;
            UiKit.Stretch(pictureArt);

            pieceBox = UiKit.NewRect("FlyingPiece", safe);
            burst = UiKit.NewRect("Burst", pieceBox);
            UiKit.Stretch(burst);
            Sprite sparkle = Art("Startup/sparkle") ?? UiKit.SoftCircle();
            Vector2[] spots = { new Vector2(0.95f, 0.98f), new Vector2(1.1f, 0.72f), new Vector2(0.05f, 0.95f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Image s = UiKit.MakeImage("Sparkle" + i, burst, sparkle, Color.white);
                s.preserveAspect = true;
                UiKit.Place(s.rectTransform, spots[i], Vector2.zero, new Vector2(70f, 70f));
            }
            pieceArt = Picture("Art", pieceBox, Art("Gameplay/piece_yellow"), new Color32(255, 206, 40, 255)).rectTransform;
            UiKit.Stretch(pieceArt);

            messageBox = UiKit.NewRect("Message", safe);
            MessageText = Label("Text", messageBox, 112f, 60f, Ink, Color.white, 0.12f);

            BuildBar(safe, "Gameplay/bar_track_purple", "Gameplay/bar_fill_yellow",
                new Color32(170, 110, 240, 255), new Color32(110, 60, 190, 255),
                new Color32(255, 220, 70, 255), new Color32(255, 160, 20, 255),
                0.035f, 0.2f, Color.white, new Color32(90, 40, 160, 255));

            hintBox = UiKit.NewRect("Tip", safe);
            HintGroup = hintBox.gameObject.AddComponent<CanvasGroup>();
            HintText = Label("Text", hintBox, 52f, 32f, TipInk, Color.white, 0f);

            tipMarker = UiKit.NewRect("TipMarker", safe);
            Sprite line = UiKit.Rounded("loading_tip_line", 32, 8, new Color32(150, 110, 220, 255),
                new Color32(150, 110, 220, 255), new Color32(150, 110, 220, 255), 0, false);
            Image left = UiKit.MakeImage("LineL", tipMarker, line, Color.white);
            left.rectTransform.anchorMin = new Vector2(0.0f, 0.46f);
            left.rectTransform.anchorMax = new Vector2(0.4f, 0.54f);
            left.rectTransform.offsetMin = left.rectTransform.offsetMax = Vector2.zero;
            Image right = UiKit.MakeImage("LineR", tipMarker, line, Color.white);
            right.rectTransform.anchorMin = new Vector2(0.6f, 0.46f);
            right.rectTransform.anchorMax = new Vector2(1f, 0.54f);
            right.rectTransform.offsetMin = right.rectTransform.offsetMax = Vector2.zero;
            Image marker = Picture("Piece", tipMarker, Art("Gameplay/piece_small_purple"), new Color32(140, 90, 220, 255));
            UiKit.Place(marker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
        }

        public override void ApplyLayout(bool withAdArea)
        {
            UiKit.Box(logoBox, 0.13f, 0.7f, 0.87f, 0.965f);
            UiKit.Box(pictureBox, 0.08f, 0.31f, 0.84f, 0.675f);
            // Beside the picture's empty slot (top-right), clear of the logo ribbon.
            UiKit.Box(pieceBox, 0.71f, 0.565f, 0.95f, 0.685f);
            UiKit.Box(messageBox, 0.08f, 0.228f, 0.92f, 0.298f);
            UiKit.Box(BarRect, 0.1f, 0.145f, 0.9f, 0.2f);
            UiKit.Box(hintBox, 0.06f, 0.07f, 0.94f, 0.13f);
            UiKit.Box(tipMarker, 0.32f, 0.03f, 0.68f, 0.062f);
        }

        protected override void StartAmbient()
        {
            Breathe(logoArt, 1.025f, 1.8f);

            pictureArt.localEulerAngles = new Vector3(0f, 0f, 2f);
            Track(pictureArt.DOLocalRotate(new Vector3(0f, 0f, -2f), 2.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
            Bob(pictureArt, 14f, 2f);

            // The missing piece hovers and wiggles as if about to snap into place.
            pieceArt.anchoredPosition = Vector2.zero;
            pieceArt.localEulerAngles = new Vector3(0f, 0f, -8f);
            Track(pieceArt.DOAnchorPos(new Vector2(-14f, -22f), 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
            Track(pieceArt.DOLocalRotate(new Vector3(0f, 0f, 8f), 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
            for (int i = 0; i < burst.childCount; i++)
                Twinkle(burst.GetChild(i).GetComponent<Image>(), 1.2f, i * 0.35f);

            RectTransform marker = (RectTransform)tipMarker.Find("Piece");
            if (marker != null)
                Track(marker.DOLocalRotate(new Vector3(0f, 0f, -360f), 4f, RotateMode.FastBeyond360).SetEase(Ease.Linear).SetLoops(-1));

            AnimateDrifters(drifters);
            AnimateBarShine();
        }

        protected override void PlayEntrance()
        {
            PopIn(logoBox, 0f, 0.85f);
            PopIn(pictureBox, 0.08f, 0.8f);
            PopIn(pieceBox, 0.22f, 0.3f);
        }
    }
}
