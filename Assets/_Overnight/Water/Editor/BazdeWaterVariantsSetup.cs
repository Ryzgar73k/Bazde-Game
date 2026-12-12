using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Su varyasyonlari kurulumu.
/// Var01 Sakin / Var02 Kiyi Kopugu / Var03 Derin Lagun / Var04 Firtina / Var05 Kristal.
/// Var02 + Var03 depth texture kullanir (_WATER_DEPTH_FX), digerleri kullanmaz.
/// Calistirma: Tools/Parkur/Su - Varyasyon Kurulumu
/// </summary>
public static class BazdeWaterVariantsSetup
{
    const string ShaderPath = "Assets/_Overnight/Water/StylizedWaterVariants.shader";
    const string MaterialsDir = "Assets/Environment/Generated/Materials";
    const string MobileRpAssetPath = "Assets/Settings/Mobile_RPAsset.asset";
    const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";

    public enum WaterVariant
    {
        Calm = 1,
        ShoreFoam = 2,
        DeepLagoon = 3,
        Storm = 4,
        Crystal = 5
    }

    /// <summary>Materyal basina uygulanan davranis ayarlari.</summary>
    struct VariantPreset
    {
        public float amplitude, speed, waveScale, normalStrength;
        public float foamThreshold, foamIntensity, caustic, sparkle, chop;
        public float specPower, specIntensity, fresnelPower, subsurface;
        public bool useDepth, shoreFoam;
        public float depthFoamDistance, shoreFoamPower, depthTintStart, depthTintEnd;
    }

    static VariantPreset GetPreset(WaterVariant v)
    {
        switch (v)
        {
            case WaterVariant.Calm:
                return new VariantPreset
                {
                    amplitude = 0.80f, speed = 1.05f, waveScale = 0.20f, normalStrength = 1.60f,
                    foamThreshold = 0.88f, foamIntensity = 1.00f, caustic = 0.10f, sparkle = 1.20f,
                    chop = 0.05f, specPower = 96f, specIntensity = 1.05f, fresnelPower = 3.2f,
                    subsurface = 0f, useDepth = true, shoreFoam = true,
                    depthFoamDistance = 8f, shoreFoamPower = 1.9f,
                    depthTintStart = 1.5f, depthTintEnd = 24f
                };
            case WaterVariant.ShoreFoam:
                return new VariantPreset
                {
                    amplitude = 1.15f, speed = 1.25f, waveScale = 0.24f, normalStrength = 2.40f,
                    foamThreshold = 0.84f, foamIntensity = 1.15f, caustic = 0.14f, sparkle = 0.90f,
                    chop = 0.20f, specPower = 72f, specIntensity = 0.90f, fresnelPower = 3.5f,
                    subsurface = 0f, useDepth = true, shoreFoam = true,
                    depthFoamDistance = 14f, shoreFoamPower = 1.7f,
                    depthTintStart = 1.5f, depthTintEnd = 24f
                };
            case WaterVariant.DeepLagoon:
                return new VariantPreset
                {
                    amplitude = 0.60f, speed = 0.90f, waveScale = 0.18f, normalStrength = 2.60f,
                    foamThreshold = 0.93f, foamIntensity = 0.35f, caustic = 0.22f, sparkle = 0.80f,
                    chop = 0.12f, specPower = 80f, specIntensity = 0.85f, fresnelPower = 3.0f,
                    subsurface = 0.30f, useDepth = true, shoreFoam = true,
                    depthFoamDistance = 10f, shoreFoamPower = 2.2f,
                    depthTintStart = 1.5f, depthTintEnd = 24f
                };
            case WaterVariant.Storm:
                return new VariantPreset
                {
                    amplitude = 1.55f, speed = 1.50f, waveScale = 0.30f, normalStrength = 3.20f,
                    foamThreshold = 0.64f, foamIntensity = 1.55f, caustic = 0.20f, sparkle = 1.50f,
                    chop = 0.90f, specPower = 38f, specIntensity = 1.30f, fresnelPower = 2.8f,
                    subsurface = 0f, useDepth = true, shoreFoam = true,
                    depthFoamDistance = 12f, shoreFoamPower = 1.6f,
                    depthTintStart = 1.5f, depthTintEnd = 24f
                };
            default: // Crystal
                return new VariantPreset
                {
                    amplitude = 0.42f, speed = 0.60f, waveScale = 0.14f, normalStrength = 1.00f,
                    foamThreshold = 0.95f, foamIntensity = 0.15f, caustic = 0.05f, sparkle = 2.60f,
                    chop = 0.02f, specPower = 150f, specIntensity = 1.60f, fresnelPower = 2.2f,
                    subsurface = 0f, useDepth = true, shoreFoam = true,
                    depthFoamDistance = 7f, shoreFoamPower = 2.0f,
                    depthTintStart = 1.5f, depthTintEnd = 24f
                };
        }
    }

