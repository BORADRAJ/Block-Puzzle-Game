using System.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// Rate Us and Support popups, opened from Settings. 4–5 stars asks Google Play for its in-app review sheet (store
    /// page when the sheet cannot be shown); 1–3 stars swaps to Support, whose button opens the Discord invite.
    /// One instance on its own canvas above Settings; its dim layer blocks everything underneath.
    /// </summary>
    public sealed class RateUsPopup : MonoBehaviour
    {
        private enum State { Closed, Opening, Open, Switching, Closing }
        private enum Card { Rate, Support }

        // Layout measured on the reference designs (808 px wide card) and scaled to the 940-unit card.
        private const float CardWidth = 940f;
        private const float K = CardWidth / 808f;
        private const float RateHeight = 925f * K;
        private const float SupportHeight = 955f * K;
        private const string Res = "UI/SettingsPurple/";
        private const string Res2 = "UI/Settings2Purple/";
        private const string Art = "UI/RatePurple/";
        private static readonly Color Ink = new Color32(88, 24, 120, 255);
        private static readonly Color InkSoft = new Color32(140, 62, 170, 255);

        public static bool IsOpen => instance != null && instance.state != State.Closed;
        public static int ClosedFrame { get; private set; } = -1;

        private static RateUsPopup instance;

        private State state = State.Closed;
        private Card current;
        private Canvas canvas;
        private CanvasGroup group;
        private Image dim;
        private RectTransform rateCard, supportCard;
        private CanvasGroup rateGroup, supportGroup;
        private TextMeshProUGUI rateTitle, question, subtitle, lowLabel, highLabel;
        private TextMeshProUGUI supportTitle, supportText, linkText, joinLabel;
        private float fitScale = 1f;
        private float ignoreInputUntil;
        private bool focusLost;

        // ------------------------------------------------------------------ public API

        /// <summary>Opens the Rate Us card. A second call while it is open does nothing.</summary>
        public static void ShowRate()
        {
            Ensure();
            instance.Open(Card.Rate);
        }

        /// <summary>Opens the Support card directly.</summary>
        public static void ShowSupport()
        {
            Ensure();
            instance.Open(Card.Support);
        }

        private static void Ensure()
        {
            if (instance != null)
                return;
            GameObject go = new GameObject("RateUsPopup");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RateUsPopup>();
            instance.Build();
        }

        // ------------------------------------------------------------------ lifecycle

        private void OnEnable()
        {
            LanguageManager.Changed += RefreshTexts;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            LanguageManager.Changed -= RefreshTexts;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            DOTween.Kill(this);
            if (instance == this)
                instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (state != State.Closed)
                CloseImmediate();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                focusLost = true;
        }

        private void Update()
        {
            // Android Back closes this popup only; Settings stays open underneath.
            if (state == State.Open && Input.GetKeyDown(KeyCode.Escape))
                Close();
        }

        // ------------------------------------------------------------------ open / switch / close

        private void Open(Card card)
        {
            if (state != State.Closed)
                return;

            DOTween.Kill(this);
            RefreshTexts();
            Fit();
            current = card;
            canvas.gameObject.SetActive(true);
            state = State.Opening;
            ignoreInputUntil = Time.unscaledTime + 0.25f;
            group.blocksRaycasts = true;
            group.alpha = 1f;
            dim.color = new Color(0f, 0f, 0f, 0f);
            Show(rateCard, rateGroup, card == Card.Rate);
            Show(supportCard, supportGroup, card == Card.Support);

            RectTransform shown = card == Card.Rate ? rateCard : supportCard;
            CanvasGroup shownGroup = card == Card.Rate ? rateGroup : supportGroup;
            shownGroup.alpha = 0f;
            shown.localScale = Vector3.one * (fitScale * 0.8f);
            Sequence open = DOTween.Sequence().SetUpdate(true).SetId(this);
            open.Join(dim.DOFade(0.6f, 0.2f));
            open.Join(shownGroup.DOFade(1f, 0.18f));
            open.Join(shown.DOScale(fitScale, 0.32f).SetEase(Ease.OutBack));
            open.OnComplete(() => state = State.Open);
        }

        private static void Show(RectTransform card, CanvasGroup cardGroup, bool visible)
        {
            card.gameObject.SetActive(visible);
            cardGroup.alpha = visible ? 1f : 0f;
        }

        /// <summary>Rate Us → Support without dropping the dim layer.</summary>
        private void SwitchToSupport()
        {
            DOTween.Kill(this);
            state = State.Switching;
            ignoreInputUntil = Time.unscaledTime + 0.4f;
            Sequence s = DOTween.Sequence().SetUpdate(true).SetId(this);
            s.Join(rateGroup.DOFade(0f, 0.14f));
            s.Join(rateCard.DOScale(fitScale * 0.88f, 0.14f).SetEase(Ease.InSine));
            s.AppendCallback(() =>
            {
                rateCard.gameObject.SetActive(false);
                current = Card.Support;
                supportCard.gameObject.SetActive(true);
                supportGroup.alpha = 0f;
                supportCard.localScale = Vector3.one * (fitScale * 0.8f);
            });
            s.Append(supportGroup.DOFade(1f, 0.18f));
            s.Join(supportCard.DOScale(fitScale, 0.32f).SetEase(Ease.OutBack));
            s.OnComplete(() => state = State.Open);
        }

        private void Close()
        {
            if (state != State.Open || Time.unscaledTime < ignoreInputUntil)
                return;

            DOTween.Kill(this);
            state = State.Closing;
            ClosedFrame = Time.frameCount;
            RectTransform shown = current == Card.Rate ? rateCard : supportCard;
            CanvasGroup shownGroup = current == Card.Rate ? rateGroup : supportGroup;
            Sequence close = DOTween.Sequence().SetUpdate(true).SetId(this);
            close.Join(dim.DOFade(0f, 0.16f));
            close.Join(shownGroup.DOFade(0f, 0.16f));
            close.Join(shown.DOScale(fitScale * 0.88f, 0.16f).SetEase(Ease.InSine));
            close.OnComplete(CloseImmediate);
        }

        private void CloseImmediate()
        {
            DOTween.Kill(this);
            state = State.Closed;
            group.blocksRaycasts = false;
            canvas.gameObject.SetActive(false);
        }

        private void Fit()
        {
            RectTransform root = (RectTransform)canvas.transform;
            // Inside the safe area (clear of the notch and system bars), centred in it.
            Vector2 safe = SafeAreaManager.SafeSize(root.rect.size);
            float height = Mathf.Max(1f, safe.y);
            float width = Mathf.Max(1f, safe.x);
            // Leave room for the title pill and close button that stick out above the card.
            fitScale = Mathf.Min(1f, height * 0.88f / (SupportHeight + 80f * K), width * 0.94f / CardWidth);
            Vector2 centre = new Vector2(0f, -30f * K) + SafeAreaManager.CentreOffset(root.rect.size);
            if (rateCard != null)
                rateCard.anchoredPosition = centre;
            if (supportCard != null)
                supportCard.anchoredPosition = centre;
        }

        // ------------------------------------------------------------------ buttons

        private bool Ready => state == State.Open && Time.unscaledTime >= ignoreInputUntil;

        private void OnHighStars()
        {
            if (!Ready)
                return;
            Close();
            RequestReview();
        }

        private void OnLowStars()
        {
            if (!Ready)
                return;
            SwitchToSupport();
        }

        private void OnJoinCommunity()
        {
            if (!Ready)
                return;
            ignoreInputUntil = Time.unscaledTime + 1f; // one tap opens Discord once
            OpenExternal(SettingsLinks.DiscordUrl);
        }

        private void OnDimClicked()
        {
            if (Ready)
                Close();
        }

        // ------------------------------------------------------------------ store review

        /// <summary>
        /// Asks Google Play for its in-app review sheet. Play does not report whether the sheet appeared (it is rationed
        /// per player), so when the game never lost focus the store page is opened instead.
        /// </summary>
        private async void RequestReview()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            focusLost = false;
            string result = await ReviewFlow();
            if (this == null)
                return;
            Debug.Log("[RateUs] In-app review: " + result + (focusLost ? " (sheet shown)" : " (no sheet)"));
            if (result != "launched" || !focusLost)
                CallJava("openStore");
#else
            await Task.Yield();
            Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static Task<string> ReviewFlow()
        {
            var done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass java = new AndroidJavaClass("com.playcity.cloudsave.PlayReview"))
                    java.CallStatic("request", activity, new ReviewListener(done));
            }
            catch (AndroidJavaException e)
            {
                done.TrySetResult("failed: " + e.Message);
            }
            return done.Task;
        }

        private sealed class ReviewListener : AndroidJavaProxy
        {
            private readonly TaskCompletionSource<string> done;

            public ReviewListener(TaskCompletionSource<string> done) : base("com.playcity.cloudsave.PlayReview$Listener")
            {
                this.done = done;
            }

            [UnityEngine.Scripting.Preserve]
            public void onResult(string result) => done.TrySetResult(result);
        }

        private static bool CallJava(string method, params object[] extra)
        {
            try
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass java = new AndroidJavaClass("com.playcity.cloudsave.PlayReview"))
                {
                    object[] args = new object[extra.Length + 1];
                    args[0] = activity;
                    extra.CopyTo(args, 1);
                    java.CallStatic(method, args);
                }
                return true;
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[RateUs] " + e.Message);
                return false;
            }
        }
