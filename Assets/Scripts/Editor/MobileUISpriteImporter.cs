using UnityEditor;

/// <summary>
/// Assets/Resources/UI/Mobile/ altındaki mobil arayüz görsellerini otomatik olarak
/// Sprite (2D and UI), şeffaf alfa ve mipmap kapalı (keskin görünüm) olarak içe aktarır.
/// </summary>
public class MobileUISpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("Assets/Resources/UI/Mobile/"))
            return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 512;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
