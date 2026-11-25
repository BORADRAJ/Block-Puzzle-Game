using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheVayuputra.Core
{
    /// <summary>
    /// Visible placeholder ads for the Unity Editor / simulator, where the Google Mobile Ads SDK only
    /// provides invisible dummy ads. Draws a test banner, native card, interstitial and rewarded ad so
    /// every ad placement can be seen and tested. Never used on a device.
    /// </summary>
    public sealed class MockAdOverlay : MonoBehaviour
    {
        private static MockAdOverlay instance;

        /// <summary>True once the overlay exists; hide calls should not create it (e.g. while quitting).</summary>
        public static bool HasInstance => instance != null;

        public static MockAdOverlay Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("MockAdOverlay");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<MockAdOverlay>();
                }
                return instance;
            }
        }

        private static readonly Color Ink = new Color32(40, 44, 52, 255);

        private GameObject banner;
        private GameObject native;
        private RectTransform nativeRect;
        private GameObject fullscreen;
        private TextMeshProUGUI fsTitle, fsInfo, fsCloseLabel;
        private Button fsClose;
        private Coroutine fullscreenRoutine;

        // ------------------------------------------------------------------ banner

        /// <summary>Placeholder banner height in canvas units; change it to try other banner sizes in the editor.</summary>
        public static float BannerHeightUnits = 150f;

        /// <summary>On-screen height of the placeholder banner in pixels (0 while hidden).</summary>
        public float BannerHeightPixels
        {
            get
            {
                if (bannerBar == null || !bannerBar.gameObject.activeInHierarchy)
                    return 0f;
                if (!Mathf.Approximately(bannerBar.sizeDelta.y, BannerHeightUnits))
                    bannerBar.sizeDelta = new Vector2(0f, BannerHeightUnits);
                return bannerBar.rect.height * bannerBar.lossyScale.y;
            }
        }

        private RectTransform bannerBar;

        public void SetBannerVisible(bool visible)
        {
            if (banner == null)
            {
                if (!visible)
                    return;
                banner = BuildBanner();
            }
            banner.SetActive(visible);
        }

        // ------------------------------------------------------------------ native

        /// <summary>Shows the native test card inside a vertical band (0..1 measured from the top).</summary>
        public void ShowNative(float topNormalized, float heightNormalized)
        {
            if (native == null)
                native = BuildNative();

            float top = Mathf.Clamp01(topNormalized);
            float height = Mathf.Clamp(heightNormalized, 0.08f, 1f - top);
            nativeRect.anchorMin = new Vector2(0.05f, 1f - top - height);
            nativeRect.anchorMax = new Vector2(0.95f, 1f - top);
            nativeRect.offsetMin = Vector2.zero;
            nativeRect.offsetMax = Vector2.zero;
            native.SetActive(true);
        }

        public void HideNative()
        {
            if (native != null)
                native.SetActive(false);
        }

        // ------------------------------------------------------------------ interstitial / rewarded

        public void ShowInterstitial(Action onClosed)
        {
            StartFullscreen("TEST INTERSTITIAL AD", 3, false, null, onClosed);
        }

        public void ShowAppOpen(Action onClosed)
        {
            StartFullscreen("TEST APP OPEN AD", 2, false, null, onClosed);
        }

        public void ShowRewarded(Action onRewarded, Action onClosed)
        {
            StartFullscreen("TEST REWARDED AD", 5, true, onRewarded, onClosed);
        }

        private void StartFullscreen(string title, int seconds, bool rewarded, Action onRewarded, Action onClosed)
        {
            if (fullscreenRoutine != null)
                StopCoroutine(fullscreenRoutine);
            if (fullscreen == null)
                fullscreen = BuildFullscreen();

            fullscreen.SetActive(true);
            fsTitle.text = title;
            fullscreenRoutine = StartCoroutine(RunFullscreen(seconds, rewarded, onRewarded, onClosed));
        }

        private IEnumerator RunFullscreen(int seconds, bool rewarded, Action onRewarded, Action onClosed)
        {
            bool closed = false;
            fsClose.onClick.RemoveAllListeners();
            fsClose.onClick.AddListener(() => closed = true);
            fsClose.interactable = false;
            fsCloseLabel.text = "...";

            for (int s = seconds; s >= 1; s--)
            {
                fsInfo.text = (rewarded ? "Reward in " : "You can close this ad in ") + s + "s";
                yield return new WaitForSecondsRealtime(1f);
            }

            if (rewarded && onRewarded != null)
                onRewarded.Invoke();

            fsInfo.text = rewarded ? "Reward earned!" : "Ad finished";
            fsClose.interactable = true;
            fsCloseLabel.text = "X";

            while (!closed)
                yield return null;

            fullscreen.SetActive(false);
            fullscreenRoutine = null;
            onClosed?.Invoke();
        }

        // ------------------------------------------------------------------ builders

        private Canvas MakeCanvas(string name, int order)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image Panel(string name, Transform parent, Color color, bool raycast)
        {
            RectTransform rt = Rect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            RectTransform rt = Rect(name, parent);
            TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true;
            t.fontSizeMin = 14f;
            t.fontSizeMax = size;
            t.raycastTarget = false;
            return t;
        }

        private static void Fill(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private GameObject BuildBanner()
        {
            Canvas canvas = MakeCanvas("MockBanner", 3000);
            Image bar = Panel("Bar", canvas.transform, new Color32(235, 238, 242, 255), true);
            RectTransform rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, BannerHeightUnits);
            rt.anchoredPosition = Vector2.zero;
            bannerBar = rt;

            Image badge = Panel("Badge", bar.transform, new Color32(255, 170, 0, 255), false);
            Fill(badge.rectTransform, 0.01f, 0.58f, 0.09f, 0.95f);
            Label("BadgeText", badge.transform, "Ad", 34f, Color.white);

            Label("Title", bar.transform, "TEST BANNER AD", 52f, Ink);
            Fill((RectTransform)bar.transform.Find("Title"), 0.12f, 0.3f, 0.88f, 0.95f);
            Label("Sub", bar.transform, "Banner placeholder (editor / simulator)", 32f, new Color32(110, 116, 128, 255));
            Fill((RectTransform)bar.transform.Find("Sub"), 0.12f, 0.05f, 0.88f, 0.42f);
            return canvas.gameObject;
        }

        private GameObject BuildNative()
        {
            Canvas canvas = MakeCanvas("MockNative", 5200);
            Image card = Panel("Card", canvas.transform, Color.white, true);
            nativeRect = card.rectTransform;
            Outline outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(200, 205, 214, 255);
            outline.effectDistance = new Vector2(3f, -3f);

            Image badge = Panel("Badge", card.transform, new Color32(255, 170, 0, 255), false);
            Fill(badge.rectTransform, 0.03f, 0.9f, 0.14f, 0.98f);
            Label("BadgeText", badge.transform, "Ad", 34f, Color.white);

            Image media = Panel("Media", card.transform, new Color32(205, 224, 245, 255), false);
            Fill(media.rectTransform, 0.03f, 0.36f, 0.97f, 0.88f);
            Label("MediaText", media.transform, "TEST NATIVE AD\nmedia placeholder", 64f, new Color32(60, 90, 140, 255));

            Label("Headline", card.transform, "Test Native Ad", 52f, Ink, TextAlignmentOptions.Left);
            Fill((RectTransform)card.transform.Find("Headline"), 0.04f, 0.22f, 0.96f, 0.34f);
            Label("Body", card.transform, "This card stands in for the real native ad in the editor.", 36f,
                new Color32(110, 116, 128, 255), TextAlignmentOptions.Left);
            Fill((RectTransform)card.transform.Find("Body"), 0.04f, 0.12f, 0.96f, 0.22f);

            Image cta = Panel("CTA", card.transform, new Color32(31, 166, 26, 255), false);
            Fill(cta.rectTransform, 0.04f, 0.02f, 0.96f, 0.11f);
            Label("CTAText", cta.transform, "INSTALL", 44f, Color.white);
            return canvas.gameObject;
        }

        private GameObject BuildFullscreen()
        {
            Canvas canvas = MakeCanvas("MockFullscreen", 6000);
            Image bg = Panel("Bg", canvas.transform, new Color32(20, 30, 60, 255), true);
            Fill(bg.rectTransform, 0f, 0f, 1f, 1f);

            Image badge = Panel("Badge", bg.transform, new Color32(255, 170, 0, 255), false);
            Fill(badge.rectTransform, 0.05f, 0.94f, 0.17f, 0.985f);
            Label("BadgeText", badge.transform, "Ad", 40f, Color.white);

            fsTitle = Label("Title", bg.transform, "TEST AD", 90f, Color.white);
            Fill(fsTitle.rectTransform, 0.05f, 0.5f, 0.95f, 0.62f);
            fsInfo = Label("Info", bg.transform, "", 52f, new Color32(190, 205, 235, 255));
            Fill(fsInfo.rectTransform, 0.05f, 0.4f, 0.95f, 0.5f);

            Image closeImage = Panel("Close", bg.transform, new Color32(255, 255, 255, 230), true);
            RectTransform cr = closeImage.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f);
            cr.pivot = new Vector2(1f, 1f);
            cr.sizeDelta = new Vector2(130f, 130f);
            cr.anchoredPosition = new Vector2(-40f, -70f);
            fsClose = closeImage.gameObject.AddComponent<Button>();
            fsCloseLabel = Label("X", closeImage.transform, "X", 80f, Ink);
            Fill(fsCloseLabel.rectTransform, 0f, 0f, 1f, 1f);
            return canvas.gameObject;
        }
    }
}
