using System.Linq;
using TMPro;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame
{
    /// <summary>Responsive glossy chrome around the existing world-space puzzle.</summary>
    [DisallowMultipleComponent]
    public sealed class GameplayReferenceSkin : MonoBehaviour
    {
        private const float BoardPanelAspect = 2f / 3f;
        // Width / height of the phone layout the HUD art was designed for (1080x1920).
        private const float ReferenceAspect = 9f / 16f;
        // Above every piece renderer (visual 0, dragged/merging 10, piece borders 11).
        private const int BoardFrameSortingOrder = 12;
        // board_frame.png opening in pixels: left, bottom, right, top.
        private static readonly Vector4 BoardFrameOpening = new Vector4(56f, 63f, 57f, 66f);

        private CanvasUIManager manager;
        private TextMeshProUGUI levelLabel;
        private TextMeshProUGUI timerLabel;
        private LevelTimer levelTimer;
        private VayuPopup settingsPopup;
        private Camera gameplayCamera;
        private Sprite boardBackgroundSprite;
        private Texture2D transparentBoardTexture;
        private SpriteRenderer boardBackgroundRenderer;
        private bool puzzleFitted;
        private Bounds pendingPuzzleBounds;
        private int pendingPieceCount;
        private int stableBoundsFrames;
        private Rect puzzleViewport;
        private int layoutScreenWidth;
        private int layoutScreenHeight;
        private bool skinReady;

        [Tooltip("Baloo 2 ExtraBold for HUD text (assigned by Tools/Jigsaw/Build Purple Gameplay Popups).")]
        [SerializeField] private TMP_FontAsset boldFont;


        private RectTransform skinRoot;
        private RectTransform headerBackground;
        private RectTransform headerDivider;
        private RectTransform timerPanel;
        private RectTransform levelBanner;
        private RectTransform hardBadge;
        private TextMeshProUGUI difficultyLabel;
        private RectTransform leftHeaderSeparator;
        private RectTransform rightHeaderSeparator;
        private RectTransform settingsButton;
        private RectTransform puzzleFrame;
        private RectTransform leftGutter;
        private RectTransform rightGutter;
        private RectTransform bottomControls;
        private RectTransform hintControlVisual;
        private RectTransform magicHintControlVisual;
        private RectTransform footerPanel;
        private RectTransform hintButton;
        private RectTransform completeLevelButton;
        private RectTransform magicHintButton;
        // The existing appreciation text ("PERFECT!"); it gets its own strip between the header and the board.
        private RectTransform appreciationText;
        private const float AppreciationBand = 0.044f;

        // Banner area: the real banner height (pixels) the current layout was built for, plus the last board fit so
        // the layout can be redone when the banner loads, unloads or changes size mid-level.
        private float layoutBannerPixels;
        private Bounds fittedBoardBounds;
        // Clear space between the banner (or the screen edge) and the controls, and between the controls and board.
        private const float ControlsGap = 0.016f;

        private void Awake()
        {
            manager = GetComponent<CanvasUIManager>();
            levelTimer = GetComponent<LevelTimer>();
            BuildSkin();
            PrepareCamera();
        }

        private void LateUpdate()
        {
            if (levelLabel != null && manager != null && manager.levelText != null)
                levelLabel.text = manager.levelText.text;

            if (hardBadge != null && manager != null && manager.lableHardMode != null)
            {
                bool isHard = manager.lableHardMode.activeSelf;
                if (hardBadge.gameObject.activeSelf != isHard)
                    hardBadge.gameObject.SetActive(isHard);
                if (isHard && difficultyLabel != null)
                    difficultyLabel.text = "Hard";
            }

            // The countdown itself lives in LevelTimer; the header only shows it.
            if (levelTimer == null)
                levelTimer = GetComponent<LevelTimer>();
            if (timerLabel != null && levelTimer != null)
            {
                int totalSeconds = Mathf.CeilToInt(levelTimer.RemainingSeconds);
                timerLabel.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
            }

            // LevelManager creates the complete board after this UI awakens. Fit
            // only after all expected pieces exist so partial bounds are never used.
            if (!puzzleFitted && TryGetPuzzleBounds(out Bounds puzzleBounds, out int pieceCount))
            {
                bool boundsChanged = pieceCount != pendingPieceCount ||
                    (puzzleBounds.center - pendingPuzzleBounds.center).sqrMagnitude > 0.0001f ||
                    (puzzleBounds.size - pendingPuzzleBounds.size).sqrMagnitude > 0.0001f;

                if (boundsChanged)
                {
                    pendingPuzzleBounds = puzzleBounds;
                    pendingPieceCount = pieceCount;
                    stableBoundsFrames = 0;
                }
                else
                {
                    stableBoundsFrames++;
                }

                // PuzzleBoard creates its pieces over multiple updates. Waiting
                // for stable count and bounds prevents fitting a partial grid.
                if (stableBoundsFrames >= 4)
                {
                    Bounds boardBounds = ConfigureBoardBackground(puzzleBounds);
                    ApplyResponsiveLayout(boardBounds.size.x / boardBounds.size.y);
                    FitPuzzleCamera(boardBounds);
                    fittedBoardBounds = boardBounds;
                    puzzleFitted = true;
                }
            }

            UpdateBannerArea();

            if (skinReady &&
                (layoutScreenWidth != Screen.width || layoutScreenHeight != Screen.height))
            {
                ApplyResponsiveLayout(BoardPanelAspect);
                puzzleFitted = false;
                stableBoundsFrames = 0;
            }
        }

        /// <summary>The board's on-screen frame (used to centre notifications on the board).</summary>
        public RectTransform BoardFrame => puzzleFrame;

        /// <summary>
        /// Redoes the layout when the banner appears, disappears or changes size. Waits until no finger is down so
        /// nothing moves under a drag or a tap. Uses the stored board bounds, never the pieces' current positions.
        /// </summary>
        private void UpdateBannerArea()
        {
            if (!skinReady || Input.GetMouseButton(0) || Input.touchCount > 0)
                return;
            if (Mathf.Abs(CurrentBannerPixels() - layoutBannerPixels) < 1f)
                return;

            if (puzzleFitted && fittedBoardBounds.size.y > 0.01f)
            {
                ApplyResponsiveLayout(fittedBoardBounds.size.x / fittedBoardBounds.size.y);
                FitPuzzleCamera(fittedBoardBounds);
            }
            else
            {
                ApplyResponsiveLayout(BoardPanelAspect);
            }
        }

        private static float CurrentBannerPixels()
        {
            AdsManagerBase ads = AdsManagerBase.Instance as AdsManagerBase;
            return ads != null ? Mathf.Max(0f, ads.VisibleBannerHeightPixels) : 0f;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (skinReady && skinRoot != null)
                ApplyResponsiveLayout(BoardPanelAspect);
            puzzleFitted = false;
            stableBoundsFrames = 0;
        }

        private void BuildSkin()
        {
            Transform gameScreen = transform.Find("GameScreenUI");
            if (gameScreen == null || gameScreen.Find("GlossyPlayAreaSkin") != null)
                return;

            // CanvasScaler uses Expand on tall Android displays. The original
            // GameScreenUI had a fixed 1080x1920 rect centred inside that larger
            // canvas, which separated the camera viewport from its visual frame.
            // Stretching the screen root keeps all normalized anchors aligned.
            if (gameScreen is RectTransform gameScreenRect)
                Stretch(gameScreenRect);

            Transform oldHeader = gameScreen.Find("Header");
            if (oldHeader != null)
                oldHeader.gameObject.SetActive(false);

            Transform developerPanel = gameScreen.Find("DeveloperPanel");
            if (developerPanel != null)
                developerPanel.gameObject.SetActive(false);

            settingsPopup = GetComponentsInChildren<VayuPopup>(true)
                .FirstOrDefault(popup => popup.name == "SettingPanel");

            Texture2D finalReference = Resources.Load<Texture2D>("GameplaySkin/fantasy-castle-play-area");
            Texture2D headerComponents = Resources.Load<Texture2D>(
                "GameplaySkin/glossy-cartoon-header-components");
            Texture2D boardPanelTexture = Resources.Load<Texture2D>(
                "GameplaySkin/glossy-orange-peach-board-panel");
            if (finalReference == null || headerComponents == null ||
                boardPanelTexture == null)
            {
                Debug.LogError("[GameplayReferenceSkin] Final play-area resources are missing.");
                return;
            }

            // Purple rounded board frame (transparent centre, 9-sliced, Full Rect mesh) from the purple theme;
            // falls back to the old orange panel if the asset is missing.
            boardBackgroundSprite = Resources.Load<Sprite>(Hud + "board_frame");
            if (boardBackgroundSprite == null)
            {
                transparentBoardTexture = CreateTransparentBoardTexture(boardPanelTexture);
                boardBackgroundSprite = Sprite.Create(
                    transparentBoardTexture,
                    new Rect(0f, 0f, transparentBoardTexture.width, transparentBoardTexture.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0u,
                    SpriteMeshType.FullRect,
                    new Vector4(40f, 40f, 40f, 40f));
            }

            GameObject root = CreateUiObject("GlossyPlayAreaSkin", gameScreen);
            skinRoot = root.GetComponent<RectTransform>();
            Stretch(skinRoot);
            root.transform.SetAsFirstSibling();

            // Do not add an opaque full-screen UI background here. The puzzle is
            // world-space while this Canvas is Screen Space Overlay, so such an
            // image would hide every piece. PrepareCamera supplies the same purple
            // background behind the puzzle without covering it.

            // Purple top bar with rounded lower corners (sliced); solid purple fallback.
            Image header = CreateHudImage("HeaderBackground", root.transform, "top_bar_crisp", true);
            if (header.sprite == null)
                header.color = HudPurple;
            headerBackground = header.rectTransform;
            headerDivider = CreateSolidImage(
                "HeaderCreamDivider", root.transform, new Color(1f, 1f, 1f, 0f)).rectTransform;

            BuildHeader(root.transform, headerComponents);
            BuildPuzzleFrame(root.transform);
            BuildBottomControls(root.transform, finalReference);
            FeedbackAnimation feedback = GetComponentInChildren<FeedbackAnimation>(true);
            appreciationText = feedback != null ? feedback.transform as RectTransform : null;
            skinReady = true;
            ApplyResponsiveLayout(BoardPanelAspect);
        }

        // Purple UI theme art (loaded at runtime from Resources).
        private const string Hud = "UI/GameplayPurple/";
        private static readonly Color32 HudPurple = new Color32(110, 42, 182, 255);
        private static readonly Color32 HudInk = new Color32(46, 16, 101, 255);

        private static Image CreateHudImage(string name, Transform parent, string sprite, bool sliced = false)
        {
            Image image = CreateSpriteImage(name, parent, Resources.Load<Sprite>(Hud + sprite));
            if (sliced && image.sprite != null && image.sprite.border.sqrMagnitude > 0f)
            {
                image.type = Image.Type.Sliced;
                image.preserveAspect = false;
            }
            return image;
        }

        private static void Fill(RectTransform rect, float minX, float minY, float maxX, float maxY)
        {
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void BuildHeader(Transform parent, Texture2D headerComponents)
        {
            // Timer: gold stopwatch overlapping a cream pill, as in the purple design.
            Image timer = CreateSolidImage("TimerPanel", parent, new Color(1f, 1f, 1f, 0f));
            timerPanel = timer.rectTransform;
            Image pill = CreateHudImage("TimerPill", timer.transform, "pill_cream", true);
            Fill(pill.rectTransform, 0.30f, 0.16f, 1f, 0.84f);
            Image watch = CreateHudImage("Stopwatch", timer.transform, "stopwatch");
            Fill(watch.rectTransform, 0f, 0f, 0.40f, 1f);

            timerLabel = CreateText("TimerText", timer.transform, "04:59", 64f);
            Fill(timerLabel.rectTransform, 0.40f, 0.20f, 0.97f, 0.80f);
            timerLabel.color = HudInk;
            timerLabel.fontStyle = FontStyles.Bold;
            timerLabel.alignment = TextAlignmentOptions.Center;

            levelBanner = CreateUiObject("LevelBanner", parent).GetComponent<RectTransform>();
            Image levelPill = CreateHudImage("LevelPill", levelBanner, "level_pill_dark", true);
            Stretch(levelPill.rectTransform);

            levelLabel = CreateText("LevelLabel", levelBanner, "Level 1", 76f);
            Fill(levelLabel.rectTransform, 0.10f, 0.16f, 0.90f, 0.86f);
            levelLabel.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            levelLabel.color = Color.white;

            Sprite hardSprite = CreateSpriteFromTopLeft(
                headerComponents, 80f, 230f, 600f, 175f);
            Image hardBackground = CreateSpriteImage("HardBadge", parent, hardSprite);
            hardBackground.preserveAspect = true;
            hardBadge = hardBackground.rectTransform;

            Image leftSeparator = CreateHudImage("LeftHeaderSeparator", parent, "divider_v");
            leftSeparator.preserveAspect = true;
            leftHeaderSeparator = leftSeparator.rectTransform;

            Image rightSeparator = CreateHudImage("RightHeaderSeparator", parent, "divider_v");
            rightSeparator.preserveAspect = true;
            rightHeaderSeparator = rightSeparator.rectTransform;

            Sprite settingsSprite = CreateSpriteFromTopLeft(
                headerComponents, 1740f, 25f, 390f, 370f);
            // Same purple gear the play-area quick menu uses.
            Sprite quickMenuGear = Resources.Load<Sprite>("UI/QuickMenuPurple/btn_gear");
            if (quickMenuGear != null)
                settingsSprite = quickMenuGear;
            Image settings = CreateSpriteImage("SettingsButton", parent, settingsSprite);
            settingsButton = settings.rectTransform;
            settings.preserveAspect = true;
            settings.raycastTarget = true;
            Button settingsUiButton = settings.gameObject.AddComponent<Button>();
            settingsUiButton.targetGraphic = settings;
            settingsUiButton.onClick.AddListener(ToggleQuickMenu);
        }

        private void BuildPuzzleFrame(Transform parent)
        {
            // Use independent border strips instead of a filled/sliced Image.
            // Runtime-created sliced sprites can sample an opaque centre from the
            // source texture and cover the world-space puzzle on Overlay canvases.
            Color cream = new Color32(255, 247, 219, 255);

            // The frame is intentionally inset, so cover the exposed play-area
            // background at its left and right edges. This keeps portrait puzzles
            // bordered in cream instead of showing purple/blue side gutters.
            Image leftGutter = CreateSolidImage("PuzzleFrameLeftGutter", parent, cream);
            this.leftGutter = leftGutter.rectTransform;
            Image rightGutter = CreateSolidImage("PuzzleFrameRightGutter", parent, cream);
            this.rightGutter = rightGutter.rectTransform;

            GameObject frame = CreateUiObject("PuzzleFrame", parent);
            puzzleFrame = frame.GetComponent<RectTransform>();
        }

        private void BuildBottomControls(Transform parent, Texture2D finalReference)
        {
            // Complete Level: green button, AD badge, title and the 4 rewarded-ad stages (10/30/60/100%).
            Image controls = CreateHudImage("CompleteLevelVisual", parent, "btn_green_rect", true);
            bottomControls = controls.rectTransform;
            Image adBadge = CreateHudImage("AdBadge", controls.transform, "ad_badge");
            Fill(adBadge.rectTransform, 0.04f, 0.14f, 0.25f, 0.90f);
            TextMeshProUGUI completeTitle = CreateText("Title", controls.transform, "Complete Level", 46f);
            Fill(completeTitle.rectTransform, 0.27f, 0.56f, 0.96f, 0.90f);
            completeTitle.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            completeTitle.fontSizeMin = 16f; // must shrink to fit narrow phones
            completeTitle.textWrappingMode = TextWrappingModes.NoWrap;
            completeTitle.color = Color.white;
            // Dark green outline on an instanced material (the shared font material has no outline).
            Material outlined = completeTitle.fontMaterial;
            outlined.EnableKeyword("OUTLINE_ON");
            outlined.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(23, 98, 14, 255));
            outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
            outlined.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            // Four rewarded-ad stages: blue number tiles on a cream strip.
            Image strip = CreateHudImage("StageStrip", controls.transform, "num_strip_cream", true);
            Fill(strip.rectTransform, 0.315f, 0.13f, 0.86f, 0.56f);
            strip.pixelsPerUnitMultiplier = 1.8f; // the strip is ~85 units tall; keep its rounded caps inside it
            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.33f + i * 0.13f;
                Image tile = CreateHudImage("Stage" + (i + 1), controls.transform, "num_tile_blue");
                Fill(tile.rectTransform, x0, 0.17f, x0 + 0.12f, 0.52f);
                TextMeshProUGUI number = CreateText("Number", tile.transform, (i + 1).ToString(), 44f);
                Fill(number.rectTransform, 0.1f, 0.08f, 0.9f, 0.92f);
                number.fontStyle = FontStyles.Bold;
                number.color = Color.white;
            }

            hintControlVisual = BuildSquareControl(parent, "HintVisual", "icon_bulb").rectTransform;
            magicHintControlVisual = BuildSquareControl(parent, "MagicHintVisual", "icon_wand").rectTransform;
            BuildCountBadge(hintControlVisual);
            BuildCountBadge(magicHintControlVisual);

            // The bottom strip is left clear for the real banner ad (play screen only).
            Image footer = CreateSolidImage("FooterPanel", parent, new Color(1f, 1f, 1f, 0f));
            footerPanel = footer.rectTransform;

            hintButton = CreateHitButton("HintButton", parent, UseHint);
            completeLevelButton = CreateHitButton("CompleteLevelButton", parent, CompleteLevelByRewardedAd);
            magicHintButton = CreateHitButton("MagicHintButton", parent, UseMagicHint);
        }

        /// <summary>Cream square button with a purple frame, the icon to the right and an AD badge (hint / magic hint).</summary>
        private static Image BuildSquareControl(Transform parent, string name, string icon)
        {
            Image square = CreateHudImage(name, parent, "btn_square_cream");
            Image glyph = CreateHudImage("Icon", square.transform, icon);
            Fill(glyph.rectTransform, 0.34f, 0.16f, 0.92f, 0.92f);
            Image badge = CreateHudImage("AdBadge", square.transform, "ad_badge");
            Fill(badge.rectTransform, 0.08f, 0.10f, 0.54f, 0.56f);
            return square;
        }

        /// <summary>The booster's quantity, in the AD badge's place while the player owns any.</summary>
        private void BuildCountBadge(RectTransform control)
        {
            Image badge = CreateHudImage("CountBadge", control, "num_tile_blue");
            Fill(badge.rectTransform, 0.08f, 0.08f, 0.50f, 0.50f);
            TextMeshProUGUI number = CreateText("Number", badge.transform, string.Empty, 52f);
            Fill(number.rectTransform, 0.06f, 0.08f, 0.94f, 0.92f);
            number.fontStyle = FontStyles.Bold;
            number.fontSizeMin = 16f;
            number.textWrappingMode = TextWrappingModes.NoWrap;
            number.color = Color.white;
            badge.gameObject.SetActive(false);
        }

        /// <summary>Shows the owned quantity on the booster buttons (they share one inventory), or the AD badge at zero.</summary>
        public void SetBoosterCount(int count)
        {
            SetBoosterCount(hintControlVisual, count);
            SetBoosterCount(magicHintControlVisual, count);
        }

        private static void SetBoosterCount(RectTransform control, int count)
        {
            if (control == null)
                return;
            Transform badge = control.Find("CountBadge");
            badge.GetComponentInChildren<TextMeshProUGUI>(true).text = count > 99 ? "99+" : count.ToString();
            badge.gameObject.SetActive(count > 0);
            control.Find("AdBadge").gameObject.SetActive(count <= 0);
        }

        /// <summary>The button a booster is collected into.</summary>
        public RectTransform BoosterSlot(bool magic) => magic ? magicHintControlVisual : hintControlVisual;

        public Sprite BoosterIcon(bool magic)
        {
            RectTransform slot = BoosterSlot(magic);
            return slot != null ? slot.Find("Icon").GetComponent<Image>().sprite : null;
        }

        private void ApplyResponsiveLayout(float requestedPuzzleAspect)
        {
            if (!skinReady || skinRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            layoutScreenWidth = Screen.width;
            layoutScreenHeight = Screen.height;

            Rect safe = GetNormalizedSafeArea();
            float safeWidth = safe.width;
            float safeHeight = safe.height;
            float top = safe.yMax;
            float bottom = safe.yMin;
            float screenAspect = Mathf.Max(0.1f, (float)Screen.width / Screen.height);

            // HUD column: header items and bottom buttons keep their phone (9:16)
            // proportions. On tablets / desktop the column is centred instead of
            // stretching the sliced button art across the whole width.
            float columnWidth = Mathf.Min(safeWidth, safeHeight / screenAspect * ReferenceAspect);
            Rect column = new Rect(
                safe.xMin + (safeWidth - columnWidth) * 0.5f, safe.yMin, columnWidth, safeHeight);

            // Header, controls and footer are laid out from the safe-area edges.
            // Their heights are proportional to the usable display, while the
            // board consumes all space left between them.
            float headerHeight = Mathf.Clamp(safeHeight * 0.115f, 0.10f, 0.125f);
            float headerBottom = top - headerHeight;
            // Paint behind the display cutout as part of the same red header,
            // while keeping interactive elements inside the safe-area band.
            PlaceAnchored(headerBackground, 0f, headerBottom, 1f, 1f);
            PlaceAnchored(headerDivider, 0f, headerBottom - safeHeight * 0.006f, 1f, headerBottom);
            // Positions measured from the play-screen demo (941 px wide, header band 180 px).
            PlaceWithinSafe(levelBanner, column, 0.027f, 0.17f, 0.377f, 0.83f, headerBottom, top);
            PlaceWithinSafe(hardBadge, column, 0.045f, 0.02f, 0.285f, 0.24f, headerBottom, top);
            PlaceWithinSafe(leftHeaderSeparator, column, 0.390f, 0.30f, 0.402f, 0.72f, headerBottom, top);
            PlaceWithinSafe(timerPanel, column, 0.425f, 0.12f, 0.750f, 0.88f, headerBottom, top);
            PlaceWithinSafe(rightHeaderSeparator, column, 0.783f, 0.30f, 0.795f, 0.72f, headerBottom, top);
            PlaceWithinSafe(settingsButton, column, 0.826f, 0.14f, 0.965f, 0.84f, headerBottom, top);

            // Reserved banner area: exactly as tall as the banner really is (nothing while it is hidden or not loaded),
            // measured up from the safe area, where the ad SDK anchors it. The controls start a clear gap above it.
            layoutBannerPixels = CurrentBannerPixels();
            float footerBottom = bottom;
            float footerTop = footerBottom + Mathf.Min(layoutBannerPixels / Screen.height, safeHeight * 0.2f);
            PlaceAnchored(footerPanel, safe.xMin, footerBottom, safe.xMax, footerTop);

            // Compact, evenly spaced row: one wide button and two squares (equal gaps between all three). The row is
            // as tall as a square button, so the art keeps its shape on every aspect ratio.
            const float squareWidth = 0.158f;
            float controlsHeight = Mathf.Min(safeHeight * 0.088f, columnWidth * squareWidth * screenAspect * 1.04f);
            float controlsBottom = footerTop + safeHeight * ControlsGap;
            float controlsTop = controlsBottom + controlsHeight;

            float completeLeft = column.xMin + columnWidth * 0.040f;
            float completeRight = column.xMin + columnWidth * 0.510f;
            float hintLeft = column.xMin + columnWidth * 0.577f;
            float hintRight = hintLeft + columnWidth * squareWidth;
            float magicLeft = column.xMin + columnWidth * 0.802f;
            float magicRight = magicLeft + columnWidth * squareWidth;
            PlaceAnchored(bottomControls, completeLeft, controlsBottom, completeRight, controlsTop);
            PlaceAnchored(hintControlVisual, hintLeft, controlsBottom, hintRight, controlsTop);
            PlaceAnchored(magicHintControlVisual, magicLeft, controlsBottom, magicRight, controlsTop);
            PlaceAnchored(completeLevelButton, completeLeft, controlsBottom, completeRight, controlsTop);
            PlaceAnchored(hintButton, hintLeft, controlsBottom, hintRight, controlsTop);
            PlaceAnchored(magicHintButton, magicLeft, controlsBottom, magicRight, controlsTop);

            // The board takes everything between the header and the controls, and
            // the full safe width minus a slim side margin (previously capped at
            // 68% of the width). The aspect fit below never stretches the art.
            float slotBottom = controlsTop + safeHeight * 0.010f;
            float appreciationBand = appreciationText != null ? safeHeight * AppreciationBand : 0f;
            float slotTop = headerBottom - safeHeight * 0.014f - appreciationBand;
            float slotHeight = Mathf.Max(0.1f, slotTop - slotBottom);
            float sideMargin = Mathf.Min(safeWidth * 0.03f, safeHeight / screenAspect * 0.03f);
            float slotWidth = Mathf.Max(0.1f, safeWidth - sideMargin * 2f);
            float puzzleAspect = Mathf.Clamp(requestedPuzzleAspect, 0.25f, 2f);

            float boardHeight = slotHeight;
            float boardWidth = boardHeight * puzzleAspect / screenAspect;
            if (boardWidth > slotWidth)
            {
                boardWidth = slotWidth;
                boardHeight = boardWidth * screenAspect / puzzleAspect;
            }

            float boardCenterX = safe.xMin + safeWidth * 0.5f;
            float boardCenterY = (slotBottom + slotTop) * 0.5f;
            puzzleViewport = new Rect(
                boardCenterX - boardWidth * 0.5f,
                boardCenterY - boardHeight * 0.5f,
                boardWidth,
                boardHeight);

            float framePadX = Mathf.Min(safeWidth * 0.018f, 0.018f);
            float framePadY = Mathf.Min(safeHeight * 0.008f, 0.008f);
            Rect frameRect = ExpandRect(puzzleViewport, framePadX, framePadY, safe);
            PlaceAnchored(puzzleFrame, frameRect.xMin, frameRect.yMin, frameRect.xMax, frameRect.yMax);
            // Fill only the unused horizontal band with the light frame colour.
            // This avoids colored side bars without stretching the puzzle image.
            PlaceAnchored(leftGutter, safe.xMin, frameRect.yMin, frameRect.xMin, frameRect.yMax);
            PlaceAnchored(rightGutter, frameRect.xMax, frameRect.yMin, safe.xMax, frameRect.yMax);

            // Upper-right, right above the board: never over the board, header or timer on any aspect ratio.
            if (appreciationText != null)
            {
                float bandBottom = frameRect.yMax + safeHeight * 0.003f;
                float bandTop = Mathf.Min(bandBottom + appreciationBand, headerBottom - safeHeight * 0.004f);
                float right = Mathf.Min(frameRect.xMax, safe.xMax - safeWidth * 0.02f);
                float left = right - Mathf.Max(safeWidth * 0.5f, 0.1f);
                PlaceAnchored(appreciationText, Mathf.Max(left, safe.xMin), bandBottom, right, bandTop);
            }
        }

        private static Rect GetNormalizedSafeArea()
        {
            Rect safePixels = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0)
                return new Rect(0f, 0f, 1f, 1f);

            // Device Simulator can briefly retain the previous device's safe-area
            // dimensions after the Game view resolution changes. Intersecting it
            // with the active render target prevents anchors greater than 1.
            float xMin = Mathf.Clamp(safePixels.xMin, 0f, Screen.width);
            float yMin = Mathf.Clamp(safePixels.yMin, 0f, Screen.height);
            float xMax = Mathf.Clamp(safePixels.xMax, xMin, Screen.width);
            float yMax = Mathf.Clamp(safePixels.yMax, yMin, Screen.height);

            if (xMax - xMin < Screen.width * 0.5f || yMax - yMin < Screen.height * 0.5f)
                return new Rect(0f, 0f, 1f, 1f);

            return Rect.MinMaxRect(
                xMin / Screen.width,
                yMin / Screen.height,
                xMax / Screen.width,
                yMax / Screen.height);
        }

        private static Rect ExpandRect(Rect rect, float x, float y, Rect limits)
        {
            return Rect.MinMaxRect(
                Mathf.Max(limits.xMin, rect.xMin - x),
                Mathf.Max(limits.yMin, rect.yMin - y),
                Mathf.Min(limits.xMax, rect.xMax + x),
                Mathf.Min(limits.yMax, rect.yMax + y));
        }

        private static void PlaceWithinSafe(
            RectTransform rect,
            Rect safe,
            float minX,
            float minY,
            float maxX,
            float maxY,
            float bandBottom,
            float bandTop)
        {
            float x1 = Mathf.Lerp(safe.xMin, safe.xMax, minX);
            float x2 = Mathf.Lerp(safe.xMin, safe.xMax, maxX);
            float y1 = Mathf.Lerp(bandBottom, bandTop, minY);
            float y2 = Mathf.Lerp(bandBottom, bandTop, maxY);
            PlaceAnchored(rect, x1, y1, x2, y2);
        }

        private void PrepareCamera()
        {
            gameplayCamera = Camera.main;
            if (gameplayCamera == null || !gameplayCamera.orthographic)
                return;

            gameplayCamera.clearFlags = CameraClearFlags.SolidColor;
            gameplayCamera.backgroundColor = new Color32(255, 247, 219, 255);
            gameplayCamera.orthographicSize = 10f;
            Vector3 position = gameplayCamera.transform.position;
            position.x = 0f;
            position.y = 0f;
            gameplayCamera.transform.position = position;
            puzzleFitted = false;
        }

        private bool TryGetPuzzleBounds(out Bounds bounds, out int renderedPieceCount)
        {
            bounds = default;
            renderedPieceCount = 0;
            if (manager == null || gameplayCamera == null)
                return false;

            PuzzlePiece[] pieces = FindObjectsByType<PuzzlePiece>(FindObjectsSortMode.None);
            if (pieces == null || pieces.Length == 0)
                return false;

            bool initialized = false;
            for (int i = 0; i < pieces.Length; i++)
            {
                SpriteRenderer renderer = pieces[i].GetComponentInChildren<SpriteRenderer>();
                if (renderer == null || renderer.sprite == null)
                    continue;

                renderedPieceCount++;

                if (!initialized)
                {
                    bounds = renderer.bounds;
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return initialized && renderedPieceCount > 0 &&
                bounds.size.x > 0.01f && bounds.size.y > 0.01f;
        }

        private Bounds ConfigureBoardBackground(Bounds puzzleBounds)
        {
            if (boardBackgroundSprite == null)
                return puzzleBounds;

            if (boardBackgroundRenderer == null)
            {
                GameObject background = new GameObject("PuzzleBoardBackground");
                boardBackgroundRenderer = background.AddComponent<SpriteRenderer>();
                boardBackgroundRenderer.sprite = boardBackgroundSprite;
                boardBackgroundRenderer.drawMode = SpriteDrawMode.Sliced;
                boardBackgroundRenderer.maskInteraction = SpriteMaskInteraction.None;
            }

            // The frame has a transparent centre, so it is drawn ABOVE the pieces:
            // their outer edges tuck under the border band instead of covering it.
            boardBackgroundRenderer.sortingOrder = BoardFrameSortingOrder;

            // Inner opening of board_frame.png, in sprite pixels from each edge
            // (measured from the art: purple band ends at these offsets).
            float ppu = boardBackgroundSprite.pixelsPerUnit;
            Vector4 inset = boardBackgroundSprite == Resources.Load<Sprite>(Hud + "board_frame")
                ? BoardFrameOpening
                : new Vector4(40f, 40f, 40f, 40f);
            // Let the border cover a few pixels of the outer pieces so no seam shows.
            const float overlapPx = 4f;
            float left = (inset.x - overlapPx) / ppu;
            float bottom = (inset.y - overlapPx) / ppu;
            float right = (inset.z - overlapPx) / ppu;
            float top = (inset.w - overlapPx) / ppu;

            // Scale the 9-slice so the border thickness stays proportional to the
            // board (same look on every grid size and screen) without distortion.
            float targetBand = Mathf.Min(puzzleBounds.size.x, puzzleBounds.size.y) * 0.04f;
            float scale = Mathf.Max(0.01f, targetBand / Mathf.Max(0.01f, (left + right) * 0.5f));

            Transform frame = boardBackgroundRenderer.transform;
            frame.localScale = new Vector3(scale, scale, 1f);
            boardBackgroundRenderer.size = new Vector2(
                puzzleBounds.size.x / scale + left + right,
                puzzleBounds.size.y / scale + bottom + top);
            // Asymmetric insets: shift the frame so its opening is centred on the board.
            Vector2 openingOffset = new Vector2((left - right) * 0.5f, (bottom - top) * 0.5f) * scale;
            frame.position = new Vector3(
                puzzleBounds.center.x - openingOffset.x,
                puzzleBounds.center.y - openingOffset.y,
                puzzleBounds.center.z);

            return boardBackgroundRenderer.bounds;
        }

        private static Texture2D CreateTransparentBoardTexture(Texture2D source)
        {
            Color32[] pixels = source.GetPixels32();
            const byte blackThreshold = 12;

            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                if (pixel.r <= blackThreshold &&
                    pixel.g <= blackThreshold &&
                    pixel.b <= blackThreshold)
                {
                    pixel.a = 0;
                    pixels[i] = pixel;
                }
            }

            Texture2D transparent = new Texture2D(
                source.width,
                source.height,
                TextureFormat.RGBA32,
                false);
            transparent.name = source.name + "_TransparentCorners";
            transparent.wrapMode = TextureWrapMode.Clamp;
            transparent.filterMode = FilterMode.Bilinear;
            transparent.SetPixels32(pixels);
            transparent.Apply(false, false);
            return transparent;
        }

        private void FitPuzzleCamera(Bounds bounds)
        {
            if (puzzleViewport.width <= 0.001f || puzzleViewport.height <= 0.001f ||
                float.IsNaN(puzzleViewport.width) || float.IsNaN(puzzleViewport.height) ||
                float.IsInfinity(puzzleViewport.width) || float.IsInfinity(puzzleViewport.height))
            {
                ApplyResponsiveLayout(BoardPanelAspect);
            }

            if (puzzleViewport.width <= 0.001f || puzzleViewport.height <= 0.001f)
                return;

            float aspect = Mathf.Max(0.1f, (float)Screen.width / Screen.height);
            const float padding = 0.995f;
            float sizeForHeight = bounds.size.y / (2f * puzzleViewport.height * padding);
            float sizeForWidth = bounds.size.x / (2f * aspect * puzzleViewport.width * padding);
            float orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);
            gameplayCamera.orthographicSize = orthographicSize;

            float worldHeight = orthographicSize * 2f;
            float worldWidth = worldHeight * aspect;
            Vector2 viewportCenter = puzzleViewport.center;
            Vector3 position = gameplayCamera.transform.position;
            position.x = bounds.center.x - (viewportCenter.x - 0.5f) * worldWidth;
            position.y = bounds.center.y - (viewportCenter.y - 0.5f) * worldHeight;
            gameplayCamera.transform.position = position;
        }

        /// <summary>
        /// Gear: opens the quick menu (sound, music, exit) over a dimmed screen; the menu's own gear on top of
        /// this one closes it again, as does a tap on the dim. The menu pauses the timer and the board.
        /// </summary>
        private void ToggleQuickMenu()
        {
            GameplayQuickMenu menu = GetComponent<GameplayQuickMenu>();
            if (menu == null)
                return;
            if (GameplayQuickMenu.IsOpen)
                menu.Close();
            else
                menu.Open();
        }

        private void UseHint()
        {
            manager?.OnHintClick();
        }

        private void UseMagicHint()
        {
            manager?.OnMagicHintClick();
        }

        private void CompleteLevelByRewardedAd()
        {
            manager?.OnCompleteLevelByRewardedAd();
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string value, float fontSize)
        {
            GameObject go = CreateUiObject(name, parent);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontSize * 0.72f;
            text.fontSizeMax = fontSize;
            if (boldFont != null)
            {
                text.font = boldFont;
                text.fontSharedMaterial = boldFont.material;
                return text;
            }
            TMP_FontAsset balooFont = TMP_Settings.defaultFontAsset;
            if (balooFont != null && balooFont.name.Contains("Baloo"))
            {
                text.font = balooFont;
                text.fontSharedMaterial = balooFont.material;
            }
            else if (manager != null && manager.levelText != null && manager.levelText.font != null)
            {
                // Fallback for scenes loaded before TMP settings initialize.
                text.font = manager.levelText.font;
                text.fontSharedMaterial = manager.levelText.font.material;
            }
            return text;
        }

        private static Image CreateSpriteImage(string name, Transform parent, Sprite sprite)
        {
            GameObject go = CreateUiObject(name, parent);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Image CreateSolidImage(string name, Transform parent, Color color)
        {
            GameObject go = CreateUiObject(name, parent);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void CreateBorderStrip(
            string name,
            Transform parent,
            Color color,
            float minX,
            float minY,
            float maxX,
            float maxY)
        {
            Image strip = CreateSolidImage(name, parent, color);
            PlaceAnchored(strip.rectTransform, minX, minY, maxX, maxY);
        }

        private static RectTransform CreateHitButton(
            string name,
            Transform parent,
            UnityEngine.Events.UnityAction action)
        {
            GameObject go = CreateUiObject(name, parent);
            Image image = go.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.001f);
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(action);
            return go.GetComponent<RectTransform>();
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void PlaceAnchored(RectTransform rect, float minX, float minY, float maxX, float maxY)
        {
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private static void Stretch(RectTransform rect)
        {
            PlaceAnchored(rect, 0f, 0f, 1f, 1f);
        }

        private static Sprite CreateSpriteFromTopLeft(
            Texture2D texture, float x, float y, float width, float height)
        {
            float unityY = texture.height - y - height;
            return Sprite.Create(
                texture,
                new Rect(x, unityY, width, height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private static Sprite CreateSlicedSpriteFromTopLeft(
            Texture2D texture,
            float x,
            float y,
            float width,
            float height,
            Vector4 border)
        {
            float unityY = texture.height - y - height;
            return Sprite.Create(
                texture,
                new Rect(x, unityY, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
        }
    }
}
