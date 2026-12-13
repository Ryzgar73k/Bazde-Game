using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Kürdistan doğa, dağ, vadi, su/sis/bulut, uzak kale/yayla köyü, ada kaya kökleri,
/// Newroz ateş çanakları, başlangıç/checkpoint meşaleleri ve hafif URP dalgalanan bayrağı
/// mevcut parkura dokunmadan sahneye kuran modüler Editör inşa aracı.
/// </summary>
public static class KurdistanEnvironmentBuilder
{
    public const string EnvRootName = "--- ENVIRONMENT & LIGHTING ---";

    public static bool EnableDrapedMountainFlag = true;
    public static bool EnablePaintedMountainFlag = false;
    public static float DrapedFlagWidthMeters = 74f;
    public static float PaintedFlagWidthMeters = 56f;

    struct BiomeProfile
    {
        public int LevelNumber;
        public string Name;
        public Vector3 SunEuler;
        public Color SunColor;
        public float SunIntensity;
        public Color FogColor;
        public float FogDensity;
        public float AmbientIntensity;
        public float DefaultFallY;
        public Vector2 SurfaceScrollSpeed;
        public float SurfaceBobAmp;
        public float SurfaceBobSpeed;
        public Vector3 CloudDrift;
        public int TreeCount;
        public int RockCount;
        public int CloudCount;
        public int EagleCount;
        public bool AddDeepValleyUnderSurface;
        public bool AddCloudSeaClusters;
        public float DrapedFlagAngleDeg;
        public float PaintedFlagAngleDeg;
        public bool IsMoonTheme;
        public bool IsKurdistanFinale;
    }

