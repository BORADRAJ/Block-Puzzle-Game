using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class AppPopupHost : MonoBehaviour
    {
        [Serializable]
        public class PopupEntry
        {
            public AppPopupId id;
            public GameObject root;
        }

        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private List<PopupEntry> popups = new List<PopupEntry>();

        private readonly Stack<AppPopupId> stack = new Stack<AppPopupId>();
        private readonly Dictionary<AppPopupId, GameObject> map = new Dictionary<AppPopupId, GameObject>();
        private float ignoreOverlayCloseUntil;

        public bool HasOpenPopup => stack.Count > 0;

        public GameObject Get(AppPopupId id) => map.TryGetValue(id, out GameObject root) ? root : null;
        public Transform PopupLayer => overlay != null ? overlay.transform : transform;

        /// <summary>Registers a popup built at runtime, such as the timed free-pack reward.</summary>
        public void Register(AppPopupId id, GameObject root)
        {
            if (id == AppPopupId.None || root == null)
                return;

            map[id] = root;
            root.SetActive(false);
        }

        private void Awake()
        {
            for (int i = 0; i < popups.Count; i++)
            {
                PopupEntry entry = popups[i];
                if (entry == null || entry.root == null)
                    continue;
                map[entry.id] = entry.root;
                entry.root.SetActive(false);
            }

            SetOverlay(false);
            if (overlay != null)
            {
                Button overlayButton = overlay.GetComponent<Button>();
                if (overlayButton == null)
                    overlayButton = overlay.gameObject.AddComponent<Button>();
                overlayButton.transition = Selectable.Transition.None;
                overlayButton.onClick.RemoveAllListeners();
                overlayButton.onClick.AddListener(OnOverlayClicked);
            }
        }

        public void Open(AppPopupId id)
        {
            if (id == AppPopupId.None)
                return;
            if (stack.Count > 0 && stack.Peek() == id)
                return;
            if (!map.TryGetValue(id, out GameObject root))
            {
                Debug.LogWarning($"[AppPopupHost] Popup {id} is not registered.");
                return;
            }

            root.SetActive(true);
            root.transform.SetAsLastSibling();
            stack.Push(id);
            UIAudioManager.PlayPopupOpen();
            ignoreOverlayCloseUntil = Time.unscaledTime + 0.25f;
            SetOverlay(true);
        }

        private void OnOverlayClicked()
        {
            if (Time.unscaledTime < ignoreOverlayCloseUntil)
                return;
            CloseTop();
        }

        public void Close(AppPopupId id)
        {
            if (!map.TryGetValue(id, out GameObject root))
                return;

            bool wasOpen = root.activeSelf;
            if (wasOpen)
                UIAudioManager.PlayPopupClose();
            root.SetActive(false);
            if (stack.Count > 0 && stack.Peek() == id)
                stack.Pop();
            else
                RebuildStackWithout(id);

            SetOverlay(HasOpenPopup);

            // Here rather than on the close buttons, so the free pack also follows a tap on the dimmed space
            // and the Android back button.
            if (wasOpen && OffersFreePackAfter(id))
                TimedFreePackPopup.Show(this);
        }

        /// <summary>Popups that are followed by the Free Pack popup when the player closes them.</summary>
        private static bool OffersFreePackAfter(AppPopupId id)
        {
            return id == AppPopupId.Offers || id == AppPopupId.CoinPacks // the Shop
                || id == AppPopupId.Vip || id == AppPopupId.PiggyBank;
        }

        public void CloseTop()
        {
            if (stack.Count == 0)
                return;
            Close(stack.Peek());
        }

        public void CloseAll()
        {
            while (stack.Count > 0)
                CloseTop();
        }

        private void RebuildStackWithout(AppPopupId id)
        {
            var remaining = new List<AppPopupId>(stack);
            remaining.RemoveAll(x => x == id);
            stack.Clear();
            for (int i = remaining.Count - 1; i >= 0; i--)
                stack.Push(remaining[i]);
        }

        private void SetOverlay(bool visible)
        {
            if (overlay == null)
                return;
            overlay.alpha = visible ? 1f : 0f;
            overlay.interactable = visible;
            overlay.blocksRaycasts = visible;
        }
    }
}
