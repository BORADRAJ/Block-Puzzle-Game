using System.Collections.Generic;
using UnityEngine;

namespace JigsawPuzzleGame
{
    [CreateAssetMenu(fileName = "LevelCollection", menuName = "Jigsaw Puzzle/Level Collection")]
    public class LevelCollection : ScriptableObject
    {
        [Tooltip("Shown in Category and Level Select. Leave empty to use Collection {number}.")]
        public string displayName;

        [Tooltip("Category thumbnail. Assign new art here without changing code.")]
        public Sprite collectionImage;

        public string GetDisplayName(int collectionNumber)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
                return displayName.Trim();
            return $"Collection {collectionNumber}";
        }

        [Range(2, 10)]
        public int gridSizeX = 3;

        [Range(2, 10)]
        public int gridSizeY = 3;

        public List<Level> levels = new List<Level>();
    }
}