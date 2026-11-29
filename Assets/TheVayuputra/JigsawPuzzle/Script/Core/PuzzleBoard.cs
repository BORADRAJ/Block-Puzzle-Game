using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace JigsawPuzzleGame
{
    public class PuzzleBoard : MonoBehaviour
    {

        public bool enableInput { get; private set; } = false;

        /// <summary>Raised when a move joins at least one new pair of pieces.</summary>
        public event System.Action PiecesMatched;

        /// <summary>True while the player holds a piece (or group) between pick-up and drop.</summary>
        public bool IsDraggingPiece => dragRootPiece != null;
        [Header("Setup")]
        [SerializeField] private GameObject piecePrefab;
        [SerializeField] private Transform pieceParent;
        [SerializeField] private Material pieceBorderMaterial;
        [SerializeField] private ParticleSystem pieceMatchEffectPrefab;


        [Header("Tween")]
        [SerializeField] private float pickUpScaleMultiplier = 1.05f;
        [SerializeField] private float pickUpDuration = 0.10f;
        [SerializeField] private float dropScaleDuration = 0.10f;
        [SerializeField] private float snapDuration = 0.2f;
        [SerializeField] private float returnDuration = 0.16f;
        [SerializeField] private float mergeScaleMultiplier = 1.02f;
        [SerializeField] private float mergeScaleDuration = 0.2f;
        private readonly Dictionary<Vector2Int, Vector3> cellToWorld = new Dictionary<Vector2Int, Vector3>();
        private readonly Dictionary<Vector2Int, PuzzlePiece> occupancy = new Dictionary<Vector2Int, PuzzlePiece>();
        private readonly List<PuzzlePiece> pieces = new List<PuzzlePiece>();
        private readonly Dictionary<PuzzlePiece, HashSet<PuzzlePiece>> lockedAdjacency =
            new Dictionary<PuzzlePiece, HashSet<PuzzlePiece>>();

        private readonly List<PuzzlePiece> activeDragGroup = new List<PuzzlePiece>();
        private readonly Dictionary<PuzzlePiece, Vector2Int> dragStartCells = new Dictionary<PuzzlePiece, Vector2Int>();
        private readonly Dictionary<PuzzlePiece, Vector3> dragStartWorld = new Dictionary<PuzzlePiece, Vector3>();

        private PuzzlePiece dragRootPiece;
        private Transform activeGroupRoot;
        private Vector3 activeGroupRootStartPos;
        private float gridStartX;
        private float gridStartY;
        private float cellWidth = 1f;
        private float cellHeight = 1f;
        private bool completionPlayed;

        private int gridSizeX = 1;
        private int gridSizeY = 1;
        public int TotalPieceCount => pieces.Count;
        public int SolvedPieceCount
        {
            get
            {
                int solved = 0;
                for (int i = 0; i < pieces.Count; i++)
                {
                    if (pieces[i].currentIndex == pieces[i].correctIndex)
                        solved++;
                }
                return solved;
            }
        }

        public void SetEnableInput(bool b)
        {
            enableInput = b;
        }

        public void ClearBoard()
        {
            enableInput = false;
            ReleaseActiveGroupRoot();
            ClearExistingPieces();

            cellToWorld.Clear();
            occupancy.Clear();
            pieces.Clear();
            lockedAdjacency.Clear();
            activeDragGroup.Clear();
            dragStartCells.Clear();
            dragStartWorld.Clear();

            dragRootPiece = null;
            activeGroupRoot = null;
            activeGroupRootStartPos = Vector3.zero;
            completionPlayed = false;
        }

        public void GenerateGrid(Level level)
        {
            pieceParent.localScale = Vector3.one;
            pieceParent.localPosition = Vector3.zero;
            gridSizeX = level.gridSizeX;
            gridSizeY = level.gridSizeY;

            if (pieceParent == null)
            {
                pieceParent = transform;
            }

            ClearExistingPieces();

            cellToWorld.Clear();
            occupancy.Clear();
            pieces.Clear();
            completionPlayed = false;

            List<Sprite> tileSprites = BuildTileSprites(level.GetSourceImage());
            int expectedCount = gridSizeY * gridSizeX;
            if (tileSprites.Count != expectedCount)
            {
                Debug.LogError($"Tile count mismatch. Expected: {expectedCount}, Actual: {tileSprites.Count}");
                return;
            }
            cellWidth = tileSprites[0].rect.width / tileSprites[0].pixelsPerUnit;
            cellHeight = tileSprites[0].rect.height / tileSprites[0].pixelsPerUnit;
            gridStartX = -((gridSizeX - 1) * cellWidth) * 0.5f;
            gridStartY = ((gridSizeY - 1) * cellHeight) * 0.5f;

            List<Vector2Int> allCells = new List<Vector2Int>(gridSizeY * gridSizeX);
            for (int row = 0; row < gridSizeY; row++)
            {
                for (int col = 0; col < gridSizeX; col++)
                {
                    Vector2Int gridPos = new Vector2Int(col, row);
                    cellToWorld[gridPos] = GridToWorld(gridPos);
                    allCells.Add(gridPos);
                }
            }

            for (int row = 0; row < gridSizeY; row++)
            {
                for (int col = 0; col < gridSizeX; col++)
                {
                    Vector2Int correctCell = new Vector2Int(col, row);
                    int spriteIndex = row * gridSizeX + col;
                    PuzzlePiece piece = CreatePiece(correctCell, tileSprites[spriteIndex]);
                    pieces.Add(piece);
                }
            }

            Shuffle(allCells);

            for (int i = 0; i < pieces.Count; i++)
            {
                PuzzlePiece piece = pieces[i];
                Vector2Int startCell = allCells[i];
                piece.Init(startCell, piece.correctIndex, this);
                occupancy[startCell] = piece;
                piece.SetWorldPosition(cellToWorld[startCell]);
            }

            RebuildLockedConnections(false);
            UpdatePieceBorders();
            SoundManager.Instance?.PlayLevelStartSound();

        }

        private PuzzlePiece CreatePiece(Vector2Int correctCell, Sprite tileSprite)
        {
            GameObject pieceObj = Instantiate(piecePrefab, pieceParent);
            pieceObj.name = $"Piece_{correctCell.y}_{correctCell.x}";

            PuzzlePiece piece = pieceObj.GetComponent<PuzzlePiece>();
            SpriteRenderer renderer = pieceObj.GetComponentInChildren<SpriteRenderer>();
            renderer.sprite = tileSprite;
            // give it the sliced sprite
            if (pieceBorderMaterial != null)
            {
                renderer.material = new Material(pieceBorderMaterial);
                Sprite sprite = renderer.sprite;
                Rect texRect = sprite.textureRect;
                // ✅ ADD THIS BLOCK RIGHT HERE
                Vector4 rect = new Vector4(
                    texRect.x / sprite.texture.width,
                    texRect.y / sprite.texture.height,
                    (texRect.x + texRect.width) / sprite.texture.width,
                    (texRect.y + texRect.height) / sprite.texture.height
                );
                renderer.material.SetVector("_SpriteRect", rect);
            }
            BoxCollider2D box2D = pieceObj.GetComponent<BoxCollider2D>();

            // Match collider to rendered Visual bounds in root local space.
            Vector3 worldSize = Vector3.Scale(renderer.sprite.bounds.size, renderer.transform.lossyScale);
            Vector3 localSize = pieceObj.transform.InverseTransformVector(worldSize);
            box2D.size = new Vector2(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y));

            Vector3 worldCenter = renderer.transform.TransformPoint(renderer.sprite.bounds.center);
            Vector3 localCenter = pieceObj.transform.InverseTransformPoint(worldCenter);
            box2D.offset = new Vector2(localCenter.x, localCenter.y);

            piece.correctIndex = correctCell;
            return piece;
        }
        private void UpdatePieceBorders()
        {
            foreach (var kv in occupancy)
            {
                Vector2Int cell = kv.Key;
                PuzzlePiece piece = kv.Value;

                SpriteRenderer renderer = piece.GetComponentInChildren<SpriteRenderer>();
                if (renderer == null) continue;

                Material mat = renderer.material;

                bool leftLocked = IsLockedWithNeighbor(piece, Vector2Int.left);
                bool rightLocked = IsLockedWithNeighbor(piece, Vector2Int.right);
                bool topLocked = IsLockedWithNeighbor(piece, Vector2Int.down);
                bool bottomLocked = IsLockedWithNeighbor(piece, Vector2Int.up);

                AnimateBorderValue(mat, "_Left", leftLocked ? 0f : 1f);
                AnimateBorderValue(mat, "_Right", rightLocked ? 0f : 1f);
                AnimateBorderValue(mat, "_Top", topLocked ? 0f : 1f);
                AnimateBorderValue(mat, "_Bottom", bottomLocked ? 0f : 1f);
            }
        }

        private void AnimateBorderValue(Material mat, string propertyName, float target)
        {
            mat.DOFloat(target, propertyName, 0.3f)
                .SetEase(Ease.OutSine);
        }
        private bool IsLockedWithNeighbor(PuzzlePiece piece, Vector2Int direction)
        {
            if (!lockedAdjacency.TryGetValue(piece, out var neighbors))
                return false;

            foreach (var neighbor in neighbors)
            {
                if (neighbor.currentIndex == piece.currentIndex + direction)
                    return true;
            }
            return false;
        }


        private List<Sprite> BuildTileSprites(Sprite source)
        {
            List<Sprite> result = new List<Sprite>(gridSizeY * gridSizeX);
            Rect sourceRect = source.rect;
            float tileWidth = sourceRect.width / gridSizeX;
            float tileHeight = sourceRect.height / gridSizeY;

            // Grid row 0 is top, texture row 0 is bottom.
            for (int row = 0; row < gridSizeY; row++)
            {
                for (int col = 0; col < gridSizeX; col++)
                {
                    float pixelX = sourceRect.x + col * tileWidth;
                    float pixelY = sourceRect.y + (gridSizeY - 1 - row) * tileHeight;
                    Rect tileRect = new Rect(pixelX, pixelY, tileWidth, tileHeight);

                    Sprite tile = Sprite.Create(
                        source.texture,
                        tileRect,
                        new Vector2(0.5f, 0.5f),
                        source.pixelsPerUnit,
                        0,
                        SpriteMeshType.FullRect
                    );

                    // Reduce sampling artifacts by clamping to sprite bounds
                    tile.name = $"Tile_{row}_{col}";
                    result.Add(tile);
                }
            }

            return result;
        }
        public void BeginPieceDrag(PuzzlePiece rootPiece)
        {
            if (rootPiece == null)
            {
                return;
            }

            if (dragRootPiece != null)
            {
                bool hadGroupRoot = activeGroupRoot != null;
                ReleaseActiveGroupRoot();
                ClearActiveDragState(hadGroupRoot);
            }

            dragRootPiece = rootPiece;
            activeDragGroup.Clear();
            dragStartCells.Clear();
            dragStartWorld.Clear();

            List<PuzzlePiece> connectedGroup = GetLockedGroup(rootPiece);
            if (connectedGroup.Count == 0)
            {
                connectedGroup.Add(rootPiece);
            }

            for (int i = 0; i < connectedGroup.Count; i++)
            {
                PuzzlePiece piece = connectedGroup[i];
                DOTween.Kill(piece, false);
                activeDragGroup.Add(piece);
                dragStartCells[piece] = piece.currentIndex;
                dragStartWorld[piece] = piece.transform.position;
                piece.SetDragVisual(true);
            }

            if (activeDragGroup.Count > 1)
            {
                CreateActiveGroupRoot();
                AnimateGroupPickUp();

            }
            else
            {
                dragRootPiece.AnimatePickUp(pickUpScaleMultiplier, pickUpDuration);
            }

            SoundManager.Instance?.PlayPiecePickSound();
        }

        public void DragPieceTo(PuzzlePiece piece, Vector3 rootTargetWorldPos)
        {
            if (piece == null || piece != dragRootPiece || activeDragGroup.Count == 0)
            {
                return;
            }

            Vector3 rootStartPos = dragStartWorld[dragRootPiece];
            Vector3 delta = rootTargetWorldPos - rootStartPos;

            if (activeGroupRoot != null)
            {
                activeGroupRoot.position = activeGroupRootStartPos + delta;
                return;
            }

            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                PuzzlePiece member = activeDragGroup[i];
                member.SetWorldPosition(dragStartWorld[member] + delta);
            }
        }

        public void EndPieceDrag(PuzzlePiece piece, Vector3 rootDropWorldPos)
        {
            if (piece == null || piece != dragRootPiece || activeDragGroup.Count == 0)
            {
                return;
            }

            Vector2Int rootStartCell = dragStartCells[dragRootPiece];
            Vector2Int offset = Vector2Int.zero;

            if (TryGetCellFromWorld(rootDropWorldPos, out Vector2Int rootTargetCell))
            {
                offset = rootTargetCell - rootStartCell;
            }

            bool hadGroupRoot = activeGroupRoot != null;
            if (hadGroupRoot)
            {
                AnimateGroupPickDrop(() => FinalizeGroupRelease(offset, hadGroupRoot));
                return;
            }

            FinalizeGroupRelease(offset, hadGroupRoot);
        }

        private void FinalizeGroupRelease(Vector2Int offset, bool hadGroupRoot)
        {
            bool moved = false;
            ReleaseActiveGroupRoot();

            if (offset != Vector2Int.zero)
            {
                moved = TryApplyGroupMove(offset);
            }


            if (!moved)
            {
                ResetActiveGroupToStart(true);
            }

            ClearActiveDragState(hadGroupRoot);
            SoundManager.Instance?.PlayPieceDropSound();
            float delay = Mathf.Max(snapDuration, returnDuration);

            if (moved)
            {
                DOVirtual.DelayedCall(delay, () =>
                {
                    RebuildLockedConnections(true);
                    UpdatePieceBorders();
                    CheckCompletion();
                });
            }
            else
            {
                RebuildLockedConnections(false);
                UpdatePieceBorders();
                CheckCompletion();
            }
        }

        public bool TryGetCellFromWorld(Vector3 worldPos, out Vector2Int gridCell)
        {
            Vector3 localPos = worldPos - transform.position;

            float minX = gridStartX - cellWidth * 0.5f;
            float maxX = gridStartX + (gridSizeX - 1) * cellWidth + cellWidth * 0.5f;
            float topY = gridStartY + cellHeight * 0.5f;
            float bottomY = gridStartY - (gridSizeY - 1) * cellHeight - cellHeight * 0.5f;

            if (localPos.x < minX || localPos.x > maxX || localPos.y > topY || localPos.y < bottomY)
            {
                gridCell = default;
                return false;
            }

            int col = Mathf.FloorToInt((localPos.x - minX) / cellWidth);
            int row = Mathf.FloorToInt((topY - localPos.y) / cellHeight);
            gridCell = new Vector2Int(col, row);

            return gridCell.x >= 0 && gridCell.x < gridSizeX && gridCell.y >= 0 && gridCell.y < gridSizeY;
        }

        public void CheckCompletion()
        {
            if (completionPlayed)
            {
                return;
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                PuzzlePiece piece = pieces[i];
                if (piece.currentIndex != piece.correctIndex)
                {
                    return;
                }
            }

            completionPlayed = true;
            Debug.Log("Puzzle Completed!");
            SetEnableInput(false);
            SoundManager.Instance?.PlayLevelCompleteSound();
            Invoke(nameof(SetScaleDownOnLevelComplete), 0.25f);
        }

        private bool TryApplyGroupMove(Vector2Int offset)
        {
            HashSet<Vector2Int> sourceCells = new HashSet<Vector2Int>();
            HashSet<PuzzlePiece> movingSet = new HashSet<PuzzlePiece>(activeDragGroup);
            Dictionary<PuzzlePiece, Vector2Int> targetByPiece = new Dictionary<PuzzlePiece, Vector2Int>();
            HashSet<Vector2Int> targetCells = new HashSet<Vector2Int>();

            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                PuzzlePiece piece = activeDragGroup[i];
                Vector2Int sourceCell = dragStartCells[piece];
                Vector2Int targetCell = sourceCell + offset;

                if (!IsInsideGrid(targetCell) || !targetCells.Add(targetCell))
                {
                    return false;
                }

                sourceCells.Add(sourceCell);
                targetByPiece[piece] = targetCell;
            }

            List<PuzzlePiece> displaced = new List<PuzzlePiece>();
            foreach (Vector2Int targetCell in targetCells)
            {
                if (occupancy.TryGetValue(targetCell, out PuzzlePiece occupant) && !movingSet.Contains(occupant))
                {
                    displaced.Add(occupant);
                }
            }

            List<Vector2Int> freeSourceCells = new List<Vector2Int>();
            foreach (Vector2Int sourceCell in sourceCells)
            {
                if (!targetCells.Contains(sourceCell))
                {
                    freeSourceCells.Add(sourceCell);
                }
            }

            if (displaced.Count != freeSourceCells.Count)
            {
                return false;
            }

            displaced.Sort((a, b) =>
            {
                int byRow = a.currentIndex.y.CompareTo(b.currentIndex.y);
                return byRow != 0 ? byRow : a.currentIndex.x.CompareTo(b.currentIndex.x);
            });
            freeSourceCells.Sort((a, b) =>
            {
                int byRow = a.y.CompareTo(b.y);
                return byRow != 0 ? byRow : a.x.CompareTo(b.x);
            });

            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                occupancy.Remove(activeDragGroup[i].currentIndex);
            }

            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                PuzzlePiece movingPiece = activeDragGroup[i];
                Vector2Int targetCell = targetByPiece[movingPiece];
                movingPiece.currentIndex = targetCell;
                occupancy[targetCell] = movingPiece;
                MovePieceToCell(movingPiece, targetCell, true, false);
            }

            for (int i = 0; i < displaced.Count; i++)
            {
                PuzzlePiece displacedPiece = displaced[i];
                Vector2Int freeCell = freeSourceCells[i];
                displacedPiece.currentIndex = freeCell;
                occupancy[freeCell] = displacedPiece;
                MovePieceToCell(displacedPiece, freeCell, true, false);
            }

            return true;
        }

        private void ResetActiveGroupToStart(bool animate)
        {
            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                PuzzlePiece piece = activeDragGroup[i];
                piece.currentIndex = dragStartCells[piece];
                MovePieceToCell(piece, piece.currentIndex, animate, true);
            }
        }

        private void ClearActiveDragState(bool usedGroupRoot)
        {
            float sortingResetDelay = 0f;
            sortingResetDelay = usedGroupRoot
                ? Mathf.Max(snapDuration, returnDuration)
                : Mathf.Max(dropScaleDuration, Mathf.Max(snapDuration, returnDuration));

            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                PuzzlePiece piece = activeDragGroup[i];
                if (sortingResetDelay > 0f)
                {
                    DOVirtual.DelayedCall(sortingResetDelay, () =>
                    {
                        if (piece != null)
                        {
                            piece.SetDragVisual(false);
                        }
                    }).SetTarget(piece);
                }
                else
                {
                    piece.SetDragVisual(false);
                }

                if (usedGroupRoot)
                {
                    piece.ForceBaseScale();
                }
                else
                {
                    piece.AnimateDrop(dropScaleDuration);
                }
            }

            activeDragGroup.Clear();
            dragStartCells.Clear();
            dragStartWorld.Clear();
            dragRootPiece = null;
            activeGroupRoot = null;
            activeGroupRootStartPos = Vector3.zero;
        }

        private void RebuildLockedConnections(bool playLockFeedback)
        {
            HashSet<long> previousEdges = playLockFeedback ? CaptureCurrentEdges() : null;
            HashSet<PuzzlePiece> pulsePieces = playLockFeedback ? new HashSet<PuzzlePiece>() : null;
            bool playedMatchSound = false;
            int newlyMatchedEdges = 0;

            lockedAdjacency.Clear();
            for (int i = 0; i < pieces.Count; i++)
            {
                PuzzlePiece piece = pieces[i];
                lockedAdjacency[piece] = new HashSet<PuzzlePiece>();
            }

            foreach (KeyValuePair<Vector2Int, PuzzlePiece> kv in occupancy)
            {
                Vector2Int cell = kv.Key;
                PuzzlePiece piece = kv.Value;

                Vector2Int rightCell = cell + Vector2Int.right;
                if (occupancy.TryGetValue(rightCell, out PuzzlePiece rightPiece) &&
                    AreConnectedCorrectly(piece, rightPiece, Vector2Int.right))
                {
                    lockedAdjacency[piece].Add(rightPiece);
                    lockedAdjacency[rightPiece].Add(piece);

                    if (playLockFeedback)
                    {
                        long edge = BuildEdgeKey(piece, rightPiece);
                        if (!previousEdges.Contains(edge))
                        {
                            newlyMatchedEdges++;
                            pulsePieces.Add(piece);
                            pulsePieces.Add(rightPiece);
                            if (!playedMatchSound)
                            {
                                SoundManager.Instance?.PlayPieceMatchedSound();
                                playedMatchSound = true;
                            }
                        }
                    }
                }

                Vector2Int downCell = cell + Vector2Int.down;
                if (occupancy.TryGetValue(downCell, out PuzzlePiece downPiece) &&
                    AreConnectedCorrectly(piece, downPiece, Vector2Int.down))
                {
                    lockedAdjacency[piece].Add(downPiece);
                    lockedAdjacency[downPiece].Add(piece);

                    if (playLockFeedback)
                    {
                        long edge = BuildEdgeKey(piece, downPiece);
                        if (!previousEdges.Contains(edge))
                        {
                            newlyMatchedEdges++;
                            pulsePieces.Add(piece);
                            pulsePieces.Add(downPiece);
                            if (!playedMatchSound)
                            {
                                SoundManager.Instance?.PlayPieceMatchedSound();
                                playedMatchSound = true;
                            }
                        }
                    }
                }
            }
            if (playLockFeedback && newlyMatchedEdges > 0)
                PiecesMatched?.Invoke();

            if (playLockFeedback)
            {
                HashSet<PuzzlePiece> visited = new HashSet<PuzzlePiece>();
                foreach (PuzzlePiece piece in pulsePieces)
                {
                    if (!visited.Add(piece))
                    {
                        continue;
                    }
                    List<PuzzlePiece> group = GetLockedGroup(piece);
                    Vector3 center = Vector3.zero;
                    for (int i = 0; i < group.Count; i++)
                    {
                        visited.Add(group[i]);
                        center += group[i].transform.position;
                    }
                    center /= group.Count;
                    AnimateLockedGroup(group, center);
                    SpawnAndPlayPieceMatchEffect(center);
                }
                if (pulsePieces.Count > 0) // every correct match gets its appreciation text
                {
                    CanvasUIManager.Instance?.PlayGoodMatchFeedback();
                }
            }
        }
        private void SpawnAndPlayPieceMatchEffect(Vector3 worldPosition)
        {
            ParticleSystem fx = Instantiate(pieceMatchEffectPrefab, worldPosition, Quaternion.identity, pieceParent);
            fx.Play();
            float lifetime = fx.main.duration + fx.main.startLifetime.constantMax;
            Destroy(fx.gameObject, lifetime);
        }
        private void AnimateLockedGroup(List<PuzzlePiece> group, Vector3 centerOverride = default)
        {
            if (group == null || group.Count <= 1)
                return;

            // Calculate center
            Vector3 center = Vector3.zero;
            for (int i = 0; i < group.Count; i++)
            {
                center += group[i].transform.position;
            }
            center /= group.Count;

            for (int i = 0; i < group.Count; i++)
            {
                SpriteRenderer sr = group[i].GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                    sr.sortingOrder = 10;
            }
            // Create temporary root
            GameObject rootObj = new GameObject("MergeGroupRoot");
            Transform root = rootObj.transform;
            root.SetParent(pieceParent, true);
            root.position = centerOverride;
            root.localScale = Vector3.one;

            // Parent pieces
            for (int i = 0; i < group.Count; i++)
            {
                group[i].transform.SetParent(root, true);
            }
            foreach (var piece in group)
            {
                var sr = piece.GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    sr.material.DOFloat(0.05f, "_WhiteBoost", mergeScaleDuration * 0.5f)
                        .OnComplete(() =>
                        {
                            sr.material.DOFloat(0f, "_WhiteBoost", mergeScaleDuration * 0.5f);
                        });
                }
            }
            // Animate scale
            root.DOScale(Vector3.one * mergeScaleMultiplier, mergeScaleDuration * 0.5f)
                .SetEase(Ease.OutSine)
                .OnComplete(() =>
                {
                    root.DOScale(Vector3.one, mergeScaleDuration * 0.5f)
                        .SetEase(Ease.OutSine)
                        .OnComplete(() =>
                        {
                            // Unparent back
                            for (int i = 0; i < group.Count; i++)
                            {
                                group[i].transform.SetParent(pieceParent, true);
                                SpriteRenderer sr = group[i].GetComponentInChildren<SpriteRenderer>();
                                if (sr != null)
                                    sr.sortingOrder = 0;   // back to normal
                            }

                            Destroy(rootObj);
                        });
                });
        }
        private bool AreConnectedCorrectly(PuzzlePiece a, PuzzlePiece b, Vector2Int directionFromAToB)
        {
            Vector2Int currentDelta = b.currentIndex - a.currentIndex;
            Vector2Int correctDelta = b.correctIndex - a.correctIndex;
            return currentDelta == directionFromAToB && correctDelta == directionFromAToB;
        }

        private List<PuzzlePiece> GetLockedGroup(PuzzlePiece start)
        {
            List<PuzzlePiece> group = new List<PuzzlePiece>();
            if (start == null)
            {
                return group;
            }

            if (!lockedAdjacency.ContainsKey(start))
            {
                group.Add(start);
                return group;
            }

            HashSet<PuzzlePiece> visited = new HashSet<PuzzlePiece>();
            Queue<PuzzlePiece> queue = new Queue<PuzzlePiece>();
            queue.Enqueue(start);
            visited.Add(start);

            while (queue.Count > 0)
            {
                PuzzlePiece current = queue.Dequeue();
                group.Add(current);

                if (!lockedAdjacency.TryGetValue(current, out HashSet<PuzzlePiece> neighbors))
                {
                    continue;
                }

                foreach (PuzzlePiece neighbor in neighbors)
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return group;
        }

        private bool IsInsideGrid(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < gridSizeX && cell.y >= 0 && cell.y < gridSizeY;
        }

        private Vector3 GridToWorld(Vector2Int cell)
        {
            float x = gridStartX + cell.x * cellWidth;
            float y = gridStartY - cell.y * cellHeight;
            return transform.position + new Vector3(x, y, 0f);
        }

        private void MovePieceToCell(PuzzlePiece piece, Vector2Int cell, bool animate, bool isReturn)
        {
            Vector3 targetPos = GridToWorld(cell);
            if (animate)
            {
                piece.MoveToWorldPosition(targetPos, isReturn ? returnDuration : snapDuration, Ease.OutSine);
            }
            else
            {
                piece.SetWorldPosition(targetPos);
            }
        }

        private HashSet<long> CaptureCurrentEdges()
        {
            HashSet<long> edges = new HashSet<long>();
            foreach (KeyValuePair<PuzzlePiece, HashSet<PuzzlePiece>> kv in lockedAdjacency)
            {
                PuzzlePiece a = kv.Key;
                foreach (PuzzlePiece b in kv.Value)
                {
                    edges.Add(BuildEdgeKey(a, b));
                }
            }
            return edges;
        }

        private long BuildEdgeKey(PuzzlePiece a, PuzzlePiece b)
        {
            int idA = a.GetInstanceID();
            int idB = b.GetInstanceID();
            int min = Mathf.Min(idA, idB);
            int max = Mathf.Max(idA, idB);
            return ((long)min << 32) | (uint)max;
        }

        private Vector3 GetGroupCenter(Dictionary<PuzzlePiece, Vector3> worldByPiece)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (KeyValuePair<PuzzlePiece, Vector3> kv in worldByPiece)
            {
                sum += kv.Value;
                count++;
            }

            return count > 0 ? sum / count : Vector3.zero;
        }

        private void CreateActiveGroupRoot()
        {
            Vector3 center = GetGroupCenter(dragStartWorld);
            GameObject groupRootObj = new GameObject("DragGroupRoot");
            activeGroupRoot = groupRootObj.transform;
            activeGroupRoot.SetParent(pieceParent, true);
            activeGroupRoot.position = center;
            activeGroupRoot.rotation = Quaternion.identity;
            activeGroupRoot.localScale = Vector3.one;
            activeGroupRootStartPos = center;

            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                activeDragGroup[i].transform.SetParent(activeGroupRoot, true);
            }
        }

        private void AnimateGroupPickUp()
        {
            activeGroupRoot.DOKill();
            activeGroupRoot.DOScale(Vector3.one * Mathf.Max(1f, pickUpScaleMultiplier), pickUpDuration)
                .SetEase(Ease.OutBack);
        }

        private void AnimateGroupPickDrop(TweenCallback onComplete)
        {
            if (activeGroupRoot == null)
            {
                onComplete?.Invoke();
                return;
            }

            activeGroupRoot.DOKill();
            activeGroupRoot.DOScale(Vector3.one, dropScaleDuration)
                .SetEase(Ease.InBack)
                .OnComplete(onComplete);
        }

        private void ReleaseActiveGroupRoot()
        {
            if (activeGroupRoot == null)
            {
                return;
            }

            for (int i = 0; i < activeDragGroup.Count; i++)
            {
                activeDragGroup[i].transform.SetParent(pieceParent, true);
            }

            if (activeGroupRoot != null)
            {
                Destroy(activeGroupRoot.gameObject);
            }
            activeGroupRoot = null;
            activeGroupRootStartPos = Vector3.zero;
        }

        private void Shuffle(List<Vector2Int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                Vector2Int temp = list[i];
                list[i] = list[swapIndex];
                list[swapIndex] = temp;
            }
        }
        private void SetScaleDownOnLevelComplete()
        {
            if (pieceParent != null)
                pieceParent.DOScale(0.85f, 0.5f);
            // pieceParent.DOLocalMoveY(1.5f, 0.5f);

            // Static references are cleared by an Editor domain reload while the
            // DontDestroyOnLoad LevelManager object can remain alive. Resolve the
            // live scene instance so completion still advances instead of throwing.
            LevelManager levelManager = LevelManager.Instance;
            if (levelManager == null)
            {
                levelManager = FindFirstObjectByType<LevelManager>(FindObjectsInactive.Include);
                if (levelManager != null)
                    LevelManager.Instance = levelManager;
            }

            if (levelManager == null)
            {
                Debug.LogError("[PuzzleBoard] Cannot complete the level because LevelManager is unavailable.");
                return;
            }

            levelManager.CompleteLevel();
        }
        private void ClearExistingPieces()
        {
            for (int i = pieceParent.childCount - 1; i >= 0; i--)
            {
                Destroy(pieceParent.GetChild(i).gameObject);
            }
        }

        // Hint related methods can be added here, such as providing a hint by briefly showing the correct position of a piece or highlighting pieces that are in the correct position.
        public bool TryUseHintPlaceOnePiece(float moveDuration = 0.35f)
        {
            PuzzlePiece hintedPiece = GetRandomUnsolvedPiece();
            if (hintedPiece == null)
            {
                return false;
            }
            bool previousInput = enableInput;
            SetEnableInput(false);

            Vector2Int fromCell = hintedPiece.currentIndex;
            Vector2Int toCell = hintedPiece.correctIndex;

            PuzzlePiece displacedPiece = null;
            bool hasDisplaced = occupancy.TryGetValue(toCell, out displacedPiece) && displacedPiece != hintedPiece;

            // Update board state first.
            occupancy.Remove(fromCell);
            if (hasDisplaced)
            {
                occupancy[fromCell] = displacedPiece;
                displacedPiece.currentIndex = fromCell;
            }
            occupancy[toCell] = hintedPiece;
            hintedPiece.currentIndex = toCell;
            Vector3 hintedTargetPos = GridToWorld(toCell);
            Vector3 displacedTargetPos = GridToWorld(fromCell);

            // Visual emphasis
            hintedPiece.SetDragVisual(true);
            PlayHintHighlight(hintedPiece, moveDuration);

            if (hasDisplaced)
            {
                displacedPiece.SetDragVisual(true);
            }
            DOTween.Kill(hintedPiece, false);
            if (hasDisplaced)
                DOTween.Kill(displacedPiece, false);

            Sequence seq = DOTween.Sequence();
            seq.Join(hintedPiece.transform.DOMove(hintedTargetPos, moveDuration).SetEase(Ease.OutCubic));

            if (hasDisplaced)
            {
                seq.Join(displacedPiece.transform.DOMove(displacedTargetPos, moveDuration).SetEase(Ease.OutCubic));
            }

            seq.OnComplete(() =>
            {
                hintedPiece.SetWorldPosition(hintedTargetPos);
                hintedPiece.SetDragVisual(false);

                if (hasDisplaced)
                {
                    displacedPiece.SetWorldPosition(displacedTargetPos);
                    displacedPiece.SetDragVisual(false);
                }

                RebuildLockedConnections(true);
                UpdatePieceBorders();
                CheckCompletion();

                if (!completionPlayed)
                    SetEnableInput(previousInput);
            });
            return true;
        }
        private PuzzlePiece GetRandomUnsolvedPiece()
        {
            List<PuzzlePiece> unsolved = new List<PuzzlePiece>();
            for (int i = 0; i < pieces.Count; i++)
            {
                PuzzlePiece p = pieces[i];
                if (p.currentIndex != p.correctIndex)
                    unsolved.Add(p);
            }
            if (unsolved.Count == 0)
                return null;

            return unsolved[Random.Range(0, unsolved.Count)];
        }
        private void PlayHintHighlight(PuzzlePiece piece, float duration)
        {
            piece.transform.DOKill(false);
            piece.transform.DOPunchScale(Vector3.one * 0.10f, duration, 1, 0.5f);

            SpriteRenderer sr = piece.GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.material == null || !sr.material.HasProperty("_WhiteBoost"))
                return;

            sr.material.DOKill(false);

            float up = Mathf.Max(0.08f, duration * 0.45f);
            float down = Mathf.Max(0.08f, duration * 0.45f);

            sr.material.DOFloat(0.18f, "_WhiteBoost", up)
                .SetEase(Ease.OutSine)
                .OnComplete(() =>
                {
                    if (sr != null && sr.material != null && sr.material.HasProperty("_WhiteBoost"))
                    {
                        sr.material.DOFloat(0f, "_WhiteBoost", down).SetEase(Ease.InSine);
                    }
                });
        }
    }
}
