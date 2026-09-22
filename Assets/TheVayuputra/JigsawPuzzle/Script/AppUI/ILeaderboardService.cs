using System;
using System.Collections.Generic;

namespace JigsawPuzzleGame.AppUI
{
    public class LeaderboardEntry
    {
        public int Rank;
        public string PlayerName;
        public int Level;
        public string TeamName;
        public bool IsLocalPlayer;
    }

    public enum LeaderboardPeriod
    {
        Today,
        Weekly,
        Player,
        Team
    }

    public enum LeaderboardScope
    {
        Local,
        Global
    }

    public interface ILeaderboardService
    {
        bool IsOnline { get; }
        IReadOnlyList<LeaderboardEntry> GetEntries(LeaderboardPeriod period, LeaderboardScope scope);
    }

    public class OfflineLeaderboardService : ILeaderboardService
    {
        public bool IsOnline => false;

        public IReadOnlyList<LeaderboardEntry> GetEntries(LeaderboardPeriod period, LeaderboardScope scope)
        {
            return Array.Empty<LeaderboardEntry>();
        }
    }
}
