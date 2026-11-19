using System;
using System.Collections.Generic;
using System.IO;
using JigsawPuzzleGame.AppUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace JigsawPuzzleGame.EditorTools
{
    /// <summary>
    /// Builds popups from Codex's red/blue designs. Each design was sliced by Codex into text-free sprites plus a
    /// layout.json (rects normalized to the panel frame, origin bottom-left) in GUI/Popups/RB/&lt;Popup&gt;/.
    /// The generic builder places every element; the per-popup methods only wire buttons and live data.
    /// </summary>
    public static partial class ThemedPopupsBuilder
    {
        private const string RbRoot = ArtRoot + "/RB";
        private static readonly Color RbNavy = Hex("08145E");
        private const float FontScale = 1.45f;

        [Serializable]
        private class LayoutElement
        {
            public string id;
            public string kind;
            public float[] rect;
            public string sprite;
            public string text;
            public float size;
            public string face;
            public string outline;
            public string align;
        }

        [Serializable]
        private class LayoutDoc
        {
            public LayoutElement[] elements;
        }

        /// <summary>Clears the popup root and lays out every element of RB/&lt;popup&gt;/layout.json. Returns them by id.</summary>
        private static Dictionary<string, RectTransform> BuildFromLayout(Transform popupT, string popup, float maxHeight, float aspect = 0f)
        {
            string json = File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), RbRoot, popup, "layout.json"));
            LayoutDoc doc = JsonUtility.FromJson<LayoutDoc>(json);
            RectTransform root = PreparePopup(popupT, popup, out Frame _, RbSprite(popup + "/panel.png"), maxHeight, aspect);
            float width = root.rect.width;

            var map = new Dictionary<string, RectTransform> { ["panel"] = (RectTransform)root.Find("Panel") };
            foreach (LayoutElement e in doc.elements)
            {
                if (e.id == "panel" || e.rect == null || e.rect.Length != 4)
                    continue;
                Vector2 min = new Vector2(e.rect[0], e.rect[1]);
                Vector2 max = new Vector2(e.rect[2], e.rect[3]);
                if (e.kind == "text")
                {
                    Color? outline = string.IsNullOrEmpty(e.outline) ? (Color?)null : Hex(e.outline.TrimStart('#'));
                    // Codex's sizes measure cap height, so scale up; auto-size then keeps the text inside its rect.
                    TextMeshProUGUI t = Text(root, e.id, e.text, Mathf.Round(e.size * width * FontScale), Hex(e.face.TrimStart('#')),
                        outline, e.align == "left" ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center, min, max, true);
                    t.lineSpacing = -20f;
                    t.textWrappingMode = TextWrappingModes.NoWrap; // Codex gives the exact line breaks
                    map[e.id] = t.rectTransform;
                }
                else
                {
                    Sprite s = RbSprite(e.sprite);
                    RectTransform r = Img(root, e.id, s, min, max, s == null || s.border == Vector4.zero);
                    AutoSlice(r.GetComponent<Image>());
                    map[e.id] = r;
                }
            }
            return map;
        }

        private static Sprite RbSprite(string relative) => LoadSprite(RbRoot + "/" + relative);

        /// <summary>Turns a laid-out image into a button and moves its label text inside it (as "Label").</summary>
        private static Button RbButton(Dictionary<string, RectTransform> map, string imageId, string labelId = null)
        {
            RectTransform r = map[imageId];
            Image img = r.GetComponent<Image>();
            img.raycastTarget = true;
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            r.gameObject.AddComponent<UiPressFeedback>();
            if (labelId != null && map.TryGetValue(labelId, out RectTransform label))
            {
                // Fill the button's inner face (not the old popup-space anchors) so the label is always centred.
                label.SetParent(r, false);
                label.anchorMin = new Vector2(0.08f, 0.14f);
                label.anchorMax = new Vector2(0.92f, 0.86f);
                label.offsetMin = label.offsetMax = Vector2.zero;
                label.name = "Label";
            }
            return b;
        }

        /// <summary>Close button from the layout, kept on top of everything.</summary>
        private static Button RbClose(Dictionary<string, RectTransform> map)
        {
            // Keep the close button's right edge on the frame so it never leaves the screen on narrow phones.
            RectTransform r = map["close"];
            float over = r.anchorMax.x - 0.995f;
            if (over > 0f)
            {
                r.anchorMin -= new Vector2(over, 0f);
                r.anchorMax -= new Vector2(over, 0f);
            }
            Button close = RbButton(map, "close");
            close.transform.SetAsLastSibling();
            return close;
        }

        /// <summary>
        /// Codex's text rects hug each word, which caps auto-size. Re-fit a text to the inner area of the card/chip it
        /// sits on (fractions of that container), so it can reach the design's size.
        /// </summary>
        private static void FitTextTo(Dictionary<string, RectTransform> map, string textId, string containerId,
            float x0, float y0, float x1, float y1)
        {
            if (!Place(map, textId, containerId, x0, y0, x1, y1))
                return;
            TextMeshProUGUI tmp = map[textId].GetComponent<TextMeshProUGUI>();
            tmp.fontSizeMax = Mathf.Max(tmp.fontSizeMax, 120f);
            tmp.fontSize = tmp.fontSizeMax;
        }

        /// <summary>Re-anchors element <paramref name="id"/> to a sub-rect (fractions) of another element.</summary>
        private static bool Place(Dictionary<string, RectTransform> map, string id, string containerId,
            float x0, float y0, float x1, float y1)
        {
            if (!map.TryGetValue(id, out RectTransform t) || !map.TryGetValue(containerId, out RectTransform c))
                return false;
            Vector2 size = c.anchorMax - c.anchorMin;
            t.anchorMin = c.anchorMin + new Vector2(size.x * x0, size.y * y0);
            t.anchorMax = c.anchorMin + new Vector2(size.x * x1, size.y * y1);
            t.offsetMin = t.offsetMax = Vector2.zero;
            return true;
        }

        private static void SetMax(Dictionary<string, RectTransform> map, string id, float size)
        {
            TextMeshProUGUI t = RbText(map, id);
            if (t == null) return;
            t.fontSizeMax = size;
            t.fontSize = size;
        }

        private static TextMeshProUGUI RbText(Dictionary<string, RectTransform> map, string id) =>
            map.TryGetValue(id, out RectTransform r) ? r.GetComponent<TextMeshProUGUI>() : null;

        /// <summary>Honest "not available yet" toast for CTAs with no backend; sits over <paramref name="anchor"/>.</summary>
        private static void AddUnavailableNotice(RectTransform popup, RectTransform anchor, string message, params Button[] buttons)
        {
            RectTransform noticeBg = SlicedImage(popup, "UnavailableNotice", RbSprite("Shared/card_cream.png"),
                anchor.anchorMin - new Vector2(0.04f, 0.01f), anchor.anchorMax + new Vector2(0.04f, 0.01f));
            TextMeshProUGUI noticeText = Text(noticeBg, "Text", message, 34f, Hex("B03A1A"), null, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.9f), true);
            CanvasGroup group = noticeBg.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            foreach (Button b in buttons)
            {
                PopupUnavailableAction gate = b.gameObject.AddComponent<PopupUnavailableAction>();
                SerializedObject so = new SerializedObject(gate);
                so.FindProperty("notice").objectReferenceValue = group;
                so.FindProperty("noticeLabel").objectReferenceValue = noticeText;
                so.FindProperty("message").stringValue = message;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            noticeBg.gameObject.SetActive(false);
        }

        private static void WireSimpleView(Transform popupT, TextMeshProUGUI title, TextMeshProUGUI body, Button action, Button close)
        {
            SimplePopupView view = popupT.GetComponent<SimplePopupView>();
            if (view == null)
                return;
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("bodyLabel").objectReferenceValue = body;
            so.FindProperty("actionLabel").objectReferenceValue =
                action != null && action.transform.Find("Label") != null ? action.transform.Find("Label").GetComponent<TextMeshProUGUI>() : null;
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("actionButton").objectReferenceValue = action;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ demo-pixel placement
        // Every popup is laid out from its Codex demo image (916x1717): rects are given in demo pixels
        // (x left→right, y top→bottom) and converted to fractions of the demo's crimson frame.

        private static float dfX0, dfY0, dfX1, dfY1;

        private static void DemoFrame(float x0, float yTop, float x1, float yBottom)
        {
            dfX0 = x0; dfY0 = yTop; dfX1 = x1; dfY1 = yBottom;
        }

        private static Vector2 DN(float x, float y) =>
            new Vector2((x - dfX0) / (dfX1 - dfX0), (dfY1 - y) / (dfY1 - dfY0));

        private static void PD(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = DN(x0, y1);
            r.anchorMax = DN(x1, y0);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static void PD(Dictionary<string, RectTransform> map, string id, float x0, float y0, float x1, float y1)
        {
            if (map.TryGetValue(id, out RectTransform r)) PD(r, x0, y0, x1, y1);
        }

        /// <summary>Places a text on the demo box around its glyphs (padded for line height) and lets it auto-size to fill it.</summary>
        private static void TD(Dictionary<string, RectTransform> map, string id, float x0, float y0, float x1, float y1)
        {
            if (!map.TryGetValue(id, out RectTransform r)) return;
            // Baloo 2's line height is ~1.6 em, so auto-size only fills ~63% of a box with text; pad the glyph box so the
            // letters reach the demo's height (width still limits long strings).
            float pad = (y1 - y0) * 0.45f;
            PD(r, x0, y0 - pad, x1, y1 + pad);
            TextMeshProUGUI t = r.GetComponent<TextMeshProUGUI>();
            t.enableAutoSizing = true;
            t.fontSizeMin = 18f;
            t.fontSizeMax = 300f;
            t.fontSize = 300f;
        }

        /// <summary>Banner stretched to the demo's width; its ends are 9-sliced so they keep their shape.</summary>
        private static void StretchBanner(Dictionary<string, RectTransform> map, string id)
        {
            Image img = map[id].GetComponent<Image>();
            img.preserveAspect = false;
            AutoSlice(img);
        }

        /// <summary>Button label fills the button face; auto-size to the demo's large lettering.</summary>
        private static void BigLabel(Button b, float maxSize = 300f)
        {
            TextMeshProUGUI t = b.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            RectTransform r = t.rectTransform;
            r.anchorMin = new Vector2(0.07f, -0.12f); // taller than the face: Baloo's line height would shrink the glyphs
            r.anchorMax = new Vector2(0.93f, 1.12f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            t.enableAutoSizing = true;
            t.fontSizeMax = maxSize;
            t.fontSize = maxSize;
        }

        // ------------------------------------------------------------------ 1. Daily Challenge

        private static void BuildChallengeRB(Transform popupT)
        {
            if (popupT == null) return;
            var map = BuildFromLayout(popupT, "Challenge", 1460f, 1.55f);
            AutoSlice(map["panel"].GetComponent<Image>());
            DemoFrame(14, 157, 896, 1524);
            PD(map, "banner", 47, 193, 867, 403);
            StretchBanner(map, "banner");
            TD(map, "title", 146, 249, 773, 352);
            PD(map, "close", 764, 167, 871, 270);
            PD(map, "hero", 90, 382, 816, 858);
            PD(map, "objective_card", 94, 863, 820, 1086);
            TD(map, "objective", 146, 906, 773, 1022);
            RbText(map, "objective").lineSpacing = -24f;
            PD(map, "objective_divider", 210, 1034, 704, 1065);
            PD(map, "coin_chip", 99, 1116, 442, 1262);
            PD(map, "coin_icon", 129, 1137, 236, 1240);
            TD(map, "coin_reward", 249, 1150, 391, 1228);
            PD(map, "daily_chip", 459, 1116, 811, 1262);
            PD(map, "calendar_clock", 489, 1137, 610, 1240);
            TD(map, "daily_reward", 614, 1150, 790, 1228);
            foreach (string id in new[] { "coin_reward", "daily_reward" }) RbText(map, id).lineSpacing = -30f;
            PD(map, "play_button", 124, 1292, 790, 1460);

            Button play = RbButton(map, "play_button", "play");
            BigLabel(play);
            Button close = RbClose(map);
            map["title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, RbText(map, "title"), RbText(map, "objective"), play, close);
            AddUnavailableNotice((RectTransform)popupT, map["play_button"], "Challenges are coming soon!", play);
            AttachMotion(popupT);
        }

        // ------------------------------------------------------------------ 2. Piggy Bank

        private static void BuildPiggyRB(Transform popupT)
        {
            if (popupT == null) return;
            var map = BuildFromLayout(popupT, "PiggyBank", 1460f, 1.62f);
            AutoSlice(map["panel"].GetComponent<Image>());
            DemoFrame(30, 184, 881, 1563);
            PD(map, "banner", 64, 249, 850, 386);
            StretchBanner(map, "banner");
            TD(map, "title", 210, 262, 704, 340);
            PD(map, "close", 755, 185, 863, 288);
            PD(map, "hero", 142, 386, 760, 906);
            PD(map, "count_pill", 305, 931, 601, 1034);
            PD(map, "count_coin", 305, 931, 412, 1034);
            TD(map, "count", 446, 952, 549, 1013);
            PD(map, "progress_track", 107, 1052, 803, 1142);
            TD(map, "progress_label", 330, 1076, 580, 1118);
            PD(map, "progress_divider", 202, 1163, 717, 1176);
            PD(map, "small_pill", 348, 1150, 567, 1193);
            TD(map, "progress_numbers", 380, 1160, 535, 1185);
            TD(map, "description", 159, 1226, 755, 1310);
            RbText(map, "description").lineSpacing = -26f;
            PD(map, "break_button", 129, 1344, 786, 1502);
            // No piggy-bank savings system exists yet: the bar stays empty (fill hidden), matching "0" / "Empty".
            map["progress_fill"].gameObject.SetActive(false);

            Button breakButton = RbButton(map, "break_button", "break_label");
            BigLabel(breakButton);
            Button close = RbClose(map);
            map["title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, RbText(map, "title"), RbText(map, "description"), breakButton, close);
            AddUnavailableNotice((RectTransform)popupT, map["break_button"], "The piggy bank is coming soon!", breakButton);
            AttachMotion(popupT);
        }

        // ------------------------------------------------------------------ 3. Special Offers

        private static void BuildOffersRB(Transform popupT)
        {
            if (popupT == null) return;
            // Proportions and positions measured from Codex's Special Offers demo (designs/Offers.png): the frame is
            // 1 : 1.70, the character fills the whole top area, cards / price / ribbon take the demo's share.
            var map = BuildFromLayout(popupT, "Offers", 1500f, 1.70f);
            AutoSlice(map["panel"].GetComponent<Image>()); // 9-sliced so the taller frame keeps its corners

            // Close: the demo's small red disc on the frame's top-right corner (Codex's rect was ~1.8x too big).
            Place(map, "close", "panel", 0.878f, 0.922f, 0.995f, 0.99f);

            // Character: full-bleed shop scene (frame removed) from under the title banner down to the cards.
            Image hero = map["hero"].GetComponent<Image>();
            hero.sprite = RbSprite("Offers/hero_fill.png");
            hero.preserveAspect = false;
            Place(map, "hero", "panel", 0.035f, 0.535f, 0.965f, 0.862f);
            map["hero"].SetSiblingIndex(1); // behind the title banner, above the panel body
            Place(map, "titleBanner", "panel", 0.03f, 0.8f, 0.97f, 1.045f);
            FitTextTo(map, "title", "panel", 0.1f, 0.855f, 0.9f, 0.945f);
            SetMax(map, "title", 112f);

            // Two tall cards with big centred pictures and a centred "+".
            Place(map, "leftCard", "panel", 0.073f, 0.238f, 0.468f, 0.511f);
            Place(map, "rightCard", "panel", 0.532f, 0.238f, 0.926f, 0.511f);
            Place(map, "coins", "panel", 0.11f, 0.355f, 0.43f, 0.5f);
            Place(map, "noAds", "panel", 0.6f, 0.352f, 0.858f, 0.505f);
            Place(map, "plus", "panel", 0.452f, 0.38f, 0.548f, 0.442f);
            map["plus"].SetAsLastSibling();
            RbText(map, "coinBody").text = "Fill up your purse"; // wording from the design image
            FitTextTo(map, "coinTitle", "panel", 0.078f, 0.306f, 0.463f, 0.358f);
            FitTextTo(map, "coinBody", "panel", 0.078f, 0.268f, 0.463f, 0.306f);
            FitTextTo(map, "adsTitle", "panel", 0.537f, 0.306f, 0.921f, 0.358f);
            FitTextTo(map, "adsBody", "panel", 0.537f, 0.24f, 0.921f, 0.308f);
            SetMax(map, "coinTitle", 64f); SetMax(map, "adsTitle", 64f);
            SetMax(map, "coinBody", 42f); SetMax(map, "adsBody", 42f);
            RbText(map, "adsBody").lineSpacing = -34f;
            RbText(map, "adsBody").textWrappingMode = TextWrappingModes.Normal;

            // Wide, tall price button and the ribbon at the bottom edge.
            Place(map, "priceButton", "panel", 0.111f, 0.1f, 0.883f, 0.218f);
            Place(map, "ribbon", "panel", 0.135f, 0.01f, 0.866f, 0.092f);
            FitTextTo(map, "ribbonText", "panel", 0.235f, 0.026f, 0.765f, 0.076f); // stay on the flat band, off the folds
            SetMax(map, "ribbonText", 50f);
            AutoSlice(map["priceButton"].GetComponent<Image>());

            // The two cards keep the old Offers behaviour: they open the Coin Packs (Shop) and No Ads popups.
            Button coins = RbButton(map, "leftCard");
            Button noAds = RbButton(map, "rightCard");
            Button price = RbButton(map, "priceButton", "price");
            TextMeshProUGUI priceLabel = map["priceButton"].Find("Label").GetComponent<TextMeshProUGUI>();
            priceLabel.fontSizeMax = 100f;
            priceLabel.fontSize = 100f;
            Button close = RbClose(map);
            map["title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();

            OffersPopupView view = popupT.GetComponent<OffersPopupView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("coinPacksButton").objectReferenceValue = coins;
            so.FindProperty("noAdsButton").objectReferenceValue = noAds;
            so.FindProperty("vipButton").objectReferenceValue = null; // the new design has no VIP row
            so.ApplyModifiedPropertiesWithoutUndo();
            AddUnavailableNotice((RectTransform)popupT, map["priceButton"], "The store is not available yet.", price);
            AttachMotion(popupT);
        }

        // ------------------------------------------------------------------ 4. Daily Reward

        private static void BuildDailyRewardRB(Transform popupT)
        {
            if (popupT == null) return;
            var map = BuildFromLayout(popupT, "DailyReward", 1500f, 1.81f);
            AutoSlice(map["panel"].GetComponent<Image>());
            DemoFrame(47, 123, 865, 1603);
            Color navy = RbNavy;

            // Character fills the top area (frameless crop), tucked under the title banner like the demo.
            Image hero = map["hero"].GetComponent<Image>();
            hero.sprite = RbSprite("DailyReward/hero_fill.png");
            hero.preserveAspect = false;
            PD(map, "hero", 88, 226, 830, 545);
            map["hero"].SetSiblingIndex(1);
            PD(map, "banner", 112, 82, 786, 258);
            TD(map, "title", 215, 122, 713, 200);
            PD(map, "close", 768, 103, 867, 202);
            PD(map, "subtitle", 124, 515, 790, 592);
            StretchBanner(map, "subtitle");
            TD(map, "subtitleText", 172, 532, 743, 568);
            map["subtitle"].SetSiblingIndex(map["hero"].GetSiblingIndex() + 1);
            map["subtitleText"].SetSiblingIndex(map["subtitle"].GetSiblingIndex() + 1);

            float[] colX0 = { 107, 464 }, colX1 = { 451, 807 };
            float[] rowY0 = { 610, 781, 957 }, rowY1 = { 768, 944, 1125 };
            var tiles = new List<(Image bg, TextMeshProUGUI day, TextMeshProUGUI amount, GameObject icon, GameObject mark, GameObject tag)>();
            for (int i = 1; i <= 6; i++)
            {
                int row = (i - 1) / 2, col = (i - 1) % 2;
                RectTransform tile = map["day" + i];
                PD(tile, colX0[col], rowY0[row], colX1[col], rowY1[row]);
                tile.GetComponent<Image>().preserveAspect = false;
                // Sprites, labels and amounts are set at runtime by DailyRewardPopupView from the saved state.
                RectTransform tag = Img(tile, "TodayTag", RbSprite("DailyReward/today_tag.png"), new Vector2(0.2f, 0.66f), new Vector2(0.8f, 1.04f), false);
                TextMeshProUGUI day = Text(tile, "Label", "Day " + i, 120f, navy, null, TextAlignmentOptions.Center,
                    new Vector2(0.1f, 0.6f), new Vector2(0.9f, 1.08f), true);
                RectTransform coins = Img(tile, "Coins", RbSprite("DailyReward/coins_small.png"), new Vector2(0.14f, 0.06f), new Vector2(0.5f, 0.64f));
                TextMeshProUGUI amount = Text(tile, "Amount", "0", 160f, navy, null, TextAlignmentOptions.MidlineLeft,
                    new Vector2(0.53f, -0.06f), new Vector2(0.97f, 0.72f), true);
                day.textWrappingMode = amount.textWrappingMode = TextWrappingModes.NoWrap;
                tag.gameObject.SetActive(false);
                tiles.Add((tile.GetComponent<Image>(), day, amount, coins.gameObject, null, tag.gameObject));
            }

            // Day 7: big cobalt Mega Gift panel with its crowned tag.
            PD(map, "day7Panel", 107, 1185, 807, 1417);
            PD(map, "day7Tag", 343, 1125, 571, 1236);
            PD(map, "gift", 163, 1215, 352, 1395);
            TD(map, "day7Copy", 373, 1285, 777, 1337);
            RbText(map, "day7Copy").textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI day7Label = Text(map["day7Tag"], "Label", "Day 7", 120f, Color.white, Hex("07135F"), TextAlignmentOptions.Center,
                new Vector2(0.14f, -0.08f), new Vector2(0.86f, 0.56f), true);
            RectTransform check = Img(map["day7Panel"], "ClaimedMark", Shared("icon_check"), new Vector2(0.86f, 0.25f), new Vector2(0.97f, 0.75f));
            check.gameObject.SetActive(false);
            tiles.Add((map["day7Panel"].GetComponent<Image>(), day7Label, RbText(map, "day7Copy"), map["gift"].gameObject, check.gameObject, null));
            map["gift"].SetAsLastSibling();
            map["day7Copy"].SetAsLastSibling();
            map["day7Tag"].SetAsLastSibling();

            PD(map, "claim", 210, 1434, 700, 1567);
            Button claim = RbButton(map, "claim", "claimText");
            BigLabel(claim);
            Button close = RbClose(map);
            map["title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, RbText(map, "title"), RbText(map, "subtitleText"), claim, close);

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
                d.FindPropertyRelative("todayTag").objectReferenceValue = tiles[i].tag;
            }
            so.FindProperty("normalSprite").objectReferenceValue = RbSprite("DailyReward/day_tile.png");
            so.FindProperty("todaySprite").objectReferenceValue = RbSprite("DailyReward/day_tile_today.png");
            so.FindProperty("claimedSprite").objectReferenceValue = RbSprite("DailyReward/day_tile_claimed.png");
            so.FindProperty("claimButton").objectReferenceValue = claim;
            so.FindProperty("claimLabel").objectReferenceValue = claim.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            so.FindProperty("dayTextColor").colorValue = navy;
            so.FindProperty("todayTextColor").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();
            AttachMotion(popupT);
        }

        // ------------------------------------------------------------------ 5. VIP Club

        private static void BuildVipRB(Transform popupT)
        {
            if (popupT == null) return;
            var map = BuildFromLayout(popupT, "Vip", 1500f, 1.71f);
            AutoSlice(map["panel"].GetComponent<Image>());
            DemoFrame(31, 143, 882, 1598);
            PD(map, "title_banner", 116, 103, 803, 369);
            TD(map, "title", 228, 225, 687, 315);
            PD(map, "close", 747, 155, 850, 258);
            PD(map, "hero_crown", 232, 343, 687, 738);
            TD(map, "tagline", 133, 752, 781, 802);
            float[] rowY0 = { 828, 962, 1095, 1228 }, rowY1 = { 944, 1077, 1210, 1344 };
            for (int i = 1; i <= 4; i++)
            {
                PD(map, "perk_row_" + i, 120, rowY0[i - 1], 794, rowY1[i - 1]);
                PD(map, "perk_medal_" + i, 159, rowY0[i - 1] + 8, 270, rowY1[i - 1] - 8);
                TD(map, "perk_text_" + i, 300, rowY0[i - 1] + 34, 773, rowY1[i - 1] - 34);
                RbText(map, "perk_text_" + i).alignment = TextAlignmentOptions.MidlineLeft;
            }
            PD(map, "cta", 116, 1374, 798, 1537);
            Button cta = RbButton(map, "cta", "cta_text");
            BigLabel(cta);
            Button close = RbClose(map);
            map["title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();
            WireSimpleView(popupT, RbText(map, "title"), RbText(map, "tagline"), cta, close);
            AddUnavailableNotice((RectTransform)popupT, map["cta"], "The store is not available yet.", cta);
            AttachMotion(popupT);
        }

        // ------------------------------------------------------------------ 6. Shop (the CoinPacks popup)

        private static readonly string[] ShopPacks =
        {
            "pack_small_bag", "pack_coin_bucket", "pack_green_bag", "pack_chest", "pack_mega_chest", "pack_ultra_chest"
        };

        private static readonly string[] ShopBoosters =
        {
            "hammer", "rocket", "rainbow_ball", "bomb", "hammer_2", "rainbow_rocket",
            "bomb_2", "rainbow_ball_2", "rocket_2", "disco_ball", "rainbow_ball_3", "bomb_3"
        };

        private static void BuildShopRB(Transform popupT)
        {
            if (popupT == null) return;
            var map = BuildFromLayout(popupT, "Shop", 1700f, 1.784f);
            AutoSlice(map["panel"].GetComponent<Image>());
            RectTransform popup = (RectTransform)popupT;
            DemoFrame(3, 0, 915, 1627);

            // Header: coin counter (left), "Shop" (centre), close (right).
            PD(map, "header", 0, 0, 916, 202);
            StretchBanner(map, "header");
            PD(map, "coin_pill", 26, 64, 227, 124);
            TD(map, "balance", 100, 76, 168, 112);
            TD(map, "title", 339, 48, 579, 140);
            PD(map, "close", 798, 30, 901, 129);

            float[] top = { 223, 476, 725, 974, 1219, 1455 };
            for (int i = 1; i <= 6; i++)
            {
                float t = top[i - 1], h = i == 6 ? 240f : 232f;
                PD(map, "pack_card_" + i, 21, t, 893, t + h);
                PD(map, ShopPacks[i - 1], 43, t + 18, 275, t + h - 18);
                PD(map, "pack_ribbon_" + i, 292, t + 4, 618, t + 73);
                TD(map, "name_" + i, 335, t + 16, 575, t + 58);
                RectTransform star = i == 1 ? map["star_coin"] : Img(popup, "star_coin_" + i, RbSprite("Shop/icon_star_coin.png"), Vector2.zero, Vector2.one);
                PD(star, 343, t + 74, 391, t + 112);
                TD(map, "coins_" + i, 397, t + 78, 600, t + 108);
                RbText(map, "coins_" + i).alignment = TextAlignmentOptions.MidlineLeft;
                star.SetSiblingIndex(map["coins_" + i].GetSiblingIndex());

                // Two booster tiles with "x1".
                float[] sx0 = { 311, 464 }, sx1 = { 448, 610 };
                for (int s = 0; s < 2; s++)
                {
                    RectTransform icon = map[ShopBoosters[(i - 1) * 2 + s]];
                    RectTransform slot = Img(popup, icon.name + "_slot", RbSprite("Shop/item_slot.png"), Vector2.zero, Vector2.one, false);
                    PD(slot, sx0[s], t + 114, sx1[s], t + h - 20);
                    slot.SetSiblingIndex(icon.GetSiblingIndex());
                    icon.SetParent(slot, false);
                    icon.anchorMin = new Vector2(0.06f, 0.1f);
                    icon.anchorMax = new Vector2(0.66f, 0.92f);
                    icon.offsetMin = icon.offsetMax = Vector2.zero;
                    Text(slot, "Count", "x1", 60f, Hex("3B170C"), Color.white, TextAlignmentOptions.BottomRight,
                        new Vector2(0.48f, -0.04f), new Vector2(0.98f, 0.56f), true);
                }
                PD(map, "price_btn_" + i, 657, t + 73, 876, t + 159);
            }

            map["balance"].gameObject.AddComponent<CoinBalanceLabel>();
            var prices = new List<Button>();
            for (int i = 1; i <= 6; i++)
            {
                Button b = RbButton(map, "price_btn_" + i, "price_" + i);
                BigLabel(b, 66f); // one size for all six, as in the demo
                prices.Add(b);
            }
            Button close = RbClose(map);
            map["title"].SetAsLastSibling();
            close.transform.SetAsLastSibling();

            MakeShopFullScreen(popup, map);

            WireSimpleView(popupT, RbText(map, "title"), null, null, close);
            // Notice sits just above the bottom banner-ad strip.
            RectTransform noticeAnchor = Img(popup, "NoticeAnchor", null, new Vector2(0.12f, 0.085f), new Vector2(0.88f, 0.135f), false);
            AddUnavailableNotice(popup, noticeAnchor, "The store is not available yet.", prices.ToArray());
            Object.DestroyImmediate(noticeAnchor.gameObject);
            AttachMotion(popupT);
            // Full screen: no fit-to-screen margins, and only a light zoom on entry.
            SerializedObject motion = new SerializedObject(popupT.GetComponent<PopupEntranceAnimation>());
            motion.FindProperty("horizontalMargin").floatValue = 0f;
            motion.FindProperty("verticalMargin").floatValue = 0f;
            motion.FindProperty("bottomReserve").floatValue = 0f;
            motion.FindProperty("startScale").floatValue = 0.97f;
            motion.ApplyModifiedPropertiesWithoutUndo();
        }

        private const float ShopHeaderHeight = 250f;
        private const float ShopRowHeight = 300f;
        private const float ShopRowGap = 18f;
        private const float ShopBannerReserve = 110f; // bottom strip kept free for the banner ad

        /// <summary>
        /// Turns the demo-laid-out Shop into a full-screen screen: fills the safe area with a cream background, keeps a
        /// full-width header (coins, title, close) on top, and moves the six pack rows into a vertical scroll list.
        /// </summary>
        private static void MakeShopFullScreen(RectTransform root, Dictionary<string, RectTransform> map)
        {
            // Regroup the header and each row into containers, keeping every element's position inside its group.
            RectTransform header = Group(root, "HeaderBar", map["header"], map["header"], map["coin_pill"], map["balance"], map["title"], map["close"]);
            var rows = new List<RectTransform>();
            for (int i = 1; i <= 6; i++)
            {
                var parts = new List<RectTransform>
                {
                    map["pack_card_" + i], map[ShopPacks[i - 1]], map["pack_ribbon_" + i], map["name_" + i],
                    i == 1 ? map["star_coin"] : (RectTransform)root.Find("star_coin_" + i), map["coins_" + i], map["price_btn_" + i],
                    (RectTransform)root.Find(ShopBoosters[(i - 1) * 2] + "_slot"),
                    (RectTransform)root.Find(ShopBoosters[(i - 1) * 2 + 1] + "_slot")
                };
                rows.Add(Group(root, "PackRow" + i, map["pack_card_" + i], parts.ToArray()));
            }

            // The root fills the safe area and is the opaque cream background (no floating frame, no dimmed home).
            Object.DestroyImmediate(map["panel"].gameObject);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.anchoredPosition = Vector2.zero;
            Image bg = root.GetComponent<Image>();
            bg.color = new Color32(249, 236, 209, 255);
            bg.raycastTarget = true;

            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = header.offsetMax = Vector2.zero;
            header.sizeDelta = new Vector2(0f, ShopHeaderHeight);
            header.anchoredPosition = Vector2.zero;

            // Scroll list between the header and the banner-ad strip.
            RectTransform scroll = Img(root, "PackList", null, Vector2.zero, Vector2.one, false);
            scroll.offsetMin = new Vector2(0f, ShopBannerReserve);
            scroll.offsetMax = new Vector2(0f, -ShopHeaderHeight + 6f);
            RectTransform viewport = Img(scroll, "Viewport", null, Vector2.zero, Vector2.one, false);
            Image viewportHit = viewport.gameObject.AddComponent<Image>();
            viewportHit.color = new Color(1f, 1f, 1f, 0f); // drag target
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Img(viewport, "Content", null, new Vector2(0f, 1f), Vector2.one, false);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            content.sizeDelta = new Vector2(0f, rows.Count * (ShopRowHeight + ShopRowGap) + ShopRowGap);
            content.anchoredPosition = Vector2.zero;
            ScrollRect sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 30f;
            sr.viewport = viewport;
            sr.content = content;

            for (int i = 0; i < rows.Count; i++)
            {
                RectTransform row = rows[i];
                row.SetParent(content, false);
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = Vector2.one;
                row.pivot = new Vector2(0.5f, 1f);
                row.offsetMin = new Vector2(24f, -ShopRowHeight);
                row.offsetMax = new Vector2(-24f, 0f);
                row.anchoredPosition = new Vector2(0f, -(ShopRowGap + i * (ShopRowHeight + ShopRowGap)));
            }
            header.SetAsLastSibling(); // header draws over rows scrolling beneath it
        }

        /// <summary>Creates a container with the frame's anchors and moves the parts into it, keeping their placement.</summary>
        private static RectTransform Group(RectTransform root, string name, RectTransform frame, params RectTransform[] parts)
        {
            RectTransform g = Img(root, name, null, frame.anchorMin, frame.anchorMax, false);
            g.SetSiblingIndex(frame.GetSiblingIndex());
            Vector2 min = frame.anchorMin, size = frame.anchorMax - frame.anchorMin;
            var ordered = new List<RectTransform>(parts);
            ordered.RemoveAll(p => p == null);
            ordered.Sort((x, y) => x.GetSiblingIndex().CompareTo(y.GetSiblingIndex()));
            foreach (RectTransform p in ordered)
            {
                Vector2 aMin = new Vector2((p.anchorMin.x - min.x) / size.x, (p.anchorMin.y - min.y) / size.y);
                Vector2 aMax = new Vector2((p.anchorMax.x - min.x) / size.x, (p.anchorMax.y - min.y) / size.y);
                p.SetParent(g, false);
                p.anchorMin = aMin;
                p.anchorMax = aMax;
                p.offsetMin = p.offsetMax = Vector2.zero;
            }
            return g;
        }

        // ------------------------------------------------------------------ imports

        // 9-slice borders for stretchable RB sprites, derived from the sprite size (rounded pills/cards/bars).
        private static readonly HashSet<string> RbSliced = new HashSet<string>
        {
            "card_cream", "chip_cobalt", "row_cream", "btn_green_big", "count_pill", "progress_track", "progress_fill",
            "small_pill", "pack_card", "btn_price", "offer_card", "day7_panel"
        };

        private static Vector4 RbBorder(TextureImporter ti, string path)
        {
            string rel = path.Replace(Path.DirectorySeparatorChar, '/');
            if (rel.EndsWith("/Challenge/banner.png") || rel.EndsWith("/PiggyBank/banner.png") || rel.EndsWith("/Shop/header.png") || rel.EndsWith("/DailyReward/subtitle_scroll.png"))
                return new Vector4(200, 0, 200, 0); // ends keep their shape, the plain middle stretches
            if (Path.GetFileName(path) == "panel.png")
                return new Vector4(140, 170, 140, 170); // frame corners + studs; lets each frame take its demo's aspect
            if (!RbSliced.Contains(Path.GetFileNameWithoutExtension(path)))
                return Vector4.zero;
            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            float bx = Mathf.Min(Mathf.Min(w, h) * 0.45f, w * 0.3f);
            float by = Mathf.Min(Mathf.Min(w, h) * 0.4f, h * 0.45f);
            return new Vector4(Mathf.Round(bx), Mathf.Round(by), Mathf.Round(bx), Mathf.Round(by));
        }
    }
}
