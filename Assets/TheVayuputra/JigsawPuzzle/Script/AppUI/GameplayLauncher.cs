using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    public static class GameplayLauncher
    {
        public static void PlayFrontierLevel()
        {
            GameData.ClearActivePlayLevel();
            StartExistingPlayLevel();
        }

        public static void PlayLevelNumber(int levelNo)
        {
            if (!LevelProgress.IsUnlocked(levelNo))
            {
                CanvasUIManager.Instance?.ShowToast("This level is still locked.");
                return;
            }

            GameData.BeginPlayLevel(levelNo);
            StartExistingPlayLevel();
        }

        private static void StartExistingPlayLevel()
        {
            if (CanvasUIManager.Instance == null)
            {
                Debug.LogError("[GameplayLauncher] CanvasUIManager is missing. Cannot start PlayLevel().");
                return;
            }

            if (AppNavigator.Instance != null)
                AppNavigator.Instance.gameObject.SetActive(false);

            CanvasUIManager.Instance.PlayLevel();
        }
    }
}
