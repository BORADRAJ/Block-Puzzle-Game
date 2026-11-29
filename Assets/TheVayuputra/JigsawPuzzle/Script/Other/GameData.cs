using UnityEngine;
using UnityEngine.Rendering;
using TheVayuputra.Core;
namespace JigsawPuzzleGame
{
    public class GameData
    {
        private const string SAVE_PREFIX = "JigsawPuzzleGame_";
        public const int NoInterstitialAdsFirstLevelCount = 3; // 3 - First 3 level completed ads not show
        public const int ShowInterstitialAdsParLevelCount = 2; // after no ads it show every 1 game
        public const int StartingHints = 3;
        public const float InterstitialCooldown = 90f; // 90 seconds cooldown between interstitials
        public static int CurrentLevel
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}CurrentLevel", 1);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}CurrentLevel", value);
                if (CurrentLevel - 1 > CompletedLevel)
                    CompletedLevel = value - 1;
                PlayerPrefs.Save();
            }
        }
        public static int CompletedLevel
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}CompletedLevel", 1);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}CompletedLevel", value);
            }
        }
        public static ObservableValue<bool> MusicOn = new ObservableValue<bool>(SavedMusicOn, v => SavedMusicOn = v);
        public static ObservableValue<bool> SfxOn = new ObservableValue<bool>(SavedSfxOn, v => SavedSfxOn = v);
        public static ObservableValue<bool> VibrationOn = new ObservableValue<bool>(SavedVibrationOn, v => SavedVibrationOn = v);
        public static ObservableValue<int> Hint = new ObservableValue<int>(HintCount, (v) => HintCount = v);
        public static ObservableValue<int> Coins = new ObservableValue<int>(SavedCoins, v => SavedCoins = v);

        /// <summary>Session-only. 0 means play GameData.CurrentLevel. Used so replaying an unlocked level does not rewind saved progress.</summary>
        public static int ActivePlayLevel { get; private set; }

        public static int GetPlayLevel()
        {
            return ActivePlayLevel > 0 ? ActivePlayLevel : CurrentLevel;
        }

        public static void BeginPlayLevel(int levelNo)
        {
            ActivePlayLevel = Mathf.Max(0, levelNo);
        }

        public static void ClearActivePlayLevel()
        {
            ActivePlayLevel = 0;
        }

        public static void Flush()
        {
            PlayerPrefs.Save();
        }
        private static bool SavedMusicOn
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}MusicOn", 1) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}MusicOn", value ? 1 : 0);
            }
        }
        private static bool SavedSfxOn
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}SfxOn", 1) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}SfxOn", value ? 1 : 0);
            }
        }

        private static bool SavedVibrationOn
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}VibrationOn", 1) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}VibrationOn", value ? 1 : 0);
            }
        }

        private static int HintCount
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}HintCount", StartingHints);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}HintCount", value);
            }
        }

        private static int SavedCoins
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}Coins", EconomySettings.GetStartingCoinBalance());
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}Coins", Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }
    }
}