using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Canlı 3D Zagros Ana Menü sahnesini (BazdeHero + KayKit ada + Zagros dağları +
/// stilize deniz + yumuşak sinematik kamera + MainMenuUI) üretir ve Build Settings
/// sırasını korur.
/// </summary>
public static class MainMenuBuilder
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string HeroFbxPath = "Assets/Characters/BazdeHero/BazdeHero_Mobile_Humanoid.fbx";
    private const string ZagrosPrefabPath = "Assets/Environment/Generated/Prefabs/Biomes/ZagrosMountains_L1.prefab";
    private const string WavySeaPrefabPath = "Assets/Environment/Generated/Prefabs/Biomes/WavySea_L1.prefab";
    private const string RockRootPrefabPath = "Assets/Environment/Generated/Prefabs/IslandRockRoot.prefab";
    private const string BrazierPrefabPath = "Assets/Environment/Generated/Prefabs/NewrozBrazier.prefab";
    private const string TorchPrefabPath = "Assets/Environment/Generated/Prefabs/StoneTorch.prefab";
    private const string CloudPrefabPath = "Assets/Environment/Generated/Prefabs/LowPolyCloud.prefab";
    private const string EaglePrefabPath = "Assets/Environment/Generated/Prefabs/MountainEagle.prefab";
    private const string BushPrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_Bush_A.prefab";
    private const string GrassPrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_GrassClump_B.prefab";
    private const string FlowerPrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_WildFlower_C.prefab";
    private const string CliffRockPrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_CliffRock_C.prefab";
    private const string SeaStackPrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_SeaStack_A.prefab";
    private const string SeaRockPrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_SeaRock_B.prefab";
    private const string BirdPrefabPath = "Assets/_Overnight/EnvPack/Prefabs/Env_StylizedBird.prefab";
    private const string SkySunMaterialPath = "Assets/Environment/Generated/Materials/Mat_SkySun21Rays.mat";
    private const string SunGlowMaterialPath = "Assets/Environment/Generated/Materials/Finale_GoldSunGlow.mat";

    [MenuItem("Tools/Parkur/Ana Menu Sahnesini Olustur")]
    public static void CreateMainMenuScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[MainMenuBuilder] Play Mode açıkken sahne üretilemez. Önce oyunu durdur.");
            return;
        }

        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Golden Hour Zagros gökyüzü, sıcak atmosfer ışığı ve derinlik sisi
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.78f, 0.98f);
        RenderSettings.ambientEquatorColor = new Color(0.86f, 0.82f, 0.74f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.34f, 0.40f);
        // Belirgin atmosferik Zagros sisi (yakın kaya ve kahraman net, uzak dağlar yumuşak sisli derinlikte)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.68f, 0.83f, 0.96f);
        RenderSettings.fogStartDistance = 26f;
        RenderSettings.fogEndDistance = 275f;

        // Sinematik 3/4 sıcak altın güneş ışığı
        var sunGO = new GameObject("Directional Light");
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.94f, 0.80f);
        sun.intensity = 1.65f;
        sun.shadows = LightShadows.Soft;
        sunGO.transform.rotation = Quaternion.Euler(26f, -30f, 0f);

        // Canlı 3D Showcase Kamerası: karaktere DAHA YAKIN, ortalanmış, stilize su için Depth Texture AÇIK!
        var cameraGO = new GameObject("Main Camera");
        cameraGO.tag = "MainCamera";
        var camera = cameraGO.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.28f, 0.58f, 0.89f, 1f);
        camera.orthographic = false;
        camera.fieldOfView = 44f;
        camera.nearClipPlane = 0.2f;
        camera.farClipPlane = 1200f;
        camera.transform.position = new Vector3(-0.45f, 2.48f, -5.05f);
        camera.transform.LookAt(new Vector3(-1.70f, 2.12f, 0.35f));
        var urpCamData = cameraGO.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        urpCamData.requiresDepthOption = UnityEngine.Rendering.Universal.CameraOverrideOption.On;
        urpCamData.requiresColorOption = UnityEngine.Rendering.Universal.CameraOverrideOption.On;
        cameraGO.AddComponent<AudioListener>();
        var camShowcase = cameraGO.AddComponent<MainMenuCameraShowcase>();
        camShowcase.focusPoint = new Vector3(-1.70f, 2.12f, 0.35f);
        camShowcase.baseOffset = new Vector3(1.25f, 0.36f, -5.40f);

        // 3D Sahne Kökü
        var stage = new GameObject("Menu3DStage").transform;

        // 1. HeroIslandGroup: Doğal Yassı Zagros Kayası + Tüm Üst Prop'lar (Çıkış tuşunda HEPSİ birlikte titreyip düşer!)
        var islandGroup = new GameObject("HeroIslandGroup").transform;
        islandGroup.SetParent(stage, false);

        ZagrosHeroRockGenerator.CreateStylizedHeroRockMesa(islandGroup, new Vector3(-2.1f, 1.0f, 0f), "HeroShowcaseIsland");

        PlaceMenuPrefab(BrazierPrefabPath, "MenuNewrozBrazier", new Vector3(-3.85f, 1.0f, 1.45f), Quaternion.identity, Vector3.one * 0.84f, islandGroup);
        PlaceMenuPrefab(TorchPrefabPath, "MenuStoneTorch", new Vector3(-0.35f, 1.0f, 1.50f), Quaternion.identity, Vector3.one * 0.84f, islandGroup);

        // Doğal Zagros kaya üstü peyzajı (yassı çimenli kaya yüzeyinde anlamlı ve organik dizilim)
        PlaceMenuPrefab(BushPrefabPath, "IslandBush_L", new Vector3(-4.15f, 0.98f, 0.25f), Quaternion.Euler(0f, 25f, 0f), Vector3.one * 24f, islandGroup);
        PlaceMenuPrefab(BushPrefabPath, "IslandBush_R", new Vector3(-0.05f, 0.98f, 0.45f), Quaternion.Euler(0f, -40f, 0f), Vector3.one * 21f, islandGroup);
        PlaceMenuPrefab(CliffRockPrefabPath, "IslandRock_FL", new Vector3(-3.75f, 0.95f, -1.25f), Quaternion.Euler(0f, 18f, 0f), Vector3.one * 10f, islandGroup);
        PlaceMenuPrefab(CliffRockPrefabPath, "IslandRock_BR", new Vector3(-0.35f, 0.95f, -1.15f), Quaternion.Euler(0f, -55f, 0f), Vector3.one * 8.5f, islandGroup);
        PlaceMenuPrefab(GrassPrefabPath, "IslandGrass_1", new Vector3(-3.25f, 1.0f, -0.75f), Quaternion.Euler(0f, 10f, 0f), Vector3.one * 38f, islandGroup);
        PlaceMenuPrefab(GrassPrefabPath, "IslandGrass_2", new Vector3(-0.85f, 1.0f, -0.70f), Quaternion.Euler(0f, 65f, 0f), Vector3.one * 36f, islandGroup);
        PlaceMenuPrefab(GrassPrefabPath, "IslandGrass_3", new Vector3(-3.15f, 1.0f, 0.95f), Quaternion.Euler(0f, 120f, 0f), Vector3.one * 40f, islandGroup);
        PlaceMenuPrefab(GrassPrefabPath, "IslandGrass_4", new Vector3(-1.05f, 1.0f, 1.15f), Quaternion.Euler(0f, -35f, 0f), Vector3.one * 34f, islandGroup);
        PlaceMenuPrefab(FlowerPrefabPath, "IslandFlower_1", new Vector3(-3.00f, 1.0f, -1.05f), Quaternion.Euler(0f, 20f, 0f), Vector3.one * 44f, islandGroup);
        PlaceMenuPrefab(FlowerPrefabPath, "IslandFlower_2", new Vector3(-1.00f, 1.0f, -0.95f), Quaternion.Euler(0f, -50f, 0f), Vector3.one * 42f, islandGroup);
        PlaceMenuPrefab(FlowerPrefabPath, "IslandFlower_3", new Vector3(-0.65f, 1.0f, 0.95f), Quaternion.Euler(0f, 40f, 0f), Vector3.one * 40f, islandGroup);

        // Denizden yükselen doğal Zagros deniz kayalıkları (renkli sabit platformlar kaldırıldı!)
        PlaceMenuPrefab(SeaStackPrefabPath, "MenuSeaStack_L", new Vector3(-16.5f, -1.8f, 26f), Quaternion.Euler(0f, 30f, 0f), new Vector3(52f, 44f, 52f), stage);
        PlaceMenuPrefab(SeaStackPrefabPath, "MenuSeaStack_MidR", new Vector3(7.5f, -2.0f, 26f), Quaternion.Euler(0f, -65f, 0f), new Vector3(46f, 34f, 46f), stage);
        PlaceMenuPrefab(SeaStackPrefabPath, "MenuSeaStack_FarL", new Vector3(-26f, -1.4f, 46f), Quaternion.Euler(0f, 110f, 0f), new Vector3(64f, 54f, 64f), stage);
        PlaceMenuPrefab(CliffRockPrefabPath, "MenuSeaRock_FarMid", new Vector3(-6.2f, -2.35f, 32f), Quaternion.Euler(0f, 45f, 0f), new Vector3(34f, 26f, 34f), stage);

        // 2. BazdeHero 3D Karakteri (ada üstünde y = 1.0, kameraya sıcak açıyla dönük)
        var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroFbxPath);
        if (heroPrefab != null)
        {
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab, stage);
            hero.name = "BazdeHero_Showcase";
            hero.transform.position = new Vector3(-1.82f, 1.0f, -0.2f);
            hero.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
            hero.transform.localScale = Vector3.one * 1.08f;

            // Menüye özel AnimatorController (Assets/Animations/Menu klipleri + Anim_Idle fallback)
            RuntimeAnimatorController menuController = MainMenuAnimatorBuilder.BuildOrUpdateMenuAnimator();
            var anim = hero.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                if (menuController != null)
                {
                    anim.runtimeAnimatorController = menuController;
                }
                else
                {
                    string[] guids = AssetDatabase.FindAssets("t:RuntimeAnimatorController");
                    foreach (string g in guids)
                    {
                        string p = AssetDatabase.GUIDToAssetPath(g);
                        if (p.IndexOf("Player", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            p.IndexOf("Bazde", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(p);
                            break;
                        }
                    }
                }
                anim.applyRootMotion = false;
            }

            hero.AddComponent<MenuHeroShowcaseAnimator>();
        }

        // 2b. Sisli Zagros Dağlarının Hemen Arkasından Doğan Parlak Dönen 21 Işınlı Güneş!
        BuildSkySun21Rays(stage, new Vector3(-24f, 68f, 315f), camera.transform.position);

        // 3. Levellerdeki Gerçek Flat-Shaded Stilize Su (StylizedWaterVariants.shader + Kıyı Köpüğü + DepthFX!)
        var wavySeaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WavySeaPrefabPath);
        Material stylizedWaterMat = CreateOrUpdateStylizedMenuWaterMaterial();
        if (wavySeaPrefab != null)
        {
            var wavySea = (GameObject)PrefabUtility.InstantiatePrefab(wavySeaPrefab, stage);
            wavySea.name = "MenuStylizedSea";
            wavySea.transform.position = new Vector3(0f, -2.65f, 20f);
            if (stylizedWaterMat != null)
            {
                foreach (var rend in wavySea.GetComponentsInChildren<Renderer>(true))
                    rend.sharedMaterial = stylizedWaterMat;
            }
        }
        else
        {
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "MenuStylizedSea";
            sea.transform.SetParent(stage, false);
            sea.transform.position = new Vector3(0f, -2.65f, 20f);
            sea.transform.localScale = new Vector3(45f, 1f, 45f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            if (stylizedWaterMat != null)
                sea.GetComponent<Renderer>().sharedMaterial = stylizedWaterMat;
        }

        // 4. Zagros Dağları Prefab'ı (y = +0.85f yükseltildi; ana menüde dağdaki bayrak gizlenir, parlak güneş kalır)
        var zagrosPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZagrosPrefabPath);
        if (zagrosPrefab != null)
        {
            var zagros = (GameObject)PrefabUtility.InstantiatePrefab(zagrosPrefab, stage);
            zagros.name = "ZagrosMountains_Backdrop";
            zagros.transform.position = new Vector3(0f, 0.85f, 38f);
            zagros.transform.rotation = Quaternion.Euler(0f, -14f, 0f);

            foreach (Transform child in zagros.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.IndexOf("MountainFlag", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    child.name.IndexOf("Draped", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        // 4b. Gökyüzünde Süzülen Low-Poly Bulutlar & GERÇEKTEN UÇAN Zagros Kartalı + Kuşlar!
        var cloudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CloudPrefabPath);
        if (cloudPrefab != null)
        {
            Vector3[] cloudPositions =
            {
                new Vector3(-24f, 18.5f, 56f),
                new Vector3(14f, 20.5f, 64f),
                new Vector3(-38f, 14.5f, 60f)
            };
            float[] cloudScales = { 1.65f, 1.85f, 1.45f };
            float[] cloudSpeeds = { 0.38f, 0.28f, 0.45f };
            for (int i = 0; i < cloudPositions.Length; i++)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab, stage);
                c.name = "MenuCloud_" + i;
                c.transform.position = cloudPositions[i];
                c.transform.localScale = Vector3.one * cloudScales[i];
                var drift = c.AddComponent<MenuCloudDrift>();
                drift.speed = cloudSpeeds[i];
                drift.wrapLimitX = 48f;
            }
        }

        var eaglePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EaglePrefabPath);
        if (eaglePrefab != null)
        {
            var eagle = (GameObject)PrefabUtility.InstantiatePrefab(eaglePrefab, stage);
            eagle.name = "MenuZagrosEagle";
            eagle.transform.position = new Vector3(-22f, 17f, 64f);
            eagle.transform.localScale = Vector3.one * 1.85f;
            var flight = eagle.AddComponent<MenuBirdFlight>();
            flight.orbitCenter = new Vector3(-12f, 17.5f, 66f);
            flight.radiusX = 38f;
            flight.radiusZ = 22f;
            flight.angularSpeed = 0.18f;
            flight.bobAmplitude = 1.4f;
            flight.bobSpeed = 0.75f;
            flight.bankAngle = 15f;
        }

        var birdPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BirdPrefabPath);
        if (birdPrefab != null)
        {
            for (int b = 0; b < 3; b++)
            {
                var bird = (GameObject)PrefabUtility.InstantiatePrefab(birdPrefab, stage);
                bird.name = "MenuSkyBird_" + b;
                bird.transform.position = new Vector3(-18f + b * 14f, 13.5f + b * 2.2f, 52f + b * 8f);
                bird.transform.localScale = Vector3.one * (1.25f + b * 0.15f);
                var flight = bird.AddComponent<MenuBirdFlight>();
                flight.orbitCenter = new Vector3(-10f + b * 5f, 14.0f + b * 2.1f, 56f + b * 7f);
                flight.radiusX = 32f + b * 9f;
                flight.radiusZ = 18f + b * 5f;
                flight.angularSpeed = b % 2 == 0 ? 0.22f : -0.19f;
                flight.phase = b * 2.1f;
                flight.bobAmplitude = 1.0f;
                flight.bobSpeed = 0.9f;
                flight.bankAngle = 18f;
            }
        }

        // 5. Ana Menü UI
        var menuGO = new GameObject("MainMenuUI");
        menuGO.AddComponent<MainMenuUI>();

        Directory.CreateDirectory(Path.GetDirectoryName(MainMenuScenePath) ?? "Assets/Scenes");
        bool saved = EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
        if (!saved)
        {
            Debug.LogError("[MainMenuBuilder] Ana menü sahnesi kaydedilemedi: " + MainMenuScenePath);
            RestorePreviousSetup(previousSetup);
            return;
        }

        ApplyBuildSettingsOrder();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[MainMenuBuilder] Canlı 3D Zagros Ana Menü sahnesi oluşturuldu -> " + MainMenuScenePath);
    }

    private static Material CreateOrUpdateStylizedMenuWaterMaterial()
    {
        const string shaderPath = "Assets/_Overnight/Water/StylizedWaterVariants.shader";
        const string matPath = "Assets/Environment/Generated/Materials/Mat_MenuStylizedWater.mat";

        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        if (shader == null) return null;

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = shader;
        }

        // Levellerdeki Var01 Calm + Kıyı Köpüğü flat-shaded low-poly stilize turkuaz su
        mat.SetColor("_DeepColor", new Color(0.02f, 0.24f, 0.50f, 1f));
        mat.SetColor("_ShallowColor", new Color(0.08f, 0.64f, 0.72f, 1f));
        mat.SetColor("_FoamColor", new Color(0.96f, 0.99f, 1f, 1f));
        mat.SetColor("_FresnelColor", new Color(0.32f, 0.74f, 0.94f, 1f));
        mat.SetColor("_SpecColorSea", new Color(1f, 0.97f, 0.88f, 1f));

        mat.SetFloat("_WaveAmplitude", 0.65f);
        mat.SetFloat("_WaveSpeed", 1.05f);
        mat.SetFloat("_WaveScale", 0.22f);
        mat.SetFloat("_NormalStrength", 1.85f);
        mat.SetFloat("_FoamThreshold", 0.84f);
        mat.SetFloat("_FoamIntensity", 1.15f);
        mat.SetFloat("_CausticStrength", 0.16f);
        mat.SetFloat("_SparkleStrength", 1.35f);
        mat.SetFloat("_WaveChop", 0.08f);
        mat.SetFloat("_SpecPower", 88f);
        mat.SetFloat("_SpecIntensity", 1.15f);
        mat.SetFloat("_FresnelPower", 3.0f);
        mat.SetFloat("_SubsurfaceStrength", 0.22f);

        mat.SetFloat("_DepthFoamDistance", 9.0f);
        mat.SetFloat("_ShoreFoamPower", 1.75f);
        mat.SetFloat("_DepthShallowStart", 1.2f);
        mat.SetFloat("_DepthDeepEnd", 22.0f);

        mat.SetFloat("_FacetBands", 3f);
        mat.SetFloat("_FoamSharpness", 0.88f);
        mat.EnableKeyword("_WATER_DEPTH_FX");
        mat.SetFloat("_ZWriteMode", 0f);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void PlaceMenuPrefab(string path, string name, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = scale;
    }

    private static void BuildHeroFlagpole(Transform parent, Vector3 basePos)
    {
        var flagRoot = new GameObject("MenuKurdistanFlag");
        flagRoot.transform.SetParent(parent, false);
        flagRoot.transform.position = basePos;

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Material goldMat = AssetDatabase.LoadAssetAtPath<Material>(SunGlowMaterialPath);

        // Metalik direk (yükseklik 4.2m — altın küre + bayrak üstten kesilmeden kadraja oturur)
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "FlagPole";
        pole.transform.SetParent(flagRoot.transform, false);
        pole.transform.localPosition = new Vector3(0f, 2.1f, 0f);
        pole.transform.localScale = new Vector3(0.10f, 2.1f, 0.10f);
        Object.DestroyImmediate(pole.GetComponent<Collider>());
        if (urpLit != null)
        {
            var poleMat = new Material(urpLit);
            poleMat.SetColor("_BaseColor", new Color(0.86f, 0.88f, 0.92f, 1f));
            poleMat.SetFloat("_Metallic", 0.65f);
            poleMat.SetFloat("_Smoothness", 0.75f);
            pole.GetComponent<Renderer>().sharedMaterial = poleMat;
        }

        // Altın tepe küresi
        var finial = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        finial.name = "FlagFinial";
        finial.transform.SetParent(flagRoot.transform, false);
        finial.transform.localPosition = new Vector3(0f, 4.26f, 0f);
        finial.transform.localScale = Vector3.one * 0.24f;
        Object.DestroyImmediate(finial.GetComponent<Collider>());
        if (goldMat != null)
            finial.GetComponent<Renderer>().sharedMaterial = goldMat;

        // Dalgalanan 16x10 çift yüzlü bayrak kumaşı (sağ menüye çarpmadan temiz açıyla dalgalanır)
        const float flagW = 2.40f;
        const float flagH = 1.50f;
        var clothGO = new GameObject("FlagCloth", typeof(MeshFilter), typeof(MeshRenderer));
        clothGO.transform.SetParent(flagRoot.transform, false);
        clothGO.transform.localPosition = new Vector3(0.05f, 2.55f, 0f);
        clothGO.transform.localRotation = Quaternion.Euler(0f, 148f, 0f);

        Mesh flagMesh = SaveOrLoadFlagMesh(flagW, flagH, 16, 10);
        clothGO.GetComponent<MeshFilter>().sharedMesh = flagMesh;

        Material flagMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Environment/Generated/Materials/Mat_KurdistanFlag.mat");
        if (flagMat != null)
            clothGO.GetComponent<MeshRenderer>().sharedMaterial = flagMat;

        var wave = clothGO.AddComponent<MenuFlagWave>();
        wave.flagWidth = flagW;
        wave.waveSpeed = 3.4f;
        wave.waveAmplitude = 0.22f;
        wave.waveFrequency = 2.0f;
    }

    private static Mesh SaveOrLoadFlagMesh(float width, float height, int segX, int segY)
    {
        const string meshDir = "Assets/Environment/Generated/Meshes";
        const string meshPath = meshDir + "/MenuFlagClothMesh.asset";
        Directory.CreateDirectory(meshDir);
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(meshPath);

        Mesh mesh = CreateDoubleSidedFlagMesh(width, height, segX, segY);
        AssetDatabase.CreateAsset(mesh, meshPath);
        return mesh;
    }

    private static Mesh CreateDoubleSidedFlagMesh(float width, float height, int segX, int segY)
    {
        int vertsPerSide = (segX + 1) * (segY + 1);
        var vertices = new Vector3[vertsPerSide * 2];
        var uvs = new Vector2[vertsPerSide * 2];
        var triangles = new int[segX * segY * 6 * 2];

        for (int y = 0; y <= segY; y++)
        {
            float v = (float)y / segY;
            for (int x = 0; x <= segX; x++)
            {
                float u = (float)x / segX;
                int idx = y * (segX + 1) + x;
                var pos = new Vector3(u * width, v * height, 0f);
                vertices[idx] = pos;
                uvs[idx] = new Vector2(u, v);

                // Arka yüz (aynı X, Y — farklı normal)
                vertices[vertsPerSide + idx] = pos;
                uvs[vertsPerSide + idx] = new Vector2(1f - u, v);
            }
        }

        int t = 0;
        for (int y = 0; y < segY; y++)
        {
            for (int x = 0; x < segX; x++)
            {
                int i0 = y * (segX + 1) + x;
                int i1 = i0 + 1;
                int i2 = i0 + (segX + 1);
                int i3 = i2 + 1;

                // Ön yüz (kameraya -Z bakan)
                triangles[t++] = i0; triangles[t++] = i2; triangles[t++] = i1;
                triangles[t++] = i1; triangles[t++] = i2; triangles[t++] = i3;

                // Arka yüz
                int b0 = vertsPerSide + i0;
                int b1 = vertsPerSide + i1;
                int b2 = vertsPerSide + i2;
                int b3 = vertsPerSide + i3;
                triangles[t++] = b0; triangles[t++] = b1; triangles[t++] = b2;
                triangles[t++] = b1; triangles[t++] = b3; triangles[t++] = b2;
            }
        }

        var mesh = new Mesh { name = "MenuFlagClothMesh" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void BuildSkySun21Rays(Transform parent, Vector3 pos, Vector3 camPos)
    {
        var sunGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sunGO.name = "MenuSkySun21Rays";
        sunGO.transform.SetParent(parent, false);
        sunGO.transform.position = pos;
        sunGO.transform.localScale = Vector3.one * 86f;
        // Quad'ın ön yüzü -Z'ye baktığı için kameraya doğru çevir
        sunGO.transform.rotation = Quaternion.LookRotation(pos - camPos, Vector3.up);
        Object.DestroyImmediate(sunGO.GetComponent<Collider>());

        Material skySunMat = CreateOrUpdateNoFogSunMaterial();
        if (skySunMat != null)
            sunGO.GetComponent<Renderer>().sharedMaterial = skySunMat;

        var rot = sunGO.AddComponent<MenuSunRotator>();
        rot.degreesPerSecond = 4.5f;
        rot.pulseSpeed = 0.7f;
        rot.pulseAmount = 0.025f;
    }

    private static Material CreateOrUpdateNoFogSunMaterial()
    {
        const string matPath = "Assets/Environment/Generated/Materials/Mat_MenuSkySunNoFog.mat";
        Shader noFogShader = Shader.Find("Bazde/SkySunUnlitNoFog");
        Texture2D sunTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/SkySun21Rays.png");

        if (noFogShader == null)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(SkySunMaterialPath)
                ?? AssetDatabase.LoadAssetAtPath<Material>(SunGlowMaterialPath);
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(noFogShader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = noFogShader;
        }

        if (sunTex != null) mat.SetTexture("_BaseMap", sunTex);
        mat.SetColor("_BaseColor", new Color(1.22f, 1.10f, 0.86f, 1f));
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void RestorePreviousSetup(SceneSetup[] previousSetup)
    {
        if (previousSetup != null && previousSetup.Length > 0)
        {
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            return;
        }

        string firstLevelPath = "Assets/Scenes/" + LevelCatalog.FirstLevelSceneName + ".unity";
        if (File.Exists(firstLevelPath))
            EditorSceneManager.OpenScene(firstLevelPath, OpenSceneMode.Single);
    }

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
        AddIfExists("Assets/Scenes/Tutorial.unity");

        for (int i = 1; i <= LevelCatalog.LevelCount; i++)
            AddIfExists($"Assets/Scenes/Level{i}.unity");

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
        Debug.Log("[MainMenuBuilder] Build Settings sırası düzeltildi.");
    }
}
