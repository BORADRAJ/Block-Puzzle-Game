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

    public int SelectedPanelIndex;
    private float YPosition = 50f;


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
            TabPanel.Close();
        }
        
        AllPanel[panelIndex].enabled = true;
        MoveObjectToPanel(panelIndex);
        SelectedPanelIndex = panelIndex;
    }

    public void MoveObjectToPanel(int panelIndex)
    {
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
        sequence.Append(AllObject[panelIndex].transform.DOMoveY(AllObject[panelIndex].transform.position.y + YPosition, 0.35f));
        sequence.Append(AllObject[panelIndex].transform.DOScale(1.3f, 0.35f));

    }


}
