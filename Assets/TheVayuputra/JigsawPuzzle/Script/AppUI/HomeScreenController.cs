using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class HomeScreenController : MonoBehaviour
    {
        
        [SerializeField] private Button settingsButton;
        [Tooltip("Top bar Shop button: opens the one shared Shop popup.")]
        [SerializeField] private Button shopButton;
        [SerializeField] private TextMeshProUGUI shopLabel;
        [SerializeField] private Button offersButton;
        [SerializeField] private Button noAdsButton;
        [SerializeField] private Button vipButton;
        [SerializeField] private Button dailyTaskButton;
        [SerializeField] private Button challengeButton;
        [SerializeField] private Button piggyBankButton;
        [SerializeField] private CurrencyBarView currencyBar;
        [SerializeField] private RectTransform brandingRoot;
        [SerializeField] private RectTransform actionRow;

        [Header("Play button: alone between the board and the bottom panel")]
        [SerializeField] private RectTransform playButton;
        [SerializeField] private RectTransform boardFrame;
        [SerializeField] private RectTransform navTile;

        // Play art 499 x 293; largest size on tall phones, and the clear space kept above and below it.
        private const float PlayAspect = 499f / 293f, PlayMaxHeight = 376f, PlayMinHeight = 240f, PlayGap = 8f;

        private Image playGlow;
        private Vector2 fittedScreen;
        private Vector2 fittedParent;

        private void Awake()
        {
            Bind(settingsButton, SettingsPopupController.Show);
            Bind(shopButton, AppNavigator.OpenShop);
            Bind(offersButton, () => OpenPopup(AppPopupId.Offers));
            Bind(noAdsButton, () => OpenPopup(AppPopupId.NoAds));
            Bind(vipButton, () => OpenPopup(AppPopupId.Vip));
            Bind(dailyTaskButton, () => OpenPopup(AppPopupId.DailyReward));
            Bind(challengeButton, () => OpenPopup(AppPopupId.Challenge));
            Bind(piggyBankButton, () => OpenPopup(AppPopupId.PiggyBank));
            if (currencyBar != null)
            {
                Bind(currencyBar.AddButton, AppNavigator.OpenShop); // "+" -> the shared Shop popup
                currencyBar.BindTap(AppNavigator.OpenShop);         // tapping the coin label opens it too
            }

            BuildPlayGlow();
            RefreshLabels();
            LanguageManager.Changed += RefreshLabels;
        }

        private void OnDestroy()
        {
            LanguageManager.Changed -= RefreshLabels;
        }

        private void RefreshLabels()
        {
            if (shopLabel != null)
                shopLabel.text = LanguageManager.T("shop");
        }

        private void OnEnable()
        {
            fittedScreen = Vector2.zero;
            PlayEntrance();
        }

        private void OnDisable()
        {
            if (actionRow != null)
            {
                actionRow.DOKill();
                actionRow.localScale = Vector3.one;
            }
            if (playGlow != null)
                playGlow.DOKill();
        }

        private void LateUpdate()
        {
            FitPlayButton();
        }

        /// <summary>
        /// Sizes and centres Play in the space between the level board and the bottom panel. Redone only when the screen
        /// changes, and only while the board is at rest (it scales in and out with its own animation).
        /// </summary>
        private void FitPlayButton()
        {
            if (playButton == null || actionRow == null || boardFrame == null || navTile == null)
                return;
            RectTransform parent = (RectTransform)actionRow.parent;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            if (fittedScreen == screen && fittedParent == parent.rect.size)
                return;
            if (boardFrame.rect.height < 10f ||
                Mathf.Abs(boardFrame.lossyScale.y - parent.lossyScale.y) > parent.lossyScale.y * 0.002f)
                return;

            Vector3[] c = new Vector3[4];
            boardFrame.GetWorldCorners(c);
            float top = parent.InverseTransformPoint(c[0]).y - PlayGap;
            navTile.GetWorldCorners(c);
            float bottom = parent.InverseTransformPoint(c[1]).y + PlayGap;
            float height = Mathf.Clamp(top - bottom, PlayMinHeight, PlayMaxHeight);

            actionRow.DOKill();
            actionRow.localScale = Vector3.one;
            actionRow.anchorMin = new Vector2(0f, 0f);
            actionRow.anchorMax = new Vector2(1f, 0f);
            actionRow.pivot = new Vector2(0.5f, 0.5f);
            actionRow.sizeDelta = new Vector2(0f, height);
            // From the parent's bottom edge; a too-small gap grows upward, never over the bottom panel.
            float centre = Mathf.Max((top + bottom) * 0.5f, bottom + height * 0.5f);
            actionRow.anchoredPosition = new Vector2(0f, centre - parent.rect.yMin);
            playButton.sizeDelta = new Vector2(height * PlayAspect, height);
            if (playGlow != null)
                playGlow.rectTransform.sizeDelta = new Vector2(height * PlayAspect * 1.75f, height * 2.1f);

            fittedScreen = screen;
            fittedParent = parent.rect.size;
            StartPlayIdle();
        }

        /// <summary>Soft golden light behind Play, so it stays the first thing to tap.</summary>
        private void BuildPlayGlow()
        {
            if (playButton == null || playGlow != null)
                return;
            playGlow = UiKit.MakeImage("PlayGlow", playButton.parent, UiKit.SoftCircle(), new Color(1f, 0.9f, 0.5f, 0.6f));
            playGlow.raycastTarget = false;
            playGlow.rectTransform.SetAsFirstSibling();
        }

        private void StartPlayIdle()
        {
            actionRow.DOScale(1.025f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
            if (playGlow == null)
                return;
            playGlow.DOKill();
            playGlow.color = new Color(1f, 0.9f, 0.5f, 0.6f);
            playGlow.DOFade(1f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void PlayEntrance()
        {
            if (brandingRoot != null)
            {
                brandingRoot.localScale = Vector3.one * 0.86f;
                brandingRoot.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true);
            }

            if (playButton != null)
            {
                playButton.localScale = Vector3.one * 0.86f;
                playButton.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            }
        }

        
        private static void OpenPopup(AppPopupId id)
        {
            if (AppNavigator.Instance != null && AppNavigator.Instance.PopupHost != null)
                AppNavigator.Instance.PopupHost.Open(id);
        }
    }
}
