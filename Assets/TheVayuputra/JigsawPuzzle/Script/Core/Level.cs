using System;
using UnityEngine;
using UnityEngine.Serialization;
using TheVayuputra.Core;

namespace JigsawPuzzleGame
{
    public enum LevelDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    [CreateAssetMenu(fileName = "Level", menuName = "Jigsaw Puzzle/Level")]
    public class Level : ScriptableObject
    {
        [Header("Image Source")]
        public bool useWebImage;

        [FormerlySerializedAs("sourceImage")]
        [Tooltip("Single canonical image used by both the level thumbnail and the gameplay puzzle.")]
        public Sprite levelImage;

        public string imageUrl;

        [Header("Level Settings")]
        public LevelDifficulty difficulty;

        [Range(2, 10)]
        public int gridSizeX = 3;

        [Range(2, 10)]
        public int gridSizeY = 3;

        private Sprite downloadedSourceImage;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (useWebImage)
            {
                levelImage = null;
            }
            else
            {
                imageUrl = "";
            }
        }
#endif

        /// <summary>
        /// Download source image using ImageDownloader
        /// </summary>
        public void DownloadSourceImage(Action onSuccess, Action<string> onFailed)
        {
            if (!useWebImage)
            {
                onSuccess?.Invoke();
                return;
            }

            ImageDownloader.Get()
                .Load(imageUrl)
                .WithGetSpriteAction(sprite =>
                {
                    downloadedSourceImage = sprite;
                })
                .WithLoadedAction(() =>
                {
                    onSuccess?.Invoke();
                })
                .WithErrorAction(error =>
                {
                    onFailed?.Invoke(error);
                })
                .StartDownload();
        }
        public void LoadDownloadedImage(Action onSuccess, Action<string> onFailed)
        {
            if (!useWebImage)
            {
                onSuccess?.Invoke();
                return;
            }

            if (downloadedSourceImage != null)
            {
                onSuccess?.Invoke();
                return;
            }

            if (!ImageDownloader.IsImageCached(imageUrl))
            {
                onFailed?.Invoke("Image not cached.");
                return;
            }

            ImageDownloader.Get()
                .Load(imageUrl)
                .WithGetSpriteAction(sprite =>
                {
                    downloadedSourceImage = sprite;
                })
                .WithLoadedAction(() =>
                {
                    onSuccess?.Invoke();
                })
                .WithErrorAction(error =>
                {
                    onFailed?.Invoke(error);
                })
                .StartDownload();
        }       

        /// <summary>
        /// Check if level can load
        /// </summary>
        public bool CanLoadLevel()
        {
            if (!useWebImage)
                return true;

            return ImageDownloader.IsImageCached(imageUrl);
        }

        /// <summary>
        /// Get level source image
        /// </summary>
        public Sprite GetSourceImage()
        {
            if (!useWebImage)
                return levelImage;

            return downloadedSourceImage;
        }
    }
}
