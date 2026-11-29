#if UNITY_EDITOR
using System.IO;
using JigsawPuzzleGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class GameplayReferenceSkinBuilder
{
    private const string PrefabPath =
        "Assets/TheVayuputra/JigsawPuzzle/Prefab/GamePlay/Canvas-UIManger.prefab";
    private const string ReferencePath =
        "Assets/Art/GameplaySkinSources/play-area-reference.png";
    private const string OverlayPath =
        "Assets/Art/GameplaySkinSources/play-area-overlay.png";
    private const string SpriteSheetPath =
        "Assets/Art/GameplaySkinSources/play-area-sprites.png";
    private const string FinalReferencePath =
        "Assets/Art/GameplaySkinSources/fantasy-castle-play-area.png";
    private const string BoardPanelPath =
        "Assets/Art/GameplaySkinSources/glossy-orange-peach-board-panel.png";
    private const string HeaderComponentsPath =
        "Assets/Art/GameplaySkinSources/glossy-cartoon-header-components.png";
    private const string GameplayScenePath =
        "Assets/TheVayuputra/JigsawPuzzle/Scene/Gameplay.unity";

    static GameplayReferenceSkinBuilder()
    {
        EditorApplication.delayCall += ApplyWhenReady;
    }

    [MenuItem("Tools/Jigsaw/Apply Reference Gameplay Skin")]
    private static void ApplyFromMenu()
    {
        Apply(force: true);
    }

    private static void ApplyWhenReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        Apply(force: false);
    }

    private static void Apply(bool force)
    {
        if (!File.Exists(ReferencePath) || !File.Exists(SpriteSheetPath) ||
            !File.Exists(FinalReferencePath) || !File.Exists(BoardPanelPath) ||
            !File.Exists(HeaderComponentsPath))
            return;

        if (force || !File.Exists(OverlayPath))
            GenerateTransparentOverlay();

        ConfigureTexture(OverlayPath);
        ConfigureTexture(SpriteSheetPath);
        ConfigureTexture(FinalReferencePath);
        ConfigureTexture(BoardPanelPath);
        ConfigureTexture(HeaderComponentsPath);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            CanvasUIManager manager = root.GetComponent<CanvasUIManager>();
            if (manager == null)
            {
                Debug.LogError("[GameplayReferenceSkinBuilder] CanvasUIManager was not found.");
                return;
            }

            GameplayReferenceSkin existing = manager.GetComponent<GameplayReferenceSkin>();
            if (existing == null)
                manager.gameObject.AddComponent<GameplayReferenceSkin>();
            else if (!force)
                return;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            ApplyToGameplayScene();
            Debug.Log("[GameplayReferenceSkinBuilder] Applied the supplied glossy play-area design.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ApplyToGameplayScene()
    {
        Scene scene = SceneManager.GetSceneByPath(GameplayScenePath);
        bool openedForBuild = !scene.IsValid() || !scene.isLoaded;
        if (openedForBuild)
            scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);

        CanvasUIManager sceneManager = null;
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            sceneManager = rootObject.GetComponentInChildren<CanvasUIManager>(true);
            if (sceneManager != null)
                break;
        }

        if (sceneManager == null)
        {
            Debug.LogError("[GameplayReferenceSkinBuilder] Gameplay scene CanvasUIManager was not found.");
        }
        else
        {
            if (sceneManager.GetComponent<GameplayReferenceSkin>() == null)
                sceneManager.gameObject.AddComponent<GameplayReferenceSkin>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (openedForBuild)
            EditorSceneManager.CloseScene(scene, true);
    }

    private static void GenerateTransparentOverlay()
    {
        byte[] bytes = File.ReadAllBytes(ReferencePath);
        Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!source.LoadImage(bytes))
        {
            Object.DestroyImmediate(source);
            Debug.LogError("[GameplayReferenceSkinBuilder] Could not read the play-area reference.");
            return;
        }

        Color32[] pixels = source.GetPixels32();
        ClearTopLeftRectangle(pixels, source.width, source.height, 0, 0, 941, 148);
        ClearTopLeftRectangle(pixels, source.width, source.height, 79, 258, 784, 1015);

        Texture2D output = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        output.SetPixels32(pixels);
        output.Apply(false, false);
        File.WriteAllBytes(OverlayPath, output.EncodeToPNG());
        Object.DestroyImmediate(output);
        Object.DestroyImmediate(source);
        AssetDatabase.ImportAsset(OverlayPath, ImportAssetOptions.ForceUpdate);
    }

    private static void ClearTopLeftRectangle(
        Color32[] pixels,
        int textureWidth,
        int textureHeight,
        int x,
        int y,
        int width,
        int height)
    {
        int minX = Mathf.Clamp(x, 0, textureWidth);
        int maxX = Mathf.Clamp(x + width, 0, textureWidth);
        int minY = Mathf.Clamp(textureHeight - y - height, 0, textureHeight);
        int maxY = Mathf.Clamp(textureHeight - y, 0, textureHeight);

        for (int pixelY = minY; pixelY < maxY; pixelY++)
        {
            int row = pixelY * textureWidth;
            for (int pixelX = minX; pixelX < maxX; pixelX++)
                pixels[row + pixelX].a = 0;
        }
    }

    private static void ConfigureTexture(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.isReadable = assetPath == BoardPanelPath;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = assetPath == HeaderComponentsPath ? 4096 : 2048;
        importer.SaveAndReimport();
    }
}
#endif
