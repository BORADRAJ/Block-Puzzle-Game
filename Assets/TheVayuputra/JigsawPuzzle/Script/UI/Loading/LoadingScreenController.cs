using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The loading-screen manager. One persistent overlay canvas covers every scene change; which composition is
    /// shown depends on the <see cref="LoadingKind"/>:
    ///   Startup / GameStart -> <see cref="StartupLoadingScreen"/>
    ///   EnterLevel / Generic -> <see cref="GameplayLoadingScreen"/>
    ///   ExitLevel           -> <see cref="ExitLoadingScreen"/>
    ///   NextLevel           -> <see cref="LevelTransitionLoadingScreen"/>
    /// Callers report real progress with <see cref="SetProgress"/>; the bar eases toward it and only reaches 100%
    /// inside <see cref="Dismiss"/>, once the destination is ready. Only one presentation is ever visible.
    /// </summary>
    public sealed class LoadingScreenController : MonoBehaviour
    {
        public static LoadingScreenController Instance { get; private set; }

        private const float FadeInTime = 0.25f;
        private const float FadeOutTime = 0.32f;
        private const float MinimumVisibleSeconds = 0.9f;

        private Canvas canvas;
        private CanvasGroup rootGroup;
        private Tween fadeTween;
        private readonly Dictionary<Type, LoadingPresentation> presentations = new Dictionary<Type, LoadingPresentation>();
        private LoadingPresentation active;

        private float targetProgress;
        private float displayedProgress;
        private float shownAt;
        private Rect lastSafeArea;
        private Vector2Int lastScreen;
        private GameObject ownEventSystem;

        public bool IsVisible { get; private set; }
        public LoadingKind CurrentKind { get; private set; } = LoadingKind.Generic;
        public float DisplayedProgress => displayedProgress;
        public bool IsStartButtonVisible => active != null && active.IsStartButtonVisible;

        /// <summary>Creates the persistent loading canvas on first use.</summary>
        public static LoadingScreenController Ensure()
        {
            if (Instance != null)
                return Instance;

            GameObject host = new GameObject("LoadingScreen");
            DontDestroyOnLoad(host);
            return host.AddComponent<LoadingScreenController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SceneManager.sceneLoaded += OnSceneLoadedReleaseEventSystem;
            BuildCanvas();
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            canvas.enabled = false;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoadedReleaseEventSystem;
            fadeTween?.Kill();
            foreach (LoadingPresentation p in presentations.Values)
                p.Exit();
            if (Instance == this)
                Instance = null;
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Fades in the presentation for <paramref name="kind"/> over whatever is on screen.</summary>
        public void Show(LoadingKind kind, bool withAdArea = false, string message = null, bool instant = false)
        {
            EnsureEventSystem();
            LoadingPresentation next = PresentationFor(kind);
            bool wasVisible = IsVisible;

            IsVisible = true;
            CurrentKind = kind;
            shownAt = Time.unscaledTime;
            canvas.enabled = true;
            rootGroup.blocksRaycasts = true;
            rootGroup.interactable = true;

            if (next != active || !wasVisible)
            {
                // Never two presentations at once.
                if (active != null && active != next)
                    active.Exit();
                active = next;
                targetProgress = 0f;
                displayedProgress = 0f;
                active.Enter(kind, withAdArea);
                ApplySafeArea(true);
            }
            else
            {
                active.ApplyLayout(withAdArea);
            }

            active.HideStartButton(true);
            active.SetMessage(string.IsNullOrEmpty(message) ? active.DefaultMessage(kind) : message, true);
            active.SetProgress(displayedProgress);

            fadeTween?.Kill();
            if (instant || wasVisible)
                rootGroup.alpha = 1f;
            else
                fadeTween = rootGroup.DOFade(1f, FadeInTime).SetUpdate(true).SetEase(Ease.OutQuad);
        }

        public void SetMessage(string message, bool animateTrailingDots = true)
        {
            active?.SetMessage(message, animateTrailingDots);
        }

        /// <summary>Sets the real progress target (0..1). The bar eases toward it and never moves backwards.</summary>
        public void SetProgress(float value)
        {
            targetProgress = Mathf.Max(targetProgress, Mathf.Clamp01(value));
        }

        /// <summary>Lets the bar run back to 0 for a new loading phase (e.g. Play -> home load).</summary>
        public void ResetProgress()
        {
            targetProgress = 0f;
            displayedProgress = 0f;
            active?.SetProgress(0f);
        }

        public void ShowHint(string hint, bool instant = false, bool pinned = false)
        {
            active?.ShowHint(hint, instant, pinned);
        }

        /// <summary>
        /// Completes the bar and fades out once the destination is ready, after the minimum visible time so the
        /// screen never flashes.
        /// </summary>
        public IEnumerator Dismiss()
        {
            if (!IsVisible)
                yield break;

            float minimumEnd = shownAt + MinimumVisibleSeconds;
            targetProgress = 1f;
            while (displayedProgress < 0.999f || Time.unscaledTime < minimumEnd)
                yield return null;

            yield return new WaitForSecondsRealtime(0.15f);
            yield return FadeOut();
        }

        public IEnumerator FadeOut()
        {
            if (!IsVisible)
                yield break;

            fadeTween?.Kill();
            rootGroup.blocksRaycasts = false;
            fadeTween = rootGroup.DOFade(0f, FadeOutTime).SetUpdate(true).SetEase(Ease.InQuad);
            yield return fadeTween.WaitForCompletion();
            HideImmediate();
        }

        public void HideImmediate()
        {
            fadeTween?.Kill();
            IsVisible = false;
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            canvas.enabled = false;
            if (active != null)
            {
                active.Exit();
                active = null;
            }
        }

        /// <summary>Screen-space band of the native-ad slot: top and height as fractions of the screen height.</summary>
        public void GetAdAreaNormalized(out float top, out float height)
        {
            top = 0f;
            height = 0f;
            RectTransform adArea = active != null ? active.AdArea : null;
            if (adArea == null || !adArea.gameObject.activeInHierarchy)
                return;

            Canvas.ForceUpdateCanvases();
            Vector3[] corners = new Vector3[4];
            adArea.GetWorldCorners(corners);
            float screenHeight = Mathf.Max(1f, Screen.height);
            top = 1f - corners[1].y / screenHeight;
            height = (corners[1].y - corners[0].y) / screenHeight;
        }

        /// <summary>Collapses the ad slot (no ad available) and re-centres the remaining content.</summary>
        public void UseCompactLayout()
        {
            active?.ApplyLayout(false);
        }

        public void ShowStartButton(Action onClick)
        {
            active?.ShowStartButton(onClick);
        }

        public void HideStartButton(bool instant = false)
        {
            active?.HideStartButton(instant);
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            if (!IsVisible || active == null)
                return;

            // Ease the displayed value toward the real target so the bar never jumps.
            float dt = Time.unscaledDeltaTime;
            if (displayedProgress < targetProgress)
            {
                float speed = Mathf.Max(0.15f, (targetProgress - displayedProgress) * 4f);
                displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, speed * dt);
                active.SetProgress(displayedProgress);
            }

            active.Tick();
            ApplySafeArea(false);
        }

        // ------------------------------------------------------------------ build

        private LoadingPresentation PresentationFor(LoadingKind kind)
        {
            switch (kind)
            {
                case LoadingKind.Startup:
                case LoadingKind.GameStart:
                case LoadingKind.Advertisement: // same garden scene, logo and bar as the launch screen
                    return Get<StartupLoadingScreen>();
                case LoadingKind.ExitLevel:
                    return Get<ExitLoadingScreen>();
                case LoadingKind.NextLevel:
                    return Get<LevelTransitionLoadingScreen>();
                default:
                    return Get<GameplayLoadingScreen>();
            }
        }

        // Presentations are built the first time they are needed, so startup only loads startup art.
        private T Get<T>() where T : LoadingPresentation, new()
        {
            if (presentations.TryGetValue(typeof(T), out LoadingPresentation existing))
                return (T)existing;

            T created = new T();
            created.Build(transform);
            presentations[typeof(T)] = created;
            return created;
        }

        private void BuildCanvas()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 5000;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            rootGroup = gameObject.AddComponent<CanvasGroup>();
        }

        private void ApplySafeArea(bool force)
        {
            if (!force && lastSafeArea == Screen.safeArea && lastScreen.x == Screen.width && lastScreen.y == Screen.height)
                return;

            lastSafeArea = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0 || active == null)
                return;

            Vector2 min = lastSafeArea.position;
            Vector2 max = lastSafeArea.position + lastSafeArea.size;
            // Editor/simulator can report a safe area larger than the screen; never exceed 0..1.
            active.ApplySafeArea(
                new Vector2(Mathf.Clamp01(min.x / Screen.width), Mathf.Clamp01(min.y / Screen.height)),
                new Vector2(Mathf.Clamp01(max.x / Screen.width), Mathf.Clamp01(max.y / Screen.height)));
        }

        // The start scene has no EventSystem of its own, so without one the Play button could never be tapped.
        private void EnsureEventSystem()
        {
            if (ownEventSystem != null || EventSystem.current != null)
                return;

            ownEventSystem = new GameObject("LoadingEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(ownEventSystem);
        }

        // Once a loaded scene brings its own EventSystem, ours must go (two would conflict).
        private void OnSceneLoadedReleaseEventSystem(Scene scene, LoadSceneMode mode)
        {
            if (ownEventSystem == null)
                return;

            foreach (EventSystem es in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            {
                if (es.gameObject != ownEventSystem)
                {
                    Destroy(ownEventSystem);
                    ownEventSystem = null;
                    return;
                }
            }
        }
    }
}
