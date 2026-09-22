using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    public static class CategorySession
    {
        public static int CollectionIndex { get; private set; } = -1;
        public static int CollectionStartLevel { get; private set; } = 1;
        public static LevelCollection Collection { get; private set; }

        public static void OpenCollection(int index, int startLevel, LevelCollection collection)
        {
            CollectionIndex = index;
            CollectionStartLevel = startLevel;
            Collection = collection;
        }
    }

    public static class LevelProgress
    {
        public static bool IsUnlocked(int levelNo)
        {
            return levelNo > 0 && levelNo <= GameData.CurrentLevel;
        }

        public static bool IsCompleted(int levelNo)
        {
            return levelNo > 0 && levelNo < GameData.CurrentLevel;
        }

        public static bool IsCurrent(int levelNo)
        {
            return levelNo == GameData.CurrentLevel;
        }
    }
}
