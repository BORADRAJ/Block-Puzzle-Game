using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace JigsawPuzzleGame
{
    public class ToggleImageSwap : MonoBehaviour
    {
        public Toggle toggle;
        public Image icon;

        public Sprite onSprite;
        public Sprite offSprite;

        void Start()
        {
            UpdateIcon(toggle.isOn);
            toggle.onValueChanged.AddListener(UpdateIcon);
        }

        void UpdateIcon(bool isOn)
        {
            icon.sprite = isOn ? onSprite : offSprite;
        }
    }
}