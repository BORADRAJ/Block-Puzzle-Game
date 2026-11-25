// Applies the "no banner ad, see-through popups" layout to the app shell and the play screen:
//  - home / level screen: the bottom nav sits on the screen edge (no 110-unit banner strip) and the content above
//    it moves down with it; popups no longer reserve banner space;
//  - Shop: the coin-pack popup (also opened by the Shop tab) has a transparent backdrop and a margin so the screen
//    behind shows through the dim;
//  - Exit: only the purple themed popup remains (the red reference overlay on top of it is removed);
//  - Level Quit (play screen): transparent dim instead of an opaque slate background.
// Safe to run more than once (e.g. after re-running the UI builders).
using JigsawPuzzleGame.AppUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

internal static class NoBannerLayoutFixes
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string ThemePath = "Assets/TheVayuputra/JigsawPuzzle/Data/UI/UITheme.asset";
    private const string GameplayScenePath = "Assets/TheVayuputra/JigsawPuzzle/Scene/Gameplay.unity";

    /// <summary>The see-through dim used behind every popup.</summary>
    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.5f);

    [MenuItem("Tools/Jigsaw/Apply No-Banner Layout and Transparent Popups")]
    public static void Apply()
    {
        string report = FixShell() + FixTheme() + FixGameplayScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[NoBannerLayoutFixes]\n" + report);
    }

    private static string FixShell()
    {
        var log = new System.Text.StringBuilder();
        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Transform safe = root.transform.Find("SafeArea");

            // Bottom nav down to the edge; everything laid out above it follows by the same amount.
            RectTransform nav = (RectTransform)safe.Find("BottomNav");
            float lift = nav.anchoredPosition.y;
            if (lift > 0.5f)
            {
                nav.anchoredPosition = new Vector2(nav.anchoredPosition.x, 0f);
                ShiftDown(safe, "Screen/HomeScreen/Content/ActionRow", lift, true, log);
                ShiftDown(safe, "HomeScreenUI/LevelBoardUI/BoardArea", lift, false, log);
                ShiftDown(safe, "Screen/ShopScreen/ShopArea", lift, false, log);
                ShiftDown(safe, "Screen/EventsScreen/EventArea", lift, false, log);
                log.AppendLine("BottomNav lowered by " + lift);
            }

            foreach (PopupEntranceAnimation motion in root.GetComponentsInChildren<PopupEntranceAnimation>(true))
            {
                var so = new SerializedObject(motion);
                so.FindProperty("bottomReserve").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            log.AppendLine("Popup banner reserve removed");

            // Popup host dim: see-through.
            Image overlay = safe.Find("PopupOverlay")?.GetComponent<Image>();
            if (overlay != null)
                overlay.color = Dim;

            // Shop popup: transparent backdrop, inset card, list down to the panel's bottom edge.
            Transform shop = safe.Find("PopupOverlay/CoinPacksPopup");
            if (shop != null)
            {
                Image backdrop = shop.GetComponent<Image>();
                if (backdrop != null)
                {
                    backdrop.color = new Color(1f, 1f, 1f, 0f);
                    backdrop.raycastTarget = true; // still blocks taps on the screen behind
                }
                var motion = shop.GetComponent<PopupEntranceAnimation>();
                if (motion != null)
                {
                    var so = new SerializedObject(motion);
                    // The pack rows are a fixed, non-scrolling list. Keep the shop large enough
                    // to show the sixth offer instead of cropping it at the bottom.
                    so.FindProperty("horizontalMargin").floatValue = 12f;
                    so.FindProperty("verticalMargin").floatValue = 12f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                RectTransform list = shop.Find("PackList") as RectTransform;
                if (list != null && list.offsetMin.y > 40f)
                    list.offsetMin = new Vector2(list.offsetMin.x, 36f);
                log.AppendLine("Shop popup made see-through");
            }

            // Exit: keep only the purple themed card.
            Transform exit = safe.Find("GameExitPanel");
            if (exit != null)
            {
                Transform reference = exit.Find("ReferenceExitPopupVisual");
                if (reference != null)
                {
                    Object.DestroyImmediate(reference.gameObject);
                    log.AppendLine("Red reference exit popup removed");
                }
                Image panelImage = exit.GetComponent<Image>();
                if (panelImage != null)
                    panelImage.color = new Color(0f, 0f, 0f, 0f);
                Image bg = exit.Find("bg")?.GetComponent<Image>();
                if (bg != null)
                    bg.color = Dim;
            }

            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return log.ToString();
    }

    private static void ShiftDown(Transform safe, string path, float amount, bool moveTop, System.Text.StringBuilder log)
    {
        RectTransform rect = safe.Find(path) as RectTransform;
        if (rect == null)
        {
            log.AppendLine("  (missing " + path + ")");
            return;
        }
        rect.offsetMin = new Vector2(rect.offsetMin.x, Mathf.Max(0f, rect.offsetMin.y - amount));
        if (moveTop)
            rect.offsetMax = new Vector2(rect.offsetMax.x, rect.offsetMax.y - amount);
        log.AppendLine("  " + path + " moved down " + amount);
    }

    private static string FixTheme()
    {
        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
        if (theme == null)
            return string.Empty;
        var so = new SerializedObject(theme);
        so.FindProperty("bannerReserveHeight").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return "UITheme banner reserve = 0\n";
    }

    private static string FixGameplayScene()
    {
        var scene = EditorSceneManager.GetSceneByPath(GameplayScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);

        string result = string.Empty;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                // Level Quit and Time's Up (LevelFailed): see-through dim instead of an opaque backdrop.
                if (t.name != "LevelQuit" && t.name != "LevelFailed")
                    continue;
                foreach (Transform child in t)
                {
                    Image bg = child.GetComponent<Image>();
                    RectTransform r = child as RectTransform;
                    bool fullScreen = r != null && r.anchorMin == Vector2.zero && r.anchorMax == Vector2.one;
                    if (bg == null || bg.sprite != null || (!fullScreen && child.name != "background"))
                        continue;
                    bg.color = Dim;
                    EditorUtility.SetDirty(bg);
                    result += t.name + "/" + child.name + " made see-through\n";
                }
            }
        }
        if (result.Length == 0)
            result = "Level Quit / Time's Up backgrounds not found\n";

        EditorSceneManager.SaveScene(scene);
        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);
        return result;
    }
}
