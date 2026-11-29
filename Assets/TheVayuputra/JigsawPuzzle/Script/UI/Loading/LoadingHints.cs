using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>What kind of navigation the loading screen is covering. Each kind maps to its own presentation.</summary>
    public enum LoadingKind
    {
        Startup,        // app launch: splash -> startup screen (native ad) -> Play
        GameStart,      // Play tapped on the startup screen -> home
        EnterLevel,     // home / level list -> play area
        NextLevel,      // completed level -> next level
        ExitLevel,      // play area -> home
        Advertisement,  // back from the background: shown just before an App Open ad
        Generic
    }

    /// <summary>
    /// Predefined loading messages and gameplay tips. Tips are picked at random but never repeat the previous one
    /// back-to-back, so cycling through them on a long load always shows something new.
    /// </summary>
    public static class LoadingHints
    {
        private static readonly string[] Tips =
        {
            "Match the puzzle pieces to complete the picture.",
            "Complete each level to unlock new challenges.",
            "Use boosters when you need extra help.",
            "Plan your moves carefully to complete the puzzle.",
            "Look at the whole picture before placing pieces.",
            "Corner and edge pieces are a great place to start.",
            "Finish levels quickly to earn bonus coins.",
            "Stuck on a level? Try using a hint booster."
        };

        private static readonly string[] StartupMessages = { "Loading..." };
        private static readonly string[] GameStartMessages = { "Preparing Your Game...", "Loading Your Puzzles..." };
        private static readonly string[] EnterMessages = { "Loading..." };
        private static readonly string[] NextMessages =
        {
            "Preparing Next Level...", "Preparing Your Next Puzzle...", "Your Next Challenge Awaits...",
            "Shuffling New Pieces..."
        };
        private static readonly string[] ExitMessages =
        {
            "Saving your progress...", "Getting your puzzles ready...", "Heading back home..."
        };

        private static int lastTip = -1;
        private static int lastMessage = -1;

        public static int TipCount => Tips.Length;

        /// <summary>A random tip that differs from the previous one.</summary>
        public static string NextHint()
        {
            lastTip = PickDifferent(Tips.Length, lastTip);
            return Tips[lastTip];
        }

        public static string MessageFor(LoadingKind kind)
        {
            string[] pool;
            switch (kind)
            {
                case LoadingKind.GameStart: pool = GameStartMessages; break;
                case LoadingKind.EnterLevel: pool = EnterMessages; break;
                case LoadingKind.NextLevel: pool = NextMessages; break;
                case LoadingKind.ExitLevel: pool = ExitMessages; break;
                default: pool = StartupMessages; break;
            }

            if (pool.Length == 1)
                return pool[0];

            lastMessage = PickDifferent(pool.Length, lastMessage % pool.Length);
            return pool[lastMessage];
        }

        private static int PickDifferent(int count, int previous)
        {
            if (count <= 1)
                return 0;

            int next = Random.Range(0, count);
            if (next == previous)
                next = (next + 1 + Random.Range(0, count - 1)) % count;
            return next;
        }
    }
}
