using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Tools > Jigsaw > Build Android Test APK: a development APK that installs next to the Play Store copy
/// (package name + ".rctest", signed with this PC's debug key). Test ad units, the Remote Config debug overlay and the
/// 30 s fetch interval are on in development builds. Cloud sign-in does not work in this copy (its package is not
/// registered in Firebase). Package name, keystore, App Bundle and development settings are always put back.
/// </summary>
public static class AndroidTestBuild
{
    public const string PackageSuffix = ".rctest";
    public const string OutputPath = "Builds/Test/PicturePuzzle-rctest.apk";

    [MenuItem("Tools/Jigsaw/Build Android Test APK (installs side by side)")]
    public static void BuildFromMenu()
    {
        string result = Build();
        EditorUtility.DisplayDialog("Android test build", result, "OK");
    }

    /// <summary>Builds and returns a one-line result.</summary>
    public static string Build()
    {
        NamedBuildTarget android = NamedBuildTarget.Android;
        string id = PlayerSettings.GetApplicationIdentifier(android);
        bool customKeystore = PlayerSettings.Android.useCustomKeystore;
        bool appBundle = EditorUserBuildSettings.buildAppBundle;
        bool development = EditorUserBuildSettings.development;

        try
        {
            PlayerSettings.SetApplicationIdentifier(android, id + PackageSuffix);
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = true;

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            string line = report.summary.result == BuildResult.Succeeded
                ? "Built " + Path.GetFullPath(OutputPath) + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB, " +
                  report.summary.totalTime.TotalMinutes.ToString("F1") + " min)"
                : "Build " + report.summary.result + " with " + report.summary.totalErrors + " errors; see the Console.";
            Debug.Log("[AndroidTestBuild] " + line);
            return line;
        }
        finally
        {
            PlayerSettings.SetApplicationIdentifier(android, id);
            PlayerSettings.Android.useCustomKeystore = customKeystore;
            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.development = development;
            AssetDatabase.SaveAssets();
        }
    }
}
