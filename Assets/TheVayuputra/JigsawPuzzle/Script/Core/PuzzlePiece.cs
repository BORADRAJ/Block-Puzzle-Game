using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;

namespace JigsawPuzzleGame
{
    public class PuzzlePiece : MonoBehaviour
    {
        [HideInInspector] public Vector2Int currentIndex;
        [HideInInspector] public Vector2Int correctIndex;

        private PuzzleBoard board;

        private Vector3 dragOffset;
        private bool isDragging;

        [SerializeField] private int dragSortingOrder = 10;

        private SpriteRenderer spriteRenderer;
        private int defaultSortingOrder;
        private Vector3 baseScale;
        private Tween moveTween;
        private Tween scaleTween;

        private void Awake()
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            spriteRenderer.transform.localScale = new Vector3(1.01f, 1.01f, 1.01f);
            if (spriteRenderer != null)
            {
                defaultSortingOrder = spriteRenderer.sortingOrder;
            }
            baseScale = transform.localScale;
        }

        public void Init(Vector2Int startIndex,
                         Vector2Int correct,
                         PuzzleBoard boardRef)
        {
            currentIndex = startIndex;
            correctIndex = correct;
            board = boardRef;
        }
        private bool CanHandleInput()
        {
            return board != null && board.enableInput;
        }
        void OnMouseDown()
        {
            if (!CanHandleInput())
                return;

            // The press landed on a button or popup drawn over the board: that UI owns the touch.
            if (UIPointerGuard.IsPointerOverUI())
                return;

            isDragging = true;
            dragOffset = transform.position - GetMouseWorldPos();
            board.BeginPieceDrag(this);
        }

        void OnMouseDrag()
        {
            if (!CanHandleInput() || !isDragging)
                return;

            Vector3 targetPos = GetMouseWorldPos() + dragOffset;
            board.DragPieceTo(this, targetPos);
        }

        void OnMouseUp()
        {
            if (!CanHandleInput() || !isDragging)
                return;
            isDragging = false;
            board.EndPieceDrag(this, transform.position);
        }
        Vector3 GetMouseWorldPos()
        {
            if (Camera.main == null)
            {
                return transform.position;
            }

            Vector3 mousePos = Input.mousePosition;
            mousePos.z = Mathf.Abs(Camera.main.transform.position.z);
            return Camera.main.ScreenToWorldPoint(mousePos);
        }

        public void SetWorldPosition(Vector3 pos)
        {
            transform.position = pos;
        }

        public void MoveToWorldPosition(Vector3 pos, float duration, Ease ease)
        {
            if (moveTween != null && moveTween.IsActive())
            {
                moveTween.Kill();
            }

            if (duration <= 0f)
            {
                transform.position = pos;
                return;
            }

            moveTween = transform.DOMove(pos, duration).SetEase(ease);
        }

        public void AnimatePickUp(float scaleMultiplier, float duration)
        {
            if (scaleTween != null && scaleTween.IsActive())
            {
                scaleTween.Kill();
            }
            scaleTween = transform.DOScale(baseScale * scaleMultiplier, duration).SetEase(Ease.OutBack);
        }

        public void AnimateDrop(float duration)
        {
            if (scaleTween != null && scaleTween.IsActive())
            {
                scaleTween.Kill();
            }

            scaleTween = transform.DOScale(baseScale, duration).SetEase(Ease.InBack);
        }
        public void ForceBaseScale()
        {
            if (scaleTween != null && scaleTween.IsActive())
            {
                scaleTween.Kill();
            }
            transform.localScale = baseScale;
        }

        public void SetDragVisual(bool isDragged)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            // Above the board frame (12) while lifted, and drawn above the play-screen HUD so it is never clipped.
            spriteRenderer.sortingOrder = isDragged ? Mathf.Max(dragSortingOrder, 20) : defaultSortingOrder;
            DraggedPieceLayer.Set(this, isDragged);
        }
    }
}
