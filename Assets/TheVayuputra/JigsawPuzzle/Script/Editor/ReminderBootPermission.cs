using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// The daily reminders re-arm after a phone restart, which needs RECEIVE_BOOT_COMPLETED. Google Mobile Ads marks that
/// permission tools:node="remove" (to strip WorkManager's), and a library's marker beats the CloudSave plugin's own
/// declaration. The app's launcher manifest outranks every library, so the permission is declared there.
/// </summary>
internal sealed class ReminderBootPermission : IPostGenerateGradleAndroidProject
{
    private const string Permission = "android.permission.RECEIVE_BOOT_COMPLETED";
    private const string AndroidNs = "http://schemas.android.com/apk/res/android";

    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string manifest = Path.GetFullPath(Path.Combine(unityLibraryPath, "..", "launcher", "src", "main", "AndroidManifest.xml"));
        if (!File.Exists(manifest))
        {
            Debug.LogWarning("[Reminders] Launcher manifest not found; reminders will not re-arm after a restart: " + manifest);
            return;
        }

        var doc = new XmlDocument();
        doc.Load(manifest);
        XmlElement root = doc.DocumentElement;
        foreach (XmlNode node in root.SelectNodes("uses-permission"))
            if (node is XmlElement e && e.GetAttribute("name", AndroidNs) == Permission)
                return; // already there

        XmlElement permission = doc.CreateElement("uses-permission");
        permission.SetAttribute("name", AndroidNs, Permission);
        root.PrependChild(permission);
        doc.Save(manifest);
    }
}
