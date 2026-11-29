using System;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Event Center rewards: free coins every 20 minutes, coins per rewarded ad, the lucky-spin wheel (1 free spin a day,
    /// more via rewarded ad) and level-complete coins. State is saved in PlayerPrefs with the GameData prefix and
    /// resets on the local calendar day, like DailyRewardService.
    /// </summary>
    public static class EventRewardService
    {
        public const int FreeCoinsAmount = 50;
        public const int AdCoinsAmount = 10;
        /// <summary>Length of the Watch AD progress bar; ads themselves are not limited.</summary>
        public const int AdCoinsBarSteps = 5;
        public static readonly TimeSpan FreeCoinsCooldown = TimeSpan.FromMinutes(20);
        public const int LevelCompleteCoins = 20;
        public const int LevelCompleteAdMultiplier = 3;

        private const string P = "JigsawPuzzleGame_Events_";
        private const string FreeCoinsAtKey = P + "FreeCoinsAt"; // UTC ticks of the last free-coins claim
        private const string AdCoinsDayKey = P + "AdCoinsDay";
        private const string AdCoinsCountKey = P + "AdCoinsCount";
        private const string FreeSpinDayKey = P + "FreeSpinDay";

        /// <summary>Spin wheel prizes, clockwise from the top segment (the pointer is at the top).</summary>
        public struct SpinPrize
        {
            public int coins;
            public int hints;
            public bool jackpot;
            public float weight;
        }

        public static readonly SpinPrize[] Wheel =
        {
            new SpinPrize { coins = 200, jackpot = true, weight = 2f },
            new SpinPrize { hints = 1, weight = 14f },
            new SpinPrize { coins = 40, weight = 14f },
            new SpinPrize { hints = 1, weight = 14f },
            new SpinPrize { coins = 30, weight = 16f },
            new SpinPrize { hints = 2, weight = 8f },
            new SpinPrize { coins = 50, weight = 12f },
            new SpinPrize { coins = 20, weight = 20f },
        };

        public static event Action Changed;

        /// <summary>Saved values were replaced (cloud sync): screens showing them update.</summary>
        public static void NotifyChanged() => Changed?.Invoke();

        public static Func<DateTime> Clock = () => DateTime.Now;
        public static Func<DateTime> UtcClock = () => DateTime.UtcNow;
        internal static int Today => (int)(Clock().Date - DateTime.MinValue).TotalDays;

        // ------------------------------------------------------------------ free coins

        public static bool CanClaimFreeCoins => TimeToNextFreeCoins <= TimeSpan.Zero;

        /// <summary>Time until free coins can be collected again (zero when they are ready).</summary>
        public static TimeSpan TimeToNextFreeCoins
        {
            get
            {
                if (!long.TryParse(PlayerPrefs.GetString(FreeCoinsAtKey, string.Empty), out long ticks))
                    return TimeSpan.Zero;
                DateTime now = UtcClock();
                if (ticks > now.Ticks)
                {
                    // The device clock was moved back: wait one full gap from now instead of until the old time.
                    ticks = now.Ticks;
                    PlayerPrefs.SetString(FreeCoinsAtKey, ticks.ToString());
                }
                TimeSpan left = FreeCoinsCooldown - TimeSpan.FromTicks(now.Ticks - ticks);
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        public static bool TryClaimFreeCoins(RectTransform from = null)
        {
            if (!CanClaimFreeCoins) return false;
            long claimedAt = UtcClock().Ticks;
            PlayerPrefs.SetString(FreeCoinsAtKey, claimedAt.ToString());
            Cloud.LocalSaveManager.RecordGrant("freecoins:" + claimedAt / FreeCoinsCooldown.Ticks, FreeCoinsAmount, 0);
            CoinCollectionManager.Collect(FreeCoinsAmount, from);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ coins per ad

        public static int AdCoinsWatchedToday =>
            PlayerPrefs.GetInt(AdCoinsDayKey, int.MinValue) == Today ? PlayerPrefs.GetInt(AdCoinsCountKey, 0) : 0;

        /// <summary>Call only after the rewarded ad reported a reward.</summary>
        public static void GrantAdCoins(RectTransform from = null)
        {
            int count = AdCoinsWatchedToday + 1;
            PlayerPrefs.SetInt(AdCoinsDayKey, Today);
            PlayerPrefs.SetInt(AdCoinsCountKey, count);
            CoinCollectionManager.Collect(AdCoinsAmount, from);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ lucky spin

        public static bool HasFreeSpin => PlayerPrefs.GetInt(FreeSpinDayKey, int.MinValue) != Today;

        /// <summary>Time until tomorrow's free spin (zero when one is available now).</summary>
        public static TimeSpan TimeToNextFreeSpin => HasFreeSpin ? TimeSpan.Zero : Clock().Date.AddDays(1) - Clock();

        public static int PickSpinIndex()
        {
            float total = 0f;
            foreach (SpinPrize p in Wheel) total += p.weight;
            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < Wheel.Length; i++)
            {
                roll -= Wheel[i].weight;
                if (roll <= 0f) return i;
            }
            return Wheel.Length - 1;
        }

        /// <summary>Uses today's free spin (if <paramref name="free"/>) and grants the prize at <paramref name="index"/>.</summary>
        public static void GrantSpin(int index, bool free, RectTransform from = null)
        {
            if (free) PlayerPrefs.SetInt(FreeSpinDayKey, Today);
            SpinPrize prize = Wheel[Mathf.Clamp(index, 0, Wheel.Length - 1)];
            if (free) Cloud.LocalSaveManager.RecordGrant("spin:" + Today, prize.coins, prize.hints);
            if (prize.coins > 0) CoinCollectionManager.Collect(prize.coins, from);
            if (prize.hints > 0) GameData.Hint.Value += prize.hints;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string Describe(SpinPrize p) =>
            p.coins > 0 ? $"+{p.coins} coins" : $"+{p.hints} hint{(p.hints == 1 ? "" : "s")}";

#if UNITY_EDITOR
        public static void ResetForTesting()
        {
            foreach (string k in new[] { FreeCoinsAtKey, AdCoinsDayKey, AdCoinsCountKey, FreeSpinDayKey })
                PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }
#endif
    }
}
