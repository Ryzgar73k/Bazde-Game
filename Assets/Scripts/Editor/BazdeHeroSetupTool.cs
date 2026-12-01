using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// BazdeHero mobil low-poly karakterinin Unity 6 (URP) import, materyal, 52 kemikli Humanoid Avatar,
/// Player.prefab, Level1-4 sahne doğrulaması ve 12 animasyonlu görsel/IK test aracı.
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
    public const string HandsClosedAnimPath = "Assets/Kevin Iglesias/Human Animations/Animations/Masked Poses/Human@HandsClosed01.fbx";
    public const string FallbackLandClipPath = "Assets/Animations/BM_JumpLand_Clean.anim";

    static readonly string[] LevelScenePaths =
    {
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity",
        "Assets/Scenes/Level4.unity",
    };

    const string ChecksOutDir = @"C:\Users\Abdii\.gemini\antigravity\brain\a83e088f-a451-431a-881a-2ffb09d282b8\scratch\unity_checks";

    static readonly (string humanName, string boneName)[] Full52BoneMap =
    {
        ("Hips", "Hips"),
        ("Spine", "Spine"),
        ("Chest", "Chest"),
        ("UpperChest", "UpperChest"),
        ("Neck", "Neck"),
        ("Head", "Head"),

        ("LeftShoulder", "LeftShoulder"),
        ("LeftUpperArm", "LeftUpperArm"),
        ("LeftLowerArm", "LeftLowerArm"),
        ("LeftHand", "LeftHand"),

        ("RightShoulder", "RightShoulder"),
        ("RightUpperArm", "RightUpperArm"),
        ("RightLowerArm", "RightLowerArm"),
        ("RightHand", "RightHand"),

        ("LeftUpperLeg", "LeftUpperLeg"),
        ("LeftLowerLeg", "LeftLowerLeg"),
        ("LeftFoot", "LeftFoot"),
        ("LeftToes", "LeftToes"),

        ("RightUpperLeg", "RightUpperLeg"),
        ("RightLowerLeg", "RightLowerLeg"),
        ("RightFoot", "RightFoot"),
        ("RightToes", "RightToes"),

        ("Left Thumb Proximal", "LeftHandThumb1"),
        ("Left Thumb Intermediate", "LeftHandThumb2"),
        ("Left Thumb Distal", "LeftHandThumb3"),
        ("Left Index Proximal", "LeftHandIndex1"),
        ("Left Index Intermediate", "LeftHandIndex2"),
        ("Left Index Distal", "LeftHandIndex3"),
        ("Left Middle Proximal", "LeftHandMiddle1"),
        ("Left Middle Intermediate", "LeftHandMiddle2"),
        ("Left Middle Distal", "LeftHandMiddle3"),
        ("Left Ring Proximal", "LeftHandRing1"),
        ("Left Ring Intermediate", "LeftHandRing2"),
        ("Left Ring Distal", "LeftHandRing3"),
        ("Left Little Proximal", "LeftHandPinky1"),
        ("Left Little Intermediate", "LeftHandPinky2"),
        ("Left Little Distal", "LeftHandPinky3"),

        ("Right Thumb Proximal", "RightHandThumb1"),
        ("Right Thumb Intermediate", "RightHandThumb2"),
        ("Right Thumb Distal", "RightHandThumb3"),
        ("Right Index Proximal", "RightHandIndex1"),
        ("Right Index Intermediate", "RightHandIndex2"),
        ("Right Index Distal", "RightHandIndex3"),
        ("Right Middle Proximal", "RightHandMiddle1"),
        ("Right Middle Intermediate", "RightHandMiddle2"),
        ("Right Middle Distal", "RightHandMiddle3"),
        ("Right Ring Proximal", "RightHandRing1"),
        ("Right Ring Intermediate", "RightHandRing2"),
        ("Right Ring Distal", "RightHandRing3"),
        ("Right Little Proximal", "RightHandPinky1"),
        ("Right Little Intermediate", "RightHandPinky2"),
        ("Right Little Distal", "RightHandPinky3"),
    };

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
        AnimationSetupTool.SetupAnimations();
        UpdatePlayerPrefab(avatar, mat);
        AuditAndSaveLevelScenes(avatar, mat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BazdeHeroSetup] Kurulum ve Level1-4 denetimi başarıyla tamamlandı.");
    }

    static void ConfigureTexture(string path, bool isNormal, bool sRGB)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;

        ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = !isNormal && sRGB;
        ti.mipmapEnabled = true;
        ti.maxTextureSize = 1024;
        ti.textureCompression = TextureImporterCompression.Compressed;

        ConfigureMobilePlatform(ti, "Android");
        ConfigureMobilePlatform(ti, "iPhone");
        ti.SaveAndReimport();
    }

    static void ConfigureMobilePlatform(TextureImporter ti, string platformName)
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
        importer.skinWeights = ModelImporterSkinWeights.Custom;
        importer.maxBonesPerVertex = 4;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;

        // Eski 21-kemikli skeleton önbelleğini temizle ki yeni 52 kemik (UpperChest + 30 parmak) taze okunsun
        importer.animationType = ModelImporterAnimationType.None;
        importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        importer.humanDescription = new HumanDescription();
        importer.SaveAndReimport();

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        // KRİTİK: FootIK.cs GetBoneTransform(LeftUpperLeg/RightUpperLeg/Spine/Chest) çağırıyor.
        importer.optimizeGameObjects = false;

        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "BazdeHero_Mat"), mat);
        importer.SaveAndReimport();

        // Gömülü materyal varsa eşle ve 52 Humanoid kemiğini tam olarak haritala
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
        {
            if (obj is Material embeddedMat && embeddedMat != mat)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), mat);
        }

        var hd = importer.humanDescription;
        var mapped = new List<HumanBone>(Full52BoneMap.Length);
        foreach (var (humanName, boneName) in Full52BoneMap)
        {
            mapped.Add(new HumanBone
            {
                humanName = humanName,
                boneName = boneName,
                limit = new HumanLimit { useDefaultValues = true },
            });
        }
        hd.human = mapped.ToArray();
        hd.armStretch = 0.05f;
        hd.legStretch = 0.05f;
        hd.upperArmTwist = 0.5f;
        hd.lowerArmTwist = 0.5f;
        hd.upperLegTwist = 0.5f;
        hd.lowerLegTwist = 0.5f;
        importer.humanDescription = hd;
        importer.SaveAndReimport();

        Avatar avatar = null;
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
        {
            if (obj is Avatar av) { avatar = av; break; }
        }

        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException($"BazdeHero Avatar geçersiz! avatar={avatar != null}, valid={avatar?.isValid}, human={avatar?.isHuman}");

        Debug.Log($"[BazdeHeroSetup] 52-Kemik Humanoid Avatar DOĞRULANDI: valid={avatar.isValid}, human={avatar.isHuman}, mappedBones={avatar.humanDescription.human.Length}");
        if (avatar.humanDescription.human.Length < 52)
            throw new InvalidOperationException($"Beklenen 52 kemik yerine {avatar.humanDescription.human.Length} kemik eşlendi!");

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
            modelInst.transform.localScale = new Vector3(0.69f, 0.69f, 0.69f);

            var anim = modelInst.GetComponent<Animator>() ?? modelInst.AddComponent<Animator>();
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
            if (!File.Exists(scenePath)) continue;

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int missingScripts = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var tr in rootGo.GetComponentsInChildren<Transform>(true))
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
            }

            var pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            Transform modelTr = pc != null ? pc.transform.Find("CharacterModel") : null;
            if (pc == null || modelTr == null)
            {
                Debug.LogError($"[BazdeHeroSetup] {scenePath}: Player/CharacterModel eksik!");
                continue;
            }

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
                $"footIK={modelTr.GetComponent<FootIK>() != null}, camRef={pc.cameraTransform != null}"
            );
        }
    }

    public static void RunUnityVisualAndIKCheck()
    {
        Directory.CreateDirectory(ChecksOutDir);

        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        var pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        if (pc == null) throw new InvalidOperationException("Level1 içinde PlayerController bulunamadı.");

        Transform modelTr = pc.transform.Find("CharacterModel");
        var anim = modelTr.GetComponent<Animator>();
        var smr = modelTr.GetComponentInChildren<SkinnedMeshRenderer>();

        // 1. Tüm 52 Humanoid kemik dönüşümünü doğrula (LastBone ve isteğe bağlı gözler/çene hariç)
        int missingBones = 0;
        foreach (var (humanName, _) in Full52BoneMap)
        {
            if (Enum.TryParse<HumanBodyBones>(humanName.Replace(" ", ""), true, out var hbb))
            {
                if (anim.GetBoneTransform(hbb) == null)
                {
                    missingBones++;
                    Debug.LogError($"[BazdeHeroCheck] Eksik Humanoid kemik: {humanName}");
                }
            }
        }

        // Parmak kemiklerinin ayrı isimle eşlendiğini ayrıca kontrol et
        HumanBodyBones[] fingerCheck =
        {
            HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingDistal, HumanBodyBones.LeftLittleDistal,
            HumanBodyBones.RightThumbProximal, HumanBodyBones.RightIndexDistal, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingDistal, HumanBodyBones.RightLittleDistal,
            HumanBodyBones.Chest, HumanBodyBones.UpperChest,
        };
        foreach (var fb in fingerCheck)
        {
            if (anim.GetBoneTransform(fb) == null)
            {
                missingBones++;
                Debug.LogError($"[BazdeHeroCheck] Eksik kritik kemik: {fb}");
            }
        }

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

        float floorDelta = trueMinY - pc.transform.position.y;
        Debug.Log(
            $"[BazdeHeroCheck] Mesh={smr.sharedMesh.name}, verts={smr.sharedMesh.vertexCount}, " +
            $"tris={smr.sharedMesh.triangles.Length / 3}, FloorDelta={floorDelta:F4}, " +
            $"leftSole={anim.leftFeetBottomHeight:F4}, rightSole={anim.rightFeetBottomHeight:F4}, missingBones={missingBones}"
        );

        var camGo = new GameObject("VerifyCaptureCam");
        var capCam = camGo.AddComponent<Camera>();
        capCam.clearFlags = CameraClearFlags.Skybox;
        capCam.fieldOfView = 36f;
        capCam.nearClipPlane = 0.03f;
        capCam.farClipPlane = 200f;

        RuntimeAnimatorController origController = anim.runtimeAnimatorController;

        try
        {
            Vector3 pPos = pc.transform.position;
            Vector3 pFwd = pc.transform.forward;
            Vector3 pRight = pc.transform.right;
            Vector3 target = pPos + Vector3.up * 0.56f;

            void CaptureState(string label, string stateName, float speed, bool grounded, float normTime, Vector3 camOffset, Vector3 lookTarget, string outFile)
            {
                anim.Rebind();
                anim.SetBool("IsGrounded", grounded);
                anim.SetFloat("Speed", speed);
                anim.SetFloat("AnimSpeedMultiplier", 1f);
                anim.SetFloat("BounceSpeed", 1f);
                anim.Update(0.01f);
                anim.Play(stateName, 0, normTime);
                for (int s = 0; s < 10; s++) anim.Update(0.025f);

                VerifyAll52BonesFinite(anim, label);

                Transform lHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform rHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
                Vector3 lhLocal = modelTr.InverseTransformPoint(lHand.position);
                Vector3 rhLocal = modelTr.InverseTransformPoint(rHand.position);
                Debug.Log($"[AnimHandClearance] {label}: LHandLocal=({lhLocal.x:F3},{lhLocal.y:F3},{lhLocal.z:F3}), RHandLocal=({rhLocal.x:F3},{rhLocal.y:F3},{rhLocal.z:F3})");

                capCam.transform.position = camOffset;
                capCam.transform.LookAt(lookTarget);
                RenderCamToPng(capCam, Path.Combine(ChecksOutDir, outFile), 640, 640);
            }

            Vector3 frontThreeQuarter = target + pFwd * 2.05f + pRight * 0.72f + Vector3.up * 0.20f;
            Vector3 straightFront = target + pFwd * 2.05f + Vector3.up * 0.08f;
            Vector3 sideRight = target + pRight * 2.05f + Vector3.up * 0.08f;

            // Idle ön ve yan yakın çekim (el-kalça açıklığı kontrolü)
            CaptureState("IdleFront", "Locomotion", 0.0f, true, 0.25f, straightFront, target, "closeup_idle_front.png");
            CaptureState("IdleSide",  "Locomotion", 0.0f, true, 0.25f, sideRight,     target, "closeup_idle_side.png");

            // 11 ana Controller animasyon durumu
            CaptureState("01_Idle",     "Locomotion", 0.0f, true,  0.25f, frontThreeQuarter, target, "anim_01_Idle.png");
            CaptureState("02_Walk",     "Locomotion", 1.4f, true,  0.30f, frontThreeQuarter, target, "anim_02_Walk.png");
            CaptureState("03_Run",      "Locomotion", 2.8f, true,  0.32f, frontThreeQuarter, target, "anim_03_Run.png");
            CaptureState("04_Sprint",   "Locomotion", 4.5f, true,  0.35f, frontThreeQuarter, target, "anim_04_Sprint.png");
            CaptureState("05_JumpUp",   "JumpUp",     2.0f, false, 0.45f, frontThreeQuarter, target, "anim_05_JumpUp.png");
            CaptureState("06_RunJump",  "RunJump",    4.0f, false, 0.45f, frontThreeQuarter, target, "anim_06_RunJump.png");
            CaptureState("07_InAir",    "InAir",      2.0f, false, 0.40f, frontThreeQuarter, target, "anim_07_InAir.png");
            CaptureState("08_FallLoop", "FallLoop",   1.5f, false, 0.40f, frontThreeQuarter, target, "anim_08_FallLoop.png");

            // Land durumu varsa oynat, yoksa FallbackLandClip kullan
            var ctrl = origController as AnimatorController;
            bool hasLand = HasState(ctrl, "Land");
            if (hasLand)
            {
                CaptureState("09_Land", "Land", 0.5f, true, 0.35f, frontThreeQuarter, target, "anim_09_Land.png");
            }
            else
            {
                var landClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FallbackLandClipPath);
                SampleSingleClipInMemory(anim, landClip, 0.35f, "09_Land");
                capCam.transform.position = frontThreeQuarter;
                capCam.transform.LookAt(target);
                RenderCamToPng(capCam, Path.Combine(ChecksOutDir, "anim_09_Land.png"), 640, 640);
            }

            CaptureState("10_Bounce", "Bounce", 3.5f, false, 0.40f, frontThreeQuarter, target, "anim_10_Bounce.png");
            CaptureState("11_Mantle", "Mantle", 0.0f, false, 0.40f, target + pFwd * 2.1f - pRight * 0.9f + Vector3.up * 0.25f, target, "anim_11_Mantle.png");

            // Bounce & BounceTwist çoklu kare kontrolü (kalça takipli kamera + ayak/bacak hizalama metriği)
            float[] bounceTimes = { 0.10f, 0.25f, 0.40f, 0.55f, 0.70f, 0.85f };
            void CaptureBounceSequence(string stateName, string filePrefix)
            {
                for (int i = 0; i < bounceTimes.Length; i++)
                {
                    float nt = bounceTimes[i];
                    anim.Rebind();
                    anim.SetBool("IsGrounded", false);
                    anim.SetFloat("Speed", 3.5f);
                    anim.SetFloat("AnimSpeedMultiplier", 1f);
                    anim.SetFloat("BounceSpeed", 1f);
                    anim.Update(0.01f);
                    anim.Play(stateName, 0, nt);
                    anim.Update(0.001f);
                    VerifyAll52BonesFinite(anim, $"{stateName}_{i + 1}");

                    Transform hips = anim.GetBoneTransform(HumanBodyBones.Hips);
                    Transform lShin = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                    Transform lFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    Transform rShin = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                    Transform rFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);

                    float lRightDot = (lShin != null && lFoot != null) ? Vector3.Dot(lFoot.right, lShin.right) : 0f;
                    float rRightDot = (rShin != null && rFoot != null) ? Vector3.Dot(rFoot.right, rShin.right) : 0f;
                    Transform lToes = anim.GetBoneTransform(HumanBodyBones.LeftToes);
                    Transform rToes = anim.GetBoneTransform(HumanBodyBones.RightToes);
                    float lShinFootDot = (lShin != null && lFoot != null && lToes != null)
                        ? Vector3.Dot((lFoot.position - lShin.position).normalized, (lToes.position - lFoot.position).normalized)
                        : 0f;
                    float rShinFootDot = (rShin != null && rFoot != null && rToes != null)
                        ? Vector3.Dot((rFoot.position - rShin.position).normalized, (rToes.position - rFoot.position).normalized)
                        : 0f;

                    Debug.Log(
                        $"[BounceCheck] {stateName} t={nt:F2}: L_rightDot={lRightDot:F3}, R_rightDot={rRightDot:F3}, " +
                        $"L_shinFootDot={lShinFootDot:F3}, R_shinFootDot={rShinFootDot:F3}, HipsY={(hips != null ? hips.position.y : 0f):F3}"
                    );

                    Vector3 lookPt = hips != null ? hips.position : target;
                    capCam.transform.position = lookPt + pFwd * 1.45f + pRight * 1.15f + Vector3.up * 0.20f;
                    capCam.transform.LookAt(lookPt);
                    RenderCamToPng(capCam, Path.Combine(ChecksOutDir, $"{filePrefix}_{i + 1:00}.png"), 512, 512);
                }
            }
            CaptureBounceSequence("Bounce", "bounce1");
            CaptureBounceSequence("BounceTwist", "bounce2");

            // 12. Parmak kavrama testi (Human@HandsClosed01.fbx)
            AnimationClip gripClip = LoadFirstClipFromFbx(HandsClosedAnimPath);
            if (gripClip != null)
            {
                SampleSingleClipInMemory(anim, gripClip, 0.50f, "12_HandGrip");
                Transform lHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform lIdx3 = anim.GetBoneTransform(HumanBodyBones.LeftIndexDistal);
                float curlDist = Vector3.Distance(lHand.position, lIdx3.position);
                Debug.Log($"[BazdeHeroCheck] 12_HandGrip parmak bükülme mesafesi (LeftHand->Index3): {curlDist:F4}m");

                Vector3 handWorld = lHand.position;
                capCam.transform.position = handWorld + pFwd * 0.42f - pRight * 0.18f + Vector3.up * 0.06f;
                capCam.transform.LookAt(handWorld);
                RenderCamToPng(capCam, Path.Combine(ChecksOutDir, "anim_12_HandGrip.png"), 640, 640);
            }
            else
            {
                Debug.LogWarning("[BazdeHeroCheck] HandsClosed01 klibi bulunamadı, Idle el yakın çekimi alındı.");
                CaptureState("12_HandGrip", "Locomotion", 0.0f, true, 0.25f, frontThreeQuarter, target, "anim_12_HandGrip.png");
            }
        }
        finally
        {
            anim.runtimeAnimatorController = origController;
            UnityEngine.Object.DestroyImmediate(camGo);
            EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        }
    }

    static bool HasState(AnimatorController ctrl, string stateName)
    {
        if (ctrl == null || ctrl.layers.Length == 0) return false;
        foreach (var st in ctrl.layers[0].stateMachine.states)
        {
            if (st.state != null && st.state.name == stateName) return true;
        }
        return false;
    }

    static AnimationClip LoadFirstClipFromFbx(string assetPath)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                return clip;
        }
        return null;
    }

    static void SampleSingleClipInMemory(Animator anim, AnimationClip clip, float normTime, string label)
    {
        var tempCtrl = new AnimatorController();
        tempCtrl.AddLayer("Base");
        var st = tempCtrl.layers[0].stateMachine.AddState("TestPose");
        st.motion = clip;

        anim.runtimeAnimatorController = tempCtrl;
        anim.Rebind();
        anim.Update(0.01f);
        anim.Play("TestPose", 0, normTime);
        for (int s = 0; s < 5; s++) anim.Update(0.02f);

        VerifyAll52BonesFinite(anim, label);
        UnityEngine.Object.DestroyImmediate(tempCtrl);
    }

    static void VerifyAll52BonesFinite(Animator anim, string label)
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
