using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ana menü sahnesini (kamera + MainMenuUI) üretir ve Build Settings sırasını
/// MainMenu (0), Level1..Level10 (1..10) olacak şekilde düzenler.
/// Kullanıcının açık sahnelerini ve aktif sahnesini işlem sonunda aynen geri yükler.
/// </summary>
public static class MainMenuBuilder
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Tools/Parkur/Ana Menu Sahnesini Olustur")]
    public static void CreateMainMenuScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[MainMenuBuilder] Play Mode açıkken sahne üretilemez. Önce oyunu durdur.");
            return;
        }

        // Açık sahnelerin tam kurulumunu (dosya yolları + aktif sahne) hatırla.
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();

        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        var cameraGO = new GameObject("Main Camera");
        cameraGO.tag = "MainCamera";
        var camera = cameraGO.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.03f, 0.06f, 1f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        cameraGO.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        cameraGO.AddComponent<AudioListener>();
        SceneManager.MoveGameObjectToScene(cameraGO, menuScene);

        var menuGO = new GameObject("MainMenuUI");
        menuGO.AddComponent<MainMenuUI>();
        SceneManager.MoveGameObjectToScene(menuGO, menuScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MainMenuScenePath) ?? "Assets/Scenes");
        bool saved = EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
        if (!saved)
        {
            Debug.LogError("[MainMenuBuilder] Ana menü sahnesi kaydedilemedi: " + MainMenuScenePath);
            RestorePreviousSetup(previousSetup);
            return;
        }

        RestorePreviousSetup(previousSetup);

        ApplyBuildSettingsOrder();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[MainMenuBuilder] Ana menü sahnesi hazır: " + MainMenuScenePath +
            " • Build Settings: MainMenu = 0, Level1-10 = 1-10.");
    }

    /// <summary>Üretimden önce açık olan sahne kurulumunu geri yükler.</summary>
    private static void RestorePreviousSetup(SceneSetup[] previousSetup)
    {
        if (previousSetup != null && previousSetup.Length > 0)
        {
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            return;
        }

        // Daha önce açık sahne yoksa en azından oyunun ilk bölümünü aç.
        string firstLevelPath = "Assets/Scenes/" + LevelCatalog.FirstLevelSceneName + ".unity";
        if (File.Exists(firstLevelPath))
            EditorSceneManager.OpenScene(firstLevelPath, OpenSceneMode.Single);
    }

    /// <summary>MainMenu = 0, Level1..Level10 = 1..10; diğer sahneler sona eklenir.</summary>
    public static void ApplyBuildSettingsOrder()
    {
        var ordered = new List<EditorBuildSettingsScene>();
        var addedPaths = new HashSet<string>();

        void AddIfExists(string path)
        {
            if (!File.Exists(path)) return;
            if (!addedPaths.Add(path)) return;
            ordered.Add(new EditorBuildSettingsScene(path, true));
        }

        AddIfExists(MainMenuScenePath);

        for (int i = 1; i <= LevelCatalog.LevelCount; i++)
            AddIfExists($"Assets/Scenes/Level{i}.unity");

        // Görev kapsamı dışındaki mevcut sahneleri kaybetme; sona ekle.
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene == null || string.IsNullOrEmpty(scene.path)) continue;
            if (!addedPaths.Add(scene.path)) continue;
            ordered.Add(new EditorBuildSettingsScene(scene.path, scene.enabled));
        }

        EditorBuildSettings.scenes = ordered.ToArray();
    }

    [MenuItem("Tools/Parkur/Build Settings Sirasini Duzelt")]
    public static void FixBuildSettingsOrder()
    {
        ApplyBuildSettingsOrder();
        AssetDatabase.SaveAssets();
        Debug.Log("[MainMenuBuilder] Build Settings sırası düzeltildi (MainMenu = 0, Level1-10 = 1-10).");
    }
}
