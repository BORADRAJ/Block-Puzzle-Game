using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>Opens an AppPopupHost popup when this button is clicked (e.g. the bottom-nav Shop tab).</summary>
    [RequireComponent(typeof(Button))]
    public class OpenPopupOnClick : MonoBehaviour
    {
        [SerializeField] private AppPopupId popup = AppPopupId.CoinPacks;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(Open);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(Open);
        }

        private void Open()
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.Open(popup);
        }
    }
}
