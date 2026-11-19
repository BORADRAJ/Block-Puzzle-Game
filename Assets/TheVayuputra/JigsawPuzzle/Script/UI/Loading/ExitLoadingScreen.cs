using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Shown when the player leaves the play area for home (quit, or Home after a win): warm evening sky, a cosy
    /// cottage, "Returning to Home", a progress bar and hopping puzzle pieces. Progress is saved before this opens.
    /// </summary>
    public sealed class ExitLoadingScreen : LoadingPresentation
    {
        private static readonly Color32 Ink = new Color32(96, 40, 150, 255);

        private RectTransform badgeBox;
        private RectTransform titleBox;
        private RectTransform houseBox;
        private RectTransform houseArt;
        private RectTransform glow;
        private RectTransform messageBox;
        private RectTransform hopRow;
        private RectTransform stars;

        protected override float TipInterval => 0f;
        protected override bool ShowTipOnEnter => false;

        protected override void BuildBackground(RectTransform full)
        {
            Cover("Background", full, Art("Transitions/home_bg"), new Color32(196, 170, 250, 255), new Color32(255, 206, 196, 255));

            stars = UiKit.NewRect("Stars", full);
            UiKit.Stretch(stars);
            Sprite sparkle = Art("Startup/sparkle") ?? UiKit.SoftCircle();
            Vector2[] spots = { new Vector2(0.12f, 0.93f), new Vector2(0.3f, 0.84f), new Vector2(0.75f, 0.95f), new Vector2(0.9f, 0.8f), new Vector2(0.55f, 0.9f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Image s = UiKit.MakeImage("Star" + i, stars, sparkle, Color.white);
                s.preserveAspect = true;
                UiKit.Place(s.rectTransform, spots[i], Vector2.zero, Vector2.one * (i % 2 == 0 ? 70f : 50f));
            }
        }

        protected override void BuildContent(RectTransform safe)
        {
            badgeBox = UiKit.NewRect("Badge", safe);
            Picture("Art", badgeBox, Art("Transitions/home_badge"), new Color32(150, 90, 230, 255)).rectTransform.SetParent(badgeBox, false);
            UiKit.Stretch((RectTransform)badgeBox.GetChild(0));

            titleBox = UiKit.NewRect("Title", safe);
            TextMeshProUGUI title = Label("Text", titleBox, 100f, 56f, Color.white, Ink, 0.28f);
            title.text = "Returning to Home";

            houseBox = UiKit.NewRect("House", safe);
            glow = UiKit.MakeImage("Glow", houseBox, UiKit.SoftCircle(), new Color(1f, 0.92f, 0.75f, 0.55f)).rectTransform;
            glow.anchorMin = new Vector2(-0.05f, -0.05f);
            glow.anchorMax = new Vector2(1.05f, 1.05f);
            glow.offsetMin = glow.offsetMax = Vector2.zero;
            houseArt = Picture("Art", houseBox, Art("Transitions/home_house"), new Color32(255, 240, 220, 255)).rectTransform;
            UiKit.Stretch(houseArt);

            messageBox = UiKit.NewRect("Message", safe);
            MessageText = Label("Text", messageBox, 64f, 36f, Ink, Color.white, 0.14f);

            BuildBar(safe, "Gameplay/bar_track_purple", "Gameplay/bar_fill_yellow",
                new Color32(170, 110, 240, 255), new Color32(110, 60, 190, 255),
                new Color32(255, 220, 70, 255), new Color32(255, 160, 20, 255),
                0.035f, 0.2f, Color.white, new Color32(90, 40, 160, 255));

            hopRow = BuildHoppingPieces(safe, "Hopping",
                new[] { Art("Gameplay/piece_pink"), Art("Gameplay/piece_blue"), Art("Gameplay/piece_green") },
                new Color[] { new Color32(255, 120, 190, 255), new Color32(90, 170, 255, 255), new Color32(110, 210, 90, 255) });
        }

        public override void ApplyLayout(bool withAdArea)
        {
            UiKit.Box(badgeBox, 0.39f, 0.83f, 0.61f, 0.95f);
            UiKit.Box(titleBox, 0.06f, 0.735f, 0.94f, 0.82f);
            UiKit.Box(houseBox, 0.1f, 0.345f, 0.9f, 0.72f);
            UiKit.Box(messageBox, 0.08f, 0.26f, 0.92f, 0.315f);
            UiKit.Box(BarRect, 0.1f, 0.17f, 0.9f, 0.225f);
            UiKit.Box(hopRow, 0.36f, 0.09f, 0.64f, 0.14f);
        }

        protected override void StartAmbient()
        {
            RectTransform badgeArt = (RectTransform)badgeBox.GetChild(0);
            badgeArt.anchoredPosition = Vector2.zero;
            Track(badgeArt.DOAnchorPosY(18f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
            Bob(houseArt, 12f, 2.2f);
            glow.localScale = Vector3.one;
            Track(glow.DOScale(1.08f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));
            for (int i = 0; i < stars.childCount; i++)
                Twinkle(stars.GetChild(i).GetComponent<Image>(), 1.6f, i * 0.4f);
            AnimateHoppingPieces(hopRow);
            AnimateBarShine();
        }

        protected override void PlayEntrance()
        {
            PopIn(badgeBox, 0f, 0.4f);
            PopIn(titleBox, 0.08f, 0.85f);
            PopIn(houseBox, 0.12f, 0.85f);
        }
    }
}
