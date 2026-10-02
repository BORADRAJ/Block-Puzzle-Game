using DG.Tweening;
using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.UIElements;

public class TabManager : MonoBehaviour
{
    [SerializeField] private List<Canvas> AllPanel = new List<Canvas>();
    [SerializeField] private VayuPopup TabPanel;
    [SerializeField] private GameObject MoveObject;
    [SerializeField] private List<GameObject> AllObject = new List<GameObject>();
    [SerializeField] private List<Vector3> startPosition = new List<Vector3>();

    public int CurreIndex;  
    public int SelectedPanelIndex;
    private float YPosition = 50f;

    private void Start()
    {
        startPosition.Clear();
        foreach (var obj in AllObject)
        {
            startPosition.Add(obj.transform.localPosition);
        }
        AllObject[2].transform.position=new Vector3(AllObject[2].transform.position.x, AllObject[2].transform.position.y + YPosition, AllObject[2].transform.position.z);
        AllObject[2].transform.localScale=new Vector3(1.3f, 1.3f, 1.3f);
    }
    public void ClickButton(int panelIndex)
    {
        for (int i = 0; i < AllPanel.Count; i++)
        {
            AllPanel[i].enabled = false;
        }
        if (SelectedPanelIndex == panelIndex)
        {
            return;
        }
        if (panelIndex == 2)
        {
            TabPanel.Open();
        }
        else
        {
            TabPanel.SetToClose();
            VayuPopupManager.intance.RemoveToOpenPopup(TabPanel);
        }

        AllPanel[panelIndex].enabled = true;
        MoveObjectToPanel(panelIndex);
        CurreIndex = panelIndex;
        SelectedPanelIndex = panelIndex;
    }

    public void MoveObjectToPanel(int panelIndex)
    {
        AllObject[CurreIndex].transform.localPosition = startPosition[CurreIndex];  
        AllObject[CurreIndex].transform.localScale = Vector3.one;  

        if (panelIndex < 0 || panelIndex >= AllObject.Count)
        {
            Debug.LogError("Invalid panel index: " + panelIndex);
            return;
        }
        for (int i = 0; i < AllObject.Count; i++)
        {
            RectTransform rectTransform = AllObject[i].GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, rectTransform.anchoredPosition.y);
                rectTransform.localScale = Vector3.one;
            }
        }
        Sequence sequence = DOTween.Sequence();


        sequence.Append(MoveObject.transform.DOMoveX(AllObject[panelIndex].transform.position.x, 0.3f));
        sequence.Join(AllObject[panelIndex].transform.DOMoveY(AllObject[panelIndex].transform.position.y + YPosition, 0.32f));
        sequence.Join(AllObject[panelIndex].transform.DOScale(1.3f, 0.32f));
        //ResetObjectPosition();
    }

    public void ResetObjectPosition()
    {
        for (int i = 0; i < AllObject.Count; i++)
        {
            if (i == SelectedPanelIndex)
            {
                continue;
            }
            RectTransform rectTransform = AllObject[i].GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, startPosition[i].y);
                rectTransform.localScale = Vector3.one;
            }
        }
    }

}
