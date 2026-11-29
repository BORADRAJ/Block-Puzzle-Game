// Connects the existing Piggy Bank popup and Home button to PiggyBankManager (art and layout unchanged):
// adds PiggyBankPopupView to the popup, removes the "coming soon" placeholder from Break, adds the ready badge
// to the Home screen's Piggy Bank button. Safe to run more than once.
using JigsawPuzzleGame.AppUI;
using UnityEditor;
using UnityEngine;

internal static class PiggyBankSetup
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";

    [MenuItem("Tools/Jigsaw/Connect Piggy Bank")]
    public static void Apply()
    {
        var log = new System.Text.StringBuilder();
        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Transform popup = root.transform.Find("SafeArea/PopupOverlay/PiggyBankPopup");
            if (popup.GetComponent<PiggyBankPopupView>() == null)
                popup.gameObject.AddComponent<PiggyBankPopupView>();
            Transform button = popup.Find("BreakButton");
            foreach (PopupUnavailableAction placeholder in button.GetComponents<PopupUnavailableAction>())
                Object.DestroyImmediate(placeholder, true);
            log.AppendLine("Popup connected");

            Transform homeButton = root.transform.Find("SafeArea/Screen/HomeScreen/Content/RightIcons/PiggyBankButton");
            if (homeButton != null && homeButton.GetComponent<PiggyBankHomeBadge>() == null)
                homeButton.gameObject.AddComponent<PiggyBankHomeBadge>();
            log.AppendLine("Home badge " + (homeButton != null ? "added" : "button not found"));

            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("[PiggyBankSetup] " + log);
    }
}
