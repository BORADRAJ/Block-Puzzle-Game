using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JigsawPuzzleGame.EditorTools
{
    [InitializeOnLoad]
    internal static class Baloo2FontInstaller
    {
        private const string SourceFontPath =
            "Assets/TheVayuputra/JigsawPuzzle/Fonts/Baloo2/Baloo2-Regular.ttf";
        private const string FontAssetPath =
            "Assets/TheVayuputra/JigsawPuzzle/Fonts/Baloo2/Baloo2-Regular SDF.asset";
        private const string GameRoot = "Assets/TheVayuputra/JigsawPuzzle";

        static Baloo2FontInstaller()
        {
            EditorApplication.delayCall += InstallOnce;
        }

        [MenuItem("Tools/Jigsaw/Apply Baloo 2 To All Game Text")]
        private static void ApplyFromMenu()
        {
            InstallAndApply(true);
        }

        private static void InstallOnce()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) == null)
                InstallAndApply(false);
        }

        private static void InstallAndApply(bool forceApply)
        {
            AssetDatabase.ImportAsset(SourceFontPath, ImportAssetOptions.ForceSynchronousImport);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                Debug.LogError($"[Baloo2] Could not import {SourceFontPath}.");
                return;
            }

            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fontAsset == null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
                fontAsset.name = "Baloo2-Regular SDF";
                fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                fontAsset.isMultiAtlasTexturesEnabled = true;
                AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

                if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

                Texture2D[] atlases = fontAsset.atlasTextures;
                if (atlases != null)
                {
                    for (int i = 0; i < atlases.Length; i++)
                    {
                        if (atlases[i] != null && !AssetDatabase.Contains(atlases[i]))
                            AssetDatabase.AddObjectToAsset(atlases[i], fontAsset);
                    }
                }

                EditorUtility.SetDirty(fontAsset);
                AssetDatabase.SaveAssets();
            }
            else if (!forceApply)
            {
                return;
            }

            int changedTextCount = ApplyToPrefabs(fontAsset) + ApplyToScenes(fontAsset);
            ApplyAsTextMeshProDefault(fontAsset);
            ApplyToThemes(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Baloo2] Applied Baloo 2 to {changedTextCount} game text components and set it as the TMP default.");
        }

        private static int ApplyToPrefabs(TMP_FontAsset fontAsset)
        {
            int changed = 0;
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { GameRoot });
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int prefabChanges = ApplyToHierarchy(root, fontAsset);
                    if (prefabChanges > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        changed += prefabChanges;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return changed;
        }

        private static int ApplyToScenes(TMP_FontAsset fontAsset)
        {
            int changed = 0;
            var initiallyLoaded = new HashSet<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                initiallyLoaded.Add(SceneManager.GetSceneAt(i).path);

            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { GameRoot });
            for (int i = 0; i < sceneGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
                bool wasLoaded = initiallyLoaded.Contains(path);
                Scene scene = wasLoaded
                    ? SceneManager.GetSceneByPath(path)
                    : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                int sceneChanges = 0;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
                    sceneChanges += ApplyToHierarchy(roots[rootIndex], fontAsset);

                if (sceneChanges > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    changed += sceneChanges;
                }

                if (!wasLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }

            return changed;
        }

        private static int ApplyToHierarchy(GameObject root, TMP_FontAsset fontAsset)
        {
            int changed = 0;
            TMP_Text[] labels = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                TMP_Text label = labels[i];
                if (label.font == fontAsset)
                    continue;

                label.font = fontAsset;
                label.fontSharedMaterial = fontAsset.material;
                EditorUtility.SetDirty(label);
                changed++;
            }

            return changed;
        }

        private static void ApplyAsTextMeshProDefault(TMP_FontAsset fontAsset)
        {
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(
                "Assets/TextMesh Pro/Resources/TMP Settings.asset");
            if (settings == null)
                return;

            SerializedObject serializedSettings = new SerializedObject(settings);
            SerializedProperty defaultFont = serializedSettings.FindProperty("m_defaultFontAsset");
            defaultFont.objectReferenceValue = fontAsset;
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static void ApplyToThemes(TMP_FontAsset fontAsset)
        {
            string[] themeGuids = AssetDatabase.FindAssets("t:UITheme", new[] { GameRoot });
            for (int i = 0; i < themeGuids.Length; i++)
            {
                UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(
                    AssetDatabase.GUIDToAssetPath(themeGuids[i]));
                if (theme == null || theme.titleFont == fontAsset)
                    continue;

                theme.titleFont = fontAsset;
                EditorUtility.SetDirty(theme);
            }
        }
    }
}