    /// <summary>Bolum -> varyant eslesmesi (biyom temasina gore).</summary>
    static readonly Dictionary<int, WaterVariant> LevelVariantMap = new Dictionary<int, WaterVariant>
    {
        { 1, WaterVariant.Calm },        // Bahar yaylasi / turkuaz deniz
        { 2, WaterVariant.ShoreFoam },   // Kanyon ve dalgali deniz
        { 3, WaterVariant.Storm },       // Gun batimi denizi
        { 4, WaterVariant.Storm },       // Karli zirveler ve dalgali okyanus
        { 5, WaterVariant.DeepLagoon },  // Zumrut deniz
        { 6, WaterVariant.DeepLagoon },  // Safir deniz
        { 7, WaterVariant.Crystal },     // Civit deniz / alacakaranlik
        { 8, WaterVariant.DeepLagoon },  // Yesim deniz
        { 9, WaterVariant.Crystal },     // Ay kraterleri / karanlik
        { 10, WaterVariant.ShoreFoam },  // Sisli kanyon
        { 11, WaterVariant.Crystal },    // Gece kanyonu
        { 12, WaterVariant.Calm }        // Newroz gecesi (sakin yansimali)
    };

    [MenuItem("Tools/Parkur/Su - Varyasyon Kurulumu")]
    public static void Install()
    {
        if (ApplyMaterialsCore() == false) return;
        EnsureDepthTexture();
        for (int level = 1; level <= 12; level++)
            ConfigureSceneDepthCore(level);
        ConfigureMainMenuDepthCore();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BazdeWaterVariants] Su varyasyonlari ve kamera depth kurulumu tamam.");
    }

    /// <summary>Materyal presetlerini uygular (sahne acmaz, hizli).</summary>
    public static string ApplyMaterials()
    {
        if (ApplyMaterialsCore() == false) return "shader hatasi";
        EnsureDepthTexture();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "materyaller + global depth guncellendi";
    }

    static bool ApplyMaterialsCore()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null)
        {
            Debug.LogError("[BazdeWaterVariants] Shader bulunamadi: " + ShaderPath);
            return false;
        }
        if (ShaderUtil.ShaderHasError(shader))
        {
            Debug.LogError("[BazdeWaterVariants] Shader derlenemedi, kurulum iptal.");
            return false;
        }

        var summary = new System.Text.StringBuilder();
        foreach (var kv in LevelVariantMap)
        {
            int level = kv.Key;
            string matPath = $"{MaterialsDir}/Biome_L{level}_Surface.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Debug.LogWarning("[BazdeWaterVariants] Materyal yok: " + matPath);
                continue;
            }

            // Mevcut biyom paletini koru, varyanta gore hafifce ayarla.
            Color deep = mat.HasProperty("_DeepColor") ? mat.GetColor("_DeepColor") : new Color(0.015f, 0.12f, 0.3f);
            Color shallow = mat.HasProperty("_ShallowColor") ? mat.GetColor("_ShallowColor") : new Color(0.04f, 0.42f, 0.62f);
            Color foam = mat.HasProperty("_FoamColor") ? mat.GetColor("_FoamColor") : new Color(0.92f, 0.97f, 1f);
            Color fresnel = mat.HasProperty("_FresnelColor") ? mat.GetColor("_FresnelColor") : new Color(0.2f, 0.58f, 0.82f);
            Color spec = mat.HasProperty("_SpecColorSea") ? mat.GetColor("_SpecColorSea") : new Color(1f, 0.97f, 0.88f);

            ModulatePalette(kv.Value, ref deep, ref shallow, ref foam, ref fresnel, ref spec);

            ApplyVariant(mat, shader, kv.Value);
            mat.SetColor("_DeepColor", deep);
            mat.SetColor("_ShallowColor", shallow);
            mat.SetColor("_FoamColor", foam);
            mat.SetColor("_FresnelColor", fresnel);
            mat.SetColor("_SpecColorSea", spec);

            EditorUtility.SetDirty(mat);
            summary.AppendLine($"  Level{level}: {kv.Value}  (depth={(GetPreset(kv.Value).useDepth ? "ACIK" : "kapali")})");
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[BazdeWaterVariants] Su materyalleri:\n" + summary);
        return true;
    }

    static void ApplyVariant(Material mat, Shader shader, WaterVariant v)
    {
        var p = GetPreset(v);

        mat.shader = shader;
        mat.SetFloat("_WaveAmplitude", p.amplitude);
        mat.SetFloat("_WaveSpeed", p.speed);
        mat.SetFloat("_WaveScale", p.waveScale);
        mat.SetFloat("_NormalStrength", p.normalStrength);
        mat.SetFloat("_FoamThreshold", p.foamThreshold);
        mat.SetFloat("_FoamIntensity", p.foamIntensity);
        mat.SetFloat("_CausticStrength", p.caustic);
        mat.SetFloat("_SparkleStrength", p.sparkle);
        mat.SetFloat("_WaveChop", p.chop);
        mat.SetFloat("_SpecPower", p.specPower);
        mat.SetFloat("_SpecIntensity", p.specIntensity);
        mat.SetFloat("_FresnelPower", p.fresnelPower);
        mat.SetFloat("_SubsurfaceStrength", p.subsurface);

        mat.SetFloat("_DepthFoamDistance", Mathf.Max(0.5f, p.depthFoamDistance));
        mat.SetFloat("_ShoreFoamPower", Mathf.Max(0.5f, p.shoreFoamPower));
        mat.SetFloat("_DepthShallowStart", p.depthTintStart);
        mat.SetFloat("_DepthDeepEnd", Mathf.Max(p.depthTintStart + 0.5f, p.depthTintEnd));

        // Flat-shaded low-poly kalite dili: bantli renk/isik + keskin kopuk kenari.
        mat.SetFloat("_FacetBands", 3f);
        mat.SetFloat("_FoamSharpness", 0.88f);

        // Depth kodu yalnizca ilgili varyantlarda derlenir.
        if (p.useDepth) mat.EnableKeyword("_WATER_DEPTH_FX");
        else mat.DisableKeyword("_WATER_DEPTH_FX");

        // URP'de depth texture opak gecisten SONRA kopyalanir; bu yuzden depth kullanan
        // varyantlar seffaf kuyrugunda ve kendi derinligini yazmadan cizilmeli.
        if (p.useDepth)
        {
            mat.SetFloat("_ZWriteMode", 0f);
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            mat.SetFloat("_ZWriteMode", 1f);
            mat.renderQueue = (int)RenderQueue.Geometry;
        }
    }

    /// <summary>Varyantin karakteristik rengini korunan biyom paletine uygular.</summary>
    static void ModulatePalette(WaterVariant v,
        ref Color deep, ref Color shallow, ref Color foam, ref Color fresnel, ref Color spec)
    {
        switch (v)
        {
            case WaterVariant.Calm: // turkuaza kayma, parlak kopuk
                shallow = Color.Lerp(shallow, new Color(0.06f, 0.55f, 0.58f, 1f), 0.25f);
                foam = Color.Lerp(foam, Color.white, 0.35f);
                break;
            case WaterVariant.ShoreFoam: // serin beyaz kopuk, parlak sig su
                shallow *= 1.08f; shallow.a = 1f;
                foam = Color.Lerp(foam, new Color(0.95f, 0.98f, 1f, 1f), 0.5f);
                break;
            case WaterVariant.DeepLagoon: // doygun derin mavi, parlak turkuaz sig
                deep = Color.Lerp(deep, new Color(0.01f, 0.10f, 0.26f, 1f), 0.35f);
                shallow *= 1.10f; shallow.a = 1f;
                fresnel = Color.Lerp(fresnel, new Color(0.15f, 0.62f, 0.72f, 1f), 0.2f);
                break;
            case WaterVariant.Storm: // koyu deniz, beyaz kopuk, soguk isik
                deep *= 0.78f; deep.a = 1f;
                foam = Color.Lerp(foam, Color.white, 0.6f);
                fresnel = Color.Lerp(fresnel, new Color(0.55f, 0.62f, 0.70f, 1f), 0.15f);
                break;
            default: // Crystal: soluk / buzlu, sise yakin tonlar
                deep = Color.Lerp(deep, new Color(0.16f, 0.30f, 0.38f, 1f), 0.55f); deep.a = 1f;
                shallow = Color.Lerp(shallow, new Color(0.34f, 0.66f, 0.70f, 1f), 0.50f); shallow.a = 1f;
                fresnel = Color.Lerp(fresnel, new Color(0.72f, 0.86f, 0.92f, 1f), 0.35f);
                spec = Color.Lerp(spec, new Color(0.88f, 0.95f, 1f, 1f), 0.45f);
                break;
        }
    }

    /// <summary>
    /// Global tam ekran depth kopyasini KAPATIR; depth'i yalnizca su kullanan sahnelerin
    /// ana kamerasinda (UniversalAdditionalCameraData.requiresDepthTexture) acar.
    /// Boylece menu / su olmayan kameralar bosuna depth kopyasi odemez.
    /// </summary>
    static void EnsureDepthTexture()
    {
        DisableGlobalDepth(PcRpAssetPath);
        DisableGlobalDepth(MobileRpAssetPath);
    }

    static void DisableGlobalDepth(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        if (asset == null)
        {
            Debug.LogWarning("[BazdeWaterVariants] RP asset yok: " + path);
            return;
        }

        var so = new SerializedObject(asset);
        var prop = so.FindProperty("m_RequireDepthTexture");
        if (prop != null && prop.boolValue)
        {
            prop.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"[BazdeWaterVariants] Global depth texture KAPATILDI: {path}");
        }
    }

    /// <summary>
    /// Su iceren tek bir bolum sahnesini acar, ana kameralarda depth texture ister ve kaydeder.
    /// script_eval 60 sn sinirini asmamak icin bolum basina ayri cagrilir.
    /// </summary>
    public static string ConfigureSceneDepth(int level)
    {
        return ConfigureSceneDepthCore(level);
    }

    static string ConfigureSceneDepthCore(int level)
    {
        string scenePath = $"Assets/Scenes/Level{level}.unity";
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

        bool any = false;
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
        {
            if (cam == null) continue;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) continue;

            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) continue;
            data.requiresDepthTexture = true;
            EditorUtility.SetDirty(cam);
            EditorUtility.SetDirty(data);
            any = true;
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        string msg = $"Level{level}: kamera depth={(any ? "ACIK" : "kamera yok")}";
        Debug.Log("[BazdeWaterVariants] " + msg);
        return msg;
    }

    /// <summary>MainMenu'de su yok -> kamera depth kapali kalir.</summary>
    public static string ConfigureMainMenuDepth()
    {
        return ConfigureMainMenuDepthCore();
    }

    static string ConfigureMainMenuDepthCore()
    {
        string menuPath = "Assets/Scenes/MainMenu.unity";
        if (!System.IO.File.Exists(menuPath)) return "MainMenu yok";
        var menu = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            menuPath, UnityEditor.SceneManagement.OpenSceneMode.Single);
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
        {
            if (cam == null) continue;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) continue;
            data.requiresDepthTexture = false;
            EditorUtility.SetDirty(cam);
            EditorUtility.SetDirty(data);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(menu);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(menu);
        return "MainMenu: kamera depth=kapali";
    }

    [MenuItem("Tools/Parkur/Su - Varyasyonlari Dogrula")]
    public static void Verify()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var kv in LevelVariantMap)
        {
            string matPath = $"{MaterialsDir}/Biome_L{kv.Key}_Surface.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { sb.AppendLine($"L{kv.Key}: materyal yok"); continue; }
            bool kw = mat.IsKeywordEnabled("_WATER_DEPTH_FX");
            sb.AppendLine($"L{kv.Key}: {kv.Value} shader={(mat.shader != null ? mat.shader.name : "YOK")} " +
                          $"depthKw={kw} amp={mat.GetFloat("_WaveAmplitude"):F2} " +
                          $"chop={mat.GetFloat("_WaveChop"):F2} foam={mat.GetFloat("_FoamIntensity"):F2}");
        }

        var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpAssetPath);
        var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
        sb.AppendLine("Mobile depth texture = " + (mobile != null ? mobile.supportsCameraDepthTexture.ToString() : "?"));
        sb.AppendLine("PC depth texture     = " + (pc != null ? pc.supportsCameraDepthTexture.ToString() : "?"));
        Debug.Log("[BazdeWaterVariants] Dogrulama:\n" + sb);
    }
}
