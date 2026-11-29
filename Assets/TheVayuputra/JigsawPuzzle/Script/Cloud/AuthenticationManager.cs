using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace JigsawPuzzleGame.Cloud
{
    public enum SignInResult { Success, Cancelled, Offline, NotAvailable, Failed }

    /// <summary>
    /// The player's account: Google Sign-In, exchanged for a Firebase Authentication session. The Firebase UID is the only
    /// account identifier the game uses. The session survives restarts; short-lived tokens stay in memory only.
    /// </summary>
    public static class AuthenticationManager
    {
        private static bool loaded;
        private static string uid = string.Empty, displayName = string.Empty, refreshToken = string.Empty;
        private static string idToken = string.Empty;
        private static float idTokenUntil;
        private static Task<SignInResult> signingIn;
        private static Task<CloudResponse> refreshing;

        public static event Action Changed;

        public static bool IsSignedIn { get { Load(); return uid.Length > 0; } }
        public static string Uid { get { Load(); return uid; } }
        public static string DisplayName { get { Load(); return displayName; } }

        /// <summary>Why the last sign-in failed, in Google's or Firebase's own words; empty after a success or a cancel.</summary>
        public static string LastSignInError { get; private set; } = string.Empty;

        // ---------------------------------------------------------------- session

        private static void Load()
        {
            if (loaded)
                return;
            loaded = true;
            Dictionary<string, object> saved = CloudJson.ParseObject(SecureStore.Read());
            uid = CloudJson.Str(saved, "uid");
            displayName = CloudJson.Str(saved, "name");
            refreshToken = CloudJson.Str(saved, "refresh");
            if (uid.Length == 0 || refreshToken.Length == 0)
                uid = displayName = refreshToken = string.Empty;
        }

        private static void Store()
        {
            SecureStore.Write(CloudJson.Write(new Dictionary<string, object>
            {
                ["uid"] = uid, ["name"] = displayName, ["refresh"] = refreshToken,
            }));
        }

        /// <summary>Ends the session on this device. Cloud data and the local game are not touched here.</summary>
        public static void SignOut()
        {
            Load();
            uid = displayName = refreshToken = idToken = string.Empty;
            idTokenUntil = 0f;
            SecureStore.Clear();
            GoogleSignInBridge.SignOut();
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- sign in

        /// <summary>Opens Google Sign-In. A second call while it is open waits for the same result.</summary>
        public static Task<SignInResult> SignIn()
        {
            if (signingIn == null || signingIn.IsCompleted)
                signingIn = DoSignIn();
            return signingIn;
        }

        private static async Task<SignInResult> DoSignIn()
        {
            Load();
            if (!CloudConfig.IsConfigured)
                return SignInResult.NotAvailable;

            LastSignInError = string.Empty;
            GoogleSignInBridge.Result google = await GoogleSignInBridge.GetIdToken();
            if (string.IsNullOrEmpty(google.idToken))
            {
                Debug.LogWarning("[CloudSave] Google Sign-In: " + google.error);
                if (google.error != "cancelled")
                    LastSignInError = "Google: " + google.error;
                switch (google.error)
                {
                    case "cancelled": return SignInResult.Cancelled;
                    case "editor":
                    case "unsupported": return SignInResult.NotAvailable;
                    case "offline": return SignInResult.Offline;
                    default: return SignInResult.Failed;
                }
            }

            string body = CloudJson.Write(new Dictionary<string, object>
            {
                ["postBody"] = "id_token=" + UnityWebRequest.EscapeURL(google.idToken) + "&providerId=google.com",
                ["requestUri"] = "http://localhost",
                ["returnSecureToken"] = true,
                ["returnIdpCredential"] = true,
            });
            CloudResponse r = await CloudHttp.Send("POST", CloudConfig.SignInUrl, body, "application/json", null);
            if (!r.Ok)
            {
                Debug.LogWarning("[CloudSave] Firebase sign-in failed: " + r.code + " " + r.message);
                LastSignInError = "Firebase: " + r.code + " " + r.message;
                return r.error == CloudError.Offline ? SignInResult.Offline : SignInResult.Failed;
            }

            string newUid = CloudJson.Str(r.json, "localId"), newRefresh = CloudJson.Str(r.json, "refreshToken");
            if (newUid.Length == 0 || newRefresh.Length == 0)
                return SignInResult.Failed;
            uid = newUid;
            refreshToken = newRefresh;
            displayName = CloudJson.Str(r.json, "displayName");
            SetIdToken(CloudJson.Str(r.json, "idToken"), CloudJson.Str(r.json, "expiresIn"));
            Store();
            Changed?.Invoke();
            return SignInResult.Success;
        }

        // ---------------------------------------------------------------- tokens

        /// <summary>A valid token for the signed-in account, refreshed when needed.</summary>
        public static async Task<CloudResponse> GetToken(bool forceRefresh = false)
        {
            Load();
            if (uid.Length == 0)
                return new CloudResponse { error = CloudError.Unauthorized };
            if (!forceRefresh && idToken.Length > 0 && Time.realtimeSinceStartup < idTokenUntil)
                return new CloudResponse { message = idToken };
            if (refreshing == null || refreshing.IsCompleted)
                refreshing = Refresh();
            return await refreshing;
        }

        private static async Task<CloudResponse> Refresh()
        {
            string forUid = uid;
            string body = "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(refreshToken);
            CloudResponse r = await CloudHttp.Send("POST", CloudConfig.TokenUrl, body, "application/x-www-form-urlencoded", null);
            if (forUid != uid)
                return new CloudResponse { error = CloudError.Unauthorized }; // signed out or changed meanwhile
            if (r.Ok)
            {
                string rotated = CloudJson.Str(r.json, "refresh_token");
                if (rotated.Length > 0 && rotated != refreshToken)
                {
                    refreshToken = rotated;
                    Store();
                }
                SetIdToken(CloudJson.Str(r.json, "id_token"), CloudJson.Str(r.json, "expires_in"));
                return new CloudResponse { message = idToken };
            }

            // The account was deleted, disabled or signed out elsewhere: ask to sign in again. The local game stays.
            if (r.code == 400 && (r.message.Contains("TOKEN_EXPIRED") || r.message.Contains("USER_NOT_FOUND") ||
                r.message.Contains("USER_DISABLED") || r.message.Contains("INVALID_REFRESH_TOKEN")))
            {
                SignOut();
                return new CloudResponse { error = CloudError.Unauthorized, message = r.message };
            }
            return r;
        }

        private static void SetIdToken(string token, string expiresIn)
        {
            idToken = token;
            if (!int.TryParse(expiresIn, out int seconds))
                seconds = 3600;
            idTokenUntil = Time.realtimeSinceStartup + Mathf.Max(30, seconds - 300);
        }

#if UNITY_EDITOR
        /// <summary>Tests only: behave like a fresh start of the app.</summary>
        public static void ReloadForTesting()
        {
            loaded = false;
            uid = displayName = refreshToken = idToken = string.Empty;
            idTokenUntil = 0f;
        }
#endif
    }
}
