using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class GameVersion : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI TextMeshProUGUIVarNo;
    [SerializeField] private Text TextVarNo;

    private void OnEnable()
    {
        string version = Application.version;
        if (TextMeshProUGUIVarNo != null)
            TextMeshProUGUIVarNo.text = $"Version: {version}";
        if (TextVarNo != null)
            TextVarNo.text = $"Version: {version}";
    }

}
