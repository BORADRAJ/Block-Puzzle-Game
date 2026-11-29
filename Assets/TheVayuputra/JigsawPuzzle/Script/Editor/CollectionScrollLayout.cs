// Fixes the Collection popup's scroll area (app shell prefab and Gameplay scene copies):
//  - the scroll area fills the purple frame's inner space below the back button, so cards are not cut by a line
//    partway into the frame;
//  - the grid has top / bottom / side padding, so the first and last rows are fully visible and stop correctly;
//  - the viewport is centred (it reserved space for a scrollbar that did not exist) and a slim scrollbar is added
//    in its own lane, so it never overlaps cards;
//  - smooth, clamped-at-the-ends scrolling;
//  - Categories tab (app shell) only: full-width frame and a 2-column grid of large square cards with equal gutters,
//    as in the full-screen collection reference (card artwork spans the card width, so it fills any card shape).
// Header, footer, frame, items and data are untouched. Safe to run more than once.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

internal static class CollectionScrollLayout
{
    private const string ShellPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";
    private const string GameplayScenePath = "Assets/TheVayuputra/JigsawPuzzle/Scene/Gameplay.unity";
    private const string RoundRect = "Assets/TheVayuputra/JigsawPuzzle/GUI/AppUI/ui_round_rect.png";

    // Inside the PurpleFrame (which is inset 30 / 40 / 110 from the panel): clear of its border and of the back button.
    private const float SideInset = 54f, BottomInset = 62f, TopInset = 284f;
    private const float BarWidth = 14f, BarLane = 26f;
    // Categories tab (app shell): frame 16 from the screen sides, grid 24 inside it, square 426 cards, 40 gutters.
    // Viewport width at 1080: 1080 - 2*40 - 26 = 974 >= 2*426 + 3*40, so side gaps match the gutter. On taller
    // screens (narrower canvas) CollectionBoardUI shrinks the square cards and the gaps stay 40.
    private const float TabFrameInset = 16f, TabSideInset = 40f, TabCell = 426f, TabGutter = 40f;
    private const string PiecePrefabPath = "Assets/TheVayuputra/JigsawPuzzle/Prefab/CollectionPiece.prefab";

