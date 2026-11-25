using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace JigsawPuzzleGame
{
    public class SoundManager : MonoBehaviour
    {
        [System.Serializable]
        public class NoteClipEntry
        {
            public string noteName;
            public AudioClip clip;
        }

        [System.Serializable]
        public class MelodyTune
        {
            public string tuneName;
            [Tooltip("Comma-separated notes. Example: G3,G3,A3,G3,C4,B3")]
            public string notes;
        }

        public static SoundManager Instance;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [Header("SFX")]
        [SerializeField] private AudioClip uiClickSfxClip;
        [SerializeField] private AudioClip levelCompleteSfx;
        [SerializeField] private AudioClip levelStartSfx;
        [SerializeField] private AudioClip pieceMatchedSfx;
        [SerializeField] private AudioClip pieceDropSfx;
        [SerializeField] private AudioClip piecePickSfx;
        [SerializeField] private AudioClip collectionCompleteSfx;




        [Header("Volume")]
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Range(0f, 1f)] public float sfxVolume = 1f;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            // Listen to GameData changes
            GameData.MusicOn.AddListener(OnMusicToggle);
            GameData.VibrationOn.AddListener(OnVibrateToggle);
            UIAudioManager.RegisterClip(uiClickSfxClip, sfxVolume);
            ApplyInitialSettings();
        }
        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameData.MusicOn.RemoveListener(OnMusicToggle);
            }
        }

        // ---------------- MUSIC ----------------
        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (!GameData.MusicOn.Value || clip == null)
                return;

            if (musicSource.clip == clip && musicSource.isPlaying)
                return;

            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        public void StopMusic()
        {
            musicSource.Stop();
        }

        void OnMusicToggle(bool isOn)
        {
            if (!isOn)
                musicSource.Stop();
            else if (musicSource.clip != null)
                musicSource.Play();
        }
        void OnVibrateToggle(bool isOn)
        {
            GameData.VibrationOn.Value = isOn;
        }
        // ---------------- SFX ----------------
        public void PlaySFX(AudioClip clip)
        {
            if (!GameData.SfxOn.Value || clip == null)
                return;
            sfxSource.PlayOneShot(clip, sfxVolume);
        }
        /// <summary>UI taps are owned by UIAudioManager (centralized + debounced); kept for old callers.</summary>
        public void PlayUIClickSFX()
        {
            UIAudioManager.PlayTap();
        }
        // ---------------- GAMEPLAY SFX ----------------

        public void PlayLevelCompleteSound()
        {
            PlaySFX(levelCompleteSfx);
            //  PlayPatternHaptic();
        }
        public void PlayLevelStartSound()
        {
            PlaySFX(levelStartSfx);
        }
        public void PlayPieceMatchedSound()
        {
            PlaySFX(pieceMatchedSfx);
            // PlayLighthaptic();
        }
        public void PlayPieceDropSound()
        {
            PlaySFX(pieceDropSfx);
        }
        public void PlayPiecePickSound()
        {
            PlaySFX(piecePickSfx);
        }
        public void PlayCollectionCompleteSound()
        {
            PlaySFX(collectionCompleteSfx);
            // PlayPatternHaptic();
        }
        public void PlayLighthaptic()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (GameData.VibrationOn.Value)
            {
                Handheld.Vibrate();
            }
#endif
        }
        public void PlayPatternHaptic()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (GameData.VibrationOn.Value)
            {
                Handheld.Vibrate();
            }
#endif
        }

        void ApplyInitialSettings()
        {
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            sfxSource.volume = sfxVolume;

            if (!GameData.MusicOn.Value)
                musicSource.Stop();
        }
    }

}
