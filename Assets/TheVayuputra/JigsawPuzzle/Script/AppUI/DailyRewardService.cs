using System;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// 7-day daily login reward. One claim per local calendar day; claiming on consecutive days advances the
    /// streak, missing a day restarts at Day 1, and after Day 7 the cycle starts again. State is saved in
    /// PlayerPrefs with the same prefix as GameData; rewards come from EconomySettings.
    /// </summary>
    public static class DailyRewardService
    {
        private const string LastClaimDayKey = "JigsawPuzzleGame_DailyReward_LastClaimDay";
        private const string StreakKey = "JigsawPuzzleGame_DailyReward_Streak";
        private const int NeverClaimed = int.MinValue;

        public readonly struct Status
        {
            /// <summary>0-based day of the 7-day cycle that is today's tile.</summary>
            public readonly int TodayIndex;
            /// <summary>True when today's reward has not been claimed yet.</summary>
            public readonly bool CanClaim;

            public Status(int todayIndex, bool canClaim)
            {
                TodayIndex = todayIndex;
                CanClaim = canClaim;
            }

            /// <summary>Whether the tile for a 0-based day shows as already claimed in this cycle.</summary>
            public bool IsClaimed(int dayIndex) => dayIndex < TodayIndex || (dayIndex == TodayIndex && !CanClaim);
        }

        /// <summary>Raised after a successful claim.</summary>
        public static event Action<EconomySettings.DailyReward> Claimed;

        /// <summary>Clock used for the calendar day. Overridable for editor tests only.</summary>
        public static Func<DateTime> Clock = () => DateTime.Now;

        private static int Today => (int)(Clock().Date - DateTime.MinValue).TotalDays;
        private static int LastClaimDay => PlayerPrefs.GetInt(LastClaimDayKey, NeverClaimed);
        private static int Streak => Mathf.Clamp(PlayerPrefs.GetInt(StreakKey, 0), 0, EconomySettings.DailyRewardDays);

        public static Status GetStatus()
        {
            int today = Today;
            int last = LastClaimDay;
            int streak = Streak;
            int days = EconomySettings.DailyRewardDays;

            if (last == NeverClaimed)
                return new Status(0, true);
            if (last == today)
                return new Status(Mathf.Max(0, streak - 1), false);
            if (last > today)
                // Device clock moved backwards: keep today's tile as claimed until the date catches up.
                return new Status(Mathf.Max(0, streak - 1), false);
            if (last == today - 1)
                return new Status(streak % days, true);
            return new Status(0, true); // missed a day: streak restarts
        }

        /// <summary>Grants today's reward exactly once. Returns false if it was already claimed today.</summary>
        public static bool TryClaim(out EconomySettings.DailyReward reward, RectTransform from = null)
        {
            reward = default;
            Status status = GetStatus();
            if (!status.CanClaim)
                return false;

            reward = EconomySettings.GetDailyReward(status.TodayIndex);

            // Record the claim before granting so a re-entrant or repeated call cannot grant twice.
            PlayerPrefs.SetInt(LastClaimDayKey, Today);
            PlayerPrefs.SetInt(StreakKey, status.TodayIndex + 1);
            Cloud.LocalSaveManager.RecordGrant("daily:" + Today, reward.coins, reward.hints);
            CoinCollectionManager.Collect(reward.coins, from); // saves once + coin animation
            if (reward.hints > 0)
                GameData.Hint.Value += reward.hints;
            PlayerPrefs.Save();

            Claimed?.Invoke(reward);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Editor/testing only: forget all daily reward progress.</summary>
        public static void ResetForTesting()
        {
            PlayerPrefs.DeleteKey(LastClaimDayKey);
            PlayerPrefs.DeleteKey(StreakKey);
            PlayerPrefs.Save();
        }
#endif
    }
}
