using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using JigsawPuzzleGame;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace JigsawPuzzleGame
{
    public class CanvasUIManager : MonoBehaviour
    {
        public static CanvasUIManager Instance { get; private set; }
        public LoadingManager loadingManager;
        public VayuPopup homeScreenPopup;
        public VayuPopup gameScreenPopup;
        public VayuPopup gameCompletePopup;
        public VayuPopup collectionPopup;
        public LevelBoardUI levelBoardUI;
        public CollectionBoardUI collectionBoardUI;
        public TextMeshProUGUI playBtnText;

        [Header("GameScene Panel")]
        public TextMeshProUGUI levelText;
        public Button hintBtn;
        public TextMeshProUGUI hintCountLbl;
        public Image hintAdsIcon;
        public GameObject lableHardMode;
        public FeedbackAnimation feedbackAnimation;
        [Header("Setting Panel")]
        public Toggle musicToggle;
        public Toggle sfxToggle;
        public Toggle vibrationToggle;
        public GameObject btnHomeObject;
        [SerializeField] private string privacyPolicyUrl = "";
        [SerializeField] private TextMeshProUGUI versionText;

        [Header("Toast Panel")]
        public CanvasGroup toastView;
        public TextMeshProUGUI toastLbl;
        private Coroutine toastCoroutine;
        private const float toastAnimTime = .5f;
        private float lastInterstitialTime = -999f;

        public void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        public IEnumerator Start()
        {
            SetupUI();

            bool homeIsOn = homeScreenPopup != null && homeScreenPopup.gameObject.activeInHierarchy;
            if (!homeIsOn)
            {
                // Home and the loading cover are off, so a wait would leave the
                // camera background on screen before the game UI appears.
                gameScreenPopup.SetToOpen();
                levelBoardUI.UpdateLevelBoard(GameData.CurrentLevel);
                LevelManager.Instance.LoadCurrentLevel();
                yield break;
            }

            if (loadingManager != null && loadingManager.gameObject.activeInHierarchy)
                loadingManager.Show(true);

            yield return new WaitForSeconds(1f);

            if (loadingManager != null && loadingManager.gameObject.activeInHierarchy)
                loadingManager.Hide(true);

            levelBoardUI.UpdateLevelBoard(GameData.CurrentLevel);
            LevelManager.Instance.LoadCurrentLevel();
            homeScreenPopup.Close();
            gameScreenPopup.SetToOpen();
        }
        [ContextMenu("Unlock Next Level")]
        void TextUnlockLevel()
        {
            GameData.CurrentLevel++;
            UpdateUI();
            levelBoardUI.UpdateLevelBoard(GameData.CurrentLevel);
        }
        [ContextMenu("Lock Next Level")]
        void TextLockLevel()
        {
            GameData.CurrentLevel--;
            UpdateUI();
            levelBoardUI.UpdateLevelBoard(GameData.CurrentLevel);
        }
        private void SetupUI()
        {
            // Instant hide. Close() snaps alpha/scale to the open pose, then plays
            // the close animation, so GameScreen and the win panel flash before play.
            if (homeScreenPopup != null && homeScreenPopup.gameObject.activeInHierarchy)
                homeScreenPopup.SetToOpen();
            else
                homeScreenPopup?.SetToClose();

            gameScreenPopup.SetToClose();
            gameCompletePopup.SetToClose();
            SetHomeButtonVisible(false);
            UpdateUI();
            LevelManager.Instance.OnLevelInit.RemoveListener(OnLevelInit);
            LevelManager.Instance.OnLevelInit.AddListener(OnLevelInit);
            LevelManager.Instance.OnLevelCompleted.AddListener(OnLevelComplete);
            musicToggle.isOn = GameData.MusicOn.Value;
            sfxToggle.isOn = GameData.SfxOn.Value;
            vibrationToggle.isOn = GameData.VibrationOn.Value;
            musicToggle.onValueChanged.AddListener(OnMusicToggle);
            sfxToggle.onValueChanged.AddListener(OnSfxToggle);
            vibrationToggle.onValueChanged.AddListener(OnVibrationToggle);
            versionText.text = $"Version {Application.version}";
        }
        public void PlayLevel()
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_PLAY_LEVEL",
                new Dictionary<string, string>
                {
                    { "CurrentLevel", $"{GameData.GetPlayLevel()}" },
                    { "SavedCurrentLevel", $"{GameData.CurrentLevel}" }
                });
            LevelManager.Instance.LoadCurrentLevel();
            homeScreenPopup.Close();
            gameScreenPopup.Open();

        }
        private void SetHomeButtonVisible(bool visible)
        {
            if (btnHomeObject != null)
            {
                btnHomeObject.SetActive(visible);
            }
        }
        public void UpdateUI()
        {
            playBtnText.text = $"Level {GameData.CurrentLevel}";
            UpdateHintUI(GameData.Hint.Value);
            collectionBoardUI.UpdateCollection(GameData.CurrentLevel);

        }
        private void OnLevelInit()
        {
            levelText.text = $"Level {GameData.GetPlayLevel()}";
            lableHardMode.SetActive(LevelManager.Instance.IsCurrentLevelHard());
            SetHomeButtonVisible(true);
        }
        public void OnLevelComplete()
        {
            GameManager.Instance?.ReportEvent(
                "OPEN_LEVEL_COMPLETE_POPUP",
                new Dictionary<string, string>
                {
                    { "CompletedLevel", $"{LevelManager.Instance.LastCompletedPlayLevel}" }
                });
            gameScreenPopup.Close();
            gameCompletePopup.Open();
            TryShowInterstitial(GameData.CurrentLevel - 1);
        }
        public void OnBackHomeScreen()
        {
            GameManager.Instance?.ReportEvent(
                "EXIT_LEVEL_TO_HOME",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            ScenceHandler.Instance.LoadScene(SceneName.MainMenu);
            LevelManager.Instance.puzzleBoard.ClearBoard();
            homeScreenPopup.Open();
            gameScreenPopup.Close();
            SetHomeButtonVisible(false);
            AppUI.AppNavigator.Instance?.EnableShellAndOpenHome();
        }

        public void OnContinue()
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_CONTINUE_AFTER_WIN",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            ScenceHandler.Instance.LoadScene(SceneName.MainMenu);
            homeScreenPopup.Open();
            gameCompletePopup.Close();
            SetHomeButtonVisible(false);
            LevelManager.Instance.puzzleBoard.ClearBoard();
            levelBoardUI.UpdateLevelBoard(GameData.CurrentLevel, 0.5f);
            AppUI.AppNavigator.Instance?.EnableShellAndOpenHome();
        }
        private void UpdateHintUI(int hintCount)
        {
            if (hintCount > 0)
            {
                hintCountLbl.text = $"{hintCount}";
                hintAdsIcon.enabled = false;
            }
            else
            {
                hintCountLbl.text = $"";
                hintAdsIcon.enabled = true;
            }
        }
        public void OnHintClick()
        {
            if (GameData.Hint.Value > 0)
            {
                ShowHint();
            }
            else
            {
                if (AdsManagerBase.Instance == null)
                    return;
                if (!AdsManagerBase.Instance.IsReadyRewarded())
                {
                    ShowToast("No ads available right now!");
                    GameManager.Instance.ReportEvent("NO_REWARDS_ADS_FOR_HINT");
                    return;
                }
                AdsManagerBase.Instance.ShowRewarded(() =>
                {
                    GameManager.Instance.ReportEvent("GET_HINT_BY_REWARDS_ADS");
                    GameData.Hint.Value++;
                    ShowHint();
                });
            }
        }
        private void ShowHint()
        {
            GameManager.Instance.ReportEvent(
               "SHOW_HINT",
               new Dictionary<string, string> {
                    { "CurrentLevel", $"{GameData.CurrentLevel}"},
                    { "HintCount", $"{GameData.Hint.Value}"
                 } }
               );
            if (LevelManager.Instance.TryShowHint())
            {
                Debug.Log("Hint Used!");
                GameData.Hint.Value--;
                UpdateHintUI(GameData.Hint.Value);
            }
            else
            {
                ShowToast("No more hints can be used in this level!");
            }

        }
        private void OnMusicToggle(bool value)
        {
            GameData.MusicOn.Value = value;
            GameManager.Instance.ReportEvent(
                "CLICK_MUSIC_TOGGLE",
                new Dictionary<string, string>() { { "MusicOn", $"{value}" } }
                );
        }

        private void OnSfxToggle(bool value)
        {
            GameData.SfxOn.Value = value;
            GameManager.Instance.ReportEvent(
                "CLICK_SFX_TOGGLE",
                new Dictionary<string, string>() { { "SfxOn", $"{value}" } }
                );
        }

        private void OnVibrationToggle(bool value)
        {
            GameData.VibrationOn.Value = value;
            GameManager.Instance.ReportEvent(
                "CLICK_VIBRATION_TOGGLE",
                new Dictionary<string, string>() { { "VibrationOn", $"{value}" } }
                );
        }

        public void ShowToast(string msg, float time = 2.5f, bool playSound = true)
        {

            if (toastCoroutine != null)
                StopCoroutine(toastCoroutine);
            toastCoroutine = StartCoroutine(ShowingToastAnimation(msg, time, playSound));
        }
        private IEnumerator ShowingToastAnimation(string msg, float showTime = 1.5f, bool playSound = true)
        {
            Debug.Log("Toast : " + msg);
            toastLbl.text = msg.WrapText(35);
            DOTween.Kill(toastView);
            toastView.alpha = 0;
            yield return new WaitForSecondsRealtime(.1f);
            var size = toastView.GetComponent<RectTransform>().sizeDelta;

            toastView.DOFade(1f, toastAnimTime * 0.5f).SetEase(Ease.InOutBack).SetUpdate(true); // ignore time scale
            yield return new WaitForSecondsRealtime(showTime + toastAnimTime);
            toastView.DOFade(0f, toastAnimTime * 0.5f).SetEase(Ease.InOutBack).SetUpdate(true); toastCoroutine = null;
        }
        public void PlayGoodMatchFeedback()
        {
            feedbackAnimation.PlayFeedbackAnimation();
        }
        public void OpenCollectionPopup()
        {
            GameManager.Instance?.ReportEvent(
                "OPEN_COLLECTION_POPUP",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            collectionPopup.Open();
        }

        public void OnPrivacyPolicyClick()
        {
            GameManager.Instance?.ReportEvent("CLICK_PRIVACY_POLICY");
            OpenExternalUrl(privacyPolicyUrl, "Privacy Policy URL is not set.");
        }
        private void OpenExternalUrl(string url, string missingUrlMessage)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                ShowToast(missingUrlMessage, 2f, false);
                GameManager.Instance?.ReportEvent("OPEN_URL_FAILED_EMPTY");
                return;
            }

            GameManager.Instance?.ReportEvent(
                "OPEN_URL",
                new Dictionary<string, string> { { "Url", url } });
            Application.OpenURL(url);
        }
        private void TryShowInterstitial(int completedLevelNo)
        {
            if (completedLevelNo <= GameData.NoInterstitialAdsFirstLevelCount)
            {
                GameManager.Instance?.ReportEvent(
                    "INTERSTITIAL_SKIPPED_EARLY_LEVEL",
                    new Dictionary<string, string> { { "CompletedLevel", $"{completedLevelNo}" } });
                return;
            }
            if (completedLevelNo % GameData.ShowInterstitialAdsParLevelCount != 0)
            {
                GameManager.Instance?.ReportEvent(
                    "INTERSTITIAL_SKIPPED_INTERVAL",
                    new Dictionary<string, string> { { "CompletedLevel", $"{completedLevelNo}" } });
                return;
            }

            int gamesAfterNoAds = completedLevelNo - GameData.NoInterstitialAdsFirstLevelCount;
            float remainCoolDownTime = GameData.InterstitialCooldown - (Time.time - lastInterstitialTime);
            Debug.Log($"remain coolDownTime : {remainCoolDownTime}");
            // Cooldown check
            if (remainCoolDownTime > 0)
            {
                GameManager.Instance?.ReportEvent(
                    "INTERSTITIAL_SKIPPED_COOLDOWN",
                    new Dictionary<string, string>
                    {
                        { "CompletedLevel", $"{completedLevelNo}" },
                        { "RemainCooldown", $"{remainCoolDownTime:F2}" }
                    });
                return;
            }

            if (AdsManagerBase.Instance == null)
            {
                GameManager.Instance?.ReportEvent(
                    "INTERSTITIAL_NOT_AVAILABLE",
                    new Dictionary<string, string> { { "CompletedLevel", $"{completedLevelNo}" } });
                return;
            }

            if (AdsManagerBase.Instance.IsReadyInterstitial())
            {
                AdsManagerBase.Instance.ShowInterstitial();
                lastInterstitialTime = Time.time; // store last show time
                GameManager.Instance?.ReportEvent(
                    "INTERSTITIAL_SHOWN",
                    new Dictionary<string, string>
                    {
                        { "CompletedLevel", $"{completedLevelNo}" },
                        { "GamesAfterNoAds", $"{gamesAfterNoAds}" }
                    });
            }
            else
            {
                GameManager.Instance?.ReportEvent(
                    "INTERSTITIAL_NOT_READY",
                    new Dictionary<string, string>
                    {
                        { "CompletedLevel", $"{completedLevelNo}" },
                        { "GamesAfterNoAds", $"{gamesAfterNoAds}" }
                    });
            }
        }
    }
}
