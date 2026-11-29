using System.Collections;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Ads that belong to the play area only:
    /// - the banner ad shows only on the play screen: visible while this object is enabled, hidden otherwise
    ///   (home and the other app screens show no banner);
    /// - after a set amount of play time, the player's next match shows an
    ///   "Ad is loading" countdown followed by an interstitial.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameplayAds : MonoBehaviour
    {
        [Tooltip("Seconds of active play before the next match triggers an interstitial.")]
        [SerializeField] private float playSecondsBeforeAd = 60f;
        [Tooltip("Length of the 'Ad is loading' countdown.")]
        [SerializeField] private int countdownSeconds = 3;

        private PuzzleBoard board;
        private LevelTimer levelTimer;
        private float playSeconds;
        private bool sequenceRunning;
        private bool restoreInputAfterAd;

        private GameObject overlay;
        private TextMeshProUGUI overlayLabel;

        /// <summary>True from the start of the countdown until the ad has closed.</summary>
        public bool IsShowingAd => sequenceRunning;

        private void OnEnable()
        {
            AdsManagerBase.Instance?.ShowBanner();
        }

        private void OnDisable()
        {
            AdsManagerBase.Instance?.HideBanner();
        }

        private IEnumerator Start()
        {
            levelTimer = GetComponent<LevelTimer>();

            // LevelManager survives scene loads and owns the puzzle board.
            while (LevelManager.Instance == null)
                yield return null;

            board = LevelManager.Instance.puzzleBoard;
            if (board != null)
                board.PiecesMatched += OnPiecesMatched;

            // The ads manager may finish starting after this scene opened.
            AdsManagerBase.Instance?.ShowBanner();
        }

        private void OnDestroy()
        {
            if (board != null)
                board.PiecesMatched -= OnPiecesMatched;
        }

        private void Update()
        {
            if (sequenceRunning || board == null || !board.enableInput)
                return;
            if (levelTimer != null && (!levelTimer.IsRunning || levelTimer.IsPaused))
                return;

            playSeconds += Time.deltaTime;
        }

        /// <summary>Starts the play-time count again, for example on a new level.</summary>
        public void ResetPlayTime()
        {
            playSeconds = 0f;
        }

        private void OnPiecesMatched()
        {
            if (sequenceRunning || playSeconds < playSecondsBeforeAd)
                return;

            // Remote Config "playareacountingad": the play-time countdown ad is off unless the Console turns it on.
            if (!RemoteAdConfig.PlayAreaCountingAdAllowed)
                return;

            // Only the player's own moves count. Hints and auto-solve place
            // pieces while input is disabled.
            if (board == null || !board.enableInput)
                return;

            // The match that finishes the puzzle opens the Level Completed
            // popup; its ad waits until the player taps NEXT.
            if (board.TotalPieceCount > 0 && board.SolvedPieceCount >= board.TotalPieceCount)
                return;

            // No countdown unless an ad can really follow it.
            if (!InterstitialAds.IsAvailable())
                return;

            StartCoroutine(ShowAdAfterCountdown());
        }

        private IEnumerator ShowAdAfterCountdown()
        {
            sequenceRunning = true;
            restoreInputAfterAd = board.enableInput;
            board.SetEnableInput(false);
            levelTimer?.Pause();

            EnsureOverlay();
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);

            for (int second = Mathf.Max(1, countdownSeconds); second >= 1; second--)
            {
                overlayLabel.text = "Ad is loading...\n" + second;
                yield return new WaitForSecondsRealtime(1f);
            }

            overlay.SetActive(false);
            InterstitialAds.TryShow("play_time", OnAdFinished);
        }

        private void OnAdFinished()
        {
            playSeconds = 0f;
            sequenceRunning = false;

            if (this == null)
                return; // The scene was unloaded while the ad was open.

            levelTimer?.Resume();
            if (restoreInputAfterAd && board != null)
                board.SetEnableInput(true);
        }

        private void EnsureOverlay()
        {
            if (overlay != null)
                return;

            overlay = new GameObject("AdLoadingOverlay", typeof(RectTransform), typeof(Image));
            overlay.layer = gameObject.layer;
            overlay.transform.SetParent(transform, false);
            Stretch((RectTransform)overlay.transform);

            Image dim = overlay.GetComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);
            dim.raycastTarget = true; // Blocks taps on the board underneath.

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.layer = gameObject.layer;
            labelObject.transform.SetParent(overlay.transform, false);
            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = new Vector2(0.1f, 0.35f);
            labelRect.anchorMax = new Vector2(0.9f, 0.65f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            overlayLabel = labelObject.GetComponent<TextMeshProUGUI>();
            overlayLabel.alignment = TextAlignmentOptions.Center;
            overlayLabel.color = Color.white;
            overlayLabel.fontStyle = FontStyles.Bold;
            overlayLabel.enableAutoSizing = true;
            overlayLabel.fontSizeMin = 40f;
            overlayLabel.fontSizeMax = 110f;
            overlayLabel.raycastTarget = false;

            CanvasUIManager manager = GetComponent<CanvasUIManager>();
            if (manager != null && manager.levelText != null && manager.levelText.font != null)
                overlayLabel.font = manager.levelText.font;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
