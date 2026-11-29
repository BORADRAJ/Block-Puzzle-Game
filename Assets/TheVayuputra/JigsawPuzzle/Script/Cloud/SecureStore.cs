using System;
using UnityEngine;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>
    /// Keeps the sign-in session between launches. On Android it is encrypted with a key that never leaves the phone's
    /// Keystore; only the encrypted text is in PlayerPrefs. Restored on another phone it cannot be read, and the player
    /// simply signs in again. In the editor it lasts for the editor session only.
    /// </summary>
    public static class SecureStore
    {
        private const string Key = "JigsawPuzzleGame_Cloud_Session";

        public static void Write(string value)
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(Key, value);
#elif UNITY_ANDROID
            try
            {
                using (AndroidJavaClass java = new AndroidJavaClass("com.playcity.cloudsave.SecureText"))
                    PlayerPrefs.SetString(Key, java.CallStatic<string>("encrypt", value));
                PlayerPrefs.Save();
            }
            catch (AndroidJavaException e)
            {
                // Never fall back to plain text: without it the player signs in again next time.
                Debug.LogWarning("[CloudSave] Session not stored: " + e.Message);
            }
#endif
        }

        public static string Read()
        {
#if UNITY_EDITOR
            return UnityEditor.SessionState.GetString(Key, string.Empty);
#elif UNITY_ANDROID
            string stored = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(stored))
                return string.Empty;
            try
            {
                using (AndroidJavaClass java = new AndroidJavaClass("com.playcity.cloudsave.SecureText"))
                    return java.CallStatic<string>("decrypt", stored);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[CloudSave] Session not readable on this device: " + e.Message);
                return string.Empty;
            }
#else
            return string.Empty;
#endif
        }

        public static void Clear()
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(Key);
#else
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
#endif
        }
    }
}
