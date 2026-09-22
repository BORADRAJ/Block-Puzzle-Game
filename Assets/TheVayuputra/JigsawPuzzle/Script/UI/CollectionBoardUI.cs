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
            List<LevelCollection> collections = LevelManager.Instance.levelCollections;

            pieceParent.DetachChildren();
            pieceSlots.Clear();

            for (int i = 0; i < collections.Count; i++)
            {
                LevelCollection collection = collections[i];

                CollectionPieceUI slot = Instantiate(piecePrefab, pieceParent);

                slot.Setup(i + 1, collection.collectionImage.texture);

                pieceSlots.Add(slot);
            }
        }

        public void UpdateCollection(int currentLevel)
        {
            List<LevelCollection> collections = LevelManager.Instance.levelCollections;

            int collectionStartLevel = 1;

            for (int i = 0; i < collections.Count; i++)
            {
                LevelCollection collection = collections[i];

                int levelCount = collection.levels != null ? collection.levels.Count : 0;

                int collectionEndLevel = collectionStartLevel + levelCount - 1;

                CollectionPieceUI.CollectionState state;

                if (currentLevel > collectionEndLevel)
                {
                    state = CollectionPieceUI.CollectionState.Completed;
                }
                else if (currentLevel >= collectionStartLevel && currentLevel <= collectionEndLevel)
                {
                    state = CollectionPieceUI.CollectionState.Running;
                }
                else
                {
                    state = CollectionPieceUI.CollectionState.Locked;
                }

                pieceSlots[i].SetState(state);

                collectionStartLevel += levelCount;
            }
        }
    }
}