using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Rank / Team tab while those features are not live: purple title pill, a glossy illustration, "COMING SOON",
    /// a subtitle and an info card. Built at runtime under this screen's RectTransform; texts follow the selected
    /// language. Art lives in Resources/UI/Tabs (each piece has a procedural fallback).
    /// </summary>
    public sealed class ComingSoonScreenView : MonoBehaviour
    {
        public enum Kind { Rank, Team }

        [SerializeField] private Kind kind = Kind.Rank;
        [Tooltip("The purple title pill (same art as the Shop header).")]
        [SerializeField] private Sprite headerSprite;
        [Tooltip("Space kept free at the bottom for the bottom navigation bar.")]
        [SerializeField] private float bottomReserve = 300f;

        private static readonly Color32 Ink = new Color32(74, 16, 112, 255);
        private static readonly Color32 HeaderOutline = new Color32(70, 20, 140, 255);

        private TextMeshProUGUI title, soon, subtitle, cardText;
        private RectTransform art, dashL, dashR;
        private bool built;
        private Tween bob, pulse;

        private void Awake()
        {
            Build();
        }

        private void OnEnable()
        {
            LanguageManager.Changed += Refresh;
            Refresh();
            StartAnimations();
        }

        private void OnDisable()
        {
            LanguageManager.Changed -= Refresh;
            bob?.Kill();
            pulse?.Kill();
        }

        private Canvas canvas;
        private bool canvasLooked;

        private void Update()
        {
            // The tab system shows a screen by enabling its Canvas, not the GameObject: animate only while visible.
            if (!canvasLooked)
            {
                canvas = GetComponent<Canvas>();
                canvasLooked = true;
            }
            Canvas c = canvas;
            bool visible = c == null || c.enabled;
            if (visible && (bob == null || !bob.IsActive()))
                StartAnimations();
            else if (!visible && bob != null && bob.IsActive())
            {
                bob.Kill();
                pulse?.Kill();
            }
        }

        private void Build()
        {
            if (built)
                return;
            built = true;

            RectTransform area = UiKit.NewRect("ComingSoonArea", transform);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(0f, bottomReserve);
            area.offsetMax = new Vector2(0f, -30f);

            // Title pill across the top (same placement as the Shop header).
            Image header = UiKit.MakeImage("HeaderBar", area, headerSprite, headerSprite != null ? Color.white : (Color)new Color32(150, 80, 230, 255));
            if (headerSprite == null)
                header.sprite = UiKit.Rounded("comingsoon_header", 96, 46, new Color32(176, 110, 250, 255), new Color32(120, 50, 210, 255), new Color32(90, 30, 170, 255), 4, true);
            header.type = Image.Type.Simple;
            RectTransform hr = header.rectTransform;
            hr.anchorMin = new Vector2(0.02f, 1f);
            hr.anchorMax = new Vector2(0.98f, 1f);
            hr.offsetMin = new Vector2(0f, -163.79f);
            hr.offsetMax = new Vector2(0f, -22.17f);

            // Same box and shared title style as the Shop header title.
            title = Text("Title", header.transform, 130f, Color.white, HeaderOutline, 0f);
            TitleStyle.Apply(title, true);
            Box(title.rectTransform, 0.15f, -0.12f, 0.85f, 1.12f);

            // Illustration.
            Sprite artSprite = UiKit.LoadSprite("UI/Tabs/" + (kind == Kind.Rank ? "rank_trophy" : "team_mascots"));
            Image picture = UiKit.MakeImage("Illustration", area, artSprite, Color.white);
            picture.preserveAspect = true;
            if (artSprite == null)
                picture.sprite = UiKit.SoftCircle();
            art = picture.rectTransform;
            Box(art, 0.08f, 0.42f, 0.92f, 0.84f);

            // COMING SOON with burst dashes either side.
            soon = Text("ComingSoon", area, 118f, Ink, Color.white, 0.12f);
            soon.fontStyle |= FontStyles.UpperCase;
            soon.textWrappingMode = TextWrappingModes.NoWrap;
            Box(soon.rectTransform, 0.14f, 0.3f, 0.86f, 0.4f);
            Sprite dashSprite = UiKit.LoadSprite("UI/Tabs/accent_dashes");
            if (dashSprite != null)
            {
                dashL = Picture("DashL", area, dashSprite, 0.03f, 0.33f, 0.13f, 0.39f);
                dashR = Picture("DashR", area, dashSprite, 0.87f, 0.33f, 0.97f, 0.39f);
                dashR.localScale = new Vector3(-1f, 1f, 1f);
            }

            subtitle = Text("Subtitle", area, 50f, Ink, Color.white, 0f);
            Box(subtitle.rectTransform, 0.06f, 0.24f, 0.94f, 0.3f);

            // Info card: icon | divider | text.
            Image card = UiKit.MakeImage("InfoCard", area,
                UiKit.Rounded("comingsoon_card", 128, 52, new Color32(253, 242, 232, 255), new Color32(248, 233, 222, 255),
                    new Color32(186, 140, 236, 255), 5, false), Color.white);
            card.type = Image.Type.Sliced;
            Box(card.rectTransform, 0.09f, 0.07f, 0.91f, 0.2f);

            Sprite iconSprite = UiKit.LoadSprite("UI/Tabs/" + (kind == Kind.Rank ? "icon_medal" : "icon_team_shield"));
            Image icon = UiKit.MakeImage("Icon", card.transform, iconSprite != null ? iconSprite : UiKit.SoftCircle(),
                iconSprite != null ? Color.white : (Color)new Color32(255, 200, 60, 255));
            icon.preserveAspect = true;
            Box(icon.rectTransform, 0.05f, 0.14f, 0.25f, 0.86f);

            Image divider = UiKit.MakeImage("Divider", card.transform, null, new Color32(196, 150, 240, 255));
            Box(divider.rectTransform, 0.285f, 0.22f, 0.29f, 0.78f);

            cardText = Text("Text", card.transform, 48f, Ink, Color.white, 0f);
            cardText.alignment = TextAlignmentOptions.Left;
            cardText.textWrappingMode = TextWrappingModes.Normal;
            Box(cardText.rectTransform, 0.33f, 0.12f, 0.95f, 0.88f);
        }

        private void Refresh()
        {
            if (!built)
                return;
            title.text = LanguageManager.T(kind == Kind.Rank ? "rank" : "team");
            soon.text = LanguageManager.T("soon_title");
            subtitle.text = LanguageManager.T(kind == Kind.Rank ? "rank_sub" : "team_sub");
            cardText.text = LanguageManager.T(kind == Kind.Rank ? "rank_card" : "team_card");
        }

        private void StartAnimations()
        {
            if (art == null)
                return;
            bob?.Kill();
            pulse?.Kill();
            art.anchoredPosition = Vector2.zero;
            bob = art.DOAnchorPosY(16f, 1.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
            soon.rectTransform.localScale = Vector3.one;
            pulse = soon.rectTransform.DOScale(1.04f, 1.2f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }

        private static TextMeshProUGUI Text(string name, Transform parent, float size, Color face, Color outline, float outlineWidth)
        {
            TextMeshProUGUI t = UiKit.MakeText(name, parent, string.Empty, size, face, TextAlignmentOptions.Center, false);
            if (UiKit.BoldFont != null)
                t.font = UiKit.BoldFont;
            t.fontStyle = FontStyles.Normal; // ExtraBold face already; no faux bold
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = size * 0.45f;
            t.textWrappingMode = TextWrappingModes.Normal;
            if (outlineWidth > 0f)
            {
                t.outlineWidth = outlineWidth;
                t.outlineColor = outline;
            }
            return t;
        }

        private static RectTransform Picture(string name, Transform parent, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            Image image = UiKit.MakeImage(name, parent, sprite, Color.white);
            image.preserveAspect = true;
            Box(image.rectTransform, x0, y0, x1, y1);
            return image.rectTransform;
        }

        private static void Box(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
