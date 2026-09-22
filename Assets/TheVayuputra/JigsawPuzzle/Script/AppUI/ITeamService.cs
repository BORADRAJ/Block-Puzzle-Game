using System;

namespace JigsawPuzzleGame.AppUI
{
    public class TeamDraft
    {
        public string Name;
        public string Description;
        public string Type = "Public";
        public int RequiredLevel = 1;
    }

    public interface ITeamService
    {
        bool IsOnline { get; }
        bool TryCreateLocalDraft(TeamDraft draft, out string error);
    }

    public class OfflineTeamService : ITeamService
    {
        public bool IsOnline => false;

        public bool TryCreateLocalDraft(TeamDraft draft, out string error)
        {
            error = "Team create/join requires a backend. UI only in this build.";
            return false;
        }
    }
}
