#if UNITY_EDITOR
using System.Linq;
using JigsawPuzzleGame.AppUI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Applies the supplied exit-popup composition to the existing GameExitPanel.
/// The GameExit/VayuPopup controller is deliberately left in place; only its
/// visual content and interactive hit areas are replaced.
/// </summary>
// Not [InitializeOnLoad] any more: it used to re-add the red reference popup on every script reload, stacking it
// on top of the purple themed Exit popup. The game uses only the purple popup; this stays as a manual tool.
internal static class ExitPopupReferenceStyler
{
    private const string PrefabPath =
        "Assets/TheVayuputra/JigsawPuzzle/Prefab/AppUI/AppShell.prefab";

    private const string ArtworkPath =
        "Assets/Project/Sprite/QuitPopUP/Exit popup reference.png";

    private const string VisualName = "ReferenceExitPopupVisual";

    [MenuItem("Tools/Jigsaw/Legacy/Apply Red Reference Exit Popup (not used)")]
    private static void ApplyFromMenu()
    {
        Apply(force: true);
    }

    private static void ApplyWhenNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Apply(force: false);
    }

    private static void Apply(bool force)
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            GameExit controller = prefabRoot.GetComponentInChildren<GameExit>(true);
            if (controller == null)
            {
                Debug.LogError("[ExitPopupReferenceStyler] GameExitPanel was not found.");
                return;
            }

            Transform existing = controller.transform.Find(VisualName);
            if (existing != null && !force)
            {
                Image currentImage = existing.GetComponent<Image>();
                if (currentImage != null &&
                    AssetDatabase.GetAssetPath(currentImage.sprite) == ArtworkPath)
                    return;
            }

            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            Sprite artwork = AssetDatabase.LoadAllAssetsAtPath(ArtworkPath)
                .OfType<Sprite>()
                .FirstOrDefault();
            if (artwork == null)
            {
                Debug.LogError($"[ExitPopupReferenceStyler] Sprite not found: {ArtworkPath}");
                return;
            }

            // Hide only the previous visual composition. The existing popup
            // root, dimmer, animator, input listener and controller stay intact.
            Transform oldPopup = controller.transform.Find("PopUp");
            if (oldPopup != null)
                oldPopup.gameObject.SetActive(false);

            GameObject visual = CreateUiObject(VisualName, controller.transform);
            visual.layer = controller.gameObject.layer;

            RectTransform visualRect = visual.GetComponent<RectTransform>();
            visualRect.anchorMin = new Vector2(0.5f, 0.5f);
            visualRect.anchorMax = new Vector2(0.5f, 0.5f);
            visualRect.pivot = new Vector2(0.5f, 0.5f);
            visualRect.anchoredPosition = new Vector2(0f, 35f);
            visualRect.sizeDelta = new Vector2(1000f, 800f);

            Image image = visual.AddComponent<Image>();
            image.sprite = artwork;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;

            // Coordinates follow the supplied 615 x 492 reference artwork.
            // They deliberately cover the complete glossy controls so taps on
            // their edges are accepted on both phones and in the Editor.
            CreateHitArea(
                "YesButton",
                visual.transform,
                new Vector2(-213f, -231f),
                new Vector2(420f, 190f),
                controller.ExitGame);

            CreateHitArea(
                "NoButton",
                visual.transform,
                new Vector2(218f, -231f),
                new Vector2(420f, 190f),
                controller.ClosePanel);

            CreateHitArea(
                "CloseButton",
                visual.transform,
                new Vector2(420f, 310f),
                new Vector2(180f, 180f),
                controller.ClosePanel);

            visual.transform.SetAsLastSibling();
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
            Debug.Log("[ExitPopupReferenceStyler] Applied the supplied reference artwork to the existing GameExitPanel.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void CreateHitArea(
        string name,
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        UnityEngine.Events.UnityAction action)
    {
        GameObject hitArea = CreateUiObject(name, parent);
        hitArea.layer = parent.gameObject.layer;

        RectTransform rect = hitArea.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image raycastGraphic = hitArea.AddComponent<Image>();
        raycastGraphic.color = new Color(1f, 1f, 1f, 0.001f);
        raycastGraphic.raycastTarget = true;

        Button button = hitArea.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = raycastGraphic;
        UnityEventTools.AddPersistentListener(button.onClick, action);

        hitArea.AddComponent<UiPressFeedback>();
    }
}
#endif
