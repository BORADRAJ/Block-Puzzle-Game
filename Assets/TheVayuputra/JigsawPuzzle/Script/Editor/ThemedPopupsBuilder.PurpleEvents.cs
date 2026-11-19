using System.Collections.Generic;
using System.Linq;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    /// <summary>
    /// Purple Event Center (Events tab screen), Lucky Spin popup and Level Completed popup, built from the user's
    /// designs. Behaviour lives in EventCenterView / LuckySpinView / LevelCompleteRewardView + EventRewardService.
    /// </summary>
    public static partial class ThemedPopupsBuilder
    {
        // ------------------------------------------------------------------ shared bits

        private static TextMeshProUGUI EText(Dictionary<string, RectTransform> map, RectTransform parent, string id, string text,
            Color face, Color? outline, float x0, float y0, float x1, float y1, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI t = PText(map, parent, id, text, face, outline, x0, y0, x1, y1);
            t.alignment = align;
            return t;
        }

        private static Button MakeButton(RectTransform r)
        {
            Image img = r.GetComponent<Image>();
            img.raycastTarget = true;
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            r.gameObject.AddComponent<UiPressFeedback>();
            return b;
        }

        /// <summary>Re-parents labels/icons into their button so they press and dim together.</summary>
        private static void Adopt(RectTransform button, params RectTransform[] kids)
        {
            // Siblings placed in design pixels: convert their anchors into the button's own 0..1 space.
            Vector2 bMin = button.anchorMin, bSize = button.anchorMax - button.anchorMin;
            foreach (RectTransform k in kids)
            {
                Vector2 kMin = k.anchorMin, kMax = k.anchorMax, oMin = k.offsetMin, oMax = k.offsetMax;
                k.SetParent(button, false);
                k.anchorMin = new Vector2((kMin.x - bMin.x) / bSize.x, (kMin.y - bMin.y) / bSize.y);
                k.anchorMax = new Vector2((kMax.x - bMin.x) / bSize.x, (kMax.y - bMin.y) / bSize.y);
                k.offsetMin = oMin;
                k.offsetMax = oMax;
            }
        }

        /// <summary>Fixed-scale 9-slice for every stretched image under a container whose size is unknown at build time.</summary>
        private static void SliceAllFixed(RectTransform container, float containerHeightUnits)
        {
            foreach (Image img in container.GetComponentsInChildren<Image>(true))
            {
                if (img.preserveAspect || img.sprite == null || img.sprite.border == Vector4.zero) continue;
                float h = containerHeightUnits;
                for (RectTransform r = img.rectTransform; r != container && r != null; r = r.parent as RectTransform)
                    h *= r.anchorMax.y - r.anchorMin.y;
                SliceFixed(img, h);
            }
        }

        private static (CanvasGroup group, TextMeshProUGUI label) NoticeToast(RectTransform parent, Vector2 min, Vector2 max)
        {
            RectTransform bg = Img(parent, "Notice", RbSprite("Shared/card_cream.png"), min, max, false);
            AutoSlice(bg.GetComponent<Image>());
            TextMeshProUGUI t = Text(bg, "Text", "", 36f, Hex("B03A1A"), null, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.9f), true);
            CanvasGroup g = bg.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            g.blocksRaycasts = false;
            g.interactable = false;
            return (g, t);
        }

        // ------------------------------------------------------------------ Event Center (EventsScreen in AppShell)

        private static readonly Color EvTitle = Hex("3E0E55");
        private static readonly Color EvSub = Hex("7A3A9A");

        private static void BuildEventCenterPurple(Transform eventsScreen)
        {
            if (eventsScreen == null) return;
            for (int i = eventsScreen.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(eventsScreen.GetChild(i).gameObject);
            foreach (var old in eventsScreen.GetComponents<EventCenterView>()) Object.DestroyImmediate(old);
            // Soft cream/lavender background with faint stars and clouds (Codex art), behind the nav too.
            Image screenBg = eventsScreen.GetComponent<Image>();
            if (screenBg != null)
            {
                Sprite bgArt = PSprite("EventCenter/event_bg.png");
                screenBg.sprite = bgArt;
                screenBg.type = Image.Type.Simple;
                screenBg.preserveAspect = false;
                screenBg.color = bgArt != null ? Color.white : (Color)new Color32(254, 242, 230, 255);
            }
            RectTransform screenRect = (RectTransform)eventsScreen;

            // Full-width purple EVENT CENTER bar at the top (same bar as the Shop tab).
            RectTransform header = Img(screenRect, "HeaderBar", PSprite("Shop/header_bar.png"), new Vector2(0f, 1f), Vector2.one, false);
            header.offsetMin = new Vector2(10f, -170f);
            header.offsetMax = new Vector2(-10f, -24f);
            SliceFixed(header.GetComponent<Image>(), 146f);
            TextMeshProUGUI headerTitle = Text(header, "Title", "Event Center", 130f, Color.white, PurpleOutline, TextAlignmentOptions.Center,
                new Vector2(0.08f, -0.1f), new Vector2(0.92f, 1.1f), true);
            headerTitle.fontStyle |= FontStyles.UpperCase;
            headerTitle.textWrappingMode = TextWrappingModes.NoWrap;

            // The five rows keep the design's proportions in the space between the header and the bottom nav.
            RectTransform area = Img(screenRect, "EventArea", null, Vector2.zero, Vector2.one, false);
            area.offsetMin = new Vector2(0f, 410f); // above the bottom nav
            area.offsetMax = new Vector2(0f, -200f);
            RectTransform box = Img(area, "EventCenter", null, Vector2.zero, Vector2.one, false);
            var fitter = box.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            // Up to ~11% shorter than the design so the rows span the full width on 16:9 phones too
            // (icons keep their aspect, text auto-fits); taller phones are width-limited and centred.
            fitter.aspectRatio = 0.82f;
            DemoFrame(0, 222, 877, 1418);
            var map = new Dictionary<string, RectTransform>();

            var rows = new (string icon, string title, string sub, float y0, float y1)[]
            {
                ("icon_wheel", "Lucky Spin", "Spin and Claim Your\nPrize!", 227, 445),
                ("icon_calendar", "Daily Reward", "Visit daily to collect\nyour reward!", 468, 688),
                ("icon_coins_bowl", "Free Coins", "Collect", 711, 925),
                ("icon_ad_clapper", "Watch AD", null, 950, 1173),
                ("icon_stopwatch", "Playtime bonus", null, 1196, 1410),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                PImg(map, box, "Row" + i, "EventCenter/row.png", 17, r.y0, 860, r.y1, false);
                PImg(map, box, "Tile" + i, "EventCenter/icon_tile.png", 38, r.y0 + 15, 227, r.y1 - 13, false);
                PImg(map, box, "Icon" + i, "EventCenter/" + r.icon + ".png", 46, r.y0 + 22, 219, r.y1 - 20);
                float titleY0 = r.sub != null ? r.y0 + 32 : r.y0 + 74;
                if (i == 3) titleY0 = r.y0 + 32;
                EText(map, box, "RowTitle" + i, r.title, EvTitle, null, 255, titleY0, 600, titleY0 + 48, TextAlignmentOptions.MidlineLeft);
                if (r.sub != null)
                {
                    TextMeshProUGUI s = EText(map, box, "RowSub" + i, r.sub, EvSub, null, 255, titleY0 + 76, 600, titleY0 + 160, TextAlignmentOptions.TopLeft);
                    s.fontSizeMax = s.fontSize = 42f;
                    s.lineSpacing = -18f;
                    s.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }

            // Buttons
            RectTransform spin = PImg(map, box, "SpinButton", "Shared/btn_green.png", 605, 292, 835, 385, false);
            EText(map, box, "SpinText", "Spin", Color.white, GreenOutline, 640, 305, 800, 368).fontStyle |= FontStyles.UpperCase;
            RectTransform daily = PImg(map, box, "DailyButton", "Shared/btn_green.png", 605, 532, 835, 625, false);
            EText(map, box, "DailyText", "Collect", Color.white, GreenOutline, 630, 545, 810, 608).fontStyle |= FontStyles.UpperCase;
            PImg(map, box, "FreeCoin", "EventCenter/coin.png", 650, 728, 712, 790);
            EText(map, box, "FreeAmount", EventRewardService.FreeCoinsAmount.ToString(), EvTitle, null, 722, 735, 800, 782, TextAlignmentOptions.MidlineLeft);
            RectTransform free = PImg(map, box, "FreeButton", "Shared/btn_green.png", 605, 800, 835, 890, false);
            TextMeshProUGUI freeLabel = EText(map, box, "FreeText", "Collect", Color.white, GreenOutline, 630, 812, 810, 875);
            freeLabel.fontStyle |= FontStyles.UpperCase;
            PImg(map, box, "AdCoin", "EventCenter/coin.png", 652, 968, 716, 1030);
            EText(map, box, "AdAmount", EventRewardService.AdCoinsAmount.ToString(), EvTitle, null, 726, 975, 800, 1022, TextAlignmentOptions.MidlineLeft);
            RectTransform ad = PImg(map, box, "AdButton", "EventCenter/btn_purple.png", 600, 1043, 838, 1138, false);
            PImg(map, box, "AdFilm", "EventCenter/icon_film.png", 625, 1055, 690, 1123);
            TextMeshProUGUI adLabel = EText(map, box, "AdText", "Free", Color.white, PurpleOutline, 700, 1060, 812, 1118);
            adLabel.fontStyle |= FontStyles.UpperCase;
            RectTransform bar = PImg(map, box, "AdBar", "EventCenter/bar_track.png", 255, 1067, 520, 1116, false);
            RectTransform fill = Img(bar, "Fill", PSprite("Shared/btn_green.png"), new Vector2(0f, 0f), new Vector2(0f, 1f), false);
            fill.offsetMin = new Vector2(6f, 6f);
            fill.offsetMax = new Vector2(0f, -6f);
            TextMeshProUGUI progress = EText(map, box, "AdProgress", "0/5", Color.white, PurpleOutline, 300, 1072, 470, 1112);
            PImg(map, box, "AdMagnifier", "EventCenter/icon_magnifier.png", 478, 1055, 560, 1135);
            RectTransform playtime = PImg(map, box, "PlaytimeButton", "Shared/btn_green.png", 605, 1258, 835, 1350, false);
            EText(map, box, "PlaytimeText", "Open", Color.white, GreenOutline, 640, 1270, 800, 1335).fontStyle |= FontStyles.UpperCase;

            Button spinB = MakeButton(spin), dailyB = MakeButton(daily), freeB = MakeButton(free), adB = MakeButton(ad), playB = MakeButton(playtime);
            Adopt(spin, map["SpinText"]);
            Adopt(daily, map["DailyText"]);
            Adopt(free, map["FreeText"]);
            Adopt(ad, map["AdFilm"], map["AdText"]);
            Adopt(playtime, map["PlaytimeText"]);
            var notice = NoticeToast(box, new Vector2(0.15f, 0.02f), new Vector2(0.85f, 0.075f));

            // Box is about 1440-1670 units tall at runtime (height-limited on 16:9, width-limited on tall phones).
            SliceAllFixed(box, 1310f); // rows box is ~1310 units tall (1080 wide / 0.82)
            EventCenterView view = eventsScreen.gameObject.AddComponent<EventCenterView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("spinButton").objectReferenceValue = spinB;
            so.FindProperty("dailyButton").objectReferenceValue = dailyB;
            so.FindProperty("freeCoinsButton").objectReferenceValue = freeB;
            so.FindProperty("freeCoinsLabel").objectReferenceValue = freeLabel;
            so.FindProperty("watchAdButton").objectReferenceValue = adB;
            so.FindProperty("watchAdLabel").objectReferenceValue = adLabel;
            so.FindProperty("adProgressLabel").objectReferenceValue = progress;
            so.FindProperty("adProgressFill").objectReferenceValue = fill;
            so.FindProperty("playtimeButton").objectReferenceValue = playB;
            so.FindProperty("notice").objectReferenceValue = notice.group;
            so.FindProperty("noticeLabel").objectReferenceValue = notice.label;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ Lucky Spin popup (AppShell overlay)

        private static void BuildLuckySpinPurple(Transform overlay, AppPopupHost host)
        {
            Transform popupT = overlay.Find("LuckySpinPopup");
            if (popupT == null)
            {
                GameObject go = new GameObject("LuckySpinPopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.layer = 5;
                go.transform.SetParent(overlay, false);
                popupT = go.transform;
            }
            popupT.gameObject.SetActive(true);
            RectTransform root = PreparePopup(popupT, "Purple", out Frame _, PSprite("Spinner/header_panel.png"), 1480f);
            DemoFrame(0, 0, 697, 1008); // panel sprite pixels
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };

            PImg(map, root, "Info", "Spinner/btn_info.png", 40, 38, 118, 116);
            EText(map, root, "Title", "Spinner", Color.white, PurpleOutline, 160, 40, 537, 112).fontStyle |= FontStyles.UpperCase;
            PImg(map, root, "close", "Shared/btn_close.png", 585, 36, 667, 118);

            // Wheel: face + live prize icons/labels rotate together; rim, pointer and hub stay still.
            float cx = 348.5f, cy = 485f, rOuter = 290f, rFace = rOuter * 0.80f;
            RectTransform wheel = PImg(map, root, "Wheel", null, cx - rFace, cy - rFace, cx + rFace, cy + rFace, true);
            RectTransform face = Img(wheel, "Face", PSprite("Spinner/wheel_face.png"), Vector2.zero, Vector2.one);
            var prizes = EventRewardService.Wheel;
            float seg = 360f / prizes.Length;
            for (int i = 0; i < prizes.Length; i++)
            {
                // Segment i sits clockwise i*seg from the top: a child rotated by -i*seg around the centre.
                RectTransform slot = Img(wheel, "Prize" + i, null, Vector2.zero, Vector2.one, false);
                slot.localEulerAngles = new Vector3(0f, 0f, -i * seg);
                var p = prizes[i];
                string icon = p.jackpot ? "Spinner/jackpot.png" : p.coins > 0 ? "Spinner/coin_chef.png" : "Spinner/bulb_hint.png";
                Vector2 iconMin = p.jackpot ? new Vector2(0.38f, 0.74f) : new Vector2(0.415f, 0.76f);
                Vector2 iconMax = p.jackpot ? new Vector2(0.62f, 0.94f) : new Vector2(0.585f, 0.93f);
                Img(slot, "Icon", PSprite(icon), iconMin, iconMax);
                string label = p.jackpot ? p.coins.ToString() : p.coins > 0 ? p.coins.ToString() : "x" + p.hints;
                TextMeshProUGUI t = Text(slot, "Amount", label, 46f, Hex("3E1A10"), null, TextAlignmentOptions.Center,
                    new Vector2(0.4f, 0.62f), new Vector2(0.6f, 0.74f), true);
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }
            PImg(map, root, "Rim", "Spinner/wheel_rim.png", cx - rOuter, cy - rOuter, cx + rOuter, cy + rOuter);
            PImg(map, root, "Hub", "Spinner/hub.png", cx - 58, cy - 58, cx + 58, cy + 58);
            PImg(map, root, "Pointer", "Spinner/pointer.png", cx - 40, cy - rOuter - 26, cx + 40, cy - rOuter + 82);

            RectTransform spin = PImg(map, root, "SpinButton", "Spinner/btn_green_big.png", 108, 800, 590, 900, false);
            PImg(map, root, "SpinAd", "Spinner/icon_film_red.png", 150, 812, 230, 888);
            TextMeshProUGUI spinText = EText(map, root, "SpinText", "Spin", Color.white, GreenOutline, 250, 815, 520, 885);
            spinText.fontStyle |= FontStyles.UpperCase;
            RectTransform timerRow = PImg(map, root, "TimerRow", "Spinner/timer_bar.png", 55, 918, 642, 975, false);
            Text(timerRow, "Label", "Free spin in:", 40f, EvTitle, null, TextAlignmentOptions.MidlineLeft,
                new Vector2(0.06f, 0.12f), new Vector2(0.58f, 0.88f), true);
            RectTransform chip = Img(timerRow, "Chip", PSprite("Spinner/timer_chip.png"), new Vector2(0.6f, 0.08f), new Vector2(0.97f, 0.92f), false);
            AutoSlice(chip.GetComponent<Image>());
            TextMeshProUGUI timer = Text(chip, "Time", "23h 59m", 40f, EvTitle, null, TextAlignmentOptions.Center,
                new Vector2(0.28f, 0.08f), new Vector2(0.96f, 0.92f), true);

            Button spinB = MakeButton(spin);
            Adopt(spin, map["SpinAd"], map["SpinText"]);
            Button infoB = MakeButton(map["Info"]);
            Button close = RbClose(map);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            var notice = NoticeToast(root, new Vector2(0.08f, 0.795f), new Vector2(0.92f, 0.895f));

            if (popupT.GetComponent<SimplePopupView>() == null) popupT.gameObject.AddComponent<SimplePopupView>();
            WireSimpleView(popupT, null, null, null, close);
            LuckySpinView view = popupT.GetComponent<LuckySpinView>();
            if (view == null) view = popupT.gameObject.AddComponent<LuckySpinView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("wheel").objectReferenceValue = wheel;
            so.FindProperty("spinButton").objectReferenceValue = spinB;
            so.FindProperty("adIcon").objectReferenceValue = map["SpinAd"].gameObject;
            so.FindProperty("spinLabel").objectReferenceValue = spinText;
            so.FindProperty("timerLabel").objectReferenceValue = timer;
            so.FindProperty("timerRow").objectReferenceValue = timerRow.gameObject;
            so.FindProperty("infoButton").objectReferenceValue = infoB;
            so.FindProperty("notice").objectReferenceValue = notice.group;
            so.FindProperty("noticeLabel").objectReferenceValue = notice.label;
            so.ApplyModifiedPropertiesWithoutUndo();
            AttachMotion(popupT);
            RegisterPopup(host, AppPopupId.LuckySpin, popupT.gameObject);
            popupT.gameObject.SetActive(false);
        }

        /// <summary>Adds or updates an AppPopupHost entry so the popup can be opened by id.</summary>
        public static void RegisterPopup(AppPopupHost host, AppPopupId id, GameObject root)
        {
            if (host == null || root == null) return;
            SerializedObject so = new SerializedObject(host);
            SerializedProperty list = so.FindProperty("popups");
            int index = -1;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").enumValueIndex == (int)id) index = i;
            if (index < 0)
            {
                index = list.arraySize;
                list.arraySize++;
            }
            list.GetArrayElementAtIndex(index).FindPropertyRelative("id").enumValueIndex = (int)id;
            list.GetArrayElementAtIndex(index).FindPropertyRelative("root").objectReferenceValue = root;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ Level Completed (Gameplay scene)

        private static void BuildLevelCompletePurple(CanvasUIManager ui)
        {
            var popup = ui.gameCompletePopup;
            if (popup == null) return;
            RectTransform rootT = (RectTransform)popup.transform;
            // The old Title / Continue objects are referenced by the popup's animation list: hide, don't delete.
            foreach (string old in new[] { "Title", "btnContinue" })
            {
                Transform t = rootT.Find(old);
                if (t != null) t.gameObject.SetActive(false);
            }
            foreach (string mine in new[] { "PurpleCard", "TopBar", "Dim", "CardArea" })
            {
                Transform t = rootT.Find(mine);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            foreach (var old in rootT.GetComponents<LevelCompleteRewardView>()) Object.DestroyImmediate(old);

            // See-through backdrop: the finished board stays visible behind a dim layer that also blocks taps.
            RectTransform dim = Img(rootT, "Dim", null, Vector2.zero, Vector2.one, false);
            Image dimImg = dim.gameObject.AddComponent<Image>();
            dimImg.color = new Color32(30, 0, 70, 237); // linear blending: ~0.93 gives the mock's dark purple wash
            dimImg.raycastTarget = true;
            dim.SetAsFirstSibling();

            // Card + plaque keep the design's proportions inside the space between the top bar and the banner.
            RectTransform area = Img(rootT, "CardArea", null, Vector2.zero, Vector2.one, false);
            area.offsetMin = new Vector2(36f, 165f);
            area.offsetMax = new Vector2(-36f, -215f);
            RectTransform card = Img(area, "PurpleCard", null, Vector2.zero, Vector2.one, false);
            var fit = card.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (825f - 30f) / (1645f - 266f);
            DemoFrame(30, 266, 825, 1645);
            var map = new Dictionary<string, RectTransform>();
            map["panel"] = PImg(map, card, "Panel", "Shared/panel.png", 30, 345, 825, 1642, false);
            map["panel"].GetComponent<Image>().raycastTarget = true; // taps on the card stay on the card
            PImg(map, card, "TitlePlaque", "Shared/title_plaque.png", 115, 268, 737, 408, false);
            EText(map, card, "Title", "Level Completed", Color.white, PurpleOutline, 170, 300, 685, 378).fontStyle |= FontStyles.UpperCase;
            PImg(map, card, "Confetti", "LevelCompleted/confetti.png", 50, 420, 800, 1010);

            // Picture fills its frame (cropped, never stretched): mask + envelope fitter, ratio set per level at runtime.
            RectTransform mask = PImg(map, card, "PictureMask", null, 189, 453, 652, 1074, false); // frame art's inner opening + 5px under the border
            mask.gameObject.AddComponent<RectMask2D>();
            RectTransform picture = Img(mask, "Picture", null, Vector2.zero, Vector2.one, false);
            Image pic = picture.gameObject.AddComponent<Image>();
            pic.raycastTarget = false;
            var cover = picture.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = 0.75f;
            PImg(map, card, "PhotoFrame", "LevelCompleted/photo_frame.png", 170, 432, 672, 1095, false);
            PImg(map, card, "CoinStack", "LevelCompleted/coin_stack.png", 284, 1117, 559, 1326);
            EText(map, card, "Amount", "20", Color.white, Hex("3E1A10"), 451, 1269, 564, 1348);

            // Buttons and their contents at the design's pixels (rounded-rect art drawn to match the mock).
            RectTransform adBtn = PImg(map, card, "RewardAdButton", "LevelCompleted/btn_purple_rect.png", 70, 1405, 420, 1559, false);
            PImg(map, card, "AdFilm", "LevelCompleted/icon_film_red.png", 88, 1428, 172, 1527);
            EText(map, card, "AdTitle", "Reward 3x", Color.white, PurpleOutline, 184, 1428, 402, 1472).fontStyle |= FontStyles.UpperCase;
            PImg(map, card, "AdCoin", "LevelCompleted/coin_small.png", 223, 1479, 280, 1534);
            EText(map, card, "AdAmount", "60", Color.white, PurpleOutline, 288, 1483, 356, 1530, TextAlignmentOptions.MidlineLeft);
            RectTransform claimBtn = PImg(map, card, "ClaimButton", "LevelCompleted/btn_green_rect.png", 445, 1405, 786, 1559, false);
            EText(map, card, "ClaimTitle", "Claim", Color.white, GreenOutline, 543, 1428, 688, 1472).fontStyle |= FontStyles.UpperCase;
            PImg(map, card, "ClaimCoin", "LevelCompleted/coin_small.png", 545, 1479, 602, 1534);
            EText(map, card, "ClaimAmount", "20", Color.white, GreenOutline, 610, 1483, 684, 1530, TextAlignmentOptions.MidlineLeft);

            Button adB = MakeButton(adBtn), claimB = MakeButton(claimBtn);
            Adopt(adBtn, map["AdFilm"], map["AdTitle"], map["AdCoin"], map["AdAmount"]);
            Adopt(claimBtn, map["ClaimTitle"], map["ClaimCoin"], map["ClaimAmount"]);

            SliceAllFixed(card, 1600f); // card height in canvas units (1450-1740 across phone shapes)

            // Coin counter (top-left) and Home (top-right), anchored to the screen corners.
            RectTransform top = Img(rootT, "TopBar", null, new Vector2(0f, 1f), Vector2.one, false);
            top.offsetMin = new Vector2(20f, -200f);
            top.offsetMax = new Vector2(-20f, -60f);
            RectTransform coinBar = Img(top, "CoinBar", PSprite("LevelCompleted/coin_bar.png"), new Vector2(0f, 0.15f), new Vector2(0.32f, 0.85f));
            TextMeshProUGUI balance = Text(coinBar, "Balance", "0", 50f, Hex("8A2E12"), null, TextAlignmentOptions.Center,
                new Vector2(0.35f, 0.1f), new Vector2(0.95f, 0.9f), true);
            RectTransform home = Img(top, "HomeButton", PSprite("LevelCompleted/btn_home.png"), new Vector2(0.87f, 0.08f), new Vector2(1f, 0.92f));
            Button homeB = MakeButton(home);

            LevelCompleteRewardView view = rootT.gameObject.AddComponent<LevelCompleteRewardView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("manager").objectReferenceValue = ui;
            so.FindProperty("picture").objectReferenceValue = pic;
            so.FindProperty("claimButton").objectReferenceValue = claimB;
            so.FindProperty("rewardAdButton").objectReferenceValue = adB;
            so.FindProperty("homeButton").objectReferenceValue = homeB;
            so.FindProperty("amountLabel").objectReferenceValue = RbText(map, "Amount");
            so.FindProperty("claimAmountLabel").objectReferenceValue = RbText(map, "ClaimAmount");
            so.FindProperty("adAmountLabel").objectReferenceValue = RbText(map, "AdAmount");
            so.FindProperty("balanceLabel").objectReferenceValue = balance;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
