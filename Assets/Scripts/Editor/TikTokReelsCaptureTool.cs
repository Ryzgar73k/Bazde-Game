using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor tetikleyicisi: Menüden, CLI'dan (-executeMethod) veya UserSettings/tiktok_reels_trigger.txt
/// üzerinden Play Mode'u başlatır ve TikTokReelsRuntimeDriver ile 9:16 (1080x1920)
/// çok açılı, ışınlamalı, Kürtçe arayüzlü çekimleri otomatik yakalar.
/// </summary>
[InitializeOnLoad]
public static class TikTokReelsCaptureTool
{
    private const string TriggerRelPath = "UserSettings/tiktok_reels_trigger.txt";

    static TikTokReelsCaptureTool()
    {
        EditorApplication.delayCall += TryStartPendingCapture;
    }

    [MenuItem("Tools/Parkur/TikTok Reels 9:16 Cekimi Baslat")]
    public static void StartReelsCaptureMenu()
    {
        ArmAndPlay(autoClose: false);
    }

    public static void StartReelsCaptureFromCLI()
    {
        Debug.Log("[TikTokReelsCaptureTool] CLI uzerinden cok acili 9:16 cekim baslatiliyor...");
        ArmAndPlay(autoClose: true);
    }

    private static void ArmAndPlay(bool autoClose)
    {
        string root = Directory.GetCurrentDirectory();
        Directory.CreateDirectory(Path.Combine(root, "UserSettings"));
        File.WriteAllText(Path.Combine(root, TikTokReelsRuntimeDriver.ActiveMarkerRelPath), "1");
        if (autoClose)
            File.WriteAllText(Path.Combine(root, TikTokReelsRuntimeDriver.AutoCloseMarkerRelPath), "1");

        Loc.CurrentLanguage = Loc.Language.Kurdish;
        EditorApplication.delayCall += () =>
        {
            EditorApplication.isPlaying = true;
        };
    }

    private static void TryStartPendingCapture()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        string root = Directory.GetCurrentDirectory();
        string trigger = Path.Combine(root, TriggerRelPath);
        if (!File.Exists(trigger)) return;

        string content = "";
        try { content = File.ReadAllText(trigger); File.Delete(trigger); } catch { return; }

        bool autoClose = content.Contains("autoclose");
        Debug.Log("[TikTokReelsCaptureTool] Otomatik cok acili 9:16 Reels cekimi baslatiliyor...");
        ArmAndPlay(autoClose);
    }
}
