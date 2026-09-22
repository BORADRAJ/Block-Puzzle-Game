using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace TheVayuputra.Core
{
    public class ImageDownloader : MonoBehaviour
    {
        private bool isLog = false;
        private float fadeTime = .1f;
        private bool cached = true;

        private enum ImageType
        {
            None,
            UiImage,
            UiRawImage,
            Renderer
        }

        private ImageType imageType = ImageType.None;
        private GameObject targetObj;
        private string url = null;

        private Texture2D loadingImage, errorImage;

        private UnityAction onStartAction;
        private UnityAction onDownloadedAction;
        private UnityAction onLoadedAction;
        private UnityAction onEndAction;

        private UnityAction<Texture2D> getTextureAction;
        private UnityAction<Sprite> getSpriteAction;

        private UnityAction<int> onDownloadProgressChange;
        private UnityAction<string> onErrorAction;

        private static Dictionary<string, bool> underProcessDownloader =
            new Dictionary<string, bool>();

        private string uniqueHash;
        private int progress;
        private bool success = false;

        private static string filePath =
            Application.persistentDataPath + "/ImageCache/";

        private string CacheFilePath => filePath + uniqueHash + ".img";

        public static ImageDownloader Get()
        {
            return new GameObject("ImageDownloader")
                .AddComponent<ImageDownloader>();
        }

        public ImageDownloader Load(string url)
        {
            this.url = url;
            return this;
        }

        public ImageDownloader SetFadeTime(float fadeTime)
        {
            this.fadeTime = fadeTime;
            return this;
        }

        public ImageDownloader Into(Image image)
        {
            imageType = ImageType.UiImage;
            targetObj = image.gameObject;
            return this;
        }

        public ImageDownloader Into(RawImage image)
        {
            imageType = ImageType.UiRawImage;
            targetObj = image.gameObject;
            return this;
        }

        public ImageDownloader Into(Renderer renderer)
        {
            imageType = ImageType.Renderer;
            targetObj = renderer.gameObject;
            return this;
        }

        #region Actions

        public ImageDownloader WithStartAction(UnityAction action)
        {
            onStartAction = action;
            return this;
        }

        public ImageDownloader WithDownloadedAction(UnityAction action)
        {
            onDownloadedAction = action;
            return this;
        }

        public ImageDownloader WithGetTextureAction(UnityAction<Texture2D> action)
        {
            getTextureAction = action;
            return this;
        }

        public ImageDownloader WithGetSpriteAction(UnityAction<Sprite> action)
        {
            getSpriteAction = action;
            return this;
        }

        public ImageDownloader WithDownloadProgressChangedAction(UnityAction<int> action)
        {
            onDownloadProgressChange = action;
            return this;
        }

        public ImageDownloader WithLoadedAction(UnityAction action)
        {
            onLoadedAction = action;
            return this;
        }

        public ImageDownloader WithErrorAction(UnityAction<string> action)
        {
            onErrorAction = action;
            return this;
        }

        public ImageDownloader WithEndAction(UnityAction action)
        {
            onEndAction = action;
            return this;
        }

        #endregion

        public ImageDownloader SetEnableLog(bool enable)
        {
            isLog = enable;
            return this;
        }

        public ImageDownloader SetLoadingPlaceholder(Texture2D tex)
        {
            loadingImage = tex;
            return this;
        }

        public ImageDownloader SetErrorPlaceholder(Texture2D tex)
        {
            errorImage = tex;
            return this;
        }

        public ImageDownloader SetCached(bool cached)
        {
            this.cached = cached;
            return this;
        }

        public void StartDownload()
        {
            if (string.IsNullOrEmpty(url))
            {
                Error("URL not set.");
                return;
            }

            try
            {
                url = new Uri(url).AbsoluteUri;
            }
            catch
            {
                Error("Invalid URL.");
                return;
            }

            if (!Directory.Exists(filePath))
                Directory.CreateDirectory(filePath);

            uniqueHash = CreateMD5(url);

            if (loadingImage != null)
                SetLoadingImage();

            onStartAction?.Invoke();

            if (File.Exists(CacheFilePath))
            {
                StartCoroutine(ImageLoader());
                return;
            }

            if (underProcessDownloader.ContainsKey(uniqueHash))
            {
                StartCoroutine(WaitForExistingDownload());
                return;
            }

            underProcessDownloader.Add(uniqueHash, true);
            StartCoroutine(Downloader());
        }
        public static bool IsImageCached(string url)
        {
            if (string.IsNullOrEmpty(url))
                return false;

            try
            {
                url = new Uri(url).AbsoluteUri;
            }
            catch
            {
                return false;
            }

            string hash = CreateMD5(url);
            string path = filePath + hash + ".img";

            return File.Exists(path);
        }
        private IEnumerator WaitForExistingDownload()
        {
            while (!File.Exists(CacheFilePath))
                yield return null;

            StartCoroutine(ImageLoader());
        }

        private IEnumerator Downloader()
        {
            using (UnityWebRequest www = UnityWebRequest.Get(url))
            {
                var operation = www.SendWebRequest();

                while (!operation.isDone)
                {
                    progress = Mathf.FloorToInt(www.downloadProgress * 100);
                    onDownloadProgressChange?.Invoke(progress);
                    yield return null;
                }

                if (www.result != UnityWebRequest.Result.Success)
                {
                    Error(GetUserFriendlyError(www));
                    yield break;
                }

                File.WriteAllBytes(CacheFilePath, www.downloadHandler.data);

                onDownloadedAction?.Invoke();

                underProcessDownloader.Remove(uniqueHash);

                StartCoroutine(ImageLoader());
            }
        }

        private string GetUserFriendlyError(UnityWebRequest www)
        {
            switch (www.result)
            {
                case UnityWebRequest.Result.ConnectionError:
                    return "No Internet Connection. Please check your network.";

                case UnityWebRequest.Result.ProtocolError:
                    return "Unable to download image. Please try again.";

                case UnityWebRequest.Result.DataProcessingError:
                    return "Image data is corrupted.";

                default:
                    return "Something went wrong. Please try again.";
            }
        }

        private IEnumerator ImageLoader(Texture2D texture = null)
        {
            if (texture == null)
            {
                byte[] data = File.ReadAllBytes(CacheFilePath);
                texture = new Texture2D(2, 2);
                texture.LoadImage(data, true);
            }

            getTextureAction?.Invoke(texture);

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f));

            getSpriteAction?.Invoke(sprite);

            if (imageType != ImageType.None && targetObj != null)
            {
                switch (imageType)
                {
                    case ImageType.Renderer:
                        targetObj.GetComponent<Renderer>().sharedMaterial.mainTexture = texture;
                        break;

                    case ImageType.UiImage:
                        targetObj.GetComponent<Image>().sprite = sprite;
                        break;

                    case ImageType.UiRawImage:
                        targetObj.GetComponent<RawImage>().texture = texture;
                        break;
                }
            }

            onLoadedAction?.Invoke();

            success = true;

            yield return null;

            Finish();
        }

        private void SetLoadingImage()
        {
            if (targetObj == null) return;

            switch (imageType)
            {
                case ImageType.Renderer:
                    targetObj.GetComponent<Renderer>().sharedMaterial.mainTexture = loadingImage;
                    break;

                case ImageType.UiImage:
                    var image = targetObj.GetComponent<Image>();
                    image.sprite = Sprite.Create(loadingImage,
                        new Rect(0, 0, loadingImage.width, loadingImage.height),
                        new Vector2(.5f, .5f));
                    break;

                case ImageType.UiRawImage:
                    targetObj.GetComponent<RawImage>().texture = loadingImage;
                    break;
            }
        }

        public static string CreateMD5(string input)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] bytes = Encoding.ASCII.GetBytes(input);
                byte[] hash = md5.ComputeHash(bytes);

                StringBuilder sb = new StringBuilder();

                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("X2"));

                return sb.ToString();
            }
        }

        private void Error(string message)
        {
            success = false;

            Debug.Log("[ImageDownloader] " + message);

            onErrorAction?.Invoke(message);

            if (errorImage != null)
                StartCoroutine(ImageLoader(errorImage));
            else
                Finish();
        }

        private void Finish()
        {
            if (!cached && File.Exists(CacheFilePath))
                File.Delete(CacheFilePath);

            onEndAction?.Invoke();

            Destroy(gameObject, .5f);
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
        }
    }
}