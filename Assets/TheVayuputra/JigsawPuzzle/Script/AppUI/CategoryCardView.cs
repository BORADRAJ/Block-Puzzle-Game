using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class CategoryCardView : MonoBehaviour
    {
        [SerializeField] private Image thumbnail;
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI progressLabel;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private Button selectButton;

        private int collectionIndex;
        private int startLevel;
        private LevelCollection collection;
        private bool unlocked;

        public void Bind(int index, int start, LevelCollection data, bool isUnlocked, int completed, int total)
        {
            collectionIndex = index;
            startLevel = start;
            collection = data;
            unlocked = isUnlocked;

            if (titleLabel != null)
                titleLabel.text = data != null ? data.GetDisplayName(index + 1) : $"Collection {index + 1}";
            if (progressLabel != null)
                progressLabel.text = isUnlocked ? $"{completed}/{total}" : "Locked";
            if (thumbnail != null)
                thumbnail.sprite = data != null ? data.collectionImage : null;
            if (lockOverlay != null)
                lockOverlay.SetActive(!isUnlocked);
            if (selectButton != null)
                selectButton.interactable = isUnlocked;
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
            if (!unlocked || collection == null)
                return;

            CategorySession.OpenCollection(collectionIndex, startLevel, collection);
            AppNavigator.Instance?.GoTo(AppScreenId.LevelSelect);
        }
    }
}
