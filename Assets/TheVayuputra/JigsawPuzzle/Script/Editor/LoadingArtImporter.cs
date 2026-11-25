// Import settings for the loading-screen and tab-screen art (Resources/UI/Loading, Resources/UI/Tabs): UI sprites without mipmaps,
// high-quality compression, and a 2048 cap so full-screen backgrounds stay light on Android.
using UnityEditor;

public sealed class LoadingArtImporter : AssetPostprocessor
{
    private static readonly string[] Folders = { "Assets/Resources/UI/Loading/", "Assets/Resources/UI/Tabs/", "Assets/Resources/UI/Coins/" };

    private void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        if (System.Array.Find(Folders, f => path.StartsWith(f)) == null)
            return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        importer.filterMode = UnityEngine.FilterMode.Bilinear;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.npotScale = TextureImporterNPOTScale.None;
    }
}
