using DG.Tweening;
using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;

public class TabManager : MonoBehaviour
{
    [SerializeField] private List<Canvas> AllPanel = new List<Canvas>();
    [SerializeField] private VayuPopup TabPanel;
    [Tooltip("The Collection panel: the screen of the Categories tab.")]
    [SerializeField] private VayuPopup categoriesPanel;
    [SerializeField] private TMPro.TMP_Text categoriesTitle;
    [SerializeField] private GameObject MoveObject;
    [SerializeField] private List<GameObject> AllObject = new List<GameObject>();
    // Resting anchoredPosition of every tab, captured at Start.
    // Anchored positions are in canvas units relative to the tab's anchors,
    // so they stay valid on every resolution and aspect ratio.
    [SerializeField] private List<Vector3> startPosition = new List<Vector3>();

    public int CurreIndex;
    public int SelectedPanelIndex;

    private const int CategoriesIndex = 0;
    private const int HomeIndex = 2;
    // How far the selected tab's icon rises into the purple tile, in canvas units (not screen pixels).
    private const float SelectedLift = 24f;
    private const float SelectedScale = 1f;
    // Localised label keys shown under the selected tab's icon (Categories, Rank, Home, Team, Events).
    private static readonly string[] LabelKeys = { "categories", "rank", "home", "team", "events" };
    private const float MoverDuration = 0.3f;
    private const float TabDuration = 0.32f;

    private void Start()
    {
        CacheStartPositions();

        // The Home tab is the one shown on launch.
        CurreIndex = HomeIndex;
        SelectedPanelIndex = HomeIndex;

        RectTransform home = GetTabRect(HomeIndex);
        if (home != null)
        {
            home.anchoredPosition = RestingPosition(HomeIndex) + new Vector2(0f, SelectedLift);
            home.localScale = Vector3.one * SelectedScale;
        }
        ShowLabels(HomeIndex);
        JigsawPuzzleGame.LanguageManager.Changed += RefreshLabels;
    }

    private void OnDestroy()
    {
        JigsawPuzzleGame.LanguageManager.Changed -= RefreshLabels;
    }

    private void RefreshLabels()
    {
        ShowLabels(SelectedPanelIndex);
    }

    /// <summary>Only the selected tab shows its name, inside the purple tile under the icon.</summary>
    private void ShowLabels(int selected)
    {
        if (categoriesTitle != null)
            categoriesTitle.text = JigsawPuzzleGame.LanguageManager.T(LabelKeys[CategoriesIndex]);
        for (int i = 0; i < AllObject.Count; i++)
        {
            if (AllObject[i] == null)
                continue;
            Transform plate = AllObject[i].transform.Find("LabelPlate");
            if (plate == null)
                continue;
            plate.gameObject.SetActive(i == selected);
            TMPro.TextMeshProUGUI label = plate.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (label != null && i < LabelKeys.Length)
                label.text = JigsawPuzzleGame.LanguageManager.T(LabelKeys[i]);
        }
    }

    public void ClickButton(int panelIndex)
    {
        if (panelIndex < 0 || panelIndex >= AllPanel.Count)
        {
            Debug.LogError("Invalid panel index: " + panelIndex);
            return;
        }

        // Tapping the tab that is already open must not hide its panel.
        if (SelectedPanelIndex == panelIndex)
        {
            return;
        }

        JigsawPuzzleGame.UIAudioManager.PlayNavigate();

        for (int i = 0; i < AllPanel.Count; i++)
        {
            if (AllPanel[i] != null)
                AllPanel[i].enabled = false;
        }

        if (TabPanel != null)
        {
            if (panelIndex == HomeIndex)
            {
                TabPanel.Open();
            }
            else
            {
                TabPanel.SetToClose();
                if (VayuPopupManager.intance != null)
                    VayuPopupManager.intance.RemoveToOpenPopup(TabPanel);
            }
        }

        if (AllPanel[panelIndex] != null)
            AllPanel[panelIndex].enabled = true;

        ShowCategories(panelIndex == CategoriesIndex);

        MoveObjectToPanel(panelIndex);
        CurreIndex = panelIndex;
        SelectedPanelIndex = panelIndex;
    }

    private void ShowCategories(bool show)
    {
        if (categoriesPanel == null)
            return;

        if (show)
        {
            JigsawPuzzleGame.CollectionBoardUI board = categoriesPanel.GetComponent<JigsawPuzzleGame.CollectionBoardUI>();
            if (board != null)
                board.UpdateCollection(JigsawPuzzleGame.GameData.CurrentLevel);
            categoriesPanel.Open();
            return;
        }

        categoriesPanel.SetToClose();
        if (VayuPopupManager.intance != null)
            VayuPopupManager.intance.RemoveToOpenPopup(categoriesPanel);
    }

    public void MoveObjectToPanel(int panelIndex)
    {
        if (panelIndex < 0 || panelIndex >= AllObject.Count)
        {
            Debug.LogError("Invalid panel index: " + panelIndex);
            return;
        }

        if (startPosition.Count != AllObject.Count)
            CacheStartPositions();

        // Put every other tab back to its resting place.
        for (int i = 0; i < AllObject.Count; i++)
        {
            if (i != panelIndex)
                ResetTab(i);
        }

        RectTransform target = GetTabRect(panelIndex);
        if (target == null)
            return;

        target.DOKill();

        if (MoveObject != null)
        {
            MoveObject.transform.DOKill();
            MoveObject.transform.DOMoveX(target.position.x, MoverDuration);
        }

        target.DOAnchorPosY(RestingPosition(panelIndex).y + SelectedLift, TabDuration);
        target.DOScale(SelectedScale, TabDuration);
        ShowLabels(panelIndex);
    }

    public void ResetObjectPosition()
    {
        for (int i = 0; i < AllObject.Count; i++)
        {
            if (i == SelectedPanelIndex)
            {
                continue;
            }
            ResetTab(i);
        }
    }

    private void CacheStartPositions()
    {
        startPosition.Clear();
        for (int i = 0; i < AllObject.Count; i++)
        {
            RectTransform rect = GetTabRect(i);
            startPosition.Add(rect != null ? (Vector3)rect.anchoredPosition : Vector3.zero);
        }
    }

    private void ResetTab(int index)
    {
        RectTransform rect = GetTabRect(index);
        if (rect == null)
            return;

        rect.DOKill();
        rect.anchoredPosition = RestingPosition(index);
        rect.localScale = Vector3.one;
    }

    private Vector2 RestingPosition(int index)
    {
        return index >= 0 && index < startPosition.Count ? (Vector2)startPosition[index] : Vector2.zero;
    }

    private RectTransform GetTabRect(int index)
    {
        if (index < 0 || index >= AllObject.Count || AllObject[index] == null)
            return null;
        return AllObject[index].transform as RectTransform;
    }
}
