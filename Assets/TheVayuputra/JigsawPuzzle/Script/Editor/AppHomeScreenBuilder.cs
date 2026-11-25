using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    public static class AppHomeScreenBuilder
    {
        private const string ShellPrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
        private const string CurrencyPrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/CurrencyBar.prefab";
        private const string ThemePath = "Assets/TheVayuputra/JigsawPuzzle/Data/UI/UITheme.asset";
        private const string EconomyFolder = "Assets/TheVayuputra/JigsawPuzzle/Resources";
        private const string EconomyPath = "Assets/TheVayuputra/JigsawPuzzle/Resources/EconomySettings.asset";

        [MenuItem("Tools/Jigsaw/Build Home Screen")]
        public static void Build()
        {
            EnsureEconomySettings();
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            SerializedObject themeSo = new SerializedObject(theme);
            themeSo.FindProperty("titleSize").floatValue = 64f;
            themeSo.FindProperty("headingSize").floatValue = 44f;
            themeSo.FindProperty("bodySize").floatValue = 32f;
            themeSo.FindProperty("buttonSize").floatValue = 36f;
            themeSo.FindProperty("minTouchSize").floatValue = 128f;
            themeSo.FindProperty("bottomNavHeight").floatValue = 280f;
            themeSo.FindProperty("bannerReserveHeight").floatValue = 0f; // no banner ad on app screens
            themeSo.ApplyModifiedPropertiesWithoutUndo();

            Sprite round = AppUiSpriteFactory.RoundRect;
            Sprite circle = AppUiSpriteFactory.Circle;
            RebuildCurrencyBar(theme, round, circle);

            GameObject root = PrefabUtility.LoadPrefabContents(ShellPrefabPath);
            try
            {
                Transform home = FindDeep(root.transform, "HomeScreen");
                if (home == null)
                {
                    Debug.LogError("[AppHomeScreenBuilder] HomeScreen was not found on AppShell.");
                    return;
                }

                RebuildHome(home.gameObject, theme, round, circle);
                RebuildBottomNav(root.transform, theme, round);
                StyleHubScreens(root.transform, theme, round);
                RebuildPopups(root.transform, theme, round, circle);
                FitScreensToNav(root.transform, theme.bottomNavHeight + theme.bannerReserveHeight);
                RegisterScreens(root);
                PrefabUtility.SaveAsPrefabAsset(root, ShellPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            if (!Application.isPlaying)
            {
                AppNavigator[] shells = Object.FindObjectsByType<AppNavigator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < shells.Length; i++)
                {
                    GameObject go = shells[i].gameObject;
                    if (PrefabUtility.IsPartOfPrefabInstance(go))
                        PrefabUtility.RevertPrefabInstance(go, InteractionMode.AutomatedAction);
                    EditorSceneManager.MarkSceneDirty(go.scene);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[AppHomeScreenBuilder] Home layout, banner-safe nav, and popups saved to AppShell.");
        }

        private static void EnsureEconomySettings()
        {
            if (!AssetDatabase.IsValidFolder(EconomyFolder))
                AssetDatabase.CreateFolder("Assets/TheVayuputra/JigsawPuzzle", "Resources");
            if (AssetDatabase.LoadAssetAtPath<EconomySettings>(EconomyPath) != null)
                return;
            EconomySettings settings = ScriptableObject.CreateInstance<EconomySettings>();
            AssetDatabase.CreateAsset(settings, EconomyPath);
        }

        private static void RebuildCurrencyBar(UITheme theme, Sprite round, Sprite circle)
        {
            GameObject go = PrefabUtility.LoadPrefabContents(CurrencyPrefabPath);
            try
            {
                for (int i = go.transform.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(go.transform.GetChild(i).gameObject);

                Outline[] outlines = go.GetComponents<Outline>();
                for (int i = 0; i < outlines.Length; i++)
                    Object.DestroyImmediate(outlines[i]);
                Shadow[] shadows = go.GetComponents<Shadow>();
                for (int i = 0; i < shadows.Length; i++)
                    Object.DestroyImmediate(shadows[i]);

                Sprite barSprite = AppUiSpriteFactory.HomeCurrencyBar;
                if (barSprite == null)
                    barSprite = LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/home_currency_bar.png");

                float barHeight = 140f;
                float barWidth = 480f;
                if (barSprite != null && barSprite.rect.height > 0f)
                    barWidth = barHeight * (barSprite.rect.width / barSprite.rect.height);

                RectTransform rootRect = go.GetComponent<RectTransform>();
                rootRect.sizeDelta = new Vector2(barWidth, barHeight);
                Image bg = go.GetComponent<Image>() ?? go.AddComponent<Image>();
                bg.sprite = barSprite;
                bg.type = Image.Type.Simple;
                bg.preserveAspect = false;
                bg.color = Color.white;
                bg.raycastTarget = false;

                HorizontalLayoutGroup oldLayout = go.GetComponent<HorizontalLayoutGroup>();
                if (oldLayout != null)
                    Object.DestroyImmediate(oldLayout);

                GameObject amount = CreateText(go, "Amount", "100", theme, 54f, TextAlignmentOptions.Center);
                TextMeshProUGUI amountTmp = amount.GetComponent<TextMeshProUGUI>();
                if (UiKit.BoldFont != null)
                    amountTmp.font = UiKit.BoldFont;
                amountTmp.color = new Color32(0x5C, 0x32, 0x16, 255);
                amountTmp.fontStyle = FontStyles.Normal;
                amountTmp.textWrappingMode = TextWrappingModes.NoWrap;
                amountTmp.overflowMode = TextOverflowModes.Overflow;
                RectTransform amountRect = amount.GetComponent<RectTransform>();
                amountRect.anchorMin = new Vector2(0.40f, 0.28f);
                amountRect.anchorMax = new Vector2(0.94f, 0.74f);
                amountRect.offsetMin = Vector2.zero;
                amountRect.offsetMax = Vector2.zero;

                GameObject add = CreateUi("Add", go);
                Image addBg = add.AddComponent<Image>();
                addBg.color = new Color(1f, 1f, 1f, 0f);
                addBg.raycastTarget = true;
                Button addButton = add.AddComponent<Button>();
                addButton.targetGraphic = addBg;
                addButton.transition = Selectable.Transition.None;
                add.AddComponent<UiPressFeedback>();
                Stretch(add.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

                CurrencyBarView view = go.GetComponent<CurrencyBarView>() ?? go.AddComponent<CurrencyBarView>();
                SerializedObject so = new SerializedObject(view);
                so.FindProperty("amountLabel").objectReferenceValue = amount.GetComponent<TextMeshProUGUI>();
                so.FindProperty("addButton").objectReferenceValue = addButton;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(go, CurrencyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(go);
            }
        }

        private static void RebuildHome(GameObject home, UITheme theme, Sprite round, Sprite circle)
        {
            for (int i = home.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(home.transform.GetChild(i).gameObject);

            Image bg = home.GetComponent<Image>() ?? home.AddComponent<Image>();
            Sprite homeBg = AppUiSpriteFactory.HomeBackground;
            if (homeBg != null)
            {
                bg.sprite = homeBg;
                bg.type = Image.Type.Simple;
                bg.preserveAspect = false;
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = AppUiSpriteFactory.Gingham;
                bg.type = Image.Type.Tiled;
                bg.color = Color.white;
                bg.pixelsPerUnitMultiplier = 1.6f;
            }
            bg.raycastTarget = false;

            GameObject content = CreateUi("Content", home);
            Stretch(content.GetComponent<RectTransform>(), 36f, 16f, 36f, 16f);

            GameObject topBar = CreateUi("TopBar", content);
            AnchorTop(topBar.GetComponent<RectTransform>(), 140f);

            GameObject currency = PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(CurrencyPrefabPath),
                topBar.transform) as GameObject;
            currency.name = "CurrencyBar";
            RectTransform currencyRect = currency.GetComponent<RectTransform>();
            currencyRect.anchorMin = new Vector2(0f, 0.5f);
            currencyRect.anchorMax = new Vector2(0f, 0.5f);
            currencyRect.pivot = new Vector2(0f, 0.5f);
            Sprite homeBar = AppUiSpriteFactory.HomeCurrencyBar;
            float homeBarHeight = 140f;
            float homeBarWidth = 480f;
            if (homeBar != null && homeBar.rect.height > 0f)
                homeBarWidth = homeBarHeight * (homeBar.rect.width / homeBar.rect.height);
            currencyRect.sizeDelta = new Vector2(homeBarWidth, homeBarHeight);
            currencyRect.anchoredPosition = new Vector2(0f, 0f);
            CurrencyBarView currencyView = currency.GetComponent<CurrencyBarView>();

            Button settings = CreateArtButton(
                topBar,
                "SettingsButton",
                AppUiSpriteFactory.HomeSettingsButton ?? LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/home_settings_button.png"),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f));
            RectTransform settingsRect = settings.GetComponent<RectTransform>();
            settingsRect.anchorMin = new Vector2(1f, 0.5f);
            settingsRect.anchorMax = new Vector2(1f, 0.5f);
            settingsRect.pivot = new Vector2(1f, 0.5f);
            settingsRect.sizeDelta = new Vector2(118f, 118f);
            settingsRect.anchoredPosition = Vector2.zero;

            GameObject leftCol = CreateUi("LeftIcons", content);
            RectTransform leftRect = leftCol.GetComponent<RectTransform>();
            leftRect.anchorMin = new Vector2(0f, 0.46f);
            leftRect.anchorMax = new Vector2(0.20f, 0.88f);
            leftRect.offsetMin = Vector2.zero;
            leftRect.offsetMax = Vector2.zero;

            Button offers = CreateSideIcon(leftCol, "OffersButton", SideIcon("side_icon_offers.png", AppUiSpriteFactory.SideOffers), 0);
            Button dailyTask = CreateSideIcon(leftCol, "DailyTaskButton", SideIcon("side_icon_dailytask.png", AppUiSpriteFactory.SideDailyTask), 1);
            Button challenge = CreateSideIcon(leftCol, "ChallengeButton", SideIcon("side_icon_challenge.png", AppUiSpriteFactory.SideChallenge), 2);

            GameObject branding = CreateUi("Branding", content);
            RectTransform brandRect = branding.GetComponent<RectTransform>();
            brandRect.anchorMin = new Vector2(0.16f, 0.52f);
            brandRect.anchorMax = new Vector2(0.84f, 0.90f);
            brandRect.offsetMin = Vector2.zero;
            brandRect.offsetMax = Vector2.zero;

            GameObject logo = CreateUi("Logo", branding);
            Image logoImage = logo.AddComponent<Image>();
            Sprite titleSprite = AppUiSpriteFactory.HomeTitle;
            if (titleSprite == null)
                titleSprite = LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/home_title.png");
            logoImage.sprite = titleSprite;
            logoImage.preserveAspect = true;
            logoImage.raycastTarget = false;
            Stretch(logo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            GameObject rightCol = CreateUi("RightIcons", content);
            RectTransform rightRect = rightCol.GetComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0.80f, 0.46f);
            rightRect.anchorMax = new Vector2(1f, 0.88f);
            rightRect.offsetMin = Vector2.zero;
            rightRect.offsetMax = Vector2.zero;

            Button noAds = CreateSideIcon(rightCol, "NoAdsButton", SideIcon("side_icon_noads.png", AppUiSpriteFactory.SideNoAds), 0);
            Button vip = CreateSideIcon(rightCol, "VipButton", SideIcon("side_icon_vip.png", AppUiSpriteFactory.SideVip), 1);
            Button piggy = CreateSideIcon(rightCol, "PiggyBankButton", SideIcon("side_icon_piggy.png", AppUiSpriteFactory.SidePiggy), 2);

            GameObject actions = CreateUi("ActionRow", content);
            RectTransform actionsRect = actions.GetComponent<RectTransform>();
            actionsRect.anchorMin = new Vector2(0f, 0f);
            actionsRect.anchorMax = new Vector2(1f, 0f);
            actionsRect.pivot = new Vector2(0.5f, 0f);
            actionsRect.sizeDelta = new Vector2(0f, 340f);
            actionsRect.anchoredPosition = new Vector2(0f, 24f);

            Button slide = CreateArtButton(
                actions,
                "JigsawSlideButton",
                AppUiSpriteFactory.HomePlayButton ?? LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/home_btn_play.png"),
                new Vector2(0f, 0f),
                new Vector2(0.492f, 1f));
            Button category = CreateArtButton(
                actions,
                "SelectCategoryButton",
                AppUiSpriteFactory.HomeCategoriesButton ?? LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/home_btn_categories.png"),
                new Vector2(0.508f, 0f),
                new Vector2(1f, 1f));

            HomeScreenController controller = home.GetComponent<HomeScreenController>() ?? home.AddComponent<HomeScreenController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("jigsawSlideButton").objectReferenceValue = slide;
            so.FindProperty("selectCategoryButton").objectReferenceValue = category;
            so.FindProperty("settingsButton").objectReferenceValue = settings;
            so.FindProperty("offersButton").objectReferenceValue = offers;
            so.FindProperty("noAdsButton").objectReferenceValue = noAds;
            so.FindProperty("vipButton").objectReferenceValue = vip;
            so.FindProperty("dailyTaskButton").objectReferenceValue = dailyTask;
            so.FindProperty("challengeButton").objectReferenceValue = challenge;
            so.FindProperty("piggyBankButton").objectReferenceValue = piggy;
            so.FindProperty("currencyBar").objectReferenceValue = currencyView;
            so.FindProperty("brandingRoot").objectReferenceValue = branding.GetComponent<RectTransform>();
            so.FindProperty("actionRow").objectReferenceValue = actions.GetComponent<RectTransform>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RebuildBottomNav(Transform root, UITheme theme, Sprite round)
        {
            Transform bar = FindDeep(root, "BottomNav");
            if (bar == null)
                return;

            RectTransform barRect = bar.GetComponent<RectTransform>();
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.sizeDelta = new Vector2(0f, theme.bottomNavHeight);
            barRect.anchoredPosition = new Vector2(0f, theme.bannerReserveHeight);
            Image barImage = bar.GetComponent<Image>() ?? bar.gameObject.AddComponent<Image>();
            Sprite panel = AppUiSpriteFactory.BottomNavPanel;
            if (panel == null)
                panel = LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/bottom_nav_panel.png");
            Outline[] outlines = bar.gameObject.GetComponents<Outline>();
            for (int i = 0; i < outlines.Length; i++)
                Object.DestroyImmediate(outlines[i]);
            if (panel != null)
            {
                barImage.sprite = panel;
                barImage.type = Image.Type.Simple;
                barImage.preserveAspect = true;
                barImage.color = Color.white;
                barImage.raycastTarget = false;
            }
            else
            {
                ApplySliced(barImage, round, theme.navBar);
                AddOutline(bar.gameObject, theme.darkBrown, 5f);
            }

            HorizontalLayoutGroup layout = bar.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
            {
                layout.padding = new RectOffset(8, 8, 0, 4);
                layout.spacing = -6f;
                layout.childAlignment = TextAnchor.LowerCenter;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
            }

            StyleNavTab(bar, "ShopTab", "Shop", NavIconOrFallback(AppUiSpriteFactory.NavIconShop, "nav_icon_shop.png"), theme, round, false);
            StyleNavTab(bar, "RankTab", "Rank", NavIconOrFallback(AppUiSpriteFactory.NavIconRank, "nav_icon_rank.png"), theme, round, false);
            StyleNavTab(bar, "HomeTab", "Home", NavIconOrFallback(AppUiSpriteFactory.NavIconHome, "nav_icon_home.png"), theme, round, true);
            StyleNavTab(bar, "TeamTab", "Team", NavIconOrFallback(AppUiSpriteFactory.NavIconTeam, "nav_icon_team.png"), theme, round, false);
            StyleNavTab(bar, "EventsTab", "Events", NavIconOrFallback(AppUiSpriteFactory.NavIconEvents, "nav_icon_events.png"), theme, round, false);
        }

        private static void StyleNavTab(Transform bar, string tabName, string label, Sprite icon, UITheme theme, Sprite round, bool selected)
        {
            Transform tab = bar.Find(tabName);
            if (tab == null)
                return;

            Image selectedBg = tab.GetComponent<Image>();
            selectedBg.sprite = null;
            selectedBg.color = Color.clear;
            selectedBg.enabled = true;
            selectedBg.raycastTarget = true;
            Outline[] outlines = tab.gameObject.GetComponents<Outline>();
            for (int i = 0; i < outlines.Length; i++)
                Object.DestroyImmediate(outlines[i]);

            LayoutElement le = tab.GetComponent<LayoutElement>() ?? tab.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = selected ? 1.38f : 1f;
            le.flexibleHeight = 1f;
            le.minHeight = selected ? 268f : 248f;
            le.preferredHeight = selected ? 268f : 248f;

            Transform iconT = tab.Find("Icon");
            GameObject iconGo = iconT != null ? iconT.gameObject : CreateUi("Icon", tab.gameObject);
            Image iconImage = iconGo.GetComponent<Image>() ?? iconGo.AddComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.color = Color.white;
            iconImage.raycastTarget = false;
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(selected ? -0.12f : -0.06f, selected ? 0.02f : 0.08f);
            iconRect.anchorMax = new Vector2(selected ? 1.12f : 1.06f, selected ? 1.22f : 1.12f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            iconRect.localScale = Vector3.one;
            iconGo.transform.SetAsFirstSibling();

            Transform plateT = tab.Find("LabelPlate");
            GameObject plateGo = plateT != null ? plateT.gameObject : CreatePanel(tab.gameObject, "LabelPlate", theme.darkBrown);
            Image plateImage = plateGo.GetComponent<Image>();
            ApplySliced(plateImage, round, new Color32(0x6B, 0x3A, 0x1E, 255));
            RectTransform plateRect = plateGo.GetComponent<RectTransform>();
            plateRect.anchorMin = new Vector2(selected ? 0.10f : 0.12f, 0.02f);
            plateRect.anchorMax = new Vector2(selected ? 0.90f : 0.88f, 0.22f);
            plateRect.offsetMin = Vector2.zero;
            plateRect.offsetMax = Vector2.zero;
            plateGo.transform.SetAsLastSibling();

            Transform labelT = tab.Find("Label");
            if (labelT == null)
                labelT = plateGo.transform.Find("Label");
            TextMeshProUGUI tmp = labelT != null ? labelT.GetComponent<TextMeshProUGUI>() : null;
            if (tmp != null)
            {
                tmp.text = label;
                tmp.fontSize = selected ? 26f : 22f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
                tmp.gameObject.SetActive(true);
                tmp.transform.SetParent(plateGo.transform, false);
                RectTransform labelRect = tmp.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(4f, 2f);
                labelRect.offsetMax = new Vector2(-4f, -2f);
            }

            BottomNavItem item = tab.GetComponent<BottomNavItem>();
            if (item == null)
                return;
            SerializedObject so = new SerializedObject(item);
            so.FindProperty("icon").objectReferenceValue = iconImage;
            so.FindProperty("label").objectReferenceValue = tmp;
            so.FindProperty("selectedBackground").objectReferenceValue = null;
            so.FindProperty("selectedScale").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RegisterScreens(GameObject root)
        {
            AppNavigator navigator = root.GetComponent<AppNavigator>();
            AppScreenBase[] all = root.GetComponentsInChildren<AppScreenBase>(true);
            SerializedObject navSo = new SerializedObject(navigator);
            SerializedProperty screensProp = navSo.FindProperty("screens");
            screensProp.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++)
                screensProp.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            navSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FitScreensToNav(Transform root, float navHeight)
        {
            Transform screens = FindDeep(root, "Screens");
            if (screens == null)
                return;
            RectTransform rect = screens.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(0f, navHeight);
            rect.offsetMax = Vector2.zero;
        }

        private static Sprite SideIcon(string fileName, Sprite sprite)
        {
            if (sprite != null)
                return sprite;
            return LoadSprite(AppUiSpriteFactory.Folder + "/" + fileName);
        }

        private static Button CreateSideIcon(GameObject parent, string name, Sprite art, int slot)
        {
            float top = 1f - slot / 3f;
            float bottom = 1f - (slot + 1) / 3f;
            return CreateArtButton(parent, name, art, new Vector2(0f, bottom), new Vector2(1f, top));
        }

        private static Button CreateArtButton(GameObject parent, string name, Sprite art, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            image.sprite = art;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            image.raycastTarget = true;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            go.AddComponent<UiPressFeedback>();
            return button;
        }

        private static Button CreateModeCard(
            GameObject parent,
            string name,
            string label,
            Color color,
            UITheme theme,
            Sprite round,
            Sprite art,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject card = CreatePanel(parent, name, color);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            ApplySliced(card.GetComponent<Image>(), round, color);
            AddOutline(card, new Color32(0x5C, 0x32, 0x16, 220), 7f);
            AddShadow(card, new Color(0f, 0f, 0f, 0.32f), new Vector2(0f, -10f));
            Button button = card.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            card.AddComponent<UiPressFeedback>();

            GameObject artGo = CreateUi("Art", card);
            Image artBg = artGo.AddComponent<Image>();
            ApplySliced(artBg, round, new Color(1f, 1f, 1f, 0.94f));
            artGo.AddComponent<RectMask2D>();
            RectTransform artRect = artGo.GetComponent<RectTransform>();
            artRect.anchorMin = new Vector2(0.08f, 0.34f);
            artRect.anchorMax = new Vector2(0.92f, 0.93f);
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;

            if (art != null)
            {
                GameObject pic = CreateUi("Picture", artGo);
                Image picImage = pic.AddComponent<Image>();
                picImage.sprite = art;
                picImage.preserveAspect = false;
                picImage.raycastTarget = false;
                Stretch(pic.GetComponent<RectTransform>(), 4f, 4f, 4f, 4f);
            }

            GameObject text = CreateText(card, "Label", label, theme, 34f, TextAlignmentOptions.Center);
            text.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            text.GetComponent<TextMeshProUGUI>().color = Color.white;
            RectTransform textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.05f, 0.06f);
            textRect.anchorMax = new Vector2(0.95f, 0.32f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return button;
        }

        private static Button CreatePromoCard(
            GameObject parent,
            string name,
            string label,
            Sprite icon,
            Color color,
            UITheme theme,
            Vector2 anchorMin,
            Vector2 anchorMax,
            bool tall,
            Sprite round)
        {
            GameObject go = CreatePanel(parent, name, color);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            ApplySliced(go.GetComponent<Image>(), round, color);
            AddOutline(go, theme.darkBrown, 5f);
            AddShadow(go, new Color(0f, 0f, 0f, 0.22f), new Vector2(0f, -6f));
            Button button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            go.AddComponent<UiPressFeedback>();

            GameObject iconGo = CreateUi("Icon", go);
            Image iconImage = iconGo.AddComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.18f, tall ? 0.36f : 0.18f);
            iconRect.anchorMax = new Vector2(0.82f, tall ? 0.90f : 0.88f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;

            GameObject text = CreateText(go, "Label", label, theme, tall ? 32f : 28f, TextAlignmentOptions.Center);
            text.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            text.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            RectTransform textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.04f, 0.04f);
            textRect.anchorMax = new Vector2(0.96f, tall ? 0.32f : 0.42f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return button;
        }

        private static Button CreateCircleIconButton(GameObject parent, string name, Sprite glyph, Color glyphColor, Color plate, Sprite circle, float size)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            ApplySliced(image, circle, plate);
            AddOutline(go, new Color32(0x3A, 0x1E, 0x12, 255), 5f);
            AddShadow(go, new Color(0f, 0f, 0f, 0.25f), new Vector2(0f, -5f));
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            go.AddComponent<UiPressFeedback>();
            if (glyph != null)
            {
                GameObject icon = CreateUi("Icon", go);
                Image iconImage = icon.AddComponent<Image>();
                iconImage.sprite = glyph;
                iconImage.color = glyphColor;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                Stretch(icon.GetComponent<RectTransform>(), 22f, 22f, 22f, 22f);
            }
            return button;
        }

        private static void ApplySliced(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.pixelsPerUnitMultiplier = 1f;
        }

        private static GameObject CreatePanel(GameObject parent, string name, Color color)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return go;
        }

        private static void AddOutline(GameObject go, Color color, float distance)
        {
            Outline[] existing = go.GetComponents<Outline>();
            for (int i = 0; i < existing.Length; i++)
                Object.DestroyImmediate(existing[i]);
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
        }

        private static void AddShadow(GameObject go, Color color, Vector2 distance)
        {
            Shadow[] existing = go.GetComponents<Shadow>();
            for (int i = existing.Length - 1; i >= 0; i--)
            {
                if (existing[i].GetType() == typeof(Shadow))
                    Object.DestroyImmediate(existing[i]);
            }
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
        }

        private static GameObject CreateText(GameObject parent, string name, string content, UITheme theme, float size, TextAlignmentOptions align)
        {
            GameObject go = CreateUi(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            if (theme != null && theme.titleFont != null)
                tmp.font = theme.titleFont;
            return go;
        }

        private static GameObject CreateUi(string name, GameObject parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void AnchorTop(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        private static Sprite NavIconOrFallback(Sprite sprite, string fileName)
        {
            if (sprite != null)
                return sprite;
            return LoadSprite(AppUiSpriteFactory.Folder + "/" + fileName);
        }

        private static Sprite LoadSprite(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets == null)
                return null;
            Sprite best = null;
            long bestSize = 0;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite sprite)
                {
                    long size = (long)sprite.rect.width * (long)sprite.rect.height;
                    if (size > bestSize)
                    {
                        best = sprite;
                        bestSize = size;
                    }
                }
            }
            return best != null ? best : AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void StyleHubScreens(Transform root, UITheme theme, Sprite round)
        {
            string[] names = { "ShopScreen", "RankScreen", "TeamScreen", "EventsScreen" };
            for (int i = 0; i < names.Length; i++)
            {
                Transform screen = FindDeep(root, names[i]);
                if (screen == null)
                    continue;
                Image bg = screen.GetComponent<Image>();
                if (bg != null)
                    bg.color = theme.backgroundWarm;

                Transform titleT = screen.Find("Title");
                if (titleT != null)
                {
                    TextMeshProUGUI title = titleT.GetComponent<TextMeshProUGUI>();
                    if (title != null)
                        title.color = theme.darkBrown;
                }

                Transform noteT = screen.Find("Note");
                if (noteT != null)
                {
                    TextMeshProUGUI note = noteT.GetComponent<TextMeshProUGUI>();
                    if (note != null)
                    {
                        note.color = theme.darkBrown;
                        note.text = "Coming soon. This tab is a placeholder until Shop, Rank, Team, and Events are built.";
                    }
                }

                Transform card = screen.Find("Card");
                if (card == null)
                {
                    GameObject cardGo = CreatePanel(screen.gameObject, "Card", theme.cream);
                    ApplySliced(cardGo.GetComponent<Image>(), round, theme.cream);
                    AddOutline(cardGo, theme.darkBrown, 5f);
                    RectTransform cardRect = cardGo.GetComponent<RectTransform>();
                    cardRect.anchorMin = new Vector2(0.08f, 0.34f);
                    cardRect.anchorMax = new Vector2(0.92f, 0.62f);
                    cardRect.offsetMin = Vector2.zero;
                    cardRect.offsetMax = Vector2.zero;
                    if (noteT != null)
                        noteT.SetParent(cardGo.transform, true);
                }
            }
        }

        private static void RebuildPopups(Transform root, UITheme theme, Sprite round, Sprite circle)
        {
            Transform overlayT = FindDeep(root, "PopupOverlay");
            if (overlayT == null)
                return;

            Image overlayImage = overlayT.GetComponent<Image>() ?? overlayT.gameObject.AddComponent<Image>();
            overlayImage.color = theme.overlay;
            overlayImage.raycastTarget = true;
            CanvasGroup overlayGroup = overlayT.GetComponent<CanvasGroup>() ?? overlayT.gameObject.AddComponent<CanvasGroup>();
            Button overlayButton = overlayT.GetComponent<Button>() ?? overlayT.gameObject.AddComponent<Button>();
            overlayButton.transition = Selectable.Transition.None;
            overlayButton.targetGraphic = overlayImage;

            string[] oldNames =
            {
                "OffersPopup", "NoAdsPopup", "VipPopup", "SettingsPopup", "CoinPacksPopup",
                "DailyTaskPopup", "ChallengePopup", "PiggyBankPopup"
            };
            for (int i = 0; i < oldNames.Length; i++)
            {
                Transform old = overlayT.Find(oldNames[i]);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }

            GameObject offers = CreateOffersPopup(overlayT.gameObject, theme, round);
            GameObject noAds = CreateSimplePopup(
                overlayT.gameObject, "NoAdsPopup", "No Ads",
                "Play without interstitial ads. The purchase hook-up comes in the Ads / IAP phase.",
                "Got it", theme, round);
            GameObject vip = CreateSimplePopup(
                overlayT.gameObject, "VipPopup", "VIP",
                "VIP extras and exclusive rewards will live here. This is the UI popup for now.",
                "Got it", theme, round);
            GameObject packs = CreateSimplePopup(
                overlayT.gameObject, "CoinPacksPopup", "Coin Packs",
                "Starter coin packs will appear here. Currency stays at 100 until IAP is wired.",
                "Close", theme, round);
            GameObject daily = CreateSimplePopup(
                overlayT.gameObject, "DailyTaskPopup", "Daily Task",
                "Daily tasks will appear here. This is the UI popup for now.",
                "Got it", theme, round);
            GameObject challengePopup = CreateSimplePopup(
                overlayT.gameObject, "ChallengePopup", "Challenge",
                "Challenges will appear here in a later update.",
                "Got it", theme, round);
            GameObject piggyPopup = CreateSimplePopup(
                overlayT.gameObject, "PiggyBankPopup", "Piggy Bank",
                "Save coins in the piggy bank. The economy hook-up comes later.",
                "Got it", theme, round);
            GameObject settings = CreateSettingsPopup(overlayT.gameObject, theme, round, circle);
            ThemedPopupsBuilder.Apply(overlayT);

            AppPopupHost host = root.GetComponent<AppPopupHost>() ?? root.GetComponentInChildren<AppPopupHost>(true);
            if (host == null)
                return;
            SerializedObject so = new SerializedObject(host);
            so.FindProperty("overlay").objectReferenceValue = overlayGroup;
            SerializedProperty list = so.FindProperty("popups");
            list.arraySize = 8;
            SetPopupEntry(list, 0, AppPopupId.Offers, offers);
            SetPopupEntry(list, 1, AppPopupId.NoAds, noAds);
            SetPopupEntry(list, 2, AppPopupId.Vip, vip);
            SetPopupEntry(list, 3, AppPopupId.Settings, settings);
            SetPopupEntry(list, 4, AppPopupId.CoinPacks, packs);
            SetPopupEntry(list, 5, AppPopupId.DailyReward, daily);
            SetPopupEntry(list, 6, AppPopupId.Challenge, challengePopup);
            SetPopupEntry(list, 7, AppPopupId.PiggyBank, piggyPopup);
            so.ApplyModifiedPropertiesWithoutUndo();
            Transform spin = overlayT.Find("LuckySpinPopup");
            if (spin != null)
                ThemedPopupsBuilder.RegisterPopup(host, AppPopupId.LuckySpin, spin.gameObject);
        }

        private static void SetPopupEntry(SerializedProperty list, int index, AppPopupId id, GameObject root)
        {
            SerializedProperty entry = list.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("id").enumValueIndex = (int)id;
            entry.FindPropertyRelative("root").objectReferenceValue = root;
        }

        private static GameObject CreateOffersPopup(GameObject parent, UITheme theme, Sprite round)
        {
            GameObject popup = CreatePopupFrame(parent, "OffersPopup", theme, round);
            GameObject title = CreateText(popup, "Title", "Offers", theme, 52f, TextAlignmentOptions.Center);
            title.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            title.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.08f, 0.82f);
            titleRect.anchorMax = new Vector2(0.92f, 0.96f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            GameObject body = CreateText(popup, "Body", "Choose a deal. Sub-popups open on top of this card.", theme, 30f, TextAlignmentOptions.Center);
            body.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            RectTransform bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0.08f, 0.68f);
            bodyRect.anchorMax = new Vector2(0.92f, 0.82f);
            bodyRect.offsetMin = Vector2.zero;
            bodyRect.offsetMax = Vector2.zero;

            Button close = CreatePopupClose(popup, theme, round);
            Button coins = CreatePopupAction(popup, "CoinPacksButton", "Coin Packs", theme.yellowGold, theme, round, new Vector2(0.1f, 0.46f), new Vector2(0.9f, 0.62f));
            Button noAds = CreatePopupAction(popup, "NoAdsButton", "No Ads", theme.blue, theme, round, new Vector2(0.1f, 0.28f), new Vector2(0.9f, 0.44f));
            Button vip = CreatePopupAction(popup, "VipButton", "VIP", theme.primaryPink, theme, round, new Vector2(0.1f, 0.10f), new Vector2(0.9f, 0.26f));

            OffersPopupView view = popup.AddComponent<OffersPopupView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("coinPacksButton").objectReferenceValue = coins;
            so.FindProperty("noAdsButton").objectReferenceValue = noAds;
            so.FindProperty("vipButton").objectReferenceValue = vip;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.SetActive(false);
            return popup;
        }

        private static GameObject CreateSimplePopup(
            GameObject parent,
            string name,
            string titleText,
            string bodyText,
            string actionText,
            UITheme theme,
            Sprite round)
        {
            GameObject popup = CreatePopupFrame(parent, name, theme, round);
            GameObject title = CreateText(popup, "Title", titleText, theme, 52f, TextAlignmentOptions.Center);
            title.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            title.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.08f, 0.72f);
            titleRect.anchorMax = new Vector2(0.92f, 0.92f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            GameObject body = CreateText(popup, "Body", bodyText, theme, 32f, TextAlignmentOptions.Center);
            body.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            RectTransform bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0.08f, 0.32f);
            bodyRect.anchorMax = new Vector2(0.92f, 0.70f);
            bodyRect.offsetMin = Vector2.zero;
            bodyRect.offsetMax = Vector2.zero;

            Button close = CreatePopupClose(popup, theme, round);
            Button action = CreatePopupAction(popup, "ActionButton", actionText, theme.secondaryGreen, theme, round, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.26f));
            SimplePopupView view = popup.AddComponent<SimplePopupView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("titleLabel").objectReferenceValue = title.GetComponent<TextMeshProUGUI>();
            so.FindProperty("bodyLabel").objectReferenceValue = body.GetComponent<TextMeshProUGUI>();
            so.FindProperty("actionLabel").objectReferenceValue = action.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("actionButton").objectReferenceValue = action;
            so.ApplyModifiedPropertiesWithoutUndo();
            view.BindAction(actionText, view.Close);
            popup.SetActive(false);
            return popup;
        }

        private static GameObject CreateSettingsPopup(GameObject parent, UITheme theme, Sprite round, Sprite circle)
        {
            GameObject popup = CreatePopupFrame(parent, "SettingsPopup", theme, round);
            GameObject title = CreateText(popup, "Title", "Settings", theme, 52f, TextAlignmentOptions.Center);
            title.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            title.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.08f, 0.80f);
            titleRect.anchorMax = new Vector2(0.92f, 0.95f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            Button close = CreatePopupClose(popup, theme, round);
            Toggle music = CreateSettingsToggle(popup, "MusicToggle", "Music", theme, round, new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.74f));
            Toggle sfx = CreateSettingsToggle(popup, "SfxToggle", "Sound", theme, round, new Vector2(0.08f, 0.40f), new Vector2(0.92f, 0.56f));
            Toggle vibe = CreateSettingsToggle(popup, "VibrationToggle", "Vibration", theme, round, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.38f));

            SettingsPopupView view = popup.AddComponent<SettingsPopupView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("musicToggle").objectReferenceValue = music;
            so.FindProperty("sfxToggle").objectReferenceValue = sfx;
            so.FindProperty("vibrationToggle").objectReferenceValue = vibe;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.ApplyModifiedPropertiesWithoutUndo();
            popup.SetActive(false);
            return popup;
        }

        private static GameObject CreatePopupFrame(GameObject parent, string name, UITheme theme, Sprite round)
        {
            GameObject popup = CreatePanel(parent, name, theme.cream);
            ApplySliced(popup.GetComponent<Image>(), round, theme.cream);
            AddOutline(popup, theme.darkBrown, 7f);
            AddShadow(popup, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -12f));
            RectTransform rect = popup.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(860f, 920f);
            rect.anchoredPosition = Vector2.zero;
            return popup;
        }

        private static Button CreatePopupClose(GameObject popup, UITheme theme, Sprite round)
        {
            GameObject go = CreateUi("CloseButton", popup);
            Image image = go.AddComponent<Image>();
            ApplySliced(image, round, theme.headerRed);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            go.AddComponent<UiPressFeedback>();
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(88f, 88f);
            rect.anchoredPosition = new Vector2(-18f, -18f);
            GameObject label = CreateText(go, "Label", "X", theme, 36f, TextAlignmentOptions.Center);
            label.GetComponent<TextMeshProUGUI>().color = Color.white;
            label.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            Stretch(label.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            return button;
        }

        private static Button CreatePopupAction(
            GameObject parent,
            string name,
            string label,
            Color color,
            UITheme theme,
            Sprite round,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject go = CreatePanel(parent, name, color);
            ApplySliced(go.GetComponent<Image>(), round, color);
            AddOutline(go, theme.darkBrown, 4f);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            go.AddComponent<UiPressFeedback>();
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            GameObject text = CreateText(go, "Label", label, theme, 34f, TextAlignmentOptions.Center);
            text.GetComponent<TextMeshProUGUI>().color = Color.white;
            text.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            Stretch(text.GetComponent<RectTransform>(), 8f, 8f, 8f, 8f);
            return button;
        }

        private static Toggle CreateSettingsToggle(
            GameObject parent,
            string name,
            string label,
            UITheme theme,
            Sprite round,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject row = CreatePanel(parent, name, Color.white);
            ApplySliced(row.GetComponent<Image>(), round, new Color(1f, 1f, 1f, 0.95f));
            AddOutline(row, theme.darkBrown, 4f);
            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = anchorMin;
            rowRect.anchorMax = anchorMax;
            rowRect.offsetMin = Vector2.zero;
            rowRect.offsetMax = Vector2.zero;

            GameObject text = CreateText(row, "Label", label, theme, 36f, TextAlignmentOptions.Left);
            text.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            text.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            RectTransform textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.06f, 0.1f);
            textRect.anchorMax = new Vector2(0.62f, 0.9f);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            GameObject box = CreateUi("Check", row);
            Image boxImage = box.AddComponent<Image>();
            ApplySliced(boxImage, round, theme.cream);
            RectTransform boxRect = box.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(1f, 0.5f);
            boxRect.anchorMax = new Vector2(1f, 0.5f);
            boxRect.pivot = new Vector2(1f, 0.5f);
            boxRect.sizeDelta = new Vector2(72f, 72f);
            boxRect.anchoredPosition = new Vector2(-28f, 0f);

            GameObject mark = CreateUi("Mark", box);
            Image markImage = mark.AddComponent<Image>();
            ApplySliced(markImage, round, theme.secondaryGreen);
            Stretch(mark.GetComponent<RectTransform>(), 10f, 10f, 10f, 10f);

            Toggle toggle = row.AddComponent<Toggle>();
            toggle.targetGraphic = boxImage;
            toggle.graphic = markImage;
            toggle.isOn = true;
            return toggle;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
