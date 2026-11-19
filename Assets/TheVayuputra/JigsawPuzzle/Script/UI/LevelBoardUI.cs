using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
using TMPro;

namespace JigsawPuzzleGame
{
    public class LevelBoardUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform pieceParent;
        [SerializeField] private LevelPieceUI piecePrefab;
        [Tooltip("Optional. Shows the name of the collection currently on the board.")]
        [SerializeField] private TMP_Text titleLabel;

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
            UpdateTitle();

            Texture texture = activeCollection.collectionImage.texture;

            List<Rect> uvRects = BuildUVRects(maxPieces);

            CalculateCellSize();

            RecreateSlots(maxPieces, texture, uvRects, collectionStartLevel);
        }

        static TMPro.TMP_FontAsset UiKitFont() => JigsawPuzzleGame.AppUI.UiKit.Font;

        // Uses the collection's own display name when it has one, otherwise "Chapter N".
        void UpdateTitle()
        {
            if (titleLabel == null || activeCollection == null)
                return;

            if (UiKitFont() != null)
                titleLabel.font = UiKitFont();
            titleLabel.fontStyle = TMPro.FontStyles.Bold;
            titleLabel.outlineWidth = 0.22f;
            titleLabel.outlineColor = new Color32(16, 80, 160, 255);
            titleLabel.fontMaterial.SetFloat(TMPro.ShaderUtilities.ID_FaceDilate, 0.14f);
            titleLabel.color = Color.white;

            if (!string.IsNullOrWhiteSpace(activeCollection.displayName))
            {
                titleLabel.text = activeCollection.displayName.Trim();
                return;
            }

            int index = LevelManager.Instance != null && LevelManager.Instance.levelCollections != null
                ? LevelManager.Instance.levelCollections.IndexOf(activeCollection)
                : -1;
            titleLabel.text = "Chapter " + (index >= 0 ? index + 1 : 1);
        }

        // Anchors a tile to its grid cell as a fraction of the board, so the grid
        // follows the board on every screen size instead of keeping the pixel
        // size it had when it was built.
        void FitToGridCell(RectTransform rect, int index)
        {
            int gridX = Mathf.Max(1, activeCollection.gridSizeX);
            int gridY = Mathf.Max(1, activeCollection.gridSizeY);

            int row = index / gridX;
            int col = index % gridX;

            rect.anchorMin = new Vector2((float)col / gridX, 1f - (float)(row + 1) / gridY);
            rect.anchorMax = new Vector2((float)(col + 1) / gridX, 1f - (float)row / gridY);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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

        void UpdateRevealState(int currentLevel)
        {
            for (int i = 0; i < pieceSlots.Count; i++)
            {
                int levelNo = activeCollectionStartLevel + i;

                bool revealed = levelNo < currentLevel;

                pieceSlots[i].SetRevealed(revealed);
                pieceSlots[i].SetStateVisual(currentLevel);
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
                int justCompletedLevel = LevelManager.Instance != null
                    ? LevelManager.Instance.LastCompletedPlayLevel
                    : 0;
                bool flipJustWonPiece = revealed
                    && levelNo == justCompletedLevel
                    && levelNo == GameData.CurrentLevel - 1;

                slot.Setup(levelNo, texture, uv);
                slot.SetRevealed(revealed && !flipJustWonPiece, false);
                if (flipJustWonPiece)
                    slot.SetRevealed(true, true);

                RectTransform rect = slot.GetComponent<RectTransform>();

                FitToGridCell(rect, i);

                pieceSlots.Add(slot);
            }
        }
    }
}
