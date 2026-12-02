using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 10 (Kürdistan Newroz Finali — 21 Işınlı Zafer):
/// Oyunun büyük final bölümü. Karanlık yıldızlı Zagros gecesinde Kürdistan bayrağı renkleriyle
/// (Kırmızı-Beyaz-Yeşil ve 21 Işınlı Altın Güneş) ışıklandırılmış, kolay ve keyifli akışlı,
/// 6 bölümlük uzun ve unutulmaz bir kutlama parkuru.
/// ÖZEL FİNAL ÖZELLİKLERİ:
///  - Işıklı Newroz Güneş Hız Çemberleri (NewrozBoostGate: geçici hız artışı + 4 renk kıvılcım + melodi)
///  - Yükselen Kırmızı-Beyaz-Yeşil Bayrak Köprüsü Töreni
///  - Üç renkli ışıklı fener sütunlarıyla çevrili Panoramik Gökyüzü Seyir Terası
///  - Zirvede dönen 21 Işınlı Dev Altın Güneş Anıtı, 3 Kürdistan bayrağı, 4 Newroz ateş çanağı
///  - Zirveye çıkınca gökyüzünü aydınlatan Kırmızı-Beyaz-Yeşil-Altın Newroz Havai Fişek Gösterisi!
/// </summary>
[InitializeOnLoad]
public static class Level10Builder
{
    private const string PendingBuildMarker = "Assets/Environment/Generated/.pending_build_level10";

    private struct FinaleMaterials
    {
        public Material WhitePlatform;
        public Material RedGlow;
        public Material WhiteGlow;
        public Material GreenGlow;
        public Material GoldSunGlow;
        public Material SparkParticle;
    }

    static Level10Builder()
    {
        EditorApplication.delayCall += TryRunPendingAutoBuild;
    }

