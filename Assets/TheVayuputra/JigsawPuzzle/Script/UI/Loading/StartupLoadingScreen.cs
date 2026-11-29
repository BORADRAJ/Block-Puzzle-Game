using System;
using DG.Tweening;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// App-launch screen: sunny garden scene, wooden logo, native-ad slot at the top, "Loading..." with an
    /// orange-framed purple bar, then the Play button. After Play it keeps the same scene and shows tips while
    /// the home screen loads (as in the reference flow).
    /// </summary>
    public sealed class StartupLoadingScreen : LoadingPresentation
    {
        private RectTransform adArea;
        private RectTransform spinner;
        private RectTransform logoBox;
        private RectTransform logoArt;
        private RectTransform messageBox;
        private RectTransform hintBox;
        private RectTransform startBox;
        private CanvasGroup startGroup;
        private Button startButton;
        private Image startGlow;
        private RectTransform sparkleLayer;
        private Action startAction;
        private Tween startPulse;
        private Tween layoutTween;
        private Tween adPulse;
        private bool entered;

        public override RectTransform AdArea => adArea;
        public override bool IsStartButtonVisible => startGroup != null && startGroup.gameObject.activeSelf;
        protected override bool ShowTipOnEnter => false;
        protected override float TipInterval => 3.2f;

        protected override void BuildBackground(RectTransform full)
        {
            Cover("Background", full, Art("Startup/startup_bg"), new Color32(120, 200, 255, 255), new Color32(110, 200, 90, 255));
        }

        protected override void BuildContent(RectTransform safe)
        {
            // Native-ad slot. The SDK draws the ad over this band; the panel and spinner show while it loads.
            adArea = UiKit.NewRect("AdArea", safe);
            Sprite panel = UiKit.Rounded("loading_startup_adpanel", 128, 28, new Color32(255, 255, 255, 235),
                new Color32(246, 240, 255, 235), new Color32(255, 255, 255, 255), 3, false);
            Image adPanel = UiKit.MakeImage("AdBackdrop", adArea, panel, Color.white);
            UiKit.Stretch(adPanel.rectTransform);
            spinner = UiKit.NewRect("Spinner", adArea);
            UiKit.Place(spinner, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            Image ring = UiKit.MakeImage("Ring", spinner, UiKit.SpinnerRing(), new Color32(140, 80, 220, 255));
            UiKit.Stretch(ring.rectTransform);

            // Logo with twinkles around it.
            logoBox = UiKit.NewRect("Logo", safe);
            logoArt = Picture("Art", logoBox, Art("Startup/logo_wood"), Color.white).rectTransform;
            UiKit.Stretch(logoArt);
            if (Art("Startup/logo_wood") == null)
            {
                logoArt.GetComponent<Image>().enabled = false;
                TextMeshProUGUI title = Label("Title", logoArt, 120f, 60f, new Color32(255, 214, 60, 255), new Color32(110, 50, 10, 255), 0.25f);
                title.text = "Picture Puzzle\n<size=60%>Solitaire Jigsaw</size>";
            }

            sparkleLayer = UiKit.NewRect("Sparkles", logoBox);
            UiKit.Stretch(sparkleLayer);
            Sprite sparkle = Art("Startup/sparkle") ?? UiKit.SoftCircle();
            Vector2[] spots = { new Vector2(0.08f, 0.78f), new Vector2(0.93f, 0.66f), new Vector2(0.2f, 0.12f), new Vector2(0.84f, 0.16f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Image s = UiKit.MakeImage("Sparkle" + i, sparkleLayer, sparkle, Color.white);
                s.preserveAspect = true;
                UiKit.Place(s.rectTransform, spots[i], Vector2.zero, new Vector2(i % 2 == 0 ? 90f : 64f, i % 2 == 0 ? 90f : 64f));
            }

            messageBox = UiKit.NewRect("Message", safe);
            MessageText = Label("Text", messageBox, 100f, 56f, Color.white, new Color32(28, 40, 110, 255), 0.3f);
            // Chunky white title with a navy outline and drop shadow, as in the startup reference.
            Style(MessageText, Color.white, new Color32(30, 42, 112, 255), 0.4f, new Color32(20, 28, 80, 235), 1f, 0f, 0.08f);

            hintBox = UiKit.NewRect("Hint", safe);
            HintGroup = hintBox.gameObject.AddComponent<CanvasGroup>();
            // Soft purple pill so the tip stays readable over the busy garden scene.
            Sprite pill = UiKit.Rounded("loading_startup_tip", 96, 46, new Color32(110, 50, 180, 170),
                new Color32(80, 30, 150, 170), new Color32(255, 255, 255, 90), 3, false);
            Image backing = UiKit.MakeImage("Backing", hintBox, pill, Color.white);
            backing.type = Image.Type.Sliced;
            backing.pixelsPerUnitMultiplier = 1.4f;
            backing.rectTransform.anchorMin = new Vector2(-0.02f, -0.05f);
            backing.rectTransform.anchorMax = new Vector2(1.02f, 1.05f);
            backing.rectTransform.offsetMin = backing.rectTransform.offsetMax = Vector2.zero;
            HintText = Label("Text", hintBox, 44f, 28f, Color.white, new Color32(60, 30, 110, 255), 0.18f);
            HintText.rectTransform.anchorMin = new Vector2(0.04f, 0f);
            HintText.rectTransform.anchorMax = new Vector2(0.96f, 1f);

            // Orange frame cropped to 886x107; its dark track spans x 3.4%-96.6%, y 23.4%-80.4%.
            Sprite frame = SlicedArt("Startup/bar_frame_orange") ?? UiKit.Rounded("loading_frame_orange", 96, 46,
                new Color32(255, 196, 70, 255), new Color32(214, 120, 20, 255), new Color32(255, 255, 255, 255), 5, true);
            Sprite track = SlicedArt("Startup/bar_frame_orange") == null
                ? UiKit.Rounded("loading_track_dark", 96, 46, new Color32(52, 40, 36, 255), new Color32(70, 54, 48, 255), new Color32(40, 30, 26, 255), 2, false)
                : null;
            BuildBar(safe, frame, track, new Vector4(0.034f, 0.234f, 0.966f, 0.804f), "Startup/bar_fill_purple",
                new Color32(190, 110, 255, 255), new Color32(120, 50, 210, 255), 886f / 107f,
                Color.white, new Color32(70, 20, 120, 255), new Color32(40, 10, 80, 200));

            BuildStartButton(safe);

            TextMeshProUGUI version = Label("Version", safe, 44f, 26f, Color.white, new Color32(30, 30, 30, 255), 0.3f);
            version.alignment = TextAlignmentOptions.BottomLeft;
            version.rectTransform.anchorMin = new Vector2(0.04f, 0.012f);
            version.rectTransform.anchorMax = new Vector2(0.5f, 0.05f);
            version.text = "Vr:" + Application.version;
        }

        private void BuildStartButton(RectTransform safe)
        {
            startBox = UiKit.NewRect("PlayButton", safe);
            startGroup = startBox.gameObject.AddComponent<CanvasGroup>();

            startGlow = UiKit.MakeImage("Glow", startBox, UiKit.SoftCircle(), new Color(1f, 1f, 0.7f, 0.5f));
            startGlow.rectTransform.anchorMin = new Vector2(-0.1f, -0.4f);
            startGlow.rectTransform.anchorMax = new Vector2(1.1f, 1.4f);
            startGlow.rectTransform.offsetMin = startGlow.rectTransform.offsetMax = Vector2.zero;

            Sprite fallback = UiKit.Rounded("loading_play", 128, 60, new Color32(130, 230, 60, 255),
                new Color32(40, 160, 30, 255), new Color32(255, 255, 255, 255), 6, true);
            Image button = MakeSliced("Button", startBox, SlicedArt("Startup/btn_play"), fallback);
            button.raycastTarget = true;
            UiKit.Stretch(button.rectTransform);
            startButton = button.gameObject.AddComponent<Button>();
            startButton.targetGraphic = button;
            startButton.transition = Selectable.Transition.None;
            startButton.onClick.AddListener(OnStartPressed);

            Sprite iconSprite = Art("Startup/icon_play");
            if (iconSprite != null)
            {
                Image icon = UiKit.MakeImage("Icon", button.transform, iconSprite, Color.white);
                icon.preserveAspect = true;
                // Icon sits on the left cap; the label is centred on the whole button.
                icon.rectTransform.anchorMin = new Vector2(0.09f, 0.22f);
                icon.rectTransform.anchorMax = new Vector2(0.25f, 0.78f);
                icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
            }

            // White label with the button's own deep green as outline and drop shadow, so it reads as part of it.
            TextMeshProUGUI label = Label("Label", button.transform, 132f, 70f, Color.white, new Color32(22, 110, 18, 255), 0.4f);
            Style(label, Color.white, new Color32(20, 104, 16, 255), 0.4f, new Color32(10, 72, 6, 240), 1f, 0f, 0.08f);
            // Geometry-centred so "Play" sits in the exact middle of the button, horizontally and vertically.
            label.alignment = TextAlignmentOptions.CenterGeoAligned;
            label.rectTransform.anchorMin = new Vector2(0.27f, 0.1f);
            label.rectTransform.anchorMax = new Vector2(0.73f, 0.9f);
            label.text = "Play";

            startGroup.gameObject.SetActive(false);
        }

        public override void ApplyLayout(bool withAdArea)
        {
            // The ad slot runs down from the top. On short screens it grows until the whole native template fits
            // (media, headline and install button), and the logo moves down under it.
            float adBottom = withAdArea ? AdSlotBottom(DefaultAdBottom) : DefaultAdBottom;
            float logoTop = Mathf.Min(0.6f, adBottom - 0.03f);
            Vector2 logoMin = withAdArea ? new Vector2(0.1f, 0.31f) : new Vector2(0.07f, 0.44f);
            Vector2 logoMax = withAdArea ? new Vector2(0.9f, logoTop) : new Vector2(0.93f, 0.8f);
            adArea.gameObject.SetActive(withAdArea);
            UiKit.Box(adArea, 0.0f, adBottom, 1.0f, AdTop);

            // While visible (ad failed, or Play tapped) the logo glides to its new place instead of jumping.
            layoutTween?.Kill();
            if (entered)
            {
                Vector2 fromMin = logoBox.anchorMin, fromMax = logoBox.anchorMax;
                layoutTween = DOTween.To(() => 0f, t =>
                {
                    logoBox.anchorMin = Vector2.Lerp(fromMin, logoMin, t);
                    logoBox.anchorMax = Vector2.Lerp(fromMax, logoMax, t);
                }, 1f, 0.45f).SetEase(Ease.InOutCubic).SetUpdate(true);
            }
            else
            {
                logoBox.anchorMin = logoMin;
                logoBox.anchorMax = logoMax;
            }
            logoBox.offsetMin = logoBox.offsetMax = Vector2.zero;

            UiKit.Box(messageBox, 0.08f, 0.205f, 0.92f, 0.27f);
            UiKit.Box(hintBox, 0.06f, 0.158f, 0.94f, 0.205f);
            UiKit.Box(BarRect, 0.09f, 0.098f, 0.91f, 0.152f);
            UiKit.Box(startBox, 0.21f, 0.1f, 0.79f, 0.2f);
        }

        private const float AdTop = 0.965f;
        private const float DefaultAdBottom = 0.63f;
        // Keeps at least this much of the screen for the logo (0.31 up) above the loading bar and Play button.
        private const float LowestAdBottom = 0.47f;

        /// <summary>Bottom edge (fraction of the safe area) that gives the native ad the height it needs.</summary>
        private float AdSlotBottom(float preferred)
        {
            TheVayuputra.Core.AdsManagerBase ads = TheVayuputra.Core.AdsManagerBase.Instance as TheVayuputra.Core.AdsManagerBase;
            RectTransform safe = adArea != null ? adArea.parent as RectTransform : null;
            if (ads == null || safe == null)
                return preferred;

            float needPx = ads.NativeOverlayMinHeightPixels;
            float safePx = safe.rect.height * safe.lossyScale.y; // overlay canvas: world units are pixels
            if (needPx <= 0f || safePx <= 1f)
                return preferred;

            float bottom = AdTop - needPx / safePx;
            return Mathf.Clamp(Mathf.Min(preferred, bottom), LowestAdBottom, preferred);
        }

        protected override void StartAmbient()
        {
            Track(spinner.DOLocalRotate(new Vector3(0f, 0f, -360f), 1.1f, RotateMode.FastBeyond360).SetEase(Ease.Linear).SetLoops(-1));
            Breathe(logoArt, 1.03f, 1.7f);
            for (int i = 0; i < sparkleLayer.childCount; i++)
                Twinkle(sparkleLayer.GetChild(i).GetComponent<Image>(), 1.4f, i * 0.45f);
            AnimateBarShine();
        }

        protected override void PlayEntrance()
        {
            PopIn(logoBox, 0.05f, 0.8f);
        }

        public override void Enter(LoadingKind kind, bool withAdArea)
        {
            entered = false;
            base.Enter(kind, withAdArea);
            entered = true;
            HighlightAdMessage(kind == LoadingKind.Advertisement);
        }

        public override void Exit()
        {
            entered = false;
            layoutTween?.Kill();
            startPulse?.Kill();
            HighlightAdMessage(false);
            base.Exit();
        }

        /// <summary>
        /// "Loading Advertisement..." in the logo's gold (yellow to orange, keeping the dark outline) with a soft
        /// pulse, so the player clearly sees an ad is on its way. Launch texts stay white.
        /// </summary>
        private void HighlightAdMessage(bool on)
        {
            if (MessageText == null)
                return;
            adPulse?.Kill();
            adPulse = null;
            MessageText.enableVertexGradient = on;
            if (on)
            {
                MessageText.colorGradient = new VertexGradient(new Color32(255, 240, 96, 255), new Color32(255, 240, 96, 255),
                    new Color32(255, 160, 24, 255), new Color32(255, 160, 24, 255));
                RectTransform box = (RectTransform)MessageText.transform.parent;
                box.localScale = Vector3.one;
                adPulse = box.DOScale(1.06f, 0.55f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
            }
            else
            {
                MessageText.colorGradient = new VertexGradient(Color.white);
                ((RectTransform)MessageText.transform.parent).localScale = Vector3.one;
            }
        }

        // ------------------------------------------------------------------ Play button

        public override void ShowStartButton(Action onClick)
        {
            startAction = onClick;
            spinner.gameObject.SetActive(false);
            startGroup.gameObject.SetActive(true);
            startGroup.alpha = 0f;
            startGroup.interactable = true;
            startGroup.blocksRaycasts = true;
            startButton.interactable = true;
            Track(startGroup.DOFade(1f, 0.3f));

            // The bar and "Loading" line make way for the button.
            Track(BarGroup.DOFade(0f, 0.2f).OnComplete(() => BarGroup.gameObject.SetActive(false)));
            MessageText.gameObject.SetActive(false);

            startBox.localScale = Vector3.one * 0.6f;
            Track(startBox.DOScale(1f, 0.45f).SetEase(Ease.OutBack).OnComplete(StartPulse));
        }

        public override void HideStartButton(bool instant)
        {
            startPulse?.Kill();
            startBox.localScale = Vector3.one;
            startGroup.interactable = false;
            startGroup.blocksRaycasts = false;
            startGroup.alpha = 0f;
            startGroup.gameObject.SetActive(false);
            MessageText.gameObject.SetActive(true);
            spinner.gameObject.SetActive(true);
            BarGroup.gameObject.SetActive(true);
            BarGroup.alpha = 1f;
        }

        private void StartPulse()
        {
            startPulse?.Kill();
            Sequence pulse = DOTween.Sequence().SetUpdate(true).SetLoops(-1);
            pulse.Append(startBox.DOScale(1.06f, 0.7f).SetEase(Ease.InOutSine));
            pulse.Join(startGlow.DOFade(0.9f, 0.7f).SetEase(Ease.InOutSine));
            pulse.Append(startBox.DOScale(1f, 0.7f).SetEase(Ease.InOutSine));
            pulse.Join(startGlow.DOFade(0.3f, 0.7f).SetEase(Ease.InOutSine));
            startPulse = pulse;
        }

        private void OnStartPressed()
        {
            Action action = startAction;
            if (action == null)
                return;

            // One tap only: further taps are ignored until the button is shown again.
            startAction = null;
            startButton.interactable = false;
            startPulse?.Kill();
            startBox.localScale = Vector3.one;
            startBox.DOPunchScale(new Vector3(-0.12f, -0.12f, 0f), 0.22f, 8, 0.6f).SetUpdate(true).OnComplete(() =>
            {
                startGroup.interactable = false;
                startGroup.DOFade(0f, 0.18f).SetUpdate(true).OnComplete(() =>
                {
                    startGroup.gameObject.SetActive(false);
                    MessageText.gameObject.SetActive(true);
                    BarGroup.gameObject.SetActive(true);
                    BarGroup.alpha = 0f;
                    BarGroup.DOFade(1f, 0.25f).SetUpdate(true);
                    action();
                });
            });
        }
    }
}
