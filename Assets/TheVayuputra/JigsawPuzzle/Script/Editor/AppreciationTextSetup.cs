// Styles the existing appreciation text (FeedbackAnimation) in the Gameplay scene and the Canvas-UIManger prefab:
// the title font (Baloo 2 ExtraBold), a dedicated TMP material preset (purple outline + soft shadow), white / gold /
// orange gradients, the eight messages and readable timings. Safe to run more than once.
using System.Collections.Generic;
using JigsawPuzzleGame;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class AppreciationTextSetup
{
    private const string FontPath = "Assets/Resources/Fonts/Baloo2-ExtraBold SDF.asset";
    private const string MaterialPath = "Assets/TheVayuputra/JigsawPuzzle/GUI/Popups/Materials/Baloo2_ExtraBold_Appreciation.mat";
    private const string ScenePath = "Assets/TheVayuputra/JigsawPuzzle/Scene/Gameplay.unity";
    private const string PrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/GamePlay/Canvas-UIManger.prefab";

    private static readonly string[] Words =
    {
        "PERFECT!", "AWESOME!", "EXCELLENT!", "GREAT JOB!", "AMAZING!", "WELL DONE!", "FANTASTIC!", "SUPERB!"
    };

    [MenuItem("Tools/Jigsaw/Apply Appreciation Text Style")]
    public static void Apply()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogError("[AppreciationTextSetup] Title font not found: " + FontPath);
            return;
        }
        Material material = EnsureMaterial(font);
        var log = new System.Text.StringBuilder();

        GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (FeedbackAnimation f in prefab.GetComponentsInChildren<FeedbackAnimation>(true))
                Style(f, font, material, "prefab", log);
            PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }

        var scene = EditorSceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (FeedbackAnimation f in root.GetComponentsInChildren<FeedbackAnimation>(true))
                Style(f, font, material, "Gameplay scene", log);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);

        AssetDatabase.SaveAssets();
        Debug.Log("[AppreciationTextSetup]\n" + log);
    }

    private static void Style(FeedbackAnimation feedback, TMP_FontAsset font, Material material, string where, System.Text.StringBuilder log)
    {
        TextMeshProUGUI label = feedback.textLabel;
        if (label == null)
        {
            log.AppendLine(where + ": no label assigned");
            return;
        }

        label.font = font;
        label.fontSharedMaterial = material;
        label.fontStyle = FontStyles.UpperCase;
        label.color = new Color(1f, 1f, 1f, 0f); // hidden until a match; the gradient supplies the colour
        label.enableVertexGradient = true;
        label.alignment = TextAlignmentOptions.MidlineRight;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.characterSpacing = 2f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 30f;
        label.fontSizeMax = 92f;
        label.raycastTarget = false;
        label.margin = new Vector4(4f, 0f, 10f, 0f);

        feedback.feedbackWords = new List<string>(Words);
        Color32 white = new Color32(255, 255, 238, 255), gold = new Color32(255, 222, 60, 255);
        Color32 amber = new Color32(255, 190, 20, 255), orange = new Color32(255, 136, 0, 255);
        feedback.colorGradients = new List<VertexGradient>
        {
            new VertexGradient(new Color32(255, 247, 160, 255), new Color32(255, 247, 160, 255), orange, orange),
            new VertexGradient(gold, gold, orange, orange),
            new VertexGradient(white, gold, amber, orange),
        };
        feedback.popDuration = 0.32f;
        feedback.holdDuration = 0.9f;
        feedback.fadeDuration = 0.3f;

        EditorUtility.SetDirty(label);
        EditorUtility.SetDirty(feedback);
        log.AppendLine(where + ": " + feedback.name + " styled");
    }

    private static Material EnsureMaterial(TMP_FontAsset font)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (m == null)
        {
            m = new Material(font.material);
            AssetDatabase.CreateAsset(m, MaterialPath);
        }
        m.SetTexture(ShaderUtilities.ID_MainTex, font.material.GetTexture(ShaderUtilities.ID_MainTex));
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.22f);
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.17f);
        m.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(84, 26, 140, 255)); // the titles' purple
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(60, 14, 96, 190));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.7f);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.35f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
