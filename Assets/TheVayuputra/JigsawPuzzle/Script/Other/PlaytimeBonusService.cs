using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Playtime Bonus: counts how long the game is open (and in front) today and gives coins for reaching each time once.
    /// Saved in PlayerPrefs and reset on the local calendar day, like the other Event Center rewards.
    /// </summary>
    public sealed class PlaytimeBonusService : MonoBehaviour
    {
        public struct Tier
        {
            public int minutes;
            public int coins;
        }

        public static readonly Tier[] Tiers =
        {
            new Tier { minutes = 5, coins = 20 },
            new Tier { minutes = 15, coins = 40 },
            new Tier { minutes = 30, coins = 60 },
            new Tier { minutes = 60, coins = 100 },
        };

        private const string P = "JigsawPuzzleGame_Playtime_";
        private const string DayKey = P + "Day", SecondsKey = P + "Seconds", ClaimedKey = P + "Claimed";
        private const float SaveEvery = 15f;

        private static int day = int.MinValue;
        private static float seconds;
        private static int claimedMask;
        private float unsaved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            day = int.MinValue; // reload the saved values even when the domain was not reloaded
            GameObject go = new GameObject("PlaytimeBonus");
            DontDestroyOnLoad(go);
            go.AddComponent<PlaytimeBonusService>();
        }

        // ------------------------------------------------------------------ state

        public static float SecondsToday
        {
            get { Load(); return seconds; }
        }

        public static bool IsClaimed(int tier)
        {
            Load();
            return (claimedMask & (1 << tier)) != 0;
        }

        public static bool CanClaim(int tier) => !IsClaimed(tier) && SecondsToday >= Tiers[tier].minutes * 60;

        /// <summary>Gives the tier's coins once, with the shared coin animation.</summary>
        public static bool TryClaim(int tier, RectTransform from = null)
        {
            if (tier < 0 || tier >= Tiers.Length || !CanClaim(tier))
                return false;
            claimedMask |= 1 << tier;
            Save();
            Cloud.LocalSaveManager.RecordGrant("play:" + day + ":" + tier, Tiers[tier].coins, 0);
            CoinCollectionManager.Collect(Tiers[tier].coins, from);
            return true;
        }

        /// <summary>Today's play time for cloud sync.</summary>
        public static void Export(out int playDay, out int playSeconds, out int playClaimed)
        {
            Load();
            playDay = day;
            playSeconds = Mathf.FloorToInt(seconds);
            playClaimed = claimedMask;
        }

        /// <summary>Takes over synchronized play time; another day's is not used.</summary>
        public static void Import(int playDay, int playSeconds, int playClaimed)
        {
            Load();
            bool today = playDay == day;
            seconds = today ? Mathf.Max(0f, playSeconds) : 0f;
            claimedMask = today ? playClaimed : 0;
            Save();
        }

        private static void Load()
        {
            int today = EventRewardService.Today;
            if (day == today)
                return;
            bool saved = PlayerPrefs.GetInt(DayKey, int.MinValue) == today;
            day = today;
            seconds = saved ? PlayerPrefs.GetFloat(SecondsKey, 0f) : 0f;
            claimedMask = saved ? PlayerPrefs.GetInt(ClaimedKey, 0) : 0;
        }

        private static void Save()
        {
            Load();
            PlayerPrefs.SetInt(DayKey, day);
            PlayerPrefs.SetFloat(SecondsKey, seconds);
            PlayerPrefs.SetInt(ClaimedKey, claimedMask);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ counting

        private void Update()
        {
            Load();
            // Clamped: time spent in the background (or behind a full-screen ad) is not play time.
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.5f);
            seconds += step;
            unsaved += step;
            if (unsaved >= SaveEvery)
            {
                unsaved = 0f;
                Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Save();
        }

        private void OnApplicationQuit() => Save();

#if UNITY_EDITOR
        public static void SetForTesting(float playedSeconds, int claimed)
        {
            Load();
            seconds = playedSeconds;
            claimedMask = claimed;
            Save();
        }

        public static int ClaimedMaskForTesting
        {
            get { Load(); return claimedMask; }
        }
#endif
    }
}
