using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Legacy per-button click sound. UI sounds are now played centrally by <see cref="UIAudioManager"/>
    /// for every Selectable, so this component intentionally does nothing; it is kept only so the
    /// prefabs/scenes that still reference it load without missing-script warnings.
    /// </summary>
    [AddComponentMenu("")]
    public class UIClickSFX : MonoBehaviour
    {
    }
}
