namespace JigsawPuzzleGame.AppUI
{
    public interface IAppScreen
    {
        AppScreenId ScreenId { get; }
        bool UsesBottomNav { get; }
        void Show();
        void Hide();
    }
}
