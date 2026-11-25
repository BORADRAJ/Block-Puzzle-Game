using System;
using System.Collections.Generic;
using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    public class AppNavigator : MonoBehaviour
    {
        public static AppNavigator Instance { get; private set; }

        [SerializeField] private UITheme theme;
        [SerializeField] private AppScreenId startScreen = AppScreenId.Home;
        [SerializeField] private bool activateOnStart;
        [SerializeField] private BottomNavController bottomNav;
        [SerializeField] private AppPopupHost popupHost;
        [SerializeField] private List<AppScreenBase> screens = new List<AppScreenBase>();

        private readonly Dictionary<AppScreenId, IAppScreen> screenMap = new Dictionary<AppScreenId, IAppScreen>();
        private readonly Stack<AppScreenId> history = new Stack<AppScreenId>();

        public AppPopupHost PopupHost => popupHost;
        public AppScreenId CurrentScreen { get; private set; } = AppScreenId.None;
        public event Action<AppScreenId, AppScreenId> ScreenChanged;

        private void Awake()
        {
            // A navigator left over from a scene that is still unloading (e.g. the play area's home shell)
            // must not destroy the freshly loaded MainMenu shell; the new scene's navigator takes over.
            if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (theme != null)
                theme.ApplyAsActive();

            RebuildMap();
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Start()
        {
            if (!activateOnStart)
                return;

            GoTo(startScreen, false);
        }

        /// <summary>
        /// The one way into the shop: the coin label, its "+" button and the bottom-nav Shop tab all call this,
        /// so the same Shop popup (coin packs) always opens with the same layout.
        /// </summary>
        public static void OpenShop()
        {
            if (Instance == null || Instance.popupHost == null)
                return;
            Instance.popupHost.Open(AppPopupId.CoinPacks);
            // Always start at the top of the pack list, whichever entry point opened it.
            GameObject shop = Instance.popupHost.Get(AppPopupId.CoinPacks);
            UnityEngine.UI.ScrollRect list = shop != null ? shop.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true) : null;
            if (list != null)
            {
                list.StopMovement();
                list.verticalNormalizedPosition = 1f;
            }
        }

        public void RebuildMap()
        {
            screenMap.Clear();
            for (int i = 0; i < screens.Count; i++)
            {
                AppScreenBase screen = screens[i];
                if (screen == null)
                    continue;
                screenMap[screen.ScreenId] = screen;
            }
        }

        public void RegisterScreen(AppScreenBase screen)
        {
            if (screen == null)
                return;
            if (!screens.Contains(screen))
                screens.Add(screen);
            screenMap[screen.ScreenId] = screen;
        }

        public void GoTo(AppScreenId id, bool addToHistory = true)
        {
            if (id == AppScreenId.None || (CurrentScreen == id && gameObject.activeInHierarchy && activateOnStart))
            {
                RefreshBottomNav();
                return;
            }

            if (!screenMap.TryGetValue(id, out IAppScreen next))
            {
                Debug.LogWarning($"[AppNavigator] Screen {id} is not registered.");
                return;
            }

            AppScreenId previous = CurrentScreen;
            if (addToHistory && previous != AppScreenId.None && previous != id)
                history.Push(previous);

            foreach (var pair in screenMap)
            {
                if (pair.Key == id)
                    pair.Value.Show();
                else
                    pair.Value.Hide();
            }

            // The first screen shown on launch is not a navigation; later switches (incl. Back/Home) are.
            if (previous != AppScreenId.None && previous != id)
                UIAudioManager.PlayNavigate();

            CurrentScreen = id;
            RefreshBottomNav();
            ScreenChanged?.Invoke(previous, id);
        }

        public bool Back()
        {
            if (popupHost != null && popupHost.HasOpenPopup)
            {
                popupHost.CloseTop();
                return true;
            }

            if (history.Count == 0)
                return false;

            AppScreenId previous = history.Pop();
            GoTo(previous, false);
            return true;
        }

        public void HandleAndroidBack()
        {
            GameExit.ShowExisting();
        }

        private void Update()
        {
            if (!activateOnStart)
                return;

            // Escape/Android Back is handled once by the existing GameExitPanel.
        }

        private void RefreshBottomNav()
        {
            if (bottomNav == null)
                return;

            bool show = screenMap.TryGetValue(CurrentScreen, out IAppScreen screen) && screen.UsesBottomNav;
            bottomNav.SetVisible(show);
            if (show)
                bottomNav.SetSelected(CurrentScreen);
        }

        private void HideAllScreens()
        {
            foreach (var pair in screenMap)
                pair.Value.Hide();
            CurrentScreen = AppScreenId.None;
        }

        public void EnableShellAndOpenHome()
        {
            activateOnStart = true;
            gameObject.SetActive(true);
            GoTo(AppScreenId.Home, false);
        }
    }
}
