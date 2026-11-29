using System.Collections.Generic;
using DG.Tweening;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// The one Settings popup (profile, Sound / Music toggles, Languages, More Apps, Rate Us, Invite Friends, Social,
    /// Save Progress, Sync Data, Live Support, Delete Data, version, Privacy Policy / Terms) plus the language picker.
    /// Save Progress, Sync Data and the account page (tap the avatar) are handled by SyncStatusUI.
    /// Actions without a backend yet show an honest "Coming soon" toast. Built at runtime on its own persistent canvas, so it opens over any screen
    /// without reloading a scene. Open with <see cref="Show"/>.
    /// </summary>
    public sealed class SettingsPopupController : MonoBehaviour
    {
        private enum State { Closed, Opening, Open, Closing }

        // Purple UI theme. Settings layout from the design (panel 812x1280 px) scaled x1.158 to the 940-unit panel.
        private const string Res = "UI/SettingsPurple/";
        private const string Res2 = "UI/Settings2Purple/"; // Codex art for the profile/grid layout
        private const float K = 940f / 812f;
        private const float PanelWidth = 940f;
        private const float PanelHeight = 1280f * K;
        private static readonly Color Ink2 = new Color32(74, 20, 120, 255);
        private static readonly Color Ink = new Color32(62, 14, 85, 255);

        public static SettingsPopupController Instance { get; private set; }
        public static int ClosedFrame { get; private set; } = -1;
        public static bool IsOpen => Instance != null && Instance.state != State.Closed;

        private State state = State.Closed;
        private Canvas canvas;
        private CanvasGroup group;
        private RectTransform scaler;
        private Image dim;

        private RectTransform settingsPanel;
        private RectTransform languagePanel;
        private RectTransform accountPanel;
        private TextMeshProUGUI accountTitle;
        private SyncStatusUI cloud;
        private bool showingAccount;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI languageLabel, soundLabel, musicLabel, appsLabel, socialLabel;
        private TextMeshProUGUI rateLabel, inviteLabel, saveLabel, syncLabel, supportLabel, deleteLabel, privacyLabel, termsLabel;
        private TextMeshProUGUI versionText;
        private TextMeshProUGUI notificationsLabel;
        private Image soundToggleImage, musicToggleImage;
        private TextMeshProUGUI soundStateText, musicStateText;
        private TextMeshProUGUI languageTitle;
        private readonly List<LanguageRow> languageRows = new List<LanguageRow>();
        private TextMeshProUGUI toastText;
        private CanvasGroup toastGroup;
        private bool showingLanguages;
        private float ignoreInputUntil;

        private sealed class LanguageRow
        {
            public Image background;
            public TextMeshProUGUI label;
        }

        private int pendingLanguage;
        private TextMeshProUGUI selectLabel;

        // ------------------------------------------------------------------ public API

        public static void Show()
        {
            Ensure();
            Instance.Open();
        }

        public static void Hide()
        {
            if (Instance != null)
                Instance.Close();
        }

        private static void Ensure()
        {
            if (Instance != null)
                return;

            GameObject go = new GameObject("SettingsPopup");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SettingsPopupController>();
            Instance.Build();
        }

        // ------------------------------------------------------------------ lifecycle

        private void OnEnable()
        {
            LanguageManager.Changed += RefreshTexts;
            LocalNotificationManager.Changed += RefreshNotifications;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            LanguageManager.Changed -= RefreshTexts;
            LocalNotificationManager.Changed -= RefreshNotifications;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            DOTween.Kill(this);
            if (Instance == this)
                Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Never carry an open popup into another scene.
            if (state != State.Closed)
                CloseImmediate();
        }

        private void Update()
        {
            if (state == State.Closed || !Input.GetKeyDown(KeyCode.Escape))
                return;
            // Back belongs to Rate Us / Support while they are on top (or closed them this frame).
            if (RateUsPopup.IsOpen || RateUsPopup.ClosedFrame == Time.frameCount)
                return;

            // Escape / Android Back steps out of the language list first, then closes the popup.
            StepBack();
            ClosedFrame = Time.frameCount;
        }

        // ------------------------------------------------------------------ open / close

        private void Open()
        {
            if (state == State.Opening || state == State.Open)
                return;

            DOTween.Kill(this);
            RefreshTexts();
            RefreshToggles();
            FitToScreen();
            ShowLanguagesInstant(false);

            canvas.gameObject.SetActive(true);
            state = State.Opening;
            ignoreInputUntil = Time.unscaledTime + 0.2f;

            group.alpha = 0f;
            group.blocksRaycasts = true;
            group.interactable = true;
            dim.color = new Color(0f, 0f, 0f, 0f);
            scaler.localScale = Vector3.one * (FitScale * 0.82f);

            Sequence open = DOTween.Sequence().SetUpdate(true).SetId(this);
            open.Join(group.DOFade(1f, 0.18f));
            open.Join(dim.DOFade(0.72f, 0.2f)); // see-through dim: the screen behind stays visible
            open.Join(scaler.DOScale(FitScale, 0.3f).SetEase(Ease.OutBack));
            open.OnComplete(() => state = State.Open);
        }

        private void Close()
        {
            if (state == State.Closed || state == State.Closing)
                return;
            if (Time.unscaledTime < ignoreInputUntil)
                return;

            DOTween.Kill(this);
            state = State.Closing;
            group.interactable = false;
            ClosedFrame = Time.frameCount;

            Sequence close = DOTween.Sequence().SetUpdate(true).SetId(this);
            close.Join(group.DOFade(0f, 0.16f));
            close.Join(dim.DOFade(0f, 0.16f));
            close.Join(scaler.DOScale(FitScale * 0.88f, 0.16f).SetEase(Ease.InSine));
            close.OnComplete(CloseImmediate);
        }

        private void CloseImmediate()
        {
            DOTween.Kill(this);
            state = State.Closed;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            canvas.gameObject.SetActive(false);
        }

        private float FitScale { get; set; } = 1f;

        private void FitToScreen()
        {
            // Keep the whole popup inside the safe area (clear of the notch and system bars) on any display.
            RectTransform rootRect = (RectTransform)canvas.transform;
            Vector2 safe = SafeAreaManager.SafeSize(rootRect.rect.size);
            float height = Mathf.Max(1f, safe.y);
            float width = Mathf.Max(1f, safe.x);
            FitScale = Mathf.Min(1f, height * 0.92f / PanelHeight, width * 0.97f / PanelWidth);
            scaler.anchoredPosition = SafeAreaManager.CentreOffset(rootRect.rect.size);
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4000;
            CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1080f, 1920f);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            group = canvasGo.AddComponent<CanvasGroup>();

            // Dim layer: tapping outside the card closes the popup.
            dim = UiKit.MakeImage("Dim", canvasGo.transform, null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.Stretch(dim.rectTransform);
            Button dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.onClick.AddListener(OnDimClicked);

            scaler = UiKit.NewRect("Card", canvasGo.transform);
            UiKit.Place(scaler, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PanelWidth, PanelHeight));

            settingsPanel = BuildPanel("SettingsPanel", out titleText);
            BuildSettingsContent(settingsPanel);

            languagePanel = BuildPanel("LanguagePanel", out languageTitle);
            BuildLanguageContent(languagePanel);

            accountPanel = BuildPanel("AccountPanel", out accountTitle);
            BuildToast(canvasGo.transform);
            cloud = gameObject.AddComponent<SyncStatusUI>();
            cloud.Build(saveLabel, syncLabel, accountPanel, accountTitle, ShowToast);
            canvasGo.SetActive(false);
        }

        private RectTransform BuildPanel(string name, out TextMeshProUGUI title)
        {
            Sprite panelSprite = UiKit.LoadSprite(Res + "panel");
            Image panel = UiKit.MakeImage(name, scaler, panelSprite, Color.white, true);
            panel.pixelsPerUnitMultiplier = 1f;
            UiKit.Stretch(panel.rectTransform);

            // Chunky purple pill straddling the top edge, as in the design.
            Image plaque = UiKit.MakeImage("TitlePlaque", panel.transform, UiKit.LoadSprite(Res2 + "title_pill"), Color.white, false);
            plaque.pixelsPerUnitMultiplier = 150f / (122f * K);
            UiKit.Place(plaque.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f * K), new Vector2(480f * K, 122f * K));

            title = UiKit.MakeText("Title", panel.transform, "Settings", 120f, Color.white, TextAlignmentOptions.Center, false);
            TitleStyle.Apply(title, false); // the game's shared title look
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -12f * K), new Vector2(440f * K, 112f * K));

            Image close = UiKit.MakeImage("Close", panel.transform, UiKit.LoadSprite(Res + "close"), Color.white, true);
            close.preserveAspect = true;
            UiKit.Place(close.rectTransform, new Vector2(1f, 1f), new Vector2(-57f * K, -22f * K), new Vector2(96f * K, 96f * K));
            AddPressFeedback(close.gameObject, OnCloseClicked);
            return panel.rectTransform;
        }

        /// <summary>Places r from design pixels measured from the panel's top-left corner (812 x 1280 px panel).</summary>
        private static void PanelPx(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2((x1 - x0) * K, (y1 - y0) * K);
            r.anchoredPosition = new Vector2((x0 + x1) * 0.5f * K, -(y0 + y1) * 0.5f * K);
        }

        private static Image Art(string name, Transform parent, string sprite, bool raycast = false)
        {
            Image image = UiKit.MakeImage(name, parent, UiKit.LoadSprite(Res2 + sprite), Color.white, raycast);
            if (image.type != Image.Type.Sliced)
                image.preserveAspect = true;
            return image;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = UiKit.MakeText(name, parent, name, size, color, align, false);
            if (UiKit.BoldFont != null)
            {
                t.font = UiKit.BoldFont;
                t.fontStyle &= ~FontStyles.Bold; // real ExtraBold weight, no faux bold
            }
            t.enableAutoSizing = true;
            t.fontSizeMin = 24f;
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private void BuildSettingsContent(RectTransform panel)
        {
            // Profile card: avatar with edit badge, Sound and Music pills.
            Image card = Art("ProfileCard", panel, "inner_card");
            card.preserveAspect = false;
            PanelPx(card.rectTransform, 35, 103, 775, 340);
            Image portrait = Art("Avatar", panel, "avatar_chef");
            PanelPx(portrait.rectTransform, 72, 134, 244, 309);
            Image frame = Art("AvatarFrame", panel, "avatar_frame", true);
            PanelPx(frame.rectTransform, 56, 118, 260, 325);
            AddPressFeedback(frame.gameObject, () => ShowAccount(true));
            Image edit = Art("EditBadge", frame.transform, "badge_edit");
            UiKit.Box(edit.rectTransform, 0.71f, -0.04f, 1.06f, 0.31f);

            soundToggleImage = AddPill(panel, "SoundToggle", 303, "glyph_sound", out soundStateText,
                () => ToggleValue(GameData.SfxOn, soundToggleImage));
            soundLabel = Label("SoundLabel", panel, 66f, Ink, TextAlignmentOptions.Center);
            PanelPx(soundLabel.rectTransform, 310, 236, 495, 300);
            Image divider = UiKit.MakeImage("Divider", panel, null, new Color32(214, 190, 220, 255));
            PanelPx(divider.rectTransform, 526, 158, 529, 290);
            musicToggleImage = AddPill(panel, "MusicToggle", 553, "glyph_music", out musicStateText,
                () => ToggleValue(GameData.MusicOn, musicToggleImage));
            musicLabel = Label("MusicLabel", panel, 66f, Ink, TextAlignmentOptions.Center);
            PanelPx(musicLabel.rectTransform, 560, 236, 745, 300);

            // Lavender grid.
            languageLabel = AddLavender(panel, "Languages", 38, 368, 396, 480, "icon_globe", () => ShowLanguages(true));
            appsLabel = AddLavender(panel, "MoreApps", 416, 368, 775, 480, "icon_apps", () => OpenLink(SettingsLinks.MoreAppsUrl));
            rateLabel = AddLavender(panel, "RateUs", 38, 500, 396, 612, "icon_star", OpenRateUs);
            inviteLabel = AddLavender(panel, "InviteFriends", 416, 500, 775, 612, "icon_friends", () => OpenLink(""));
            socialLabel = AddLavender(panel, "Social", 38, 633, 396, 745, "icon_share", () => OpenLink(SettingsLinks.SocialUrl));
            // Daily reminders: one toggle for all three; the second line shows On / Off / Blocked by the phone.
            notificationsLabel = AddLavender(panel, "Notifications", 416, 633, 775, 745, "icon_bell", OnNotificationsClicked);
            notificationsLabel.richText = true;
            notificationsLabel.lineSpacing = -28f;

            // Account / data tray.
            Image tray = Art("DataTray", panel, "inner_card");
            tray.preserveAspect = false;
            PanelPx(tray.rectTransform, 25, 778, 787, 1085);
            saveLabel = AddAction(panel, "SaveProgress", "btn_purple", "glyph_cloud_up", 43, 805, 400, 922, () => cloud.Save());
            syncLabel = AddAction(panel, "SyncData", "btn_green", "glyph_sync", 416, 805, 768, 922, () => cloud.Sync());
            supportLabel = AddAction(panel, "LiveSupport", "btn_orange", "glyph_headset", 43, 945, 400, 1061, () => OpenLink(""));
            deleteLabel = AddAction(panel, "DeleteData", "btn_red", "glyph_trash", 416, 945, 768, 1061, () => OpenLink(""));

            // Version between two rules, then the legal links.
            Image ruleL = UiKit.MakeImage("RuleLeft", panel, null, new Color32(120, 100, 140, 255));
            PanelPx(ruleL.rectTransform, 80, 1131, 276, 1133);
            Image ruleR = UiKit.MakeImage("RuleRight", panel, null, new Color32(120, 100, 140, 255));
            PanelPx(ruleR.rectTransform, 525, 1131, 732, 1133);
            versionText = Label("Version", panel, 58f, Ink, TextAlignmentOptions.Center);
            PanelPx(versionText.rectTransform, 280, 1100, 522, 1160);
            privacyLabel = AddLink(panel, "PrivacyPolicy", 70, 1172, 320, 1228, TextAlignmentOptions.Left, () => OpenLink(SettingsLinks.PrivacyUrl));
            termsLabel = AddLink(panel, "TermsOfService", 460, 1172, 752, 1228, TextAlignmentOptions.Right, () => OpenLink(SettingsLinks.TermsUrl));
        }

        /// <summary>Sound / Music pill: live "On"/"Off" on the left, white glyph in the round end.</summary>
        private Image AddPill(RectTransform panel, string name, float x0, string glyph, out TextMeshProUGUI state,
            UnityEngine.Events.UnityAction onClick)
        {
            // Pill art is 2.87:1 with its round end at 73-96% of the width: size the rect to that shape
            // (no squashing) and centre the white glyph in the round end.
            Image pill = Art(name, panel, "toggle_on", true);
            pill.preserveAspect = false;
            PanelPx(pill.rectTransform, x0 - 14, 154, x0 + 211, 232);
            Image icon = Art("Glyph", pill.transform, glyph);
            UiKit.Box(icon.rectTransform, 0.755f, 0.2f, 0.94f, 0.8f);
            state = Label("State", pill.transform, 56f, Color.white, TextAlignmentOptions.Center);
            state.outlineWidth = 0.22f;
            state.outlineColor = new Color32(23, 98, 14, 255);
            UiKit.Box(state.rectTransform, 0.08f, 0.12f, 0.70f, 0.88f);
            Button button = pill.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            return pill;
        }

        private TextMeshProUGUI AddLavender(RectTransform panel, string name, float x0, float y0, float x1, float y1,
            string icon, UnityEngine.Events.UnityAction onClick)
        {
            Image button = Art(name, panel, "btn_lavender", true);
            button.preserveAspect = false;
            button.pixelsPerUnitMultiplier = 140f / ((y1 - y0) * K);
            PanelPx(button.rectTransform, x0, y0, x1, y1);
            float h = (y1 - y0) * K, w = (x1 - x0) * K;
            Image chip = Art("Chip", button.transform, "chip_cream");
            UiKit.Place(chip.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f * K + h * 0.34f, 3f), new Vector2(h * 0.68f, h * 0.68f));
            Image glyph = Art("Icon", chip.transform, icon);
            UiKit.Box(glyph.rectTransform, 0.16f, 0.16f, 0.84f, 0.84f);
            TextMeshProUGUI label = Label("Label", button.transform, 58f, Ink, TextAlignmentOptions.Center);
            float left = 30f * K + h * 0.68f + 10f;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(left + 4f, h * 0.14f);
            label.rectTransform.offsetMax = new Vector2(-w * 0.07f, -h * 0.1f);
            AddPressFeedback(button.gameObject, onClick);
            return label;
        }

        private TextMeshProUGUI AddAction(RectTransform panel, string name, string sprite, string glyph,
            float x0, float y0, float x1, float y1, UnityEngine.Events.UnityAction onClick)
        {
            Image button = Art(name, panel, sprite, true);
            button.preserveAspect = false;
            button.pixelsPerUnitMultiplier = 140f / ((y1 - y0) * K);
            PanelPx(button.rectTransform, x0, y0, x1, y1);
            float h = (y1 - y0) * K;
            Image icon = Art("Glyph", button.transform, glyph);
            UiKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f * K + h * 0.32f, 3f), new Vector2(h * 0.62f, h * 0.62f));
            TextMeshProUGUI label = Label("Label", button.transform, 50f, Color.white, TextAlignmentOptions.Center);
            label.outlineWidth = 0.26f;
            label.outlineColor = new Color32(40, 12, 50, 230);
            label.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.06f);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            float w = (x1 - x0) * K;
            label.rectTransform.offsetMin = new Vector2(26f * K + h * 0.66f + 8f, h * 0.18f);
            label.rectTransform.offsetMax = new Vector2(-w * 0.07f, -h * 0.14f);
            AddPressFeedback(button.gameObject, onClick);
            return label;
        }

        private TextMeshProUGUI AddLink(RectTransform panel, string name, float x0, float y0, float x1, float y1,
            TextAlignmentOptions align, UnityEngine.Events.UnityAction onClick)
        {
            TextMeshProUGUI link = Label(name, panel, 50f, Ink2, align);
            link.fontStyle |= FontStyles.Underline;
            link.raycastTarget = true;
            PanelPx(link.rectTransform, x0, y0, x1, y1);
            AddPressFeedback(link.gameObject, onClick);
            return link;
        }

        // Select Language popup: two-column grid of glossy buttons (the chosen one green) and a SELECT button.
        private static readonly Color LangTint = new Color(0.82f, 0.74f, 0.96f, 1f);
        private static readonly Color32 LangOutline = new Color32(70, 30, 140, 255);
        private static readonly Color32 PickedOutline = new Color32(24, 100, 14, 255);
        private const float LangShrink = 125f; // design px trimmed from top and bottom: the picker is shorter than Settings

        private void BuildLanguageContent(RectTransform panel)
        {
            panel.offsetMin = new Vector2(0f, LangShrink * K);
            panel.offsetMax = new Vector2(0f, -LangShrink * K);
            // "SELECT LANGUAGE" needs a wider pill than "SETTINGS".
            ((RectTransform)panel.Find("TitlePlaque")).sizeDelta = new Vector2(690f * K, 122f * K);
            ((RectTransform)panel.Find("Title")).sizeDelta = new Vector2(630f * K, 112f * K);

            const float top = 150f, rowHeight = 120f, pitch = 138f;
            float[] cols = { 40f, 420f };
            const float colWidth = 352f;
            for (int i = 0; i < LanguageManager.All.Length; i++)
            {
                int captured = i;
                float x0 = cols[i % 2], y0 = top + pitch * (i / 2);
                Image button = Art("Lang_" + LanguageManager.All[i].Code, panel, "btn_lavender", true);
                button.preserveAspect = false;
                button.pixelsPerUnitMultiplier = 140f / (rowHeight * K);
                PanelPx(button.rectTransform, x0, y0, x0 + colWidth, y0 + rowHeight);

                TextMeshProUGUI label = Label("Label", button.transform, 62f, Color.white, TextAlignmentOptions.Center);
                label.text = LanguageManager.All[i].NativeName;
                label.fontStyle |= FontStyles.UpperCase;
                label.fontSizeMin = 30f;
                label.outlineWidth = 0.28f;
                label.outlineColor = LangOutline;
                label.rectTransform.anchorMin = new Vector2(0.06f, 0.12f);
                label.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;

                languageRows.Add(new LanguageRow { background = button, label = label });
                AddPressFeedback(button.gameObject, () => OnLanguagePicked(captured));
            }

            Image select = Art("SelectButton", panel, "btn_green", true);
            select.preserveAspect = false;
            select.pixelsPerUnitMultiplier = 140f / (120f * K);
            PanelPx(select.rectTransform, 196f, 858f, 616f, 978f);
            selectLabel = Label("Label", select.transform, 84f, Color.white, TextAlignmentOptions.Center);
            selectLabel.fontStyle |= FontStyles.UpperCase;
            selectLabel.outlineWidth = 0.3f;
            selectLabel.outlineColor = PickedOutline;
            selectLabel.rectTransform.anchorMin = new Vector2(0.1f, 0.14f);
            selectLabel.rectTransform.anchorMax = new Vector2(0.9f, 0.9f);
            selectLabel.rectTransform.offsetMin = selectLabel.rectTransform.offsetMax = Vector2.zero;
            AddPressFeedback(select.gameObject, OnLanguageConfirmed);
        }

        private RectTransform MakeRow(RectTransform parent, string name, float top, string iconName,
            out TextMeshProUGUI label, float height = 143f)
        {
            Sprite rowSprite = UiKit.LoadSprite(Res + "row");
            Image row = UiKit.MakeImage(name, parent, rowSprite, Color.white, true);
            row.pixelsPerUnitMultiplier = 1.2f;
            RectTransform rect = row.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(822f, height);
            rect.anchoredPosition = new Vector2(0f, -top);

            float labelLeft = 60f;
            if (!string.IsNullOrEmpty(iconName))
            {
                Image icon = UiKit.MakeImage("Icon", rect, UiKit.LoadSprite(Res + iconName), Color.white);
                icon.preserveAspect = true;
                UiKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(105f, 0f), new Vector2(118f, 108f));
                labelLeft = 199f;
            }

            label = UiKit.MakeText("Label", rect, name, 58f, Ink, TextAlignmentOptions.Left, false);
            label.enableAutoSizing = true;
            label.fontSizeMin = 34f;
            label.fontSizeMax = 58f;
            label.characterSpacing = -6f;
            RectTransform lr = label.rectTransform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(labelLeft, 0f);
            lr.offsetMax = new Vector2(-250f, 0f);
            return rect;
        }

        private void BuildToast(Transform parent)
        {
            Image bg = UiKit.MakeImage("Toast", parent, UiKit.Rounded("settings_toast", 64, 28, new Color32(70, 30, 12, 235), new Color32(70, 30, 12, 235), new Color32(255, 220, 160, 255), 3, false), Color.white);
            UiKit.Place(bg.rectTransform, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(560f, 96f));
            toastGroup = bg.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastText = UiKit.MakeText("Text", bg.transform, "", 44f, Color.white, TextAlignmentOptions.Center, false);
            toastText.enableAutoSizing = true;
            toastText.fontSizeMin = 22f;
            toastText.fontSizeMax = 44f;
            UiKit.Stretch(toastText.rectTransform, 12f);
        }

        // ------------------------------------------------------------------ behaviour

        private void OnDimClicked()
        {
            if (Time.unscaledTime < ignoreInputUntil)
                return;
            StepBack();
        }

        private void OnCloseClicked() => StepBack();

        private void StepBack()
        {
            if (showingLanguages)
                ShowLanguages(false);
            else if (showingAccount)
                ShowAccount(false);
            else
                Close();
        }

        private void ShowAccount(bool show)
        {
            if (showingAccount == show || state != State.Open)
                return;
            showingAccount = show;
            cloud.Refresh();
            RectTransform to = show ? accountPanel : settingsPanel;
            (show ? settingsPanel : accountPanel).gameObject.SetActive(false);
            to.gameObject.SetActive(true);
            to.DOKill();
            to.localScale = Vector3.one * 0.94f;
            to.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetUpdate(true).SetId(this);
        }

        private void ToggleValue(ObservableValue<bool> value, Image image)
        {
            if (state != State.Open)
                return;

            value.Value = !value.Value;
            ApplyToggleSprite(image, value.Value, true);
        }

        private void RefreshToggles()
        {
            ApplyToggleSprite(soundToggleImage, GameData.SfxOn.Value, false);
            ApplyToggleSprite(musicToggleImage, GameData.MusicOn.Value, false);
        }

        private void ApplyToggleSprite(Image image, bool on, bool animate)
        {
            image.sprite = UiKit.LoadSprite(Res2 + (on ? "toggle_on" : "toggle_off"));
            TextMeshProUGUI state = image == soundToggleImage ? soundStateText : musicStateText;
            if (state != null)
            {
                state.text = LanguageManager.T(on ? "on" : "off");
                state.outlineColor = on ? new Color32(23, 98, 14, 255) : new Color32(90, 90, 100, 255);
            }
            image.rectTransform.DOKill(true);
            image.rectTransform.localScale = Vector3.one;
            if (animate)
                image.rectTransform.DOPunchScale(Vector3.one * 0.14f, 0.25f, 6, 0.8f).SetUpdate(true);
        }

        private void ShowLanguages(bool show)
        {
            if (showingLanguages == show || state != State.Open)
                return;

            showingLanguages = show;
            RectTransform from = show ? settingsPanel : languagePanel;
            RectTransform to = show ? languagePanel : settingsPanel;
            RefreshLanguageRows();

            from.DOKill();
            to.DOKill();
            if (show)
                pendingLanguage = LanguageManager.Index;
            RefreshLanguageRows();
            to.gameObject.SetActive(true);
            to.localScale = Vector3.one * 0.94f;
            Sequence swap = DOTween.Sequence().SetUpdate(true).SetId(this);
            swap.Append(to.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
            from.gameObject.SetActive(false);
        }

        private void ShowLanguagesInstant(bool show)
        {
            showingLanguages = show;
            showingAccount = false;
            accountPanel.gameObject.SetActive(false);
            accountPanel.localScale = Vector3.one;
            settingsPanel.gameObject.SetActive(!show);
            languagePanel.gameObject.SetActive(show);
            settingsPanel.localScale = Vector3.one;
            languagePanel.localScale = Vector3.one;
        }

        private void OnLanguagePicked(int index)
        {
            if (state != State.Open)
                return;
            pendingLanguage = index;
            RefreshLanguageRows();
        }

        private void OnLanguageConfirmed()
        {
            if (state != State.Open)
                return;
            LanguageManager.Set(pendingLanguage);
            ShowLanguages(false);
        }

        private void RefreshLanguageRows()
        {
            Sprite normal = UiKit.LoadSprite(Res2 + "btn_lavender");
            Sprite picked = UiKit.LoadSprite(Res2 + "btn_green");
            for (int i = 0; i < languageRows.Count; i++)
            {
                bool selected = i == pendingLanguage;
                languageRows[i].background.sprite = selected ? picked : normal;
                languageRows[i].background.color = selected ? Color.white : LangTint;
                languageRows[i].label.outlineColor = selected ? PickedOutline : LangOutline;
            }
        }

        private void RefreshTexts()
        {
            if (canvas == null)
                return;

            titleText.text = LanguageManager.T("settings");
            languageTitle.text = LanguageManager.T("select_language");
            if (selectLabel != null)
                selectLabel.text = LanguageManager.T("select");
            languageLabel.text = LanguageManager.T("languages");
            soundLabel.text = LanguageManager.T("sound");
            musicLabel.text = LanguageManager.T("music");
            appsLabel.text = LanguageManager.T("more_apps");
            socialLabel.text = LanguageManager.T("social");
            rateLabel.text = LanguageManager.T("rate_us");
            inviteLabel.text = LanguageManager.T("invite_friends");
            cloud.Refresh(); // Save Progress and Sync Data show what they are doing
            supportLabel.text = LanguageManager.T("live_support");
            deleteLabel.text = LanguageManager.T("delete_data");
            privacyLabel.text = LanguageManager.T("privacy_policy");
            termsLabel.text = LanguageManager.T("terms_of_service");
            versionText.text = LanguageManager.T("version") + " " + Application.version;
            RefreshNotifications();
            RefreshToggles();
            RefreshLanguageRows();
        }

        private void OnNotificationsClicked()
        {
            if (state == State.Open)
                LocalNotificationManager.Toggle(key => ShowToast(LanguageManager.T(key)));
        }

        private void RefreshNotifications()
        {
            if (notificationsLabel == null)
                return;
            string stateText, color;
            switch (LocalNotificationManager.CurrentStatus)
            {
                case LocalNotificationManager.Status.On: stateText = LanguageManager.T("on"); color = "#2E9A1C"; break;
                case LocalNotificationManager.Status.Blocked: stateText = LanguageManager.T("blocked"); color = "#D2342C"; break;
                default: stateText = LanguageManager.T("off"); color = "#8A7A98"; break;
            }
            notificationsLabel.text = LanguageManager.T("notifications") + "\n<size=82%><color=" + color + ">" + stateText + "</color></size>";
        }

        private void OpenRateUs()
        {
            if (state == State.Open)
                RateUsPopup.ShowRate();
        }

        private void OpenLink(string url)
        {
            if (state != State.Open)
                return;

            if (string.IsNullOrEmpty(url))
            {
                ShowToast(LanguageManager.T("coming_soon"));
                return;
            }

            Application.OpenURL(url);
        }

        private void ShowToast(string message)
        {
            toastText.text = message;
            toastGroup.DOKill();
            toastGroup.alpha = 0f;
            Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(toastGroup);
            s.Append(toastGroup.DOFade(1f, 0.15f));
            s.AppendInterval(1.4f);
            s.Append(toastGroup.DOFade(0f, 0.3f));
        }

        /// <summary>Button with a quick press-squash so every tap feels responsive.</summary>
        private static void AddPressFeedback(GameObject target, UnityEngine.Events.UnityAction onClick)
        {
            Button button = target.GetComponent<Button>();
            if (button == null)
                button = target.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                RectTransform rect = (RectTransform)target.transform;
                rect.DOKill(true);
                rect.DOPunchScale(Vector3.one * -0.05f, 0.18f, 6, 0.8f).SetUpdate(true);
                onClick();
            });
        }
    }
}
