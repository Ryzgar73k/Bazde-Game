using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Build Settings'teki tüm sahnelerle (MainMenu + Level1-12) Android APK üretir.
/// Menü: Tools/Parkur/APK Olustur (Release)   |   Batch: -executeMethod AndroidReleaseBuilder.BuildApkBatch
/// Çıktı: Builds/BazdeParkur-v{bundleVersion}.apk
/// </summary>
public static class AndroidReleaseBuilder
{
    [MenuItem("Tools/Parkur/APK Olustur (Release)")]
    public static void BuildApkFromMenu()
    {
        string path = BuildApk();
        if (!string.IsNullOrEmpty(path))
            EditorUtility.RevealInFinder(path);
    }

    public static void BuildApkBatch()
    {
        string path = BuildApk();
        EditorApplication.Exit(string.IsNullOrEmpty(path) ? 1 : 0);
    }

    static string BuildApk()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            Debug.LogError("[AndroidReleaseBuilder] Build Settings'te sahne yok.");
            return null;
        }

        Directory.CreateDirectory("Builds");
        string output = $"Builds/BazdeParkur-v{PlayerSettings.bundleVersion}.apk";

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.development = false;
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.CompressWithLz4HC
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary sum = report.summary;
        if (sum.result == BuildResult.Succeeded)
        {
            Debug.Log($"[AndroidReleaseBuilder] APK hazır: {output} ({sum.totalSize / (1024 * 1024)} MB, {scenes.Length} sahne)");
            return output;
        }

        Debug.LogError($"[AndroidReleaseBuilder] Build başarısız: {sum.result}, hata sayısı: {sum.totalErrors}");
        return null;
    }
}
