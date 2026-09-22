using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class LevelSlotView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI numberLabel;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private GameObject currentHighlight;
        [SerializeField] private GameObject completedMark;
        [SerializeField] private Button selectButton;
        [SerializeField] private Image background;

        private int levelNo;
        private bool unlocked;

        public void Bind(int levelNumber)
        {
            levelNo = levelNumber;
            unlocked = LevelProgress.IsUnlocked(levelNumber);
            bool completed = LevelProgress.IsCompleted(levelNumber);
            bool current = LevelProgress.IsCurrent(levelNumber);

            if (numberLabel != null)
                numberLabel.text = unlocked ? levelNumber.ToString() : "";
            if (lockOverlay != null)
                lockOverlay.SetActive(!unlocked);
            if (currentHighlight != null)
                currentHighlight.SetActive(current);
            if (completedMark != null)
                completedMark.SetActive(completed);
            if (selectButton != null)
                selectButton.interactable = unlocked;
            if (background != null)
            {
                if (current)
                    background.color = new Color32(0x7A, 0xC9, 0x43, 255);
                else if (completed)
                    background.color = new Color32(0x42, 0xB0, 0xF5, 255);
                else if (unlocked)
                    background.color = new Color32(0xFF, 0xF4, 0xD6, 255);
                else
                    background.color = new Color32(0xD8, 0xC4, 0xA8, 255);
            }
        }

        private void Awake()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveAllListeners();
                selectButton.onClick.AddListener(OnSelect);
            }
        }

        private void OnSelect()
        {
            GameplayLauncher.PlayLevelNumber(levelNo);
        }
    }
}
