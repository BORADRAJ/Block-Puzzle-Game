using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    public class CollectionBoardUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform pieceParent;
        [SerializeField] private CollectionPieceUI piecePrefab;

        private readonly List<CollectionPieceUI> pieceSlots = new List<CollectionPieceUI>();

        private GridLayoutGroup grid;
        private Vector2 designCell;

        /// <summary>Cards keep their design size, and shrink (same shape) when two columns do not fit a narrow screen.</summary>
        private void LateUpdate()
        {
            if (pieceParent == null)
                return;
            if (grid == null)
            {
                grid = pieceParent.GetComponent<GridLayoutGroup>();
                if (grid == null)
                    return;
                designCell = grid.cellSize;
            }
            RectTransform view = pieceParent.parent as RectTransform;
            if (view == null || view.rect.width < 10f || grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount)
                return;
            int columns = Mathf.Max(1, grid.constraintCount);
            float room = view.rect.width - grid.padding.horizontal - grid.spacing.x * (columns - 1);
            float width = Mathf.Min(designCell.x, Mathf.Floor(room / columns));
            if (Mathf.Abs(width - grid.cellSize.x) > 0.5f)
                grid.cellSize = designCell * (width / designCell.x);
        }

        void Start()
        {
            SpawnCollectionPieces();
            UpdateCollection(GameData.CurrentLevel);
        }

        public void SpawnCollectionPieces()
        {
            List<LevelCollection> collections = GetCollections();
            if (collections == null || pieceParent == null || piecePrefab == null)
                return;

            for (int i = pieceParent.childCount - 1; i >= 0; i--)
                Destroy(pieceParent.GetChild(i).gameObject);

            pieceSlots.Clear();

            for (int i = 0; i < collections.Count; i++)
            {
                LevelCollection collection = collections[i];
                if (collection == null)
                    continue;

                CollectionPieceUI slot = Instantiate(piecePrefab, pieceParent);
                Texture texture = collection.collectionImage != null ? collection.collectionImage.texture : null;
                slot.Setup(i + 1, texture);
                pieceSlots.Add(slot);
            }
        }

        public void UpdateCollection(int currentLevel)
        {
            List<LevelCollection> collections = GetCollections();
            if (collections == null)
                return;

            if (pieceSlots.Count == 0)
                SpawnCollectionPieces();

            int collectionStartLevel = 1;
            int slotIndex = 0;

            for (int i = 0; i < collections.Count; i++)
            {
                LevelCollection collection = collections[i];
                if (collection == null)
                    continue;

                int levelCount = collection.levels != null ? collection.levels.Count : 0;
                int collectionEndLevel = collectionStartLevel + Mathf.Max(levelCount, 1) - 1;

                CollectionPieceUI.CollectionState state;
                if (currentLevel > collectionEndLevel)
                    state = CollectionPieceUI.CollectionState.Completed;
                else if (currentLevel >= collectionStartLevel && currentLevel <= collectionEndLevel)
                    state = CollectionPieceUI.CollectionState.Running;
                else
                    state = CollectionPieceUI.CollectionState.Locked;

                if (slotIndex < pieceSlots.Count && pieceSlots[slotIndex] != null)
                    pieceSlots[slotIndex].SetState(state);

                slotIndex++;
                collectionStartLevel += Mathf.Max(levelCount, 1);
            }
        }

        private static List<LevelCollection> GetCollections()
        {
            if (LevelManager.Instance == null)
                return null;

            return LevelManager.Instance.levelCollections;
        }
    }
}