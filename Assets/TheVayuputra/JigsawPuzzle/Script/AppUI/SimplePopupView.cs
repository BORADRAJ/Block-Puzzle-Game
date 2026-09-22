using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class SimplePopupView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI bodyLabel;
        [SerializeField] private TextMeshProUGUI actionLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button actionButton;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
        }

        public void BindAction(string text, UnityAction action)
        {
            if (actionLabel != null)
                actionLabel.text = text;
            if (actionButton == null)
                return;
            actionButton.onClick.RemoveAllListeners();
            if (action != null)
                actionButton.onClick.AddListener(action);
        }

        public void Close()
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.CloseTop();
        }
    }
}
