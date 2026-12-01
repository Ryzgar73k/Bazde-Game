using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// BazdeHero mobil low-poly karakterinin Unity 6 (URP) import, materyal, Humanoid Avatar,
/// Player.prefab, Level1-4 sahne doğrulaması ve görsel/IK kontrol aracı.
/// </summary>
public static class BazdeHeroSetupTool
{
    public const string FbxPath = "Assets/Characters/BazdeHero/BazdeHero_Mobile_Humanoid.fbx";
    public const string AlbedoMobilePath = "Assets/Characters/BazdeHero/Textures/BazdeHero_Albedo_Mobile.png";
    public const string AlbedoRawPath = "Assets/Characters/BazdeHero/Textures/BazdeHero_Albedo.png";
    public const string AoPath = "Assets/Characters/BazdeHero/Textures/BazdeHero_AO.png";
    public const string NormalPath = "Assets/Characters/BazdeHero/Textures/BazdeHero_Normal.png";
    public const string MaterialPath = "Assets/Characters/BazdeHero/Materials/BazdeHero_Mat.mat";
    public const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    public const string ControllerPath = "Assets/PlayerAnimatorController.controller";

    static readonly string[] LevelScenePaths =
    {
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity",
        "Assets/Scenes/Level4.unity",
    };

    const string ChecksOutDir = @"C:\Users\Abdii\.gemini\antigravity\brain\a83e088f-a451-431a-881a-2ffb09d282b8\scratch\unity_checks";

    [MenuItem("Tools/Parkur/BazdeHero Kur ve Doğrula")]
    public static void InstallVerifyAndCapture()
    {
        InstallAndVerifyAll();
        RunUnityVisualAndIKCheck();
    }

    public static void InstallAndVerifyAll()
    {
        Debug.Log("[BazdeHeroSetup] Kurulum başlatılıyor...");

        ConfigureTexture(AlbedoMobilePath, isNormal: false, sRGB: true);
        ConfigureTexture(AlbedoRawPath, isNormal: false, sRGB: true);
        ConfigureTexture(AoPath, isNormal: false, sRGB: false);
        ConfigureTexture(NormalPath, isNormal: true, sRGB: false);

        Material mat = CreateOrUpdateMaterial();
        Avatar avatar = ConfigureFbxAndGetAvatar(mat);
        UpdatePlayerPrefab(avatar, mat);
        AuditAndSaveLevelScenes(avatar, mat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BazdeHeroSetup] Kurulum ve Level1-4 denetimi başarıyla tamamlandı.");
    }

