using UnityEngine;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>
    /// Which Firebase project the game uses. Filled in from google-services.json by Tools/Jigsaw/Cloud Save/Import
    /// google-services.json. These values identify the project and are not secrets: access is protected by Google Sign-In
    /// and the Firestore rules.
    /// </summary>
    [CreateAssetMenu(menuName = "Jigsaw/Cloud Config", fileName = "CloudConfig")]
    public sealed class CloudConfig : ScriptableObject
    {
        public string projectId = string.Empty;
        public string apiKey = string.Empty;
        [Tooltip("OAuth client of type 'Web application' (client_type 3 in google-services.json).")]
        public string webClientId = string.Empty;
        [Tooltip("Firebase Android app ID (client_info.mobilesdk_app_id in google-services.json). Used by Remote Config.")]
        public string appId = string.Empty;

        private static CloudConfig current;

        private static CloudConfig Current => current != null ? current : current = Resources.Load<CloudConfig>("CloudConfig");

        public static bool IsConfigured => UseEmulator || (Current != null && !string.IsNullOrEmpty(Current.projectId) &&
            !string.IsNullOrEmpty(Current.apiKey) && !string.IsNullOrEmpty(Current.webClientId));

        public static string WebClientId => Current != null ? Current.webClientId : string.Empty;

        // ---------------------------------------------------------------- Remote Config (always the real services)

        /// <summary>True when Remote Config can be fetched: the project, key and Android app ID are all known.</summary>
        public static bool HasRemoteConfig => Current != null && !string.IsNullOrEmpty(Current.projectId) &&
            !string.IsNullOrEmpty(Current.apiKey) && !string.IsNullOrEmpty(Current.appId);
        public static string FirebaseAppId => Current != null ? Current.appId : string.Empty;
        public static string FirebaseApiKey => Current != null ? Current.apiKey : string.Empty;
        public static string InstallationsUrl =>
            "https://firebaseinstallations.googleapis.com/v1/projects/" + Current.projectId + "/installations";
        public static string RemoteConfigFetchUrl =>
            "https://firebaseremoteconfig.googleapis.com/v1/projects/" + Current.projectId + "/namespaces/firebase:fetch";

        // ---------------------------------------------------------------- local Firebase emulator (editor tests only)

#if UNITY_EDITOR
        public const string EmulatorPref = "BP_CloudEmulator"; // host, e.g. 127.0.0.1; empty: the real services
        private static string Host => UnityEditor.EditorPrefs.GetString(EmulatorPref, string.Empty);
        public static bool UseEmulator => !string.IsNullOrEmpty(Host);
        private static string AuthRoot => UseEmulator ? "http://" + Host + ":9099/identitytoolkit.googleapis.com" : "https://identitytoolkit.googleapis.com";
        private static string TokenRoot => UseEmulator ? "http://" + Host + ":9099/securetoken.googleapis.com" : "https://securetoken.googleapis.com";
        private static string StoreRoot => UseEmulator ? "http://" + Host + ":8080" : "https://firestore.googleapis.com";
#else
        public static bool UseEmulator => false;
        private const string AuthRoot = "https://identitytoolkit.googleapis.com";
        private const string TokenRoot = "https://securetoken.googleapis.com";
        private const string StoreRoot = "https://firestore.googleapis.com";
#endif
        private static string ProjectId => UseEmulator ? "demo-puzzle" : Current.projectId;
        private static string ApiKey => UseEmulator ? "demo-key" : Current.apiKey;

        public static string SignInUrl => AuthRoot + "/v1/accounts:signInWithIdp?key=" + ApiKey;
        public static string TokenUrl => TokenRoot + "/v1/token?key=" + ApiKey;

        /// <summary>projects/x/databases/(default)/documents</summary>
        public static string DocumentsPath => "projects/" + ProjectId + "/databases/(default)/documents";
        public static string StoreUrl => StoreRoot + "/v1/" + DocumentsPath;
    }
}
