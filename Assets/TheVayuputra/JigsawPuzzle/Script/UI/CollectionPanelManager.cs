using TheVayuputra.Core;
using UnityEngine;

public class CollectionPanelManager : MonoBehaviour
{
    public VayuPopup collectionPopup;

    public static CollectionPanelManager Instance;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }
    public void OpenCollectionPopup()
    {
        collectionPopup.Open();
    }

    public void CloseCollectionPopup()
    {
        collectionPopup.Close();
    }
}
