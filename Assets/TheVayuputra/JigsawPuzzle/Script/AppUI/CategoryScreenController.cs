using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class CategoryScreenController : MonoBehaviour
    {
        [SerializeField] private Button backButton;
        [SerializeField] private RectTransform listContent;
        [SerializeField] private CategoryCardView cardTemplate;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() =>
                {
                    if (AppNavigator.Instance == null || !AppNavigator.Instance.Back())
                        AppNavigator.Instance?.GoTo(AppScreenId.Home);
                });
            }

            if (cardTemplate != null)
                cardTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Rebuild();
        }

        private void Rebuild()
        {
            if (listContent == null || cardTemplate == null)
                return;

            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                Transform child = listContent.GetChild(i);
                if (child == cardTemplate.transform)
                    continue;
                Destroy(child.gameObject);
            }

            LevelManager manager = LevelManager.Instance;
            if (manager == null || manager.levelCollections == null)
                return;

            int cursor = 1;
            for (int i = 0; i < manager.levelCollections.Count; i++)
            {
                LevelCollection collection = manager.levelCollections[i];
                if (collection == null || collection.levels == null)
                    continue;

                int count = collection.levels.Count;
                int start = cursor;
                bool unlocked = start <= GameData.CurrentLevel;
                int completed = Mathf.Clamp(GameData.CurrentLevel - start, 0, count);

                CategoryCardView card = Instantiate(cardTemplate, listContent);
                card.gameObject.SetActive(true);
                card.name = $"Collection_{i + 1}";
                card.Bind(i, start, collection, unlocked, completed, count);
                cursor += count;
            }
        }
    }
}