    /// <summary>Categories tab only: square card grid on the app shell, and card artwork that fills any card shape.</summary>
    [MenuItem("Tools/Jigsaw/Apply Collection Reference Layout (Categories Tab)")]
    public static void ApplyTabLayout()
    {
        var log = new System.Text.StringBuilder();
        GameObject shell = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Fix(shell.transform.Find("SafeArea/CollectionPanel"), "AppShell", log);
            PrefabUtility.SaveAsPrefabAsset(shell, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shell);
        }
        FitPieceArtwork(log);
        AssetDatabase.SaveAssets();
        Debug.Log("[CollectionScrollLayout]\n" + log);
    }

    /// <summary>
    /// The card artwork was a fixed 360x640 rectangle sized for tall cards. It now spans the card's width and keeps
    /// the picture's 9:16 shape (cropped top and bottom by the card mask), so it fills square and tall cards alike.
    /// </summary>
    private static void FitPieceArtwork(System.Text.StringBuilder log)
    {
        GameObject piece = PrefabUtility.LoadPrefabContents(PiecePrefabPath);
        try
        {
            Transform image = null;
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
                if (t.name == "LevelImage") image = t;
            if (image == null)
            {
                log.AppendLine("CollectionPiece: LevelImage not found");
                return;
            }
            RectTransform r = (RectTransform)image;
            r.anchorMin = new Vector2(0f, 0.5f);
            r.anchorMax = new Vector2(1f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(0f, r.sizeDelta.y);
            AspectRatioFitter fit = image.GetComponent<AspectRatioFitter>() ?? image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = 9f / 16f;
            PrefabUtility.SaveAsPrefabAsset(piece, PiecePrefabPath);
            log.AppendLine("CollectionPiece: artwork fills the card width");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(piece);
        }
    }

    [MenuItem("Tools/Jigsaw/Fix Collection Popup Scroll")]
    public static void Apply()
    {
        var log = new System.Text.StringBuilder();

        GameObject shell = PrefabUtility.LoadPrefabContents(ShellPath);
        try
        {
            Fix(shell.transform.Find("SafeArea/CollectionPanel"), "AppShell", log);
            PrefabUtility.SaveAsPrefabAsset(shell, ShellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shell);
        }

        var scene = EditorSceneManager.GetSceneByPath(GameplayScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "CollectionPanel" && t.Find("Collection_Content") != null)
                    Fix(t, "Gameplay", log);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);

        FitPieceArtwork(log);
        AssetDatabase.SaveAssets();
        Debug.Log("[CollectionScrollLayout]\n" + log);
    }

    private static void Fix(Transform panel, string where, System.Text.StringBuilder log)
    {
        if (panel == null)
            return;
        RectTransform area = panel.Find("Collection_Content") as RectTransform;
        ScrollRect scroll = area != null ? area.GetComponentInChildren<ScrollRect>(true) : null;
        if (scroll == null || scroll.viewport == null || scroll.content == null)
        {
            log.AppendLine(where + ": scroll view not found");
            return;
        }

        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        // In the app shell the panel is the Categories tab: clear of the bottom panel, without a back button row.
        bool tab = where == "AppShell";
        float side = tab ? TabSideInset : SideInset;
        area.offsetMin = new Vector2(side, BottomInset + (tab ? HomeNavLayout.TabBottomLift + 16f : 0f));
        area.offsetMax = new Vector2(-side, -(tab ? HomeNavLayout.TabTopInset : TopInset));
        if (tab)
        {
            // Wider frame (closer to the screen edges), as in the full-screen collection reference.
            RectTransform frame = panel.Find("PurpleFrame") as RectTransform;
            if (frame != null)
            {
                frame.offsetMin = new Vector2(TabFrameInset, frame.offsetMin.y);
                frame.offsetMax = new Vector2(-TabFrameInset, frame.offsetMax.y);
            }
        }

        RectTransform sv = (RectTransform)scroll.transform;
        sv.anchorMin = Vector2.zero;
        sv.anchorMax = Vector2.one;
        sv.offsetMin = sv.offsetMax = Vector2.zero;
        Image svImage = scroll.GetComponent<Image>();
        if (svImage != null)
            svImage.color = new Color(1f, 1f, 1f, 0f); // keep the frame's own background visible

        // Viewport: full area minus the scrollbar lane on the right; mask stays.
        RectTransform viewport = scroll.viewport;
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.pivot = new Vector2(0.5f, 1f);
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-BarLane, 0f);
        // Clip with a rectangle mask whose top/bottom edges fade softly, instead of a hard stencil cut.
        Mask stencil = viewport.GetComponent<Mask>();
        if (stencil != null)
            Object.DestroyImmediate(stencil);
        Image vpImage = viewport.GetComponent<Image>();
        if (vpImage != null)
            vpImage.color = new Color(1f, 1f, 1f, 0f);
        RectMask2D clip = viewport.GetComponent<RectMask2D>() ?? viewport.gameObject.AddComponent<RectMask2D>();
        clip.softness = new Vector2Int(0, 26);

        // Content: top-anchored, stretches across, height from the grid (ContentSizeFitter).
        RectTransform content = scroll.content;
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, content.sizeDelta.y);

        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.childAlignment = TextAnchor.UpperCenter;
            if (tab)
            {
                // Large, square cards; the gutter between cards equals the top / bottom / side gaps.
                // (CollectionBoardUI shrinks the cell, same shape, if two columns do not fit a narrow screen.)
                grid.cellSize = new Vector2(TabCell, TabCell);
                grid.spacing = new Vector2(TabGutter, TabGutter);
                // Side padding = gutter too, so the narrower-screen shrink keeps the side gaps.
                int g = (int)TabGutter;
                grid.padding = new RectOffset(g, g, g, g);
            }
            else
            {
                grid.padding = new RectOffset(0, 0, 26, 34);
            }
        }
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.elasticity = 0.08f;
        scroll.inertia = true;
        scroll.decelerationRate = 0.12f;
        scroll.scrollSensitivity = 30f;

        scroll.verticalScrollbar = EnsureScrollbar(sv);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 0f;

        log.AppendLine(where + ": collection scroll fixed");
    }

    private static Scrollbar EnsureScrollbar(RectTransform scrollView)
    {
        Sprite round = AssetDatabase.LoadAssetAtPath<Sprite>(RoundRect);
        Transform existing = scrollView.Find("Scrollbar");
        GameObject bar = existing != null ? existing.gameObject
            : new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
        bar.layer = scrollView.gameObject.layer;
        bar.transform.SetParent(scrollView, false);
        RectTransform br = (RectTransform)bar.transform;
        br.anchorMin = new Vector2(1f, 0f);
        br.anchorMax = new Vector2(1f, 1f);
        br.pivot = new Vector2(1f, 0.5f);
        br.sizeDelta = new Vector2(BarWidth, -40f);
        br.anchoredPosition = new Vector2(-6f, 0f); // inside the frame rim
        Image track = bar.GetComponent<Image>();
        track.sprite = round;
        track.type = Image.Type.Sliced;
        track.color = new Color32(214, 190, 245, 170);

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
