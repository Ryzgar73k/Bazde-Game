using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Resources/UI altındaki Zagros Low-Poly UI görsellerini otomatik olarak
/// Sprite (2D and UI) ve uygun 9-slice kenarlıklarıyla içe aktarır.
/// </summary>
public class ZagrosUISpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath)) return;
        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.StartsWith("Assets/Resources/UI/")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        if (normalized.Contains("ui_panel_obsidian"))
            importer.spriteBorder = new Vector4(36, 36, 36, 36);
        else if (normalized.Contains("ui_panel_hud"))
            importer.spriteBorder = new Vector4(26, 26, 26, 26);
        else if (normalized.Contains("ui_btn_"))
            importer.spriteBorder = new Vector4(28, 28, 28, 28);
    }
}
