using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Added automatically by <see cref="UIAudioManager"/> to every Selectable. Plays a tap for
    /// buttons and a selection sound for toggles, tabs, dropdowns, sliders and other options.
    /// Add <see cref="UISilentSelectable"/> to a Selectable to opt it out.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UISelectableSound : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, ISubmitHandler
    {
        private Selectable[] selectables;
        private bool interactableOnDown;

        private void Awake()
        {
            hideFlags = HideFlags.HideInInspector;
            selectables = GetComponents<Selectable>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            interactableOnDown = IsInteractable();

            // Sliders and scrollbars never receive a click; give feedback when they are grabbed.
            if (interactableOnDown && IsDragControl())
                UIAudioManager.Play(UIAudioManager.Kind.Select);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            // Use the state captured at press time: the click handler may disable the control itself.
            if (!interactableOnDown || IsDragControl())
                return;
            interactableOnDown = false;
            UIAudioManager.Play(KindFor());
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (IsInteractable() && !IsDragControl())
                UIAudioManager.Play(KindFor());
        }

        private bool IsInteractable()
        {
            if (GetComponent<UISilentSelectable>() != null)
                return false;
            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable s = selectables[i];
                if (s != null && s.isActiveAndEnabled && s.IsInteractable())
                    return true;
            }
            return false;
        }

        private bool IsDragControl()
        {
            for (int i = 0; i < selectables.Length; i++)
                if (selectables[i] is Slider || selectables[i] is Scrollbar)
                    return true;
            return false;
        }

        private UIAudioManager.Kind KindFor()
        {
            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable s = selectables[i];
                if (s is Button)
                    return UIAudioManager.Kind.Tap;
                if (s != null)
                    return UIAudioManager.Kind.Select; // Toggle, Dropdown, TMP_Dropdown, InputField, ...
            }
            return UIAudioManager.Kind.Tap;
        }
    }
}
