using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Small shared helpers for the runtime-built UI (loading screen, settings popup, level screen).
    /// Keeps fonts, procedural 9-slice sprites and layout helpers in one place.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Cream = new Color32(255, 241, 214, 255);
        public static readonly Color Brown = new Color32(94, 30, 8, 255);
        public static readonly Color Orange = new Color32(255, 160, 24, 255);
        public static readonly Color Green = new Color32(56, 190, 28, 255);
        public static readonly Color Red = new Color32(222, 36, 38, 255);

        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static TMP_FontAsset font;
        private static bool fontResolved;

        /// <summary>The project's Baloo 2 game font (copied to Resources/Fonts), or TMP's default.</summary>
        private static TMP_FontAsset boldFont;
        private static bool boldResolved;

        /// <summary>Baloo 2 ExtraBold (falls back to the regular font) for headings and button labels.</summary>
        public static TMP_FontAsset BoldFont
        {
            get
            {
                if (!boldResolved)
                {
                    boldResolved = true;
                    boldFont = Resources.Load<TMP_FontAsset>("Fonts/Baloo2-ExtraBold SDF");
                }
                return boldFont != null ? boldFont : Font;
            }
        }

        public static TMP_FontAsset Font
        {
            get
            {
                if (!fontResolved)
                {
                    fontResolved = true;
                    font = Resources.Load<TMP_FontAsset>("Fonts/Baloo2-Regular SDF");
                }
                return font;
            }
        }

        public static Sprite LoadSprite(string resourcePath)
        {
            if (Sprites.TryGetValue(resourcePath, out Sprite cached) && cached != null)
                return cached;

            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>(resourcePath);
                if (texture != null)
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            }

            if (sprite != null)
                Sprites[resourcePath] = sprite;
            return sprite;
        }

        // ---------------------------------------------------------------- procedural sprites

        /// <summary>Glossy rounded rectangle meant for Image.Type.Sliced (border = radius).</summary>
        public static Sprite Rounded(string key, int size, int radius, Color top, Color bottom, Color outline, int outlineWidth, bool gloss)
        {
            if (Sprites.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            float half = size * 0.5f;
            float inner = half - radius;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float qx = px - inner;
                    float qy = py - inner;
                    float dist = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude +
                                 Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float coverage = Mathf.Clamp01(0.5f - dist);
                    if (coverage <= 0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float t = y / (float)(size - 1);
                    Color color = Color.Lerp(bottom, top, t);
                    if (gloss && t > 0.52f && dist < -outlineWidth - 2f)
                        color = Color.Lerp(color, Color.white, 0.20f * Mathf.InverseLerp(0.52f, 0.95f, t));
                    if (dist > -outlineWidth)
                        color = Color.Lerp(color, outline, Mathf.Clamp01(dist + outlineWidth));
                    color.a *= coverage;
                    pixels[y * size + x] = color;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[key] = sprite;
            return sprite;
        }

        /// <summary>Soft white disc used for the floating background bubbles.</summary>
        public static Sprite SoftCircle()
        {
            const string key = "__softcircle";
            if (Sprites.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude / half;
                    float a = Mathf.Clamp01(1f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[key] = sprite;
            return sprite;
        }

        /// <summary>Ring with a gap, rotated to make the loading spinner.</summary>
        public static Sprite SpinnerRing()
        {
            const string key = "__spinner";
            if (Sprites.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float r = p.magnitude;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - half * 0.82f) / (half * 0.12f) + 0.5f);
                    // Fade the tail so it reads as a comet rather than a flat ring.
                    float angle = (Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 360f) % 360f;
                    float tail = Mathf.Clamp01(angle / 300f);
                    if (angle > 300f)
                        tail = 0f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, ring * tail);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[key] = sprite;
            return sprite;
        }

        // ---------------------------------------------------------------- element factories

        public static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image MakeImage(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            RectTransform rect = NewRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border.sqrMagnitude > 0f)
                image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static TextMeshProUGUI MakeText(string name, Transform parent, string value, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool outlined = true)
        {
            RectTransform rect = NewRect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null)
                text.font = Font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            if (outlined)
            {
                text.outlineWidth = 0.22f;
                text.outlineColor = new Color32(70, 24, 6, 255);
            }
            return text;
        }

        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Anchors a rect to a normalized box (0..1) of its parent with zero offsets.</summary>
        public static void Box(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
        {
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Fixed-size rect placed at an anchor point of its parent.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
