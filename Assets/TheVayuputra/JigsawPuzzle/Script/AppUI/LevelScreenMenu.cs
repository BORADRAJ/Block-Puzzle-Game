using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>Functional touch layer for the approved 941 x 1671 level-screen artwork.</summary>
    public sealed class LevelScreenMenu : MonoBehaviour
    {
        private const float ArtWidth = 941f;
        private const float ArtHeight = 1671f;
        private static readonly Color ModalBackdropColor = new Color(0f, 0f, 0f, 0.58f);
        private RectTransform canvasRect;
        private GameObject categoryScreen;
        private GameObject featurePanel;
        private GameObject settingsPanel;
        private Image settingsSoundOff;
        private Image settingsMusicOff;
        private TextMeshProUGUI featureTitle;
        private TextMeshProUGUI featureBody;
        private readonly List<TouchRegion> touchRegions = new List<TouchRegion>();
        private int lastHandledFrame = -1;

        private sealed class TouchRegion
        {
            public GameObject Target;
            public Rect PixelRect;
            public UnityEngine.Events.UnityAction Action;
        }

        // LevelManager registers its gameplay collections in Awake. Build the
        // menu in Start so every Chapter 1 tile can read the same Level image
        // that gameplay will use, regardless of scene object ordering.
        private void Start()
        {
            EnsureEventSystem();
            NormalizeCanvasHost();
            HidePrototypePanels();
            CreateScreen();
        }

        private void NormalizeCanvasHost()
        {
            // AppShell is the single screen-space canvas for the level screen.
            // Keeping the generated UI on this canvas prevents Device Simulator
            // and high-resolution Android displays from using two different
            // render/input coordinate systems.
            if (transform is RectTransform hostRect)
                hostRect.localScale = Vector3.one;

            Canvas hostCanvas = GetComponent<Canvas>();
            if (hostCanvas != null)
            {
                hostCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                hostCanvas.targetDisplay = 0;
            }

            CanvasScaler hostScaler = GetComponent<CanvasScaler>();
            if (hostScaler != null)
            {
                hostScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                hostScaler.referenceResolution = new Vector2(ArtWidth, ArtHeight);
                hostScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                hostScaler.matchWidthOrHeight = 0.5f;
            }

            GraphicRaycaster raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster != null)
                raycaster.enabled = true;
        }

        private void Update()
        {
            if (GameExit.BlocksBackgroundInput)
                return;

            if (!Input.GetMouseButtonUp(0) || lastHandledFrame == Time.frameCount)
                return;

            Vector2 pointer = Input.mousePosition;
            if (canvasRect == null || !RectTransformUtility.RectangleContainsScreenPoint(canvasRect, pointer, null))
                return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pointer, null, out Vector2 localPoint))
                return;

            float normalizedX = (localPoint.x + canvasRect.rect.width * canvasRect.pivot.x) / canvasRect.rect.width;
            float normalizedYFromTop = 1f -
                (localPoint.y + canvasRect.rect.height * canvasRect.pivot.y) / canvasRect.rect.height;
            Vector2 artPoint = new Vector2(normalizedX * ArtWidth, normalizedYFromTop * ArtHeight);

            for (int i = touchRegions.Count - 1; i >= 0; i--)
            {
                TouchRegion region = touchRegions[i];
                if (region.Target.activeInHierarchy && region.PixelRect.Contains(artPoint))
                {
                    lastHandledFrame = Time.frameCount;
                    Debug.Log($"[LevelScreen] Tapped {region.Target.name}");
                    region.Action?.Invoke();
                    return;
                }
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;
            GameObject events = new GameObject("LevelScreenEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(events);
        }

        private void HidePrototypePanels()
        {
            // GameExitPanel is part of the approved AppShell prefab. It used to
            // be disabled together with SafeArea, which also disabled its
            // Escape listener. Detach that existing panel to its own topmost
            // canvas before hiding the obsolete prototype hierarchy.
            GameExit gameExit = GetComponentInChildren<GameExit>(true);
            if (gameExit != null)
            {
                GameObject host = new GameObject("ExistingExitPopupCanvas", typeof(RectTransform),
                    typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                Canvas popupCanvas = host.GetComponent<Canvas>();
                popupCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                popupCanvas.overrideSorting = true;
                popupCanvas.sortingOrder = 10000;

                CanvasScaler popupScaler = host.GetComponent<CanvasScaler>();
                popupScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                popupScaler.referenceResolution = new Vector2(1080f, 1920f);
                popupScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                popupScaler.matchWidthOrHeight = 0.5f;

                RectTransform popupRect = gameExit.transform as RectTransform;
                popupRect.SetParent(host.transform, false);
                Stretch(popupRect);
                gameExit.gameObject.SetActive(true);
            }

            foreach (Transform child in transform)
                child.gameObject.SetActive(false);
        }

        private void CreateScreen()
        {
            GameObject screen = new GameObject("LevelScreen", typeof(RectTransform));
            screen.layer = gameObject.layer;
            screen.transform.SetParent(transform, false);
            canvasRect = screen.GetComponent<RectTransform>();
            canvasRect.localScale = Vector3.one;
            Stretch(canvasRect);

            Texture2D texture = Resources.Load<Texture2D>("LevelScreen/level-screen");
            if (texture == null)
            {
                Debug.LogError("Level screen artwork is missing from Resources/LevelScreen.");
                return;
            }

            GameObject artwork = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
            artwork.transform.SetParent(screen.transform, false);
            Stretch(artwork.GetComponent<RectTransform>());
            Image image = artwork.GetComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            image.preserveAspect = false;
            image.raycastTarget = false;

            CreateMainActions(screen.transform);
            CreateLevelGrid(screen.transform);
            CreateSideActions(screen.transform);
            CreateBottomNavigation(screen.transform);
            CreateCategoryScreen(screen.transform);
            CreateFeaturePanel(screen.transform);
            CreateSettingsPanel(screen.transform);
        }

        private void CreateMainActions(Transform parent)
        {
            CreatePixelButton(parent, "Play", 104, 1160, 344, 230, PlayCurrentLevel);
            CreatePixelButton(parent, "Categories", 484, 1160, 348, 230, ShowCategories);
        }

        private void CreateLevelGrid(Transform parent)
        {
            const float firstX = 211f, firstY = 426f, tileWidth = 103f, tileHeight = 132f, stepX = 105f, stepY = 137f;
            for (int row = 0; row < 5; row++)
            {
                for (int column = 0; column < 5; column++)
                {
                    int capturedLevel = row * 5 + column + 1;
                    UnityEngine.Events.UnityAction openLevel = () => OpenLevel(capturedLevel);
                    Button levelButton = CreatePixelButton(parent, $"Level_{capturedLevel}", firstX + column * stepX,
                        firstY + row * stepY, tileWidth, tileHeight, openLevel);
                    Level levelData = LevelManager.Instance != null
                        ? LevelManager.Instance.GetLevel(capturedLevel)
                        : null;
                    CreateLevelThumbnail(levelButton.transform, levelData, capturedLevel, openLevel);
                }
            }
        }

        private void CreateLevelThumbnail(Transform parent, Level levelData, int levelNumber,
            UnityEngine.Events.UnityAction openLevel)
        {
            Sprite levelImage = levelData != null ? levelData.GetSourceImage() : null;
            if (levelImage == null)
            {
                Debug.LogWarning($"[LevelScreen] Level {levelNumber} has no thumbnail source image.");
                return;
            }

            // The gameplay images are tall portraits while the level tiles are
            // wider. Clip a proportional "cover" image inside the tile so the
            // subject is large and recognizable without stretching the source.
            GameObject viewport = new GameObject("ThumbnailViewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(Button));
            viewport.transform.SetParent(parent, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0.012f, 0.012f);
            viewportRect.anchorMax = new Vector2(0.988f, 0.988f);
            viewportRect.offsetMin = viewportRect.offsetMax = Vector2.zero;
            Image hitArea = viewport.GetComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0.001f);
            hitArea.raycastTarget = true;
            Button thumbnailButton = viewport.GetComponent<Button>();
            thumbnailButton.targetGraphic = hitArea;
            thumbnailButton.transition = Selectable.Transition.None;
            thumbnailButton.onClick.AddListener(() =>
            {
                lastHandledFrame = Time.frameCount;
                Debug.Log($"[LevelScreen] Clicked thumbnail for Level_{levelNumber}");
                openLevel?.Invoke();
            });

            GameObject thumbnail = new GameObject("LevelImage", typeof(RectTransform), typeof(Image));
            thumbnail.transform.SetParent(viewport.transform, false);
            RectTransform rect = thumbnail.GetComponent<RectTransform>();

            const float viewportAspect = (103f * 0.976f) / (132f * 0.976f);
            const float presentationZoom = 1.30f;
            float sourceAspect = levelImage.rect.width / levelImage.rect.height;
            float widthScale = presentationZoom;
            float heightScale = presentationZoom;
            if (sourceAspect > viewportAspect)
                widthScale *= sourceAspect / viewportAspect;
            else
                heightScale *= viewportAspect / sourceAspect;

            rect.anchorMin = new Vector2((1f - widthScale) * 0.5f, (1f - heightScale) * 0.5f);
            rect.anchorMax = new Vector2((1f + widthScale) * 0.5f, (1f + heightScale) * 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image image = thumbnail.GetComponent<Image>();
            image.sprite = levelImage;
            image.preserveAspect = false;
            image.raycastTarget = false;
        }

        private void CreateSideActions(Transform parent)
        {
            CreatePixelButton(parent, "Gift", 30, 178, 130, 115, () => OpenFeature("Daily Gift", "Reward available after completing today’s puzzle."));
            CreatePixelButton(parent, "Tasks", 27, 367, 137, 118, () => OpenFeature("Daily Tasks", "Puzzle progress and daily objectives."));
            CreatePixelButton(parent, "Trophy", 25, 546, 140, 120, OpenTrophies);
            CreatePixelButton(parent, "NoAds", 784, 178, 132, 116, () => OpenFeature("No Ads", "Ad preferences and purchase options."));
            CreatePixelButton(parent, "Crown", 783, 365, 132, 120, () => OpenFeature("VIP Club", "VIP rewards and benefits."));
            CreatePixelButton(parent, "PiggyBank", 784, 545, 132, 120, () => OpenFeature("Piggy Bank", "Puzzle rewards collected in your bank."));
            CreatePixelButton(parent, "Settings", 831, 28, 93, 92, OpenSettings);
            CreatePixelButton(parent, "Coins", 42, 24, 282, 88, () => OpenFeature("Coins", $"Balance  {GameData.Coins.Value}"));
            CreatePixelButton(parent, "Lives", 555, 26, 258, 86, () => OpenFeature("Lives", "5 / 5"));
        }

        private void CreateBottomNavigation(Transform parent)
        {
            CreatePixelButton(parent, "ShopTab", 26, 1433, 158, 155, () => OpenFeature("Shop", $"Coin balance  {GameData.Coins.Value}"));
            CreatePixelButton(parent, "TrophyTab", 201, 1433, 158, 155, OpenTrophies);
            CreatePixelButton(parent, "HomeTab", 357, 1402, 227, 194, CloseAllPanels);
            CreatePixelButton(parent, "TeamTab", 590, 1433, 160, 155, () => OpenFeature("Team", "Team profile and cooperative progress."));
            CreatePixelButton(parent, "EventsTab", 765, 1433, 155, 155, () => OpenFeature("Events", "Current puzzle events."));
        }

        private void CreateCategoryScreen(Transform parent)
        {
            Texture2D backgroundTexture = Resources.Load<Texture2D>("LevelScreen/categories-bg");
            Texture2D categoryTexture = Resources.Load<Texture2D>("LevelScreen/categories");
            if (backgroundTexture == null || categoryTexture == null)
                return;

            categoryScreen = new GameObject("CategoriesScreen", typeof(RectTransform), typeof(Image));
            categoryScreen.transform.SetParent(parent, false);
            Stretch(categoryScreen.GetComponent<RectTransform>());
            Image image = categoryScreen.GetComponent<Image>();
            image.color = ModalBackdropColor;
            image.raycastTarget = true;

            GameObject frame = new GameObject("CategoryFrame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(categoryScreen.transform, false);
            RectTransform frameRect = frame.GetComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.08f, 0.12f);
            frameRect.anchorMax = new Vector2(0.92f, 0.89f);
            frameRect.offsetMin = frameRect.offsetMax = Vector2.zero;
            Image frameImage = frame.GetComponent<Image>();
            frameImage.sprite = Sprite.Create(backgroundTexture, new Rect(0, 0, backgroundTexture.width, backgroundTexture.height), new Vector2(0.5f, 0.5f), 100f);
            frameImage.preserveAspect = false;
            frameImage.raycastTarget = false;

            // Consume empty-space taps while this modal is open. Back and the
            // chapter card are added afterwards, so they retain priority.
            touchRegions.Add(new TouchRegion
            {
                Target = categoryScreen,
                PixelRect = new Rect(0f, 0f, ArtWidth, ArtHeight),
                Action = () => { }
            });

            CreateText(categoryScreen.transform, "CategoriesTitle", "CATEGORIES", 58f, new Vector2(0.5f, 0.925f), new Vector2(700f, 100f));

            GameObject card = new GameObject("Chapter1Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(categoryScreen.transform, false);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.65f);
            cardRect.sizeDelta = new Vector2(760f, 455f);
            Image cardImage = card.GetComponent<Image>();
            cardImage.sprite = Sprite.Create(categoryTexture, new Rect(0, 0, categoryTexture.width, categoryTexture.height), new Vector2(0.5f, 0.5f), 100f);
            cardImage.preserveAspect = true;
            cardImage.raycastTarget = false;

            CreateText(categoryScreen.transform, "Chapter1Label", "CHAPTER 1", 48f, new Vector2(0.5f, 0.42f), new Vector2(650f, 90f));
            CreatePixelButton(categoryScreen.transform, "Back", 18, 20, 150, 120, () => categoryScreen.SetActive(false));
            CreatePixelButton(categoryScreen.transform, "Chapter1", 90, 285, 760, 510, () =>
            {
                categoryScreen.SetActive(false);
            });
            categoryScreen.SetActive(false);
        }

        private void CreateFeaturePanel(Transform parent)
        {
            featurePanel = new GameObject("FeaturePanel", typeof(RectTransform), typeof(Image));
            featurePanel.transform.SetParent(parent, false);
            Stretch(featurePanel.GetComponent<RectTransform>());
            Image overlayImage = featurePanel.GetComponent<Image>();
            overlayImage.color = ModalBackdropColor;
            overlayImage.raycastTarget = true;

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(Image));
            content.transform.SetParent(featurePanel.transform, false);
            RectTransform panelRect = content.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.08f, 0.19f);
            panelRect.anchorMax = new Vector2(0.92f, 0.84f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            content.GetComponent<Image>().color = new Color(1f, 0.94f, 0.78f, 0.99f);

            featureTitle = CreateText(content.transform, "Title", "", 58f, new Vector2(0.5f, 0.88f), new Vector2(650f, 110f));
            featureTitle.color = new Color(0.05f, 0.48f, 0.78f);
            featureBody = CreateText(content.transform, "Body", "", 36f, new Vector2(0.5f, 0.55f), new Vector2(650f, 420f));
            featureBody.color = new Color(0.28f, 0.18f, 0.10f);

            GameObject close = new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button));
            close.transform.SetParent(content.transform, false);
            RectTransform closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.92f, 0.93f);
            closeRect.sizeDelta = new Vector2(105f, 105f);
            close.GetComponent<Image>().color = new Color(0.90f, 0.18f, 0.12f, 1f);
            close.GetComponent<Button>().onClick.AddListener(CloseAllPanels);
            CreateText(close.transform, "X", "×", 70f, new Vector2(0.5f, 0.5f), new Vector2(100f, 100f));
            touchRegions.Add(new TouchRegion
            {
                Target = featurePanel,
                PixelRect = new Rect(0f, 0f, ArtWidth, ArtHeight),
                Action = () => { }
            });
            touchRegions.Add(new TouchRegion
            {
                Target = close,
                PixelRect = new Rect(760f, 285f, 125f, 125f),
                Action = CloseAllPanels
            });
            featurePanel.SetActive(false);
        }

        private void CreateSettingsPanel(Transform parent)
        {
            Texture2D popupTexture = Resources.Load<Texture2D>("LevelScreen/settings-popup");
            Texture2D offTexture = Resources.Load<Texture2D>("LevelScreen/settings-off");
            if (popupTexture == null || offTexture == null)
            {
                Debug.LogError("Settings popup artwork is missing from Resources/LevelScreen.");
                return;
            }

            settingsPanel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            settingsPanel.transform.SetParent(parent, false);
            Stretch(settingsPanel.GetComponent<RectTransform>());
            Image modalBackground = settingsPanel.GetComponent<Image>();
            modalBackground.color = ModalBackdropColor;
            modalBackground.raycastTarget = true;

            GameObject popup = new GameObject("SettingsArtwork", typeof(RectTransform), typeof(Image));
            popup.transform.SetParent(settingsPanel.transform, false);
            RectTransform popupRect = popup.GetComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(25f / ArtWidth, 1f - 1361f / ArtHeight);
            popupRect.anchorMax = new Vector2(915f / ArtWidth, 1f - 310f / ArtHeight);
            popupRect.offsetMin = popupRect.offsetMax = Vector2.zero;
            Image popupImage = popup.GetComponent<Image>();
            popupImage.sprite = Sprite.Create(popupTexture, new Rect(0f, 0f, popupTexture.width, popupTexture.height), new Vector2(0.5f, 0.5f), 100f);
            popupImage.preserveAspect = false;
            popupImage.raycastTarget = false;

            settingsSoundOff = CreateSettingsOverlay(popup.transform, "SoundOff", offTexture,
                new Rect(630f, 350f, 255f, 125f), popupTexture.width, popupTexture.height);
            settingsMusicOff = CreateSettingsOverlay(popup.transform, "MusicOff", offTexture,
                new Rect(630f, 522f, 255f, 125f), popupTexture.width, popupTexture.height);

            // The modal consumes empty space. Interactive regions are appended
            // afterwards and therefore win the reverse-order hit test.
            touchRegions.Add(new TouchRegion
            {
                Target = settingsPanel,
                PixelRect = new Rect(0f, 0f, ArtWidth, ArtHeight),
                Action = () => { }
            });

            CreateSettingsButton(popup.transform, "SettingsClose", new Rect(800f, 0f, 150f, 145f),
                popupTexture.width, popupTexture.height, new Rect(770f, 300f, 165f, 155f), CloseAllPanels);
            CreateSettingsButton(popup.transform, "SoundToggle", new Rect(55f, 330f, 840f, 165f),
                popupTexture.width, popupTexture.height, new Rect(75f, 610f, 790f, 170f), ToggleSound);
            CreateSettingsButton(popup.transform, "MusicToggle", new Rect(55f, 500f, 840f, 165f),
                popupTexture.width, popupTexture.height, new Rect(75f, 780f, 790f, 170f), ToggleMusic);

            UpdateSettingsVisuals();
            settingsPanel.SetActive(false);
        }

        private static Image CreateSettingsOverlay(Transform parent, string name, Texture2D texture, Rect sourceRect, float sourceWidth, float sourceHeight)
        {
            GameObject overlay = new GameObject(name, typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(parent, false);
            RectTransform rect = overlay.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(sourceRect.xMin / sourceWidth, 1f - sourceRect.yMax / sourceHeight);
            rect.anchorMax = new Vector2(sourceRect.xMax / sourceWidth, 1f - sourceRect.yMin / sourceHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image image = overlay.GetComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            image.preserveAspect = false;
            image.raycastTarget = false;
            return image;
        }

        private void CreateSettingsButton(Transform parent, string name, Rect sourceRect, float sourceWidth, float sourceHeight,
            Rect artHitRect, UnityEngine.Events.UnityAction action)
        {
            GameObject target = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            target.transform.SetParent(parent, false);
            RectTransform rect = target.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(sourceRect.xMin / sourceWidth, 1f - sourceRect.yMax / sourceHeight);
            rect.anchorMax = new Vector2(sourceRect.xMax / sourceWidth, 1f - sourceRect.yMin / sourceHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image hitGraphic = target.GetComponent<Image>();
            hitGraphic.color = new Color(1f, 1f, 1f, 0.001f);
            Button button = target.GetComponent<Button>();
            button.targetGraphic = hitGraphic;
            button.onClick.AddListener(() =>
            {
                lastHandledFrame = Time.frameCount;
                action?.Invoke();
            });
            touchRegions.Add(new TouchRegion { Target = target, PixelRect = artHitRect, Action = action });
        }

        private void ToggleSound()
        {
            GameData.SfxOn.Value = !GameData.SfxOn.Value;
            UpdateSettingsVisuals();
        }

        private void ToggleMusic()
        {
            GameData.MusicOn.Value = !GameData.MusicOn.Value;
            UpdateSettingsVisuals();
        }

        private void UpdateSettingsVisuals()
        {
            if (settingsSoundOff != null)
                settingsSoundOff.gameObject.SetActive(!GameData.SfxOn.Value);
            if (settingsMusicOff != null)
                settingsMusicOff.gameObject.SetActive(!GameData.MusicOn.Value);
        }

        private void OpenFeature(string title, string body)
        {
            categoryScreen?.SetActive(false);
            settingsPanel?.SetActive(false);
            featureTitle.text = title;
            featureBody.text = body;
            featurePanel.SetActive(true);
            featurePanel.transform.SetAsLastSibling();
        }

        private void OpenTrophies() => OpenFeature("Trophies", $"Completed levels  {GameData.CompletedLevel}");

        private void OpenSettings()
        {
            if (settingsPanel == null)
                return;

            categoryScreen?.SetActive(false);
            featurePanel?.SetActive(false);
            UpdateSettingsVisuals();
            settingsPanel.SetActive(true);
            settingsPanel.transform.SetAsLastSibling();
        }

        private void CloseAllPanels()
        {
            categoryScreen?.SetActive(false);
            featurePanel?.SetActive(false);
            settingsPanel?.SetActive(false);
        }

        private void ShowCategories()
        {
            if (categoryScreen != null)
            {
                featurePanel?.SetActive(false);
                settingsPanel?.SetActive(false);
                categoryScreen.SetActive(true);
                categoryScreen.transform.SetAsLastSibling();
            }
            else
            {
                OpenFeature("Categories", "Chapter 1");
            }
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, Vector2 anchor, Vector2 dimensions)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = dimensions;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private Button CreatePixelButton(Transform parent, string name, float x, float y, float width, float height, UnityEngine.Events.UnityAction action)
        {
            GameObject target = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            target.transform.SetParent(parent, false);
            RectTransform rect = target.GetComponent<RectTransform>();
            // Express hitboxes as proportions of the approved artwork. This keeps
            // them aligned when the canvas is stretched to tall or wide devices.
            rect.anchorMin = new Vector2(x / ArtWidth, 1f - (y + height) / ArtHeight);
            rect.anchorMax = new Vector2((x + width) / ArtWidth, 1f - y / ArtHeight);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            Image hitGraphic = target.GetComponent<Image>();
            hitGraphic.color = new Color(1f, 1f, 1f, 0.001f);
            hitGraphic.raycastTarget = true;
            Button button = target.GetComponent<Button>();
            button.targetGraphic = hitGraphic;
            button.onClick.AddListener(() =>
            {
                lastHandledFrame = Time.frameCount;
                Debug.Log($"[LevelScreen] Clicked {name}");
                action?.Invoke();
            });
            touchRegions.Add(new TouchRegion
            {
                Target = target,
                PixelRect = new Rect(x, y, width, height),
                Action = action
            });
            return button;
        }

        private void PlayCurrentLevel() => OpenLevel(Mathf.Max(1, GameData.CurrentLevel));

        private static void OpenLevel(int level)
        {
            Debug.Log($"[LevelScreen] Opening level {level}");
            GameData.BeginPlayLevel(level);
            if (ScenceHandler.Instance != null)
                ScenceHandler.Instance.LoadScene(SceneName.GamePlay);
            else
                SceneManager.LoadScene("Gameplay");
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
