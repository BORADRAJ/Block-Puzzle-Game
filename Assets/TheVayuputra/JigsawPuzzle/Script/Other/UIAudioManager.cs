using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// The single source of UI feedback sound (taps, selections, popups, navigation).
    /// Auto-created before the first scene loads and kept for the whole session, so it works in
    /// StartScene, MainMenu and Gameplay. Every enabled <see cref="Selectable"/> (Button, Toggle,
    /// Dropdown, Slider, InputField, ... including ones built in code at runtime) is hooked
    /// automatically; no per-button sound code is needed. All requests share one debounce window,
    /// so a button tap that also opens a popup or switches screen plays a single sound.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class UIAudioManager : MonoBehaviour
    {
        public enum Kind { Tap, Select, PopupOpen, PopupClose, Navigate }

        private const string ConfigResourcePath = "Audio/UIAudioConfig";
        // Sounds requested closer together than this are merged into one.
        private const float DebounceSeconds = 0.12f;

        public static UIAudioManager Instance { get; private set; }

        private AudioSource source;
        private AudioClip clip;
        private float volume = 1f;
        private float lastPlayTime = -10f;
        private int lastPlayFrame = -1;

        private readonly HashSet<int> hooked = new HashSet<int>();
        private Selectable[] scanBuffer = new Selectable[128];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null)
                return;
            var go = new GameObject("[UIAudioManager]");
            DontDestroyOnLoad(go);
            go.AddComponent<UIAudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;

            var config = Resources.Load<UIAudioConfig>(ConfigResourcePath);
            if (config != null)
            {
                clip = config.tapClip;
                volume = config.volume;
            }

            VayuPopup.AnyOpened += OnVayuPopupOpened;
            VayuPopup.AnyClosed += OnVayuPopupClosed;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;
            Instance = null;
            VayuPopup.AnyOpened -= OnVayuPopupOpened;
            VayuPopup.AnyClosed -= OnVayuPopupClosed;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        // ---------------- Public API ----------------

        public static void PlayTap() => Play(Kind.Tap);
        public static void PlaySelect() => Play(Kind.Select);
        public static void PlayPopupOpen() => Play(Kind.PopupOpen);
        public static void PlayPopupClose() => Play(Kind.PopupClose);
        public static void PlayNavigate() => Play(Kind.Navigate);

        public static void Play(Kind kind)
        {
            if (Instance != null)
                Instance.PlayInternal(kind);
        }

        /// <summary>Lets SoundManager supply the clip/volume configured on it, keeping one volume for all UI sounds.</summary>
        public static void RegisterClip(AudioClip uiClip, float sfxVolume)
        {
            if (Instance == null)
                return;
            if (uiClip != null)
                Instance.clip = uiClip;
            Instance.volume = sfxVolume;
        }

        // ---------------- Internals ----------------

        private void PlayInternal(Kind kind)
        {
            if (!GameData.SfxOn.Value || clip == null)
                return;

            float now = Time.unscaledTime;
            if (Time.frameCount == lastPlayFrame || now - lastPlayTime < DebounceSeconds)
                return;

            lastPlayFrame = Time.frameCount;
            lastPlayTime = now;
            source.PlayOneShot(clip, volume);
#if UNITY_EDITOR
            PlayCount++;
            LastKind = kind;
            if (LogPlays)
                Debug.Log($"[UIAudio] {kind} (frame {Time.frameCount})");
#endif
        }

#if UNITY_EDITOR
        /// <summary>Editor-only diagnostics: log every sound actually played.</summary>
        public static bool LogPlays;
        public static int PlayCount;
        public static Kind LastKind;
        public static int HookedCount => Instance != null ? Instance.hooked.Count : 0;
#endif

        private void LateUpdate()
        {
            // Hook every enabled Selectable, including UI instantiated or built in code this frame.
            int count = Selectable.allSelectableCount;
            if (scanBuffer.Length < count)
                scanBuffer = new Selectable[Mathf.NextPowerOfTwo(count)];
            int filled = Selectable.AllSelectablesNoAlloc(scanBuffer);
            for (int i = 0; i < filled; i++)
            {
                Selectable selectable = scanBuffer[i];
                scanBuffer[i] = null;
                if (selectable == null || !hooked.Add(selectable.GetInstanceID()))
                    continue;
                if (selectable.GetComponent<UISelectableSound>() == null)
                    selectable.gameObject.AddComponent<UISelectableSound>();
            }
        }

        private void OnSceneUnloaded(Scene scene)
        {
            // Destroyed selectables leave stale ids; the hook component itself prevents double-adding.
            hooked.Clear();
        }

        private static void OnVayuPopupOpened(VayuPopup popup) => Play(Kind.PopupOpen);
        private static void OnVayuPopupClosed(VayuPopup popup) => Play(Kind.PopupClose);
    }
}
