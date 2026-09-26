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
            // Home (MainMenu) does not contain CanvasUIManager. That object lives in the Gameplay scene,
            // and its Start() loads the level that GameData was just prepared for.
            if (CanvasUIManager.Instance == null)
            {
                if (ScenceHandler.Instance != null)
                {
                    ScenceHandler.Instance.LoadScene(SceneName.GamePlay);
                    return;
                }

                Debug.LogError("[GameplayLauncher] CanvasUIManager and ScenceHandler are missing. Cannot start PlayLevel().");
                return;
            }

            if (AppNavigator.Instance != null)
                AppNavigator.Instance.gameObject.SetActive(false);

            CanvasUIManager.Instance.PlayLevel();
        }
    }
}
