using System.Linq;
using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    /// <summary>
    /// Rebuilds the visuals of the six themed popups (Offers, Daily Reward, Challenge, No Ads, VIP, Piggy Bank)
    /// inside AppShell.prefab. The popup root objects are kept, so AppPopupHost registrations and the
    /// OffersPopupView / SimplePopupView components stay in place; only their children are rebuilt and re-wired.
    /// Art lives in GUI/Popups (designed with OpenAI Codex).
    /// </summary>
    public static partial class ThemedPopupsBuilder
    {
        private const string ShellPrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
        private const string ThemePath = "Assets/TheVayuputra/JigsawPuzzle/Data/UI/UITheme.asset";
        private const string ArtRoot = "Assets/TheVayuputra/JigsawPuzzle/GUI/Popups";
        private const string MaterialFolder = ArtRoot + "/Materials";

        // Popups are aspect-fitted into this box (canvas reference is 1080x1920).
        private const float MaxWidth = 940f;
        private const float MaxHeight = 1260f;

        private static readonly Color BodyBrown = Hex("5A1E0E");
        private static readonly Color SubBrown = Hex("8A4A2A");
        private static readonly Color White = Color.white;

        private const string ExtraBoldFontPath = "Assets/Resources/Fonts/Baloo2-ExtraBold SDF.asset";

        private static UITheme theme;
        private static TMP_FontAsset extraBold;
        private static readonly Dictionary<string, Material> outlineMaterials = new Dictionary<string, Material>();

        [MenuItem("Tools/Jigsaw/Build Themed Popups")]
        public static void Build()
        {
            ConfigureImports();
            GameObject root = PrefabUtility.LoadPrefabContents(ShellPrefabPath);
            try
            {
                Transform overlay = FindDeep(root.transform, "PopupOverlay");
                if (overlay == null)
                {
                    Debug.LogError("[ThemedPopupsBuilder] PopupOverlay not found in AppShell.");
                    return;
                }
                Apply(overlay);
                PrefabUtility.SaveAsPrefabAsset(root, ShellPrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[ThemedPopupsBuilder] Rebuilt themed popups in AppShell.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Rebuilds the six popups under the given PopupOverlay. Also called by AppHomeScreenBuilder.</summary>
        public static void Apply(Transform overlay)
        {
            theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            // Bold popup text uses the real Baloo 2 ExtraBold weight (falls back to Regular + faux bold if missing).
            extraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ExtraBoldFontPath);
            outlineMaterials.Clear();

            BuildOffersPurple(overlay.Find("OffersPopup"));
            BuildDailyRewardPurple(overlay.Find("DailyTaskPopup"));
            BuildChallengePurple(overlay.Find("ChallengePopup"));
            BuildNoAdsPurple(overlay.Find("NoAdsPopup"));
            BuildVipPurple(overlay.Find("VipPopup"));
            BuildPiggyPurple(overlay.Find("PiggyBankPopup"));
            BuildShopPurple(overlay.Find("CoinPacksPopup"));
            // Shop tab: the Shop is its own tab screen now (nav stays visible); "+" buttons still open the CoinPacks popup.
            BuildShopTabPurple(overlay.root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "ShopScreen"));
            WireShopTabToScreen(overlay.root);
            BuildExitPurple(overlay.parent != null ? overlay.parent.Find("GameExitPanel") : null);
            BuildCollectionPurple(overlay.parent != null ? overlay.parent.Find("CollectionPanel") : null);
            BuildLuckySpinPurple(overlay, overlay.root.GetComponentInChildren<AppPopupHost>(true));
            BuildEventCenterPurple(overlay.root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "EventsScreen"));
        }

        // Normalized bands of each panel.png (origin bottom-left), measured from the art.
        private struct Frame
        {
            public float titleBottom, titleTop, bodyTop;
        }

        private static Frame FrameFor(string art)
        {
            switch (art)
            {
                case "Offers": return new Frame { titleBottom = 0.875f, titleTop = 0.975f, bodyTop = 0.856f };
                case "DailyReward": return new Frame { titleBottom = 0.85f, titleTop = 0.935f, bodyTop = 0.836f };
                case "Challenge": return new Frame { titleBottom = 0.84f, titleTop = 0.97f, bodyTop = 0.823f };
                case "NoAds": return new Frame { titleBottom = 0.86f, titleTop = 0.975f, bodyTop = 0.841f };
                case "Vip": return new Frame { titleBottom = 0.825f, titleTop = 0.925f, bodyTop = 0.802f };
                default: return new Frame { titleBottom = 0.845f, titleTop = 0.975f, bodyTop = 0.827f };
            }
        }

        // ------------------------------------------------------------------ popups

        private static void BuildOffers(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform popup = PreparePopup(popupT, "Offers", out Frame f);
            Title(popup, "Special Offers", Hex("8E1414"), f);
            Button close = CloseButton(popup);
            Hero(popup, "Offers", f, 0.2f);

            Button coins = OfferRow(popup, 0.615f, "Coin Packs", "Fill up your purse", "icon_coins", "btn_gold", "Coins", Hex("7A4300"));
            Button noAds = OfferRow(popup, 0.445f, "No Ads", "Puzzle without breaks", "NoAds/hero", "btn_blue", "No Ads", Hex("0B3F7A"));
            Button vip = OfferRow(popup, 0.275f, "VIP", "Royal perks daily", "Vip/hero", "btn_purple", "VIP", Hex("3E1170"));
            Text(popup, "Footer", "Tap a deal to see details", 34f, Hex("B03A1A"), null, TextAlignmentOptions.Center,
                new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.1f), true);

            OffersPopupView view = popupT.GetComponent<OffersPopupView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("coinPacksButton").objectReferenceValue = coins;
            so.FindProperty("noAdsButton").objectReferenceValue = noAds;
            so.FindProperty("vipButton").objectReferenceValue = vip;
            so.ApplyModifiedPropertiesWithoutUndo();
            AttachMotion(popupT);
        }

        private static Button OfferRow(RectTransform popup, float top, string name, string sub, string icon, string btnSprite, string btnText, Color btnOutline)
        {
            string id = name.Replace(" ", "");
            RectTransform row = SlicedImage(popup, id + "Row", PopupSprite("Offers", "icon_row"), new Vector2(0.075f, top - 0.145f), new Vector2(0.925f, top));
            Img(row, "Icon", icon.Contains("/") ? LoadSprite(ArtRoot + "/" + icon + ".png") : PopupSprite("Offers", icon), new Vector2(0.02f, 0.1f), new Vector2(0.22f, 0.9f));
            Text(row, "Name", name, 46f, BodyBrown, null, TextAlignmentOptions.BottomLeft, new Vector2(0.23f, 0.5f), new Vector2(0.6f, 0.88f), true);
            Text(row, "Sub", sub, 30f, SubBrown, null, TextAlignmentOptions.TopLeft, new Vector2(0.23f, 0.12f), new Vector2(0.6f, 0.5f), false);
            return PillButton(row, id + "Button", btnSprite, btnText, 34f, btnOutline, new Vector2(0.6f, 0.16f), new Vector2(0.97f, 0.84f));
        }

        private static void BuildDailyReward(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform popup = PreparePopup(popupT, "DailyReward", out Frame f);
            TextMeshProUGUI title = Title(popup, "Daily Reward", Hex("125C12"), f);
            Button close = CloseButton(popup);
            RectTransform hero = Img(popup, "Hero", PopupSprite("DailyReward", "hero"), new Vector2(0.32f, 0.725f), new Vector2(0.68f, 0.855f));

            float aspect = popup.rect.height / popup.rect.width;
            float tileH = 0.138f;
            float tileW = tileH * aspect;
            var tiles = new List<(Image bg, TextMeshProUGUI day, TextMeshProUGUI amount, GameObject icon, GameObject mark)>();
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, rowIdx = i / 3;
                float cx = 0.5f + (col - 1) * (tileW + 0.045f);
                float top = 0.72f - rowIdx * (tileH + 0.012f);
                // Sprites, labels and amounts are set at runtime by DailyRewardPopupView from the saved state.
                RectTransform t = Img(popup, "Day" + (i + 1), PopupSprite("DailyReward", i == 0 ? "day_tile_today" : "day_tile"),
                    new Vector2(cx - tileW / 2f, top - tileH), new Vector2(cx + tileW / 2f, top), false);
                TextMeshProUGUI day = Text(t, "Label", "Day " + (i + 1), 30f, BodyBrown, null,
                    TextAlignmentOptions.Center, new Vector2(0.08f, 0.7f), new Vector2(0.92f, 0.93f), true);
                RectTransform coin = Img(t, "Coin", Shared("icon_coin"), new Vector2(0.28f, 0.3f), new Vector2(0.72f, 0.69f));
                TextMeshProUGUI amount = Text(t, "Amount", "+0", 32f, BodyBrown, null,
                    TextAlignmentOptions.Center, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.3f), true);
                tiles.Add((t.GetComponent<Image>(), day, amount, coin.gameObject, null));
            }

            float d7W = 0.66f;
            float d7H = d7W * (334f / 768f) / aspect;
            RectTransform day7 = Img(popup, "Day7", PopupSprite("DailyReward", "day7_tile"),
                new Vector2(0.5f - d7W / 2f, 0.418f - d7H), new Vector2(0.5f + d7W / 2f, 0.418f), false);
            TextMeshProUGUI day7Label = Text(day7, "Label", "Day 7", 30f, White, Hex("4A1A7A"), TextAlignmentOptions.Center, new Vector2(0.3f, 0.66f), new Vector2(0.7f, 0.82f), true);
            RectTransform gift = Img(day7, "Gift", PopupSprite("DailyReward", "hero"), new Vector2(0.06f, 0.1f), new Vector2(0.3f, 0.68f));
            TextMeshProUGUI body = Text(day7, "Amount", "Mega Gift", 34f, Hex("4A1A7A"), null,
                TextAlignmentOptions.Center, new Vector2(0.3f, 0.12f), new Vector2(0.84f, 0.64f), true);
            RectTransform day7Check = Img(day7, "ClaimedMark", Shared("icon_check"), new Vector2(0.82f, 0.2f), new Vector2(0.96f, 0.56f));
            day7Check.gameObject.SetActive(false);
            tiles.Add((day7.GetComponent<Image>(), day7Label, body, gift.gameObject, day7Check.gameObject));

            Button action = PillButton(popup, "ActionButton", "btn_green", "Claim", 54f, Hex("125C12"), new Vector2(0.26f, 0.098f), new Vector2(0.74f, 0.196f));
            WireSimple(popupT, title, body, action, close, null);

            DailyRewardPopupView view = popupT.GetComponent<DailyRewardPopupView>();
            if (view == null)
                view = popupT.gameObject.AddComponent<DailyRewardPopupView>();
            SerializedObject so = new SerializedObject(view);
            SerializedProperty days = so.FindProperty("days");
            days.arraySize = tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
            {
                SerializedProperty d = days.GetArrayElementAtIndex(i);
                d.FindPropertyRelative("background").objectReferenceValue = tiles[i].bg;
                d.FindPropertyRelative("dayLabel").objectReferenceValue = tiles[i].day;
                d.FindPropertyRelative("amountLabel").objectReferenceValue = tiles[i].amount;
                d.FindPropertyRelative("rewardIcon").objectReferenceValue = tiles[i].icon;
                d.FindPropertyRelative("claimedMark").objectReferenceValue = tiles[i].mark;
            }
            so.FindProperty("normalSprite").objectReferenceValue = PopupSprite("DailyReward", "day_tile");
            so.FindProperty("todaySprite").objectReferenceValue = PopupSprite("DailyReward", "day_tile_today");
            so.FindProperty("claimedSprite").objectReferenceValue = PopupSprite("DailyReward", "day_tile_claimed");
            so.FindProperty("claimButton").objectReferenceValue = action;
            so.FindProperty("claimLabel").objectReferenceValue = action.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Challenge follows the approved Codex design "Option A" (Temp/CodexPopups/challenge_design/out/challenge_mockup.png):
        // orange-gold frame, purple ribbon title, trophy/puzzle/stopwatch hero, objective card, two chips, green Play CTA.
        // Rects are normalized to the frame (origin bottom-left) from Codex's layout.json for that design.
        private static void BuildChallenge(Transform popupT)
        {
            if (popupT == null) return;
            const string v2 = "Challenge/v2/";
            RectTransform popup = PreparePopup(popupT, "Challenge", out Frame _, V2(v2, "panel"), 1490f, 1490f / 920f);
            popup.anchoredPosition = new Vector2(0f, -40f); // leave room for the ribbon above the frame
            AutoSlice(popup.Find("Panel").GetComponent<Image>());

            Color text = Hex("76110C");
            Img(popup, "Hero", V2(v2, "hero"), new Vector2(0.072f, 0.563f), new Vector2(0.928f, 0.969f));
            Img(popup, "Ribbon", V2(v2, "ribbon"), new Vector2(0.004f, 0.913f), new Vector2(1.003f, 1.126f), false);
            TextMeshProUGUI title = Text(popup, "Title", "Daily Challenge", 96f, Hex("FFF9F2"), Hex("3B0B52"), TextAlignmentOptions.Center,
                new Vector2(0.12f, 1.015f), new Vector2(0.88f, 1.1f), true);

            RectTransform card = SlicedImage(popup, "GoalCard", V2(v2, "objective_card"), new Vector2(0.071f, 0.383f), new Vector2(0.931f, 0.55f));
            TextMeshProUGUI body = Text(card, "Body", "Finish a 100-piece puzzle in under 10:00", 56f, text, null,
                TextAlignmentOptions.Center, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.86f), true);
            body.fontSharedMaterial = BoldMaterial(text);
            body.lineSpacing = -16f;

            ChallengeChip(popup, "RewardChip", V2(v2, "icon_coin_star"), "Coin reward", text, 0.061f, 0.483f);
            ChallengeChip(popup, "DailyChip", V2(v2, "icon_calendar_clock"), "New every day", text, 0.495f, 0.944f);

            RectTransform playRect = SlicedImage(popup, "ActionButton", V2(v2, "btn_play"), new Vector2(0.166f, 0.047f), new Vector2(0.833f, 0.224f));
            Image playImage = playRect.GetComponent<Image>();
            playImage.raycastTarget = true;
            Button action = playRect.gameObject.AddComponent<Button>();
            action.targetGraphic = playImage;
            playRect.gameObject.AddComponent<UiPressFeedback>();
            Text(playRect, "Label", "Play", 100f, Hex("FFFDF4"), Hex("087219"), TextAlignmentOptions.Center,
                new Vector2(0.1f, 0.12f), new Vector2(0.9f, 0.9f), true);

            Button close = CloseButton(popup, V2(v2, "btn_close"));
            RectTransform closeRect = (RectTransform)close.transform;
            // Design rect [0.863, 0.866, 1.001, 0.966].
            closeRect.sizeDelta = new Vector2(120f, 120f);
            closeRect.anchoredPosition = new Vector2(-0.068f * popup.rect.width, -0.084f * popup.rect.height);

            title.transform.SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimple(popupT, title, body, action, close, "Challenges are coming soon!");
        }

        private static void ChallengeChip(RectTransform popup, string name, Sprite icon, string label, Color color, float x0, float x1)
        {
            RectTransform chip = SlicedImage(popup, name, V2("Challenge/v2/", "chip"), new Vector2(x0, 0.251f), new Vector2(x1, 0.357f));
            Img(chip, "Icon", icon, new Vector2(0.04f, 0.1f), new Vector2(0.25f, 0.9f));
            TextMeshProUGUI tmp = Text(chip, "Label", label, 40f, color, null, TextAlignmentOptions.Left,
                new Vector2(0.27f, 0.12f), new Vector2(0.97f, 0.88f), true);
            tmp.fontSharedMaterial = BoldMaterial(color);
            tmp.textWrappingMode = TextWrappingModes.NoWrap; // spec: chip labels stay on one line, scale down instead
        }

        // No Ads follows Codex's approved v2 design (GUI/Popups/NoAds/no_ads_popup_preview_price.png):
        // red/gold frame, blue ribbon title, large chef-and-shield hero, chef-hat divider, gold pill, big green $1.99 CTA.
        // Rects are normalized to the frame (origin bottom-left) and come from Codex's layout.json for that design.
        private static void BuildNoAds(Transform popupT)
        {
            if (popupT == null) return;
            const string v2 = "NoAds/v2/";
            RectTransform popup = PreparePopup(popupT, "NoAds", out Frame _, LoadSprite(ArtRoot + "/" + v2 + "panel.png"), 1480f);

            Img(popup, "Hero", PopupSprite("NoAds", "hero_chef_shield"), new Vector2(0.11f, 0.576f), new Vector2(0.88f, 0.92f));
            Img(popup, "Ribbon", V2(v2, "ribbon"), new Vector2(0.06f, 0.885f), new Vector2(0.93f, 1.06f), false);
            TextMeshProUGUI title = Text(popup, "Title", "No Ads", 100f, Hex("FFFDF5"), Hex("143E9D"), TextAlignmentOptions.Center,
                new Vector2(0.18f, 0.94f), new Vector2(0.82f, 1.04f), true);

            Color red = Hex("8C1719");
            TextMeshProUGUI body = Text(popup, "Body", "Enjoy every puzzle without interruptions", 48f, red, null,
                TextAlignmentOptions.Center, new Vector2(0.08f, 0.497f), new Vector2(0.92f, 0.585f), true);
            body.fontSharedMaterial = BoldMaterial(red);
            body.lineSpacing = -18f;
            Img(popup, "Divider", V2(v2, "divider"), new Vector2(0.19f, 0.463f), new Vector2(0.82f, 0.497f), false);

            string[] perks = { "No pop-up ads", "Play without breaks", "Support the game" };
            float[] rowBottom = { 0.388f, 0.315f, 0.241f };
            for (int i = 0; i < perks.Length; i++)
            {
                RectTransform row = Img(popup, "Perk" + (i + 1), V2(v2, "row_cream"),
                    new Vector2(0.105f, rowBottom[i]), new Vector2(0.9f, rowBottom[i] + 0.063f), false);
                Img(row, "Icon", Shared("icon_check"), new Vector2(0.06f, 0.08f), new Vector2(0.17f, 0.92f));
                Text(row, "Label", perks[i], 42f, red, null, TextAlignmentOptions.Left,
                    new Vector2(0.22f, 0.1f), new Vector2(0.95f, 0.9f), true).fontSharedMaterial = BoldMaterial(red);
            }

            RectTransform pill = Img(popup, "PricePill", V2(v2, "pill_gold"), new Vector2(0.263f, 0.177f), new Vector2(0.748f, 0.223f), false);
            Text(pill, "Price", "One-time purchase", 32f, Hex("7C210D"), null, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.9f), true).fontSharedMaterial = BoldMaterial(Hex("7C210D"));

            RectTransform ctaRect = Img(popup, "ActionButton", V2(v2, "btn_green_big"), new Vector2(0.11f, 0.045f), new Vector2(0.9f, 0.168f), false);
            Image ctaImage = ctaRect.GetComponent<Image>();
            ctaImage.raycastTarget = true;
            Button action = ctaRect.gameObject.AddComponent<Button>();
            action.targetGraphic = ctaImage;
            ctaRect.gameObject.AddComponent<UiPressFeedback>();
            Text(ctaRect, "Label", "$1.99", 100f, White, Hex("0A5B20"), TextAlignmentOptions.Center,
                new Vector2(0.1f, 0.14f), new Vector2(0.9f, 0.88f), true);

            Button close = CloseButton(popup, V2(v2, "btn_close"));
            RectTransform closeRect = (RectTransform)close.transform;
            // Design rect [0.881, 0.943, 1.018, 1.024]: centre sits just inside the top-right corner.
            closeRect.sizeDelta = new Vector2(112f, 112f);
            closeRect.anchoredPosition = new Vector2(-0.05f * popup.rect.width, -0.017f * popup.rect.height);

            // Ribbon sits in front of the chef's hat like the design; title and close stay on top.
            title.transform.SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimple(popupT, title, body, action, close, "The store is not available yet.");
        }

        private static Sprite V2(string folder, string file) => LoadSprite(ArtRoot + "/" + folder + file + ".png");

        private static void BuildVip(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform popup = PreparePopup(popupT, "Vip", out Frame f);
            TextMeshProUGUI title = Title(popup, "VIP Club", Hex("3E1170"), f);
            Button close = CloseButton(popup);
            Hero(popup, "Vip", f, 0.2f);

            TextMeshProUGUI body = Text(popup, "Body", "Unlock royal perks every day", 32f, BodyBrown, null,
                TextAlignmentOptions.Center, new Vector2(0.08f, 0.535f), new Vector2(0.92f, 0.59f), true);
            string[] perks = { "No ads", "Daily coin bonus", "Exclusive puzzles", "VIP badge" };
            for (int i = 0; i < perks.Length; i++)
                PerkRow(popup, "Perk" + (i + 1), Shared("icon_star"), perks[i], 0.525f - i * 0.083f);

            Button action = PillButton(popup, "ActionButton", "btn_gold", "Become VIP", 50f, Hex("7A4300"), new Vector2(0.2f, 0.082f), new Vector2(0.8f, 0.192f));
            WireSimple(popupT, title, body, action, close, "The store is not available yet.");
        }

        private static void BuildPiggy(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform popup = PreparePopup(popupT, "PiggyBank", out Frame f);
            TextMeshProUGUI title = Title(popup, "Piggy Bank", Hex("8A1050"), f);
            Button close = CloseButton(popup);
            Hero(popup, "PiggyBank", f, 0.25f);

            RectTransform countRow = Group(popup, "CoinCount", new Vector2(0.27f, 0.49f), new Vector2(0.73f, 0.565f));
            Img(countRow, "Coin", Shared("icon_coin"), new Vector2(0f, 0f), new Vector2(0.25f, 1f));
            Text(countRow, "Amount", "0", 64f, Hex("B86A00"), null, TextAlignmentOptions.Left, new Vector2(0.28f, 0f), new Vector2(1f, 1f), true);

            RectTransform track = SlicedImage(popup, "ProgressTrack", PopupSprite("PiggyBank", "progress_track"), new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.465f));
            // Fill width is driven by anchorMax.x (0 = empty). No piggy bank savings system exists yet.
            RectTransform fill = SlicedImage(track, "ProgressFill", PopupSprite("PiggyBank", "progress_fill"), new Vector2(0f, 0f), new Vector2(0.25f, 1f));
            fill.offsetMin = new Vector2(8f, 8f);
            fill.offsetMax = new Vector2(0f, -8f);
            AutoSlice(fill.GetComponent<Image>());
            fill.gameObject.SetActive(false);
            Text(track, "ProgressLabel", "Empty", 32f, White, Hex("5A1E0E"), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, true);

            TextMeshProUGUI body = Text(popup, "Body", "Finish puzzles to fill your piggy.\nBreak it open when it is full!", 32f, BodyBrown, null,
                TextAlignmentOptions.Center, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.37f), true);

            Button action = PillButton(popup, "ActionButton", "btn_pink", "Break the Piggy", 46f, Hex("8A1050"), new Vector2(0.17f, 0.075f), new Vector2(0.83f, 0.19f));
            WireSimple(popupT, title, body, action, close, "The piggy bank is coming soon!");
        }

        private static void PerkRow(RectTransform popup, string name, Sprite icon, string text, float top)
        {
            RectTransform row = SlicedImage(popup, name, Shared("card_cream"), new Vector2(0.12f, top - 0.078f), new Vector2(0.88f, top));
            Img(row, "Icon", icon, new Vector2(0.03f, 0.1f), new Vector2(0.15f, 0.9f));
            Text(row, "Label", text, 38f, BodyBrown, null, TextAlignmentOptions.Left, new Vector2(0.19f, 0.05f), new Vector2(0.97f, 0.95f), true);
        }

        private static void WireSimple(Transform popupT, TextMeshProUGUI title, TextMeshProUGUI body, Button action, Button close,
            string unavailableMessage)
        {
            SimplePopupView view = popupT.GetComponent<SimplePopupView>();
            if (view == null) return;
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("bodyLabel").objectReferenceValue = body;
            so.FindProperty("actionLabel").objectReferenceValue = action.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("actionButton").objectReferenceValue = action;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (string.IsNullOrEmpty(unavailableMessage))
            {
                // The CTA is driven by a real feature view (e.g. DailyRewardPopupView).
                AttachMotion(popupT);
                return;
            }
            // No IAP / reward backend exists yet: show an honest inline notice instead of faking success.
            RectTransform popup = (RectTransform)popupT;
            // Toast sits on top of the CTA itself so it never covers other content.
            RectTransform actionRect = (RectTransform)action.transform;
            RectTransform noticeBg = SlicedImage(popup, "UnavailableNotice", Shared("card_cream"),
                actionRect.anchorMin - new Vector2(0.05f, 0.012f), actionRect.anchorMax + new Vector2(0.05f, 0.012f));
            TextMeshProUGUI noticeText = Text(noticeBg, "Text", unavailableMessage, 32f, Hex("B03A1A"), null, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), true);
            CanvasGroup noticeGroup = noticeBg.gameObject.AddComponent<CanvasGroup>();
            noticeGroup.blocksRaycasts = false;
            noticeGroup.interactable = false;
            PopupUnavailableAction gate = action.gameObject.AddComponent<PopupUnavailableAction>();
            SerializedObject gateSo = new SerializedObject(gate);
            gateSo.FindProperty("notice").objectReferenceValue = noticeGroup;
            gateSo.FindProperty("noticeLabel").objectReferenceValue = noticeText;
            gateSo.FindProperty("message").stringValue = unavailableMessage;
            gateSo.ApplyModifiedPropertiesWithoutUndo();
            noticeBg.gameObject.SetActive(false);
            AttachMotion(popupT);
        }

        private static void AttachMotion(Transform popupT)
        {
            if (popupT.GetComponent<CanvasGroup>() == null)
                popupT.gameObject.AddComponent<CanvasGroup>();
            PopupEntranceAnimation motion = popupT.GetComponent<PopupEntranceAnimation>();
            if (motion == null)
                motion = popupT.gameObject.AddComponent<PopupEntranceAnimation>();
            SerializedObject so = new SerializedObject(motion);
            so.FindProperty("card").objectReferenceValue = popupT;
            so.FindProperty("hero").objectReferenceValue = popupT.Find("Hero");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ frame helpers

        private static RectTransform PreparePopup(Transform popupT, string art, out Frame frame,
            Sprite panelOverride = null, float maxHeight = MaxHeight, float aspectOverride = 0f)
        {
            for (int i = popupT.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(popupT.GetChild(i).gameObject);
            foreach (Shadow s in popupT.GetComponents<Shadow>()) Object.DestroyImmediate(s); // includes Outline

            Sprite panel = panelOverride != null ? panelOverride : PopupSprite(art, "panel");
            float aspect = aspectOverride > 0f ? aspectOverride : panel != null ? panel.rect.height / panel.rect.width : 1.2f;
            float width = Mathf.Min(MaxWidth, maxHeight / aspect);
            RectTransform rect = (RectTransform)popupT;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, width * aspect);
            rect.anchoredPosition = new Vector2(0f, 10f);

            // Root image stays as an invisible raycast blocker so taps on the card don't close via the overlay.
            Image rootImage = popupT.GetComponent<Image>();
            rootImage.sprite = null;
            rootImage.type = Image.Type.Simple;
            rootImage.color = new Color(1f, 1f, 1f, 0f);
            rootImage.raycastTarget = true;

            Img(rect, "Panel", panel, Vector2.zero, Vector2.one, false);
            frame = FrameFor(art);
            return rect;
        }

        private static TextMeshProUGUI Title(RectTransform popup, string text, Color outline, Frame f)
        {
            return Text(popup, "Title", text, 72f, White, outline, TextAlignmentOptions.Center,
                new Vector2(0.15f, f.titleBottom), new Vector2(0.85f, f.titleTop), true);
        }

        private static Button CloseButton(RectTransform popup, Sprite sprite = null)
        {
            RectTransform go = Img(popup, "CloseButton", sprite != null ? sprite : Shared("btn_close"), new Vector2(1f, 1f), new Vector2(1f, 1f));
            go.pivot = new Vector2(0.5f, 0.5f);
            go.sizeDelta = new Vector2(128f, 128f);
            go.anchoredPosition = new Vector2(-36f, -36f);
            Image img = go.GetComponent<Image>();
            img.raycastTarget = true;
            Button b = go.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            go.gameObject.AddComponent<UiPressFeedback>();
            return b;
        }

        private static void Hero(RectTransform popup, string art, Frame f, float height, string spriteName = "hero")
        {
            float top = f.bodyTop + 0.03f;
            Img(popup, "Hero", PopupSprite(art, spriteName), new Vector2(0.22f, top - height), new Vector2(0.78f, top));
        }

        private static Button PillButton(RectTransform parent, string name, string sprite, string label, float size, Color outline, Vector2 min, Vector2 max)
        {
            RectTransform go = SlicedImage(parent, name, Shared(sprite), min, max);
            Image img = go.GetComponent<Image>();
            img.raycastTarget = true;
            Button b = go.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            go.gameObject.AddComponent<UiPressFeedback>();
            Text(go, "Label", label, size, White, outline, TextAlignmentOptions.Center, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.9f), true);
            return b;
        }

        private static RectTransform SlicedImage(RectTransform parent, string name, Sprite sprite, Vector2 min, Vector2 max)
        {
            RectTransform r = Img(parent, name, sprite, min, max, false);
            AutoSlice(r.GetComponent<Image>());
            return r;
        }

        // Scales the 9-slice borders so the caps fill (at most) the element's height without overlapping.
        private static void AutoSlice(Image img)
        {
            if (img == null || img.sprite == null || img.sprite.border == Vector4.zero) return;
            img.type = Image.Type.Sliced;
            Vector4 b = img.sprite.border;
            RectTransform r = img.rectTransform;
            float h = Mathf.Max(1f, r.rect.height);
            float w = Mathf.Max(1f, r.rect.width);
            // Draw the caps at the scale the sprite has when its full height fits the element (natural look),
            // but never let left+right caps exceed the element width.
            float natural = img.sprite.rect.height / h;
            float fitWidth = (b.x + b.z) / (w * 0.98f);
            img.pixelsPerUnitMultiplier = Mathf.Max(natural, fitWidth, 0.05f);
        }

        private static RectTransform Group(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            return Img(parent, name, null, min, max, false);
        }

        private static RectTransform Img(RectTransform parent, string name, Sprite sprite, Vector2 min, Vector2 max, bool preserveAspect = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
            if (sprite != null)
            {
                Image img = go.AddComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = preserveAspect;
                img.raycastTarget = false;
            }
            return r;
        }

        private static TextMeshProUGUI Text(RectTransform parent, string name, string content, float size, Color color, Color? outline,
            TextAlignmentOptions align, Vector2 min, Vector2 max, bool bold)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (theme != null && theme.titleFont != null)
                tmp.font = theme.titleFont;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = Mathf.Min(18f, size);
            tmp.alignment = align;
            tmp.color = color;
            bool useExtraBold = bold && extraBold != null;
            if (useExtraBold)
                tmp.font = extraBold;
            tmp.fontStyle = bold && !useExtraBold ? FontStyles.Bold : FontStyles.Normal;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            if (outline.HasValue && theme != null && theme.titleFont != null)
                tmp.fontSharedMaterial = OutlineMaterial(outline.Value, tmp.font);
            return tmp;
        }

        // With Baloo 2 ExtraBold installed, bold text already uses that weight, so its plain material is returned.
        // Fallback (ExtraBold missing): thicken Regular glyphs with face dilate + same-colour outline.
        private static Material BoldMaterial(Color c)
        {
            if (extraBold != null)
                return extraBold.material;
            string key = "Bold_" + ColorUtility.ToHtmlStringRGB(c);
            if (outlineMaterials.TryGetValue(key, out Material cached))
                return cached;
            string path = MaterialFolder + "/Baloo2_" + key + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                EnsureFolder(MaterialFolder);
                mat = new Material(theme.titleFont.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shaderKeywords = new string[0];
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetColor("_OutlineColor", c);
            mat.SetFloat("_OutlineWidth", 0.12f);
            mat.SetFloat("_FaceDilate", 0.22f);
            EditorUtility.SetDirty(mat);
            outlineMaterials[key] = mat;
            return mat;
        }

        private static Material OutlineMaterial(Color c, TMP_FontAsset font)
        {
            bool isExtraBold = extraBold != null && font == extraBold;
            string key = (isExtraBold ? "ExtraBold_Outline_" : "Outline_") + ColorUtility.ToHtmlStringRGB(c);
            if (outlineMaterials.TryGetValue(key, out Material cached))
                return cached;
            string path = MaterialFolder + "/Baloo2_" + key + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                EnsureFolder(MaterialFolder);
                // The material must sample the atlas of the font it is used with.
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shaderKeywords = new string[0];
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetColor("_OutlineColor", c);
            mat.SetFloat("_OutlineWidth", isExtraBold ? 0.22f : 0.25f);
            mat.SetFloat("_FaceDilate", isExtraBold ? 0.08f : 0.2f);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 0.85f));
            mat.SetFloat("_UnderlayOffsetX", 0f);
            // Kept small: a larger offset/dilate samples neighbouring glyphs in the SDF atlas (stray marks above big text).
            mat.SetFloat("_UnderlayOffsetY", -0.3f);
            mat.SetFloat("_UnderlayDilate", 0.12f);
            mat.SetFloat("_UnderlaySoftness", 0.05f);
            EditorUtility.SetDirty(mat);
            outlineMaterials[key] = mat;
            return mat;
        }

        // ------------------------------------------------------------------ assets

        private static Sprite PopupSprite(string popup, string file) => LoadSprite(ArtRoot + "/" + popup + "/" + file + ".png");
        private static Sprite Shared(string file) => LoadSprite(ArtRoot + "/Shared/" + file + ".png");

        private static Sprite LoadSprite(string path)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null)
                Debug.LogWarning("[ThemedPopupsBuilder] Missing sprite " + path);
            return s;
        }

        /// <summary>Imports every PNG under GUI/Popups as a UI sprite and applies 9-slice borders.</summary>
        public static void ConfigureImports()
        {
            // List files from disk: AssetDatabase.FindAssets misses textures in some subfolders (e.g. RB/*).
            var files = new List<string>(System.IO.Directory.GetFiles(ArtRoot, "*.png", System.IO.SearchOption.AllDirectories));
            // Runtime-loaded purple Settings art (SettingsPopupController reads it from Resources).
            // Runtime-loaded purple art (Settings popup, gameplay HUD, quick menu) lives under Resources.
            foreach (string runtimeArt in new[] { "Assets/Resources/UI/SettingsPurple", "Assets/Resources/UI/Settings2Purple", "Assets/Resources/UI/GameplayPurple",
                         "Assets/Resources/UI/QuickMenuPurple" })
                if (System.IO.Directory.Exists(runtimeArt))
                    files.AddRange(System.IO.Directory.GetFiles(runtimeArt, "*.png"));
            foreach (string file in files)
            {
                string path = file.Replace(System.IO.Path.DirectorySeparatorChar, '/');
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool changed = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
                if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; changed = true; }
                // The gameplay board frame is drawn by a sliced SpriteRenderer, which needs a Full Rect mesh.
                if (path.EndsWith("/GameplayPurple/board_frame.png"))
                {
                    var settings = new TextureImporterSettings();
                    ti.ReadTextureSettings(settings);
                    if (settings.spriteMeshType != SpriteMeshType.FullRect)
                    {
                        settings.spriteMeshType = SpriteMeshType.FullRect;
                        ti.SetTextureSettings(settings);
                        changed = true;
                    }
                }
                Vector4 border = path.Contains("/Purple/") || path.Contains("Purple/") ? PurpleBorder(ti, path) : path.Contains("/RB/") ? RbBorder(ti, path) : BorderFor(path);
                if (ti.spriteBorder != border) { ti.spriteBorder = border; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
        }

        // Borders (L, B, R, T) in pixels of the processed sprites.
        private static Vector4 BorderFor(string path)
        {
            if (path.Contains("/Challenge/v2/"))
            {
                switch (System.IO.Path.GetFileNameWithoutExtension(path))
                {
                    case "panel": return new Vector4(120, 120, 120, 120);
                    case "objective_card": return new Vector4(75, 70, 75, 70);
                    case "chip": return new Vector4(62, 56, 62, 56);
                    case "btn_play": return new Vector4(105, 90, 105, 90);
                    default: return Vector4.zero;
                }
            }
            switch (System.IO.Path.GetFileNameWithoutExtension(path))
            {
                case "btn_green":
                case "btn_gold":
                case "btn_blue":
                case "btn_purple":
                case "btn_pink": return new Vector4(95, 80, 95, 80);
                case "card_cream": return new Vector4(60, 55, 60, 55);
                case "icon_row": return new Vector4(64, 60, 64, 60);
                case "price_pill": return new Vector4(85, 62, 85, 62);
                case "progress_track": return new Vector4(78, 58, 78, 58);
                case "progress_fill": return new Vector4(90, 90, 90, 90);
                default: return Vector4.zero;
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                Transform f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }
    }
}
