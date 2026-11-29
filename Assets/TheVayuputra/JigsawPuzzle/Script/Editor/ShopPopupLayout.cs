// One shared Shop popup (coin packs), opened by the coin label, its "+" button and the Shop tab:
//  - no coin label / "+" inside the popup (the balance is already shown in the top bar);
//  - the pack list starts right under the title, runs to the panel's bottom edge and scrolls vertically;
//  - the popup sits between the top bar and the bottom nav and drops down into place when it opens.
// Purchase rows and buttons are untouched. Safe to run more than once.
using JigsawPuzzleGame.AppUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

internal static class ShopPopupLayout
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string RoundRect = "Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/ui_round_rect.png";

    private const float TopGap = 150f;     // below the coin / settings top bar
    private const float BottomGap = 262f;  // above the bottom navigation bar
    private const float ListTop = 172f;    // just under the title plaque
    private const float ListBottom = 30f;
    private const float BottomPadding = 40f; // space below the last card when scrolled to the end
    private const float BarWidth = 16f;

    [MenuItem("Tools/Jigsaw/Apply Shared Shop Popup Layout")]
    public static void Apply()
    {
        var log = new System.Text.StringBuilder();
        GameObject root = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            RectTransform popup = (RectTransform)root.transform.Find("SafeArea/PopupOverlay/CoinPacksPopup");

            popup.anchorMin = Vector2.zero;
            popup.anchorMax = Vector2.one;
            popup.offsetMin = new Vector2(0f, BottomGap);
            popup.offsetMax = new Vector2(0f, -TopGap);

            var motion = new SerializedObject(popup.GetComponent<PopupEntranceAnimation>());
            motion.FindProperty("horizontalMargin").floatValue = 24f;
            motion.FindProperty("verticalMargin").floatValue = 0f;
            motion.FindProperty("bottomReserve").floatValue = 0f;
            motion.FindProperty("dropDistance").floatValue = 140f;
            motion.ApplyModifiedPropertiesWithoutUndo();

            Transform coinBar = popup.Find("CoinBar");
            if (coinBar != null)
            {
                coinBar.gameObject.SetActive(false); // kept (not deleted) so nothing that references it breaks
                log.AppendLine("Coin label and + hidden in the popup");
            }

            RectTransform list = (RectTransform)popup.Find("PackList");
            list.offsetMin = new Vector2(18f, ListBottom);
            list.offsetMax = new Vector2(-18f, -ListTop);

            // The shop has more rows than fit (coin packs + Hint packs): the list scrolls vertically.
            ScrollRect scroll = list.GetComponent<ScrollRect>();
            if (scroll == null)
                scroll = list.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = list.Find("Viewport") as RectTransform;
            if (viewport == null)
            {
                log.AppendLine("Shop list viewport not found");
                PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
                return;
            }
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = new Vector2(-(BarWidth + 8f), 0f);

            // Content height = exactly the rows it holds, so the last row can always scroll fully into view.
            RectTransform content = viewport.Find("Content") as RectTransform;
            if (content == null)
            {
                log.AppendLine("Shop list content not found");
                PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
                return;
            }
            float bottom = 0f;
            foreach (RectTransform row in content)
                if (row.gameObject.activeSelf)
                    bottom = Mathf.Max(bottom, -(row.anchoredPosition.y - row.rect.height * row.pivot.y));
            if (bottom > 0f)
                content.sizeDelta = new Vector2(content.sizeDelta.x, bottom + BottomPadding); // room under the last card
            log.AppendLine("Content height " + content.sizeDelta.y + " for " + content.childCount + " rows");

            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            scroll.enabled = true;
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 40f;
            scroll.verticalScrollbar = EnsureScrollbar(list);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 8f;
            if (viewport.GetComponent<RectMask2D>() == null)
                viewport.gameObject.AddComponent<RectMask2D>();
            Image catcher = viewport.GetComponent<Image>(); // drags anywhere on the list scroll it
            if (catcher != null)
                catcher.raycastTarget = true;
            log.AppendLine("Pack list scrolls (" + content.sizeDelta.y + " of content)");

            // A tap on a card or the panel must not reach the dim backdrop (which closes the popup on tap).
            foreach (Transform surface in new[] { list, popup.Find("Panel") })
                if (surface != null && surface.GetComponent<PopupTapAbsorber>() == null)
                    surface.gameObject.AddComponent<PopupTapAbsorber>();

            PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("[ShopPopupLayout]\n" + log);
    }

    private static Scrollbar EnsureScrollbar(RectTransform list)
    {
        Sprite round = AssetDatabase.LoadAssetAtPath<Sprite>(RoundRect);
        Transform existing = list.Find("Scrollbar");
        GameObject bar = existing != null ? existing.gameObject
            : new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
        bar.layer = list.gameObject.layer;
        bar.transform.SetParent(list, false);
        RectTransform br = (RectTransform)bar.transform;
        br.anchorMin = new Vector2(1f, 0f);
        br.anchorMax = new Vector2(1f, 1f);
        br.pivot = new Vector2(1f, 0.5f);
        br.sizeDelta = new Vector2(BarWidth, -24f);
        br.anchoredPosition = Vector2.zero;

        Image track = bar.GetComponent<Image>();
        track.sprite = round;
        track.type = Image.Type.Sliced;
        track.color = new Color32(214, 190, 245, 160);

        Transform area = bar.transform.Find("Sliding Area");
        if (area == null)
        {
            area = new GameObject("Sliding Area", typeof(RectTransform)).transform;
            area.SetParent(bar.transform, false);
        }
        RectTransform ar = (RectTransform)area;
        ar.anchorMin = Vector2.zero;
        ar.anchorMax = Vector2.one;
        ar.offsetMin = ar.offsetMax = Vector2.zero;

        Transform handle = area.Find("Handle");
        if (handle == null)
        {
            handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).transform;
            handle.SetParent(area, false);
        }
        RectTransform hr = (RectTransform)handle;
        hr.offsetMin = hr.offsetMax = Vector2.zero;
        Image handleImage = handle.GetComponent<Image>();
        handleImage.sprite = round;
        handleImage.type = Image.Type.Sliced;
        handleImage.color = new Color32(140, 70, 220, 255);

        Scrollbar scrollbar = bar.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = hr;
        scrollbar.targetGraphic = handleImage;
        return scrollbar;
    }
}
