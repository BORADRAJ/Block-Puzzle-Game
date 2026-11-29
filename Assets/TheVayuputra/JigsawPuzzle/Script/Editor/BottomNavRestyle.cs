// Applies the purple-rim bottom navigation design to the app shell:
//  cream bar with a glossy purple rim and soft dividers, five evenly spaced tab icons, and the selected tab shown as a
//  raised purple tile (the existing sliding "mover") with its name in white under the icon.
// Buttons, TabManager wiring and screens are untouched. Safe to run more than once.
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static class BottomNavRestyle
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string ArtFolder = "Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/Nav/";
    private static readonly string[] Tabs = { "CategoriesTab", "RankTab", "HomeTab", "TeamTab", "EventsTab" };
    private static readonly string[] Icons = { "icon_categories", "icon_rank", "icon_home", "icon_team", "icon_events" };

    // Layout in canvas units (1080 reference width) inside the 280-unit BottomNav strip.
    private const float BarInsetX = 8f, BarBottom = 12f, BarHeight = 236f;
    private const float TabSize = 200f;
    // Tab centres run between these fractions, so the selected tile of an end tab stays on narrow (tall) screens.
    private const float FirstTab = 0.125f, LastTab = 0.875f;
    private const float TileWidth = 232f, TileHeight = 248f;

    [MenuItem("Tools/Jigsaw/Apply Purple Bottom Nav")]
    public static void Apply()
    {
        ConfigureImport();
        Sprite bar = Load("nav_bar"), tile = Load("nav_tile"), divider = Load("nav_divider");
        if (bar == null || tile == null)
        {
            Debug.LogError("[BottomNavRestyle] Nav art missing in " + ArtFolder);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            RectTransform nav = (RectTransform)root.transform.Find("SafeArea/BottomNav");
            HorizontalLayoutGroup layout = nav.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
                layout.enabled = false; // tabs are placed explicitly below

            Image navImage = nav.GetComponent<Image>();
            navImage.sprite = null;
            navImage.color = new Color(1f, 1f, 1f, 0f);
            navImage.raycastTarget = true; // taps on the bar never reach the screen behind

            // Bar art (first child so it draws behind the tile and icons).
            Transform barT = nav.Find("BarArt");
            Image barImage = barT != null ? barT.GetComponent<Image>() : NewImage("BarArt", nav);
            barImage.sprite = bar;
            barImage.type = Image.Type.Sliced;
            barImage.pixelsPerUnitMultiplier = bar.rect.height / BarHeight;
            barImage.raycastTarget = false;
            RectTransform barRect = barImage.rectTransform;
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.offsetMin = new Vector2(BarInsetX, BarBottom);
            barRect.offsetMax = new Vector2(-BarInsetX, BarBottom + BarHeight);
            barRect.SetAsFirstSibling();
            if (barRect.GetComponent<LayoutElement>() == null)
                barRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // Dividers between tabs.
            for (int i = 1; i < Tabs.Length; i++)
            {
                string name = "Divider" + i;
                Transform existing = barRect.Find(name);
                Image d = existing != null ? existing.GetComponent<Image>() : NewImage(name, barRect);
                d.sprite = divider;
                d.color = divider != null ? Color.white : new Color32(226, 196, 170, 255);
                d.raycastTarget = false;
                RectTransform r = d.rectTransform;
                float x = Mathf.Lerp(FirstTab, LastTab, (i - 0.5f) / (Tabs.Length - 1));
                r.anchorMin = new Vector2(x, 0.2f);
                r.anchorMax = new Vector2(x, 0.8f);
                r.sizeDelta = new Vector2(6f, 0f);
                r.anchoredPosition = Vector2.zero;
            }

            float barCentre = BarBottom + BarHeight * 0.5f;

            // Selected tile = the existing sliding mover image.
            RectTransform mover = (RectTransform)nav.Find("BottomMover");
            Image tileImage = mover.Find("Image").GetComponent<Image>();
            tileImage.sprite = tile;
            tileImage.type = Image.Type.Simple;
            tileImage.preserveAspect = false;
            RectTransform tileRect = tileImage.rectTransform;
            tileRect.sizeDelta = new Vector2(TileWidth, TileHeight);
            tileRect.anchoredPosition = new Vector2(0f, barCentre + 6f - mover.rect.height * 0.5f);
            mover.SetSiblingIndex(1);

            // Tabs: equal fifths, icons centred on the bar; labels sit in the tile's lower band when selected.
            TMP_FontAsset bold = Resources.Load<TMP_FontAsset>("Fonts/Baloo2-ExtraBold SDF");
            for (int i = 0; i < Tabs.Length; i++)
            {
                RectTransform tab = (RectTransform)nav.Find(Tabs[i]);
                tab.anchorMin = tab.anchorMax = new Vector2(Mathf.Lerp(FirstTab, LastTab, i / (Tabs.Length - 1f)), 0f);
                tab.pivot = new Vector2(0.5f, 0.5f);
                tab.sizeDelta = new Vector2(TabSize, TabSize);
                tab.anchoredPosition = new Vector2(0f, barCentre);
                tab.localScale = Vector3.one;

                Image icon = tab.Find("Icon").GetComponent<Image>();
                Sprite art = Load(Icons[i]);
                if (art != null)
                    icon.sprite = art;
                icon.preserveAspect = true;
                RectTransform ir = icon.rectTransform;
                ir.anchorMin = new Vector2(0.18f, 0.2f);
                ir.anchorMax = new Vector2(0.82f, 0.84f);
                ir.offsetMin = ir.offsetMax = Vector2.zero;

                // Label band: tile bottom area, measured for the lifted (selected) tab.
                Transform plate = tab.Find("LabelPlate");
                if (plate != null)
                {
                    Image plateImage = plate.GetComponent<Image>();
                    if (plateImage != null)
                        plateImage.color = new Color(1f, 1f, 1f, 0f);
                    RectTransform pr = (RectTransform)plate;
                    pr.anchorMin = new Vector2(0.03f, -0.08f);
                    pr.anchorMax = new Vector2(0.97f, 0.2f);
                    pr.offsetMin = pr.offsetMax = Vector2.zero;
                    TextMeshProUGUI label = plate.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null)
                    {
                        if (bold != null)
                            label.font = bold;
                        label.fontStyle = FontStyles.UpperCase;
                        label.color = Color.white;
                        label.alignment = TextAlignmentOptions.Center;
                        label.enableAutoSizing = true;
                        label.fontSizeMin = 22f;
                        label.fontSizeMax = 46f;
                        label.textWrappingMode = TextWrappingModes.NoWrap;
                        Material outlined = LabelMaterial(bold);
                        if (outlined != null)
                            label.fontSharedMaterial = outlined;
                        RectTransform lr = label.rectTransform;
                        lr.anchorMin = Vector2.zero;
                        lr.anchorMax = Vector2.one;
                        lr.offsetMin = lr.offsetMax = Vector2.zero;
                    }
                    plate.gameObject.SetActive(i == 2);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[BottomNavRestyle] Purple bottom nav applied.");
    }

    private static Image NewImage(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go.GetComponent<Image>();
    }

    /// <summary>Shared, saved material: white label with a deep-purple outline (instancing in edit mode fails).</summary>
    private static Material LabelMaterial(TMP_FontAsset font)
    {
        if (font == null)
            return null;
        string path = ArtFolder + "NavLabel.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture(ShaderUtilities.ID_MainTex, font.material.GetTexture(ShaderUtilities.ID_MainTex));
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(70, 20, 140, 255));
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + name + ".png");

    private static void ConfigureImport()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled ||
                           importer.spriteImportMode != SpriteImportMode.Single; // auto-sliced "Multiple" breaks icons
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // Drop sprite rects left from an earlier auto-sliced "Multiple" import (they leave tiny fragment sprites).
            var so = new SerializedObject(importer);
            SerializedProperty slices = so.FindProperty("m_SpriteSheet.m_Sprites");
            if (slices != null && slices.arraySize > 0)
            {
                slices.arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (path.EndsWith("nav_bar.png"))
            {
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                float cap = Mathf.Min(220f, w * 0.45f); // rounded end caps (Codex report)
                Vector4 border = new Vector4(cap, 0f, cap, 0f);
                if (importer.spriteBorder != border)
                {
                    importer.spriteBorder = border;
                    changed = true;
                }
            }
            if (changed)
                importer.SaveAndReimport();
        }
    }
}
