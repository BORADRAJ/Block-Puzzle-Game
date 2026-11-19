using UnityEngine;

namespace JigsawPuzzleGame
{
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Jigsaw Puzzle/Economy Settings")]
    public class EconomySettings : ScriptableObject
    {
        public const string ResourcesName = "EconomySettings";

        [SerializeField]
        [Min(0)]
        [Tooltip("Given to new players when no coin save exists. Change this for production.")]
        private int startingCoinBalance = 100;

        [System.Serializable]
        public struct DailyReward
        {
            [Min(0)] public int coins;
            [Min(0)] public int hints;

            public DailyReward(int coins, int hints)
            {
                this.coins = coins;
                this.hints = hints;
            }
        }

        public const int DailyRewardDays = 7;

        private static readonly DailyReward[] DefaultDailyRewards =
        {
            // Days 3-7 follow the approved Daily Reward design (100 / 150 / 200 / 300 / Mega Gift +500).
            new DailyReward(20, 0), new DailyReward(30, 0), new DailyReward(100, 0), new DailyReward(150, 0),
            new DailyReward(200, 0), new DailyReward(300, 0), new DailyReward(500, 0)
        };

        [SerializeField]
        [Tooltip("Daily login rewards for days 1-7 (the cycle repeats after day 7). Day 7 is the Mega Gift.")]
        private DailyReward[] dailyRewards = (DailyReward[])DefaultDailyRewards.Clone();

        private static EconomySettings cached;

        public int StartingCoinBalance => Mathf.Max(0, startingCoinBalance);

        /// <summary>Reward for a 0-based day in the 7-day cycle. Falls back to the defaults if the asset is missing or short.</summary>
        public static DailyReward GetDailyReward(int dayIndex)
        {
            dayIndex = Mathf.Clamp(dayIndex, 0, DailyRewardDays - 1);
            EconomySettings settings = Current;
            if (settings != null && settings.dailyRewards != null && dayIndex < settings.dailyRewards.Length)
                return settings.dailyRewards[dayIndex];
            return DefaultDailyRewards[dayIndex];
        }

        public static EconomySettings Current
        {
            get
            {
                if (cached == null)
                    cached = Resources.Load<EconomySettings>(ResourcesName);
                return cached;
            }
        }

        public static int GetStartingCoinBalance()
        {
            return Current != null ? Current.StartingCoinBalance : 100;
        }
    }
}
