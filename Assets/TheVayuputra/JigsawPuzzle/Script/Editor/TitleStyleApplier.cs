// Applies the shared TitleStyle to every screen / popup title in the app shell prefab and the Gameplay scene.
// Only title texts are touched (names below); body text, button labels and row titles keep their own styles.
// Safe to run more than once; also creates Resources/UI/TitleStyle.asset on first run.
using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class TitleStyleApplier
{
    private const string StylePath = "Assets/Resources/UI/TitleStyle.asset";
    private const string MasterMaterial = "Assets/TheVayuputra/JigsawPuzzle/GUI/Popups/Materials/Baloo2_ExtraBold_Outline_4B1A8C.mat";
    private const string FontPath = "Assets/Resources/Fonts/Baloo2-ExtraBold SDF.asset";
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string GameplayScenePath = "Assets/TheVayuputra/JigsawPuzzle/Scene/Gameplay.unity";

    // Full-screen header pills.
    private static readonly string[] ScreenTitles =
    {
        "SafeArea/Screen/ShopScreen/ShopArea/HeaderBar/Title",
        "SafeArea/Screen/EventsScreen/HeaderBar/Title",
        "SafeArea/CategoryScreen/Header/Title",
        "SafeArea/CollectionPanel/Header/Title",
    };

    [MenuItem("Tools/Jigsaw/Apply Shared Title Style")]
    public static void Apply()
    {
        TitleStyle style = EnsureStyle();
        var log = new System.Text.StringBuilder();

        GameObject shell = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            foreach (string path in ScreenTitles)
                Style(shell.transform.Find(path), true, log);
            // Popup plaque titles: every direct "Title" of a popup / card.
            foreach (TextMeshProUGUI t in shell.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (IsPopupTitle(t) && !IsScreenTitle(shell.transform, t.transform))
                    Style(t.transform, false, log);
            PrefabUtility.SaveAsPrefabAsset(shell, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shell);
        }

        var scene = EditorSceneManager.GetSceneByPath(GameplayScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (TextMeshProUGUI t in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (IsPopupTitle(t) || t.name == "Congretulations")
                    Style(t.transform, false, log);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);

        AssetDatabase.SaveAssets();
        Debug.Log("[TitleStyleApplier] Shared title style (" + style.material.name + ") applied to:\n" + log);
    }

    private static bool IsPopupTitle(TextMeshProUGUI t)
    {
        if (t.name != "Title")
            return false;
        // Skip card / list item titles (e.g. the category card template) - only popup and screen headers.
        string parent = t.transform.parent != null ? t.transform.parent.name : string.Empty;
        return !parent.Contains("Template") && !parent.Contains("Card") || parent == "PurpleCard";
    }

    private static bool IsScreenTitle(Transform root, Transform t)
    {
        foreach (string path in ScreenTitles)
            if (root.Find(path) == t)
                return true;
        return false;
    }

    private static void Style(Transform t, bool screenHeader, System.Text.StringBuilder log)
    {
        TextMeshProUGUI text = t != null ? t.GetComponent<TextMeshProUGUI>() : null;
        if (text == null)
            return;
        TitleStyle.Apply(text, screenHeader);
        EditorUtility.SetDirty(text);
        string path = t.name;
        for (Transform p = t.parent; p != null && p.parent != null; p = p.parent)
            path = p.name + "/" + path;
        log.AppendLine("  " + path + " ('" + text.text + "')");
    }

    private static TitleStyle EnsureStyle()
    {
        TitleStyle style = AssetDatabase.LoadAssetAtPath<TitleStyle>(StylePath);
        if (style == null)
        {
            style = ScriptableObject.CreateInstance<TitleStyle>();
            AssetDatabase.CreateAsset(style, StylePath);
        }
        style.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        style.material = AssetDatabase.LoadAssetAtPath<Material>(MasterMaterial);
        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssets();
        return style;
    }
}
