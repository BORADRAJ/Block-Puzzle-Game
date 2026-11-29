using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Central "is there UI under this finger?" check for world-space input.
    ///
    /// Puzzle pieces use OnMouseDown/OnMouseDrag, which come from a physics raycast and know nothing about the
    /// uGUI EventSystem. Without this check, a tap on a HUD button, a booster or a popup button also reaches the
    /// piece collider underneath and picks the piece up. Pieces ask this guard before they start a drag.
    ///
    /// It raycasts the EventSystem directly at the press position instead of using IsPointerOverGameObject:
    /// OnMouseDown runs before the EventSystem has processed this frame's touch, so that call can return the
    /// previous frame's answer on the first frame of a touch. Only graphics with Raycast Target on, inside an
    /// active Canvas with a GraphicRaycaster and a CanvasGroup that blocks raycasts, count — the same things that
    /// make a button clickable — so decorative HUD art (raycast target off) never blocks the board.
    /// </summary>
    public static class UIPointerGuard
    {
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        private static PointerEventData pointerData;
        private static EventSystem pointerDataOwner;

        private static int cachedFrame = -1;
        private static Vector2 cachedPosition;
        private static bool cachedResult;

        /// <summary>True when a UI element that takes clicks is under <paramref name="screenPosition"/>.</summary>
        public static bool IsOverUI(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;

            // Several colliders may ask in the same frame for the same point; raycast once.
            if (cachedFrame == Time.frameCount && cachedPosition == screenPosition)
                return cachedResult;

            if (pointerData == null || pointerDataOwner != eventSystem)
            {
                pointerData = new PointerEventData(eventSystem);
                pointerDataOwner = eventSystem;
            }
            pointerData.Reset();
            pointerData.position = screenPosition;

            Hits.Clear();
            eventSystem.RaycastAll(pointerData, Hits);
            bool result = false;
            for (int i = 0; i < Hits.Count; i++)
            {
                if (Hits[i].gameObject != null && Hits[i].module is UnityEngine.UI.GraphicRaycaster)
                {
                    result = true;
                    break;
                }
            }
            Hits.Clear();

            cachedFrame = Time.frameCount;
            cachedPosition = screenPosition;
            cachedResult = result;
            return result;
        }

        /// <summary>
        /// True when the pointer that drives OnMouseDown/OnMouseDrag is over clickable UI. With touch, Unity's
        /// simulated mouse follows the first finger, which is the finger the piece's OnMouseDown came from.
        /// </summary>
        public static bool IsPointerOverUI()
        {
            return IsOverUI(Input.mousePosition);
        }
    }
}