    [MenuItem("Tools/Parkur/Aktif Sahnenin Cevresini Yenile")]
    public static void RebuildActiveSceneEnvironment()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid())
        {
            Debug.LogError("[KurdistanEnvironmentBuilder] Geçerli aktif sahne bulunamadı.");
            return;
        }

        int levelNum = InferLevelNumber(active.path, active.name);
        BuildEnvironmentForScene(active, levelNum);
        if (!string.IsNullOrEmpty(active.path))
            EditorSceneManager.SaveScene(active);
        Debug.Log($"[KurdistanEnvironmentBuilder] Aktif sahne çevresi yenilendi: {active.name} (Biyom L{levelNum})");
    }

    [MenuItem("Tools/Parkur/Cevreyi Yenile (Tum Leveller 1-12)")]
    public static void RebuildAllLevelsEnvironment()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        RebuildAllLevelsInternal();
    }

    /// <summary>
    /// Unity batch mode (-executeMethod) üzerinden tüm 4 standart sahnenin çevresini yeniler.
    /// Mevcut parkur geometrisine ve oynanış objelerine dokunmaz.
    /// </summary>
    public static void RebuildAllLevelsEnvironmentBatch()
    {
        RebuildAllLevelsInternal();
    }

    static void RebuildAllLevelsInternal()
    {
        string originalScenePath = SceneManager.GetActiveScene().path;
        string[] paths = KayKitLevelKit.BuildScenePaths;
        for (int i = 0; i < paths.Length; i++)
        {
            string scenePath = paths[i];
            if (!System.IO.File.Exists(scenePath))
            {
                Debug.LogWarning($"[KurdistanEnvironmentBuilder] Sahne bulunamadı, atlanıyor: {scenePath}");
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int levelNum = InferLevelNumber(scenePath, scene.name);
            BuildEnvironmentForScene(scene, levelNum);
            bool saved = EditorSceneManager.SaveScene(scene);
            if (!saved)
                Debug.LogError($"[KurdistanEnvironmentBuilder] Sahne kaydedilemedi: {scenePath}");
            else
                Debug.Log($"[KurdistanEnvironmentBuilder] Çevre başarıyla yenilendi: {scenePath} (Biyom L{levelNum})");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (!string.IsNullOrEmpty(originalScenePath) && System.IO.File.Exists(originalScenePath))
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
    }

    public static int InferLevelNumber(string scenePath, string sceneName = null)
    {
        string combined = ((scenePath ?? "") + " " + (sceneName ?? "")).ToLowerInvariant();
        if (combined.Contains("level12")) return 12;
        if (combined.Contains("level11")) return 11;
        if (combined.Contains("level10")) return 10;
        if (combined.Contains("level9")) return 9;
        if (combined.Contains("level8")) return 8;
        if (combined.Contains("level7")) return 7;
        if (combined.Contains("level6")) return 6;
        if (combined.Contains("level5")) return 5;
        if (combined.Contains("level4")) return 4;
        if (combined.Contains("level3")) return 3;
        if (combined.Contains("level2")) return 2;
        return 1;
    }

    public static void BuildEnvironmentForScene(Scene scene, int levelNumber)
    {
        if (!scene.IsValid()) return;
        levelNumber = Mathf.Clamp(levelNumber, 1, 12);
        BiomeProfile profile = GetProfile(levelNumber);

        // 1. Sahnedeki mevcut parkur sınırlarını ve düşme kotunu oku
        Bounds courseBounds = ComputeCourseBounds(scene);
        float fallThresholdY = ResolveFallThresholdY(scene, profile.DefaultFallY);
        Vector2 courseCenterXZ = new Vector2(courseBounds.center.x, courseBounds.center.z);
        float maxHalfExtent = Mathf.Max(courseBounds.extents.x, courseBounds.extents.z);
        float innerValleyRadius = Mathf.Max(58f, maxHalfExtent + 30f);

        // 2. Kalıcı varlıkları (doku, materyal, mesh ve optimize Prefablar) üret/güncelle
        var shared = KurdistanEnvironmentAssets.EnsureSharedAssets();
        var biome = KurdistanEnvironmentAssets.EnsureBiomeAssets(
            levelNumber,
            courseCenterXZ,
            innerValleyRadius,
            profile.DrapedFlagAngleDeg,
            profile.PaintedFlagAngleDeg,
            DrapedFlagWidthMeters,
            PaintedFlagWidthMeters);

        // 3. Yalnızca --- ENVIRONMENT & LIGHTING --- kökünü temizle ve kur (parkura dokunma!)
        GameObject envRootGO = FindOrCreateEnvRoot(scene);
        Transform envRoot = envRootGO.transform;
        ClearChildrenImmediate(envRoot);

        // 4. Işık, Skybox, 21 Işınlı Güneş Prefabı, Sis ve Ana Kamera farClipPlane
        SetupLightingAndAtmosphere(envRoot, profile, biome, shared);
        ConfigureSceneCameras(scene);

        // 5. Dağ & Vadi halkaları + Orantılı Kürdistan Dağ Bayrağı (Prefab)
        CreateMountainLayer(envRoot, courseCenterXZ, biome, shared);

        // 6. Parkur altı dalgalı deniz yüzeyi (Prefab)
        var motion = envRootGO.GetComponent<AmbientEnvironmentMotion>();
        if (motion == null) motion = envRootGO.AddComponent<AmbientEnvironmentMotion>();
        motion.clouds.Clear();
        motion.eagles.Clear();

        Renderer surfaceRenderer = CreateBottomSurface(envRoot, courseCenterXZ, fallThresholdY, profile, biome, shared);
        motion.animatedSurfaceRenderer = surfaceRenderer;
        motion.uvScrollSpeed = profile.SurfaceScrollSpeed;
        motion.verticalBobAmplitude = profile.SurfaceBobAmp;
        motion.verticalBobSpeed = profile.SurfaceBobSpeed;

        // Yeni Zagros prefabı koruları içerir. Eski dekor sadece yedek geometri için kullanılır.
        if (biome.ZagrosMountainsPrefab == null)
            PopulateNatureAndDistantLandmarks(envRoot, courseCenterXZ, innerValleyRadius, fallThresholdY, profile, biome, shared);

        // 8. Büyük sabit adalara görsel kaya/taş kökleri (Prefab, collider yok)
        CreateIslandRockRoots(scene, envRoot, fallThresholdY, shared);

        // 9. Kültürel & sembolik noktalar: Başlangıç meşaleleri, Checkpoint meşaleleri, Zirve Bayrağı + Newroz Çanakları (Prefab)
        PlaceCulturalLandmarks(scene, envRoot, shared, profile.IsKurdistanFinale);

        // 10. Hareketli bulutlar ve dağ kartalları (Prefab)
        PopulateCloudsAndEagles(envRoot, courseBounds, innerValleyRadius, profile, shared, motion);

        EditorSceneManager.MarkSceneDirty(scene);
    }

    static BiomeProfile GetProfile(int levelNumber)
    {
        switch (levelNumber)
        {
            case 2:
                return new BiomeProfile
                {
                    LevelNumber = 2,
                    Name = "Kanyon ve Dalgalı Deniz (Öğle)",
                    SunEuler = new Vector3(56f, 28f, 0f),
                    SunColor = new Color(1.0f, 0.97f, 0.92f),
                    SunIntensity = 1.42f,
                    FogColor = new Color(0.68f, 0.79f, 0.87f),
                    FogDensity = 0.0024f,
                    AmbientIntensity = 1.15f,
                    DefaultFallY = -12f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(2.1f, 0f, 0.7f),
                    TreeCount = 34,
                    RockCount = 26,
                    CloudCount = 14,
                    EagleCount = 3,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 80f,
                    PaintedFlagAngleDeg = 36f
                };

            case 3:
                return new BiomeProfile
                {
                    LevelNumber = 3,
                    Name = "Yüksek Dağ Geçidi ve Gün Batımı Denizi",
                    SunEuler = new Vector3(20f, -128f, 0f),
                    SunColor = new Color(1.0f, 0.76f, 0.48f),
                    SunIntensity = 1.38f,
                    FogColor = new Color(0.84f, 0.64f, 0.49f),
                    FogDensity = 0.0031f,
                    AmbientIntensity = 1.05f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(1.5f, 0f, -0.6f),
                    TreeCount = 40,
                    RockCount = 24,
                    CloudCount = 14,
                    EagleCount = 4,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 92f,
                    PaintedFlagAngleDeg = 48f
                };

            case 4:
                return new BiomeProfile
                {
                    LevelNumber = 4,
                    Name = "Karlı Zirveler ve Dalgalı Okyanus",
                    SunEuler = new Vector3(44f, 42f, 0f),
                    SunColor = new Color(0.95f, 0.97f, 1.0f),
                    SunIntensity = 1.36f,
                    FogColor = new Color(0.76f, 0.85f, 0.94f),
                    FogDensity = 0.0023f,
                    AmbientIntensity = 1.22f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(2.4f, 0f, 0.8f),
                    TreeCount = 22,
                    RockCount = 24,
                    CloudCount = 16,
                    EagleCount = 4,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 86f,
                    PaintedFlagAngleDeg = 142f
                };

            case 5:
                return new BiomeProfile
                {
                    LevelNumber = 5,
                    Name = "Zagros Altın Şafak ve Zümrüt Deniz",
                    SunEuler = new Vector3(30f, -24f, 0f),
                    SunColor = new Color(1.0f, 0.90f, 0.72f),
                    SunIntensity = 1.44f,
                    FogColor = new Color(0.78f, 0.78f, 0.74f),
                    FogDensity = 0.0020f,
                    AmbientIntensity = 1.18f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(2.2f, 0f, 0.65f),
                    TreeCount = 28,
                    RockCount = 28,
                    CloudCount = 16,
                    EagleCount = 5,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 90f,
                    PaintedFlagAngleDeg = 145f
                };

            case 6:
                return new BiomeProfile
                {
                    LevelNumber = 6,
                    Name = "Zagros Kızıl Şafak ve Safir Deniz",
                    SunEuler = new Vector3(24f, 34f, 0f),
                    SunColor = new Color(1.0f, 0.84f, 0.66f),
                    SunIntensity = 1.42f,
                    FogColor = new Color(0.76f, 0.68f, 0.72f),
                    FogDensity = 0.0021f,
                    AmbientIntensity = 1.16f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(2.3f, 0f, -0.55f),
                    TreeCount = 26,
                    RockCount = 30,
                    CloudCount = 18,
                    EagleCount = 5,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 86f,
                    PaintedFlagAngleDeg = 140f
                };

            case 7:
                return new BiomeProfile
                {
                    LevelNumber = 7,
                    Name = "Zagros Alacakaranlık ve Çivit Deniz",
                    SunEuler = new Vector3(20f, -58f, 0f),
                    SunColor = new Color(1.0f, 0.72f, 0.60f),
                    SunIntensity = 1.30f,
                    FogColor = new Color(0.60f, 0.52f, 0.68f),
                    FogDensity = 0.0024f,
                    AmbientIntensity = 1.08f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(2.4f, 0f, 0.6f),
                    TreeCount = 26,
                    RockCount = 32,
                    CloudCount = 18,
                    EagleCount = 5,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 92f,
                    PaintedFlagAngleDeg = 138f
                };

            case 8:
                return new BiomeProfile
                {
                    LevelNumber = 8,
                    Name = "Zagros Bakır Kanyon ve Yeşim Deniz",
                    SunEuler = new Vector3(26f, 48f, 0f),
                    SunColor = new Color(1.0f, 0.86f, 0.64f),
                    SunIntensity = 1.40f,
                    FogColor = new Color(0.76f, 0.72f, 0.64f),
                    FogDensity = 0.0022f,
                    AmbientIntensity = 1.15f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(2.2f, 0f, -0.65f),
                    TreeCount = 30,
                    RockCount = 34,
                    CloudCount = 17,
                    EagleCount = 5,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 82f,
                    PaintedFlagAngleDeg = 144f
                };

            case 9:
                return new BiomeProfile
                {
                    LevelNumber = 9,
                    Name = "Ay Kraterleri ve Karanlık Uzay Geçidi",
                    SunEuler = new Vector3(32f, -40f, 0f),
                    SunColor = new Color(0.76f, 0.83f, 0.96f),
                    SunIntensity = 0.88f,
                    FogColor = new Color(0.07f, 0.08f, 0.13f),
                    FogDensity = 0.0017f,
                    AmbientIntensity = 0.58f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = Vector3.zero,
                    TreeCount = 0,
                    RockCount = 46,
                    CloudCount = 0,
                    EagleCount = 0,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 88f,
                    PaintedFlagAngleDeg = 140f,
                    IsMoonTheme = true
                };

            case 10:
                return new BiomeProfile
                {
                    LevelNumber = 10,
                    Name = "Zagros Antik Taş Labirenti ve Sisli Kanyon",
                    SunEuler = new Vector3(34f, -44f, 0f),
                    SunColor = new Color(0.96f, 0.88f, 0.74f),
                    SunIntensity = 1.24f,
                    FogColor = new Color(0.56f, 0.58f, 0.62f),
                    FogDensity = 0.0032f,
                    AmbientIntensity = 1.02f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(1.5f, 0f, -0.4f),
                    TreeCount = 24,
                    RockCount = 44,
                    CloudCount = 16,
                    EagleCount = 4,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 86f,
                    PaintedFlagAngleDeg = 140f,
                    IsMoonTheme = false,
                    IsKurdistanFinale = false
                };

            case 11:
                return new BiomeProfile
                {
                    LevelNumber = 11,
                    Name = "Karanlık Gölge Labirenti ve Gece Kanyonu",
                    SunEuler = new Vector3(22f, -110f, 0f),
                    SunColor = new Color(0.68f, 0.72f, 0.92f),
                    SunIntensity = 0.56f,
                    FogColor = new Color(0.05f, 0.05f, 0.09f),
                    FogDensity = 0.0028f,
                    AmbientIntensity = 0.36f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(1.2f, 0f, -0.5f),
                    TreeCount = 16,
                    RockCount = 48,
                    CloudCount = 10,
                    EagleCount = 3,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 88f,
                    PaintedFlagAngleDeg = 142f,
                    IsMoonTheme = true,
                    IsKurdistanFinale = false
                };

            case 12:
                return new BiomeProfile
                {
                    LevelNumber = 12,
                    Name = "Zagros Newroz Gecesi ve Altın Güneş Finali",
                    SunEuler = new Vector3(18f, -15f, 0f),
                    SunColor = new Color(0.95f, 0.88f, 0.78f),
                    SunIntensity = 0.78f,
                    FogColor = new Color(0.06f, 0.08f, 0.14f),
                    FogDensity = 0.0016f,
                    AmbientIntensity = 0.50f,
                    DefaultFallY = -14f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(1.6f, 0f, 0.45f),
                    TreeCount = 34,
                    RockCount = 34,
                    CloudCount = 12,
                    EagleCount = 6,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 90f,
                    PaintedFlagAngleDeg = 135f,
                    IsMoonTheme = false,
                    IsKurdistanFinale = true
                };

            default:
                return new BiomeProfile
                {
                    LevelNumber = 1,
                    Name = "Bahar Yaylası ve Turkuaz Deniz (Sabah)",
                    SunEuler = new Vector3(38f, -32f, 0f),
                    SunColor = new Color(1.0f, 0.95f, 0.86f),
                    SunIntensity = 1.34f,
                    FogColor = new Color(0.67f, 0.82f, 0.92f),
                    FogDensity = 0.0021f,
                    AmbientIntensity = 1.18f,
                    DefaultFallY = -12f,
                    SurfaceScrollSpeed = Vector2.zero,
                    SurfaceBobAmp = 0f,
                    SurfaceBobSpeed = 0f,
                    CloudDrift = new Vector3(1.6f, 0f, 0.45f),
                    TreeCount = 46,
                    RockCount = 20,
                    CloudCount = 14,
                    EagleCount = 3,
                    AddDeepValleyUnderSurface = false,
                    AddCloudSeaClusters = false,
                    DrapedFlagAngleDeg = 84f,
                    PaintedFlagAngleDeg = 134f
                };
        }
    }

    static GameObject FindOrCreateEnvRoot(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == EnvRootName)
                return root;
        }
        var go = new GameObject(EnvRootName);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.SetAsFirstSibling();
        return go;
    }

    static void ClearChildrenImmediate(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }

    static Bounds ComputeCourseBounds(Scene scene)
    {
        bool initialized = false;
        Bounds b = new Bounds(Vector3.zero, new Vector3(40f, 20f, 40f));

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == EnvRootName || root.name == "--- GAMEPLAY & MANAGERS ---")
                continue;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!initialized) { b = r.bounds; initialized = true; }
                else b.Encapsulate(r.bounds);
            }
        }

        return b;
    }

    static float ResolveFallThresholdY(Scene scene, float fallback)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var rm = root.GetComponentInChildren<RespawnManager>(true);
            if (rm != null)
                return rm.fallThresholdY;
        }
        return fallback;
    }

    static void SetupLightingAndAtmosphere(
        Transform envRoot,
        BiomeProfile profile,
        KurdistanEnvironmentAssets.BiomeAssetSet biome,
        KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        var lightGO = new GameObject("Directional Light", typeof(Light));
        lightGO.transform.SetParent(envRoot, false);
        lightGO.transform.rotation = Quaternion.Euler(profile.SunEuler);

        var light = lightGO.GetComponent<Light>();
        light.type = LightType.Directional;
        light.color = profile.SunColor;
        light.intensity = profile.SunIntensity;
        light.shadows = LightShadows.Soft;

        RenderSettings.sun = light;
        bool keepCustomMoonSkybox = profile.IsMoonTheme
            && RenderSettings.skybox != null
            && !AssetDatabase.GetAssetPath(RenderSettings.skybox).Contains("Biome_L")
            && !AssetDatabase.GetAssetPath(RenderSettings.skybox).Contains("Skybox Cubemap Extended Day");
        if (!keepCustomMoonSkybox)
            RenderSettings.skybox = biome.SkyboxMat;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = profile.AmbientIntensity;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = profile.FogColor;
        RenderSettings.fogDensity = profile.FogDensity;

        // 21 ışınlı gökyüzü güneşi Prefab örneği (Ay temasında gündüz güneşi konmaz)
        if (!profile.IsMoonTheme && shared.SkySunPrefab != null)
        {
            var sunGO = (GameObject)PrefabUtility.InstantiatePrefab(shared.SkySunPrefab, envRoot);
            sunGO.name = "SkySun_21Rays";
            Vector3 sunDir = -lightGO.transform.forward.normalized;
            sunGO.transform.position = sunDir * 460f;
            sunGO.transform.rotation = Quaternion.LookRotation(sunDir, Vector3.up);
        }

        DynamicGI.UpdateEnvironment();
    }

    static void ConfigureSceneCameras(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var cam in root.GetComponentsInChildren<Camera>(true))
            {
                if (cam.farClipPlane < 650f)
                {
                    cam.farClipPlane = 650f;
                    EditorUtility.SetDirty(cam);
                }
            }
        }
    }

    static void CreateMountainLayer(
        Transform envRoot,
        Vector2 centerXZ,
        KurdistanEnvironmentAssets.BiomeAssetSet biome,
        KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        _ = shared;
        if (biome.ZagrosMountainsPrefab != null)
        {
            var mountainGO = (GameObject)PrefabUtility.InstantiatePrefab(biome.ZagrosMountainsPrefab, envRoot);
            mountainGO.name = "ZagrosMountains";
            mountainGO.transform.position = new Vector3(centerXZ.x, 0f, centerXZ.y);
            mountainGO.transform.rotation = Quaternion.identity;
            return;
        }

        var mountainGroup = new GameObject("ZagrosMountains").transform;
        mountainGroup.SetParent(envRoot, false);
        mountainGroup.position = new Vector3(centerXZ.x, 0f, centerXZ.y);
        Material[] triMats = { biome.FoothillMat, biome.CliffRockMat, biome.SnowCapMat };
        CreateStaticMeshObject("ValleyRim", mountainGroup, Vector3.zero, Quaternion.identity, Vector3.one, biome.ValleyRimMesh, useLocalSpace: true, triMats);
        CreateStaticMeshObject("HorizonMountainRange", mountainGroup, Vector3.zero, Quaternion.identity, Vector3.one, biome.MountainRingMesh, useLocalSpace: true, triMats);
    }

    static Renderer CreateBottomSurface(
        Transform envRoot,
        Vector2 centerXZ,
        float fallThresholdY,
        BiomeProfile profile,
        KurdistanEnvironmentAssets.BiomeAssetSet biome,
        KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        var surfaceGroup = new GameObject("ValleyFloorSurface").transform;
        surfaceGroup.SetParent(envRoot, false);

        if (biome.WavySeaPrefab != null)
        {
            var seaGO = (GameObject)PrefabUtility.InstantiatePrefab(biome.WavySeaPrefab, surfaceGroup);
            seaGO.name = "WavySeaSurface";
            seaGO.transform.position = new Vector3(centerXZ.x, fallThresholdY, centerXZ.y);
            seaGO.transform.rotation = Quaternion.identity;
        }
        else if (shared.WavySeaMesh != null)
        {
            var seaGO = CreateStaticMeshObject(
                "WavySeaSurface",
                surfaceGroup,
                new Vector3(centerXZ.x, fallThresholdY, centerXZ.y),
                Quaternion.identity,
                Vector3.one,
                shared.WavySeaMesh,
                useLocalSpace: false,
                biome.SurfaceMat);
            var seaMr = seaGO.GetComponent<MeshRenderer>();
            if (seaMr != null) seaMr.receiveShadows = false;
        }

        _ = profile;
        return null;
    }

    static void PopulateNatureAndDistantLandmarks(
        Transform envRoot,
        Vector2 centerXZ,
        float innerValleyRadius,
        float fallThresholdY,
        BiomeProfile profile,
        KurdistanEnvironmentAssets.BiomeAssetSet biome,
        KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        var natureGroup = new GameObject("NatureAndLandmarks").transform;
        natureGroup.SetParent(envRoot, false);

        Mesh firMeshA = LoadFirstMeshFromPath("Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Meshes/LowPoly - FirTree A.FBX");
        Mesh firMeshB = LoadFirstMeshFromPath("Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Meshes/LowPoly - FirTree B.FBX");
        Mesh rockMeshA = LoadFirstMeshFromPath("Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Meshes/LowPoly - Rock A.FBX");
        Mesh rockMeshB = LoadFirstMeshFromPath("Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Meshes/LowPoly - Rock B.FBX");

        var rng = new System.Random(1000 + profile.LevelNumber * 77);
        Material[] firMats = { shared.TreeTrunkMat, biome.PineFoliageMat };

        // Çam ağaçları: Vadi yamaçlarına
        for (int i = 0; i < profile.TreeCount; i++)
        {
            Mesh chosen = (i % 2 == 0 || firMeshB == null) ? firMeshA : firMeshB;
            if (chosen == null) continue;

            float angle = ((float)i / profile.TreeCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.22f;
            float dist = innerValleyRadius + Mathf.Lerp(12f, 78f, (float)rng.NextDouble());
            float x = centerXZ.x + Mathf.Cos(angle) * dist;
            float z = centerXZ.y + Mathf.Sin(angle) * dist;
            float y = fallThresholdY + Mathf.Lerp(-1.5f, 11f, (float)rng.NextDouble());
            float s = Mathf.Lerp(2.2f, 4.4f, (float)rng.NextDouble());

            CreateStaticMeshObject(
                $"FirTree_{i + 1}",
                natureGroup,
                new Vector3(x, y - 0.6f, z),
                Quaternion.Euler(-90f, (float)rng.NextDouble() * 360f, 0f),
                Vector3.one * s,
                chosen,
                firMats);
        }

        // Low-Poly Kayalar: Vadi kenarları ve göl/kanyon kıyısı
        for (int i = 0; i < profile.RockCount; i++)
        {
            Mesh chosen = (i % 2 == 0 || rockMeshB == null) ? rockMeshA : rockMeshB;
            if (chosen == null) continue;

            float angle = ((float)i / profile.RockCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.35f;
            float dist = innerValleyRadius + Mathf.Lerp(4f, 68f, (float)rng.NextDouble());
            float x = centerXZ.x + Mathf.Cos(angle) * dist;
            float z = centerXZ.y + Mathf.Sin(angle) * dist;
            float y = fallThresholdY + Mathf.Lerp(-2.5f, 5.5f, (float)rng.NextDouble());
            float s = Mathf.Lerp(2.4f, 6.2f, (float)rng.NextDouble());

            CreateStaticMeshObject(
                $"ValleyRock_{i + 1}",
                natureGroup,
                new Vector3(x, y, z),
                Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                new Vector3(s, s * Mathf.Lerp(0.75f, 1.35f, (float)rng.NextDouble()), s),
                chosen,
                biome.CliffRockMat);
        }
    }

    static void CreateIslandRockRoots(Scene scene, Transform envRoot, float fallThresholdY, KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        if (shared.RockPillarRootMesh == null) return;

        var rootsGroup = new GameObject("IslandRockRoots").transform;
        rootsGroup.SetParent(envRoot, false);

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == EnvRootName || root.name == "--- GAMEPLAY & MANAGERS ---")
                continue;

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                bool isMajorIsland = t.name == "StartIsland"
                    || t.name == "VictorySummitArena"
                    || (t.name.StartsWith("Checkpoint") && t.name.EndsWith("_Island"));
                if (!isMajorIsland) continue;

                if (!TryGetTransformBounds(t, out Bounds b)) continue;

                float topY = b.min.y + 0.25f;
                float bottomY = fallThresholdY - 6f;
                float rootHeight = Mathf.Max(4f, topY - bottomY);
                float radiusScale = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.90f, 2.2f, 5.5f);

                if (shared.IslandRockRootPrefab != null)
                {
                    var rootGO = (GameObject)PrefabUtility.InstantiatePrefab(shared.IslandRockRootPrefab, rootsGroup);
                    rootGO.name = $"{t.name}_RockRoot";
                    rootGO.transform.SetPositionAndRotation(
                        new Vector3(b.center.x, topY, b.center.z),
                        Quaternion.Euler(0f, (t.position.x + t.position.z) * 17f, 0f));
                    rootGO.transform.localScale = new Vector3(radiusScale, rootHeight, radiusScale);
                }
                else
                {
                    CreateStaticMeshObject(
                        $"{t.name}_RockRoot",
                        rootsGroup,
                        new Vector3(b.center.x, topY, b.center.z),
                        Quaternion.Euler(0f, (t.position.x + t.position.z) * 17f, 0f),
                        new Vector3(radiusScale, rootHeight, radiusScale),
                        shared.RockPillarRootMesh,
                        shared.RockRootMat);
                }
            }
        }
    }

    static void PlaceCulturalLandmarks(Scene scene, Transform envRoot, KurdistanEnvironmentAssets.SharedAssetSet shared, bool isKurdistanFinale = false)
    {
        var landmarksGroup = new GameObject("CulturalLandmarks").transform;
        landmarksGroup.SetParent(envRoot, false);

        // 1. Başlangıç Kemeri (WelcomeArch): İki yana taş sütun + sıcak meşaleler (StartIsland zemin sınırları içinde)
        Transform startIsland = FindTransformByName(scene, "StartIsland");
        Transform welcomeArch = FindTransformByName(scene, "WelcomeArch");
        if (startIsland != null && TryGetTransformBounds(startIsland, out Bounds startBounds))
        {
            float torchY = startBounds.max.y;
            float torchZ = welcomeArch != null
                ? Mathf.Clamp(welcomeArch.position.z - 0.85f, startBounds.min.z + 0.55f, startBounds.max.z - 0.55f)
                : startBounds.max.z - 1.35f;
            Vector3 leftPos = new Vector3(startBounds.min.x + 0.55f, torchY, torchZ);
            Vector3 rightPos = new Vector3(startBounds.max.x - 0.55f, torchY, torchZ);
            CreateTorchAt("StartTorch_L", landmarksGroup, leftPos, 1.0f, isKurdistanFinale ? 2.4f : 1.85f, shared);
            CreateTorchAt("StartTorch_R", landmarksGroup, rightPos, 1.0f, isKurdistanFinale ? 2.4f : 1.85f, shared);
            if (isKurdistanFinale)
            {
                CreateNewrozBrazierAt("StartNewrozBrazier_L", landmarksGroup, new Vector3(startBounds.min.x + 0.75f, torchY, startBounds.min.z + 0.75f), shared);
                CreateNewrozBrazierAt("StartNewrozBrazier_R", landmarksGroup, new Vector3(startBounds.max.x - 0.75f, torchY, startBounds.min.z + 0.75f), shared);
            }
        }
        else if (welcomeArch != null)
        {
            Vector3 leftPos = welcomeArch.TransformPoint(new Vector3(-2.45f, 0f, -0.85f));
            Vector3 rightPos = welcomeArch.TransformPoint(new Vector3(2.45f, 0f, -0.85f));
            CreateTorchAt("StartTorch_L", landmarksGroup, leftPos, 1.0f, 1.85f, shared);
            CreateTorchAt("StartTorch_R", landmarksGroup, rightPos, 1.0f, 1.85f, shared);
        }

        // 2. Checkpoint Adaları: Güvenli köşeye taş meşale + ölçülü kırmızı-sarı-yeşil-beyaz aksan (Finalde çift meşale + Kürdistan bayrağı)
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == EnvRootName || root.name == "--- GAMEPLAY & MANAGERS ---")
                continue;

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!(t.name.StartsWith("Checkpoint") && t.name.EndsWith("_Island")))
                    continue;

                if (!TryGetTransformBounds(t, out Bounds b)) continue;
                Vector3 torchPos = new Vector3(b.min.x + 0.72f, b.max.y, b.max.z - 0.72f);
                Transform torch = CreateTorchAt($"{t.name}_Torch", landmarksGroup, torchPos, 0.82f, isKurdistanFinale ? 2.1f : 1.45f, shared);
                if (torch != null)
                    AddSubtleTricolorAccent(torch, new Vector3(0f, 0.75f, 0f), 0.22f, shared);

                if (isKurdistanFinale)
                {
                    Vector3 torchPos2 = new Vector3(b.max.x - 0.72f, b.max.y, b.min.z + 0.72f);
                    Transform torch2 = CreateTorchAt($"{t.name}_Torch2", landmarksGroup, torchPos2, 0.82f, 2.1f, shared);
                    if (torch2 != null)
                        AddSubtleTricolorAccent(torch2, new Vector3(0f, 0.75f, 0f), 0.22f, shared);

                    Vector3 flagPos = new Vector3(b.max.x - 0.85f, b.max.y, b.max.z - 0.85f);
                    CreateKurdistanFlagAssembly(landmarksGroup, flagPos, Quaternion.identity, shared, 0.78f, $"{t.name}_KurdistanFlag");
                }
            }
        }

        // 3. Zafer Zirvesi (VictorySummitArena): Dalgalanan Kürdistan Bayrağı + Newroz Ateş Çanakları
        Transform summitArena = FindTransformByName(scene, "VictorySummitArena");
        if (summitArena != null && TryGetTransformBounds(summitArena, out Bounds summitBounds))
        {
            Transform goal = FindTransformByName(scene, "LevelGoal");
            Quaternion facing = goal != null ? goal.rotation : Quaternion.identity;
            Vector3 arenaTopCenter = new Vector3(summitBounds.center.x, summitBounds.max.y, summitBounds.center.z);

            Vector3 forward = facing * Vector3.forward;
            Vector3 right = facing * Vector3.right;
            float backDist = Mathf.Max(2.8f, Mathf.Min(summitBounds.extents.x, summitBounds.extents.z) - 1.15f);
            float sideDist = Mathf.Max(2.6f, Mathf.Min(summitBounds.extents.x, summitBounds.extents.z) - 1.35f);

            // Zirvenin arka merkezinde dalgalanan 21 ışınlı Kürdistan bayrağı
            Vector3 polePos = arenaTopCenter + forward * backDist;
            CreateKurdistanFlagAssembly(landmarksGroup, polePos, facing, shared, isKurdistanFinale ? 1.55f : 1.0f, "KurdistanSummitFlag");

            // İki arka köşede Newroz ateş çanakları
            CreateNewrozBrazierAt("NewrozBrazier_L", landmarksGroup, arenaTopCenter + forward * (backDist - 0.45f) - right * sideDist, shared);
            CreateNewrozBrazierAt("NewrozBrazier_R", landmarksGroup, arenaTopCenter + forward * (backDist - 0.45f) + right * sideDist, shared);

            if (isKurdistanFinale)
            {
                // Büyük Finalde 2 yan Kürdistan bayrağı + 2 ön Newroz ateş çanağı daha!
                CreateKurdistanFlagAssembly(landmarksGroup, arenaTopCenter + forward * (backDist - 1.2f) - right * (sideDist * 0.78f), facing, shared, 1.18f, "KurdistanSummitFlag_L");
                CreateKurdistanFlagAssembly(landmarksGroup, arenaTopCenter + forward * (backDist - 1.2f) + right * (sideDist * 0.78f), facing, shared, 1.18f, "KurdistanSummitFlag_R");
                CreateNewrozBrazierAt("NewrozBrazier_FrontL", landmarksGroup, arenaTopCenter - forward * (backDist - 0.9f) - right * sideDist, shared);
                CreateNewrozBrazierAt("NewrozBrazier_FrontR", landmarksGroup, arenaTopCenter - forward * (backDist - 0.9f) + right * sideDist, shared);
            }
        }
    }

    static void CreateKurdistanFlagAssembly(Transform parent, Vector3 basePos, Quaternion facing, KurdistanEnvironmentAssets.SharedAssetSet shared, float scale = 1.0f, string name = "KurdistanSummitFlag")
    {
        if (shared.KurdistanSummitFlagPrefab != null)
        {
            var flagGO = (GameObject)PrefabUtility.InstantiatePrefab(shared.KurdistanSummitFlagPrefab, parent);
            flagGO.name = name;
            flagGO.transform.SetPositionAndRotation(basePos, facing);
            flagGO.transform.localScale = Vector3.one * scale;
            return;
        }
    }

    static void CreateNewrozBrazierAt(string name, Transform parent, Vector3 pos, KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        if (shared.NewrozBrazierPrefab != null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(shared.NewrozBrazierPrefab, parent);
            go.name = name;
            go.transform.position = pos;
            return;
        }
    }

    static Transform CreateTorchAt(
        string name,
        Transform parent,
        Vector3 pos,
        float scale,
        float lightIntensity,
        KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        if (shared.StoneTorchPrefab != null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(shared.StoneTorchPrefab, parent);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var flicker = go.GetComponent<FlickeringFlameLight>();
            if (flicker != null) flicker.baseIntensity = lightIntensity;
            var light = go.GetComponentInChildren<Light>();
            if (light != null) light.intensity = lightIntensity;
            return go.transform;
        }
        return null;
    }

    static void AddSubtleTricolorAccent(Transform parent, Vector3 localPos, float radius, KurdistanEnvironmentAssets.SharedAssetSet shared)
    {
        Material[] mats = { shared.AccentRedMat, shared.AccentWhiteMat, shared.AccentGreenMat };
        for (int i = 0; i < 3; i++)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = $"AccentBand_{i}";
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = localPos + new Vector3(0f, (1 - i) * 0.08f, 0f);
            ring.transform.localScale = new Vector3(radius * 2f, 0.038f, radius * 2f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            var mr = ring.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mats[i];
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static void ConfigureFireParticles(ParticleSystem ps, Material mat, int maxParticles, float rate, float startSize, float speed)
    {
        var main = ps.main;
        main.duration = 2.0f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.6f, startSize);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.85f, 0.3f, 0.9f), new Color(1.0f, 0.35f, 0.08f, 0.85f));
        main.maxParticles = maxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = 0.22f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static void PopulateCloudsAndEagles(
        Transform envRoot,
        Bounds courseBounds,
        float innerValleyRadius,
        BiomeProfile profile,
        KurdistanEnvironmentAssets.SharedAssetSet shared,
        AmbientEnvironmentMotion motion)
    {
        var skyGroup = new GameObject("SkyLife").transform;
        skyGroup.SetParent(envRoot, false);

        Vector2 centerXZ = new Vector2(courseBounds.center.x, courseBounds.center.z);
        float wrapExt = Mathf.Max(220f, innerValleyRadius + 150f);
        motion.cloudDriftVelocity = profile.CloudDrift;
        motion.wrapCenter = new Vector3(centerXZ.x, 0f, centerXZ.y);
        motion.wrapHalfExtents = new Vector2(wrapExt, wrapExt);

        var rng = new System.Random(5500 + profile.LevelNumber * 31);

        if (shared.CloudPrefab != null || shared.CloudMesh != null)
        {
            float baseCloudY = courseBounds.max.y + 20f;
            for (int i = 0; i < profile.CloudCount; i++)
            {
                float x = centerXZ.x + Mathf.Lerp(-wrapExt * 0.85f, wrapExt * 0.85f, (float)rng.NextDouble());
                float z = centerXZ.y + Mathf.Lerp(-wrapExt * 0.85f, wrapExt * 0.85f, (float)rng.NextDouble());
                float y = baseCloudY + Mathf.Lerp(0f, 24f, (float)rng.NextDouble());
                float s = Mathf.Lerp(3.2f, 7.2f, (float)rng.NextDouble());

                GameObject cloudGO;
                if (shared.CloudPrefab != null)
                {
                    cloudGO = (GameObject)PrefabUtility.InstantiatePrefab(shared.CloudPrefab, skyGroup);
                    cloudGO.name = $"Cloud_{i + 1}";
                    cloudGO.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                    cloudGO.transform.localScale = new Vector3(s * 1.25f, s * 0.78f, s);
                }
                else
                {
                    cloudGO = CreateStaticMeshObject(
                        $"Cloud_{i + 1}",
                        skyGroup,
                        new Vector3(x, y, z),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        new Vector3(s * 1.25f, s * 0.78f, s),
                        shared.CloudMesh,
                        shared.CloudMat);
                }
                motion.clouds.Add(cloudGO.transform);
            }
        }

        if (shared.EaglePrefab != null || shared.EagleMesh != null)
        {
            float baseEagleY = courseBounds.max.y + 24f;
            for (int i = 0; i < profile.EagleCount; i++)
            {
                float angle = ((float)i / Mathf.Max(1, profile.EagleCount)) * Mathf.PI * 2f;
                Vector3 orbitCenter = new Vector3(
                    centerXZ.x + Mathf.Cos(angle) * 35f,
                    baseEagleY + i * 3.5f,
                    centerXZ.y + Mathf.Sin(angle) * 35f);

                GameObject eagleGO;
                if (shared.EaglePrefab != null)
                {
                    eagleGO = (GameObject)PrefabUtility.InstantiatePrefab(shared.EaglePrefab, skyGroup);
                    eagleGO.name = $"MountainEagle_{i + 1}";
                    eagleGO.transform.SetPositionAndRotation(orbitCenter, Quaternion.identity);
                    eagleGO.transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 1.45f, (float)rng.NextDouble());
                }
                else
                {
                    eagleGO = CreateStaticMeshObject(
                        $"MountainEagle_{i + 1}",
                        skyGroup,
                        orbitCenter,
                        Quaternion.identity,
                        Vector3.one * Mathf.Lerp(1.1f, 1.45f, (float)rng.NextDouble()),
                        shared.EagleMesh,
                        shared.EagleMat);
                }

                motion.eagles.Add(new AmbientEnvironmentMotion.EagleOrbit
                {
                    transform = eagleGO.transform,
                    center = orbitCenter,
                    radius = Mathf.Lerp(26f, 48f, (float)rng.NextDouble()),
                    angularSpeed = (i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(0.18f, 0.28f, (float)rng.NextDouble()),
                    bobAmplitude = 1.4f,
                    phase = i * 1.7f
                });
            }
        }
    }

    // -------------------------------------------------------------------------
    // SAHNE VE MESH YARDIMCILARI
    // -------------------------------------------------------------------------

    static GameObject CreateStaticMeshObject(
        string name,
        Transform parent,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        Mesh mesh,
        params Material[] materials)
    {
        return CreateStaticMeshObject(name, parent, position, rotation, scale, mesh, useLocalSpace: false, materials);
    }

    static GameObject CreateStaticMeshObject(
        string name,
        Transform parent,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        Mesh mesh,
        bool useLocalSpace,
        params Material[] materials)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        if (useLocalSpace)
            go.transform.SetLocalPositionAndRotation(position, rotation);
        else
            go.transform.SetPositionAndRotation(position, rotation);
        go.transform.localScale = scale;

        var mf = go.GetComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterials = materials;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        return go;
    }

    static Mesh LoadFirstMeshFromPath(string assetPath)
    {
        var direct = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (direct != null) return direct;

        var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (var obj in all)
        {
            if (obj is Mesh m) return m;
        }
        return null;
    }

    static Transform FindTransformByName(Scene scene, string targetName)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t;
            }
        }
        return null;
    }

    static bool TryGetTransformBounds(Transform target, out Bounds bounds)
    {
        bounds = default;
        bool hasAny = false;
        foreach (var r in target.GetComponentsInChildren<Renderer>(true))
        {
            if (!hasAny) { bounds = r.bounds; hasAny = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (hasAny) return true;

        foreach (var c in target.GetComponentsInChildren<Collider>(true))
        {
            if (!hasAny) { bounds = c.bounds; hasAny = true; }
            else bounds.Encapsulate(c.bounds);
        }
        return hasAny;
    }
}
