using JigsawPuzzleGame;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class SettingsPopupView : MonoBehaviour
    {
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Button closeButton;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
        }

        private void OnEnable()
        {
            BindToggle(musicToggle, GameData.MusicOn.Value, value => GameData.MusicOn.Value = value);
            BindToggle(sfxToggle, GameData.SfxOn.Value, value => GameData.SfxOn.Value = value);
            BindToggle(vibrationToggle, GameData.VibrationOn.Value, value => GameData.VibrationOn.Value = value);
        }

        private static void BindToggle(Toggle toggle, bool value, System.Action<bool> setter)
        {
            if (toggle == null)
                return;
            toggle.onValueChanged.RemoveAllListeners();
            toggle.isOn = value;
            toggle.onValueChanged.AddListener(v => setter(v));
        }

        private static void Close()
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.CloseTop();
        }
    }
}
