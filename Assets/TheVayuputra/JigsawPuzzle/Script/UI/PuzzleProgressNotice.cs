using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The progress look of the play screen's toast: a glossy purple card in the middle of the board with
    /// "PUZZLE PROGRESS", a large golden "+N%", "LEVEL COMPLETION" and a progress bar that fills from the old to the new
    /// completion. Lives on the existing Toast object. It never takes touches, shows for about two seconds and stays
    /// inside the board frame on every screen size.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PuzzleProgressNotice : MonoBehaviour
    {
        private const float CardWidth = 620f, CardHeight = 430f;
        private const float VisibleSeconds = 2f, FadeSeconds = 0.35f;
        // Above the game UI (0) and the lifted puzzle pieces (DraggedPieceLayer, 1); below celebrations (300) and ads.
        private const int SortingOrder = 2;

        private static readonly Color32 Cream = new Color32(255, 246, 226, 255);

        private RectTransform card, percentRect, fill, fillArea;
        private CanvasGroup group;
        private Canvas canvas;
        private TextMeshProUGUI kicker, percent, caption, barLabel;
        private Image glow;
        private Sequence sequence;
        private bool built;

        public bool IsShowing => card != null && card.gameObject.activeSelf;

        /// <summary>
        /// Shows the awarded progress. <paramref name="before"/> and <paramref name="after"/> are real board completion
        /// (0..1). If nothing could be awarded because the board is already past <paramref name="target"/>, the card says so.
        /// </summary>
        public void Show(float before, float after, float target, RectTransform board)
        {
            Build();
            Kill();

            before = Mathf.Clamp01(before);
            after = Mathf.Clamp(after, before, 1f);
            // From the two rounded totals, so "+N%" always agrees with the bar.
            int awarded = Percent(after) - Percent(before);

            kicker.text = "PUZZLE PROGRESS";
            percent.text = awarded > 0 ? "+" + awarded + "%" : Percent(after) + "%";
            caption.text = awarded > 0 ? "LEVEL COMPLETION" : "ALREADY PAST " + Percent(target) + "%";

            card.gameObject.SetActive(true);
            canvas.overrideSorting = true; // only takes effect while active
            canvas.sortingOrder = SortingOrder;
            float fit = PlaceOnBoard(board);
            SetBar(before);

            group.alpha = 0f;
            card.localScale = Vector3.one * (fit * 0.4f);
            percentRect.localScale = Vector3.one;
            SetAlpha(glow, 0f);
            glow.rectTransform.localScale = Vector3.one * 0.7f;

            Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(this);
            s.Append(group.DOFade(1f, 0.16f));
            s.Join(card.DOScale(fit * 1.08f, 0.24f).SetEase(Ease.OutQuad));
            s.Append(card.DOScale(fit, 0.2f).SetEase(Ease.OutBack));

            // Highlight: the percentage punches while the glow flashes and settles.
            s.Insert(0.4f, percentRect.DOPunchScale(Vector3.one * 0.22f, 0.5f, 5, 0.7f));
            s.Insert(0.36f, glow.DOFade(0.85f, 0.2f));
            s.Insert(0.36f, glow.rectTransform.DOScale(1.12f, 0.4f).SetEase(Ease.OutQuad));
            s.Insert(0.62f, glow.DOFade(0.4f, 0.5f));

            float shown = before;
            s.Insert(0.45f, DOTween.To(() => shown, v => { shown = v; SetBar(v); }, after, 0.75f).SetEase(Ease.OutCubic));

            float fadeAt = 0.44f + VisibleSeconds;
            s.Insert(fadeAt, group.DOFade(0f, FadeSeconds));
            s.Insert(fadeAt, card.DOScale(fit * 0.94f, FadeSeconds).SetEase(Ease.InQuad));
            s.OnComplete(Hide);
            sequence = s;
        }

        public void Hide()
        {
            Kill();
            if (card != null)
                card.gameObject.SetActive(false);
        }

        private void OnDisable() => Hide();

        private void Kill()
        {
            sequence?.Kill();
            sequence = null;
        }

        // ------------------------------------------------------------------ layout

        /// <summary>Centres the card on the board and returns the scale that keeps it well inside the frame.</summary>
        private float PlaceOnBoard(RectTransform board)
        {
            if (board == null)
            {
                card.position = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, card.position.z);
                return 1f;
            }

            Vector3[] c = new Vector3[4];
            board.GetWorldCorners(c);
            Vector3 centre = (c[0] + c[2]) * 0.5f;
            card.position = new Vector3(centre.x, centre.y, card.position.z);

            // The board measured in the card's own units; the pop overshoots by 8%, so leave room for it.
            float unit = Mathf.Max(0.0001f, card.parent.lossyScale.x);
            float width = (c[2].x - c[0].x) / unit, height = (c[2].y - c[0].y) / unit;
            return Mathf.Clamp(Mathf.Min(width * 0.8f / CardWidth, height * 0.5f / CardHeight), 0.35f, 1.15f);
        }

        private void SetBar(float value)
        {
            float w = fillArea.rect.width, h = fillArea.rect.height;
            fill.gameObject.SetActive(value > 0.002f);
            fill.sizeDelta = new Vector2(Mathf.Lerp(h, w, Mathf.Clamp01(value)), 0f);
            barLabel.text = Percent(value) + "%";
        }

        private static int Percent(float value) => Mathf.RoundToInt(Mathf.Clamp01(value) * 100f);

        // ------------------------------------------------------------------ build

        private void Build()
        {
            if (built)
                return;
            built = true;

            card = UiKit.NewRect("ProgressCard", transform);
            card.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // the toast's own layout is left alone
            UiKit.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardWidth, CardHeight));
            canvas = card.gameObject.AddComponent<Canvas>(); // no GraphicRaycaster: never takes touches
            group = card.gameObject.AddComponent<CanvasGroup>();
            group.ignoreParentGroups = true; // independent of the plain toast's fade
            group.blocksRaycasts = false;
            group.interactable = false;

            Image shadow = UiKit.MakeImage("Shadow", card, UiKit.Rounded("progress_shadow", 128, 54,
                new Color32(30, 6, 60, 130), new Color32(30, 6, 60, 130), new Color32(30, 6, 60, 0), 8, false), Color.white);
            UiKit.Stretch(shadow.rectTransform);
            shadow.rectTransform.offsetMin = new Vector2(-6f, -22f);
            shadow.rectTransform.offsetMax = new Vector2(6f, -8f);

            // Gold rim, then a glossy purple face with a darker lip under it for the 2.5D look.
            Image rim = UiKit.MakeImage("Rim", card, UiKit.Rounded("progress_rim", 128, 54,
                new Color32(255, 226, 110, 255), new Color32(236, 148, 20, 255), new Color32(150, 78, 6, 255), 4, true), Color.white);
            UiKit.Stretch(rim.rectTransform);
            Image lip = UiKit.MakeImage("Lip", card, UiKit.Rounded("progress_lip", 128, 46,
                new Color32(62, 18, 128, 255), new Color32(52, 12, 110, 255), new Color32(52, 12, 110, 255), 0, false), Color.white);
            UiKit.Stretch(lip.rectTransform, 14f);
            Image face = UiKit.MakeImage("Face", card, UiKit.Rounded("progress_face", 128, 46,
                new Color32(168, 92, 246, 255), new Color32(102, 38, 190, 255), new Color32(196, 140, 255, 255), 3, true), Color.white);
            UiKit.Stretch(face.rectTransform, 14f);
            face.rectTransform.offsetMin = new Vector2(14f, 24f);

            glow = UiKit.MakeImage("Glow", card, UiKit.SoftCircle(), new Color(1f, 0.82f, 0.25f, 0f));
            UiKit.Box(glow.rectTransform, 0.1f, 0.28f, 0.9f, 0.9f);

            kicker = Text("Kicker", 0.06f, 0.775f, 0.94f, 0.935f, 52f, Cream);
            percent = Text("Percent", 0.05f, 0.395f, 0.95f, 0.81f, 190f, Color.white);
            percent.enableVertexGradient = true;
            percent.colorGradient = new VertexGradient(new Color32(255, 246, 150, 255), new Color32(255, 246, 150, 255),
                new Color32(255, 150, 10, 255), new Color32(255, 150, 10, 255));
            percentRect = percent.rectTransform;
            caption = Text("Caption", 0.06f, 0.275f, 0.94f, 0.42f, 46f, Cream);

            RectTransform bar = UiKit.NewRect("Bar", card);
            UiKit.Box(bar, 0.09f, 0.115f, 0.91f, 0.25f);
            Image track = UiKit.MakeImage("Track", bar, UiKit.Rounded("progress_track", 64, 30,
                new Color32(46, 10, 98, 255), new Color32(64, 20, 124, 255), new Color32(214, 176, 255, 255), 4, false), Color.white);
            UiKit.Stretch(track.rectTransform);
            fillArea = UiKit.NewRect("FillArea", bar);
            UiKit.Stretch(fillArea, 7f);
            Image fillImage = UiKit.MakeImage("Fill", fillArea, UiKit.Rounded("progress_fill", 64, 24,
                new Color32(255, 224, 74, 255), new Color32(255, 140, 14, 255), new Color32(255, 244, 180, 255), 3, true), Color.white);
            fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            barLabel = Text("BarLabel", 0.3f, 0.1f, 0.7f, 0.265f, 40f, Color.white);

            foreach (Graphic g in card.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
            card.gameObject.SetActive(false);
        }

        /// <summary>A label in the game's shared title style (font, dark outline, shadow) at its own size and colour.</summary>
        private TextMeshProUGUI Text(string name, float x0, float y0, float x1, float y1, float size, Color color)
        {
            TextMeshProUGUI t = UiKit.MakeText(name, card, string.Empty, size, color, TextAlignmentOptions.Center, false);
            TitleStyle.Apply(t, false);
            t.color = color;
            t.fontSizeMax = size;
            t.fontSizeMin = size * 0.5f;
            t.characterSpacing = 2f;
            // Baloo's line box is much taller than its capitals: let the empty line space overhang the label's box.
            float overhang = size * 0.25f;
            t.margin = new Vector4(0f, -overhang, 0f, -overhang);
            UiKit.Box(t.rectTransform, x0, y0, x1, y1);
            return t;
        }

        private static void SetAlpha(Graphic g, float alpha)
        {
            Color c = g.color;
            c.a = alpha;
            g.color = c;
        }
    }
}
