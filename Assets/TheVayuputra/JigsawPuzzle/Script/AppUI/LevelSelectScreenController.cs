using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class LevelSelectScreenController : MonoBehaviour
    {
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI progressLabel;
        [SerializeField] private RectTransform gridContent;
        [SerializeField] private LevelSlotView slotTemplate;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() =>
                {
                    if (AppNavigator.Instance == null || !AppNavigator.Instance.Back())
                        AppNavigator.Instance?.GoTo(AppScreenId.Category);
                });
            }

            if (slotTemplate != null)
                slotTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Rebuild();
        }

        private void Rebuild()
        {
            if (gridContent == null || slotTemplate == null)
                return;

            for (int i = gridContent.childCount - 1; i >= 0; i--)
            {
                Transform child = gridContent.GetChild(i);
                if (child == slotTemplate.transform)
                    continue;
                Destroy(child.gameObject);
            }

            LevelCollection collection = CategorySession.Collection;
            if (collection == null || collection.levels == null)
            {
                if (titleLabel != null)
                    titleLabel.text = "Levels";
                return;
            }

            int start = CategorySession.CollectionStartLevel;
            int count = collection.levels.Count;
            int completed = Mathf.Clamp(GameData.CurrentLevel - start, 0, count);

            if (titleLabel != null)
                titleLabel.text = collection.GetDisplayName(CategorySession.CollectionIndex + 1);
            if (progressLabel != null)
                progressLabel.text = $"{completed}/{count}";

            for (int i = 0; i < count; i++)
            {
                LevelSlotView slot = Instantiate(slotTemplate, gridContent);
                slot.gameObject.SetActive(true);
                slot.name = $"Level_{start + i}";
                slot.Bind(start + i);
            }
        }
    }
}
