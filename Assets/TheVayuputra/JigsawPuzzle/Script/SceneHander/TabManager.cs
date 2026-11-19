using DG.Tweening;
using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;

public class TabManager : MonoBehaviour
{
    [SerializeField] private List<Canvas> AllPanel = new List<Canvas>();
    [SerializeField] private VayuPopup TabPanel;
    [SerializeField] private GameObject MoveObject;
    [SerializeField] private List<GameObject> AllObject = new List<GameObject>();
    // Resting anchoredPosition of every tab, captured at Start.
    // Anchored positions are in canvas units relative to the tab's anchors,
    // so they stay valid on every resolution and aspect ratio.
    [SerializeField] private List<Vector3> startPosition = new List<Vector3>();

    public int CurreIndex;
    public int SelectedPanelIndex;

    private const int HomeIndex = 2;
    // How far the selected tab rises, in canvas units (not screen pixels).
    private const float SelectedLift = 50f;
    private const float SelectedScale = 1.3f;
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

        MoveObjectToPanel(panelIndex);
        CurreIndex = panelIndex;
        SelectedPanelIndex = panelIndex;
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
