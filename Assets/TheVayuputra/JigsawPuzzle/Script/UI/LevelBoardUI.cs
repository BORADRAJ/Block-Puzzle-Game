using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;

namespace JigsawPuzzleGame
{
    public class LevelBoardUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform pieceParent;
        [SerializeField] private LevelPieceUI piecePrefab;

        [Header("Animation")]
        [SerializeField] private float startOffsetY = 2000f;
        [SerializeField] private float pieceAnimDuration = 0.3f;
        [SerializeField] private float pieceAnimDelay = 0.05f;

        private readonly List<LevelPieceUI> pieceSlots = new List<LevelPieceUI>();

        private LevelCollection activeCollection;
        private int activeCollectionStartLevel;
        private int maxPieces;
        private int currentLevel = -1;
        private Vector2 cellSize;

        private void Start()
        {
            UpdateLevelBoard(GameData.CurrentLevel);    
        }

        public void UpdateLevelBoard(int level, float delay = 0f)   
        {
            StopAllCoroutines();
            StartCoroutine(UpdateLevelBoardRoutine(level, delay));
        }
        IEnumerator UpdateLevelBoardRoutine(int level, float delay)
        {
            currentLevel = level;
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            int collectionStartLevel;

            LevelCollection targetCollection =
                LevelManager.Instance.GetCollectionByLevel(level, out collectionStartLevel);

            if (targetCollection == null)
                yield break;

            bool needRebuild =
                activeCollection == null ||
                targetCollection != activeCollection ||
                pieceSlots.Count == 0;

            if (needRebuild)
            {
                // If board already exists → play completion animation first
                if (pieceSlots.Count > 0)
                {
                    yield return StartCoroutine(PlayBoardCompleteAndExit());
                }

                Build(targetCollection, collectionStartLevel);
            }
            else
            {
                UpdateRevealState(level);
            }
        }
        IEnumerator PlayBoardCompleteAndExit()
        {
            // ensure all cards revealed
            UpdateRevealState(currentLevel);
            SoundManager.Instance.PlayCollectionCompleteSound();
            // play card complete animation one-by-one
            for (int i = 0; i < pieceSlots.Count; i++)
            {
                pieceSlots[i].PlayCompleteAnimation();
                yield return new WaitForSeconds(0.05f);
            }

            // hold after card animation
            yield return new WaitForSeconds(1f);

            // parent scale animation
            Sequence parentScaleSeq = DOTween.Sequence();

            parentScaleSeq.Append(pieceParent.DOScale(1.1f, 0.25f).SetEase(Ease.OutBack));
            parentScaleSeq.Append(pieceParent.DOScale(1f, 0.25f).SetEase(Ease.InOutSine));

            yield return parentScaleSeq.WaitForCompletion();

            // wait before exit animation
            yield return new WaitForSeconds(1f);

            // move cards down
            Sequence exitSeq = DOTween.Sequence();

            for (int i = 0; i < pieceSlots.Count; i++)
            {
                RectTransform rect = pieceSlots[i].GetComponent<RectTransform>();

                exitSeq.Join(
                    rect.DOAnchorPosY(-2000f, 0.5f)
                        .SetEase(Ease.InBack)
                );
            }

            yield return exitSeq.WaitForCompletion();
        }
        void Build(LevelCollection collection, int collectionStartLevel)
        {
            activeCollection = collection;
            activeCollectionStartLevel = collectionStartLevel;

            maxPieces = GetMaxPieceCount(activeCollection);

            Texture texture = activeCollection.collectionImage.texture;

            List<Rect> uvRects = BuildUVRects(maxPieces);

            CalculateCellSize();

            RecreateSlots(maxPieces, texture, uvRects, collectionStartLevel);

            ShowStartAnimation();
        }

        void CalculateCellSize()
        {
            int gridX = Mathf.Max(1, activeCollection.gridSizeX);
            int gridY = Mathf.Max(1, activeCollection.gridSizeY);

            Rect rect = pieceParent.rect;

            cellSize = new Vector2(
                rect.width / gridX,
                rect.height / gridY
            );
        }

