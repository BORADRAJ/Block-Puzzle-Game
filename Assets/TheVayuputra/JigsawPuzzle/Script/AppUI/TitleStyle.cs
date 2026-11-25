using TMPro;
using UnityEngine;

namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// The one title style for every screen and popup title (Shop, Event Center, Rank, Team, Settings, Daily Reward,
    /// Piggy Bank, VIP, Level Completed, ...): Baloo 2 ExtraBold, white, upper case, deep-purple outline with a soft
    /// drop shadow. Stored as an asset in Resources/UI/TitleStyle so prefab titles (via the editor tool) and runtime-built
    /// popups use exactly the same font and material.
    /// </summary>
    [CreateAssetMenu(menuName = "Jigsaw/Title Style", fileName = "TitleStyle")]
    public sealed class TitleStyle : ScriptableObject
    {
        public TMP_FontAsset font;
        [Tooltip("Shared outline + shadow material (Baloo2_ExtraBold_Outline_4B1A8C).")]
        public Material material;
        public Color faceColor = Color.white;
        [Tooltip("Largest size for titles on the purple header pill of a full screen (Shop, Event Center, Rank, Team).")]
        public float screenTitleSize = 130f;
        [Tooltip("Largest size for titles on a popup plaque; they auto-fit down to minSize.")]
        public float popupTitleSize = 120f;
        public float minSize = 28f;

        private static TitleStyle shared;
        private static bool resolved;

        public static TitleStyle Shared
        {
            get
            {
                if (!resolved)
                {
                    resolved = true;
                    shared = Resources.Load<TitleStyle>("UI/TitleStyle");
                }
                return shared;
            }
        }

        /// <summary>Applies the shared title look. Colours, boxes and positions of the screen are not changed.</summary>
        public static void Apply(TMP_Text text, bool screenHeader)
        {
            TitleStyle style = Shared;
            if (text == null || style == null)
                return;

            if (style.font != null)
                text.font = style.font;
            if (style.material != null)
                text.fontSharedMaterial = style.material;
            text.color = style.faceColor;
            text.fontStyle = FontStyles.UpperCase; // ExtraBold face already: no synthetic bold
            text.characterSpacing = 0f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = style.minSize;
            text.fontSizeMax = screenHeader ? style.screenTitleSize : style.popupTitleSize;
            text.fontSize = text.fontSizeMax;
        }
    }
}
