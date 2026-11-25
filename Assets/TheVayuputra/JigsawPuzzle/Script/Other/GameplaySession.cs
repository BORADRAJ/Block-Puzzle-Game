namespace JigsawPuzzleGame
{
    /// <summary>
    /// Whether the player is inside the play area. Set explicitly by the play-area UI (CanvasUIManager) for its whole
    /// lifetime: solving a level, its Time's Up / Level Completed popups and the next-level transition all count as
    /// gameplay. Menus, home and app popups do not.
    /// </summary>
    public static class GameplaySession
    {
        public static bool IsActive { get; private set; }

        public static void Enter() => IsActive = true;
        public static void Exit() => IsActive = false;
    }
}
