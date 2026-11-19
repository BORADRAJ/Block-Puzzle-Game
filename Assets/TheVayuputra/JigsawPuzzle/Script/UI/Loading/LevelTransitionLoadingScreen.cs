using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Shown between a completed level and the next one (NEXT on the Level Completed popup): celebration burst,
    /// trophy, "Level N Complete!" ribbon, "Get ready for Level N+1", a tip and the real progress of the next
    /// level being generated. The Level Completed popup itself is a separate UI state and is not part of this.
    /// </summary>
    public sealed class LevelTransitionLoadingScreen : LoadingPresentation
    {
        private static readonly Color32 Ink = new Color32(90, 30, 150, 255);

        private RectTransform ribbonBox;
        private TextMeshProUGUI ribbonText;
        private RectTransform trophyBox;
        private RectTransform trophyArt;
        private RectTransform glow;
        private RectTransform starRow;
        private RectTransform messageBox;
        private RectTransform hintBox;
        private RectTransform hopRow;
        private RectTransform confetti;

        protected override float TipInterval => 3.6f;

        protected override void BuildBackground(RectTransform full)
        {
            Cover("Background", full, Art("Transitions/next_bg"), new Color32(120, 60, 200, 255), new Color32(200, 170, 255, 255));

            confetti = UiKit.NewRect("Confetti", full);
            UiKit.Stretch(confetti);
            Sprite[] pieces = { Art("Transitions/confetti_pink"), Art("Transitions/confetti_yellow"), Art("Transitions/confetti_blue") };
            Color[] fallback = { new Color32(255, 120, 190, 255), new Color32(255, 210, 60, 255), new Color32(90, 170, 255, 255) };
            System.Random random = new System.Random(11);
            for (int i = 0; i < 14; i++)
            {
                Sprite sprite = pieces[i % 3];
                Image c = UiKit.MakeImage("C" + i, confetti, sprite != null ? sprite : UiKit.SoftCircle(), sprite != null ? Color.white : fallback[i % 3]);
                c.preserveAspect = true;
                c.rectTransform.anchorMin = c.rectTransform.anchorMax = new Vector2((float)random.NextDouble(), 1f);
                c.rectTransform.sizeDelta = Vector2.one * (40f + (float)random.NextDouble() * 30f);
            }
        }

        protected override void BuildContent(RectTransform safe)
        {
            ribbonBox = UiKit.NewRect("Ribbon", safe);
            Sprite ribbonFallback = UiKit.Rounded("loading_ribbon", 96, 30, new Color32(170, 100, 240, 255),
                new Color32(110, 50, 190, 255), new Color32(255, 255, 255, 255), 5, true);
            Image ribbon = Picture("Art", ribbonBox, Art("Transitions/ribbon_purple"), Color.white);
            if (Art("Transitions/ribbon_purple") == null)
            {
                ribbon.sprite = ribbonFallback;
                ribbon.type = Image.Type.Sliced;
                ribbon.preserveAspect = false;
            }
            UiKit.Stretch(ribbon.rectTransform);
            ribbonText = Label("Text", ribbonBox, 80f, 40f, Color.white, Ink, 0.28f);
            ribbonText.rectTransform.anchorMin = new Vector2(0.17f, 0.22f);
            ribbonText.rectTransform.anchorMax = new Vector2(0.83f, 0.86f);

            trophyBox = UiKit.NewRect("Trophy", safe);
            glow = UiKit.MakeImage("Glow", trophyBox, UiKit.SoftCircle(), new Color(1f, 0.9f, 0.5f, 0.6f)).rectTransform;
            glow.anchorMin = new Vector2(-0.1f, -0.1f);
            glow.anchorMax = new Vector2(1.1f, 1.1f);
            glow.offsetMin = glow.offsetMax = Vector2.zero;
            trophyArt = Picture("Art", trophyBox, Art("Transitions/next_trophy"), new Color32(255, 210, 60, 255)).rectTransform;
            UiKit.Stretch(trophyArt);

            starRow = UiKit.NewRect("Stars", safe);
            Sprite star = Art("Transitions/star_gold") ?? Art("Startup/sparkle") ?? UiKit.SoftCircle();
            // The trophy art already carries three stars on top; these two flank its base instead of repeating them.
            float[] xs = { 0.06f, 0.94f };
            for (int i = 0; i < xs.Length; i++)
            {
                Image s = UiKit.MakeImage("Star" + i, starRow, star, Color.white);
                s.preserveAspect = true;
                UiKit.Place(s.rectTransform, new Vector2(xs[i], 0.5f), Vector2.zero, Vector2.one * 92f);
                s.rectTransform.localEulerAngles = new Vector3(0f, 0f, i == 0 ? 14f : -14f);
            }

            messageBox = UiKit.NewRect("Message", safe);
            MessageText = Label("Text", messageBox, 76f, 40f, Color.white, Ink, 0.26f);

            hintBox = UiKit.NewRect("Tip", safe);
            HintGroup = hintBox.gameObject.AddComponent<CanvasGroup>();
            HintText = Label("Text", hintBox, 50f, 30f, new Color32(255, 248, 225, 255), Ink, 0.22f);

            BuildBar(safe, "Gameplay/bar_track_purple", "Gameplay/bar_fill_yellow",
                new Color32(170, 110, 240, 255), new Color32(110, 60, 190, 255),
                new Color32(255, 220, 70, 255), new Color32(255, 160, 20, 255),
                0.035f, 0.2f, Color.white, new Color32(90, 40, 160, 255));

            hopRow = BuildHoppingPieces(safe, "Hopping",
                new[] { Art("Gameplay/piece_pink"), Art("Gameplay/piece_blue"), Art("Gameplay/piece_green") },
                new Color[] { new Color32(255, 120, 190, 255), new Color32(90, 170, 255, 255), new Color32(110, 210, 90, 255) });
        }

        public override string DefaultMessage(LoadingKind kind)
        {
            int next = GameData.GetPlayLevel();
            return next > 0 ? "Get ready for Level " + next + "..." : LoadingHints.MessageFor(kind);
        }

        public override void Enter(LoadingKind kind, bool withAdArea)
        {
            int completed = LevelManager.Instance != null ? LevelManager.Instance.LastCompletedPlayLevel : 0;
            ribbonText.text = completed > 0 ? "Level " + completed + " Complete!" : "Level Complete!";
            base.Enter(kind, withAdArea);
        }

        public override void ApplyLayout(bool withAdArea)
        {
            UiKit.Box(ribbonBox, 0.06f, 0.8f, 0.94f, 0.92f);
            UiKit.Box(starRow, 0.08f, 0.43f, 0.92f, 0.53f);
            UiKit.Box(trophyBox, 0.16f, 0.4f, 0.84f, 0.72f);
            UiKit.Box(messageBox, 0.06f, 0.315f, 0.94f, 0.385f);
            UiKit.Box(hintBox, 0.06f, 0.24f, 0.94f, 0.305f);
            UiKit.Box(BarRect, 0.1f, 0.165f, 0.9f, 0.22f);
            UiKit.Box(hopRow, 0.36f, 0.09f, 0.64f, 0.14f);
        }

        protected override void StartAmbient()
        {
            Bob(trophyArt, 14f, 1.8f);
            glow.localScale = Vector3.one;
            Track(glow.DOScale(1.12f, 1.2f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo));

            for (int i = 0; i < confetti.childCount; i++)
            {
                RectTransform c = (RectTransform)confetti.GetChild(i);
                float duration = 3.5f + (i % 5) * 0.6f;
                c.anchoredPosition = new Vector2(0f, 80f);
                Sequence fall = DOTween.Sequence();
                fall.AppendInterval((i * 0.37f) % 2.5f);
                fall.Append(c.DOAnchorPosY(-2300f, duration).SetEase(Ease.Linear));
                fall.Join(c.DOAnchorPosX((i % 2 == 0 ? 1f : -1f) * 90f, duration).SetEase(Ease.InOutSine));
                fall.Join(c.DOLocalRotate(new Vector3(0f, 0f, 540f), duration, RotateMode.FastBeyond360));
                fall.SetLoops(-1, LoopType.Restart);
                Track(fall);
            }

            AnimateHoppingPieces(hopRow);
            AnimateBarShine();
        }

        protected override void PlayEntrance()
        {
            SlideIn(ribbonBox, new Vector2(0f, 120f), 0f);
            PopIn(trophyBox, 0.1f, 0.4f);
            for (int i = 0; i < starRow.childCount; i++)
            {
                RectTransform s = (RectTransform)starRow.GetChild(i);
                s.localScale = Vector3.zero;
                Track(s.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetDelay(0.35f + i * 0.15f));
            }
        }
    }
}