        Vector2 GetGridPosition(int index)
        {
            int gridX = activeCollection.gridSizeX;
            int gridY = activeCollection.gridSizeY;

            int row = index / gridX;
            int col = index % gridX;

            float gridWidth = gridX * cellSize.x;
            float gridHeight = gridY * cellSize.y;

            float startX = -gridWidth * 0.5f + cellSize.x * 0.5f;
            float startY = gridHeight * 0.5f - cellSize.y * 0.5f;

            float x = startX + col * cellSize.x;
            float y = startY - row * cellSize.y;

            return new Vector2(x, y);
        }

        void ShowStartAnimation()
        {
            Sequence seq = DOTween.Sequence();

            for (int i = 0; i < pieceSlots.Count; i++)
            {
                LevelPieceUI piece = pieceSlots[i];
                RectTransform rect = piece.GetComponent<RectTransform>();

                Vector2 target = piece.TargetPosition;

                seq.Join(
                    rect.DOAnchorPos(target, pieceAnimDuration)
                        .SetDelay(pieceAnimDelay)
                        .SetEase(Ease.OutBack)
                );
            }

            for (int i = 0; i < pieceSlots.Count; i++)
            {
                int levelNo = activeCollectionStartLevel + i;

                if (levelNo < currentLevel)
                {
                    LevelPieceUI piece = pieceSlots[i];

                    seq.AppendCallback(() =>
                    {
                        piece.SetRevealed(true, true);
                    });

                    seq.AppendInterval(0.08f);
                }
            }
        }

        void UpdateRevealState(int currentLevel)
        {
            for (int i = 0; i < pieceSlots.Count; i++)
            {
                int levelNo = activeCollectionStartLevel + i;

                bool revealed = levelNo < currentLevel;

                pieceSlots[i].SetRevealed(revealed);
            }
        }

        private int GetMaxPieceCount(LevelCollection collection)
        {
            int levelCount = collection.levels != null ? collection.levels.Count : 0;

            int configuredGridCount =
                Mathf.Max(1, collection.gridSizeX) *
                Mathf.Max(1, collection.gridSizeY);

            if (levelCount <= 0)
                return configuredGridCount;

            return Mathf.Min(levelCount, configuredGridCount);
        }

        private List<Rect> BuildUVRects(int count)
        {
            List<Rect> result = new List<Rect>(count);

            int gridX = Mathf.Max(1, activeCollection.gridSizeX);
            int gridY = Mathf.Max(1, activeCollection.gridSizeY);

            float tileWidth = 1f / gridX;
            float tileHeight = 1f / gridY;

            for (int row = 0; row < gridY; row++)
            {
                for (int col = 0; col < gridX; col++)
                {
                    if (result.Count >= count)
                        return result;

                    float u = col * tileWidth;
                    float v = (gridY - 1 - row) * tileHeight;

                    result.Add(new Rect(u, v, tileWidth, tileHeight));
                }
            }

            return result;
        }

        private void RecreateSlots(int count, Texture texture, List<Rect> uvRects, int collectionStartLevel)
        {
            for (int i = pieceParent.childCount - 1; i >= 0; i--)
                Destroy(pieceParent.GetChild(i).gameObject);

            pieceSlots.Clear();

            for (int i = 0; i < count; i++)
            {
                LevelPieceUI slot = Instantiate(piecePrefab, pieceParent);

                Rect uv = (i < uvRects.Count) ? uvRects[i] : new Rect(0, 0, 1, 1);

                int levelNo = collectionStartLevel + i;

                bool revealed = levelNo < GameData.CurrentLevel;

                slot.Setup(levelNo, texture, uv);

                RectTransform rect = slot.GetComponent<RectTransform>();

                Vector2 target = GetGridPosition(i);

                slot.TargetPosition = target;

                rect.sizeDelta = cellSize;

                rect.anchoredPosition = new Vector2(target.x, startOffsetY);

                pieceSlots.Add(slot);
            }
        }
    }
}
