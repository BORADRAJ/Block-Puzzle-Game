using System;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Milestone piggy bank. Every first-time level completion (never a replay) puts <see cref="CoinsPerLevel"/> coins in
    /// the piggy; it is full at level 10, then at 100, 200, 300, ... and pays its coins into the wallet when broken.
    ///
    /// Only two numbers are saved: the levels counted so far and the last milestone broken. The piggy's coins are worked
    /// out from them, so a replay or a second tap can never add coins, and each milestone pays exactly once (the broken
    /// milestone is saved in the same save as the coins). Both numbers travel with the cloud save (merged by maximum),
    /// and a payout is recorded as reward "piggy:&lt;milestone&gt;" so the cloud merge never counts it twice.
    /// </summary>
    public static class PiggyBankManager
    {
        // ---- configuration (all piggy values live here) ----
        public const int FirstMilestone = 10;     // the first full piggy
        public const int MilestoneInterval = 100; // then every 100 levels: 100, 200, 300, ...
        public const int CoinsPerLevel = 10;      // put in for each newly completed level

        private const string P = "JigsawPuzzleGame_";
        private const string LevelsKey = P + "Piggy_Levels";
        private const string ClaimedKey = P + "Piggy_Claimed";

        /// <summary>Counted levels, coins or the milestone changed.</summary>
        public static event Action Changed;

        /// <summary>Newly completed levels counted by the piggy (keeps counting through the repeat cycle).</summary>
        public static int Levels
        {
            get
            {
                if (!PlayerPrefs.HasKey(LevelsKey))
                {
                    // First run with the piggy: count the levels the player has already finished.
                    int done = GameData.CurrentLevel > 1 ? Math.Max(GameData.CompletedLevel, GameData.CurrentLevel - 1) : 0;
                    PlayerPrefs.SetInt(LevelsKey, Math.Max(0, done));
                }
                return PlayerPrefs.GetInt(LevelsKey, 0);
            }
        }

        /// <summary>The last milestone broken (0: none yet). Every milestone up to it has been paid.</summary>
        public static int ClaimedMilestone => PlayerPrefs.GetInt(ClaimedKey, 0);

        /// <summary>The milestone the piggy is filling toward: 10, then 100, 200, 300, ...</summary>
        public static int NextMilestone => MilestoneAfter(ClaimedMilestone);

        public static int MilestoneAfter(int claimed) =>
            claimed < FirstMilestone ? FirstMilestone : (claimed / MilestoneInterval + 1) * MilestoneInterval;

        /// <summary>Ready to break.</summary>
        public static bool IsFull => Levels >= NextMilestone;

        /// <summary>Coins inside the piggy now.</summary>
        public static int Coins => Math.Max(0, Math.Min(Levels, NextMilestone) - ClaimedMilestone) * CoinsPerLevel;

        /// <summary>Coins the piggy holds when full.</summary>
        public static int Capacity => (NextMilestone - ClaimedMilestone) * CoinsPerLevel;

        public static int LevelsToGo => Math.Max(0, NextMilestone - Levels);

        /// <summary>0..1 toward the next milestone.</summary>
        public static float Fill => Capacity <= 0 ? 0f : Mathf.Clamp01(Coins / (float)Capacity);

        /// <summary>Called once per finished level. Replays of already finished levels do nothing.</summary>
        public static void RecordCompletion(bool firstTime)
        {
            if (!firstTime)
                return;
            bool wasFull = IsFull;
            PlayerPrefs.SetInt(LevelsKey, Levels + 1);
            PlayerPrefs.Save();
            if (!wasFull && IsFull)
                Debug.Log("[Piggy] Full at milestone " + NextMilestone + " with " + Coins + " coins");
            Changed?.Invoke();
        }

        /// <summary>
        /// Breaks a full piggy: saves the milestone as paid and adds the coins in the same save (coins fly from
        /// <paramref name="from"/> to the wallet with the coin sound). Returns the coins paid, or 0 if it was not full,
        /// so a second tap or a race pays nothing.
        /// </summary>
        public static int Break(RectTransform from)
        {
            if (!IsFull)
                return 0;
            int milestone = NextMilestone;
            int coins = Coins;
            PlayerPrefs.SetInt(ClaimedKey, milestone);                 // saved together with the coins below
            Cloud.LocalSaveManager.RecordGrant("piggy:" + milestone, coins, 0);
            CoinCollectionManager.Collect(coins, from);                // adds coins, saves (Flush), animates
            Debug.Log("[Piggy] Broke milestone " + milestone + ": +" + coins + " coins; next " + NextMilestone);
            Cloud.DataSynchronizationManager.Request();
            Changed?.Invoke();
            return coins;
        }

        // ---------------------------------------------------------------- cloud save

        public static void Export(out int levels, out int claimed)
        {
            levels = Levels;
            claimed = ClaimedMilestone;
        }

        /// <summary>Puts a synchronized state in place (already merged by maximum).</summary>
        public static void Import(int levels, int claimed)
        {
            if (levels < 0)
                PlayerPrefs.DeleteKey(LevelsKey); // a save from before the piggy: count from the restored progress
            else
                PlayerPrefs.SetInt(LevelsKey, levels);
            PlayerPrefs.SetInt(ClaimedKey, Math.Max(0, claimed));
            Changed?.Invoke();
        }
    }
}
