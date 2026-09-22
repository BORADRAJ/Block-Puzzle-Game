using UnityEditor;
using UnityEngine;

namespace JigsawPuzzleGame.Editor
{
    public static class LevelDifficultyBatchUpdater
    {
        private const string LevelsRootPath = "Assets/TheVayuputra/JigsawPuzzle/Levels";
        private const int EasyStartLevels = 3;
        private const float HardChanceAfterStart = 0.4f;

        [MenuItem("Tools/Jigsaw/Update Level Difficulty (All Collections)")]
        private static void UpdateAllCollections()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelCollection", new[] { LevelsRootPath });
            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning("No LevelCollection assets found under: " + LevelsRootPath);
                return;
            }

            int updatedCollections = 0;
            int updatedLevels = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                LevelCollection collection = AssetDatabase.LoadAssetAtPath<LevelCollection>(path);
                if (collection == null || collection.levels == null || collection.levels.Count == 0)
                {
                    continue;
                }

                int maxGridX = 0;
                int maxGridY = 0;
                bool collectionChanged = false;

                for (int levelIndex = 0; levelIndex < collection.levels.Count; levelIndex++)
                {
                    Level level = collection.levels[levelIndex];
                    if (level == null)
                    {
                        continue;
                    }

                    LevelDifficulty targetDifficulty;
                    int targetGridX;
                    int targetGridY;
                    AssignDifficultyAndGrid(level, levelIndex);
                    targetDifficulty = level.difficulty;
                    targetGridX = level.gridSizeX;
                    targetGridY = level.gridSizeY;

                    if (level.difficulty != targetDifficulty ||
                        level.gridSizeX != targetGridX ||
                        level.gridSizeY != targetGridY)
                    {
                        level.difficulty = targetDifficulty;
                        level.gridSizeX = targetGridX;
                        level.gridSizeY = targetGridY;
                        EditorUtility.SetDirty(level);
                        updatedLevels++;
                        collectionChanged = true;
                    }

                    maxGridX = Mathf.Max(maxGridX, level.gridSizeX);
                    maxGridY = Mathf.Max(maxGridY, level.gridSizeY);
                }

                if (collection.gridSizeX != maxGridX || collection.gridSizeY != maxGridY)
                {
                    collection.gridSizeX = maxGridX;
                    collection.gridSizeY = maxGridY;
                    collectionChanged = true;
                }

                if (collectionChanged)
                {
                    EditorUtility.SetDirty(collection);
                    updatedCollections++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Updated difficulty for {updatedLevels} levels across {updatedCollections} collections.");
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
            level.gridSizeX = 4;
            level.gridSizeY = 4;
        }

        private static void ApplyHardPreset(Level level)
        {
            level.difficulty = LevelDifficulty.Hard;
            if (Random.value < 0.5f)
            {
                level.gridSizeX = 4;
                level.gridSizeY = 5;
            }
            else
            {
                level.gridSizeX = 5;
                level.gridSizeY = 5;
            }
        }

    }
}
