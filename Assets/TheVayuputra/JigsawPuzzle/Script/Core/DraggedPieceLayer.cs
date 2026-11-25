using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Keeps dragged puzzle pieces fully visible. Pieces are world sprites drawn by the main camera, but the play
    /// screen's HUD (board frame gutters, header, footer) is a Screen Space - Overlay canvas, which always draws on
    /// top of every camera - so a piece dragged past the board opening was sliced off by it.
    ///
    /// While a piece is dragged (and during its snap/return animation) it moves to the "DraggedPiece" layer. A
    /// companion camera that mirrors the main camera renders only that layer into a screen-sized texture, shown on
    /// an overlay canvas just above the game UI. The main camera skips the layer, so the piece is drawn once, whole,
    /// above the frame and HUD. Grid, placement and input logic are untouched; the camera only runs during drags.
    /// </summary>
    public sealed class DraggedPieceLayer : MonoBehaviour
    {
        public const string LayerName = "DraggedPiece";
        private const int OverlayOrder = 1; // just above the gameplay canvas (0), below banners / ads / settings

        private static DraggedPieceLayer instance;
        private static int layer = -2;

        private readonly Dictionary<GameObject, int> originalLayers = new Dictionary<GameObject, int>();
        private readonly HashSet<PuzzlePiece> lifted = new HashSet<PuzzlePiece>();
        private Camera dragCamera;
        private RenderTexture target;
        private RawImage image;
        private Camera source;

        private static int Layer
        {
            get
            {
                if (layer == -2)
                    layer = LayerMask.NameToLayer(LayerName);
                return layer;
            }
        }

        /// <summary>Lifts a piece above the HUD (true) or returns it to the board (false).</summary>
        public static void Set(PuzzlePiece piece, bool lift)
        {
            if (piece == null || Layer < 0)
                return; // layer not configured: fall back to sorting order only
            if (lift)
                Ensure().Lift(piece);
            else if (instance != null)
                instance.Drop(piece);
        }

        private static DraggedPieceLayer Ensure()
        {
            if (instance != null)
                return instance;
            GameObject go = new GameObject("DraggedPieceLayer");
            instance = go.AddComponent<DraggedPieceLayer>();
            return instance;
        }

        // ------------------------------------------------------------------ lift / drop

        private void Lift(PuzzlePiece piece)
        {
            if (!lifted.Add(piece))
                return;
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
            {
                if (!originalLayers.ContainsKey(t.gameObject))
                    originalLayers[t.gameObject] = t.gameObject.layer;
                t.gameObject.layer = Layer;
            }
            SetRunning(true);
        }

        private void Drop(PuzzlePiece piece)
        {
            if (!lifted.Remove(piece))
                return;
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
            {
                if (originalLayers.TryGetValue(t.gameObject, out int original))
                {
                    t.gameObject.layer = original;
                    originalLayers.Remove(t.gameObject);
                }
            }
            if (lifted.Count == 0)
                SetRunning(false);
        }

        // ------------------------------------------------------------------ rendering

        private void Awake()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = OverlayOrder;
            // No GraphicRaycaster: the image never takes input, so OnMouseDrag keeps working on the piece.

            GameObject holder = new GameObject("DraggedPieces", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            holder.transform.SetParent(transform, false);
            image = holder.GetComponent<RawImage>();
            image.raycastTarget = false;
            RectTransform r = image.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;

            GameObject camGo = new GameObject("DraggedPieceCamera");
            camGo.transform.SetParent(transform, false);
            dragCamera = camGo.AddComponent<Camera>();
            dragCamera.clearFlags = CameraClearFlags.SolidColor;
            dragCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            dragCamera.cullingMask = 1 << Layer;
            dragCamera.allowHDR = false;
            dragCamera.allowMSAA = false;
            dragCamera.useOcclusionCulling = false;
            dragCamera.depth = -50f;
            SetRunning(false);
        }

        private void OnDestroy()
        {
            if (target != null)
                target.Release();
            if (source != null)
                source.cullingMask |= 1 << Layer;
            if (instance == this)
                instance = null;
        }

        private void LateUpdate()
        {
            if (!dragCamera.enabled)
                return;

            // Pieces that were destroyed (level change) while lifted.
            lifted.RemoveWhere(p => p == null);
            if (lifted.Count == 0)
            {
                SetRunning(false);
                return;
            }
            Mirror();
        }

        private void Mirror()
        {
            Camera main = Camera.main;
            if (main == null)
                return;
            if (main != source)
            {
                if (source != null)
                    source.cullingMask |= 1 << Layer;
                source = main;
            }
            source.cullingMask &= ~(1 << Layer); // drawn once, by the drag camera

            EnsureTarget();
            Transform s = source.transform, d = dragCamera.transform;
            d.SetPositionAndRotation(s.position, s.rotation);
            dragCamera.orthographic = source.orthographic;
            dragCamera.orthographicSize = source.orthographicSize;
            dragCamera.fieldOfView = source.fieldOfView;
            dragCamera.nearClipPlane = source.nearClipPlane;
            dragCamera.farClipPlane = source.farClipPlane;
            dragCamera.rect = new Rect(0f, 0f, 1f, 1f);
            dragCamera.aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        }

        private void EnsureTarget()
        {
            int w = Mathf.Max(64, Screen.width), h = Mathf.Max(64, Screen.height);
            if (target != null && target.width == w && target.height == h)
                return;
            if (target != null)
                target.Release();
            target = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "DraggedPieces", useMipMap = false };
            dragCamera.targetTexture = target;
            image.texture = target;
        }

        private void SetRunning(bool on)
        {
            if (on)
                Mirror();
            dragCamera.enabled = on;
            image.enabled = on;
            if (!on && source != null)
                source.cullingMask |= 1 << Layer;
        }
    }
}
