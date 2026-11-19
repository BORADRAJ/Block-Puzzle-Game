// Ensures pressing Play from any open Unity scene exercises the real app entry flow.
// This file is editor-only because it lives in an Editor folder.
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class StartupScenePlayMode
{
    private const string StartScenePath = "Assets/TheVayuputra/JigsawPuzzle/Scene/StartScene.unity";

    static StartupScenePlayMode()
    {
        EditorApplication.delayCall += ConfigurePlayModeStartScene;
    }

    private static void ConfigurePlayModeStartScene()
    {
        SceneAsset startScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartScenePath);
        if (startScene != null)
            EditorSceneManager.playModeStartScene = startScene;
    }
}
