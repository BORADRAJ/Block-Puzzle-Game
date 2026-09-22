using System.IO;
using UnityEditor;
using UnityEngine;

namespace JigsawPuzzleGame.EditorTools
{
    public static class AppUiSpriteFactory
    {
        public const string Folder = "Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI";

        public static Sprite RoundRect => LoadOrCreate("ui_round_rect.png", tex => DrawRounded(tex, Color.white, 48f), 48);
        public static Sprite Circle => LoadOrCreate("ui_circle.png", tex => DrawCircle(tex, Color.white, 4), 0);
        public static Sprite Coin => LoadOrCreate("placeholder_coin.png", DrawCoin, 0, TextureWrapMode.Clamp, 100, true);
        public static Sprite Offers => LoadOrCreate("placeholder_icon_offers.png", DrawGift, 0);
        public static Sprite NoAds => LoadOrCreate("placeholder_icon_noads.png", DrawNoAds, 0);
        public static Sprite Vip => LoadOrCreate("placeholder_icon_vip.png", DrawCrown, 0);
        public static Sprite Shop => LoadOrCreate("placeholder_icon_shop.png", DrawCart, 0);
        public static Sprite Rank => LoadOrCreate("placeholder_icon_rank.png", DrawMedal, 0);
        public static Sprite Team => LoadOrCreate("placeholder_icon_team.png", DrawTeam, 0);
        public static Sprite Events => LoadOrCreate("placeholder_icon_events.png", DrawCalendar, 0);
        public static Sprite Gingham => LoadOrCreate("placeholder_gingham.png", DrawGingham, 0, TextureWrapMode.Repeat, 32, true);
        public static Sprite Wood => LoadOrCreate("placeholder_wood.png", DrawWood, 0, TextureWrapMode.Repeat, 32, true);
        public static Sprite HomeBackground => ImportExisting("home_background.jpg", 100, 2048);
        public static Sprite HomeTitle => ImportExisting("home_title.png", 100, 2048, true);
        public static Sprite HomeCurrencyBar => ImportExisting("home_currency_bar.png", 100, 1024, true, false, true);
        public static Sprite HomeSettingsButton => ImportExisting("home_settings_button.png", 100, 512, true);
        public static Sprite BottomNavPanel => ImportExisting("bottom_nav_panel.png", 100, 2048, true, true);
        public static Sprite NavIconShop => ImportExisting("nav_icon_shop.png", 100, 512, true);
        public static Sprite NavIconRank => ImportExisting("nav_icon_rank.png", 100, 512, true);
        public static Sprite NavIconHome => ImportExisting("nav_icon_home.png", 100, 512, true);
        public static Sprite NavIconTeam => ImportExisting("nav_icon_team.png", 100, 512, true);
        public static Sprite NavIconEvents => ImportExisting("nav_icon_events.png", 100, 512, true);
        public static Sprite HomePlayButton => ImportExisting("home_btn_play.png", 100, 1024, true);
        public static Sprite HomeCategoriesButton => ImportExisting("home_btn_categories.png", 100, 1024, true);
        public static Sprite SideOffers => ImportExisting("side_icon_offers.png", 100, 512, true);
        public static Sprite SideDailyTask => ImportExisting("side_icon_dailytask.png", 100, 512, true);
        public static Sprite SideChallenge => ImportExisting("side_icon_challenge.png", 100, 512, true);
        public static Sprite SidePiggy => ImportExisting("side_icon_piggy.png", 100, 512, true);
        public static Sprite SideVip => ImportExisting("side_icon_vip.png", 100, 512, true);
        public static Sprite SideNoAds => ImportExisting("side_icon_noads.png", 100, 512, true);

