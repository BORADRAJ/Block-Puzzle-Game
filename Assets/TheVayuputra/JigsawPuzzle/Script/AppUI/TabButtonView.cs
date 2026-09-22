using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JigsawPuzzleGame.AppUI
{
    public class TabButtonView : MonoBehaviour
    {
        [SerializeField] private string tabId;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private Button button;
        [SerializeField] private Color selectedColor = new Color32(0x7A, 0xC9, 0x43, 255);
        [SerializeField] private Color unselectedColor = new Color32(0x6B, 0x6B, 0x6B, 255);

        public string TabId => tabId;
        public Button Button => button;

        public void SetSelected(bool selected)
        {
            if (background != null)
                background.color = selected ? selectedColor : unselectedColor;
            if (label != null)
                label.color = selected ? Color.white : new Color(1f, 1f, 1f, 0.9f);
        }
    }
}
