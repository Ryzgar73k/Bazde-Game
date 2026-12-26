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
/// Çıktı: Builds/BazdeKurdo-v{bundleVersion}.apk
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

    public static void BuildStoreBatch()
    {
        var key = Environment.GetEnvironmentVariable("KURDO_KEY");
        var password = Environment.GetEnvironmentVariable("KURDO_PASS");
        if (!File.Exists(key) || string.IsNullOrEmpty(password)) throw new InvalidOperationException("Missing upload key");
        bool custom = PlayerSettings.Android.useCustomKeystore;
        string oldKey = PlayerSettings.Android.keystoreName, oldAlias = PlayerSettings.Android.keyaliasName;
        bool bundle = EditorUserBuildSettings.buildAppBundle;
        try
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = key;
            PlayerSettings.Android.keyaliasName = "upload";
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = password;
            if (BuildApk(true) == null || BuildApk() == null) throw new Exception("Build failed");
        }
        finally
        {
            PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
            PlayerSettings.Android.keystoreName = oldKey;
            PlayerSettings.Android.keyaliasName = oldAlias;
            PlayerSettings.Android.useCustomKeystore = custom;
            EditorUserBuildSettings.buildAppBundle = bundle;
        }
    }

    static string BuildApk(bool bundle = false)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            Debug.LogError("[AndroidReleaseBuilder] Build Settings'te sahne yok.");
            return null;
        }

        Directory.CreateDirectory("Builds");
        string output = $"Builds/BazdeKurdo-v{PlayerSettings.bundleVersion}.{(bundle ? "aab" : "apk")}";

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = bundle;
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
            Debug.Log($"[AndroidReleaseBuilder] Android hazır: {output} ({sum.totalSize / (1024 * 1024)} MB, {scenes.Length} sahne)");
            return output;
        }

        Debug.LogError($"[AndroidReleaseBuilder] Build başarısız: {sum.result}, hata sayısı: {sum.totalErrors}");
        return null;
    }
}
