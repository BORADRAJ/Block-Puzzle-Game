// Home screen navigation (app shell prefab):
//  - the old Categories button becomes the Shop button in the top bar, between the coin bar and the settings gear
//    (the same object, with the existing Shop icon, so nothing is duplicated);
//  - Play is alone in its row, centred (HomeScreenController fits it between the board and the bottom panel);
//  - the bottom panel's Shop tab becomes the Categories tab, which shows the existing Collection panel as a tab screen
//    with the bottom panel still visible; the unused Shop tab screen is switched off.
// Safe to run more than once.
using JigsawPuzzleGame.AppUI;
using TheVayuputra.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

internal static class HomeNavLayout
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string Gui = "Assets/TheVayuputra/JigsawPuzzle/GUI/";
    private const string CategoryIcon = Gui + "AppUI/Nav/icon_categories.png";

    // Canvas units (1080 reference width).
    private const float CoinBarWidth = 324f, GearWidth = 118f, Gap = 24f;
    private const float ShopWidth = 330f, ShopHeight = 112f;
    // Collection panel as a tab: kept clear of the bottom panel, title only in the header.
    internal const float TabBottomLift = 226f, TabTopInset = 216f;

    [MenuItem("Tools/Jigsaw/Apply Home Navigation (Shop On Top, Categories Tab)")]
    public static void Apply()
    {
        ImportIcon();
        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Transform safe = root.transform.Find("SafeArea");
            TabManager tabs = root.GetComponentInChildren<TabManager>(true);
            BuildShopAndPlay(safe);
            BuildCategoriesTab(safe, tabs);
            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[HomeNavLayout] Applied.");
    }

    private static void ImportIcon()
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(CategoryIcon);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 256;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    private static void BuildShopAndPlay(Transform safe)
    {
        Transform content = safe.Find("Screen/HomeScreen/Content");
        RectTransform topBar = (RectTransform)content.Find("TopBar");
        Transform row = content.Find("ActionRow");
        RectTransform play = (RectTransform)row.Find("JigsawSlideButton");
        play.anchorMin = play.anchorMax = play.pivot = new Vector2(0.5f, 0.5f);
        play.anchoredPosition = Vector2.zero;
        play.sizeDelta = new Vector2(511f, 300f);

        // The free space between the coin bar and the gear; the button is centred in it.
        RectTransform slot = topBar.Find("ShopSlot") as RectTransform;
        if (slot == null)
        {
            slot = NewRect("ShopSlot", topBar);
            Transform old = row.Find("SelectCategoryButton");
            old.SetParent(slot, false);
            old.name = "ShopButton";
        }
        slot.anchorMin = Vector2.zero;
        slot.anchorMax = Vector2.one;
        slot.offsetMin = new Vector2(CoinBarWidth + Gap, 0f);
        slot.offsetMax = new Vector2(-(GearWidth + Gap), 0f);

        RectTransform shop = (RectTransform)slot.Find("ShopButton");
        shop.anchorMin = shop.anchorMax = shop.pivot = new Vector2(0.5f, 0.5f);
        shop.anchoredPosition = Vector2.zero;
        shop.sizeDelta = new Vector2(ShopWidth, ShopHeight);
        shop.localScale = Vector3.one;

        Image face = shop.GetComponent<Image>();
        face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Gui + "Popups/Purple/ExitGame/btn_purple.png");
        face.type = Image.Type.Sliced;
        face.pixelsPerUnitMultiplier = face.sprite.rect.height / ShopHeight;
        face.preserveAspect = false;
        face.color = Color.white;
        face.raycastTarget = true;

        Button button = shop.GetComponent<Button>();
        ClearListeners(button); // the action is bound by HomeScreenController

        Image icon = Child<Image>(shop, "Icon");
        icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Gui + "AppUI/Nav/icon_shop.png");
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(72f, 5f), new Vector2(100f, 100f));

        TextMeshProUGUI label = Child<TextMeshProUGUI>(shop, "Label");
        label.text = "Shop";
        TitleStyle.Apply(label, false);
        label.fontSizeMax = 62f;
        label.fontSizeMin = 24f;
        label.raycastTarget = false;
        RectTransform lr = label.rectTransform;
        lr.anchorMin = new Vector2(0.38f, 0.1f);
        lr.anchorMax = new Vector2(0.93f, 1f);
        lr.offsetMin = lr.offsetMax = Vector2.zero;

        HomeScreenController home = content.GetComponentInParent<HomeScreenController>(true);
        SerializedObject so = new SerializedObject(home);
        so.FindProperty("shopButton").objectReferenceValue = button;
        so.FindProperty("shopLabel").objectReferenceValue = label;
        so.FindProperty("playButton").objectReferenceValue = play;
        so.FindProperty("actionRow").objectReferenceValue = row;
        so.FindProperty("boardFrame").objectReferenceValue = safe.Find("HomeScreenUI/LevelBoardUI/BoardArea/BG") ?? safe.Find("HomeScreenUI/LevelBoardUI/BG");
        so.FindProperty("navTile").objectReferenceValue = safe.Find("BottomNav/BottomMover/Image");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildCategoriesTab(Transform safe, TabManager tabs)
    {
        Transform nav = safe.Find("BottomNav");
        Transform tab = nav.Find("CategoriesTab") ?? nav.Find("ShopTab");
        tab.name = "CategoriesTab";
        tab.Find("Icon").GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CategoryIcon);

        // The Collection panel is the tab's screen: kitchen background, above the bottom panel, under it in draw order.
        Transform panel = safe.Find("CollectionPanel");
        if (nav.GetSiblingIndex() < panel.GetSiblingIndex())
            nav.SetSiblingIndex(panel.GetSiblingIndex());
        Image dark = panel.Find("bg").GetComponent<Image>();
        dark.color = new Color(1f, 1f, 1f, 0f);
        RectTransform frame = (RectTransform)panel.Find("PurpleFrame");
        frame.offsetMin = new Vector2(frame.offsetMin.x, 40f + TabBottomLift);
        RectTransform list = (RectTransform)panel.Find("Collection_Content");
        list.offsetMin = new Vector2(list.offsetMin.x, 78f + TabBottomLift);
        list.offsetMax = new Vector2(list.offsetMax.x, -TabTopInset);

        // A tab is left through the bottom panel, like the other tabs.
        panel.Find("Header/btnBack").gameObject.SetActive(false);
        panel.Find("Header/CloseButton").gameObject.SetActive(false);
        TMP_Text title = panel.Find("Header/Title").GetComponent<TMP_Text>();
        title.text = "Categories";

        // The old Shop tab screen is not reachable any more (the Shop is one shared popup).
        safe.Find("Screen/ShopScreen").gameObject.SetActive(false);

        SerializedObject so = new SerializedObject(tabs);
        so.FindProperty("AllPanel").GetArrayElementAtIndex(0).objectReferenceValue = null;
        so.FindProperty("categoriesPanel").objectReferenceValue = panel.GetComponent<VayuPopup>();
        so.FindProperty("categoriesTitle").objectReferenceValue = title;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ helpers

    private static void ClearListeners(Button button)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static T Child<T>(Transform parent, string name) where T : Component
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.GetComponent<T>();
        RectTransform r = NewRect(name, parent);
        r.gameObject.AddComponent<CanvasRenderer>();
        return r.gameObject.AddComponent<T>();
    }

    private static void Place(RectTransform r, Vector2 anchor, Vector2 position, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }
}
