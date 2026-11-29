using JigsawPuzzleGame.AppUI;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Watches for a player who has stopped playing and asks "ARE YOU STILL THERE?".
    ///
    /// The idle clock runs only while a level is really in play: the level countdown is running and not paused, the
    /// board takes input, and nothing else is on screen (another popup, the quick menu, a full-screen or countdown ad,
    /// a loading screen, auto-solve, the win or time-up sequence). Whenever any of that is true, and on every touch,
    /// click, key press or piece drag, the clock starts again from zero, so leaving an ad or a popup, or returning
    /// from the background, always gives the player a full threshold. It is independent of the level countdown.
    ///
    /// While the popup is open the level countdown is paused and the board ignores input; YES, the close button and
    /// Back all dismiss it and the level carries on from exactly where it was.
    ///
    /// Input is read by polling the legacy Input Manager once per frame (the project's input handler); no listeners
    /// are added to the board or the buttons, and nothing is allocated per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameplayIdleManager : MonoBehaviour
    {
        public const float MinThresholdSeconds = 40f;
        public const float MaxThresholdSeconds = 50f;
        public const float DefaultThresholdSeconds = 45f;

        // A frame longer than this (a hitch, or the first frame back from the background) adds no more than this.
        private const float MaxFrameStep = 1f;
        // Taps on the popup are ignored this long after it opens, so a finger landing just then does not dismiss it.
        private const float IgnoreTapsAfterOpen = 0.3f;

        [Tooltip("Seconds without player input before the popup opens (40-50).")]
        [SerializeField, Range(MinThresholdSeconds, MaxThresholdSeconds)]
        private float idleThresholdSeconds = DefaultThresholdSeconds;

        public static GameplayIdleManager Instance { get; private set; }

        /// <summary>True while the "ARE YOU STILL THERE?" popup is on screen.</summary>
        public static bool IsPopupOpen { get; private set; }

        /// <summary>Frame the popup last closed on, so Back handlers ignore the key press that closed it.</summary>
        public static int ClosedFrame { get; private set; } = -1;

        public float IdleThresholdSeconds
        {
            get { return idleThresholdSeconds; }
            set { idleThresholdSeconds = Mathf.Clamp(value, MinThresholdSeconds, MaxThresholdSeconds); }
        }

        /// <summary>Seconds of idle play counted so far.</summary>
        public float IdleSeconds { get { return idleSeconds; } }

        private CanvasUIManager manager;
        private LevelTimer levelTimer;
        private GameplayAds gameplayAds;

        private float idleSeconds;
        private float openedAt;
        private bool timerPaused;
        private bool restoreInput;
        private PuzzleBoard pausedBoard;

        private GameObject popupRoot;
        private TextMeshProUGUI titleLabel;
        private TextMeshProUGUI messageLabel;
        private TextMeshProUGUI yesLabel;

        /// <summary>Starts the idle count again. Any system may call it for player activity polling cannot see.</summary>
        public static void ReportActivity()
        {
            if (Instance != null)
                Instance.idleSeconds = 0f;
        }

        private void Awake()
        {
            Instance = this;
            idleThresholdSeconds = Mathf.Clamp(idleThresholdSeconds, MinThresholdSeconds, MaxThresholdSeconds);
        }

        private void Start()
        {
            manager = GetComponent<CanvasUIManager>();
            levelTimer = GetComponent<LevelTimer>();
            gameplayAds = GetComponent<GameplayAds>();
        }

        private void OnDestroy()
        {
            if (IsPopupOpen)
                Dismiss(false);
            if (Instance == this)
                Instance = null;
        }

        // Going to the background or coming back is not player activity, but it must never open the popup on return.
        private void OnApplicationPause(bool paused)
        {
            idleSeconds = 0f;
        }

        private void OnApplicationFocus(bool focused)
        {
            idleSeconds = 0f;
        }

        private void Update()
        {
            if (IsPopupOpen)
            {
                // Android Back closes it like the close button.
                if (Input.GetKeyDown(KeyCode.Escape))
                    Dismiss(true);
                return;
            }

            if (levelTimer == null)
                levelTimer = GetComponent<LevelTimer>();
            if (gameplayAds == null)
                gameplayAds = GetComponent<GameplayAds>();

            if (HasPlayerInput() || IsSuspended())
            {
                idleSeconds = 0f;
                return;
            }

            idleSeconds += Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep);
            if (idleSeconds >= idleThresholdSeconds)
                Show();
        }

        // ------------------------------------------------------------------ activity

        private static bool HasPlayerInput()
        {
            // Any finger on the screen: taps, holds, drags and touch movement all count while it is down.
            if (Input.touchCount > 0)
                return true;
            // Editor and mouse: a held button covers clicks and drags.
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))
                return true;
            if (Input.anyKeyDown)
                return true;
            if (Input.mouseScrollDelta.sqrMagnitude > 0f)
                return true;

            // A piece still held (its release may not have arrived yet) is never idle.
            LevelManager level = LevelManager.Instance;
            return level != null && level.puzzleBoard != null && level.puzzleBoard.IsDraggingPiece;
        }

        /// <summary>True when the level is not in free play, so idle time must not be counted.</summary>
        private bool IsSuspended()
        {
            if (Time.timeScale <= 0f)
                return true;

            // Rewarded, interstitial and App Open ads, and the play-time "Ad is loading" countdown.
            if (AdsManagerBase.IsFullscreenAdShowing)
                return true;
            if (gameplayAds != null && gameplayAds.IsShowingAd)
                return true;

            LevelManager level = LevelManager.Instance;
            if (level == null || level.IsAutoSolving)
                return true;

            PuzzleBoard board = level.puzzleBoard;
            if (board == null || !board.enableInput)
                return true; // between levels, hints and auto-solve placing pieces, win or time-up

            int total = board.TotalPieceCount;
            if (total == 0 || board.SolvedPieceCount >= total)
                return true; // the level-complete celebration

            // Win, time-up and level start, plus anything that pauses the game (quick menu, ad countdown).
            if (levelTimer == null || !levelTimer.IsRunning || levelTimer.IsPaused)
                return true;

            if (ScenceHandler.Instance != null && ScenceHandler.Instance.IsLoading)
                return true;

            return IsAnotherPopupOpen();
        }

        private bool IsAnotherPopupOpen()
        {
            if (GameplayQuickMenu.IsOpen || GameExit.BlocksBackgroundInput)
                return true;
            if (SettingsPopupController.IsOpen || RateUsPopup.IsOpen)
                return true;

            AppNavigator navigator = AppNavigator.Instance;
            AppPopupHost host = navigator != null ? navigator.PopupHost : null;
            if (host != null && host.isActiveAndEnabled && host.HasOpenPopup)
                return true;

            if (manager != null)
            {
                if (IsShowing(manager.LevelQuitPopup) || IsShowing(manager.LevelFailedPopup) ||
                    IsShowing(manager.gameCompletePopup) || IsShowing(manager.collectionPopup))
                    return true;
            }

            // Any other VayuPopup opened on top of the play screen. The play screen itself is a VayuPopup too.
            VayuPopupManager popups = VayuPopupManager.intance;
            if (popups.openPopupList != null)
            {
                VayuPopup playScreen = manager != null ? manager.gameScreenPopup : null;
                for (int i = 0; i < popups.openPopupList.Count; i++)
                {
                    VayuPopup popup = popups.openPopupList[i];
                    if (popup != playScreen && IsShowing(popup))
                        return true;
                }
            }
            return false;
        }

        private static bool IsShowing(VayuPopup popup)
        {
            return popup != null && popup.isActiveAndEnabled && (popup.isOpen || popup.isPlaying);
        }

        // ------------------------------------------------------------------ popup

        private void Show()
        {
            if (IsPopupOpen)
                return;

            LevelManager level = LevelManager.Instance;
            PuzzleBoard board = level != null ? level.puzzleBoard : null;
            if (board == null || levelTimer == null)
                return;

            EnsurePopup();
            if (popupRoot == null)
                return;
            RefreshTexts();

            // Freeze the level exactly as it is: no countdown, no piece or booster input.
            pausedBoard = board;
            restoreInput = board.enableInput;
            board.SetEnableInput(false);
            levelTimer.Pause();
            timerPaused = true;

            IsPopupOpen = true;
            openedAt = Time.unscaledTime;
            popupRoot.transform.SetAsLastSibling();
            popupRoot.SetActive(true);
            UIAudioManager.PlayPopupOpen();

            Debug.Log("[GameplayIdle] Player idle for " + idleThresholdSeconds.ToString("0") + "s: showing ARE YOU STILL THERE?");
            GameManager.Instance?.ReportEvent("IDLE_POPUP_SHOWN");
        }

        private void OnYesClicked()
        {
            if (Time.unscaledTime - openedAt < IgnoreTapsAfterOpen)
                return;
            Dismiss(true);
        }

        private void OnCloseClicked()
        {
            if (Time.unscaledTime - openedAt < IgnoreTapsAfterOpen)
                return;
            Dismiss(true);
        }

        /// <summary>Closes the popup and resumes the level from the same state.</summary>
        private void Dismiss(bool playSound)
        {
            if (!IsPopupOpen)
                return;

            IsPopupOpen = false;
            ClosedFrame = Time.frameCount;
            idleSeconds = 0f;

            if (popupRoot != null)
                popupRoot.SetActive(false);

            if (timerPaused && levelTimer != null)
                levelTimer.Resume();
            timerPaused = false;

            if (restoreInput && pausedBoard != null)
                pausedBoard.SetEnableInput(true);
            restoreInput = false;
            pausedBoard = null;

            if (playSound)
                UIAudioManager.PlayPopupClose();
        }

        private void RefreshTexts()
        {
            titleLabel.text = LanguageManager.T("idle_title");
            messageLabel.text = LanguageManager.T("idle_message");
            yesLabel.text = LanguageManager.T("idle_yes");
        }

        // ------------------------------------------------------------------ building

        private void EnsurePopup()
        {
            if (popupRoot != null)
                return;

            // Full-screen blocker on the play-screen canvas: nothing behind it takes a tap.
            popupRoot = new GameObject("IdleCheckPopup", typeof(RectTransform), typeof(Image));
            popupRoot.layer = gameObject.layer;
            popupRoot.transform.SetParent(transform, false);
            UiKit.Stretch((RectTransform)popupRoot.transform);
            Image blocker = popupRoot.GetComponent<Image>();
            blocker.color = Color.clear;
            blocker.raycastTarget = true;

            // The card is laid out inside the safe area; the dim reaches past it to the screen edges.
            GameObject safe = new GameObject("SafeArea", typeof(RectTransform), typeof(Image));
            safe.layer = gameObject.layer;
            safe.transform.SetParent(popupRoot.transform, false);
            safe.AddComponent<SafeAreaFitter>();

            const float width = 960f;
            const float height = 790f;
            RectTransform panel = RuntimePopupKit.BuildFrame(safe.transform, "ARE YOU STILL THERE?", width, height, OnCloseClicked);
            titleLabel = panel.Find("TitlePlaque/Title").GetComponent<TextMeshProUGUI>();

            // A little darker than the menu popups: the board stays visible but clearly out of play.
            Transform dim = safe.transform.Find("Dim");
            if (dim != null)
                dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f);

            // The same stopwatch the level timer and the Playtime Bonus popup use.
            Image watch = UiKit.MakeImage("Stopwatch", panel, UiKit.LoadSprite("UI/GameplayPurple/stopwatch"), Color.white);
            watch.preserveAspect = true;
            RuntimePopupKit.FromTop(watch.rectTransform, 0f, 250f, 220f, 230f);

            messageLabel = RuntimePopupKit.InkText("Message", panel, "Are you still there?", 84f, TextAlignmentOptions.Center);
            RuntimePopupKit.FromTop(messageLabel.rectTransform, 0f, 435f, 840f, 110f);

            Button yes = MakeYesButton(panel);
            yes.onClick.AddListener(OnYesClicked);

            // The close button BuildFrame made calls OnCloseClicked; the panel face swallows taps on itself.
            RuntimePopupKit.AddEntrance(panel);
            popupRoot.SetActive(false);
        }

        private Button MakeYesButton(RectTransform panel)
        {
            Sprite green = UiKit.LoadSprite("UI/GameplayPurple/btn_green_crisp");
            Image face = UiKit.MakeImage("Yes", panel, green, Color.white, true);
            face.type = Image.Type.Sliced;
            RuntimePopupKit.FromTop(face.rectTransform, 0f, 620f, 620f, 180f);

            Button button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.ColorTint;

            yesLabel = RuntimePopupKit.ButtonLabel(face.rectTransform, "YES", 110f);
            UiKit.Box(yesLabel.rectTransform, 0.08f, 0.16f, 0.92f, 0.94f);
            return button;
        }
    }
}
