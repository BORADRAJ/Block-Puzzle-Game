// Sets up the bottom-nav tab screens and language support on the app shell:
//  - Rank / Team: replaces the placeholder "Coming Soon..." text with ComingSoonScreenView (designed screen);
//  - Shop / Rank / Team / Event Center: transparent page background (the shell's game background shows through);
//  - Baloo 2 font assets: Noto Sans Black as a fallback, so Cyrillic (Русский) renders.
// Safe to run more than once.
using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static class TabScreensSetup
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string HeaderPath = "Assets/TheVayuputra/JigsawPuzzle/GUI/Popups/Purple/Shop/header_bar.png";
    private const string NotoPath = "Assets/TheVayuputra/TheVayuputra Core/Fonts/NotoSans-Black SDF.asset";
    private static readonly string[] BalooPaths =
    {
        "Assets/Resources/Fonts/Baloo2-ExtraBold SDF.asset",
        "Assets/Resources/Fonts/Baloo2-Regular SDF.asset",
        "Assets/TheVayuputra/JigsawPuzzle/Fonts/Baloo2/Baloo2-Regular SDF.asset",
    };

    // Transparent: the page background is the app shell's own BG, controlled separately by the game UI.
    private static readonly Color PageColor = new Color(1f, 1f, 1f, 0f);

    [MenuItem("Tools/Jigsaw/Set Up Tab Screens and Language Fonts")]
    public static void Apply()
    {
        var log = new System.Text.StringBuilder();
        Sprite header = AssetDatabase.LoadAssetAtPath<Sprite>(HeaderPath);

        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Transform screens = root.transform.Find("SafeArea/Screen");
            SetUpComingSoon(screens.Find("RankScreen"), ComingSoonScreenView.Kind.Rank, header, log);
            SetUpComingSoon(screens.Find("TeamScreen"), ComingSoonScreenView.Kind.Team, header, log);

            foreach (string name in new[] { "ShopScreen", "EventsScreen" })
            {
                Image page = screens.Find(name)?.GetComponent<Image>();
                if (page == null)
                    continue;
                page.sprite = null;
                page.color = PageColor;
                page.raycastTarget = true; // still blocks taps from reaching anything behind the tab
                log.AppendLine(name + " background made transparent");
            }

            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        TMP_FontAsset noto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NotoPath);
        foreach (string path in BalooPaths)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null || noto == null)
                continue;
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(noto))
            {
                font.fallbackFontAssetTable.Add(noto);
                EditorUtility.SetDirty(font);
                log.AppendLine("Noto fallback added to " + font.name);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[TabScreensSetup]\n" + log);
    }

    private static void SetUpComingSoon(Transform screen, ComingSoonScreenView.Kind kind, Sprite header, System.Text.StringBuilder log)
    {
        if (screen == null)
            return;

        // Remove the old placeholder texts.
        for (int i = screen.childCount - 1; i >= 0; i--)
        {
            Transform child = screen.GetChild(i);
            if (child.name == "Title" || child.name == "Coming Soon" || child.name == "ComingSoonArea")
                Object.DestroyImmediate(child.gameObject);
        }

        Image background = screen.GetComponent<Image>();
        if (background != null)
        {
            background.sprite = null;
            background.color = PageColor;
            background.raycastTarget = true;
        }

        ComingSoonScreenView view = screen.GetComponent<ComingSoonScreenView>() ?? screen.gameObject.AddComponent<ComingSoonScreenView>();
        var so = new SerializedObject(view);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("headerSprite").objectReferenceValue = header;
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine(screen.name + " set up as " + kind);
    }
}
