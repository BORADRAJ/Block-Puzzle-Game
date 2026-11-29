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
        public VayuPopup gameScreenPopup;
        public VayuPopup gameCompletePopup;
        public VayuPopup collectionPopup;
        public VayuPopup LevelQuitPopup;
        [Tooltip("Shown when the level timer runs out.")]
        public VayuPopup LevelFailedPopup;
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
        private LevelTimer levelTimer;
        private GameplayAds gameplayAds;
        private bool levelFailed;
        private bool isWaitingForLevelCompletionReward;
        private int rewardedLevelCompletionStage;
        private int rewardedLevelCompletionWatches; // ads watched this level (stages can be skipped)
        private static readonly float[] RewardedLevelCompletionTargets = { 0.10f, 0.30f, 0.60f, 1.00f };

        public void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            GameplaySession.Enter(); // the play area is open: App Open ads stay away until it closes
        }
        private IEnumerator Start()
        {
            // LevelManager is bootstrapped from MainMenu and survives the scene
            // transition. Wait for it rather than depending on Start order.
            while (LevelManager.Instance == null)
                yield return null;

            SetupUI();
            LevelManager.Instance.LoadCurrentLevel();
            gameScreenPopup.SetToOpen();
        }
        [ContextMenu("Unlock Next Level")]
        void TextUnlockLevel()
        {
            GameData.CurrentLevel++;
            UpdateUI();
        }
        [ContextMenu("Lock Next Level")]
        void TextLockLevel()
        {
            GameData.CurrentLevel--;
            UpdateUI();
        }
        private void SetupUI()
        {
            // Instant hide. Close() snaps alpha/scale to the open pose, then plays
            // the close animation, so GameScreen and the win panel flash before play.

            gameScreenPopup.SetToClose();
            gameCompletePopup.SetToClose();
            LevelQuitPopup.SetToClose();
            if (LevelFailedPopup != null)
                LevelFailedPopup.SetToClose();
            SetHomeButtonVisible(false);
            UpdateUI();

            if (GetComponent<GameplayQuickMenu>() == null)
                gameObject.AddComponent<GameplayQuickMenu>();
            if (GetComponent<GameplayIdleManager>() == null)
                gameObject.AddComponent<GameplayIdleManager>();

            levelTimer = GetComponent<LevelTimer>();
            if (levelTimer == null)
                levelTimer = gameObject.AddComponent<LevelTimer>();
            levelTimer.TimeUp += OnLevelTimeUp;

            gameplayAds = GetComponent<GameplayAds>();
            if (gameplayAds == null)
                gameplayAds = gameObject.AddComponent<GameplayAds>();

            GameData.Hint.AddListener(OnHintCountChanged, false);
            LevelManager.Instance.OnLevelInit.AddListener(OnLevelInit);
            LevelManager.Instance.OnLevelStart.AddListener(OnLevelStart);
            LevelManager.Instance.OnLevelCompleted.AddListener(OnLevelComplete);
            musicToggle.isOn = GameData.MusicOn.Value;
            sfxToggle.isOn = GameData.SfxOn.Value;
            vibrationToggle.isOn = GameData.VibrationOn.Value;
            musicToggle.onValueChanged.AddListener(OnMusicToggle);
            sfxToggle.onValueChanged.AddListener(OnSfxToggle);
            vibrationToggle.onValueChanged.AddListener(OnVibrationToggle);
            versionText.text = $"Version {Application.version}";
        }

        // LevelManager outlives this scene. Without this, every visit to the play
        // area would leave another listener behind on a destroyed object.
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                GameplaySession.Exit();
            }

            if (levelTimer != null)
                levelTimer.TimeUp -= OnLevelTimeUp;
            GameData.Hint.RemoveListener(OnHintCountChanged);

            if (LevelManager.Instance == null)
                return;

            LevelManager.Instance.OnLevelInit.RemoveListener(OnLevelInit);
            LevelManager.Instance.OnLevelStart.RemoveListener(OnLevelStart);
            LevelManager.Instance.OnLevelCompleted.RemoveListener(OnLevelComplete);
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
            if (playBtnText != null)
                playBtnText.text = $"Level {GameData.CurrentLevel}";
            UpdateHintUI();
            if (collectionBoardUI != null)
                collectionBoardUI.UpdateCollection(GameData.CurrentLevel);

        }
        private void OnLevelInit()
        {
            rewardedLevelCompletionStage = 0;
            rewardedLevelCompletionWatches = 0;
            if (progressRoutine != null)
            {
                StopCoroutine(progressRoutine);
                progressRoutine = null;
            }
            HideProgressNotice();
            levelFailed = false;
            levelTimer?.Stop();
            levelText.text = $"Level {GameData.GetPlayLevel()}";
            lableHardMode.SetActive(LevelManager.Instance.IsCurrentLevelHard());
            SetHomeButtonVisible(true);
        }
        private void OnLevelStart()
        {
            if (pendingNextLevelOpen)
            {
                pendingNextLevelOpen = false;
                gameScreenPopup.SetToOpen();
                nextLevelReady = true;
            }

            if (levelTimer != null)
                levelTimer.Begin(levelTimer.GetDuration(LevelManager.Instance.CurrentDifficulty));
        }

        // The timer ran out before the puzzle was finished.
        private void OnLevelTimeUp()
        {
            if (levelFailed || LevelManager.Instance == null)
                return;

            PuzzleBoard board = LevelManager.Instance.puzzleBoard;

            // The last piece is already in place and the win animation is playing.
            if (board != null && board.TotalPieceCount > 0 && board.SolvedPieceCount >= board.TotalPieceCount)
                return;

            levelFailed = true;
            HideProgressNotice();
            LevelManager.Instance.StopAutoSolve();
            if (board != null)
                board.SetEnableInput(false);

            GameManager.Instance?.ReportEvent(
                "LEVEL_FAILED_TIME_UP",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.GetPlayLevel()}" } });

            if (LevelQuitPopup != null && LevelQuitPopup.isOpen)
                LevelQuitPopup.Close();

            if (LevelFailedPopup != null)
            {
                LevelFailedPopup.transform.SetAsLastSibling();
                LevelFailedPopup.Open();
            }
            else
            {
                Debug.LogError("[CanvasUIManager] LevelFailedPopup is not assigned in the Gameplay scene.");
            }

            InterstitialAds.TryShow("level_failed");
        }

        public const int ExtraTimeAdSeconds = 10;
        public const int ExtraTimeCoinSeconds = 20;
        public const int ExtraTimeCoinCost = 250;
        private bool continuePending;

        /// <summary>Time's Up "FREE" button: plays a rewarded ad, then adds 10 seconds and resumes the level.</summary>
        public void OnContinueWithAd()
        {
            if (!levelFailed || continuePending)
                return;
            if (AdsManagerBase.Instance == null || !AdsManagerBase.Instance.IsReadyRewarded())
            {
                ShowToast("No ads available right now!");
                GameManager.Instance?.ReportEvent("NO_REWARDS_ADS_FOR_EXTRA_TIME");
                return;
            }
            continuePending = true;
            bool rewarded = false;
            bool started = AdsManagerBase.Instance.ShowRewarded(
                () => { rewarded = true; },
                () =>
                {
                    continuePending = false;
                    if (rewarded)
                    {
                        GameManager.Instance?.ReportEvent("EXTRA_TIME_BY_REWARDED_AD");
                        ContinueLevel(ExtraTimeAdSeconds);
                    }
                });
            if (!started)
            {
                continuePending = false;
                ShowToast("No ads available right now!");
            }
        }

        /// <summary>Time's Up coin button: spends 250 coins, then adds 20 seconds and resumes the level.</summary>
        public void OnContinueWithCoins()
        {
            if (!levelFailed || continuePending)
                return;
            if (!CurrencyManager.SpendCoins(ExtraTimeCoinCost))
            {
                ShowToast("Not enough coins!");
                return;
            }
            GameManager.Instance?.ReportEvent("EXTRA_TIME_BY_COINS");
            ContinueLevel(ExtraTimeCoinSeconds);
        }

        /// <summary>Closes the Time's Up popup and resumes the same level with <paramref name="seconds"/> on the clock.</summary>
        private void ContinueLevel(int seconds)
        {
            if (!levelFailed)
                return;
            levelFailed = false;
            if (LevelFailedPopup != null)
                LevelFailedPopup.Close();
            PuzzleBoard board = LevelManager.Instance != null ? LevelManager.Instance.puzzleBoard : null;
            if (board != null)
                board.SetEnableInput(true);
            if (levelTimer != null)
                levelTimer.Begin(seconds);
        }

        /// <summary>Retry button on the level-failed popup: restarts the same level and its timer.</summary>
        public void OnRetryLevel()
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_RETRY_LEVEL",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.GetPlayLevel()}" } });

            if (LevelFailedPopup != null)
                LevelFailedPopup.Close();

            levelFailed = false;
            gameplayAds?.ResetPlayTime();
            LevelManager.Instance.LoadCurrentLevel();
        }

        /// <summary>Close button on the level-failed popup: back to the home screen.</summary>
        public void OnQuitAfterFail()
        {
            if (LevelFailedPopup != null)
                LevelFailedPopup.Close();

            // The level-failed interstitial was already requested.
            QuitLevel(false);
        }

        public void OnLevelComplete()
        {
            HideProgressNotice();
            GameManager.Instance?.ReportEvent(
                "OPEN_LEVEL_COMPLETE_POPUP",
                new Dictionary<string, string>
                {
                    { "CompletedLevel", $"{LevelManager.Instance.LastCompletedPlayLevel}" }
                });
            levelTimer?.Stop();
            // The play screen stays visible behind the see-through Level Completed popup (its dim layer blocks taps);
            // LoadNextLevel snaps it closed before the next level opens it again.
            LevelCompleteRewardView reward = gameCompletePopup.GetComponent<LevelCompleteRewardView>();
            if (reward != null)
                reward.Prepare(); // the popup object stays active between levels, so refresh it on every open

            // One celebration per completion: elements start hidden and the show plays right away.
            // Re-opening the popup never replays it. No interstitial here: the next-level ad plays only after
            // the player taps NEXT (see OnNextButtonPressed), so nothing interrupts the celebration.
            LevelCompleteCelebration celebration = gameCompletePopup.GetComponent<LevelCompleteCelebration>();
            if (celebration == null)
                celebration = gameCompletePopup.gameObject.AddComponent<LevelCompleteCelebration>();
            celebration.Arm();
            gameCompletePopup.Open();
            celebration.Play();
        }

        /// <summary>Quit button on the level-quit popup.</summary>
        public void OnQuitLevel()
        {
            QuitLevel(true);
        }

        public void QuitLevel(bool showInterstitial)
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_QUIT_LEVEL",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            levelTimer?.Stop();

            // The ad covers the screen while the home screen loads behind it.
            if (showInterstitial)
                InterstitialAds.TryShow("level_exit");

            ScenceHandler.Instance.LoadScene(SceneName.MainMenu);
            LevelManager.Instance.puzzleBoard.ClearBoard();
            gameScreenPopup.Close();
            SetHomeButtonVisible(false);
            AppUI.AppNavigator.Instance?.EnableShellAndOpenHome();
        }
        public void CloseLevelQuit()
        {
            LevelQuitPopup.Close();
        }

        /// <summary>Home button on the Level Completed popup: progress is already saved, so go straight home.</summary>
        public void OnBackHomeAfterWin()
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_HOME_AFTER_WIN",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });
            GameData.Flush();
            gameCompletePopup.Close();
            SetHomeButtonVisible(false);
            ScenceHandler.Instance.LoadScene(SceneName.MainMenu);
        }

        public void OnBackHomeScreen()
        {
            // The settings Home button leaves the active level; it must use the
            // Gameplay scene's quit-level confirmation, not the application exit
            // popup owned by the MainMenu AppShell.
            if (LevelQuitPopup == null)
            {
                Debug.LogError("[CanvasUIManager] LevelQuitPopup is not assigned in the Gameplay scene.");
                return;
            }

            GameManager.Instance?.ReportEvent(
                "EXIT_LEVEL_TO_HOME",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });

            if (!LevelQuitPopup.isOpen && !LevelQuitPopup.isPlaying)
                LevelQuitPopup.Open();
        }

        // Set while the next level is being generated behind the loading screen.
        private bool pendingNextLevelOpen;
        private bool nextLevelReady;

        /// <summary>NEXT button on the Level Completed popup (the scene's button calls this).</summary>
        public void OnContinue() => OnNextButtonPressed();

        /// <summary>
        /// NEXT: loading screen -> interstitial (if available and eligible) -> next level. A second tap while the
        /// transition runs is ignored, so one transition can show at most one ad.
        /// </summary>
        public void OnNextButtonPressed()
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_CONTINUE_AFTER_WIN",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.CurrentLevel}" } });

            // Progress was saved by LevelManager.CompleteLevel; flush it before anything else happens.
            GameData.Flush();

            // NEXT goes to the next level behind the animated loading screen. Once the screen covers the popup,
            // the interstitial plays (if eligible); the level is built after it closes. A second tap while a
            // transition is running is ignored (RunBehindLoading refuses while busy).
            bool nextLevelExists = LevelManager.Instance != null &&
                                   LevelManager.Instance.HasLevel(GameData.GetPlayLevel());
            if (ScenceHandler.Instance != null && nextLevelExists)
            {
                if (ScenceHandler.Instance.IsLoading)
                    return;
                ScenceHandler.Instance.RunBehindLoading(
                    LoadingKind.NextLevel,
                    LoadNextLevel,
                    () => nextLevelReady,
                    beforeWork: ShowInterstitialIfEligible);
                return;
            }

            // No further level (or no scene handler): fall back to the level-selection screen.
            ScenceHandler.Instance.LoadScene(SceneName.MainMenu);
            gameCompletePopup.Close();
            SetHomeButtonVisible(false);
            LevelManager.Instance.puzzleBoard.ClearBoard();
            AppUI.AppNavigator.Instance?.EnableShellAndOpenHome();
        }

        /// <summary>
        /// Runs behind the NEXT loading screen. Shows an interstitial only if one is loaded and the frequency cap
        /// allows it; otherwise ends at once. Always ends, even if the ad never reports closing.
        /// </summary>
        private IEnumerator ShowInterstitialIfEligible()
        {
            return InterstitialAds.ShowAndWait("next_level");
        }

        private void LoadNextLevel()
        {
            // The loading screen is fully opaque here, so the finished board is never visible again.
            nextLevelReady = false;
            pendingNextLevelOpen = true;
            levelFailed = false;
            gameCompletePopup.SetToClose();
            gameScreenPopup.SetToClose();
            SetHomeButtonVisible(false);
            LevelManager.Instance.puzzleBoard.ClearBoard();
            gameplayAds?.ResetPlayTime();
            LevelManager.Instance.LoadCurrentLevel();
        }
        // Boosters already saved whose collection animation has not reached the button yet.
        private int boostersInFlight;

        private void OnHintCountChanged(int _) => UpdateHintUI();

        private void UpdateHintUI()
        {
            int hintCount = Mathf.Max(0, GameData.Hint.Value - boostersInFlight);
            GameplayReferenceSkin skin = GetComponent<GameplayReferenceSkin>();
            if (skin != null)
                skin.SetBoosterCount(hintCount);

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
        public void OnHintClick() => OnBoosterClick(false);

        /// <summary>The wand button. It shares the Hint inventory; only its slot and icon differ.</summary>
        public void OnMagicHintClick() => OnBoosterClick(true);

        private void OnBoosterClick(bool magic)
        {
            if (GameData.Hint.Value > 0)
            {
                ShowHint();
                return;
            }

            if (AdsManagerBase.Instance == null || AdsManagerBase.IsFullscreenAdShowing)
                return;
            if (!AdsManagerBase.Instance.IsReadyRewarded())
            {
                ShowToast("No ads available right now!");
                GameManager.Instance?.ReportEvent("NO_REWARDS_ADS_FOR_HINT");
                return;
            }

            // One flag per ad: repeated reward callbacks of the same ad grant (and animate) only once.
            bool granted = false;
            bool started = AdsManagerBase.Instance.ShowRewarded(
                () =>
                {
                    if (granted)
                        return;
                    granted = true;
                    GrantBooster(magic);
                },
                () =>
                {
                    if (!granted && this != null)
                        ShowToast("Watch the full video to get a booster.");
                });
            if (!started)
                ShowToast("No ads available right now!");
        }

        /// <summary>Adds exactly one booster to the saved inventory, then shows it being collected.</summary>
        private void GrantBooster(bool magic)
        {
            GameManager.Instance?.ReportEvent("GET_HINT_BY_REWARDS_ADS");
            bool animate = this != null && isActiveAndEnabled;
            if (animate)
                boostersInFlight++; // the button shows the new quantity when the booster lands on it
            GameData.Hint.Value++;
            GameData.Flush();
            if (animate)
                StartCoroutine(PlayBoosterCollection(magic));
        }

        private IEnumerator PlayBoosterCollection(bool magic)
        {
            // The reward arrives while the ad still covers the screen.
            while (AdsManagerBase.IsFullscreenAdShowing)
                yield return null;
            yield return new WaitForSecondsRealtime(0.15f);

            GameplayReferenceSkin skin = GetComponent<GameplayReferenceSkin>();
            BoosterCollectionFX.Play(
                skin != null ? skin.BoosterIcon(magic) : BoosterCollectionFX.HintIcon,
                magic ? "MAGIC HINT" : "HINT", 1,
                skin != null ? skin.BoosterSlot(magic) : null,
                skin != null ? skin.BoardFrame : null,
                () =>
                {
                    if (this == null)
                        return;
                    boostersInFlight = Mathf.Max(0, boostersInFlight - 1);
                    UpdateHintUI();
                });
        }

        /// <summary>
        /// Completes the active level only after the ad provider confirms a
        /// reward. Opening, closing, or partially watching an ad never grants
        /// level progress.
        /// </summary>
        public void OnCompleteLevelByRewardedAd()
        {
            if (isWaitingForLevelCompletionReward)
                return;

            // A reward earned while the last one is still placing pieces could not add any.
            if (LevelManager.Instance != null && LevelManager.Instance.IsAutoSolving)
                return;

            if (rewardedLevelCompletionStage >= RewardedLevelCompletionTargets.Length)
            {
                ShowToast("The puzzle is already being completed.");
                return;
            }

            if (LevelManager.Instance == null || AdsManagerBase.Instance == null ||
                !AdsManagerBase.Instance.IsReadyRewarded())
            {
                ShowToast("No ads available right now!");
                GameManager.Instance?.ReportEvent("NO_REWARDS_ADS_FOR_LEVEL_COMPLETE");
                return;
            }

            isWaitingForLevelCompletionReward = true;
            if (!AdsManagerBase.Instance.ShowRewarded(
                    OnLevelCompletionRewardEarned,
                    OnLevelCompletionRewardAdClosed))
            {
                isWaitingForLevelCompletionReward = false;
                ShowToast("No ads available right now!");
                return;
            }

            GameManager.Instance?.ReportEvent(
                "WATCH_REWARDS_ADS_FOR_LEVEL_COMPLETE",
                new Dictionary<string, string> { { "CurrentLevel", $"{GameData.GetPlayLevel()}" } });
        }

        private void OnLevelCompletionRewardEarned()
        {
            if (!isWaitingForLevelCompletionReward)
                return;

            isWaitingForLevelCompletionReward = false;
            LevelManager level = LevelManager.Instance;
            PuzzleBoard board = level != null ? level.puzzleBoard : null;
            int total = board != null ? board.TotalPieceCount : 0;
            int solvedBefore = total > 0 ? board.SolvedPieceCount : 0;

            // Targets the board has already reached would add nothing: use the next one that does.
            while (total > 0 && rewardedLevelCompletionStage < RewardedLevelCompletionTargets.Length - 1 &&
                Mathf.CeilToInt(total * RewardedLevelCompletionTargets[rewardedLevelCompletionStage]) <= solvedBefore)
                rewardedLevelCompletionStage++;

            float targetPercent = RewardedLevelCompletionTargets[rewardedLevelCompletionStage];
            rewardedLevelCompletionStage++;
            rewardedLevelCompletionWatches++;
            GameManager.Instance?.ReportEvent(
                "COMPLETE_LEVEL_PERCENT_BY_REWARDS_ADS",
                new Dictionary<string, string>
                {
                    { "CurrentLevel", $"{GameData.GetPlayLevel()}" },
                    { "WatchNumber", $"{rewardedLevelCompletionWatches}" },
                    { "TargetPercent", $"{targetPercent:P0}" }
                });

            // Every completed ad moves the board to its next cumulative target above the current completion:
            // 10%, 30%, 60%, then 100%.
            level?.SolveCurrentLevelToPercent(targetPercent, 0.15f);
            if (total == 0)
                return;

            if (progressRoutine != null)
                StopCoroutine(progressRoutine);
            progressRoutine = StartCoroutine(ShowProgressWhenReady(board, solvedBefore, targetPercent));
        }

        private Coroutine progressRoutine;
        private PuzzleProgressNotice progressNotice;

        /// <summary>
        /// The reward arrives while the ad still covers the screen. Waits for the ad to close and the pieces to be
        /// placed, then shows what the board really gained. Started only by an earned reward.
        /// </summary>
        private IEnumerator ShowProgressWhenReady(PuzzleBoard board, int solvedBefore, float targetPercent)
        {
            while (AdsManagerBase.IsFullscreenAdShowing)
                yield return null;
            float giveUpAt = Time.unscaledTime + 10f;
            while (LevelManager.Instance != null && LevelManager.Instance.IsAutoSolving && Time.unscaledTime < giveUpAt)
                yield return null;

            progressRoutine = null;
            int total = board != null ? board.TotalPieceCount : 0;
            int solved = total > 0 ? board.SolvedPieceCount : 0;
            // A finished puzzle goes straight to its Level Completed celebration.
            if (total == 0 || solved >= total || levelFailed || toastView == null)
                yield break;

            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
                toastCoroutine = null;
            }
            DOTween.Kill(toastView);
            toastView.alpha = 0f;

            if (progressNotice == null && !toastView.TryGetComponent(out progressNotice))
                progressNotice = toastView.gameObject.AddComponent<PuzzleProgressNotice>();
            GameplayReferenceSkin skin = GetComponent<GameplayReferenceSkin>();
            progressNotice.Show((float)solvedBefore / total, (float)solved / total, targetPercent,
                skin != null ? skin.BoardFrame : null);
        }

        /// <summary>Takes the progress notice away when a popup or another message needs the screen.</summary>
        private void HideProgressNotice()
        {
            if (progressNotice != null)
                progressNotice.Hide();
        }

        private void OnLevelCompletionRewardAdClosed()
        {
            if (!isWaitingForLevelCompletionReward)
                return;

            isWaitingForLevelCompletionReward = false;
            ShowToast("Watch the full video to complete this level.");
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
            HideProgressNotice();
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
    }
}
