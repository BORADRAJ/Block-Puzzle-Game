using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    public static class AppUiFoundationBuilder
    {
        private const string Root = "Assets/TheVayuputra/JigsawPuzzle";
        private const string PrefabFolder = Root + "/Prefab/AppUI";
        private const string DataFolder = Root + "/Data/UI";
        private const string FontPath = Root + "/Fonts/ComicRelief-Regular SDF.asset";
        private const string ThemePath = DataFolder + "/UITheme.asset";
        private const string ShellPrefabPath = PrefabFolder + "/AppShell.prefab";

        [MenuItem("Tools/Jigsaw/Build UI Foundation")]
        public static void Build()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(DataFolder);

            UITheme theme = CreateOrLoadTheme();
            CreateButtonPrefab("GreenButton", UiButtonColor.Green, theme);
            CreateButtonPrefab("BlueButton", UiButtonColor.Blue, theme);
            CreateButtonPrefab("RedButton", UiButtonColor.Red, theme);
            CreateButtonPrefab("YellowButton", UiButtonColor.Yellow, theme);
            CreateCardPrefab(theme);
            CreateHeaderPrefab(theme);
            CreateListItemPrefab(theme);
            CreateCurrencyBarPrefab(theme);
            CreateTabButtonPrefab(theme);
            CreateBottomNavItemPrefab(theme);
            GameObject shellPrefab = CreateAppShellPrefab(theme);
            PlaceShellInOpenScene(shellPrefab, theme);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AppUiFoundationBuilder] UI foundation prefabs and AppShell created. AppShell starts inactive so existing gameplay UI stays in control.");
        }

        private static UITheme CreateOrLoadTheme()
        {
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UITheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            theme.titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static void PlaceShellInOpenScene(GameObject shellPrefab, UITheme theme)
        {
            var existing = GameObject.Find("AppShell");
            if (existing != null)
            {
                Debug.Log("[AppUiFoundationBuilder] AppShell already exists in the open scene.");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefab);
            instance.name = "AppShell";
            instance.SetActive(false);
            AppNavigator navigator = instance.GetComponent<AppNavigator>();
            if (navigator != null)
            {
                SerializedObject so = new SerializedObject(navigator);
                so.FindProperty("theme").objectReferenceValue = theme;
                so.FindProperty("activateOnStart").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(instance.scene);
        }

        private static GameObject CreateAppShellPrefab(UITheme theme)
        {
            GameObject root = new GameObject("AppShell", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(AppNavigator), typeof(AppPopupHost));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = theme.referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject safe = CreateUiObject("SafeArea", root);
            Stretch(safe.GetComponent<RectTransform>());
            safe.AddComponent<SafeAreaFitter>();

            GameObject screensRoot = CreateUiObject("Screens", safe);
            Stretch(screensRoot.GetComponent<RectTransform>(), 0f, theme.bottomNavHeight, 0f, 0f);

            AppScreenId[] hubScreens =
            {
                AppScreenId.Home, AppScreenId.Shop, AppScreenId.Rank, AppScreenId.Team, AppScreenId.Events
            };

            var screenList = new System.Collections.Generic.List<AppScreenBase>();
            for (int i = 0; i < hubScreens.Length; i++)
            {
                AppScreenBase screen = CreatePlaceholderScreen(screensRoot, hubScreens[i], theme, i == 0);
                screenList.Add(screen);
            }

            GameObject bottomNavGo = CreateBottomNav(safe, theme);
            BottomNavController bottomNav = bottomNavGo.GetComponent<BottomNavController>();

            GameObject overlay = CreateUiObject("PopupOverlay", safe);
            Stretch(overlay.GetComponent<RectTransform>());
            Image overlayImage = overlay.AddComponent<Image>();
            overlayImage.color = theme.overlay;
            CanvasGroup overlayGroup = overlay.AddComponent<CanvasGroup>();
            overlayGroup.alpha = 0f;
            overlayGroup.interactable = false;
            overlayGroup.blocksRaycasts = false;

            AppNavigator navigator = root.GetComponent<AppNavigator>();
            SerializedObject navSo = new SerializedObject(navigator);
            navSo.FindProperty("theme").objectReferenceValue = theme;
            navSo.FindProperty("startScreen").enumValueIndex = (int)AppScreenId.Home;
            navSo.FindProperty("activateOnStart").boolValue = false;
            navSo.FindProperty("bottomNav").objectReferenceValue = bottomNav;
            navSo.FindProperty("popupHost").objectReferenceValue = root.GetComponent<AppPopupHost>();
            SerializedProperty screensProp = navSo.FindProperty("screens");
            screensProp.arraySize = screenList.Count;
            for (int i = 0; i < screenList.Count; i++)
                screensProp.GetArrayElementAtIndex(i).objectReferenceValue = screenList[i];
            navSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject popupSo = new SerializedObject(root.GetComponent<AppPopupHost>());
            popupSo.FindProperty("overlay").objectReferenceValue = overlayGroup;
            popupSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ShellPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static AppScreenBase CreatePlaceholderScreen(GameObject parent, AppScreenId id, UITheme theme, bool isHome)
        {
            GameObject go = CreateUiObject(id + "Screen", parent);
            Stretch(go.GetComponent<RectTransform>());
            CanvasGroup group = go.AddComponent<CanvasGroup>();
            Image bg = go.AddComponent<Image>();
            bg.color = isHome ? new Color32(0xF2, 0x7A, 0x8A, 255) : theme.headerRed;

            AppScreenBase screen = go.AddComponent<AppScreenBase>();
            SerializedObject so = new SerializedObject(screen);
            so.FindProperty("screenId").enumValueIndex = (int)id;
            so.FindProperty("usesBottomNav").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject title = CreateText(go, "Title", id.ToString(), theme, theme.titleSize, TextAlignmentOptions.Center);
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.1f, 0.55f);
            titleRect.anchorMax = new Vector2(0.9f, 0.7f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            GameObject note = CreateText(go, "Note", "Foundation placeholder. Existing gameplay UI is still active.", theme, theme.bodySize, TextAlignmentOptions.Center);
            RectTransform noteRect = note.GetComponent<RectTransform>();
            noteRect.anchorMin = new Vector2(0.1f, 0.4f);
            noteRect.anchorMax = new Vector2(0.9f, 0.55f);
            noteRect.offsetMin = Vector2.zero;
            noteRect.offsetMax = Vector2.zero;

            go.SetActive(false);
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return screen;
        }

        private static GameObject CreateBottomNav(GameObject parent, UITheme theme)
        {
            GameObject bar = CreateUiObject("BottomNav", parent);
            RectTransform barRect = bar.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.sizeDelta = new Vector2(0f, theme.bottomNavHeight);
            barRect.anchoredPosition = Vector2.zero;
            Image barImage = bar.AddComponent<Image>();
            barImage.color = theme.navBar;
            bar.AddComponent<CanvasGroup>();
            HorizontalLayoutGroup layout = bar.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = true;
            layout.padding = new RectOffset(20, 20, 16, 16);
            layout.spacing = 8f;

            AppScreenId[] ids = { AppScreenId.Shop, AppScreenId.Rank, AppScreenId.Home, AppScreenId.Team, AppScreenId.Events };
            string[] labels = { "Shop", "Rank", "Home", "Team", "Events" };
            for (int i = 0; i < ids.Length; i++)
                CreateNavItem(bar, ids[i], labels[i], theme, ids[i] == AppScreenId.Home);

            BottomNavController controller = bar.AddComponent<BottomNavController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("canvasGroup").objectReferenceValue = bar.GetComponent<CanvasGroup>();
            SerializedProperty items = so.FindProperty("items");
            BottomNavItem[] created = bar.GetComponentsInChildren<BottomNavItem>(true);
            items.arraySize = created.Length;
            for (int i = 0; i < created.Length; i++)
                items.GetArrayElementAtIndex(i).objectReferenceValue = created[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return bar;
        }

        private static void CreateNavItem(GameObject parent, AppScreenId id, string label, UITheme theme, bool selected)
        {
            GameObject item = CreateUiObject(id + "Tab", parent);
            Image selectedBg = item.AddComponent<Image>();
            selectedBg.color = theme.navSelected;
            selectedBg.enabled = selected;
            Button button = item.AddComponent<Button>();
            button.targetGraphic = selectedBg;

            GameObject labelGo = CreateText(item, "Label", label, theme, 26f, TextAlignmentOptions.Center);
            RectTransform labelRect = labelGo.GetComponent<RectTransform>();
            Stretch(labelRect, 8f, 8f, 8f, 8f);

            BottomNavItem navItem = item.AddComponent<BottomNavItem>();
            SerializedObject so = new SerializedObject(navItem);
            so.FindProperty("screenId").enumValueIndex = (int)id;
            so.FindProperty("root").objectReferenceValue = item.GetComponent<RectTransform>();
            so.FindProperty("label").objectReferenceValue = labelGo.GetComponent<TextMeshProUGUI>();
            so.FindProperty("selectedBackground").objectReferenceValue = selectedBg;
            so.FindProperty("button").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateButtonPrefab(string name, UiButtonColor color, UITheme theme)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(StyledUiButton));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280f, 110f);
            Image image = go.GetComponent<Image>();
            image.color = theme.GetButtonColor(color);
            GameObject label = CreateText(go, "Label", name.Replace("Button", ""), theme, theme.buttonSize, TextAlignmentOptions.Center);
            Stretch(label.GetComponent<RectTransform>(), 12f, 12f, 12f, 12f);

            StyledUiButton styled = go.GetComponent<StyledUiButton>();
            SerializedObject so = new SerializedObject(styled);
            so.FindProperty("color").enumValueIndex = (int)color;
            so.FindProperty("background").objectReferenceValue = image;
            so.FindProperty("label").objectReferenceValue = label.GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefab(go, PrefabFolder + "/" + name + ".prefab");
        }

        private static GameObject CreateCardPrefab(UITheme theme)
        {
            GameObject go = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(UiCard));
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(980f, 180f);
            go.GetComponent<Image>().color = theme.cardFill;
            SerializedObject so = new SerializedObject(go.GetComponent<UiCard>());
            so.FindProperty("background").objectReferenceValue = go.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, PrefabFolder + "/Card.prefab");
        }

        private static GameObject CreateHeaderPrefab(UITheme theme)
        {
            GameObject go = new GameObject("Header", typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1080f, 160f);
            go.GetComponent<Image>().color = theme.headerRed;
            GameObject title = CreateText(go, "Title", "Header", theme, theme.headingSize, TextAlignmentOptions.Center);
            Stretch(title.GetComponent<RectTransform>(), 24f, 24f, 24f, 24f);
            title.GetComponent<TextMeshProUGUI>().color = Color.white;
            return SavePrefab(go, PrefabFolder + "/Header.prefab");
        }

        private static GameObject CreateListItemPrefab(UITheme theme)
        {
            GameObject go = new GameObject("ListItem", typeof(RectTransform), typeof(Image), typeof(UiCard));
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(980f, 140f);
            go.GetComponent<Image>().color = theme.cardFill;
            GameObject label = CreateText(go, "Label", "Item", theme, theme.bodySize, TextAlignmentOptions.Left);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = new Vector2(28f, 12f);
            labelRect.offsetMax = new Vector2(-28f, -12f);
            return SavePrefab(go, PrefabFolder + "/ListItem.prefab");
        }

        private static GameObject CreateCurrencyBarPrefab(UITheme theme)
        {
            GameObject go = new GameObject("CurrencyBar", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(CurrencyBarView));
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 84f);
            go.GetComponent<Image>().color = theme.cream;
            HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 12, 8, 8);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = false;

            GameObject amount = CreateText(go, "Amount", "0", theme, 32f, TextAlignmentOptions.Center);
            amount.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            LayoutElement amountLe = amount.AddComponent<LayoutElement>();
            amountLe.preferredWidth = 140f;

            GameObject add = new GameObject("Add", typeof(RectTransform), typeof(Image), typeof(Button));
            add.transform.SetParent(go.transform, false);
            add.GetComponent<Image>().color = theme.secondaryGreen;
            add.GetComponent<RectTransform>().sizeDelta = new Vector2(64f, 64f);
            LayoutElement addLe = add.AddComponent<LayoutElement>();
            addLe.preferredWidth = 64f;
            addLe.preferredHeight = 64f;
            GameObject plus = CreateText(add, "Plus", "+", theme, 36f, TextAlignmentOptions.Center);
            Stretch(plus.GetComponent<RectTransform>());

            SerializedObject so = new SerializedObject(go.GetComponent<CurrencyBarView>());
            so.FindProperty("amountLabel").objectReferenceValue = amount.GetComponent<TextMeshProUGUI>();
            so.FindProperty("addButton").objectReferenceValue = add.GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, PrefabFolder + "/CurrencyBar.prefab");
        }

        private static GameObject CreateTabButtonPrefab(UITheme theme)
        {
            GameObject go = new GameObject("TabButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(TabButtonView));
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 72f);
            go.GetComponent<Image>().color = theme.secondaryGreen;
            GameObject label = CreateText(go, "Label", "Tab", theme, 28f, TextAlignmentOptions.Center);
            Stretch(label.GetComponent<RectTransform>());
            SerializedObject so = new SerializedObject(go.GetComponent<TabButtonView>());
            so.FindProperty("background").objectReferenceValue = go.GetComponent<Image>();
            so.FindProperty("label").objectReferenceValue = label.GetComponent<TextMeshProUGUI>();
            so.FindProperty("button").objectReferenceValue = go.GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, PrefabFolder + "/TabButton.prefab");
        }

        private static GameObject CreateBottomNavItemPrefab(UITheme theme)
        {
            GameObject go = new GameObject("BottomNavItem", typeof(RectTransform), typeof(Image), typeof(Button), typeof(BottomNavItem));
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 150f);
            Image bg = go.GetComponent<Image>();
            bg.color = theme.navSelected;
            GameObject label = CreateText(go, "Label", "Home", theme, 26f, TextAlignmentOptions.Center);
            Stretch(label.GetComponent<RectTransform>(), 8f, 8f, 8f, 8f);
            SerializedObject so = new SerializedObject(go.GetComponent<BottomNavItem>());
            so.FindProperty("screenId").enumValueIndex = (int)AppScreenId.Home;
            so.FindProperty("root").objectReferenceValue = go.GetComponent<RectTransform>();
            so.FindProperty("label").objectReferenceValue = label.GetComponent<TextMeshProUGUI>();
            so.FindProperty("selectedBackground").objectReferenceValue = bg;
            so.FindProperty("button").objectReferenceValue = go.GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, PrefabFolder + "/BottomNavItem.prefab");
        }

        private static GameObject CreateText(GameObject parent, string name, string content, UITheme theme, float size, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent.transform, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.enableAutoSizing = false;
            tmp.raycastTarget = false;
            if (theme != null && theme.titleFont != null)
                tmp.font = theme.titleFont;
            return go;
        }

        private static GameObject CreateUiObject(string name, GameObject parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            go.layer = 5;
            return go;
        }

        private static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static GameObject SavePrefab(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
