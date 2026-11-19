using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;

namespace JigsawPuzzleGame
{
    public class CollectionBoardUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform pieceParent;
        [SerializeField] private CollectionPieceUI piecePrefab;

        private readonly List<CollectionPieceUI> pieceSlots = new List<CollectionPieceUI>();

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