using System.Collections.Generic;
using System.Linq;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    /// <summary>
    /// Purple-theme Exit Game (AppShell), Level Quit and Time's Up (Gameplay scene). Each keeps its existing popup
    /// root (VayuPopup + animation objects); only a new purple card is built inside it, placed at the design's pixels.
    /// </summary>
    public static partial class ThemedPopupsBuilder
    {
        private const string GameplayScenePath = "Assets/TheVayuputra/JigsawPuzzle/Scene/Gameplay.unity";

        /// <summary>Creates a purple card of <paramref name="width"/> units inside a container, with the design frame set.</summary>
        private static RectTransform PurpleCard(RectTransform container, float x0, float yTop, float x1, float yBottom, float width)
        {
            float aspect = (yBottom - yTop) / (x1 - x0);
            RectTransform card = Img(container, "PurpleCard", null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), false);
            card.sizeDelta = new Vector2(width, width * aspect);
            card.anchoredPosition = Vector2.zero;
            Image hit = card.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true; // taps on the card must not reach the dim layer behind it
            RectTransform panel = Img(card, "Panel", PSprite("Shared/panel.png"), Vector2.zero, Vector2.one, false);
            AutoSlice(panel.GetComponent<Image>());
            DemoFrame(x0, yTop, x1, yBottom);
            return card;
        }

        private static Button PersistentButton(Dictionary<string, RectTransform> map, string imageId, string labelId,
            params UnityEngine.Events.UnityAction[] actions)
        {
            Button b = labelId != null ? PButton(map, imageId, labelId) : RbButton(map, imageId);
            foreach (var a in actions)
                UnityEventTools.AddPersistentListener(b.onClick, a);
            return b;
        }

        // ------------------------------------------------------------------ Exit Game (AppShell)

        private static void BuildExitPurple(Transform gameExitPanel)
        {
            if (gameExitPanel == null) return;
            GameExit exit = gameExitPanel.GetComponent<GameExit>();
            // Old visuals: the hidden legacy "PopUp" and the reference-image card. Everything else (dim bg) is kept.
            foreach (string old in new[] { "PopUp", "ReferenceExitPopupVisual", "PurpleCard" })
            {
                Transform t = gameExitPanel.Find(old);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            RectTransform card = PurpleCard((RectTransform)gameExitPanel, 70, 345, 1015, 1155, 940f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)card.Find("Panel") };
            PImg(map, card, "TitlePlaque", "Shared/title_plaque.png", 233, 270, 852, 420, false);
            PText(map, card, "Title", "Exit Game", Color.white, PurpleOutline, 335, 305, 760, 375, true);
            PImg(map, card, "close", "Shared/btn_close.png", 878, 315, 1000, 435);
            TextMeshProUGUI body = PText(map, card, "Body", "Do you really want to\nexit the game?", PurpleText, null, 178, 475, 913, 640);
            body.lineSpacing = -30f;
            PImg(map, card, "Hero", "ExitGame/hero_pieces.png", 365, 655, 710, 915);
            PImg(map, card, "StayButton", "ExitGame/btn_purple.png", 135, 937, 532, 1087, false);
            PText(map, card, "StayText", "Stay", Color.white, PurpleOutline, 245, 975, 435, 1045, true);
            PImg(map, card, "ExitButton", "Shared/btn_green.png", 553, 937, 950, 1087, false);
            PText(map, card, "ExitText", "Exit", Color.white, GreenOutline, 672, 975, 850, 1045, true);

            PersistentButton(map, "StayButton", "StayText", exit.ClosePanel);
            PersistentButton(map, "ExitButton", "ExitText", exit.ExitGame);
            Button close = RbClose(map);
            UnityEventTools.AddPersistentListener(close.onClick, exit.ClosePanel);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ Collection (AppShell + Gameplay scene)

        private const string CollectionPiecePrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/CollectionPiece.prefab";

        /// <summary>
        /// Purple frame, title plaque, red close and purple back button on a full-screen Collection panel. The scroll
        /// grid and its CollectionBoardUI wiring are kept; only its margins change to sit inside the frame.
        /// </summary>
        private static void BuildCollectionPurple(Transform panelT)
        {
            if (panelT == null) return;
            RectTransform panel = (RectTransform)panelT;
            var vp = panel.GetComponent<TheVayuputra.Core.VayuPopup>();

            Transform oldFrame = panel.Find("PurpleFrame");
            if (oldFrame != null) Object.DestroyImmediate(oldFrame.gameObject);
            RectTransform frame = Img(panel, "PurpleFrame", PSprite("Shared/panel.png"), Vector2.zero, Vector2.one, false);
            frame.offsetMin = new Vector2(30f, 40f);
            frame.offsetMax = new Vector2(-30f, -110f);
            SliceFixed(frame.GetComponent<Image>(), frame.GetComponent<Image>().sprite.rect.height); // full-screen: no size at build time
            frame.SetSiblingIndex(1); // above the dim bg, below header and content

            RectTransform header = (RectTransform)panel.Find("Header");
            header.SetAsLastSibling();
            Transform hbg = header.Find("bg");
            if (hbg != null) hbg.gameObject.SetActive(false);
            foreach (string old in new[] { "TitlePlaque", "CloseButton" })
            {
                Transform t = header.Find(old);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            // Header is 200 tall at the top; the frame's top edge is 110 down, so the plaque straddles it.
            RectTransform plaque = Img(header, "TitlePlaque", PSprite("Shared/title_plaque.png"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), false);
            plaque.sizeDelta = new Vector2(680f, 150f);
            plaque.anchoredPosition = new Vector2(0f, -105f);
            AutoSlice(plaque.GetComponent<Image>());
            plaque.SetAsFirstSibling();

            TextMeshProUGUI title = header.Find("Title").GetComponent<TextMeshProUGUI>();
            title.font = extraBold != null ? extraBold : title.font;
            title.fontSharedMaterial = OutlineMaterial(PurpleOutline, title.font);
            title.color = Color.white;
            title.fontStyle = FontStyles.UpperCase;
            title.enableAutoSizing = true;
            title.fontSizeMax = 90f;
            title.fontSizeMin = 30f;
            RectTransform tr = title.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(520f, 100f);
            tr.anchoredPosition = new Vector2(0f, -100f);
            tr.SetAsLastSibling();

            RectTransform back = (RectTransform)header.Find("btnBack");
            Image backImg = back.GetComponent<Image>();
            backImg.sprite = PSprite("Collection/btn_back.png");
            backImg.preserveAspect = true;
            back.anchorMin = back.anchorMax = new Vector2(0f, 1f);
            back.sizeDelta = new Vector2(104f, 104f);
            back.anchoredPosition = new Vector2(108f, -215f);

            RectTransform close = Img(header, "CloseButton", PSprite("Shared/btn_close.png"), new Vector2(1f, 1f), new Vector2(1f, 1f));
            close.sizeDelta = new Vector2(124f, 124f);
            close.anchoredPosition = new Vector2(-82f, -105f);
            Image closeImg = close.GetComponent<Image>();
            closeImg.raycastTarget = true;
            Button closeBtn = close.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            close.gameObject.AddComponent<UiPressFeedback>();
            if (vp != null)
                UnityEventTools.AddPersistentListener(closeBtn.onClick, vp.Close);

            // Grid inside the frame, below the back button.
            RectTransform content = (RectTransform)panel.Find("Collection_Content");
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(60f, 70f);
            content.offsetMax = new Vector2(-60f, -290f);
            Transform scroll = content.Find("Scroll View");
            if (scroll != null && scroll.GetComponent<Image>() != null)
                scroll.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        }

        /// <summary>Purple tile frame, purple-gold lock and white "play" arrows on the shared collection tile prefab.</summary>
        private static void ReskinCollectionPiecePrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CollectionPiecePrefabPath);
            try
            {
                Image tile = root.GetComponent<Image>();
                tile.sprite = PSprite("Collection/tile_frame.png");
                tile.type = Image.Type.Sliced;
                tile.color = Color.white;
                AutoSlice(tile);
                foreach (Shadow s in root.GetComponents<Shadow>()) Object.DestroyImmediate(s);

                Transform frame = root.transform.Find("Frame");
                if (frame != null) frame.gameObject.SetActive(false); // the purple tile already has its border

                Transform lockIcon = root.transform.Find("Lock/Icon");
                if (lockIcon != null)
                {
                    Image li = lockIcon.GetComponent<Image>();
                    li.sprite = PSprite("Collection/lock.png");
                    li.preserveAspect = true;
                    ((RectTransform)lockIcon).sizeDelta = new Vector2(150f, 180f);
                    foreach (Shadow s in lockIcon.GetComponents<Shadow>()) Object.DestroyImmediate(s);
                }
                Transform runIcon = root.transform.Find("Running/BlurBG/Icon");
                if (runIcon != null)
                {
                    Image ri = runIcon.GetComponent<Image>();
                    ri.sprite = PSprite("Collection/next_arrows.png");
                    ri.preserveAspect = true;
                    ((RectTransform)runIcon).sizeDelta = new Vector2(130f, 100f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, CollectionPiecePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------------ Gameplay scene: Level Quit + Time's Up

        [MenuItem("Tools/Jigsaw/Build Purple Gameplay Popups")]
        public static void BuildGameplayPopups()
        {
            ConfigureImports();
            theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            extraBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ExtraBoldFontPath);
            outlineMaterials.Clear();

            var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);
            try
            {
                CanvasUIManager ui = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CanvasUIManager>(true)).First();
                BuildLevelQuitPurple(ui);
                BuildTimesUpPurple(ui);
                BuildLevelCompletePurple(ui);
                if (ui.collectionPopup != null)
                    BuildCollectionPurple(ui.collectionPopup.transform);
                ReskinCollectionPiecePrefab();
                GameplayReferenceSkin skin = ui.GetComponent<GameplayReferenceSkin>();
                if (skin != null && extraBold != null)
                {
                    var skinSo = new SerializedObject(skin);
                    skinSo.FindProperty("boldFont").objectReferenceValue = extraBold;
                    skinSo.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("[ThemedPopupsBuilder] Rebuilt Level Quit, Time's Up and Level Completed in Gameplay.unity");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Clears the animated "Header" of a gameplay popup and returns it for the new card.</summary>
        private static RectTransform PrepareGameplayHeader(TheVayuputra.Core.VayuPopup popup)
        {
            RectTransform header = (RectTransform)popup.transform.Find("Header");
            for (int i = header.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(header.GetChild(i).gameObject);
            return header;
        }

        private static void BuildLevelQuitPurple(CanvasUIManager ui)
        {
            if (ui.LevelQuitPopup == null) return;
            RectTransform header = PrepareGameplayHeader(ui.LevelQuitPopup);
            RectTransform card = PurpleCard(header, 72, 348, 982, 1185, 940f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)card.Find("Panel") };
            PImg(map, card, "TitlePlaque", "Shared/title_plaque.png", 192, 268, 855, 428, false);
            PText(map, card, "Title", "Level Quit?", Color.white, PurpleOutline, 275, 305, 785, 385, true);
            PImg(map, card, "close", "Shared/btn_close.png", 855, 305, 972, 420);
            TextMeshProUGUI body = PText(map, card, "Body", "Are you sure you\nwant to quit the level?", PurpleText, null, 165, 478, 895, 630);
            body.lineSpacing = -30f;
            PImg(map, card, "Hero", "LevelQuit/hero_pieces.png", 315, 655, 730, 912);
            PImg(map, card, "QuitButton", "LevelQuit/btn_red.png", 202, 950, 852, 1110, false);
            PText(map, card, "QuitText", "Quit", Color.white, Hex("8A0E14"), 420, 990, 640, 1070, true);

            PersistentButton(map, "QuitButton", "QuitText", ui.OnQuitLevel);
            Button close = RbClose(map);
            UnityEventTools.AddPersistentListener(close.onClick, ui.CloseLevelQuit);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
        }

        private static void BuildTimesUpPurple(CanvasUIManager ui)
        {
            if (ui.LevelFailedPopup == null) return;
            RectTransform header = PrepareGameplayHeader(ui.LevelFailedPopup);
            RectTransform card = PurpleCard(header, 30, 395, 888, 1425, 940f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)card.Find("Panel") };
            PImg(map, card, "TitlePlaque", "Shared/title_plaque.png", 152, 332, 762, 492, false);
            PText(map, card, "Title", "Time's Up!", Color.white, PurpleOutline, 225, 365, 695, 445, true);
            PImg(map, card, "close", "Shared/btn_close.png", 770, 332, 885, 447);
            PImg(map, card, "Stopwatch", "TimesUp/stopwatch_small.png", 375, 486, 578, 670);

            Color badgeFace = Hex("FFE15A"), badgeOutline = Hex("0B2A7A");
            string[] add = { "Add\n10 Seconds", "Add\n20 Seconds" };
            string[] plus = { "+10s", "+20s" };
            float[] cx0 = { 72, 470 }, cx1 = { 443, 843 };
            for (int i = 0; i < 2; i++)
            {
                PImg(map, card, "Card" + (i + 1), "Offers/card.png", cx0[i], 683, cx1[i], 1105, false);
                PImg(map, card, "Badge" + (i + 1), "TimesUp/timer_badge.png", cx0[i] + 28, 705, cx1[i] - 28, 958);
                TextMeshProUGUI p = PText(map, card, "BadgeText" + (i + 1), plus[i], badgeFace, badgeOutline, cx0[i] + 108, 812, cx1[i] - 108, 878);
                p.fontStyle |= FontStyles.Italic;
                TextMeshProUGUI a = PText(map, card, "AddText" + (i + 1), add[i], PurpleText, null, cx0[i] + 53, 968, cx1[i] - 46, 1065);
                a.lineSpacing = -30f;
            }

            PImg(map, card, "AdButton", "TimesUp/btn_purple.png", 77, 1143, 447, 1285, false);
            PImg(map, card, "AdIcon", "TimesUp/icon_video.png", 115, 1170, 230, 1258);
            PText(map, card, "AdText", "Free", Color.white, PurpleOutline, 255, 1180, 405, 1240, true);
            PImg(map, card, "CoinButton", "Shared/btn_green.png", 468, 1143, 838, 1285, false);
            PImg(map, card, "CoinIcon", "TimesUp/icon_puzzle.png", 525, 1160, 628, 1268);
            PText(map, card, "CoinText", CanvasUIManager.ExtraTimeCoinCost.ToString(), Color.white, GreenOutline, 655, 1180, 790, 1240);
            PText(map, card, "Footer", "Choose an option to keep playing", PurpleSub, null, 158, 1320, 760, 1362);

            // Icons and labels ride inside their buttons so press feedback scales them together.
            Button adButton = PersistentButton(map, "AdButton", null, ui.OnContinueWithAd);
            Button coinButton = PersistentButton(map, "CoinButton", null, ui.OnContinueWithCoins);
            foreach (var (btn, kids) in new[] { (map["AdButton"], new[] { "AdIcon", "AdText" }), (map["CoinButton"], new[] { "CoinIcon", "CoinText" }) })
                foreach (string k in kids)
                    map[k].SetParent(btn, true);
            Button close = RbClose(map);
            UnityEventTools.AddPersistentListener(close.onClick, ui.OnQuitAfterFail);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
        }
    }
}
