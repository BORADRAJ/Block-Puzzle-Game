// Import settings for the loading-screen art in Assets/Resources/UI/Loading: UI sprites without mipmaps,
// high-quality compression, and a 2048 cap so full-screen backgrounds stay light on Android.
using UnityEditor;

public sealed class LoadingArtImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Resources/UI/Loading/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(Folder))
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
