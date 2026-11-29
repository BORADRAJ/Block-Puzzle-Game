using UnityEngine;
using TheVayuputra.Core;

public class GameExit : MonoBehaviour
{
    public static GameExit Instance { get; private set; }

    [SerializeField] private VayuPopup ExitPoUp;
    private int lastEscapeFrame = -1;
    private int blockBackgroundInputUntilFrame = -1;

    public static bool BlocksBackgroundInput =>
        Instance != null &&
        ((Instance.ExitPoUp != null && Instance.ExitPoUp.isOpen) ||
         Time.frameCount <= Instance.blockBackgroundInputUntilFrame);

    private void Awake()
    {
        Instance = this;
        if (ExitPoUp == null)
            ExitPoUp = GetComponent<VayuPopup>();

        // The exported prefab starts closed and is reused for every request.
        // VayuPopupManager must not also process Escape or one key press can
        // both open and close the popup depending on script execution order.
        if (ExitPoUp != null)
        {
            ExitPoUp.closeOnEsc = false;
            ExitPoUp.SetToClose();
        }
    }

    private void OnEnable()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        // ProjectSettings.activeInputHandler is 0 (Old Input Manager).
        // Android Back is reported as Escape by Unity as well.
        if (Input.GetKeyDown(KeyCode.Escape) && lastEscapeFrame != Time.frameCount)
        {
            // The settings popup consumes Back/Escape first (it closes itself).
            if (JigsawPuzzleGame.AppUI.SettingsPopupController.IsOpen ||
                JigsawPuzzleGame.AppUI.SettingsPopupController.ClosedFrame == Time.frameCount)
                return;

            // The play-area quick menu closes itself on Back first.
            if (JigsawPuzzleGame.GameplayQuickMenu.IsOpen || JigsawPuzzleGame.GameplayQuickMenu.ClosedFrame == Time.frameCount)
                return;

            // So does the play-area "Are you still there?" popup.
            if (JigsawPuzzleGame.GameplayIdleManager.IsPopupOpen ||
                JigsawPuzzleGame.GameplayIdleManager.ClosedFrame == Time.frameCount)
                return;

            if (TryCloseAppPopup())
            {
                lastEscapeFrame = Time.frameCount;
                return;
            }

            lastEscapeFrame = Time.frameCount;
            Debug.Log($"[GameExit] Escape detected. Popup open: {ExitPoUp != null && ExitPoUp.isOpen}");
            TogglePanel();
        }
    }

    // App shell popups (Offers, Daily Reward, Challenge, No Ads, VIP, Piggy Bank, ...) close on Back,
    // the same as their close button, instead of opening the exit panel behind them.
    private bool TryCloseAppPopup()
    {
        if (ExitPoUp != null && ExitPoUp.isOpen)
            return false;

        var navigator = JigsawPuzzleGame.AppUI.AppNavigator.Instance;
        var popupHost = navigator != null ? navigator.PopupHost : null;
        if (popupHost == null || !popupHost.HasOpenPopup)
            return false;

        popupHost.CloseTop();
        return true;
    }

    public static void ShowExisting()
    {
        ResolveInstance()?.OpenPanel();
    }

    private static GameExit ResolveInstance()
    {
        if (Instance != null)
            return Instance;

        GameExit[] exits = Resources.FindObjectsOfTypeAll<GameExit>();
        for (int i = 0; i < exits.Length; i++)
        {
            if (exits[i].gameObject.scene.IsValid())
            {
                Instance = exits[i];
                return Instance;
            }
        }

        Debug.LogError("[GameExit] Existing GameExitPanel was not found in the active scene.");
        return null;
    }

    private void TogglePanel()
    {
        if (ExitPoUp == null || ExitPoUp.isPlaying)
            return;

        if (ExitPoUp.isOpen)
            ClosePanel();
        else
            OpenPanel();
    }

    public void OpenPanel()
    {
        if (ExitPoUp == null || ExitPoUp.isOpen)
            return;

        blockBackgroundInputUntilFrame = Time.frameCount + 1;
        Debug.Log("[GameExit] Opening existing GameExitPanel.");
        ExitPoUp.Open();
    }

    public void ClosePanel()
    {
        if (ExitPoUp == null || !ExitPoUp.isOpen)
            return;

        // The level screen also has a legacy mouse-up fallback. Keep that
        // fallback blocked through the frame after this modal button closes,
        // so the same tap cannot select a level behind the popup.
        blockBackgroundInputUntilFrame = Time.frameCount + 1;
        Debug.Log("[GameExit] Closing existing GameExitPanel.");
        ExitPoUp.Close();
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
