using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    /// <summary>
    /// No Ads and Daily Reward in the new purple UI theme. Sprites were sliced by Codex from the approved designs into
    /// GUI/Popups/Purple/; every element is placed at its pixel position in the design (DemoFrame + PD/TD helpers).
    /// </summary>
    public static partial class ThemedPopupsBuilder
    {
        private const string PurpleRoot = ArtRoot + "/Purple";
        private static readonly Color PurpleOutline = Hex("4B1A8C");
        private static readonly Color PurpleText = Hex("3E0E55");
        private static readonly Color GreenOutline = Hex("17620E");

        private static Sprite PSprite(string relative) => LoadSprite(PurpleRoot + "/" + relative);

        /// <summary>9-slice borders for the stretchable purple sprites, derived from each sprite's size.</summary>
        private static Vector4 PurpleBorder(TextureImporter ti, string path)
        {
            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            switch (System.IO.Path.GetFileNameWithoutExtension(path))
            {
                case "panel":
                    float c = Mathf.Round(Mathf.Min(w, h) * 0.13f);
                    return new Vector4(c, c, c, c);
                case "btn_green":
                case "row":
                case "pill_gold":
                case "bar":
                case "count_pill":
                case "small_pill":
                case "btn_price":
                case "btn_purple":
                case "btn_red":
                case "btn_complete":
                case "coin_bar":
                case "level_pill":
                case "timer_pill":
                case "top_bar":
                case "top_bar_crisp":
                case "pill_cream":
                case "btn_green_crisp":
                case "bar_track":
                case "timer_bar":
                case "timer_chip":
                case "btn_green_big":
                case "level_pill_dark":
                case "header_bar":
                case "btn_lavender":
                case "title_pill":
                case "btn_orange":
                case "num_strip_cream":
                    float bx = Mathf.Round(Mathf.Min(h * 0.5f, w * 0.3f)), by = Mathf.Round(h * 0.4f);
                    return new Vector4(bx, by, bx, by);
                case "card":
                case "slot":
                case "tile_frame":
                case "board_frame":
                case "btn_purple_rect":
                case "inner_card":
                case "btn_green_rect":
                    float k = Mathf.Round(Mathf.Min(w, h) * 0.16f);
                    return new Vector4(k, k, k, k);
                case "day7_panel":
                    float d = Mathf.Round(h * 0.3f);
                    return new Vector4(d, d, d, d);
                default:
                    return Vector4.zero;
            }
        }

        private static RectTransform PImg(Dictionary<string, RectTransform> map, RectTransform parent, string id, string sprite,
            float x0, float y0, float x1, float y1, bool preserveAspect = true)
        {
            RectTransform r = Img(parent, id, sprite == null ? null : PSprite(sprite), Vector2.zero, Vector2.one, preserveAspect);
            PD(r, x0, y0, x1, y1);
            Image img = r.GetComponent<Image>();
            if (img != null && !preserveAspect) AutoSlice(img);
            map[id] = r;
            return r;
        }

        private static TextMeshProUGUI PText(Dictionary<string, RectTransform> map, RectTransform parent, string id, string text,
            Color face, Color? outline, float x0, float y0, float x1, float y1, bool upper = false)
        {
            TextMeshProUGUI t = Text(parent, id, text, 100f, face, outline, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            if (upper) t.fontStyle |= FontStyles.UpperCase;
            map[id] = t.rectTransform;
            TD(map, id, x0, y0, x1, y1);
            return t;
        }

        private static Button PButton(Dictionary<string, RectTransform> map, string imageId, string labelId)
        {
            Button b = RbButton(map, imageId, labelId);
            BigLabel(b);
            return b;
        }

        private static RectTransform PreparePurple(Transform popupT, float x0, float yTop, float x1, float yBottom, float maxHeight)
        {
            RectTransform root = PreparePopup(popupT, "Purple", out Frame _, PSprite("Shared/panel.png"), maxHeight,
                (yBottom - yTop) / (x1 - x0));
            AutoSlice(root.Find("Panel").GetComponent<Image>());
            DemoFrame(x0, yTop, x1, yBottom);
            return root;
        }

        // ------------------------------------------------------------------ No Ads (purple)

        private static void BuildNoAdsPurple(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform root = PreparePurple(popupT, 34, 200, 902, 1593, 1480f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };

            PImg(map, root, "Hero", "NoAds/hero_shield.png", 150, 290, 790, 740);
            PImg(map, root, "TitlePlaque", "Shared/title_plaque.png", 175, 110, 760, 282, false);
            TextMeshProUGUI title = PText(map, root, "Title", "No Ads", Color.white, PurpleOutline, 270, 150, 670, 235, true);
            PImg(map, root, "close", "Shared/btn_close.png", 778, 158, 896, 278);

            TextMeshProUGUI body = PText(map, root, "Body", "Enjoy every puzzle without\ninterruptions", PurpleText, null, 130, 748, 810, 852);
            body.lineSpacing = -30f;
            PImg(map, root, "Divider", "NoAds/divider.png", 185, 862, 752, 926);

            string[] perks = { "No pop-up ads", "Play without breaks", "Support the game" };
            float[] rowTop = { 942, 1052, 1162 };
            for (int i = 0; i < 3; i++)
            {
                float t = rowTop[i];
                PImg(map, root, "Perk" + (i + 1), "NoAds/row.png", 108, t, 830, t + 94, false);
                PImg(map, root, "Check" + (i + 1), "NoAds/icon_check.png", 155, t + 8, 237, t + 86);
                TextMeshProUGUI p = PText(map, root, "PerkText" + (i + 1), perks[i], PurpleText, null, 268, t + 24, 790, t + 66);
                p.alignment = TextAlignmentOptions.MidlineLeft;
            }

            PImg(map, root, "PricePill", "NoAds/pill_gold.png", 215, 1288, 722, 1358, false);
            PText(map, root, "PillText", "One-time purchase", PurpleText, null, 262, 1306, 680, 1340, true);
            PImg(map, root, "ActionButton", "Shared/btn_green.png", 130, 1378, 806, 1540, false);
            PText(map, root, "Price", "$1.99", Color.white, GreenOutline, 340, 1410, 600, 1500);

            Button action = PButton(map, "ActionButton", "Price");
            Button close = RbClose(map);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, title, body, action, close);
            AddUnavailableNotice(root, map["ActionButton"], "The store is not available yet.", action);
            AttachMotion(popupT);
        }

        // ------------------------------------------------------------------ Daily Reward (purple)

        private static void BuildDailyRewardPurple(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform root = PreparePurple(popupT, 31, 225, 884, 1566, 1480f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };

            PImg(map, root, "TitlePlaque", "Shared/title_plaque.png", 138, 133, 775, 287, false);
            TextMeshProUGUI title = PText(map, root, "Title", "Daily Reward", Color.white, PurpleOutline, 195, 165, 725, 250, true);
            PImg(map, root, "close", "Shared/btn_close.png", 790, 148, 886, 246);

            float[] colX0 = { 83, 338, 590 }, colX1 = { 321, 573, 835 };
            float[] rowY0 = { 372, 685 }, rowY1 = { 653, 986 };
            var tiles = new List<(Image bg, TextMeshProUGUI day, TextMeshProUGUI amount, GameObject icon, GameObject mark)>();
            for (int i = 0; i < 6; i++)
            {
                int row = i / 3, col = i % 3;
                float x0 = colX0[col], x1 = colX1[col], y0 = rowY0[row], y1 = rowY1[row];
                RectTransform tile = PImg(map, root, "day" + (i + 1), "DailyReward/tile.png", x0, y0, x1, y1, false);
                // Children are placed in tile-local fractions measured from the design (tab = top 22%).
                TextMeshProUGUI day = Text(tile, "Label", "Day " + (i + 1), 100f, Color.white, PurpleOutline, TextAlignmentOptions.Center,
                    new Vector2(0.08f, 0.74f), new Vector2(0.92f, 1.0f), true);
                day.fontStyle |= FontStyles.UpperCase;
                day.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform coins = Img(tile, "Coins", PSprite("DailyReward/coins.png"), new Vector2(0.2f, 0.3f), new Vector2(0.8f, 0.68f));
                TextMeshProUGUI amount = Text(tile, "Amount", "0", 100f, PurpleText, null, TextAlignmentOptions.Center,
                    new Vector2(0.1f, -0.02f), new Vector2(0.9f, 0.32f), true);
                amount.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform check = Img(tile, "ClaimedMark", PSprite("DailyReward/check_big.png"), new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.68f));
                check.gameObject.SetActive(false);
                tiles.Add((tile.GetComponent<Image>(), day, amount, coins.gameObject, check.gameObject));
            }

            // Day 7: golden Mega Gift panel with its purple tab.
            RectTransform d7 = PImg(map, root, "Day7Panel", "DailyReward/day7_panel.png", 75, 1030, 840, 1316, false);
            PImg(map, root, "Day7Tab", "DailyReward/day7_tab.png", 325, 1024, 592, 1100, false);
            TextMeshProUGUI d7Label = PText(map, root, "Day7Label", "Day 7", Color.white, PurpleOutline, 380, 1040, 540, 1085, true);
            PImg(map, root, "Gift", "DailyReward/gift.png", 128, 1062, 356, 1292);
            TextMeshProUGUI d7Text = PText(map, root, "Day7Text", "Mega Gift\n+500 Coins", PurpleText, null, 398, 1128, 782, 1256, true);
            d7Text.lineSpacing = -36f;
            RectTransform d7Check = Img(d7, "ClaimedMark", PSprite("NoAds/icon_check.png"), new Vector2(0.86f, 0.3f), new Vector2(0.97f, 0.7f));
            d7Check.gameObject.SetActive(false);
            tiles.Add((d7.GetComponent<Image>(), d7Label, d7Text, map["Gift"].gameObject, d7Check.gameObject));

            PImg(map, root, "claim", "Shared/btn_green.png", 107, 1355, 808, 1502, false);
            PText(map, root, "ClaimText", "Claim", Color.white, GreenOutline, 310, 1388, 610, 1468, true);
            Button claim = PButton(map, "claim", "ClaimText");
            Button close = RbClose(map);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, title, d7Text, claim, close);

            DailyRewardPopupView view = popupT.GetComponent<DailyRewardPopupView>() ?? popupT.gameObject.AddComponent<DailyRewardPopupView>();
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
                d.FindPropertyRelative("todayTag").objectReferenceValue = null; // the tab is part of the tile art
            }
            so.FindProperty("normalSprite").objectReferenceValue = PSprite("DailyReward/tile.png");
            so.FindProperty("todaySprite").objectReferenceValue = PSprite("DailyReward/tile_today.png");
            so.FindProperty("claimedSprite").objectReferenceValue = PSprite("DailyReward/tile.png");
            so.FindProperty("claimButton").objectReferenceValue = claim;
            so.FindProperty("claimLabel").objectReferenceValue = claim.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            so.FindProperty("dayTextColor").colorValue = Color.white;
            so.FindProperty("todayTextColor").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();
            AttachMotion(popupT);
        }
    }
}
