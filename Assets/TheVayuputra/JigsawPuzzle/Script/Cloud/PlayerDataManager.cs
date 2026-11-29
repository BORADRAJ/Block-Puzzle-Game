using System;
using System.Collections.Generic;
using UnityEngine;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>
    /// The bridge between the game's own saved values and <see cref="PlayerData"/>: reads them into one object, and puts a
    /// synchronized object back, refreshing what is on screen. Nothing else in the cloud code touches the game's values.
    /// </summary>
    public static class PlayerDataManager
    {
        private const string P = "JigsawPuzzleGame_";
        private const string DailyDay = P + "DailyReward_LastClaimDay", DailyStreak = P + "DailyReward_Streak";
        private const string FreeCoinsAt = P + "Events_FreeCoinsAt", AdDay = P + "Events_AdCoinsDay";
        private const string AdCount = P + "Events_AdCoinsCount", SpinDay = P + "Events_FreeSpinDay";

        /// <summary>Raised after a synchronized game was put in place.</summary>
        public static event Action Applied;

        /// <summary>The player's game as it is right now on this device.</summary>
        public static PlayerData Capture()
        {
            PlayerData d = new PlayerData
            {
                currentLevel = GameData.CurrentLevel,
                completedLevel = GameData.CompletedLevel,
                coins = GameData.Coins.Value,
                hints = GameData.Hint.Value,
                dailyLastDay = PlayerPrefs.GetInt(DailyDay, int.MinValue),
                dailyStreak = PlayerPrefs.GetInt(DailyStreak, 0),
                adDay = PlayerPrefs.GetInt(AdDay, int.MinValue),
                adCount = PlayerPrefs.GetInt(AdCount, 0),
                spinDay = PlayerPrefs.GetInt(SpinDay, int.MinValue),
                music = GameData.MusicOn.Value,
                sound = GameData.SfxOn.Value,
                vibration = GameData.VibrationOn.Value,
                language = LanguageManager.Current.Code,
            };
            long.TryParse(PlayerPrefs.GetString(FreeCoinsAt, string.Empty), out d.freeCoinsAtTicks);
            PlaytimeBonusService.Export(out d.playDay, out d.playSeconds, out d.playClaimed);
            PiggyBankManager.Export(out d.piggyLevels, out d.piggyClaimed);

            PlayerData agreed = LocalSaveManager.State.baseData;
            if (agreed != null)
                foreach (KeyValuePair<string, long> claim in agreed.claims)
                    d.claims[claim.Key] = claim.Value;
            return d;
        }

        /// <summary>Puts a synchronized game in place and refreshes the screen. No restart is needed.</summary>
        public static void Apply(PlayerData d)
        {
            int oldLevel = GameData.CurrentLevel;

            // A level being played keeps its number, so finishing it never counts for another one.
            if (d.currentLevel != oldLevel && GameData.ActivePlayLevel == 0 && CanvasUIManager.Instance != null)
                GameData.BeginPlayLevel(oldLevel);

            PlayerPrefs.SetInt(P + "CompletedLevel", d.completedLevel);
            GameData.CurrentLevel = d.currentLevel; // also raises CompletedLevel when it is behind
            GameData.Coins.Value = d.coins;
            GameData.Hint.Value = d.hints;

            SetDay(DailyDay, d.dailyLastDay);
            PlayerPrefs.SetInt(DailyStreak, d.dailyStreak);
            SetDay(AdDay, d.adDay);
            PlayerPrefs.SetInt(AdCount, d.adCount);
            SetDay(SpinDay, d.spinDay);
            if (d.freeCoinsAtTicks > 0)
                PlayerPrefs.SetString(FreeCoinsAt, d.freeCoinsAtTicks.ToString());
            else
                PlayerPrefs.DeleteKey(FreeCoinsAt);
            PlaytimeBonusService.Import(d.playDay, d.playSeconds, d.playClaimed);
            PiggyBankManager.Import(d.piggyLevels, d.piggyClaimed);

            GameData.MusicOn.Value = d.music;
            GameData.SfxOn.Value = d.sound;
            GameData.VibrationOn.Value = d.vibration;
            LanguageManager.SetByCode(d.language);
            PlayerPrefs.Save();

            RefreshScreen(d.currentLevel != oldLevel);
            Applied?.Invoke();
        }

        /// <summary>What a new player starts with; the device's own preferences stay as they are.</summary>
        public static PlayerData NewGuest()
        {
            return new PlayerData
            {
                coins = EconomySettings.GetStartingCoinBalance(),
                hints = GameData.StartingHints,
                music = GameData.MusicOn.Value,
                sound = GameData.SfxOn.Value,
                vibration = GameData.VibrationOn.Value,
                language = LanguageManager.Current.Code,
            };
        }

        private static void SetDay(string key, int day)
        {
            if (day == int.MinValue)
                PlayerPrefs.DeleteKey(key);
            else
                PlayerPrefs.SetInt(key, day);
        }

        private static void RefreshScreen(bool levelChanged)
        {
            EventRewardService.NotifyChanged();
            foreach (AppUI.DailyRewardPopupView view in Find<AppUI.DailyRewardPopupView>())
                view.Refresh();
            if (levelChanged)
            {
                foreach (LevelBoardUI board in Find<LevelBoardUI>())
                    board.UpdateLevelBoard(GameData.CurrentLevel);
                foreach (CollectionBoardUI board in Find<CollectionBoardUI>())
                    board.UpdateCollection(GameData.CurrentLevel);
            }
            if (CanvasUIManager.Instance != null)
                CanvasUIManager.Instance.UpdateUI();
        }

        private static T[] Find<T>() where T : MonoBehaviour =>
            UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    }
}
