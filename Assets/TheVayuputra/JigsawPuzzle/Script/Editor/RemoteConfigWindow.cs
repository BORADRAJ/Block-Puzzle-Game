using JigsawPuzzleGame;
using UnityEditor;
using UnityEngine;
using RC = JigsawPuzzleGame.FirebaseRemoteConfigManager;

/// <summary>
/// Tools > Jigsaw > Remote Config: the active value of every Remote Config parameter, where it comes from
/// (in-app default, Firebase, or a local test override), and the ad rules that result. In Play mode it can fetch now
/// and force values locally to try each Console setting without publishing it.
/// </summary>
public sealed class RemoteConfigWindow : EditorWindow
{
    private Vector2 scroll;

    [MenuItem("Tools/Jigsaw/Remote Config")]
    private static void Open() => GetWindow<RemoteConfigWindow>("Remote Config");

    private void OnInspectorUpdate() => Repaint();

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Firebase app", JigsawPuzzleGame.Cloud.CloudConfig.FirebaseAppId);
        EditorGUILayout.LabelField("Last fetch", RC.LastFetchUtc.HasValue ? RC.LastFetchUtc.Value.ToLocalTime().ToString("g") : "never");
        EditorGUILayout.LabelField("Status", RC.LastFetchStatus);
        EditorGUILayout.LabelField("Template version", RC.TemplateVersion.Length > 0 ? RC.TemplateVersion : "-");
        EditorGUILayout.LabelField("Fetch interval", RC.MinimumFetchIntervalSeconds + " s (release builds " + RC.ReleaseFetchIntervalSeconds + " s)");
        if (Application.isPlaying)
            EditorGUILayout.LabelField("First launch", RC.IsFirstSession ? "yes" : "no");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Parameters", EditorStyles.boldLabel);
        foreach (string key in RC.Keys.All)
            DrawParameter(key);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Resulting ad rules", EditorStyles.boldLabel);
        Rule("Interstitials", RemoteAdConfig.InterstitialBlockReason ?? "on, interval " + RemoteAdConfig.InterstitialIntervalSeconds + " s");
        Rule("Game-start interstitial", RemoteAdConfig.StartupInterstitialAllowed ? "on" : "off");
        Rule("Startup native ad", RemoteAdConfig.StartupNativeAdAllowed ? "on, wait " + RemoteAdConfig.WaitTimeSeconds + " s" : "off");
        Rule("Play-time countdown ad", RemoteAdConfig.PlayAreaCountingAdAllowed ? "on" : "off");
        Rule("App Open", RemoteAdConfig.AppOpenBlockReason ?? "on");
        Rule("Banner", RemoteAdConfig.BannerAllowed ? "on" : "off");
        if (Application.isPlaying)
            Rule("Last interstitial check", InterstitialAds.LastSkipReason ?? "available");

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(!Application.isPlaying || RC.Instance == null))
        {
            if (GUILayout.Button("Fetch and activate now"))
                _ = RC.Instance.FetchAndActivate(force: true);
        }
        if (GUILayout.Button("Clear test overrides"))
            RC.ClearDebugOverrides();
        if (GUILayout.Button("Forget activated values (as a fresh install)"))
            RC.ClearSavedState();
        EditorGUILayout.HelpBox("Overrides are local test values (Editor and development builds only). In the Editor they " +
                                "stay set across Play sessions until cleared, so startup settings can be tried too. " +
                                "Real changes are made in the Firebase Console.", MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    private static void DrawParameter(string key)
    {
        string type = RC.GetValueType(key);
        string value = RC.GetStringValue(key);
        string source = RC.GetSource(key).ToString().ToLowerInvariant();
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(key, GUILayout.Width(170));
            EditorGUILayout.LabelField(type, GUILayout.Width(65));
            if (Application.isPlaying)
            {
                string edited;
                if (type == "BOOLEAN")
                    edited = EditorGUILayout.Toggle(RC.GetBooleanValue(key), GUILayout.Width(20)) ? "true" : "false";
                else
                    edited = EditorGUILayout.DelayedTextField(value, GUILayout.Width(80));
                if (edited != value)
                    RC.SetDebugOverride(key, edited);
            }
            else
            {
                EditorGUILayout.LabelField(value, GUILayout.Width(80));
            }
            EditorGUILayout.LabelField(source + " (default " + RC.GetDefaultValue(key) + ")");
        }
    }

    private static void Rule(string name, string state)
    {
        EditorGUILayout.LabelField(name, state);
    }
}
