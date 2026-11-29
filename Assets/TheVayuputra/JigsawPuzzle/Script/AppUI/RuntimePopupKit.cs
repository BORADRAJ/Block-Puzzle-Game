using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// The shared look of popups built in code (Free Pack, Playtime Bonus): cream panel with a lavender rim, purple
    /// title plaque, red close button, darker dim, glossy 2.5D buttons. Sizes are design units at 1080 wide.
    /// </summary>
    public static class RuntimePopupKit
    {
        private const float TopOverhang = 60f; // the title and close button rise above the panel

        public static readonly Color32 Ink = new Color32(66, 16, 92, 255);

        /// <summary>Builds the frame inside <paramref name="root"/> (a full-screen popup object with an Image) and returns the panel.</summary>
        public static RectTransform BuildFrame(Transform root, string title, float width, float height, Action onClose)
        {
            UiKit.Stretch((RectTransform)root);
            root.GetComponent<Image>().color = Color.clear; // catches taps outside the card

            // Extra dim over the popup layer's own, reaching past the safe area.
            Image dim = UiKit.MakeImage("Dim", root, null, new Color(0f, 0f, 0f, 0.85f)); // linear colour space: looks like ~60%
            UiKit.Stretch(dim.rectTransform, -300f);

            RectTransform card = UiKit.NewRect("Card", root);
            UiKit.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height + TopOverhang));

            RectTransform panel = UiKit.NewRect("Panel", card);
            UiKit.Place(panel, new Vector2(0.5f, 0f), new Vector2(0f, height * 0.5f), new Vector2(width, height));
            Layer("Lip", panel, UiKit.Rounded("free-pack-panel-lip", 256, 100, new Color32(150, 88, 214, 255),
                new Color32(124, 62, 192, 255), Color.clear, 0, false), 0f, 0f, 0f, -12f);
            Image face = Layer("Face", panel, UiKit.Rounded("free-pack-panel", 256, 100, new Color32(255, 242, 220, 255),
                new Color32(255, 229, 198, 255), new Color32(202, 140, 244, 255), 18, false), 0f, 0f, 0f, 0f);
            face.raycastTarget = true;
            face.gameObject.AddComponent<TapBlocker>();

            BuildTitle(panel, title);

            Image close = UiKit.MakeImage("Close", panel, UiKit.LoadSprite("UI/SettingsPurple/close"), Color.white, true);
            close.preserveAspect = true;
            FromTop(close.rectTransform, width * 0.5f - 68f, 20f, 132f, 132f);
            Button closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = close;
            closeButton.onClick.AddListener(() => onClose());
            return panel;
        }

        /// <summary>Call after the content is built: the entrance and fit-to-screen every other popup uses.</summary>
        public static void AddEntrance(RectTransform panel)
        {
            panel.parent.gameObject.AddComponent<CanvasGroup>();
            panel.parent.gameObject.AddComponent<PopupEntranceAnimation>();
        }

        private static void BuildTitle(RectTransform panel, string text)
        {
            RectTransform plaque = UiKit.NewRect("TitlePlaque", panel);
            FromTop(plaque, 0f, 30f, 712f, 164f);
            Sprite shade = UiKit.Rounded("free-pack-title-shade", 192, 74, Color.white, Color.white, Color.white, 0, false);
            Layer("Shadow", plaque, shade, 4f, 4f, -10f, -20f).color = new Color(0.45f, 0.2f, 0.1f, 0.16f);
            Layer("Lip", plaque, shade, 0f, 0f, 0f, -6f).color = new Color32(70, 12, 128, 255);
            Layer("Face", plaque, UiKit.Rounded("free-pack-title", 192, 74, new Color32(150, 54, 222, 255),
                new Color32(108, 22, 172, 255), new Color32(132, 44, 204, 255), 5, false), 0f, 0f, 0f, 4f);

            TextMeshProUGUI title = UiKit.MakeText("Title", plaque, text, 118f, Color.white, TextAlignmentOptions.Center, false);
            TitleStyle.Apply(title, false);
            title.fontSizeMax = 118f;
            title.characterSpacing = -2f;
            title.margin = new Vector4(0f, -30f, 0f, -30f); // Baloo's line box is taller than its capitals
            UiKit.Box(title.rectTransform, 0.06f, 0.06f, 0.94f, 0.96f);
        }

        /// <summary>Dark edge and lip with a glossy face. The returned button has no label yet.</summary>
        public static Button GlossyButton(string name, RectTransform parent, float x, float y, float width, float height,
            string key, Color32 top, Color32 bottom, Color32 rim, Color32 edgeColor, float lip)
        {
            int radius = Mathf.Min(62, Mathf.FloorToInt(height * 0.4f));
            Sprite shape = UiKit.Rounded(key + "-shape", 160, radius, Color.white, Color.white, Color.white, 0, false);
            RectTransform button = UiKit.NewRect(name, parent);
            FromTop(button, x, y, width, height);
            Layer("Shadow", button, shape, 6f, 6f, -8f, -14f).color = new Color(0.45f, 0.2f, 0.1f, 0.18f);
            Image edge = Layer("Edge", button, shape, 0f, 0f, 0f, 0f);
            edge.color = edgeColor;
            edge.raycastTarget = true;
            Layer("Face", button, UiKit.Rounded(key, 160, Mathf.Max(8, radius - 6), top, bottom, rim, 5, false), 6f, 6f, 5f, lip);

            Button b = button.gameObject.AddComponent<Button>();
            b.targetGraphic = edge;
            return b;
        }

        /// <summary>A label in the shared title style (white, dark outline).</summary>
        public static TextMeshProUGUI ButtonLabel(RectTransform button, string text, float size)
        {
            TextMeshProUGUI label = UiKit.MakeText("Label", button, text, size, Color.white, TextAlignmentOptions.Center, false);
            TitleStyle.Apply(label, false);
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.5f;
            label.characterSpacing = -3f;
            return label;
        }

        /// <summary>Dark purple body text that shrinks to its box.</summary>
        public static TextMeshProUGUI InkText(string name, RectTransform parent, string text, float size, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI t = UiKit.MakeText(name, parent, text, size, Ink, alignment, false);
            t.font = UiKit.BoldFont;
            t.fontStyle = FontStyles.Normal;
            t.enableAutoSizing = true;
            t.fontSizeMin = size * 0.5f;
            t.fontSizeMax = size;
            return t;
        }

        /// <summary>A sliced image filling its parent, inset (or extended, if negative) per side.</summary>
        public static Image Layer(string name, RectTransform parent, Sprite sprite, float left, float right, float top, float bottom)
        {
            Image image = UiKit.MakeImage(name, parent, sprite, Color.white);
            UiKit.Stretch(image.rectTransform);
            image.rectTransform.offsetMin = new Vector2(left, bottom);
            image.rectTransform.offsetMax = new Vector2(-right, -top);
            return image;
        }

        /// <summary>Places a rect by its centre: x from the parent's middle, y down from the parent's top edge.</summary>
        public static void FromTop(RectTransform rect, float x, float y, float width, float height)
        {
            UiKit.Place(rect, new Vector2(0.5f, 1f), new Vector2(x, -y), new Vector2(width, height));
        }

        /// <summary>Stops taps on the panel from reaching the dimmed layer behind it, which closes the popup.</summary>
        private sealed class TapBlocker : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick(PointerEventData eventData) { }
        }
    }
}
