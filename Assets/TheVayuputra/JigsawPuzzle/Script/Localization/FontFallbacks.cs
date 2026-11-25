using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The game font (Baloo 2) has Latin glyphs only. Cyrillic comes from the bundled Noto Sans fallback set on the
    /// font assets; Korean / Chinese / Japanese come from the device's own CJK font (Noto Sans CJK on Android), loaded
    /// here at startup and added as a dynamic fallback. Nothing is bundled for CJK, so the build stays small.
    /// </summary>
    public static class FontFallbacks
    {
        // Preferred file names, best first. Android: Noto CJK; Windows editor: Malgun / Microsoft YaHei.
        private static readonly string[] Candidates =
        {
            "notosanscjk-bold", "notosanscjk-medium", "notosanscjk-regular", "notosanscjk", "notosanskr", "notosanssc",
            "notosansjp", "sourcehansans", "droidsansfallback", "malgunbd", "malgun", "msyhbd", "msyh", "yugothb",
        };

        private const string Probe = "한中語";

        private static readonly List<TMP_FontAsset> patched = new List<TMP_FontAsset>();
        private static TMP_FontAsset cjk;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            cjk = CreateCjkFallback();
            if (cjk == null)
            {
                Debug.LogWarning("[FontFallbacks] No CJK system font found; Korean / Chinese / Japanese text may not render.");
                return;
            }

            Attach(UiKit.BoldFont);
            Attach(UiKit.Font);
            Attach(TMP_Settings.defaultFontAsset);
            Application.quitting += Detach;
        }

        private static void Attach(TMP_FontAsset font)
        {
            if (font == null || patched.Contains(font))
                return;
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(cjk))
                font.fallbackFontAssetTable.Add(cjk);
            patched.Add(font);
        }

        // The runtime-created fallback must never stay referenced by a project asset after play mode.
        private static void Detach()
        {
            foreach (TMP_FontAsset font in patched)
                if (font != null && font.fallbackFontAssetTable != null)
                    font.fallbackFontAssetTable.Remove(cjk);
            patched.Clear();
        }

        private static TMP_FontAsset CreateCjkFallback()
        {
            string[] paths;
            try
            {
                paths = Font.GetPathsToOSFonts();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FontFallbacks] Could not list system fonts: " + e.Message);
                return null;
            }

            foreach (string wanted in Candidates)
            {
                foreach (string path in paths)
                {
                    string file = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    if (!file.StartsWith(wanted) || !Covers(path))
                        continue;

                    TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(path, 0, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
                    if (asset == null)
                        continue;
                    asset.name = "CJK Fallback (" + System.IO.Path.GetFileName(path) + ")";
                    asset.isMultiAtlasTexturesEnabled = true;
                    return asset;
                }
            }
            return null;
        }

        private static bool Covers(string path)
        {
            if (FontEngine.LoadFontFace(path, 90) != FontEngineError.Success)
                return false;
            foreach (char c in Probe)
                if (!FontEngine.TryGetGlyphIndex(c, out uint index) || index == 0)
                    return false;
            return true;
        }
    }
}
