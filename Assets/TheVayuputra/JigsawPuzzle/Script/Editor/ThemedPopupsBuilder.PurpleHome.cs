using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    /// <summary>
    /// Special Offers, Daily Challenge, VIP Club, Piggy Bank and Shop in the purple UI theme. Every element sits at its
    /// pixel position in the user's design (DemoFrame + PD/TD helpers); behaviour and wiring are unchanged.
    /// </summary>
    public static partial class ThemedPopupsBuilder
    {
        private static readonly Color PurpleSub = Hex("6B2E3A");

        private static Button FinishSimple(Transform popupT, Dictionary<string, RectTransform> map, TextMeshProUGUI title,
            TextMeshProUGUI body, string ctaImage, string ctaLabel, string notice)
        {
            Button cta = PButton(map, ctaImage, ctaLabel);
            Button close = RbClose(map);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, title, body, cta, close);
            AddUnavailableNotice((RectTransform)popupT, map[ctaImage], notice, cta);
            AttachMotion(popupT);
            return cta;
        }

        // ------------------------------------------------------------------ Special Offers

        private static void BuildOffersPurple(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform root = PreparePurple(popupT, 30, 215, 885, 1560, 1480f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };

            PImg(map, root, "Hero", "Offers/hero_chest.png", 150, 300, 765, 790);
            PImg(map, root, "TitlePlaque", "Shared/title_plaque.png", 125, 150, 790, 318, false);
            TextMeshProUGUI title = PText(map, root, "Title", "Special Offers", Color.white, PurpleOutline, 180, 195, 740, 275, true);
            PImg(map, root, "close", "Shared/btn_close.png", 768, 140, 880, 250);

            PImg(map, root, "leftCard", "Offers/card.png", 70, 795, 443, 1218, false);
            PImg(map, root, "rightCard", "Offers/card.png", 475, 795, 845, 1218, false);
            PImg(map, root, "Coins", "Offers/coins.png", 130, 830, 380, 1025);
            PImg(map, root, "Shield", "Offers/noads_shield.png", 553, 815, 757, 1035);
            PImg(map, root, "Plus", "Offers/plus.png", 415, 915, 500, 998);
            PText(map, root, "CoinTitle", "Coin Packs", PurpleText, null, 115, 1050, 405, 1100);
            PText(map, root, "CoinBody", "Fill up your purse", PurpleSub, null, 112, 1118, 410, 1152);
            PText(map, root, "AdsTitle", "No Ads", PurpleText, null, 558, 1050, 755, 1100);
            TextMeshProUGUI adsBody = PText(map, root, "AdsBody", "Puzzle without\nbreaks", PurpleSub, null, 528, 1112, 790, 1190);
            adsBody.lineSpacing = -30f;
            map["Plus"].SetAsLastSibling();

            PImg(map, root, "PriceButton", "Shared/btn_green.png", 130, 1262, 782, 1412, false);
            PText(map, root, "Price", "₹1,350.00", Color.white, GreenOutline, 258, 1295, 663, 1370);
            TextMeshProUGUI footer = PText(map, root, "Footer", "New deals every day", PurpleText, null, 215, 1448, 705, 1497);

            // The two cards keep the old behaviour: they open the Shop (coin packs) and No Ads popups.
            Button coins = RbButton(map, "leftCard");
            Button noAds = RbButton(map, "rightCard");
            Button price = PButton(map, "PriceButton", "Price");
            Button close = RbClose(map);
            map["Title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();

            OffersPopupView view = popupT.GetComponent<OffersPopupView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("coinPacksButton").objectReferenceValue = coins;
            so.FindProperty("noAdsButton").objectReferenceValue = noAds;
            so.FindProperty("vipButton").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            AddUnavailableNotice(root, map["PriceButton"], "The store is not available yet.", price);
            AttachMotion(popupT);
        }

        // ------------------------------------------------------------------ Daily Challenge

        private static void BuildChallengePurple(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform root = PreparePurple(popupT, 30, 265, 885, 1560, 1480f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };

            PImg(map, root, "Hero", "Challenge/hero_trophy.png", 185, 345, 750, 835);
            PImg(map, root, "TitlePlaque", "Shared/title_plaque.png", 108, 185, 805, 350, false);
            TextMeshProUGUI title = PText(map, root, "Title", "Daily Challenge", Color.white, PurpleOutline, 155, 225, 760, 305, true);
            PImg(map, root, "close", "Shared/btn_close.png", 765, 172, 870, 275);

            TextMeshProUGUI body = PText(map, root, "Body", "Finish a 100-piece\npuzzle in under 10:00", PurpleText, null, 130, 850, 790, 980);
            body.lineSpacing = -30f;

            string[] labels = { "Coin reward", "New every day" };
            string[] icons = { "Challenge/icon_coin.png", "Challenge/icon_calendar.png" };
            float[] top = { 1012, 1166 }, bottom = { 1142, 1302 };
            float[] iconX0 = { 172, 158 }, iconX1 = { 293, 305 };
            for (int i = 0; i < 2; i++)
            {
                PImg(map, root, "Row" + (i + 1), "Challenge/row.png", 98, top[i], 815, bottom[i], false);
                PImg(map, root, "Icon" + (i + 1), icons[i], iconX0[i], top[i] + 6, iconX1[i], bottom[i] - 6);
                PImg(map, root, "Divider" + (i + 1), "Challenge/divider_v.png", 334, top[i] + 30, 346, bottom[i] - 30, false);
                TextMeshProUGUI t = PText(map, root, "RowText" + (i + 1), labels[i], PurpleText, null, 378, top[i] + 38, 780, bottom[i] - 40);
                t.alignment = TextAlignmentOptions.MidlineLeft;
            }

            PImg(map, root, "PlayButton", "Shared/btn_green.png", 108, 1343, 803, 1505, false);
            PText(map, root, "PlayText", "Play now", Color.white, GreenOutline, 238, 1385, 683, 1458, true);
            FinishSimple(popupT, map, title, body, "PlayButton", "PlayText", "Challenges are coming soon!");
        }

        // ------------------------------------------------------------------ VIP Club

        private static void BuildVipPurple(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform root = PreparePurple(popupT, 33, 228, 885, 1580, 1480f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };

            PImg(map, root, "Hero", "Vip/hero_crown.png", 238, 318, 675, 648);
            PImg(map, root, "TitlePlaque", "Shared/title_plaque.png", 143, 148, 768, 328, false);
            TextMeshProUGUI title = PText(map, root, "Title", "VIP Club", Color.white, PurpleOutline, 222, 195, 692, 285, true);
            PImg(map, root, "close", "Shared/btn_close.png", 750, 163, 858, 272);
            TextMeshProUGUI body = PText(map, root, "Body", "Unlock royal perks every day", PurpleText, null, 115, 683, 805, 735);

            string[] perks = { "No ads", "Daily coin bonus", "Exclusive puzzles", "VIP badge" };
            string[] icons = { "Vip/icon_noads.png", "Vip/icon_coins.png", "Vip/icon_puzzle.png", "Vip/icon_badge.png" };
            float[] top = { 772, 914, 1058, 1203 }, bottom = { 894, 1038, 1182, 1327 };
            for (int i = 0; i < 4; i++)
            {
                PImg(map, root, "Perk" + (i + 1), "Vip/row.png", 93, top[i], 822, bottom[i], false);
                PImg(map, root, "PerkIcon" + (i + 1), icons[i], 128, top[i] + 6, 268, bottom[i] - 6);
                TextMeshProUGUI t = PText(map, root, "PerkText" + (i + 1), perks[i], PurpleText, null, 300, top[i] + 36, 790, bottom[i] - 36);
                t.alignment = TextAlignmentOptions.MidlineLeft;
            }

            PImg(map, root, "VipButton", "Shared/btn_green.png", 110, 1363, 803, 1510, false);
            PText(map, root, "VipText", "Become VIP", Color.white, GreenOutline, 222, 1400, 702, 1462, true);
            FinishSimple(popupT, map, title, body, "VipButton", "VipText", "The store is not available yet.");
        }

        // ------------------------------------------------------------------ Piggy Bank

        private static void BuildPiggyPurple(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform root = PreparePurple(popupT, 33, 262, 883, 1562, 1480f);
            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };

            PImg(map, root, "Hero", "PiggyBank/hero_pig.png", 155, 390, 735, 855);
            PImg(map, root, "TitlePlaque", "Shared/title_plaque.png", 130, 190, 785, 348, false);
            TextMeshProUGUI title = PText(map, root, "Title", "Piggy Bank", Color.white, PurpleOutline, 218, 228, 700, 302, true);
            PImg(map, root, "close", "Shared/btn_close.png", 755, 180, 862, 290);

            PImg(map, root, "CountPill", "PiggyBank/count_pill.png", 300, 887, 637, 985, false);
            PImg(map, root, "CountCoin", "PiggyBank/icon_coin.png", 275, 870, 402, 1000);
            PText(map, root, "Count", "0", Hex("4A1C12"), null, 460, 905, 560, 962);
            PImg(map, root, "Bar", "PiggyBank/bar.png", 98, 1020, 817, 1112, false);
            PText(map, root, "BarText", "Empty", Color.white, null, 378, 1047, 540, 1087, true);
            PImg(map, root, "LineLeft", "PiggyBank/divider_line.png", 170, 1150, 305, 1160, false);
            PImg(map, root, "LineRight", "PiggyBank/divider_line.png", 610, 1150, 745, 1160, false);
            PImg(map, root, "SmallPill", "PiggyBank/small_pill.png", 330, 1130, 585, 1182, false);
            PText(map, root, "Progress", "0 / 5,000", Hex("4A1C12"), null, 380, 1140, 540, 1173);
            TextMeshProUGUI body = PText(map, root, "Body", "Finish puzzles to fill your piggy.\nBreak it open when it is full!",
                PurpleText, null, 148, 1212, 772, 1300);
            body.lineSpacing = -30f;

            PImg(map, root, "BreakButton", "Shared/btn_green.png", 118, 1352, 797, 1500, false);
            PText(map, root, "BreakText", "Break the piggy", Color.white, GreenOutline, 193, 1395, 723, 1450, true);
            FinishSimple(popupT, map, title, body, "BreakButton", "BreakText", "The piggy bank is coming soon!");
        }

        // ------------------------------------------------------------------ Shop (full screen)

        private static readonly (string name, string amount, string price, string thumb, string pack, string b1, string b2)[] PurpleShopRows =
        {
            ("Small Pack", "500", "₹49.00", "thumb_blue", "pack_coins_blue", "bst_hammer", "bst_rocket"),
            ("Coin Pack", "1,200", "₹95.00", "thumb_pink", "pack_coins_pink", "bst_ball", "bst_bomb"),
            ("Coin Bag", "2,500", "₹190.00", "thumb_purple", "pack_bag", "bst_hammer", "bst_rocket_rainbow"),
            ("Chest Pack", "6,000", "₹370.00", "thumb_green", "pack_chest_green", "bst_bomb", "bst_ball"),
            ("Mega Pack", "15,000", "₹750.00", "thumb_yellow", "pack_chest_red", "bst_rocket", "bst_disco"),
            ("Ultra Pack", "30,000", "₹1,450.00", "thumb_violet", "pack_chest_purple", "bst_ball", "bst_bomb"),
        };

        private const float ShopDesignX0 = 3f, ShopDesignW = 935f, ShopScale = 1080f / 935f, ShopTopShift = 40f;

        /// <summary>Header element in the full-screen Shop: x in design px (fractions of width), y in px from the top.</summary>
        private static void ShopTop(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2((x0 - ShopDesignX0) / ShopDesignW, 1f);
            r.anchorMax = new Vector2((x1 - ShopDesignX0) / ShopDesignW, 1f);
            r.offsetMin = new Vector2(0f, -(y1 - ShopTopShift) * ShopScale);
            r.offsetMax = new Vector2(0f, -(y0 - ShopTopShift) * ShopScale);
        }

        /// <summary>Row-local placement: x in design px over the row (33..908), y in px from the row top (row height 205).</summary>
        private static void ShopRow(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2((x0 - 33f) / 875f, 1f - y1 / 205f);
            r.anchorMax = new Vector2((x1 - 33f) / 875f, 1f - y0 / 205f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// 9-slice with a fixed scale: full-screen popups have no size inside the prefab at build time, so AutoSlice
        /// would measure zero and shrink every border. <paramref name="heightUnits"/> is the element's on-screen height.
        /// </summary>
        private static void SliceFixed(Image img, float heightUnits)
        {
            if (img == null || img.sprite == null || img.sprite.border == Vector4.zero) return;
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            img.pixelsPerUnitMultiplier = Mathf.Max(0.05f, img.sprite.rect.height / Mathf.Max(1f, heightUnits));
        }

        private static TextMeshProUGUI ShopText(RectTransform parent, string name, string text, Color face, Color? outline,
            TextAlignmentOptions align, float maxSize)
        {
            TextMeshProUGUI t = Text(parent, name, text, maxSize, face, outline, align, Vector2.zero, Vector2.one, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = 18f;
            t.fontSizeMax = maxSize;
            t.fontSize = maxSize;
            return t;
        }

        private static void BuildShopPurple(Transform popupT)
        {
            if (popupT == null) return;
            RectTransform root = PreparePopup(popupT, "Purple", out Frame _, PSprite("Shared/panel.png"), 1700f, 1.72f);
            // Full screen: fill the safe area; the purple panel is the opaque background.
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.anchoredPosition = Vector2.zero;
            Image bg = root.GetComponent<Image>();
            bg.color = new Color32(252, 240, 222, 255);
            bg.raycastTarget = true;
            RectTransform panel = (RectTransform)root.Find("Panel");
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = new Vector2(6f, 6f);
            panel.offsetMax = new Vector2(-6f, -(110f - ShopTopShift) * ShopScale);
            panel.GetComponent<Image>().preserveAspect = false;
            SliceFixed(panel.GetComponent<Image>(), panel.GetComponent<Image>().sprite.rect.height);

            var map = new Dictionary<string, RectTransform> { ["panel"] = panel };

            // Scrolling pack list between the header and the banner-ad strip.
            const float listTop = (296f - ShopTopShift) * ShopScale;
            const float rowH = 205f * ShopScale, rowGap = 3f * ShopScale;
            RectTransform scroll = Img(root, "PackList", null, Vector2.zero, Vector2.one, false);
            scroll.offsetMin = new Vector2(0f, 110f + 12f);
            scroll.offsetMax = new Vector2(0f, -listTop);
            RectTransform viewport = Img(scroll, "Viewport", null, Vector2.zero, Vector2.one, false);
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Img(viewport, "Content", null, new Vector2(0f, 1f), Vector2.one, false);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            content.sizeDelta = new Vector2(0f, PurpleShopRows.Length * (rowH + rowGap) + 20f);
            content.anchoredPosition = Vector2.zero;
            ScrollRect sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 30f;
            sr.viewport = viewport;
            sr.content = content;

            var prices = new List<Button>();
            for (int i = 0; i < PurpleShopRows.Length; i++)
            {
                var d = PurpleShopRows[i];
                RectTransform row = Img(content, "PackRow" + (i + 1), PSprite("Shop/row.png"), new Vector2(0f, 1f), Vector2.one, false);
                row.pivot = new Vector2(0.5f, 1f);
                row.anchorMin = new Vector2((33f - ShopDesignX0) / ShopDesignW, 1f);
                row.anchorMax = new Vector2((908f - ShopDesignX0) / ShopDesignW, 1f);
                row.offsetMin = new Vector2(0f, -(10f + i * (rowH + rowGap) + rowH));
                row.offsetMax = new Vector2(0f, -(10f + i * (rowH + rowGap)));
                SliceFixed(row.GetComponent<Image>(), rowH);

                RectTransform thumb = Img(row, "Thumb", PSprite("Shop/" + d.thumb + ".png"), Vector2.zero, Vector2.one, false);
                ShopRow(thumb, 45, 10, 240, 192);
                RectTransform pack = Img(thumb, "Pack", PSprite("Shop/" + d.pack + ".png"), new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
                TextMeshProUGUI nameText = ShopText(row, "Name", d.name, PurpleText, null, TextAlignmentOptions.MidlineLeft, 52f);
                ShopRow(nameText.rectTransform, 258, 18, 520, 82);
                RectTransform coin = Img(row, "Coin", PSprite("Shop/icon_coin.png"), Vector2.zero, Vector2.one);
                ShopRow(coin, 258, 80, 323, 145);
                TextMeshProUGUI amount = ShopText(row, "Amount", d.amount, PurpleText, null, TextAlignmentOptions.MidlineLeft, 48f);
                ShopRow(amount.rectTransform, 330, 82, 452, 145);
                string[] boosters = { d.b1, d.b2 };
                float[] sx0 = { 452, 550 }, sx1 = { 540, 640 };
                for (int s = 0; s < 2; s++)
                {
                    RectTransform slot = Img(row, "Slot" + (s + 1), PSprite("Shop/slot.png"), Vector2.zero, Vector2.one, false);
                    ShopRow(slot, sx0[s], 75, sx1[s], 185);
                    SliceFixed(slot.GetComponent<Image>(), 110f / 205f * rowH);
                    Img(slot, "Icon", PSprite("Shop/" + boosters[s] + ".png"), new Vector2(0.14f, 0.36f), new Vector2(0.86f, 0.94f));
                    ShopText(slot, "Count", "x1", PurpleText, null, TextAlignmentOptions.Center, 30f).rectTransform.anchorMax = new Vector2(1f, 0.38f);
                }
                RectTransform price = Img(row, "PriceButton", PSprite("Shop/btn_price.png"), Vector2.zero, Vector2.one, false);
                ShopRow(price, 670, 55, 893, 150);
                SliceFixed(price.GetComponent<Image>(), 95f / 205f * rowH);
                price.GetComponent<Image>().raycastTarget = true;
                Button pb = price.gameObject.AddComponent<Button>();
                pb.targetGraphic = price.GetComponent<Image>();
                price.gameObject.AddComponent<UiPressFeedback>();
                TextMeshProUGUI pt = ShopText(price, "Label", d.price, Color.white, GreenOutline, TextAlignmentOptions.Center, 60f);
                pt.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
                pt.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
                prices.Add(pb);
            }

            // Fixed header: SHOP plaque, close, coin balance.
            RectTransform plaque = Img(root, "TitlePlaque", PSprite("Shared/title_plaque.png"), Vector2.zero, Vector2.one, false);
            ShopTop(plaque, 230, 45, 708, 175);
            SliceFixed(plaque.GetComponent<Image>(), 130f * ShopScale);
            TextMeshProUGUI title = ShopText(root, "Title", "Shop", Color.white, PurpleOutline, TextAlignmentOptions.Center, 110f);
            title.fontStyle |= FontStyles.UpperCase;
            ShopTop(title.rectTransform, 300, 55, 640, 165);
            map["Title"] = title.rectTransform;
            // Not sliced: the coin and "+" are part of the bar's ends.
            RectTransform coinBar = Img(root, "CoinBar", PSprite("Shop/coin_bar.png"), Vector2.zero, Vector2.one, true);
            ShopTop(coinBar, 287, 193, 652, 283);
            coinBar.GetComponent<Image>().type = Image.Type.Simple;
            TextMeshProUGUI balance = ShopText(coinBar, "Balance", "0", PurpleText, null, TextAlignmentOptions.Center, 62f);
            balance.rectTransform.anchorMin = new Vector2(0.28f, 0.1f);
            balance.rectTransform.anchorMax = new Vector2(0.72f, 0.9f);
            balance.gameObject.AddComponent<CoinBalanceLabel>();
            RectTransform closeRect = Img(root, "close", PSprite("Shared/btn_close.png"), Vector2.zero, Vector2.one);
            ShopTop(closeRect, 808, 75, 910, 178);
            map["close"] = closeRect;

            Button close = RbClose(map);
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, title, null, null, close);
            RectTransform noticeAnchor = Img(root, "NoticeAnchor", null, new Vector2(0.12f, 0.085f), new Vector2(0.88f, 0.135f), false);
            AddUnavailableNotice(root, noticeAnchor, "The store is not available yet.", prices.ToArray());
            Object.DestroyImmediate(noticeAnchor.gameObject);
            AttachMotion(popupT);
            SerializedObject motion = new SerializedObject(popupT.GetComponent<PopupEntranceAnimation>());
            motion.FindProperty("horizontalMargin").floatValue = 0f;
            motion.FindProperty("verticalMargin").floatValue = 0f;
            motion.FindProperty("bottomReserve").floatValue = 0f;
            motion.FindProperty("startScale").floatValue = 0.97f;
            motion.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
