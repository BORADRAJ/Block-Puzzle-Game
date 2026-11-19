using System.Collections.Generic;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.EditorTools
{
    /// <summary>
    /// Shop as a bottom-nav tab screen (ShopScreen in AppShell), laid out from the Shop tab design (877 px wide):
    /// full-width SHOP bar, coin balance, six pack rows; the nav stays visible below. The full-screen CoinPacks popup
    /// (opened from "+" buttons elsewhere) is built separately by BuildShopPurple and keeps its close button.
    /// </summary>
    public static partial class ThemedPopupsBuilder
    {
        private const float TabShopW = 877f;           // design width
        private const float TabShopUnits = 1080f / TabShopW; // canvas units per design px (AppShell canvas is 1080 wide)
        private const float TabShopNavReserve = 410f;  // the bottom nav (and its lifted tab) sits under this line

        /// <summary>Places r inside its parent from design pixels: x as fractions of the width, y in px from the top.</summary>
        private static void TabShopTop(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0 / TabShopW, 1f);
            r.anchorMax = new Vector2(x1 / TabShopW, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(0f, -y1 * TabShopUnits);
            r.offsetMax = new Vector2(0f, -y0 * TabShopUnits);
        }

        /// <summary>Places r inside a pack row from row pixels (row = 850 x 205 design px).</summary>
        private static void TabShopRow(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0 / 850f, 1f - y1 / 205f);
            r.anchorMax = new Vector2(x1 / 850f, 1f - y0 / 205f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static void BuildShopTabPurple(Transform shopScreen)
        {
            if (shopScreen == null) return;
            for (int i = shopScreen.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(shopScreen.GetChild(i).gameObject);
            Image screenBg = shopScreen.GetComponent<Image>();
            if (screenBg != null)
            {
                screenBg.sprite = null;
                screenBg.color = new Color32(254, 243, 228, 255);
            }
            RectTransform screen = (RectTransform)shopScreen;

            // Everything lives above the bottom nav.
            RectTransform area = Img(screen, "ShopArea", null, Vector2.zero, Vector2.one, false);
            area.offsetMin = new Vector2(0f, TabShopNavReserve);
            area.offsetMax = new Vector2(0f, -30f);

            // Header: full-width purple bar with SHOP, then the coin balance.
            RectTransform bar = Img(area, "HeaderBar", PSprite("Shop/header_bar.png"), Vector2.zero, Vector2.one, false);
            TabShopTop(bar, 20, 18, 857, 133);
            SliceFixed(bar.GetComponent<Image>(), 115f * TabShopUnits);
            TextMeshProUGUI title = ShopText(bar, "Title", "Shop", Color.white, PurpleOutline, TextAlignmentOptions.Center, 150f);
            title.fontStyle |= FontStyles.UpperCase;
            title.rectTransform.anchorMin = new Vector2(0.15f, -0.12f);
            title.rectTransform.anchorMax = new Vector2(0.85f, 1.12f);

            RectTransform coinBar = Img(area, "CoinBar", PSprite("Shop/coin_bar.png"), Vector2.zero, Vector2.one, true);
            TabShopTop(coinBar, 248, 158, 628, 252);
            coinBar.GetComponent<Image>().type = Image.Type.Simple; // coin and "+" are the bar's ends
            TextMeshProUGUI balance = ShopText(coinBar, "Balance", "0", PurpleText, null, TextAlignmentOptions.Center, 66f);
            balance.rectTransform.anchorMin = new Vector2(0.28f, 0.1f);
            balance.rectTransform.anchorMax = new Vector2(0.72f, 0.9f);
            balance.gameObject.AddComponent<CoinBalanceLabel>();

            // Pack list (scrolls when the screen is shorter than the six rows).
            const float listTop = 272f;
            const float rowPx = 205f, gapPx = 12f;
            float rowH = rowPx * TabShopUnits, gap = gapPx * TabShopUnits;
            RectTransform scroll = Img(area, "PackList", null, Vector2.zero, Vector2.one, false);
            scroll.offsetMin = Vector2.zero;
            scroll.offsetMax = new Vector2(0f, -listTop * TabShopUnits);
            RectTransform viewport = Img(scroll, "Viewport", null, Vector2.zero, Vector2.one, false);
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Img(viewport, "Content", null, new Vector2(0f, 1f), Vector2.one, false);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            content.sizeDelta = new Vector2(0f, PurpleShopRows.Length * (rowH + gap) + 16f);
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
                row.anchorMin = new Vector2(13f / TabShopW, 1f);
                row.anchorMax = new Vector2(863f / TabShopW, 1f);
                row.offsetMin = new Vector2(0f, -(6f + i * (rowH + gap) + rowH));
                row.offsetMax = new Vector2(0f, -(6f + i * (rowH + gap)));
                SliceFixed(row.GetComponent<Image>(), rowH);

                RectTransform thumb = Img(row, "Thumb", PSprite("Shop/" + d.thumb + ".png"), Vector2.zero, Vector2.one, false);
                TabShopRow(thumb, 12, 10, 202, 188);
                Img(thumb, "Pack", PSprite("Shop/" + d.pack + ".png"), new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));

                TextMeshProUGUI nameText = ShopText(row, "Name", d.name, PurpleText, null, TextAlignmentOptions.MidlineLeft, 76f);
                TabShopRow(nameText.rectTransform, 218, 12, 470, 88);
                RectTransform coin = Img(row, "Coin", PSprite("Shop/icon_coin.png"), Vector2.zero, Vector2.one);
                TabShopRow(coin, 214, 84, 284, 154);
                TextMeshProUGUI amount = ShopText(row, "Amount", d.amount, PurpleText, null, TextAlignmentOptions.MidlineLeft, 66f);
                TabShopRow(amount.rectTransform, 290, 82, 408, 156);

                string[] boosters = { d.b1, d.b2 };
                float[] sx0 = { 410, 503 }, sx1 = { 494, 590 };
                for (int s = 0; s < 2; s++)
                {
                    RectTransform slot = Img(row, "Slot" + (s + 1), PSprite("Shop/slot.png"), Vector2.zero, Vector2.one, false);
                    TabShopRow(slot, sx0[s], 76, sx1[s], 180);
                    SliceFixed(slot.GetComponent<Image>(), 104f * TabShopUnits);
                    Img(slot, "Icon", PSprite("Shop/" + boosters[s] + ".png"), new Vector2(0.12f, 0.36f), new Vector2(0.88f, 0.95f));
                    ShopText(slot, "Count", "x1", PurpleText, null, TextAlignmentOptions.Center, 40f).rectTransform.anchorMax = new Vector2(1f, 0.38f);
                }

                RectTransform price = Img(row, "PriceButton", PSprite("Shop/btn_price.png"), Vector2.zero, Vector2.one, false);
                TabShopRow(price, 620, 52, 838, 148);
                SliceFixed(price.GetComponent<Image>(), 96f * TabShopUnits);
                price.GetComponent<Image>().raycastTarget = true;
                Button pb = price.gameObject.AddComponent<Button>();
                pb.targetGraphic = price.GetComponent<Image>();
                price.gameObject.AddComponent<UiPressFeedback>();
                TextMeshProUGUI pt = ShopText(price, "Label", d.price, Color.white, GreenOutline, TextAlignmentOptions.Center, 62f);
                pt.rectTransform.anchorMin = new Vector2(0.07f, 0.1f);
                pt.rectTransform.anchorMax = new Vector2(0.93f, 0.9f);
                prices.Add(pb);
            }

            // Honest notice for the price buttons (no store backend yet), shown just above the nav.
            RectTransform noticeAnchor = Img(area, "NoticeAnchor", null, new Vector2(0.12f, 0.01f), new Vector2(0.88f, 0.07f), false);
            AddUnavailableNotice(area, noticeAnchor, "The store is not available yet.", prices.ToArray());
            Object.DestroyImmediate(noticeAnchor.gameObject);
        }

        /// <summary>Shop tab switches to the Shop tab screen like the other tabs (it used to open the CoinPacks popup).</summary>
        private static void WireShopTabToScreen(Transform shellRoot)
        {
            Transform tab = FindDeep(shellRoot, "ShopTab");
            TabManager tabs = shellRoot.GetComponentInChildren<TabManager>(true);
            if (tab == null || tabs == null) return;
            Button b = tab.GetComponent<Button>();
            if (b == null) return;
            foreach (OpenPopupOnClick open in tab.GetComponents<OpenPopupOnClick>())
                Object.DestroyImmediate(open);
            for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                if (b.onClick.GetPersistentMethodName(i) == "ClickButton")
                    UnityEventTools.RemovePersistentListener(b.onClick, i);
            UnityEventTools.AddIntPersistentListener(b.onClick, tabs.ClickButton, 0);
        }
    }
}
