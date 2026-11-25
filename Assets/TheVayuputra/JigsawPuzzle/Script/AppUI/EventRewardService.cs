using System;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Event Center rewards: daily free coins, coins per rewarded ad (5 a day), the lucky-spin wheel (1 free spin a day,
    /// more via rewarded ad) and level-complete coins. State is saved in PlayerPrefs with the GameData prefix and
    /// resets on the local calendar day, like DailyRewardService.
    /// </summary>
    public static class EventRewardService
    {
        public const int FreeCoinsAmount = 50;
        public const int AdCoinsAmount = 10;
        public const int AdCoinsDailyLimit = 5;
        public const int LevelCompleteCoins = 20;
        public const int LevelCompleteAdMultiplier = 3;

        private const string P = "JigsawPuzzleGame_Events_";
        private const string FreeCoinsDayKey = P + "FreeCoinsDay";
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

        public static Func<DateTime> Clock = () => DateTime.Now;
        private static int Today => (int)(Clock().Date - DateTime.MinValue).TotalDays;

        // ------------------------------------------------------------------ free coins

        public static bool CanClaimFreeCoins => PlayerPrefs.GetInt(FreeCoinsDayKey, int.MinValue) != Today;

        public static bool TryClaimFreeCoins(RectTransform from = null)
        {
            if (!CanClaimFreeCoins) return false;
            PlayerPrefs.SetInt(FreeCoinsDayKey, Today);
            CoinCollectionManager.Collect(FreeCoinsAmount, from);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ coins per ad

        public static int AdCoinsWatchedToday =>
            PlayerPrefs.GetInt(AdCoinsDayKey, int.MinValue) == Today ? PlayerPrefs.GetInt(AdCoinsCountKey, 0) : 0;

        public static bool CanWatchAdForCoins => AdCoinsWatchedToday < AdCoinsDailyLimit;

        /// <summary>Call only after the rewarded ad reported a reward.</summary>
        public static bool GrantAdCoins(RectTransform from = null)
        {
            if (!CanWatchAdForCoins) return false;
            int count = AdCoinsWatchedToday + 1;
            PlayerPrefs.SetInt(AdCoinsDayKey, Today);
            PlayerPrefs.SetInt(AdCoinsCountKey, count);
            CoinCollectionManager.Collect(AdCoinsAmount, from);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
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
            foreach (string k in new[] { FreeCoinsDayKey, AdCoinsDayKey, AdCoinsCountKey, FreeSpinDayKey })
                PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }
#endif
    }
}
