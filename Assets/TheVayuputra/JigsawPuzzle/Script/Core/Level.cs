using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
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
        [Tooltip("Picture imported as a texture. Levels ship their picture as the original file instead (imageFile): " +
                 "Tools/Jigsaw/Level Pictures/Ship As Original Files moves it there.")]
        public Sprite levelImage;

        [Tooltip("The picture's original file in StreamingAssets, loaded when the level starts.")]
        public string imageFile;

        public string imageUrl;

        [Header("Level Settings")]
        public LevelDifficulty difficulty;

        [Range(2, 10)]
        public int gridSizeX = 3;

        [Range(2, 10)]
        public int gridSizeY = 3;

        private Sprite downloadedSourceImage;

        // Pictures shipped as files are decoded when needed and kept for the current and the previous level only.
        private const int KeptPictures = 2;
        private static readonly List<Level> loadedPictures = new List<Level>();
        private Sprite filePicture;
        private List<Action<string>> fileWaiting;

        /// <summary>True when the picture ships as its original file and is loaded when the level starts.</summary>
        public bool HasFileImage => !useWebImage && levelImage == null && !string.IsNullOrEmpty(imageFile);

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
            if (HasFileImage)
            {
                LoadFilePicture(onSuccess, onFailed);
                return;
            }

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
            if (HasFileImage)
            {
                LoadFilePicture(onSuccess, onFailed);
                return;
            }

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
            if (HasFileImage)
                return filePicture != null;

            if (!useWebImage)
                return true;

            return ImageDownloader.IsImageCached(imageUrl);
        }

        /// <summary>
        /// Get level source image
        /// </summary>
        public Sprite GetSourceImage()
        {
            if (HasFileImage)
                return filePicture;

            if (!useWebImage)
                return levelImage;

            return downloadedSourceImage;
        }

        // ---------------------------------------------------------------- pictures shipped as files

        private void LoadFilePicture(Action onSuccess, Action<string> onFailed)
        {
            if (filePicture != null)
            {
                Keep(this);
                onSuccess?.Invoke();
                return;
            }

            Action<string> done = error =>
            {
                if (string.IsNullOrEmpty(error)) onSuccess?.Invoke();
                else onFailed?.Invoke(error);
            };
            if (fileWaiting != null)
            {
                fileWaiting.Add(done); // already loading
                return;
            }
            fileWaiting = new List<Action<string>> { done };

            string path = Application.streamingAssetsPath + "/" + imageFile;
            if (!path.Contains("://"))
                path = new Uri(path).AbsoluteUri; // a plain path in the editor and on desktop
            // Like the imported pictures: no mipmaps, sRGB. Not readable: the decoded picture lives on the GPU only.
            DownloadedTextureParams options = DownloadedTextureParams.Default;
            options.readable = false;
            options.mipmapChain = false;
            options.linearColorSpace = false;
            UnityWebRequest request = UnityWebRequestTexture.GetTexture(path, options);
            request.SendWebRequest().completed += _ =>
            {
                string error = null;
                Texture2D texture = request.result == UnityWebRequest.Result.Success ? DownloadHandlerTexture.GetContent(request) : null;
                if (texture != null)
                {
                    texture.name = name;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;
                    // Same as the imported pictures: 100 pixels per unit, centred, full rectangle.
                    filePicture = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                    filePicture.name = name;
                    Keep(this);
                }
                else
                {
                    error = "Level picture not loaded (" + imageFile + "): " + request.error;
                }
                request.Dispose();

                List<Action<string>> waiting = fileWaiting;
                fileWaiting = null;
                foreach (Action<string> callback in waiting)
                    callback(error);
            };
        }

        private static void Keep(Level level)
        {
            loadedPictures.Remove(level);
            loadedPictures.Add(level);
            while (loadedPictures.Count > KeptPictures)
            {
                Level oldest = loadedPictures[0];
                loadedPictures.RemoveAt(0);
                oldest.ReleaseFilePicture();
            }
        }

        private void ReleaseFilePicture()
        {
            if (filePicture == null)
                return;
            Texture2D texture = filePicture.texture;
            Destroy(filePicture);
            Destroy(texture);
            filePicture = null;
        }
    }
}
