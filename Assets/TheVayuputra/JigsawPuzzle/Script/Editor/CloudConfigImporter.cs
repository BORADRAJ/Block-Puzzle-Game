// Fills Resources/CloudConfig.asset from the google-services.json downloaded from the Firebase console.
using System.Collections.Generic;
using System.IO;
using JigsawPuzzleGame.Cloud;
using UnityEditor;
using UnityEngine;

internal static class CloudConfigImporter
{
    private const string AssetPath = "Assets/Resources/CloudConfig.asset";

    [MenuItem("Tools/Jigsaw/Cloud Save/Import google-services.json")]
    private static void Import()
    {
        string path = EditorUtility.OpenFilePanel("google-services.json", "", "json");
        if (path.Length == 0)
            return;
        string problem = Import(path);
        if (problem.Length > 0)
            EditorUtility.DisplayDialog("Cloud Save", problem, "OK");
        else
            EditorUtility.DisplayDialog("Cloud Save", "Connected to the Firebase project. You can build the game now.", "OK");
    }

    /// <summary>Returns what is wrong, or an empty text.</summary>
    public static string Import(string path)
    {
        Dictionary<string, object> json = CloudJson.ParseObject(File.ReadAllText(path));
        string projectId = CloudJson.Str(CloudJson.Map(json, "project_info"), "project_id");
        string package = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);
        if (projectId.Length == 0 || !json.TryGetValue("client", out object list) || !(list is List<object> clients))
            return "This is not a google-services.json file.";

        foreach (object item in clients)
        {
            Dictionary<string, object> client = item as Dictionary<string, object>;
            string name = CloudJson.Str(CloudJson.Map(CloudJson.Map(client, "client_info"), "android_client_info"), "package_name");
            if (name != package)
                continue;

            string apiKey = First(client, "api_key", "current_key", null);
            string web = First(client, "oauth_client", "client_id", 3);
            if (web.Length == 0)
                return "No web OAuth client in the file. In Firebase: Authentication > Sign-in method > enable Google, then download google-services.json again.";
            // The Android clients (SHA-1 fingerprints) are checked by Google at sign-in, not read by the game: they can be
            // added in Firebase later without a new build.
            if (First(client, "oauth_client", "client_id", 1).Length == 0)
                Debug.LogWarning("[CloudSave] No SHA-1 fingerprint registered yet: Google Sign-In fails on phones until the " +
                                 "upload key and Google Play's app signing key are added in Firebase project settings.");
            if (apiKey.Length == 0)
                return "No API key in the file.";

            CloudConfig config = AssetDatabase.LoadAssetAtPath<CloudConfig>(AssetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<CloudConfig>();
                AssetDatabase.CreateAsset(config, AssetPath);
            }
            config.projectId = projectId;
            config.apiKey = apiKey;
            config.webClientId = web;
            // Remote Config identifies the app by its Firebase app ID.
            config.appId = CloudJson.Str(CloudJson.Map(client, "client_info"), "mobilesdk_app_id");
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[CloudSave] CloudConfig updated.");
            return string.Empty;
        }
        return "The file has no app with the package name " + package + ". Add the Android app with exactly this name in Firebase.";
    }

    private static string First(Dictionary<string, object> client, string listName, string field, int? type)
    {
        if (client.TryGetValue(listName, out object list) && list is List<object> items)
            foreach (object item in items)
                if (item is Dictionary<string, object> map && (type == null || CloudJson.Int(map, "client_type") == type.Value))
                    return CloudJson.Str(map, field);
        return string.Empty;
    }
}