    static void ConfigureTexture(string path, bool isNormal, bool sRGB)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            Debug.LogWarning($"[BazdeHeroSetup] TextureImporter bulunamadı: {path}");
            return;
        }

        ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = !isNormal && sRGB;
        ti.mipmapEnabled = true;
        ti.maxTextureSize = 1024;
        ti.textureCompression = TextureImporterCompression.Compressed;

        ConfigureMobilePlatform(ti, "Android", isNormal);
        ConfigureMobilePlatform(ti, "iPhone", isNormal);

        ti.SaveAndReimport();
    }

    static void ConfigureMobilePlatform(TextureImporter ti, string platformName, bool isNormal)
    {
        var ps = ti.GetPlatformTextureSettings(platformName);
        ps.overridden = true;
        ps.maxTextureSize = 1024;
        ps.format = TextureImporterFormat.ASTC_6x6;
        ps.compressionQuality = 50;
        ti.SetPlatformTextureSettings(ps);
    }

    static Material CreateOrUpdateMaterial()
    {
        string matDir = Path.GetDirectoryName(MaterialPath);
        if (!string.IsNullOrEmpty(matDir) && !Directory.Exists(matDir))
            Directory.CreateDirectory(matDir);

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        else if (mat.shader != urpLit)
        {
            mat.shader = urpLit;
        }

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoMobilePath);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);

        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", albedo);
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", 0.85f);
        mat.SetFloat("_Smoothness", 0.28f);
        mat.SetFloat("_Metallic", 0.0f);
        mat.SetFloat("_EnvironmentReflections", 1.0f);
        mat.SetFloat("_SpecularHighlights", 1.0f);
        if (normal != null)
            mat.EnableKeyword("_NORMALMAP");

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        Debug.Log($"[BazdeHeroSetup] Materyal hazır: {MaterialPath} (Albedo={albedo != null}, Normal={normal != null})");
        return mat;
    }

    static Avatar ConfigureFbxAndGetAvatar(Material mat)
    {
        var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null)
            throw new FileNotFoundException($"BazdeHero FBX bulunamadı: {FbxPath}");

        importer.globalScale = 1.0f;
        importer.useFileScale = true;
        importer.isReadable = false;
        importer.meshCompression = ModelImporterMeshCompression.Medium;
        importer.maxBonesPerVertex = 4;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        // KRİTİK: FootIK.cs anim.GetBoneTransform(LeftUpperLeg/RightUpperLeg/Spine/Chest) çağırıyor.
        importer.optimizeGameObjects = false;

        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "BazdeHero_Mat"), mat);
        importer.SaveAndReimport();

        // FBX içindeki gömülü tüm materyal isimlerini de aynı URP materyaline eşle ve eksikse Chest kemiğini ekle
        bool needsReimport = false;
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
        {
            if (obj is Material embeddedMat && embeddedMat != mat)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), mat);
                needsReimport = true;
            }
        }

        var hd = importer.humanDescription;
        bool hasChest = false;
        foreach (var hb in hd.human)
        {
            if (hb.humanName == "Chest") { hasChest = true; break; }
        }
        if (!hasChest)
        {
            var list = new List<HumanBone>(hd.human);
            list.Add(new HumanBone
            {
                humanName = "Chest",
                boneName = "Chest",
                limit = new HumanLimit { useDefaultValues = true }
            });
            hd.human = list.ToArray();
            importer.humanDescription = hd;
            needsReimport = true;
        }

        if (needsReimport)
            importer.SaveAndReimport();

        Avatar avatar = null;
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
        {
            if (obj is Avatar av)
            {
                avatar = av;
                break;
            }
        }

        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException($"BazdeHero Avatar geçersiz! avatar={avatar != null}, valid={avatar?.isValid}, human={avatar?.isHuman}");

        var boneNames = avatar.humanDescription.human;
        Debug.Log($"[BazdeHeroSetup] Humanoid Avatar DOĞRULANDI: valid={avatar.isValid}, human={avatar.isHuman}, mappedBones={boneNames.Length}");
        foreach (var hb in boneNames)
            Debug.Log($"[BazdeHeroBone] {hb.humanName} -> {hb.boneName}");

        return avatar;
    }

    static void UpdatePlayerPrefab(Avatar avatar, Material mat)
    {
        var fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (fbxPrefab == null) throw new InvalidOperationException("BazdeHero FBX GameObject yüklenemedi.");
        if (controller == null) throw new InvalidOperationException("PlayerAnimatorController bulunamadı.");

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var cc = root.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.height = 1.08f;
                cc.radius = 0.16f;
                cc.skinWidth = 0.025f;
                cc.center = new Vector3(0f, 0.565f, 0f);
            }

            // Eski Remy CharacterModel ve varsa önceki modelleri temizle
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = root.transform.GetChild(i);
                if (ch.name == "CharacterModel" || ch.name.StartsWith("BazdeHero", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }

            var modelInst = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, root.transform);
            modelInst.name = "CharacterModel";
            modelInst.transform.localPosition = Vector3.zero;
            modelInst.transform.localRotation = Quaternion.identity;
            // 1.65m * 0.69 = 1.1385m (mevcut 1.08m kapsül ve ayak bileği 0.041m ile FootIK uyumlu)
            modelInst.transform.localScale = new Vector3(0.69f, 0.69f, 0.69f);

            var anim = modelInst.GetComponent<Animator>();
            if (anim == null) anim = modelInst.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.avatar = avatar;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            foreach (var smr in modelInst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterial = mat;
                smr.updateWhenOffscreen = false;
            }

            var footIk = modelInst.GetComponent<FootIK>() ?? modelInst.AddComponent<FootIK>();
            ApplyCalibratedFootIK(footIk);

            var pc = root.GetComponent<PlayerController>();
            if (pc != null)
            {
                pc.animator = anim;
                EditorUtility.SetDirty(pc);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Debug.Log("[BazdeHeroSetup] Player.prefab yeni BazdeHero modeliyle güncellendi.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void ApplyCalibratedFootIK(FootIK ik)
    {
        ik.groundMask = ~0;
        ik.footCastRadius = 0.032f;
        ik.raycastUpOffset = 0.25f;
        ik.raycastDownDistance = 0.60f;
        ik.maxFootRise = 0.20f;
        ik.minWalkableNormalY = 0.65f;
        ik.minSoleHeight = 0.035f;
        ik.maxSoleHeight = 0.068f;
        ik.footGroundOffset = 0f;
        ik.flatDeadzoneHeight = 0.015f;
        ik.flatDeadzoneNormalY = 0.97f;
        ik.footHeightLerpSpeed = 1.8f;
        ik.maxPelvisDrop = 0.18f;
        ik.pelvisLerpSpeed = 9f;
        ik.pelvisUpLerpSpeed = 13f;
        ik.ikWeightLerpSpeed = 14f;
        ik.maxSlopeAlignAngle = 26f;
        ik.maxSideRollAngle = 14f;
        ik.kneeHintWeight = 0.35f;
        ik.kneeForwardOffset = 0.22f;
        ik.kneeOutwardOffset = 0.012f;
        ik.runIkFadeStart = 0.6f;
        ik.runIkFadeEnd = 2.4f;
        ik.kneeHintFadeEnd = 1.2f;
        ik.cornerEdgeDropThreshold = 0.12f;
        ik.edgeBevelNormalThreshold = 0.84f;
        ik.checkShinWallClearance = true;
        ik.enableSlopeBodyLean = true;
        ik.uphillMaxPitch = 15f;
        ik.downhillMaxPitch = 9f;
        ik.maxSlopeSideRoll = 6f;
        ik.slopeLeanSpeed = 8f;
    }

    static void AuditAndSaveLevelScenes(Avatar avatar, Material mat)
    {
        foreach (string scenePath in LevelScenePaths)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[BazdeHeroSetup] Sahne bulunamadı: {scenePath}");
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int missingScripts = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var tr in rootGo.GetComponentsInChildren<Transform>(true))
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
            }

            var pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (pc == null)
            {
                Debug.LogError($"[BazdeHeroSetup] {scenePath}: PlayerController bulunamadı!");
                continue;
            }

            Transform modelTr = pc.transform.Find("CharacterModel");
            if (modelTr == null)
            {
                Debug.LogError($"[BazdeHeroSetup] {scenePath}: CharacterModel child'ı bulunamadı!");
                continue;
            }

            // Eski char.fbx override'ları kalmışsa sıfırla / BazdeHero ölçüsüne sabitle
            modelTr.localPosition = Vector3.zero;
            modelTr.localRotation = Quaternion.identity;
            modelTr.localScale = new Vector3(0.69f, 0.69f, 0.69f);

            var anim = modelTr.GetComponent<Animator>();
            if (anim != null)
            {
                anim.avatar = avatar;
                anim.applyRootMotion = false;
                if (anim.runtimeAnimatorController == null)
                    anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
                pc.animator = anim;
            }

            foreach (var smr in modelTr.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.sharedMaterial = mat;

            if (pc.cameraTransform == null && Camera.main != null)
                pc.cameraTransform = Camera.main.transform;

            var cc = pc.GetComponent<CharacterController>();
            if (cc != null)
                cc.center = new Vector3(0f, 0.565f, 0f);

            EditorUtility.SetDirty(pc);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log(
                $"[BazdeHeroAudit] {Path.GetFileName(scenePath)}: missingScripts={missingScripts}, " +
                $"animHuman={anim != null && anim.isHuman}, ctrl={anim?.runtimeAnimatorController != null}, " +
                $"footIK={modelTr.GetComponent<FootIK>() != null}, camRef={pc.cameraTransform != null}, " +
                $"modelScale={modelTr.localScale}"
            );
        }
    }

    public static void RunUnityVisualAndIKCheck()
    {
        Directory.CreateDirectory(ChecksOutDir);

        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        var pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        if (pc == null) throw new InvalidOperationException("Level1 içinde PlayerController bulunamadı.");

        Transform modelTr = pc.transform.Find("CharacterModel");
        var anim = modelTr.GetComponent<Animator>();
        var smr = modelTr.GetComponentInChildren<SkinnedMeshRenderer>();

        // 1. FootIK kemik eşleşmelerini ve ayak yüksekliğini doğrula
        HumanBodyBones[] requiredBones =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.Spine,
            HumanBodyBones.Chest,
            HumanBodyBones.Neck,
            HumanBodyBones.Head,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.LeftToes,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightFoot,
            HumanBodyBones.RightToes,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand,
        };

        int missingBones = 0;
        foreach (var hb in requiredBones)
        {
            Transform bt = anim.GetBoneTransform(hb);
            if (bt == null)
            {
                missingBones++;
                Debug.LogError($"[BazdeHeroCheck] Eksik Humanoid kemik: {hb}");
            }
        }

        // AnimatorController parametre uyumu
        var ctrl = anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
        string[] expectedParams = { "Speed", "IsGrounded", "VerticalVelocity", "Jump", "Bounce", "Land", "Mantle", "JumpVariant", "BounceVariant" };
        var paramSet = new HashSet<string>();
        if (ctrl != null)
        {
            foreach (var p in ctrl.parameters) paramSet.Add(p.name);
        }
        foreach (string ep in expectedParams)
        {
            if (!paramSet.Contains(ep))
                Debug.LogWarning($"[BazdeHeroCheck] Animator parametresi eksik: {ep}");
        }

        // Gerçek skinned vertex sınırlarını ölç
        var bakedMesh = new Mesh();
        smr.BakeMesh(bakedMesh);
        float trueMinY = float.PositiveInfinity;
        float trueMaxY = float.NegativeInfinity;
        foreach (Vector3 lv in bakedMesh.vertices)
        {
            Vector3 wv = smr.transform.TransformPoint(lv);
            if (wv.y < trueMinY) trueMinY = wv.y;
            if (wv.y > trueMaxY) trueMaxY = wv.y;
        }
        UnityEngine.Object.DestroyImmediate(bakedMesh);

        Bounds wb = smr.bounds;
        float floorDelta = trueMinY - pc.transform.position.y;
        float footY = anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - pc.transform.position.y;
        float headY = anim.GetBoneTransform(HumanBodyBones.Head).position.y - pc.transform.position.y;
        Debug.Log(
            $"[BazdeHeroCheck] Mesh={smr.sharedMesh.name}, verts={smr.sharedMesh.vertexCount}, " +
            $"tris={smr.sharedMesh.triangles.Length / 3}, mat={smr.sharedMaterial?.name}, shader={smr.sharedMaterial?.shader?.name}"
        );
        Debug.Log(
            $"[BazdeHeroCheck] PlayerY={pc.transform.position.y:F4}, TrueMinY={trueMinY:F4}, TrueMaxY={trueMaxY:F4}, " +
            $"TrueHeight={(trueMaxY - trueMinY):F4}, FloorDelta={floorDelta:F4}, FootBoneRelY={footY:F4}, HeadBoneRelY={headY:F4}, " +
            $"leftSole={anim.leftFeetBottomHeight:F4}, rightSole={anim.rightFeetBottomHeight:F4}, missingBones={missingBones}"
        );

        // 2. Main Camera görüntüsü (ortam ışığını ısıtıp yakala)
        DynamicGI.UpdateEnvironment();
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            RenderCamToPng(mainCam, Path.Combine(ChecksOutDir, "01_level1_main_cam.png"), 1024, 768);
        }

        // 3. Yakın çekim yardımcı kamerası
        var camGo = new GameObject("VerifyCaptureCam");
        var capCam = camGo.AddComponent<Camera>();
        capCam.clearFlags = CameraClearFlags.Skybox;
        capCam.fieldOfView = 38f;
        capCam.nearClipPlane = 0.05f;
        capCam.farClipPlane = 200f;

        try
        {
            Vector3 pPos = pc.transform.position;
            Vector3 pFwd = pc.transform.forward;
            Vector3 pRight = pc.transform.right;
            Vector3 target = pPos + Vector3.up * ((trueMaxY - trueMinY) * 0.50f);

            // Ön 3/4 yakın çekim
            capCam.transform.position = target + pFwd * 2.15f + pRight * 0.75f + Vector3.up * 0.25f;
            capCam.transform.LookAt(target);
            RenderCamToPng(capCam, Path.Combine(ChecksOutDir, "02_closeup_front.png"), 768, 768);

            // Arka 3/4 yakın çekim
            capCam.transform.position = target - pFwd * 2.15f - pRight * 0.65f + Vector3.up * 0.30f;
            capCam.transform.LookAt(target);
            RenderCamToPng(capCam, Path.Combine(ChecksOutDir, "03_closeup_back.png"), 768, 768);

            // 4. Gerçek Run animasyonu örnekleme testi
            anim.Rebind();
            anim.SetBool("IsGrounded", true);
            anim.SetFloat("Speed", 4.5f);
            anim.Update(0.01f);
            anim.Play("Locomotion", 0, 0.35f);
            for (int step = 0; step < 8; step++) anim.Update(0.03f);
            VerifyBoneTransformsFinite(anim, "Run");

            capCam.transform.position = target + pFwd * 2.0f + pRight * 1.15f + Vector3.up * 0.25f;
            capCam.transform.LookAt(target);
            RenderCamToPng(capCam, Path.Combine(ChecksOutDir, "04_pose_run.png"), 768, 768);

            // 5. Gerçek Mantle animasyonu örnekleme testi
            anim.Rebind();
            anim.Update(0.01f);
            anim.Play("Mantle", 0, 0.35f);
            for (int step = 0; step < 8; step++) anim.Update(0.03f);
            VerifyBoneTransformsFinite(anim, "Mantle");

            capCam.transform.position = target + pFwd * 2.1f - pRight * 1.05f + Vector3.up * 0.35f;
            capCam.transform.LookAt(target + Vector3.up * 0.1f);
            RenderCamToPng(capCam, Path.Combine(ChecksOutDir, "05_pose_mantle.png"), 768, 768);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
            // Sahneyi poz değişikliği kaydetmeden temiz haline geri yükle
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        }
    }

    static void VerifyBoneTransformsFinite(Animator anim, string label)
    {
        foreach (HumanBodyBones hb in Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (hb == HumanBodyBones.LastBone) continue;
            Transform t = anim.GetBoneTransform(hb);
            if (t == null) continue;
            Vector3 p = t.position;
            Quaternion q = t.rotation;
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) ||
                float.IsNaN(q.x) || float.IsNaN(q.y) || float.IsNaN(q.z) || float.IsNaN(q.w))
            {
                throw new InvalidOperationException($"[BazdeHeroCheck] {label} pozunda NaN kemik dönüşümü: {hb}");
            }
        }
        Debug.Log($"[BazdeHeroCheck] {label} animasyon retargeting doğrulandı (NaN=0).");
    }

    static void RenderCamToPng(Camera cam, string outPath, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevActive = RenderTexture.active;
        RenderTexture prevTarget = cam.targetTexture;
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[BazdeHeroCapture] Kaydedildi: {outPath}");
        }
        finally
        {
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
