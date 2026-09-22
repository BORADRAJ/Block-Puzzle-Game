using TMPro;
using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    [CreateAssetMenu(fileName = "UITheme", menuName = "Jigsaw Puzzle/UI Theme")]
    public class UITheme : ScriptableObject
    {
        public static UITheme Active { get; private set; }

        [Header("Brand Colors")]
        public Color primaryRed = new Color32(0xD1, 0x4B, 0x6A, 255);
        public Color primaryPink = new Color32(0xF2, 0x6B, 0x8A, 255);
        public Color secondaryGreen = new Color32(0x7A, 0xC9, 0x43, 255);
        public Color blue = new Color32(0x42, 0xB0, 0xF5, 255);
        public Color yellowGold = new Color32(0xF5, 0xC5, 0x42, 255);
        public Color cream = new Color32(0xFF, 0xF4, 0xD6, 255);
        public Color darkBrown = new Color32(0x6B, 0x3E, 0x2E, 255);
        public Color backgroundWarm = new Color32(0xF8, 0xE4, 0xC4, 255);
        public Color overlay = new Color32(0x00, 0x00, 0x00, 160);
        public Color navBar = new Color32(0xF8, 0xE4, 0xC4, 255);
        public Color navSelected = new Color32(0xFF, 0xF0, 0xD6, 255);
        public Color cardFill = new Color32(0xFF, 0xF6, 0xE8, 255);
        public Color headerRed = new Color32(0xC9, 0x45, 0x5C, 255);

        [Header("Typography")]
        public TMP_FontAsset titleFont;
        public float titleSize = 64f;
        public float headingSize = 44f;
        public float bodySize = 32f;
        public float buttonSize = 36f;

        [Header("Layout")]
        public Vector2 referenceResolution = new Vector2(1080f, 1920f);
        public float buttonCornerPadding = 24f;
        public float minTouchSize = 128f;
        public float bottomNavHeight = 220f;
        public float bannerReserveHeight = 110f;

        public void ApplyAsActive()
        {
            Active = this;
        }

        public Color GetButtonColor(UiButtonColor color)
        {
            switch (color)
            {
                case UiButtonColor.Green: return secondaryGreen;
                case UiButtonColor.Blue: return blue;
                case UiButtonColor.Red: return primaryPink;
                case UiButtonColor.Yellow: return yellowGold;
                default: return secondaryGreen;
            }
        }
    }

    public enum UiButtonColor
    {
        Green,
        Blue,
        Red,
        Yellow
    }
}
