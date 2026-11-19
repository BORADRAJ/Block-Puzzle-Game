using UnityEngine;
using TheVayuputra.Core;
using System.Collections;
using System.Collections.Generic;

namespace JigsawPuzzleGame
{
    [AddComponentMenu("UI/Developer Panel")]
    public class DeveloperPanel : MonoBehaviour
    {
        public VayuMenu menu;

        void Start()
        {
            menu.popup.SetToClose();
        }

        public void OnClick_NextLevel()
        {
            GameManager.Instance?.ReportEvent("DEV_NEXT_LEVEL");
            LevelManager.Instance?.LoadNextLevel();
            menu.CloseMenu();
        }

        public void OnClick_PreviousLevel()
        {
            GameManager.Instance?.ReportEvent("DEV_PREVIOUS_LEVEL");
            LevelManager.Instance?.LoadPreLevel();
            menu.CloseMenu();
        }

        public void OnClick_AddHint()
        {
            GameManager.Instance?.ReportEvent(
                "DEV_ADD_HINT",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            GameData.Hint.Value += 2;
            CanvasUIManager.Instance.UpdateUI();
            menu.CloseMenu();
        }

        public void OnClick_CompletedLevel()
        {
            OnClick_CompleteLevelByRewardedAd();
        }

        /// <summary>
        /// Completes the active level only after the ad network confirms that its
        /// rewarded video was earned.  Do not grant progress when an ad is merely
        /// opened or closed: the reward callback is sent only for a completed ad.
        /// </summary>
        public void OnClick_CompleteLevelByRewardedAd()
        {
            CanvasUIManager.Instance?.OnCompleteLevelByRewardedAd();
            menu.CloseMenu();
        }

        public void OnClick_QuickLevelComplete()
        {
            GameManager.Instance?.ReportEvent(
                "DEV_QUICK_LEVEL_COMPLETE",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            LevelManager.Instance?.SolveCurrentLevel();
            menu.CloseMenu();
        }

        public void OnClick_ResetData()
        {
            GameManager.Instance?.ReportEvent("DEV_RESET_DATA");
            PlayerPrefs.DeleteAll();
            menu.CloseMenu();
        }

        public void OnClick_UnlockNextCollection()
        {
            GameManager.Instance?.ReportEvent(
                "DEV_UNLOCK_NEXT_COLLECTION",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            LevelManager levelManager = LevelManager.Instance;
            if (levelManager == null || levelManager.levelCollections == null || levelManager.levelCollections.Count == 0)
            {
                menu.CloseMenu();
                return;
            }

            int currentLevel = Mathf.Max(1, GameData.CurrentLevel);
            int collectionStartLevel = 1;

            for (int i = 0; i < levelManager.levelCollections.Count; i++)
            {
                LevelCollection collection = levelManager.levelCollections[i];
                int levelCount = (collection != null && collection.levels != null) ? collection.levels.Count : 0;
                int collectionEndLevel = collectionStartLevel + levelCount - 1;

                if (currentLevel <= collectionEndLevel)
                {
                    int nextCollectionIndex = i + 1;
                    if (nextCollectionIndex < levelManager.levelCollections.Count)
                    {
                        int nextCollectionStartLevel = collectionEndLevel + 1;
                        GameData.CurrentLevel = nextCollectionStartLevel;
                    }
                    break;
                }

                collectionStartLevel += levelCount;
            }

            if (CanvasUIManager.Instance != null)
            {
                CanvasUIManager.Instance.UpdateUI();
            }

            menu.CloseMenu();
        }

        public void Update()
        {
            if (Input.GetKeyUp(KeyCode.N))
            {
                OnClick_NextLevel();
            }
            else if (Input.GetKeyUp(KeyCode.P))
            {
                OnClick_PreviousLevel();
            }
            else if (Input.GetKeyUp(KeyCode.C))
            {
                OnClick_QuickLevelComplete();
            }
            else if (Input.GetKeyUp(KeyCode.S))
            {
                OnClick_AddHint();
            }
            else if (Input.GetKeyUp(KeyCode.U))
            {
                OnClick_UnlockNextCollection();
            }
        }
    }
}
