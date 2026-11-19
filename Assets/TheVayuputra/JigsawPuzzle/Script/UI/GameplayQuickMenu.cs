using DG.Tweening;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Play-area settings menu: the gear button at the top right opens a column of three buttons
    /// (sound, music, exit) under it on a dimmed screen. Replaces the old full-size settings popup
    /// for the gear; sound and music use the existing toggles/settings, exit uses the existing
    /// quit-level confirmation.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameplayQuickMenu : MonoBehaviour
    {
        private const float ButtonSize = 118f;
        private const float PitchFactor = 146f / 118f;
        private const string SkinGearPath = "GameScreenUI/GlossyPlayAreaSkin/SettingsButton";
        private const float DimAlpha = 0.7f; // see-through black (linear colour space blends lighter than the value suggests)
        private const string ArtPath = "UI/QuickMenuPurple/"; // purple UI theme

        public static bool IsOpen { get; private set; }
        public static int ClosedFrame { get; private set; } = -1;

        private CanvasUIManager manager;
        private Button gearButton;
        private LevelTimer timer;
        private PuzzleBoard board;

        private RectTransform overlay;
        private Image dim;
        private RectTransform gearProxy;
        private Image soundImage, musicImage;
        private RectTransform[] items;
        private CanvasGroup[] itemGroups;
        private Sprite soundOn, soundOff, musicOn, musicOff;

        private bool timerPaused;
        private bool restoreInput;
        private bool built;

        private void Start()
        {
            manager = GetComponent<CanvasUIManager>();
            Transform gear = transform.Find("GameScreenUI/Header/btnSetting");
            if (manager == null || gear == null)
            {
                Debug.LogWarning("[GameplayQuickMenu] Gear button not found; the quick menu is disabled.");
                enabled = false;
                return;
            }

            timer = GetComponent<LevelTimer>();
            gearButton = gear.GetComponent<Button>();

            // The gear used to open the large settings popup; the quick menu replaces that.
            for (int i = 0; i < gearButton.onClick.GetPersistentEventCount(); i++)
                gearButton.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            gearButton.onClick.AddListener(Open);

            Image gearImage = gear.GetComponent<Image>();
            Sprite gearSprite = Resources.Load<Sprite>(ArtPath + "btn_gear");
            if (gearImage != null && gearSprite != null)
            {
                gearImage.sprite = gearSprite;
                gearImage.color = Color.white;
                gearImage.type = Image.Type.Simple;
                gearImage.preserveAspect = true;
            }

            RectTransform rt = (RectTransform)gear;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(ButtonSize, ButtonSize);
            rt.anchoredPosition = new Vector2(-(18f + ButtonSize * 0.5f), 70f);

            GameData.SfxOn.AddListener(OnSfxChanged, false);
            GameData.MusicOn.AddListener(OnMusicChanged, false);
        }

        private void OnDestroy()
        {
            GameData.SfxOn.RemoveListener(OnSfxChanged);
            GameData.MusicOn.RemoveListener(OnMusicChanged);
            if (IsOpen)
            {
                IsOpen = false;
                ClosedFrame = Time.frameCount;
            }
        }

        private void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
                Close();
        }

        // ------------------------------------------------------------------ open / close

        public void Open()
        {
            if (IsOpen || manager == null)
                return;
            if (GameExit.BlocksBackgroundInput)
                return;

            Build();
            RefreshIcons();

            // Position the proxy gear and the three buttons from the gear that is visible on screen:
            // the play-area skin's gear when the skin is active, otherwise the original header gear.
            RectTransform anchor = (RectTransform)gearButton.transform;
            Transform skinGear = transform.Find(SkinGearPath);
            if (skinGear != null && skinGear.gameObject.activeInHierarchy)
                anchor = (RectTransform)skinGear;

            overlay.gameObject.SetActive(true);
            overlay.SetAsLastSibling();
            Vector3 world = anchor.TransformPoint(anchor.rect.center);
            Vector2 gearLocal = overlay.InverseTransformPoint(world);
            gearProxy.anchoredPosition = gearLocal;

            // Match the visible gear's size so the proxy sits exactly on top of it.
            Vector3 corner0 = overlay.InverseTransformPoint(anchor.TransformPoint(anchor.rect.min));
            Vector3 corner1 = overlay.InverseTransformPoint(anchor.TransformPoint(anchor.rect.max));
            float size = Mathf.Min(Mathf.Abs(corner1.x - corner0.x), Mathf.Abs(corner1.y - corner0.y));
            if (size < 1f)
                size = ButtonSize;
            float pitch = size * PitchFactor;
            gearProxy.sizeDelta = new Vector2(size, size);
            for (int i = 0; i < items.Length; i++)
                items[i].sizeDelta = new Vector2(size, size);

            DOTween.Kill(this);
            dim.color = new Color(0f, 0f, 0f, 0f);
            dim.DOFade(DimAlpha, 0.18f).SetUpdate(true).SetLink(gameObject).SetId(this);

            for (int i = 0; i < items.Length; i++)
            {
                RectTransform it = items[i];
                Vector2 target = gearLocal + new Vector2(0f, -pitch * (i + 1));
                it.anchoredPosition = gearLocal;
                it.localScale = Vector3.one * 0.4f;
                itemGroups[i].alpha = 0f;
                float delay = 0.04f * i;
                it.DOAnchorPos(target, 0.25f).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject).SetId(this);
                it.DOScale(1f, 0.25f).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject).SetId(this);
                itemGroups[i].DOFade(1f, 0.15f).SetDelay(delay).SetUpdate(true).SetLink(gameObject).SetId(this);
            }

            // Freeze the puzzle while the menu is up.
            board = LevelManager.Instance != null ? LevelManager.Instance.puzzleBoard : null;
            if (board != null)
            {
                restoreInput = board.enableInput;
                board.SetEnableInput(false);
            }
            if (timer != null)
            {
                timer.Pause();
                timerPaused = true;
            }

            IsOpen = true;
        }

        public void Close()
        {
            Close(false);
        }

        private void Close(bool instant)
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            ClosedFrame = Time.frameCount;

            if (timerPaused && timer != null)
                timer.Resume();
            timerPaused = false;

            if (board != null && restoreInput)
                board.SetEnableInput(true);
            restoreInput = false;

            DOTween.Kill(this);
            if (instant || overlay == null)
            {
                if (overlay != null)
                    overlay.gameObject.SetActive(false);
                return;
            }

            dim.DOFade(0f, 0.15f).SetUpdate(true).SetLink(gameObject).SetId(this)
                .OnComplete(() => { if (overlay != null && !IsOpen) overlay.gameObject.SetActive(false); });
            Vector2 gearLocal = gearProxy.anchoredPosition;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].DOAnchorPos(gearLocal, 0.15f).SetUpdate(true).SetLink(gameObject).SetId(this);
                items[i].DOScale(0.4f, 0.15f).SetUpdate(true).SetLink(gameObject).SetId(this);
                itemGroups[i].DOFade(0f, 0.12f).SetUpdate(true).SetLink(gameObject).SetId(this);
            }
        }

        // ------------------------------------------------------------------ actions

        private void OnSoundClicked()
        {
            if (manager.sfxToggle != null)
                manager.sfxToggle.isOn = !manager.sfxToggle.isOn;   // runs the existing handler + analytics
            else
                GameData.SfxOn.Value = !GameData.SfxOn.Value;
            RefreshIcons();
        }

        private void OnMusicClicked()
        {
            if (manager.musicToggle != null)
                manager.musicToggle.isOn = !manager.musicToggle.isOn;
            else
                GameData.MusicOn.Value = !GameData.MusicOn.Value;
            RefreshIcons();
        }

        private void OnExitClicked()
        {
            Close(true);
            manager.OnBackHomeScreen();   // existing "leave level?" confirmation
        }

        private void OnSfxChanged(bool value) { RefreshIcons(); }
        private void OnMusicChanged(bool value) { RefreshIcons(); }

        private void RefreshIcons()
        {
            if (!built)
                return;
            soundImage.sprite = GameData.SfxOn.Value ? soundOn : soundOff;
            musicImage.sprite = GameData.MusicOn.Value ? musicOn : musicOff;
        }

        // ------------------------------------------------------------------ building

        private void Build()
        {
            if (built)
                return;

            soundOn = Resources.Load<Sprite>(ArtPath + "btn_sound_on");
            soundOff = Resources.Load<Sprite>(ArtPath + "btn_sound_off");
            musicOn = Resources.Load<Sprite>(ArtPath + "btn_music_on");
            musicOff = Resources.Load<Sprite>(ArtPath + "btn_music_off");
            Sprite exit = Resources.Load<Sprite>(ArtPath + "btn_exit");
            Sprite gear = Resources.Load<Sprite>(ArtPath + "btn_gear");

            GameObject root = new GameObject("QuickMenuOverlay", typeof(RectTransform));
            root.layer = gameObject.layer;
            root.transform.SetParent(transform, false);
            overlay = (RectTransform)root.transform;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;

            // Dim: tapping anywhere outside the buttons closes the menu.
            GameObject dimObject = new GameObject("Dim", typeof(RectTransform), typeof(Image), typeof(Button));
            dimObject.layer = gameObject.layer;
            dimObject.transform.SetParent(overlay, false);
            RectTransform dr = (RectTransform)dimObject.transform;
            dr.anchorMin = Vector2.zero;
            dr.anchorMax = Vector2.one;
            dr.offsetMin = Vector2.zero;
            dr.offsetMax = Vector2.zero;
            dim = dimObject.GetComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0f);
            dimObject.GetComponent<Button>().transition = Selectable.Transition.None;
            dimObject.GetComponent<Button>().onClick.AddListener(Close);

            gearProxy = MakeButton("Gear", gear, Close, false);
            RectTransform sound = MakeButton("Sound", soundOn, OnSoundClicked, true);
            RectTransform music = MakeButton("Music", musicOn, OnMusicClicked, true);
            RectTransform quit = MakeButton("Exit", exit, OnExitClicked, true);
            soundImage = sound.GetComponent<Image>();
            musicImage = music.GetComponent<Image>();

            items = new[] { sound, music, quit };
            itemGroups = new[] { sound.GetComponent<CanvasGroup>(), music.GetComponent<CanvasGroup>(), quit.GetComponent<CanvasGroup>() };

            // The proxy gear must sit above the sliding buttons so they appear from behind it.
            overlay.gameObject.SetActive(false);
            built = true;
            gearProxy.SetAsLastSibling();
        }

        private RectTransform MakeButton(string name, Sprite sprite, UnityAction onClick, bool withGroup)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup), typeof(UIClickSFX));
            go.layer = gameObject.layer;
            go.transform.SetParent(overlay, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(ButtonSize, ButtonSize);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            Button button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            return rt;
        }
    }
}
