using UnityEngine;
using UnityEngine.EventSystems;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Keeps a tap on a popup's own surface (its panel, a list of cards) from travelling up to the dim backdrop,
    /// whose tap closes the popup. Buttons inside still get their taps first; taps outside the panel still close it.
    /// </summary>
    public sealed class PopupTapAbsorber : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            // Handled here: nothing else to do.
        }
    }
}