    static void TryRunPendingAutoBuild()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(PendingBuildMarker)) return;

        try { File.Delete(PendingBuildMarker); } catch { return; }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isDirty)
        {
            bool ok = EditorUtility.DisplayDialog(
                "Level 10 (Büyük Kürdistan Newroz Finali) Hazır",
                "Level 10 sahnesi ve Biyom 10 (Newroz Gecesi) prefabları üretilecek.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Level 10'u Üret",
                "İptal (Daha Sonra Menüden Üret)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        UpdatePreviousGoalToLevel10Safely();
        BuildLevel10Scene();
    }

    /// <summary>Level 9'daki manuel düzenlemelere (ör. özel gökyüzüne) dokunmadan yalnızca bitiş hedefini Level10 yapar.</summary>
    static void UpdatePreviousGoalToLevel10Safely()
    {
        const string path = "Assets/Scenes/Level9.unity";
        if (!File.Exists(path)) return;

        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (!s.IsValid()) return;

        bool changed = false;
        foreach (var root in s.GetRootGameObjects())
            foreach (var goal in root.GetComponentsInChildren<LevelGoal>(true))
                if (goal != null && goal.nextSceneName != "Level10")
                {
                    goal.nextSceneName = "Level10";
                    EditorUtility.SetDirty(goal);
                    changed = true;
                }

        if (changed) EditorSceneManager.SaveScene(s);
    }

    [MenuItem("Tools/Parkur/Level 10 Sahnesini Olustur (Kurdistan Newroz Finali)")]
    public static void BuildLevel10Scene()
    {
        var shared = KurdistanEnvironmentAssets.EnsureSharedAssets();
        var mats = EnsureFinaleMaterials(shared.FlameParticleMat);

        var ctx = KayKitLevelKit.CreateSceneContext(
            "Assets/Scenes/Level10.unity",
            "LEVEL 10 - NEWROZ FİNALİ",
            new Vector3(0f, 1.05f, -1.5f),
            Quaternion.identity,
            -14f,
            new Vector3(18f, -18f, 88f),
            new Vector3(360f, 8f, 380f));

        Section1_NewrozWelcomeBoulevard(ctx.LevelRoot, ctx.BeaconMat, mats);
        Section2_EmeraldValleyAndSunTrampolines(ctx.LevelRoot, ctx.BeaconMat, mats);
        Section3_FestiveWheelAndTricolorPromenade(ctx.LevelRoot, ctx.BeaconMat, mats);
        Section4_CeremonialFlagBridgeAndGentleRoller(ctx.LevelRoot, ctx.BeaconMat, mats);
        Section5_PanoramicSkyRideAndGoldenSprint(ctx.LevelRoot, ctx.BeaconMat, mats);
        Section6_GrandNewrozSummitAndFireworks(ctx.LevelRoot, mats);

        KayKitLevelKit.SaveSceneAndRegisterBuild(ctx);
        Debug.Log("[Level10Builder] Level 10 (Kürdistan Newroz Finali — 21 Işınlı Zafer) başarıyla oluşturuldu!");
    }

    static FinaleMaterials EnsureFinaleMaterials(Material sparkParticleMat)
    {
        KurdistanEnvironmentAssets.EnsureFolders();
        string dir = KurdistanEnvironmentAssets.MaterialsDir;

        return new FinaleMaterials
        {
            WhitePlatform = CreateOrUpdateEmissiveMat($"{dir}/Finale_PlatformWhite.mat",
                new Color(0.95f, 0.96f, 0.98f), new Color(0.24f, 0.25f, 0.28f), 0.22f),
            RedGlow = CreateOrUpdateEmissiveMat($"{dir}/Finale_RedGlow.mat",
                new Color(0.95f, 0.12f, 0.16f), new Color(2.1f, 0.20f, 0.24f), 0.35f),
            WhiteGlow = CreateOrUpdateEmissiveMat($"{dir}/Finale_WhiteGlow.mat",
                new Color(1.0f, 1.0f, 1.0f), new Color(1.65f, 1.68f, 1.75f), 0.30f),
            GreenGlow = CreateOrUpdateEmissiveMat($"{dir}/Finale_GreenGlow.mat",
                new Color(0.12f, 0.78f, 0.30f), new Color(0.20f, 1.90f, 0.50f), 0.35f),
            GoldSunGlow = CreateOrUpdateEmissiveMat($"{dir}/Finale_GoldSunGlow.mat",
                new Color(1.0f, 0.84f, 0.14f), new Color(2.45f, 1.90f, 0.22f), 0.45f),
            SparkParticle = sparkParticleMat
        };
    }

    static Material CreateOrUpdateEmissiveMat(string assetPath, Color baseColor, Color emissionColor, float smoothness)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Transform Sec(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static GameObject PlaceWhitePlatform(string yellowRelPath, string name, Vector3 pos, Vector3 scale, Transform parent, FinaleMaterials mats, Quaternion? rot = null)
    {
        var go = KayKitLevelKit.PlacePlatform(yellowRelPath, name, pos, scale, parent, rot);
        if (go != null && mats.WhitePlatform != null)
        {
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var arr = new Material[mr.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = mats.WhitePlatform;
                mr.sharedMaterials = arr;
            }
        }
        return go;
    }

    static ActivatedBridge PlaceWhiteActivatedBridge(string yellowRelPath, string name, Vector3 startPos, Vector3 activeOffset, float moveSpeed, Transform parent, FinaleMaterials mats)
    {
        var bridge = KayKitLevelKit.PlaceActivatedBridge(yellowRelPath, name, startPos, activeOffset, moveSpeed, parent);
        if (bridge != null && mats.WhitePlatform != null)
        {
            foreach (var mr in bridge.GetComponentsInChildren<MeshRenderer>(true))
            {
                var arr = new Material[mr.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = mats.WhitePlatform;
                mr.sharedMaterials = arr;
            }
        }
        return bridge;
    }

    static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float range = 14f, float intensity = 2.8f)
    {
        var go = new GameObject(name, typeof(Light));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.GetComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
    }

    static void PlaceNewrozBoostHoop(string relPath, string name, Vector3 pos, Quaternion rot, Color glowColor, Transform parent, FinaleMaterials mats, float scale = 0.95f)
    {
        var go = KayKitLevelKit.PlaceProp(relPath, name, pos, rot, Vector3.one * scale, parent, addCollider: false);
        if (go == null) return;

        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.35f, 0f);
        trigger.size = new Vector3(3.4f, 3.2f, 1.6f);

        var lightGO = new GameObject("GateGlow", typeof(Light));
        lightGO.transform.SetParent(go.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        var l = lightGO.GetComponent<Light>();
        l.type = LightType.Point;
        l.color = glowColor;
        l.range = 11f;
        l.intensity = 3.0f;

        var gate = go.AddComponent<NewrozBoostGate>();
        gate.gateGlowColor = glowColor;
        gate.gateLight = l;
        gate.sparkParticleMaterial = mats.SparkParticle;
    }

    /// <summary>Platform kenarlarına parlayan Kırmızı-Beyaz-Yeşil ışık şeritleri (çarpıştırıcısız) ekler.</summary>
    static void AddTricolorSideStrips(Transform parent, string name, Vector3 floorCenter, float halfX, float halfZ, bool alongZ, FinaleMaterials mats)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.position = floorCenter;

        Material[] stripMats = { mats.RedGlow, mats.WhiteGlow, mats.GreenGlow };
        for (int side = -1; side <= 1; side += 2)
        {
            for (int c = 0; c < 3; c++)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = $"Strip_{(side < 0 ? "L" : "R")}_{c}";
                bar.transform.SetParent(root, false);
                Object.DestroyImmediate(bar.GetComponent<Collider>());

                float len = (alongZ ? halfZ * 2f : halfX * 2f) * 0.30f;
                float segOffset = (c - 1) * len * 1.05f;
                if (alongZ)
                {
                    bar.transform.localPosition = new Vector3(side * (halfX - 0.12f), 0.04f, segOffset);
                    bar.transform.localScale = new Vector3(0.14f, 0.08f, len);
                }
                else
                {
                    bar.transform.localPosition = new Vector3(segOffset, 0.04f, side * (halfZ - 0.12f));
                    bar.transform.localScale = new Vector3(len, 0.08f, 0.14f);
                }

                var mr = bar.GetComponent<MeshRenderer>();
                mr.sharedMaterial = stripMats[c];
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }

    /// <summary>Karanlık gecede yolu ve manzarayı süsleyen parlayan Kürdistan fener sütunu.</summary>
    static void PlaceTricolorLanternPillar(Transform parent, string name, Vector3 basePos, FinaleMaterials mats, Color lightColor)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.position = basePos;

        KayKitLevelKit.PlaceProp("neutral/pillar_1x1x4", "Shaft", basePos, Quaternion.identity, new Vector3(0.75f, 1.15f, 0.75f), root, addCollider: false);

        Material[] ringMats = { mats.GreenGlow, mats.WhiteGlow, mats.RedGlow, mats.GoldSunGlow };
        for (int i = 0; i < 4; i++)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = $"GlowBand_{i}";
            ring.transform.SetParent(root, false);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.localPosition = new Vector3(0f, 3.6f + i * 0.32f, 0f);
            float r = (i == 3) ? 0.52f : 0.76f;
            ring.transform.localScale = new Vector3(r, 0.14f, r);
            var mr = ring.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ringMats[i];
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        AddPointLight(root, "LanternGlow", basePos + new Vector3(0f, 4.9f, 0f), lightColor, 15f, 3.0f);
    }

    /// <summary>Zafer Zirvesi'nin arkasında yavaşça dönen 21 Işınlı Dev Altın Güneş Anıtı!</summary>
    static void PlaceGiant21RaySunMonument(Transform parent, Vector3 centerPos, FinaleMaterials mats)
    {
        var sunRoot = new GameObject("Kurdistan21RaySunMonument").transform;
        sunRoot.SetParent(parent, false);
        sunRoot.position = centerPos;

        // Merkez altın güneş diski
        var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        core.name = "SunCoreDisc";
        core.transform.SetParent(sunRoot, false);
        Object.DestroyImmediate(core.GetComponent<Collider>());
        core.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        core.transform.localScale = new Vector3(3.2f, 0.18f, 3.2f);
        var coreMr = core.GetComponent<MeshRenderer>();
        coreMr.sharedMaterial = mats.GoldSunGlow;
        coreMr.shadowCastingMode = ShadowCastingMode.Off;

        // 21 sembolik altın güneş ışını
        const int rayCount = 21;
        for (int i = 0; i < rayCount; i++)
        {
            float angleDeg = i * (360f / rayCount);
            float rad = angleDeg * Mathf.Deg2Rad;
            var ray = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ray.name = $"SunRay_{i + 1:00}";
            ray.transform.SetParent(sunRoot, false);
            Object.DestroyImmediate(ray.GetComponent<Collider>());

            float dist = 2.45f;
            ray.transform.localPosition = new Vector3(Mathf.Cos(rad) * dist, Mathf.Sin(rad) * dist, 0f);
            ray.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg - 90f);
            ray.transform.localScale = new Vector3(0.24f, 1.95f, 0.16f);

            var mr = ray.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mats.GoldSunGlow;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Yavaş ve görkemli dönüş
        var rot = sunRoot.gameObject.AddComponent<ContinuousRotator>();
        rot.rotationAxis = ContinuousRotator.Axis.Z_DikeyTekerlek;
        rot.rotationSpeed = 8f;
        rot.configVersion = 3;
        rot.useExplicitSetup = true;

        AddPointLight(sunRoot, "SunMonumentHalo", centerPos + new Vector3(0f, 0f, -1.8f), new Color(1.0f, 0.84f, 0.24f), 26f, 4.5f);
    }

    /// <summary>Büyük Zafer Meydanı zeminine parlayan Kırmızı-Beyaz-Yeşil + Altın Güneş halısı yerleştirir.</summary>
    static void AddKurdistanFlagCarpet(Transform parent, Vector3 floorCenter, float width, float depth, FinaleMaterials mats)
    {
        var carpet = new GameObject("KurdistanFlagFloorCarpet").transform;
        carpet.SetParent(parent, false);
        carpet.position = floorCenter + new Vector3(0f, 0.03f, 0f);

        Material[] bands = { mats.RedGlow, mats.WhiteGlow, mats.GreenGlow };
        float bandDepth = depth / 3f;
        for (int i = 0; i < 3; i++)
        {
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = $"FlagCarpetBand_{i}";
            strip.transform.SetParent(carpet, false);
            Object.DestroyImmediate(strip.GetComponent<Collider>());
            strip.transform.localPosition = new Vector3(0f, 0f, (1 - i) * bandDepth);
            strip.transform.localScale = new Vector3(width, 0.03f, bandDepth * 0.96f);
            var mr = strip.GetComponent<MeshRenderer>();
            mr.sharedMaterial = bands[i];
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Ortada parlayan Altın Güneş madalyonu
        var sunEmblem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        sunEmblem.name = "FlagCarpetSunEmblem";
        sunEmblem.transform.SetParent(carpet, false);
        Object.DestroyImmediate(sunEmblem.GetComponent<Collider>());
        sunEmblem.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        sunEmblem.transform.localScale = new Vector3(2.8f, 0.025f, 2.8f);
        var smr = sunEmblem.GetComponent<MeshRenderer>();
        smr.sharedMaterial = mats.GoldSunGlow;
        smr.shadowCastingMode = ShadowCastingMode.Off;
    }

    // =========================================================================
    // BÖLÜM 1 (+Z): Newroz Meşale Bulvarı (Kırmızı -> Beyaz -> Yeşil + Altın Hız Çemberleri)
    // =========================================================================
    static void Section1_NewrozWelcomeBoulevard(Transform parent, Material beacon, FinaleMaterials mats)
    {
        var s = Sec(parent, "Section1_NewrozWelcomeBoulevard");

        KayKitLevelKit.PlacePlatform("red/platform_6x6x2_red", "StartIsland", new Vector3(0f, -1.0f, 0f), Vector3.one, s);
        KayKitLevelKit.PlaceArch("yellow/arch_wide_yellow", "WelcomeArch", new Vector3(0f, 1.0f, 2.4f), Quaternion.identity, Vector3.one, s);
        AddTricolorSideStrips(s, "StartTricolorTrim", new Vector3(0f, 1.0f, 0f), 2.9f, 2.9f, alongZ: true, mats);
        AddPointLight(s, "StartGoldLight", new Vector3(0f, 4.4f, 0.5f), new Color(1.0f, 0.84f, 0.30f), 16f, 3.0f);

        PlaceWhitePlatform("yellow/platform_4x4x1_yellow", "WhitePlaza_1A", new Vector3(0f, 0.0f, 6.8f), Vector3.one, s, mats);
        PlaceNewrozBoostHoop("yellow/hoop_yellow", "NewrozGate_1A", new Vector3(0f, 1.0f, 6.8f), Quaternion.identity, new Color(1.0f, 0.85f, 0.2f), s, mats);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_1", new Vector3(0f, 2.6f, 6.8f), s);

        // Keyifli hızlandıran yeşil konveyör + alçak kolay atlama barı
        KayKitLevelKit.PlaceConveyorBelt("green/conveyor_4x8x1_green", "BoostConveyor_1B",
            new Vector3(0f, 0.1f, 14.4f), Quaternion.identity, beltSpeed: 3.0f, s);
        KayKitLevelKit.PlaceHurdleBar("yellow/barrier_4x1x1_yellow", "EasyHurdle_1B",
            new Vector3(0f, 1.1f, 14.4f), Quaternion.identity, new Vector3(0.95f, 0.45f, 0.6f), s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_2", new Vector3(0f, 2.7f, 14.4f), s);
        AddPointLight(s, "ConveyorLight_1B", new Vector3(0f, 4.0f, 14.4f), new Color(0.20f, 0.92f, 0.42f), 14f, 2.6f);

        // Kırmızı -> Beyaz -> Yeşil bayrak basamakları
        KayKitLevelKit.PlacePlatform("red/platform_4x4x1_red", "FlagStep_Red_1C", new Vector3(-1.2f, 0.3f, 22.0f), Vector3.one, s);
        PlaceWhitePlatform("yellow/platform_4x4x1_yellow", "FlagStep_White_1D", new Vector3(1.2f, 0.5f, 27.6f), Vector3.one, s, mats);
        PlaceNewrozBoostHoop("yellow/hoop_yellow", "NewrozGate_1D", new Vector3(1.2f, 1.5f, 27.6f), Quaternion.identity, new Color(1.0f, 0.85f, 0.2f), s, mats);
        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "FlagStep_Green_1E", new Vector3(0f, 0.7f, 33.2f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_3", new Vector3(0f, 3.3f, 33.2f), s);

        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "Checkpoint1_Island", new Vector3(0f, 0.8f, 40.0f), Vector3.one, s);
        AddTricolorSideStrips(s, "CP1_Trim", new Vector3(0f, 1.8f, 40.0f), 2.9f, 2.9f, alongZ: true, mats);
        KayKitLevelKit.PlaceCheckpoint(1, new Vector3(0f, 1.8f, 40.0f), Quaternion.Euler(0f, 90f, 0f), beacon, s, new Vector3(-2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnEastSign_1", new Vector3(0f, 1.8f, 42.4f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // =========================================================================
    // BÖLÜM 2 (+X): Zümrüt Vadi & Çift Altın Güneş Trambolini
    // =========================================================================
    static void Section2_EmeraldValleyAndSunTrampolines(Transform parent, Material beacon, FinaleMaterials mats)
    {
        var s = Sec(parent, "Section2_EmeraldValleyAndSunTrampolines");

        KayKitLevelKit.PlaceSlope("green/platform_slope_4x6x4_green", "EastRamp_2A",
            new Vector3(6.0f, 0.8f, 40.0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one, s);
        PlaceNewrozBoostHoop("yellow/hoop_yellow", "NewrozGate_2A", new Vector3(9.5f, 4.4f, 40.0f), Quaternion.Euler(0f, 90f, 0f), new Color(1.0f, 0.85f, 0.2f), s, mats);

        PlaceWhitePlatform("yellow/platform_6x6x1_yellow", "SunTerrace_2B", new Vector3(13.6f, 3.8f, 40.0f), Vector3.one, s, mats);
        AddTricolorSideStrips(s, "Terrace2B_Trim", new Vector3(13.6f, 4.8f, 40.0f), 2.9f, 2.9f, alongZ: false, mats);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_4", new Vector3(13.6f, 6.6f, 40.0f), s);

        // Keyifli Elmas #1 (güneye rahat yeşil file köprü + geniş altın teras)
        KayKitLevelKit.PlacePlatform("green/floor_net_4x4x1_green", "NetBridge_2", new Vector3(13.6f, 4.0f, 33.4f), Vector3.one, s);
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "DiamondPedestal_1", new Vector3(13.6f, 4.2f, 27.8f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_1", new Vector3(13.6f, 6.4f, 27.8f), s);
        AddPointLight(s, "Diamond1_Glow", new Vector3(13.6f, 7.2f, 27.8f), new Color(1.0f, 0.84f, 0.25f), 12f, 2.5f);

        // Çift keyifli gökyüzü trambolini (geniş 6x6 iniş terasları!)
        KayKitLevelKit.PlacePlatform("red/platform_4x4x1_red", "TrampolineBase_2C", new Vector3(20.4f, 4.0f, 40.0f), Vector3.one, s);
        KayKitLevelKit.PlaceSpringPad("SpringPad_2C", new Vector3(20.4f, 4.25f, 40.0f), 8.8f, s);

        KayKitLevelKit.PlacePlatform("green/platform_6x6x1_green", "SkyTerrace_2D", new Vector3(27.4f, 8.8f, 40.0f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_5", new Vector3(27.4f, 11.6f, 40.0f), s);
        AddPointLight(s, "SkyTerrace2D_Light", new Vector3(27.4f, 12.6f, 40.0f), new Color(0.22f, 0.92f, 0.42f), 14f, 2.6f);

        PlaceWhitePlatform("yellow/platform_4x4x1_yellow", "TrampolineBase_2E", new Vector3(34.2f, 9.0f, 40.0f), Vector3.one, s, mats);
        KayKitLevelKit.PlaceSpringPad("SpringPad_2E", new Vector3(34.2f, 9.25f, 40.0f), 8.8f, s);

        KayKitLevelKit.PlacePlatform("yellow/platform_6x6x1_yellow", "Checkpoint2_Island", new Vector3(41.2f, 13.8f, 40.0f), Vector3.one, s);
        AddTricolorSideStrips(s, "CP2_Trim", new Vector3(41.2f, 14.8f, 40.0f), 2.9f, 2.9f, alongZ: false, mats);
        KayKitLevelKit.PlaceCheckpoint(2, new Vector3(41.2f, 14.8f, 40.0f), Quaternion.identity, beacon, s, new Vector3(2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnNorthSign_2", new Vector3(43.6f, 14.8f, 40.0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // =========================================================================
    // BÖLÜM 3 (+Z): Newroz Çarkı, Üç Renkli Halay Yürüyüşü & Eğlenceli Süpürücü
    // =========================================================================
    static void Section3_FestiveWheelAndTricolorPromenade(Transform parent, Material beacon, FinaleMaterials mats)
    {
        var s = Sec(parent, "Section3_FestiveWheelAndTricolorPromenade");

        // Yavaş ve geniş şenlik çarkı (24°/sn)
        KayKitLevelKit.PlaceSpinningWheelDeck("FestiveWheel_3A", new Vector3(41.2f, 14.0f, 49.6f), 1.25f, 24f, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_6", new Vector3(41.2f, 16.6f, 49.6f), s);
        AddPointLight(s, "WheelLight_3A", new Vector3(41.2f, 18.0f, 49.6f), new Color(1.0f, 0.84f, 0.24f), 16f, 2.8f);

        // Kırmızı -> Beyaz -> Yeşil üç renkli halay geçidi
        KayKitLevelKit.PlacePlatform("red/platform_4x4x1_red", "Halay_Red_3B", new Vector3(41.2f, 14.2f, 58.6f), Vector3.one, s);
        PlaceWhitePlatform("yellow/platform_4x4x1_yellow", "Halay_White_3C", new Vector3(41.2f, 14.4f, 64.2f), Vector3.one, s, mats);
        PlaceNewrozBoostHoop("yellow/hoop_yellow", "NewrozGate_3C", new Vector3(41.2f, 15.4f, 64.2f), Quaternion.identity, new Color(1.0f, 0.85f, 0.2f), s, mats);
        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "Halay_Green_3D", new Vector3(41.2f, 14.6f, 69.8f), Vector3.one, s);

        // Geniş ve güvenli (deliksiz) eğlenceli süpürücü arenası (yavaş 30°/sn)
        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "PlayfulSweeperArena_3E",
            new Vector3(41.2f, 14.8f, 77.6f), new Vector3(1.35f, 1f, 1.35f), s);
        KayKitLevelKit.PlaceHighSweeper("yellow/swiper_double_yellow", "PlayfulSweeper_3E",
            new Vector3(41.2f, 15.8f, 77.6f), new Vector3(1.1f, 1.25f, 1.1f), 30f, isQuad: false, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_7", new Vector3(41.2f, 17.8f, 77.6f), s);
        AddPointLight(s, "Arena3E_Light", new Vector3(41.2f, 19.2f, 77.6f), new Color(1.0f, 0.35f, 0.28f), 15f, 2.6f);

        // Keyifli Elmas #2 (doğuya geniş güvenli yeşil teras)
        KayKitLevelKit.PlacePlatform("green/platform_4x4x1_green", "DiamondPedestal_2", new Vector3(49.2f, 15.0f, 77.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_2", new Vector3(49.2f, 17.2f, 77.6f), s);

        KayKitLevelKit.PlacePlatform("green/platform_6x6x1_green", "Checkpoint3_Island", new Vector3(41.2f, 15.0f, 86.4f), Vector3.one, s);
        AddTricolorSideStrips(s, "CP3_Trim", new Vector3(41.2f, 16.0f, 86.4f), 2.9f, 2.9f, alongZ: true, mats);
        KayKitLevelKit.PlaceCheckpoint(3, new Vector3(41.2f, 16.0f, 86.4f), Quaternion.Euler(0f, -90f, 0f), beacon, s, new Vector3(2.0f, 0f, 2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_left_yellow", "TurnWestSign_3", new Vector3(41.2f, 16.0f, 88.8f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // =========================================================================
    // BÖLÜM 4 (-X): Zagros Düğme Töreni, Yükselen Bayrak Köprüsü & Sakin Silindir
    // =========================================================================
    static void Section4_CeremonialFlagBridgeAndGentleRoller(Transform parent, Material beacon, FinaleMaterials mats)
    {
        var s = Sec(parent, "Section4_CeremonialFlagBridgeAndGentleRoller");

        PlaceWhitePlatform("yellow/platform_6x6x1_yellow", "SwitchPlaza_4A", new Vector3(33.6f, 15.2f, 86.4f), Vector3.one, s, mats);
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "ButtonAlcove_4A", new Vector3(33.6f, 15.4f, 93.0f), Vector3.one, s);

        // Düğmeye basınca yükselen 3 parçalı Kırmızı - Beyaz - Yeşil Kürdistan Bayrağı Köprüsü!
        var bridgeRed = KayKitLevelKit.PlaceActivatedBridge("red/platform_4x4x1_red", "FlagBridge_Red_4B",
            new Vector3(27.0f, 9.6f, 86.4f), new Vector3(0f, 5.8f, 0f), 6.0f, s);
        var bridgeWhite = PlaceWhiteActivatedBridge("yellow/platform_4x4x1_yellow", "FlagBridge_White_4C",
            new Vector3(21.4f, 9.6f, 86.4f), new Vector3(0f, 6.0f, 0f), 6.0f, s, mats);
        var bridgeGreen = KayKitLevelKit.PlaceActivatedBridge("green/platform_4x4x1_green", "FlagBridge_Green_4D",
            new Vector3(15.8f, 9.6f, 86.4f), new Vector3(0f, 6.2f, 0f), 6.0f, s);

        KayKitLevelKit.PlacePressureButton("BridgeButton_10", new Vector3(33.6f, 16.4f, 93.0f),
            new List<ActivatedBridge> { bridgeRed, bridgeWhite, bridgeGreen }, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_8", new Vector3(21.4f, 18.4f, 86.4f), s);
        AddPointLight(s, "FlagBridgeGlow", new Vector3(21.4f, 19.6f, 86.4f), new Color(1.0f, 0.88f, 0.42f), 18f, 3.0f);

        // Yavaş, keyifli döner boru silindir (95°/sn, çok hafif itiş)
        KayKitLevelKit.PlaceRollingCylinder("GentleRoller_4E", new Vector3(8.2f, 16.0f, 86.4f), 4, 1.20f, 95f, s, alongZ: false, pushMultiplier: 0.35f);

        KayKitLevelKit.PlacePlatform("red/platform_4x4x1_red", "MidTerrace_4F", new Vector3(0.6f, 16.0f, 86.4f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_9", new Vector3(0.6f, 18.6f, 86.4f), s);

        // Keyifli Elmas #3 (güneye kolay altın ada)
        KayKitLevelKit.PlacePlatform("yellow/platform_4x4x1_yellow", "DiamondPedestal_3", new Vector3(0.6f, 16.2f, 80.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_3", new Vector3(0.6f, 18.4f, 80.6f), s);

        PlaceWhitePlatform("yellow/platform_6x6x1_yellow", "Checkpoint4_Island", new Vector3(-6.0f, 16.2f, 86.4f), Vector3.one, s, mats);
        AddTricolorSideStrips(s, "CP4_Trim", new Vector3(-6.0f, 17.2f, 86.4f), 2.9f, 2.9f, alongZ: false, mats);
        KayKitLevelKit.PlaceCheckpoint(4, new Vector3(-6.0f, 17.2f, 86.4f), Quaternion.identity, beacon, s, new Vector3(-2.0f, 0f, -2.0f));
        KayKitLevelKit.PlaceProp("yellow/signage_arrows_right_yellow", "TurnNorthSign_4", new Vector3(-8.4f, 17.2f, 86.4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.68f, s, addCollider: true);
    }

    // =========================================================================
    // BÖLÜM 5 (+Z): Panoramik Gökyüzü Seyir Terası & Üçlü Altın Güneş Hız Koşusu
    // =========================================================================
    static void Section5_PanoramicSkyRideAndGoldenSprint(Transform parent, Material beacon, FinaleMaterials mats)
    {
        var s = Sec(parent, "Section5_PanoramicSkyRideAndGoldenSprint");

        // Geniş 6x6 Panoramik Seyir Platformu (+12m kuzey, +2.6m tırmanış — manzara yolculuğu!)
        KayKitLevelKit.PlaceMovingPlatform("yellow/platform_6x6x1_yellow", "PanoramicMover_5A",
            new Vector3(-6.0f, 16.4f, 94.0f), new Vector3(0f, 2.6f, 12.0f), 3.2f, 1.0f, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_10", new Vector3(-6.0f, 20.4f, 100.0f), s);

        // Seyir yolunun iki yanında parlayan Kürdistan fener sütunları
        PlaceTricolorLanternPillar(s, "SkyLantern_L1", new Vector3(-11.4f, 15.6f, 95.5f), mats, new Color(0.96f, 0.22f, 0.24f));
        PlaceTricolorLanternPillar(s, "SkyLantern_R1", new Vector3(-0.6f, 15.6f, 95.5f), mats, new Color(0.18f, 0.88f, 0.36f));
        PlaceTricolorLanternPillar(s, "SkyLantern_L2", new Vector3(-11.4f, 17.4f, 104.5f), mats, new Color(1.0f, 0.86f, 0.22f));
        PlaceTricolorLanternPillar(s, "SkyLantern_R2", new Vector3(-0.6f, 17.4f, 104.5f), mats, new Color(1.0f, 0.96f, 0.90f));

        KayKitLevelKit.PlacePlatform("green/platform_6x6x1_green", "SprintPlaza_5B", new Vector3(-6.0f, 19.0f, 113.6f), Vector3.one, s);

        // Keyifli Elmas #4 (batıya geniş kırmızı teras)
        KayKitLevelKit.PlacePlatform("red/platform_4x4x1_red", "DiamondPedestal_4", new Vector3(-12.8f, 19.2f, 113.6f), Vector3.one, s);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Diamond, "Diamond_4", new Vector3(-12.8f, 21.4f, 113.6f), s);

        // BÜYÜK HIZ KOŞUSU: Kırmızı -> Altın -> Yeşil üçlü Newroz Güneş Çemberi + hız konveyörleri!
        KayKitLevelKit.PlaceConveyorBelt("green/conveyor_4x8x1_green", "GrandBoost_5C",
            new Vector3(-6.0f, 19.1f, 122.2f), Quaternion.identity, beltSpeed: 3.2f, s);
        PlaceNewrozBoostHoop("red/hoop_red", "NewrozGate_Red_5C", new Vector3(-6.0f, 20.1f, 122.2f), Quaternion.identity, new Color(0.98f, 0.20f, 0.24f), s, mats);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_11", new Vector3(-6.0f, 21.8f, 122.2f), s);

        PlaceWhitePlatform("yellow/platform_4x4x1_yellow", "GrandBridge_5D", new Vector3(-6.0f, 19.2f, 129.8f), Vector3.one, s, mats);
        PlaceNewrozBoostHoop("yellow/hoop_yellow", "NewrozGate_Gold_5D", new Vector3(-6.0f, 20.2f, 129.8f), Quaternion.identity, new Color(1.0f, 0.86f, 0.18f), s, mats);

        KayKitLevelKit.PlaceConveyorBelt("yellow/conveyor_4x8x1_yellow", "GrandBoost_5E",
            new Vector3(-6.0f, 19.3f, 137.4f), Quaternion.identity, beltSpeed: 3.2f, s);
        PlaceNewrozBoostHoop("green/hoop_green", "NewrozGate_Green_5E", new Vector3(-6.0f, 20.3f, 137.4f), Quaternion.identity, new Color(0.16f, 0.90f, 0.38f), s, mats);
        KayKitLevelKit.PlaceCollectible(CollectibleItem.CollectibleType.Star, "Star_12", new Vector3(-6.0f, 22.0f, 137.4f), s);

        KayKitLevelKit.PlacePlatform("red/platform_6x6x1_red", "Checkpoint5_Island", new Vector3(-6.0f, 19.4f, 146.0f), Vector3.one, s);
        AddTricolorSideStrips(s, "CP5_Trim", new Vector3(-6.0f, 20.4f, 146.0f), 2.9f, 2.9f, alongZ: true, mats);
        KayKitLevelKit.PlaceCheckpoint(5, new Vector3(-6.0f, 20.4f, 146.0f), Quaternion.identity, beacon, s, new Vector3(-2.0f, 0f, -2.0f));
    }

    // =========================================================================
    // BÖLÜM 6 (+Z): Büyük Newroz Zirvesi — Kürdistan Onur Meydanı & Havai Fişek Finali!
    // =========================================================================
    static void Section6_GrandNewrozSummitAndFireworks(Transform parent, FinaleMaterials mats)
    {
        var s = Sec(parent, "Section6_GrandNewrozSummitAndFireworks");

        // Geniş 6m törensel altın rampa + yanlarda fener sütunları
        KayKitLevelKit.PlaceSlope("yellow/platform_slope_6x6x4_yellow", "GrandCeremonialRamp_6A",
            new Vector3(-6.0f, 19.4f, 152.0f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, s);
        PlaceTricolorLanternPillar(s, "CeremonyLantern_L", new Vector3(-10.0f, 20.2f, 152.5f), mats, new Color(0.98f, 0.22f, 0.24f));
        PlaceTricolorLanternPillar(s, "CeremonyLantern_R", new Vector3(-2.0f, 20.2f, 152.5f), mats, new Color(0.18f, 0.90f, 0.36f));

        // Onur Köprüsü + Altın Zafer Kemeri
        PlaceWhitePlatform("yellow/platform_6x6x1_yellow", "HonorBridge_6B", new Vector3(-6.0f, 22.4f, 159.4f), Vector3.one, s, mats);
        AddTricolorSideStrips(s, "HonorBridge_Trim", new Vector3(-6.0f, 23.4f, 159.4f), 2.9f, 2.9f, alongZ: true, mats);
        KayKitLevelKit.PlaceArch("yellow/arch_wide_yellow", "HonorArch_6B", new Vector3(-6.0f, 23.4f, 159.4f), Quaternion.identity, Vector3.one * 1.1f, s);
        AddPointLight(s, "HonorArchLight", new Vector3(-6.0f, 27.0f, 159.4f), new Color(1.0f, 0.86f, 0.28f), 16f, 3.2f);

        // DEV KÜRDİSTAN ZAFER ZİRVESİ MEYDANI (13.2m x 13.2m, top Y=23.4)
        var summitGO = KayKitLevelKit.PlacePlatform("green/platform_6x6x2_green", "VictorySummitArena",
            new Vector3(-6.0f, 21.4f, 170.4f), new Vector3(2.2f, 1.0f, 2.2f), s);

        // Zemin üzerinde parlayan Kırmızı-Beyaz-Yeşil + Altın Güneş bayrak halısı
        AddKurdistanFlagCarpet(s, new Vector3(-6.0f, 23.4f, 170.4f), 11.4f, 11.4f, mats);

        // Zirvenin arkasında yavaşça dönen 21 Işınlı Dev Altın Güneş Anıtı
        PlaceGiant21RaySunMonument(s, new Vector3(-6.0f, 28.4f, 177.2f), mats);

        // Newroz Havai Fişek Finali (meydana adım atınca veya zaferde karanlık gökyüzünü 4 renkle aydınlatır!)
        var fireworksGO = new GameObject("NewrozFireworksFinale");
        fireworksGO.transform.SetParent(s, false);
        fireworksGO.transform.position = new Vector3(-6.0f, 23.4f, 170.4f);
        var fwCol = fireworksGO.AddComponent<BoxCollider>();
        fwCol.isTrigger = true;
        fwCol.center = new Vector3(0f, 2.2f, 0f);
        fwCol.size = new Vector3(13.0f, 4.5f, 13.0f);
        var fw = fireworksGO.AddComponent<NewrozFireworksFinale>();
        fw.sparkParticleMaterial = mats.SparkParticle;
        fw.launchAreaCenterOffset = new Vector3(0f, 9.8f, 3.2f);
        fw.launchAreaExtents = new Vector3(9.5f, 3.2f, 5.0f);
        fw.burstInterval = 0.68f;
        fw.startOnTriggerEnter = true;

        if (summitGO != null)
            AddPointLight(s, "SummitVictoryGlow", new Vector3(-6.0f, 28.0f, 170.4f), new Color(1.0f, 0.90f, 0.55f), 22f, 3.4f);

        // Zafer Bölgesi (oyun tamamlanınca başa dönme seçeneği: Level1)
        KayKitLevelKit.PlaceVictoryZone(new Vector3(-6.0f, 23.4f, 170.4f), Quaternion.identity, "Level1", s);
    }
}
