namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Minimal gameplay hook for boosters. PuzzleBoard should implement this later
    /// without rewriting core drag/lock/win logic.
    /// Magnet is not wired in the foundation phase.
    /// </summary>
    public interface IPuzzleBoosterHost
    {
        bool TryUseMagnet();
        bool TryUseMagnifier();
    }
}