#endif

        /// <summary>Discord app when installed (Android hands discord.gg links to it), otherwise the browser.</summary>
        private static void OpenExternal(string url)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (CallJava("openLink", url))
                return;
#endif
            Application.OpenURL(url);
        }

        // ------------------------------------------------------------------ texts

        private void RefreshTexts()
        {
            if (rateTitle == null)
                return;
            rateTitle.text = LanguageManager.T("rate_us");
            question.text = LanguageManager.T("rate_question");
            subtitle.text = LanguageManager.T("rate_feedback");
            lowLabel.text = LanguageManager.T("rate_low");
            highLabel.text = LanguageManager.T("rate_high");
            supportTitle.text = LanguageManager.T("support_title");
            supportText.text = LanguageManager.T("support_join_text");
            joinLabel.text = LanguageManager.T("join_community");
            linkText.text = SettingsLinks.DiscordUrl.Replace("https://", string.Empty);
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4100; // above Settings (4000)
            CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1080f, 1920f);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            group = canvasGo.AddComponent<CanvasGroup>();

            dim = UiKit.MakeImage("Dim", canvasGo.transform, null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.Stretch(dim.rectTransform);
            Button dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.onClick.AddListener(OnDimClicked);

            rateCard = BuildCard("RateUsCard", canvasGo.transform, RateHeight, out rateGroup, out rateTitle);
            BuildRate(rateCard);
            supportCard = BuildCard("SupportCard", canvasGo.transform, SupportHeight, out supportGroup, out supportTitle);
            BuildSupport(supportCard);

            RefreshTexts();
            canvasGo.SetActive(false);
        }

        private RectTransform BuildCard(string name, Transform parent, float height, out CanvasGroup cardGroup, out TextMeshProUGUI title)
        {
            RectTransform root = UiKit.NewRect(name, parent);
            UiKit.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f * K), new Vector2(CardWidth, height));
            cardGroup = root.gameObject.AddComponent<CanvasGroup>();

            Image panel = UiKit.MakeImage("Panel", root, UiKit.LoadSprite(Res + "panel"), Color.white, true);
            panel.pixelsPerUnitMultiplier = 1f;
            UiKit.Stretch(panel.rectTransform);

            Image pill = UiKit.MakeImage("TitlePill", root, UiKit.LoadSprite(Res2 + "title_pill"), Color.white);
            pill.pixelsPerUnitMultiplier = 150f / (115f * K);
            Px(pill.rectTransform, 103, -60, 703, 55);
            title = UiKit.MakeText("Title", pill.transform, "", 100f, Color.white, TextAlignmentOptions.Center, false);
            TitleStyle.Apply(title, false);
            UiKit.Box(title.rectTransform, 0.12f, 0.08f, 0.88f, 0.92f);

            Image close = UiKit.MakeImage("Close", root, UiKit.LoadSprite(Res + "close"), Color.white, true);
            close.preserveAspect = true;
            Px(close.rectTransform, 691, -65, 796, 40);
            AddPress(close.gameObject, Close);
            return root;
        }

        private void BuildRate(RectTransform card)
        {
            Image stars = Picture("Stars", card, "rate_stars");
            Px(stars.rectTransform, 38, 105, 768, 475);
            // A slow shimmer keeps the stars lively without moving the layout.
            stars.rectTransform.DOScale(1.03f, 1.1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true)
                .SetLink(stars.gameObject, LinkBehaviour.PauseOnDisablePlayOnEnable);

            question = Text("Question", card, 54f, Ink, FontStyles.Normal);
            Px(question.rectTransform, 38, 530, 770, 605);
            subtitle = Text("Subtitle", card, 40f, InkSoft, FontStyles.Italic);
            Px(subtitle.rectTransform, 60, 605, 748, 660);

            lowLabel = Button(card, "OneToThreeStars", "btn_orange", 38, 705, 392, 843, OnLowStars, new Color32(150, 60, 0, 235));
            highLabel = Button(card, "FourToFiveStars", "btn_green", 416, 705, 770, 843, OnHighStars, new Color32(20, 90, 10, 235));
        }

        private void BuildSupport(RectTransform card)
        {
            Image art = Picture("Community", card, "support_discord");
            Px(art.rectTransform, 128, 70, 678, 424);
            art.rectTransform.DOAnchorPosY(art.rectTransform.anchoredPosition.y + 8f, 1.3f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true)
                .SetLink(art.gameObject, LinkBehaviour.PauseOnDisablePlayOnEnable);

            supportText = Text("Message", card, 60f, Ink, FontStyles.Normal);
            supportText.textWrappingMode = TextWrappingModes.Normal;
            supportText.lineSpacing = -24f;
            Px(supportText.rectTransform, 50, 435, 758, 585);

            // Invite chip: Discord badge, divider and the link (tapping it also joins).
            Sprite chipSprite = UiKit.Rounded("rate_invite_chip", 128, 40, new Color32(255, 246, 236, 255),
                new Color32(250, 236, 222, 255), new Color32(226, 200, 228, 255), 6, false);
            Image chip = UiKit.MakeImage("InviteChip", card, chipSprite, Color.white, true);
            chip.type = Image.Type.Sliced;
            Px(chip.rectTransform, 44, 610, 763, 737);
            AddPress(chip.gameObject, OnJoinCommunity);
            Image badge = Picture("DiscordBadge", card, "discord_icon");
            Px(badge.rectTransform, 75, 630, 165, 718);
            Image divider = UiKit.MakeImage("Divider", card, null, new Color32(220, 190, 220, 255));
            Px(divider.rectTransform, 189, 636, 193, 710);
            linkText = Text("Link", card, 52f, Ink, FontStyles.Normal);
            linkText.alignment = TextAlignmentOptions.Center;
            Px(linkText.rectTransform, 205, 636, 748, 712);

            joinLabel = Button(card, "JoinCommunity", "btn_green", 88, 785, 720, 913, OnJoinCommunity, new Color32(20, 90, 10, 235));
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Places r from reference pixels measured from the card's top-left corner.</summary>
        private static void Px(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2((x1 - x0) * K, (y1 - y0) * K);
            r.anchoredPosition = new Vector2((x0 + x1) * 0.5f * K, -(y0 + y1) * 0.5f * K);
        }

        private static Image Picture(string name, Transform parent, string sprite)
        {
            Image image = UiKit.MakeImage(name, parent, UiKit.LoadSprite(Art + sprite), Color.white);
            image.preserveAspect = true;
            return image;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, float size, Color color, FontStyles style)
        {
            TextMeshProUGUI t = UiKit.MakeText(name, parent, "", size, color, TextAlignmentOptions.Center, false);
            if (UiKit.BoldFont != null)
            {
                t.font = UiKit.BoldFont;
                t.fontStyle &= ~FontStyles.Bold;
            }
            t.fontStyle |= style;
            t.enableAutoSizing = true;
            t.fontSizeMin = 26f;
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private static TextMeshProUGUI Button(RectTransform card, string name, string sprite, float x0, float y0, float x1, float y1,
            UnityEngine.Events.UnityAction onClick, Color outline)
        {
            Image button = UiKit.MakeImage(name, card, UiKit.LoadSprite(Res2 + sprite), Color.white, true);
            float h = (y1 - y0) * K;
            button.pixelsPerUnitMultiplier = 140f / h;
            Px(button.rectTransform, x0, y0, x1, y1);
            TextMeshProUGUI label = Text("Label", button.transform, 60f, Color.white, FontStyles.UpperCase);
            label.outlineWidth = 0.24f;
            label.outlineColor = outline;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(h * 0.22f, h * 0.18f);
            label.rectTransform.offsetMax = new Vector2(-h * 0.22f, -h * 0.16f);
            AddPress(button.gameObject, onClick);
            return label;
        }

        private static void AddPress(GameObject target, UnityEngine.Events.UnityAction onClick)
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
