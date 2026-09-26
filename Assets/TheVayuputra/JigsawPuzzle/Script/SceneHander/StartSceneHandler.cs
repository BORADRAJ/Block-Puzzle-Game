using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StartSceneHandler : MonoBehaviour
{
    [SerializeField] private Image startSceneUI;
    [SerializeField] private TextMeshProUGUI LoadingText;


    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }
    public void ProgressFill(float amount)
    {
        startSceneUI.fillAmount = Mathf.Clamp01(amount);
        LoadingText.text = "Loading... " + Mathf.RoundToInt(startSceneUI.fillAmount * 100f) + "%";
    }


}
