using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Resources-loaded settings for <see cref="UIAudioManager"/>, so UI sounds also work in scenes
    /// that load before the MainMenu SoundManager exists (e.g. StartScene).
    /// Lives at Resources/Audio/UIAudioConfig.
    /// </summary>
    [CreateAssetMenu(menuName = "Jigsaw/UI Audio Config", fileName = "UIAudioConfig")]
    public sealed class UIAudioConfig : ScriptableObject
    {
        public AudioClip tapClip;
        [Range(0f, 1f)] public float volume = 1f;
    }
}
