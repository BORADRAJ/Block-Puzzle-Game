// Level pictures ship as their original JPG files (StreamingAssets/LevelImages) instead of compressed textures:
// identical to the source art and about a third of the size. The build stops if a level still uses a texture.
using System.Collections.Generic;
using System.IO;
using JigsawPuzzleGame;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal sealed class LevelPictureFiles : IPreprocessBuildWithReport
{
    private const string Root = "Assets/StreamingAssets/LevelImages";

    public int callbackOrder => 0;

    [MenuItem("Tools/Jigsaw/Level Pictures/Ship As Original Files")]
    public static void MoveAll()
    {
        int moved = 0, levels = 0;
        var done = new Dictionary<string, string>(); // original path -> file path

        // Target folders must exist in the asset database before files can move into them.
        foreach (string guid in AssetDatabase.FindAssets("t:Level"))
        {
            Level level = AssetDatabase.LoadAssetAtPath<Level>(AssetDatabase.GUIDToAssetPath(guid));
            if (level == null || level.useWebImage || level.levelImage == null)
                continue;
            string source = AssetDatabase.GetAssetPath(level.levelImage);
            EnsureFolder(Root + "/" + Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(source))));
        }

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Level"))
            {
                Level level = AssetDatabase.LoadAssetAtPath<Level>(AssetDatabase.GUIDToAssetPath(guid));
                if (level == null || level.useWebImage || level.levelImage == null)
                    continue;

                string source = AssetDatabase.GetAssetPath(level.levelImage);
                if (!done.TryGetValue(source, out string file))
                {
                    // Levels/Collection_3/Levels/Image_5.jpg -> LevelImages/Collection_3/Image_5.jpg
                    string collection = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(source)));
                    file = "LevelImages/" + collection + "/" + Path.GetFileName(source);
                    string target = "Assets/StreamingAssets/" + file;
                    string error = File.Exists(target) ? "exists" : AssetDatabase.MoveAsset(source, target);
                    if (error.Length > 0)
                    {
                        Debug.LogError("[LevelPictures] " + source + ": " + error);
                        continue;
                    }
                    done[source] = file;
                    moved++;
                }
                level.imageFile = file;
                level.levelImage = null;
                EditorUtility.SetDirty(level);
                levels++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LevelPictures] " + moved + " pictures moved, " + levels + " levels updated.");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        var missing = new List<string>();
        int textures = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Level"))
        {
            Level level = AssetDatabase.LoadAssetAtPath<Level>(AssetDatabase.GUIDToAssetPath(guid));
            if (level == null || level.useWebImage)
                continue;
            if (level.levelImage != null)
                textures++;
            else if (string.IsNullOrEmpty(level.imageFile) || !File.Exists("Assets/StreamingAssets/" + level.imageFile))
                missing.Add(AssetDatabase.GetAssetPath(level));
        }
        if (missing.Count > 0)
            throw new BuildFailedException("Level pictures missing: " + string.Join(", ", missing));
        if (textures > 0)
            throw new BuildFailedException(textures + " levels still use a picture texture (adds about 0.65 MB each). " +
                                           "Run Tools/Jigsaw/Level Pictures/Ship As Original Files, then build again.");
    }

    // ---------------------------------------------------------------- inspector preview

    private static readonly Dictionary<string, Texture2D> previews = new Dictionary<string, Texture2D>();

    /// <summary>The level's picture for inspector previews, whichever way it is stored.</summary>
    public static Texture2D Preview(Level level)
    {
        if (level.levelImage != null)
            return level.levelImage.texture;
        if (string.IsNullOrEmpty(level.imageFile))
            return null;
        if (previews.TryGetValue(level.imageFile, out Texture2D cached) && cached != null)
            return cached;
        string path = "Assets/StreamingAssets/" + level.imageFile;
        if (!File.Exists(path))
            return null;
        Texture2D texture = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
        texture.LoadImage(File.ReadAllBytes(path));
        previews[level.imageFile] = texture;
        return texture;
    }
}
