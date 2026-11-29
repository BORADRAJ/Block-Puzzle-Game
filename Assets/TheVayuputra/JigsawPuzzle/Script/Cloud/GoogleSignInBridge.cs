using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>
    /// Google's own sign-in sheet (Android Credential Manager). Gives a Google ID token, which is exchanged once for a
    /// Firebase session and not stored.
    /// </summary>
    public static class GoogleSignInBridge
    {
        public struct Result
        {
            public string idToken;
            public string error; // empty when idToken is set; "cancelled" when the player closed the sheet
        }

#if UNITY_EDITOR
        /// <summary>Tests only: which test account the emulator signs in with.</summary>
        public const string TestUserPref = "BP_CloudTestUser";

        public static Task<Result> GetIdToken()
        {
            string user = UnityEditor.EditorPrefs.GetString(TestUserPref, string.Empty);
            if (!CloudConfig.UseEmulator || string.IsNullOrEmpty(user))
                return Task.FromResult(new Result { error = "editor" });
            // The auth emulator accepts an unsigned token.
            return Task.FromResult(new Result
            {
                idToken = CloudJson.Write(new Dictionary<string, object>
                {
                    ["sub"] = user, ["email"] = user + "@example.com", ["email_verified"] = true, ["name"] = "Test " + user,
                }),
            });
        }

        public static void SignOut() { }
#elif UNITY_ANDROID
        public static Task<Result> GetIdToken()
        {
            TaskCompletionSource<Result> done = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass java = new AndroidJavaClass("com.playcity.cloudsave.GoogleSignIn"))
                    java.CallStatic("signIn", activity, CloudConfig.WebClientId, new Listener(done));
            }
            catch (AndroidJavaException e)
            {
                done.TrySetResult(new Result { error = e.Message });
            }
            return done.Task;
        }

        /// <summary>Lets the player choose another account next time.</summary>
        public static void SignOut()
        {
            try
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass java = new AndroidJavaClass("com.playcity.cloudsave.GoogleSignIn"))
                    java.CallStatic("signOut", activity);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("[CloudSave] " + e.Message);
            }
        }

        private sealed class Listener : AndroidJavaProxy
        {
            private readonly TaskCompletionSource<Result> done;

            public Listener(TaskCompletionSource<Result> done) : base("com.playcity.cloudsave.GoogleSignIn$Listener")
            {
                this.done = done;
            }

            // Called on an Android thread; the awaiting code continues on Unity's main thread.
            [UnityEngine.Scripting.Preserve]
            public void onResult(string idToken, string error)
            {
                done.TrySetResult(new Result { idToken = idToken, error = error });
            }
        }
#else
        public static Task<Result> GetIdToken() => Task.FromResult(new Result { error = "unsupported" });
        public static void SignOut() { }
#endif
    }
}
