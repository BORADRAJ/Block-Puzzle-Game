using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelEnter : MonoBehaviour
{
    public void BtnClick()
    {
        ScenceHandler.Instance.LoadScene(SceneName.GamePlay);
    }
}
