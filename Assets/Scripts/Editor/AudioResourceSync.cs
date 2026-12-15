using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Audio/ altındaki checkp.mp3, jump.mp3 veya idare.mp3 güncellendiğinde
/// otomatik olarak Assets/Resources/Audio/ altına senkronize eder.
/// </summary>
public class AudioResourceSync : AssetPostprocessor
{
    private static readonly string[] SyncedFiles = { "checkp.mp3", "jump.mp3", "idare.mp3", "coin.mp3", "starter.mp3", "level12final.mp3", "big-jump.mp3", "hii.wav", "cartoon-hammer.mp3" };

    static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        foreach (string assetPath in importedAssets)
        {
            string norm = assetPath.Replace('\\', '/');
            if (!norm.StartsWith("Assets/Audio/")) continue;

            string fileName = Path.GetFileName(norm);
            bool match = false;
            for (int i = 0; i < SyncedFiles.Length; i++)
                if (string.Equals(fileName, SyncedFiles[i], System.StringComparison.OrdinalIgnoreCase))
                    match = true;

            if (!match) continue;

            string dstDir = "Assets/Resources/Audio";
            if (!Directory.Exists(dstDir)) Directory.CreateDirectory(dstDir);
            string dstPath = $"{dstDir}/{fileName}";
            File.Copy(norm, dstPath, overwrite: true);
            AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceUpdate);
        }
    }

    void OnPreprocessAudio()
    {
        string norm = assetPath.Replace('\\', '/');
        if (!norm.StartsWith("Assets/Resources/Audio/")) return;

        var importer = (AudioImporter)assetImporter;
        string fn = Path.GetFileName(norm).ToLowerInvariant();
        string lower = norm.ToLowerInvariant();
        bool isMusic = lower.Contains("/audio/music/") || fn.StartsWith("bgm_")
            || fn.Contains("starter") || fn.Contains("level12final");

        var settings = importer.defaultSampleSettings;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = isMusic ? 0.65f : 0.72f;
        settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.preloadAudioData = !isMusic;
        importer.defaultSampleSettings = settings;
        importer.forceToMono = !isMusic;
    }
}
