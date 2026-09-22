using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    public static class AppCategoryFlowBuilder
    {
        private const string ShellPrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
        private const string CurrencyPrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/CurrencyBar.prefab";
        private const string ThemePath = "Assets/TheVayuputra/JigsawPuzzle/Data/UI/UITheme.asset";

        [MenuItem("Tools/Jigsaw/Build Category And Level Select")]
        public static void Build()
        {
            UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            GameObject currencyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurrencyPrefabPath);
            GameObject root = PrefabUtility.LoadPrefabContents(ShellPrefabPath);
            try
            {
                Transform safe = FindDeep(root.transform, "SafeArea");
                if (safe == null)
                {
                    Debug.LogError("[AppCategoryFlowBuilder] SafeArea was not found.");
                    return;
                }

                BuildScreen(safe, "CategoryScreen", AppScreenId.Category, theme, currencyPrefab, BuildCategoryBody);
                BuildScreen(safe, "LevelSelectScreen", AppScreenId.LevelSelect, theme, currencyPrefab, BuildLevelSelectBody);
                RegisterScreens(root);
                PrefabUtility.SaveAsPrefabAsset(root, ShellPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[AppCategoryFlowBuilder] Category and Level Select screens added to AppShell.");
        }

        private delegate void BodyBuilder(GameObject screen, UITheme theme, Transform header);

        private static void BuildScreen(
            Transform safe,
            string name,
            AppScreenId id,
            UITheme theme,
            GameObject currencyPrefab,
            BodyBuilder body)
        {
            Transform existing = FindDeep(safe, name);
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            GameObject screen = CreateUi(name, safe.gameObject);
            Stretch(screen.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            screen.AddComponent<CanvasGroup>();
            Image bg = screen.AddComponent<Image>();
            bg.color = theme.backgroundWarm;
            bg.raycastTarget = true;

            AppScreenBase screenBase = screen.AddComponent<AppScreenBase>();
            SerializedObject so = new SerializedObject(screenBase);
            so.FindProperty("screenId").enumValueIndex = (int)id;
            so.FindProperty("usesBottomNav").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            screen.SetActive(false);

            Transform overlay = FindDeep(safe, "PopupOverlay");
            if (overlay != null)
                screen.transform.SetSiblingIndex(overlay.GetSiblingIndex());

            GameObject header = CreatePanel(screen, "Header", theme.headerRed);
            RectTransform headerRect = header.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.sizeDelta = new Vector2(0f, 160f);
            headerRect.anchoredPosition = Vector2.zero;

            Button back = CreateIconButton(header, "BackButton",
                LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/Icon/previous.png"), Color.white, 108f);
            RectTransform backRect = back.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(0f, 0.5f);
            backRect.anchorMax = new Vector2(0f, 0.5f);
            backRect.pivot = new Vector2(0f, 0.5f);
            backRect.sizeDelta = new Vector2(108f, 108f);
            backRect.anchoredPosition = new Vector2(24f, 0f);
            Object.DestroyImmediate(back.GetComponent<LayoutElement>());

            GameObject title = CreateText(header, "Title", id == AppScreenId.Category ? "Categories" : "Levels",
                theme, theme.headingSize, TextAlignmentOptions.Center);
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.18f, 0.15f);
            titleRect.anchorMax = new Vector2(0.62f, 0.85f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            GameObject currency = PrefabUtility.InstantiatePrefab(currencyPrefab, header.transform) as GameObject;
            currency.name = "CurrencyBar";
            RectTransform currencyRect = currency.GetComponent<RectTransform>();
            currencyRect.anchorMin = new Vector2(1f, 0.5f);
            currencyRect.anchorMax = new Vector2(1f, 0.5f);
            currencyRect.pivot = new Vector2(1f, 0.5f);
            currencyRect.sizeDelta = new Vector2(280f, 84f);
            currencyRect.anchoredPosition = new Vector2(-24f, 0f);

            body(screen, theme, header.transform);
        }

        private static void BuildCategoryBody(GameObject screen, UITheme theme, Transform header)
        {
            GameObject scroll = CreateScroll(screen, "List", 24f, 28f, 24f, 176f);
            RectTransform content = scroll.transform.Find("Viewport/Content").GetComponent<RectTransform>();
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.padding = new RectOffset(8, 8, 8, 32);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            CategoryCardView template = CreateCategoryCardTemplate(content.gameObject, theme);
            template.gameObject.SetActive(false);

            CategoryScreenController controller = screen.GetComponent<CategoryScreenController>()
                ?? screen.AddComponent<CategoryScreenController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("backButton").objectReferenceValue = header.Find("BackButton").GetComponent<Button>();
            so.FindProperty("listContent").objectReferenceValue = content;
            so.FindProperty("cardTemplate").objectReferenceValue = template;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLevelSelectBody(GameObject screen, UITheme theme, Transform header)
        {
            GameObject progress = CreateText(screen, "Progress", "0/0", theme, theme.bodySize, TextAlignmentOptions.Center);
            RectTransform progressRect = progress.GetComponent<RectTransform>();
            progressRect.anchorMin = new Vector2(0.1f, 1f);
            progressRect.anchorMax = new Vector2(0.9f, 1f);
            progressRect.pivot = new Vector2(0.5f, 1f);
            progressRect.sizeDelta = new Vector2(0f, 48f);
            progressRect.anchoredPosition = new Vector2(0f, -168f);
            progress.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;

            GameObject scroll = CreateScroll(screen, "Grid", 24f, 28f, 24f, 228f);
            RectTransform content = scroll.transform.Find("Viewport/Content").GetComponent<RectTransform>();
            GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(168f, 168f);
            grid.spacing = new Vector2(16f, 16f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            LevelSlotView template = CreateLevelSlotTemplate(content.gameObject, theme);
            template.gameObject.SetActive(false);

            LevelSelectScreenController controller = screen.GetComponent<LevelSelectScreenController>()
                ?? screen.AddComponent<LevelSelectScreenController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("backButton").objectReferenceValue = header.Find("BackButton").GetComponent<Button>();
            so.FindProperty("titleLabel").objectReferenceValue = header.Find("Title").GetComponent<TextMeshProUGUI>();
            so.FindProperty("progressLabel").objectReferenceValue = progress.GetComponent<TextMeshProUGUI>();
            so.FindProperty("gridContent").objectReferenceValue = content;
            so.FindProperty("slotTemplate").objectReferenceValue = template;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CategoryCardView CreateCategoryCardTemplate(GameObject parent, UITheme theme)
        {
            GameObject card = CreatePanel(parent, "CardTemplate", theme.cardFill);
            LayoutElement le = card.AddComponent<LayoutElement>();
            le.preferredHeight = 220f;
            le.minHeight = 220f;
            AddOutline(card, theme.darkBrown, 4f);
            Button button = card.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            card.AddComponent<UiPressFeedback>();

            GameObject thumb = CreateUi("Thumbnail", card);
            Image thumbImage = thumb.AddComponent<Image>();
            thumbImage.preserveAspect = true;
            RectTransform thumbRect = thumb.GetComponent<RectTransform>();
            thumbRect.anchorMin = new Vector2(0f, 0.08f);
            thumbRect.anchorMax = new Vector2(0.32f, 0.92f);
            thumbRect.offsetMin = new Vector2(16f, 8f);
            thumbRect.offsetMax = new Vector2(-8f, -8f);

            GameObject title = CreateText(card, "Title", "Collection", theme, 36f, TextAlignmentOptions.Left);
            title.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.34f, 0.48f);
            titleRect.anchorMax = new Vector2(0.96f, 0.88f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            GameObject progress = CreateText(card, "Progress", "0/25", theme, 28f, TextAlignmentOptions.Left);
            progress.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            RectTransform progressRect = progress.GetComponent<RectTransform>();
            progressRect.anchorMin = new Vector2(0.34f, 0.14f);
            progressRect.anchorMax = new Vector2(0.96f, 0.48f);
            progressRect.offsetMin = Vector2.zero;
            progressRect.offsetMax = Vector2.zero;

            GameObject lockOverlay = CreatePanel(card, "LockOverlay", new Color(0f, 0f, 0f, 0.45f));
            Stretch(lockOverlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            GameObject lockIcon = CreateUi("LockIcon", lockOverlay);
            Image lockImage = lockIcon.AddComponent<Image>();
            lockImage.sprite = LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/Icon/lock.png");
            lockImage.preserveAspect = true;
            RectTransform lockRect = lockIcon.GetComponent<RectTransform>();
            lockRect.anchorMin = new Vector2(0.5f, 0.5f);
            lockRect.anchorMax = new Vector2(0.5f, 0.5f);
            lockRect.sizeDelta = new Vector2(72f, 72f);
            lockRect.anchoredPosition = Vector2.zero;

            CategoryCardView view = card.AddComponent<CategoryCardView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("thumbnail").objectReferenceValue = thumbImage;
            so.FindProperty("titleLabel").objectReferenceValue = title.GetComponent<TextMeshProUGUI>();
            so.FindProperty("progressLabel").objectReferenceValue = progress.GetComponent<TextMeshProUGUI>();
            so.FindProperty("lockOverlay").objectReferenceValue = lockOverlay;
            so.FindProperty("selectButton").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static LevelSlotView CreateLevelSlotTemplate(GameObject parent, UITheme theme)
        {
            GameObject slot = CreatePanel(parent, "SlotTemplate", theme.cream);
            AddOutline(slot, theme.darkBrown, 3f);
            Button button = slot.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            slot.AddComponent<UiPressFeedback>();

            GameObject highlight = CreatePanel(slot, "CurrentHighlight", new Color32(0xFF, 0xF0, 0x88, 80));
            Stretch(highlight.GetComponent<RectTransform>(), 6f, 6f, 6f, 6f);
            highlight.GetComponent<Image>().raycastTarget = false;

            GameObject number = CreateText(slot, "Number", "1", theme, 40f, TextAlignmentOptions.Center);
            number.GetComponent<TextMeshProUGUI>().color = theme.darkBrown;
            Stretch(number.GetComponent<RectTransform>(), 8f, 8f, 8f, 8f);

            GameObject completed = CreateText(slot, "CompletedMark", "✓", theme, 28f, TextAlignmentOptions.TopRight);
            completed.GetComponent<TextMeshProUGUI>().color = Color.white;
            RectTransform completedRect = completed.GetComponent<RectTransform>();
            completedRect.anchorMin = new Vector2(0.55f, 0.55f);
            completedRect.anchorMax = new Vector2(0.95f, 0.95f);
            completedRect.offsetMin = Vector2.zero;
            completedRect.offsetMax = Vector2.zero;

            GameObject lockOverlay = CreatePanel(slot, "LockOverlay", new Color(0f, 0f, 0f, 0.4f));
            Stretch(lockOverlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            GameObject lockIcon = CreateUi("LockIcon", lockOverlay);
            Image lockImage = lockIcon.AddComponent<Image>();
            lockImage.sprite = LoadSprite("Assets/TheVayuputra/JigsawPuzzle/GUI/Icon/lock.png");
            lockImage.preserveAspect = true;
            RectTransform lockRect = lockIcon.GetComponent<RectTransform>();
            lockRect.anchorMin = new Vector2(0.5f, 0.5f);
            lockRect.anchorMax = new Vector2(0.5f, 0.5f);
            lockRect.sizeDelta = new Vector2(56f, 56f);

            LevelSlotView view = slot.AddComponent<LevelSlotView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("numberLabel").objectReferenceValue = number.GetComponent<TextMeshProUGUI>();
            so.FindProperty("lockOverlay").objectReferenceValue = lockOverlay;
            so.FindProperty("currentHighlight").objectReferenceValue = highlight;
            so.FindProperty("completedMark").objectReferenceValue = completed;
            so.FindProperty("selectButton").objectReferenceValue = button;
            so.FindProperty("background").objectReferenceValue = slot.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static GameObject CreateScroll(GameObject parent, string name, float left, float bottom, float right, float top)
        {
            GameObject scroll = CreateUi(name, parent);
            Stretch(scroll.GetComponent<RectTransform>(), left, bottom, right, top);
            Image scrollImage = scroll.AddComponent<Image>();
            scrollImage.color = new Color(1f, 1f, 1f, 0.02f);
            ScrollRect scrollRect = scroll.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 40f;

            GameObject viewport = CreateUi("Viewport", scroll);
            Stretch(viewport.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = Color.white;
            Mask mask = viewport.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject content = CreateUi("Content", viewport);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(0f, 0f);
            contentRect.anchoredPosition = Vector2.zero;

            scrollRect.viewport = viewport.GetComponent<RectTransform>();
            scrollRect.content = contentRect;
            return scroll;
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

        private static Button CreateIconButton(GameObject parent, string name, Sprite icon, Color color, float size)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            image.color = color;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;
            go.AddComponent<UiPressFeedback>();
            if (icon != null)
            {
                GameObject iconGo = CreateUi("Icon", go);
                Image iconImage = iconGo.AddComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                Stretch(iconGo.GetComponent<RectTransform>(), 18f, 18f, 18f, 18f);
            }
            return button;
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
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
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

        private static Sprite LoadSprite(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets == null)
                return null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite sprite)
                    return sprite;
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
