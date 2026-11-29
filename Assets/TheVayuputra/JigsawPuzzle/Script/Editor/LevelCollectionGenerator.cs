using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace JigsawPuzzleGame.Editor
{
    public class LevelCollectionGenerator : MonoBehaviour
    {
        private const int EasyStartLevels = 3;
        private const float HardChanceAfterStart = 0.4f; // 40% hard, 60% medium after easy start

        [MenuItem("Tools/Jigsaw/Create Levels From Folder")]
        static void CreateLevels()
        {
            LevelCollection collection = Selection.activeObject as LevelCollection;

            if (collection == null)
            {
                Debug.LogError("Select a LevelCollection first!");
                return;
            }
            // Get folder where the collection asset exists
            string collectionPath = AssetDatabase.GetAssetPath(collection);
            string defaultFolder = System.IO.Path.GetDirectoryName(collectionPath);
            string folder = EditorUtility.OpenFolderPanel("Select Image Folder", defaultFolder, "");

            if (string.IsNullOrEmpty(folder))
                return;

            folder = "Assets" + folder.Replace(Application.dataPath, "");

            string[] files = Directory.GetFiles(folder, "*.jpg")
                .OrderBy(file =>
                {
                    return GetTrailingNumberOrMax(file);
                })
                .ThenBy(file => Path.GetFileNameWithoutExtension(file))
                .ToArray();

            // Pictures already shipped as files are no longer in this folder: keep the collection's levels.
            if (files.Count(f => !Path.GetFileName(f).ToLower().Contains("collection")) == 0 && collection.levels.Count > 0)
            {
                Debug.LogWarning("[LevelCollectionGenerator] " + folder + " has no level pictures; its levels were kept.");
                return;
            }
            collection.levels.Clear();

            int levelIndex = 0;
            int maxGridX = 0;
            int maxGridY = 0;
            foreach (string file in files)
            {
                string assetPath = file.Replace("\\", "/");
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

                if (sprite == null)
                    continue;

                if (sprite.name.ToLower().Contains("collection"))
                {
                    collection.collectionImage = sprite;
                    continue;
                }

                Level level = ScriptableObject.CreateInstance<Level>();

                level.levelImage = sprite;

                AssignDifficultyAndGrid(level, levelIndex);
                maxGridX = Mathf.Max(maxGridX, level.gridSizeX);
                maxGridY = Mathf.Max(maxGridY, level.gridSizeY);
                string fileName = Path.GetFileNameWithoutExtension(file);
                int levelNumber = int.TryParse(fileName, out int parsedLevelNumber) && parsedLevelNumber > 0
                    ? parsedLevelNumber
                    : levelIndex + 1;
                string levelPath = folder + "/Level_" + levelNumber + ".asset";

                AssetDatabase.CreateAsset(level, levelPath);

                collection.levels.Add(level);

                levelIndex++;
            }
            // After creating levels
            collection.gridSizeX = maxGridX;
            collection.gridSizeY = maxGridY;

            EditorUtility.SetDirty(collection);
            AssetDatabase.SaveAssets();

            Debug.Log("Levels Created: " + levelIndex);
        }

        private static void AssignDifficultyAndGrid(Level level, int levelIndex)
        {
            if (levelIndex < EasyStartLevels)
            {
                ApplyEasyPreset(level);
                return;
            }

            bool useHard = Random.value < HardChanceAfterStart;
            if (useHard)
            {
                ApplyHardPreset(level);
            }
            else
            {
                ApplyMediumPreset(level);
            }
        }

        private static int GetTrailingNumberOrMax(string filePath)
        {
            string name = Path.GetFileNameWithoutExtension(filePath);
            string trailingDigits = new string(name
                .Reverse()
                .TakeWhile(char.IsDigit)
                .Reverse()
                .ToArray());

            return int.TryParse(trailingDigits, out int number) ? number : int.MaxValue;
        }

        private static void ApplyEasyPreset(Level level)
        {
            level.difficulty = LevelDifficulty.Easy;
            if (Random.value < 0.5f)
            {
                level.gridSizeX = 3;
                level.gridSizeY = 3;
            }
            else
            {
                level.gridSizeX = 3;
                level.gridSizeY = 4;
            }
        }

        private static void ApplyMediumPreset(Level level)
        {
            level.difficulty = LevelDifficulty.Medium;
            if (Random.value < 0.5f)
            {
                level.gridSizeX = 4;
                level.gridSizeY = 4;
            }
            else
            {
                level.gridSizeX = 4;
                level.gridSizeY = 5;
            }
        }

        private static void ApplyHardPreset(Level level)
        {
            level.difficulty = LevelDifficulty.Hard;
            level.gridSizeX = 5;
            level.gridSizeY = 5;
        }
    }
}
