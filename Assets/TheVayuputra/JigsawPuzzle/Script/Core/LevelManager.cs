using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
namespace JigsawPuzzleGame
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance;
        public GameObject levelCompleteParticle;
        [Header("Level Setting")]

        public List<LevelCollection> levelCollections;
        public int repeatLevelFrom = 2;
        public int preDownloadLevel = 10;

        [Space()]
        public PuzzleBoard puzzleBoard;
        private Level currentLevelInstance;
        private int totalLevel;

        public UnityEvent OnLevelInit;
        public UnityEvent OnLevelStart;
        public UnityEvent OnLevelCompleted;
        public int LastCompletedPlayLevel { get; private set; }
        /// <summary>True when the last finished level was new, not a replay.</summary>
        public bool LastCompletionWasNew { get; private set; }
        private Coroutine solveLevelCoroutine;

        #region Unity Methods

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);  
            Instance = this;
            Application.targetFrameRate = 60;
            CalculateTotalLevels();
            PreLoadLevels();
        }


        #endregion

        #region Level Calculation
        public LevelCollection GetCollectionByLevel(int levelNo, out int collectionStartLevel)
        {
            collectionStartLevel = 1;

            if (levelCollections == null || levelCollections.Count == 0)
                return null;

            int cumulative = 0;

            foreach (var collection in levelCollections)
            {
                if (collection == null || collection.levels == null)
                    continue;

                int count = collection.levels.Count;

                if (levelNo <= cumulative + count)
                {
                    collectionStartLevel = cumulative + 1;
                    return collection;
                }

                cumulative += count;
            }

            return null;
        }
        private void CalculateTotalLevels()
        {
            totalLevel = 0;

            if (levelCollections == null)
                return;

            foreach (var collection in levelCollections)
            {
                if (collection == null || collection.levels == null)
                    continue;

                totalLevel += collection.levels.Count;
            }
        }

        #endregion
        public bool IsCurrentLevelHard()
        {
            return currentLevelInstance.difficulty == LevelDifficulty.Hard;
        }

        public LevelDifficulty CurrentDifficulty =>
            currentLevelInstance != null ? currentLevelInstance.difficulty : LevelDifficulty.Easy;

        /// <summary>Stops a rewarded auto-solve that is still placing pieces.</summary>
        public void StopAutoSolve()
        {
            if (solveLevelCoroutine == null)
                return;

            StopCoroutine(solveLevelCoroutine);
            solveLevelCoroutine = null;
        }
        #region Level Access

        /// <summary>True when a level with this number exists (no error logging).</summary>
        public bool HasLevel(int levelNo)
        {
            return levelNo > 0 && levelNo <= totalLevel;
        }

        public Level GetLevel(int levelNo)
        {
            if (levelCollections == null || levelCollections.Count == 0)
            {
                Debug.LogError("No LevelCollections assigned.");
                return null;
            }

            if (levelNo <= 0 || levelNo > totalLevel)
            {
                Debug.LogError($"Invalid Level Number: {levelNo}");
                return null;
            }

            int cumulativeCount = 0;

            foreach (var collection in levelCollections)
            {
                if (collection == null || collection.levels == null)
                    continue;

                int collectionCount = collection.levels.Count;

                if (levelNo <= cumulativeCount + collectionCount)
                {
                    int localIndex = levelNo - cumulativeCount - 1;
                    return collection.levels[localIndex];
                }

                cumulativeCount += collectionCount;
            }

            return null;
        }

        #endregion

        #region Level Loading

        public void LoadCurrentLevel()
        {
            if (solveLevelCoroutine != null)
            {
                StopCoroutine(solveLevelCoroutine);
                solveLevelCoroutine = null;
            }

            GameManager.Instance.ReportEvent(
                "LEVEL_START",
                new Dictionary<string, string>
                {
                    { "CurrentLevel", $"{GameData.GetPlayLevel()}" },
                    { "SavedCurrentLevel", $"{GameData.CurrentLevel}" }
                }
            );

            StartCoroutine(StartingCurrentLevel());
        }

        public void LoadNextLevel()
        {
            GameData.CurrentLevel++;

            if (GameData.CurrentLevel > totalLevel)
            {
                GameData.CurrentLevel = repeatLevelFrom;
            }

            LoadCurrentLevel();
        }

        [ContextMenu("LoadPreLevel")]
        public void LoadPreLevel()
        {
            GameData.CurrentLevel =
                (GameData.CurrentLevel - 1) <= 1
                ? 1
                : (GameData.CurrentLevel - 1);

            LoadCurrentLevel();
        }

        public void LoadLevelByNumber(int number)
        {
            if (GameData.CurrentLevel == number)
                return;

            GameData.CurrentLevel = number;
            LoadCurrentLevel();
        }

        private IEnumerator StartingCurrentLevel()
        {
            puzzleBoard.SetEnableInput(false);

            currentLevelInstance = GetLevel(GameData.GetPlayLevel());

            if (currentLevelInstance == null)
            {
                Debug.LogError("Failed to load level.");
                yield break;
            }

            bool imageReady = currentLevelInstance.CanLoadLevel();

            if (!imageReady)
            {
                if (!currentLevelInstance.HasFileImage)
                    yield return new WaitForSeconds(.5f); // for loading animation

                bool done = false;
                string error = null;

                currentLevelInstance.DownloadSourceImage(
                    () =>
                    {
                        done = true;
                    },
                    (err) =>
                    {
                        error = err;
                        done = true;
                    });

                while (!done)
                    yield return null;


                if (!string.IsNullOrEmpty(error))
                {
                    GameManager.Instance.ReportEvent(
                        "LEVEL_LOAD_FAILED",
                        new Dictionary<string, string>
                        {
                            { "CurrentLevel", $"{GameData.CurrentLevel}" },
                            { "Error", error }
                        }
                    );

                    CanvasUIManager.Instance.ShowToast(error);
                    CanvasUIManager.Instance.QuitLevel(false);

                    yield break;
                }
            }
            else
            {
                 bool done = false;

                currentLevelInstance.LoadDownloadedImage(
                    () => done = true,
                    (err) =>
                    {
                        Debug.LogError(err);
                        done = true;
                    });

                while (!done)
                    yield return null;
            }

            puzzleBoard.GenerateGrid(currentLevelInstance);
            GameManager.Instance?.ReportEvent(
                "LEVEL_LOAD_SUCCESS",
                new Dictionary<string, string>
                {
                    { "CurrentLevel", $"{GameData.CurrentLevel}" },
                    { "Difficulty", $"{currentLevelInstance.difficulty}" },
                    { "GridSize", $"{currentLevelInstance.gridSizeX}x{currentLevelInstance.gridSizeY}" },
                    { "UseWebImage", $"{currentLevelInstance.useWebImage}" }
                });

            levelCompleteParticle.SetActive(false);

            OnLevelInit?.Invoke();

            yield return new WaitForSeconds(0.1f);

            OnLevelStart?.Invoke();

            puzzleBoard.SetEnableInput(true);
        }
        public bool TryShowHint()
        {
            return puzzleBoard.TryUseHintPlaceOnePiece();
        }

        public void SolveCurrentLevel(float moveDurationPerPiece = 0.5f)
        {
            if (solveLevelCoroutine != null || puzzleBoard == null)
                return;

            GameManager.Instance?.ReportEvent(
                "AUTO_SOLVE_USED",
                new Dictionary<string, string>
                {
                    { "CurrentLevel", $"{GameData.CurrentLevel}" },
                    { "MoveDuration", $"{moveDurationPerPiece:F2}" }
                });
            solveLevelCoroutine = StartCoroutine(SolveCurrentLevelRoutine(moveDurationPerPiece));
        }

        /// <summary>True while pieces are being placed automatically.</summary>
        public bool IsAutoSolving => solveLevelCoroutine != null;

        /// <summary>Auto-places pieces only until the requested total puzzle completion is reached.</summary>
        public void SolveCurrentLevelToPercent(float targetPercent, float moveDurationPerPiece = 0.15f)
        {
            if (solveLevelCoroutine != null || puzzleBoard == null || puzzleBoard.TotalPieceCount == 0)
                return;

            int targetSolvedPieces = Mathf.CeilToInt(
                puzzleBoard.TotalPieceCount * Mathf.Clamp01(targetPercent));
            int piecesToPlace = Mathf.Max(0, targetSolvedPieces - puzzleBoard.SolvedPieceCount);
            if (piecesToPlace == 0)
                return;

            GameManager.Instance?.ReportEvent(
                "AUTO_SOLVE_TO_PERCENT_USED",
                new Dictionary<string, string>
                {
                    { "CurrentLevel", $"{GameData.CurrentLevel}" },
                    { "TargetPercent", $"{targetPercent:P0}" },
                    { "PiecesToPlace", $"{piecesToPlace}" }
                });
            solveLevelCoroutine = StartCoroutine(
                SolveCurrentLevelPiecesRoutine(piecesToPlace, moveDurationPerPiece));
        }

        private IEnumerator SolveCurrentLevelRoutine(float moveDurationPerPiece)
        {
            float stepWait = Mathf.Max(0.05f, moveDurationPerPiece + 0.02f);
            puzzleBoard.SetEnableInput(false);

            while (puzzleBoard.TryUseHintPlaceOnePiece(moveDurationPerPiece))
            {
                yield return new WaitForSeconds(stepWait);
            }

            solveLevelCoroutine = null;
        }

        private IEnumerator SolveCurrentLevelPiecesRoutine(int piecesToPlace, float moveDurationPerPiece)
        {
            float stepWait = Mathf.Max(0.05f, moveDurationPerPiece + 0.02f);
            puzzleBoard.SetEnableInput(false);

            for (int i = 0; i < piecesToPlace; i++)
            {
                if (!puzzleBoard.TryUseHintPlaceOnePiece(moveDurationPerPiece))
                    break;

                yield return new WaitForSeconds(stepWait);
            }

            solveLevelCoroutine = null;
            if (puzzleBoard.SolvedPieceCount < puzzleBoard.TotalPieceCount)
                puzzleBoard.SetEnableInput(true);
        }

        #endregion

        #region Completion

        public void CompleteLevel()
        {
            int played = GameData.GetPlayLevel();
            LastCompletedPlayLevel = played;
            LastCompletionWasNew = played >= GameData.CurrentLevel;
            GameManager.Instance.ReportEvent(
                "LEVEL_COMPLETED",
                new Dictionary<string, string>
                {
                    { "PlayedLevel", $"{played}" },
                    { "CurrentLevel", $"{GameData.CurrentLevel}" }
                }
            );
            levelCompleteParticle.SetActive(true);
            if (played >= GameData.CurrentLevel)
                GameData.CurrentLevel++;
            PiggyBankManager.RecordCompletion(LastCompletionWasNew); // replays add nothing
            GameData.ClearActivePlayLevel();
            OnLevelCompleted?.Invoke();
            PreLoadLevels();
        }

        #endregion
        private Coroutine preloadCoroutine;

        public void PreLoadLevels()
        {
            if (preloadCoroutine != null)
                return;

            preloadCoroutine = StartCoroutine(PreLoadLevelsRoutine());
        }

        private IEnumerator PreLoadLevelsRoutine()
        {
            int startLevel = GameData.CurrentLevel;
            int level = startLevel;

            while (level <= Mathf.Min(startLevel + preDownloadLevel, totalLevel))
            {
                Level levelData = GetLevel(level);

                if (levelData == null)
                {
                    level++;
                    continue;
                }

                // Pictures shipped with the game load when their level starts; only web pictures are fetched ahead.
                if (levelData.CanLoadLevel() || levelData.HasFileImage)
                {
                    level++;
                    continue;
                }

                int downloadingLevel = level;

                bool done = false;
                bool success = false;

                levelData.DownloadSourceImage(
                    () =>
                    {
                        success = true;
                        done = true;
                    },
                    (error) =>
                    {
                        Debug.Log($"[PreDownload] Level {downloadingLevel} download failed: {error}");
                        success = false;
                        done = true;
                    });

                while (!done)
                    yield return null;

                if (success)
                {
                    Debug.Log($"[PreDownload] Level {downloadingLevel} image downloaded.");
                    GameManager.Instance?.ReportEvent(
                        "LEVEL_PREDOWNLOAD_SUCCESS",
                        new Dictionary<string, string> { { "Level", $"{downloadingLevel}" } });
                    level++;
                }
                else
                {
                    Debug.Log($"[PreDownload] Retry Level {downloadingLevel} in 10 seconds.");
                    GameManager.Instance?.ReportEvent(
                        "LEVEL_PREDOWNLOAD_FAILED",
                        new Dictionary<string, string> { { "Level", $"{downloadingLevel}" } });
                    yield return new WaitForSeconds(10f);
                }
            }

            preloadCoroutine = null;
        }
    }
}