        private static Sprite ImportExisting(string fileName, int ppu, int maxSize, bool alpha = false, bool punchBlack = false, bool coverBakedAmount = false)
        {
            EnsureFolder(Folder);
            string path = Folder + "/" + fileName;
            if (!File.Exists(path))
                return null;

            if (punchBlack)
            {
                PunchNearBlackToAlpha(path);
                AssetDatabase.ImportAsset(path);
            }

            if (coverBakedAmount)
            {
                CoverBakedAmount(path);
                AssetDatabase.ImportAsset(path);
            }

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = maxSize;
                importer.alphaIsTransparency = alpha || punchBlack;
                importer.SaveAndReimport();
            }
            else
            {
                AssetDatabase.ImportAsset(path);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = ppu;
                    importer.alphaIsTransparency = alpha || punchBlack;
                    importer.SaveAndReimport();
                }
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
                return sprite;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets == null)
                return null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite found)
                    return found;
            }
            return null;
        }

        private static void PunchNearBlackToAlpha(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                Object.DestroyImmediate(tex);
                return;
            }

            Color[] pixels = tex.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                if (c.r <= 0.08f && c.g <= 0.08f && c.b <= 0.08f)
                    pixels[i] = Color.clear;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void CoverBakedAmount(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                Object.DestroyImmediate(tex);
                return;
            }

            int w = tex.width;
            int h = tex.height;
            int sampleX = Mathf.Clamp(Mathf.RoundToInt(w * 0.80f), 0, w - 1);
            int sampleY = Mathf.Clamp(Mathf.RoundToInt(h * 0.78f), 0, h - 1);
            Color cream = tex.GetPixel(sampleX, sampleY);

            int x0 = Mathf.RoundToInt(w * 0.40f);
            int x1 = Mathf.RoundToInt(w * 0.92f);
            int y0 = Mathf.RoundToInt(h * 0.34f);
            int y1 = Mathf.RoundToInt(h * 0.70f);
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                    tex.SetPixel(x, y, cream);
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static Sprite LoadOrCreate(
            string fileName,
            System.Action<Texture2D> paint,
            int border,
            TextureWrapMode wrap = TextureWrapMode.Clamp,
            int ppu = 100,
            bool force = false)
        {
            EnsureFolder(Folder);
            string path = Folder + "/" + fileName;
            if (!File.Exists(path) || force)
            {
                Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                paint(tex);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = wrap;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void DrawRounded(Texture2D tex, Color color, float radius)
        {
            int w = tex.width;
            int h = tex.height;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float a = RoundedAlpha(x, y, w, h, radius);
                    tex.SetPixel(x, y, new Color(color.r, color.g, color.b, a));
                }
            }
        }

        private static float RoundedAlpha(int x, int y, int w, int h, float radius)
        {
            float cx = Mathf.Clamp(x + 0.5f, radius, w - radius);
            float cy = Mathf.Clamp(y + 0.5f, radius, h - radius);
            float dx = x + 0.5f - cx;
            float dy = y + 0.5f - cy;
            float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
            return Mathf.Clamp01(0.5f - dist);
        }

        private static void DrawCircle(Texture2D tex, Color color, int inset)
        {
            int w = tex.width;
            float r = w * 0.5f - inset;
            Vector2 c = new Vector2(w * 0.5f, w * 0.5f);
            for (int y = 0; y < w; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    tex.SetPixel(x, y, new Color(color.r, color.g, color.b, a));
                }
            }
        }

        private static void Clear(Texture2D tex)
        {
            Color empty = new Color(0, 0, 0, 0);
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                    tex.SetPixel(x, y, empty);
        }

        private static void FillCircle(Texture2D tex, Vector2 c, float r, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - r - 1));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(c.x + r + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - r - 1));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(c.y + r + 1));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) - r;
                    float a = Mathf.Clamp01(0.5f - d) * color.a;
                    if (a <= 0f)
                        continue;
                    Color prev = tex.GetPixel(x, y);
                    tex.SetPixel(x, y, Color.Lerp(prev, color, a));
                }
            }
        }

        private static void FillRect(Texture2D tex, Rect rect, Color color, float radius = 0f)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(rect.xMin));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(rect.xMax));
            int minY = Mathf.Max(0, Mathf.FloorToInt(rect.yMin));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(rect.yMax));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float a = 1f;
                    if (radius > 0f)
                        a = RoundedAlpha(x - (int)rect.xMin, y - (int)rect.yMin, (int)rect.width, (int)rect.height, radius);
                    if (a <= 0.01f)
                        continue;
                    Color prev = tex.GetPixel(x, y);
                    Color c = color;
                    c.a *= a;
                    tex.SetPixel(x, y, Color.Lerp(prev, c, c.a));
                }
            }
        }

        private static void DrawCoin(Texture2D tex)
        {
            Clear(tex);
            Vector2 c = new Vector2(128, 128);
            FillCircle(tex, c, 110, new Color32(0x8A, 0x4A, 0x12, 255));
            FillCircle(tex, c, 100, new Color32(0xF5, 0xC5, 0x42, 255));
            FillCircle(tex, c, 78, new Color32(0xFF, 0xE0, 0x82, 255));
            FillCircle(tex, c, 54, new Color32(0xF5, 0xC5, 0x42, 255));
        }

        private static void DrawGift(Texture2D tex)
        {
            Clear(tex);
            FillRect(tex, new Rect(48, 40, 160, 120), new Color32(0x42, 0xB0, 0xF5, 255), 16);
            FillRect(tex, new Rect(40, 148, 176, 44), new Color32(0x2E, 0x8B, 0xC9, 255), 12);
            FillRect(tex, new Rect(114, 40, 28, 152), new Color32(0xF5, 0xC5, 0x42, 255), 6);
            FillCircle(tex, new Vector2(108, 196), 22, new Color32(0xF2, 0x6B, 0x8A, 255));
            FillCircle(tex, new Vector2(148, 196), 22, new Color32(0xF2, 0x6B, 0x8A, 255));
        }

        private static void DrawNoAds(Texture2D tex)
        {
            Clear(tex);
            FillCircle(tex, new Vector2(128, 128), 96, new Color32(0x6B, 0x3E, 0x2E, 255));
            FillRect(tex, new Rect(70, 110, 70, 40), Color.white, 8);
            FillRect(tex, new Rect(128, 96, 48, 68), Color.white, 10);
            for (int i = 0; i < 256; i++)
            {
                int x = 48 + i / 2;
                int y = 48 + i / 2;
                if (x < 208 && y < 208)
                    FillRect(tex, new Rect(x, y, 8, 8), new Color32(0xD1, 0x4B, 0x6A, 255));
            }
        }

        private static void DrawCrown(Texture2D tex)
        {
            Clear(tex);
            FillRect(tex, new Rect(52, 70, 152, 70), new Color32(0xF5, 0xC5, 0x42, 255), 10);
            FillCircle(tex, new Vector2(70, 150), 24, new Color32(0xF5, 0xC5, 0x42, 255));
            FillCircle(tex, new Vector2(128, 176), 28, new Color32(0xF5, 0xC5, 0x42, 255));
            FillCircle(tex, new Vector2(186, 150), 24, new Color32(0xF5, 0xC5, 0x42, 255));
            FillCircle(tex, new Vector2(128, 176), 12, new Color32(0xF2, 0x6B, 0x8A, 255));
        }

        private static void DrawCart(Texture2D tex)
        {
            Clear(tex);
            FillRect(tex, new Rect(56, 90, 140, 80), new Color32(0x6B, 0x3E, 0x2E, 255), 12);
            FillRect(tex, new Rect(48, 150, 160, 24), new Color32(0x6B, 0x3E, 0x2E, 255), 8);
            FillCircle(tex, new Vector2(92, 70), 16, new Color32(0x6B, 0x3E, 0x2E, 255));
            FillCircle(tex, new Vector2(164, 70), 16, new Color32(0x6B, 0x3E, 0x2E, 255));
        }

        private static void DrawMedal(Texture2D tex)
        {
            Clear(tex);
            FillRect(tex, new Rect(88, 150, 32, 70), new Color32(0xD1, 0x4B, 0x6A, 255), 6);
            FillRect(tex, new Rect(136, 150, 32, 70), new Color32(0x42, 0xB0, 0xF5, 255), 6);
            FillCircle(tex, new Vector2(128, 110), 70, new Color32(0xF5, 0xC5, 0x42, 255));
            FillCircle(tex, new Vector2(128, 110), 46, new Color32(0xFF, 0xE0, 0x82, 255));
        }

        private static void DrawTeam(Texture2D tex)
        {
            Clear(tex);
            FillCircle(tex, new Vector2(92, 160), 32, new Color32(0x6B, 0x3E, 0x2E, 255));
            FillCircle(tex, new Vector2(164, 160), 32, new Color32(0x6B, 0x3E, 0x2E, 255));
            FillCircle(tex, new Vector2(92, 90), 46, new Color32(0x6B, 0x3E, 0x2E, 255));
            FillCircle(tex, new Vector2(164, 90), 46, new Color32(0x6B, 0x3E, 0x2E, 255));
        }

        private static void DrawCalendar(Texture2D tex)
        {
            Clear(tex);
            FillRect(tex, new Rect(48, 48, 160, 160), new Color32(0xF2, 0x6B, 0x8A, 255), 18);
            FillRect(tex, new Rect(48, 148, 160, 60), new Color32(0xD1, 0x4B, 0x6A, 255), 12);
            FillRect(tex, new Rect(76, 88, 28, 28), Color.white, 6);
            FillRect(tex, new Rect(114, 88, 28, 28), Color.white, 6);
            FillRect(tex, new Rect(152, 88, 28, 28), Color.white, 6);
        }

        private static void DrawGingham(Texture2D tex)
        {
            Color a = new Color32(0xF2, 0x6B, 0x7A, 255);
            Color b = new Color32(0xFF, 0xC4, 0xCC, 255);
            for (int y = 0; y < tex.height; y++)
            {
                for (int x = 0; x < tex.width; x++)
                    tex.SetPixel(x, y, ((x / 32) + (y / 32)) % 2 == 0 ? a : b);
            }
        }

        private static void DrawWood(Texture2D tex)
        {
            for (int y = 0; y < tex.height; y++)
            {
                float n = 0.5f + 0.5f * Mathf.Sin(y * 0.12f);
                Color c = Color.Lerp(new Color32(0x5A, 0x34, 0x22, 255), new Color32(0x8A, 0x56, 0x36, 255), n);
                for (int x = 0; x < tex.width; x++)
                {
                    float grain = 0.06f * Mathf.Sin((x + y) * 0.2f);
                    tex.SetPixel(x, y, c + new Color(grain, grain * 0.7f, 0f, 0f));
                }
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
