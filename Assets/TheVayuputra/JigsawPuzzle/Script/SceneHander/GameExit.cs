using TheVayuputra.Core;
using UnityEngine;

public class GameExit : MonoBehaviour
{

    [SerializeField] private VayuPopup ExitPoUp;
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!ExitPoUp.gameObject.activeSelf)
            {
                OpenPanel();
            }
            else
            {
                ClosePanel();
            }
        }
    }
    public void OpenPanel()
    {
        ExitPoUp.Open();
    }
    public void ClosePanel()
    {
        ExitPoUp.Close();
    }
    public void ExitGame()
    {
        Application.Quit();
    }
}
