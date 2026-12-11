using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ses klipleri yalnizca Assets/Resources/Audio/ altinda tutulur (calisma zamani
/// Resources.Load ile yuklenir). Eskiden ayni dosyalar Assets/Audio/ altinda ikinci
/// kez duruyordu ve bir AssetPostprocessor bunlari kopyaliyordu; tek kaynak kuralina
/// gecildiginde kopya klasor ve senkron adimi kaldirildi.
///
/// Bu dosyanin kalan gorevi: Resources/Audio icindeki klipler icin import ayarlarini
/// (sikistirma, kalite, yukleme tipi) otomatik uygulamak.
/// </summary>
public class AudioResourceSync : AssetPostprocessor
{
    const string ResourcesAudioDir = "Assets/Resources/Audio/";

    void OnPreprocessAudio()
    {
        string norm = assetPath.Replace('\\', '/');
        if (!norm.StartsWith(ResourcesAudioDir)) return;

        var importer = (AudioImporter)assetImporter;
        string fn = Path.GetFileName(norm).ToLowerInvariant();
        bool isLongMusic = fn.Contains("starter") || fn.Contains("level12final");

        var settings = importer.defaultSampleSettings;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = isLongMusic ? 0.65f : 0.72f;
        settings.loadType = isLongMusic ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        settings.preloadAudioData = !isLongMusic;
        importer.defaultSampleSettings = settings;
    }
}
