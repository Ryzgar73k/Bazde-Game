using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Berfyn (Berfin.glb -> rigged FBX) karakterinin Unity 6 (URP) import, materyal,
/// 22 kemikli Humanoid Avatar ve Resources/Characters prefab kurulum aracı.
/// Unity açıldığında veya yeni dosyalar içe aktarıldığında eksik kurulum varsa otomatik çalışır.
/// </summary>
[InitializeOnLoad]
public static class BerfynSetupTool
{
    public const string FbxPath = "Assets/Characters/Berfyn/Berfyn_Mobile_Humanoid.fbx";
    public const string PaletteTexPath = "Assets/Characters/Berfyn/Textures/Berfyn_Palette.png";
    public const string MetalSmoothTexPath = "Assets/Characters/Berfyn/Textures/Berfyn_MetalSmooth.png";
    public const string MaterialPath = "Assets/Characters/Berfyn/Materials/Berfyn_Mat.mat";

    public const string ResourcesCharFolder = "Assets/Resources/Characters";
    public const string BerfynPrefabPath = ResourcesCharFolder + "/Berfyn_Model.prefab";
    public const string RyzgarPrefabPath = ResourcesCharFolder + "/Ryzgar_Model.prefab";

    public const string ControllerPath = "Assets/PlayerAnimatorController.controller";

    private static bool setupQueued;
    private static bool forceRefreshPending;
    internal static bool IsRunningSetup { get; private set; }

    static readonly (string humanName, string boneName)[] Full22BoneMap =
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
    };

    static BerfynSetupTool()
    {
        QueueEnsureSetup();
    }

    public static void QueueEnsureSetup(bool forceRefresh = false)
    {
        if (forceRefresh) forceRefreshPending = true;
        if (setupQueued) return;
        setupQueued = true;
        EditorApplication.delayCall += () =>
        {
            setupQueued = false;
            bool force = forceRefreshPending;
            forceRefreshPending = false;
            EnsureSetupIfNeeded(force);
        };
    }

    public static void EnsureSetupIfNeeded(bool forceRefresh = false)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        if (!File.Exists(FbxPath))
            return;

        bool needsSetup = forceRefresh;
        if (!File.Exists(MaterialPath) || !File.Exists(BerfynPrefabPath) || !File.Exists(RyzgarPrefabPath))
        {
            needsSetup = true;
        }
        else
        {
            Avatar av = FindAvatarInAsset(FbxPath);
            if (av == null || !av.isValid || !av.isHuman || av.humanDescription.human.Length < 22)
                needsSetup = true;
        }

        if (needsSetup)
        {
            try
            {
                InstallAndVerifyAll();
            }
            catch (Exception ex)
            {
                Debug.LogError("[BerfynSetupTool] Otomatik kurulum sırasında hata: " + ex);
            }
        }
    }

    [MenuItem("Tools/Parkur/Berfyn Kur ve Doğrula")]
    public static void InstallAndVerifyAll()
    {
        if (!File.Exists(FbxPath))
            throw new FileNotFoundException("Berfyn FBX bulunamadı: " + FbxPath);

        if (IsRunningSetup) return;
        IsRunningSetup = true;
        try
        {
            InstallAndVerifyAllInternal();
        }
        finally
        {
            IsRunningSetup = false;
        }
    }

    private static void InstallAndVerifyAllInternal()
    {

        Debug.Log("[BerfynSetupTool] Berfyn & Ryzgar karakter kurulumu başlatılıyor...");

        EnsureAssetFolder(ResourcesCharFolder);

        ConfigurePaletteTexture(PaletteTexPath, sRGB: true);
        ConfigurePaletteTexture(MetalSmoothTexPath, sRGB: false);

        Material berfynMat = CreateOrUpdateBerfynMaterial();
        Avatar berfynAvatar = ConfigureBerfynFbxAndGetAvatar(berfynMat);

        BuildModelPrefab(
            BerfynPrefabPath,
            FbxPath,
            berfynAvatar,
            berfynMat,
            "Berfyn_Model");

        // Ryzgar (BazdeHero) Resources prefab'ını da her zaman taze tut.
        Avatar ryzgarAvatar = FindAvatarInAsset(BazdeHeroSetupTool.FbxPath);
        Material ryzgarMat = AssetDatabase.LoadAssetAtPath<Material>(BazdeHeroSetupTool.MaterialPath);
        if (File.Exists(BazdeHeroSetupTool.FbxPath) && ryzgarAvatar != null && ryzgarAvatar.isValid && ryzgarAvatar.isHuman)
        {
            BuildModelPrefab(
                RyzgarPrefabPath,
                BazdeHeroSetupTool.FbxPath,
                ryzgarAvatar,
                ryzgarMat,
                "Ryzgar_Model");
        }
        else
        {
            Debug.LogWarning("[BerfynSetupTool] BazdeHero Avatar bulunamadı; Ryzgar_Model prefabı oluşturulamadı.");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        VerifyBerfynPrefabBones();

        Debug.Log("[BerfynSetupTool] Berfyn & Ryzgar kurulumu ve doğrulaması başarıyla tamamlandı.");
    }

    private static void ConfigurePaletteTexture(string path, bool sRGB)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;

        bool changed = false;
        if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; changed = true; }
        if (ti.sRGBTexture != sRGB) { ti.sRGBTexture = sRGB; changed = true; }
        if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
        if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; changed = true; }
        if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
        if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; changed = true; }

        if (changed)
            ti.SaveAndReimport();
    }

    private static Material CreateOrUpdateBerfynMaterial()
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

        Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexPath);
        Texture2D metalSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>(MetalSmoothTexPath);

        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", palette);
        mat.SetTexture("_MetallicGlossMap", metalSmooth);
        mat.SetFloat("_Metallic", 1.0f);
        mat.SetFloat("_Smoothness", 1.0f);
        mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic Alpha
        mat.SetFloat("_EnvironmentReflections", 1.0f);
        mat.SetFloat("_SpecularHighlights", 1.0f);
        // Etek ve geniş kol iç yüzlerinin zıplama/koşu sırasında şeffaf görünmemesi için çift yüzlü render:
        mat.SetFloat("_Cull", 0f);

        if (metalSmooth != null)
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static Avatar ConfigureBerfynFbxAndGetAvatar(Material mat)
    {
        var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException("Berfyn ModelImporter alınamadı: " + FbxPath);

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

        // 1. Adım: Taze iskelet + Humanoid Avatar oluştur (skeleton bind-pose dizisini Unity doldurur)
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        // KRİTİK: FootIK.cs ve PlayerRagdollController.cs çalışma anında GetBoneTransform çağırır.
        importer.optimizeGameObjects = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Berfin_Mat"), mat);
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Berfyn_Mat"), mat);
        importer.SaveAndReimport();

        // Gömülü materyal varsa remapping garantile
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
        {
            if (obj is Material embeddedMat && embeddedMat != mat)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), mat);
        }

        // 2. Adım: Tüm 22 Humanoid kemiğini eksiksiz haritala
        var hd = importer.humanDescription;
        var mapped = new List<HumanBone>(Full22BoneMap.Length);
        foreach (var (humanName, boneName) in Full22BoneMap)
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

        Avatar avatar = FindAvatarInAsset(FbxPath);
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException($"Berfyn Avatar geçersiz! avatar={avatar != null}, valid={avatar?.isValid}, human={avatar?.isHuman}");

        Debug.Log($"[BerfynSetupTool] 22-Kemik Humanoid Avatar DOĞRULANDI: valid={avatar.isValid}, human={avatar.isHuman}, mappedBones={avatar.humanDescription.human.Length}");
        return avatar;
    }

    private static void BuildModelPrefab(
        string prefabPath,
        string fbxPath,
        Avatar avatar,
        Material mat,
        string rootName)
    {
        var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbxAsset == null)
            throw new InvalidOperationException("FBX GameObject yüklenemedi: " + fbxPath);

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        try
        {
            instance.name = rootName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = new Vector3(0.69f, 0.69f, 0.69f);

            var anim = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
            anim.avatar = avatar;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            if (mat != null)
            {
                foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.sharedMaterial = mat;
                    smr.updateWhenOffscreen = false;
                }
            }

            var footIk = instance.GetComponent<FootIK>() ?? instance.AddComponent<FootIK>();
            ApplyCalibratedFootIK(footIk);

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Debug.Log("[BerfynSetupTool] Prefab güncellendi: " + prefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    private static void ApplyCalibratedFootIK(FootIK ik)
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

    private static void VerifyBerfynPrefabBones()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BerfynPrefabPath);
        if (prefab == null) return;

        GameObject temp = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var anim = temp.GetComponent<Animator>();
            int missing = 0;
            foreach (var (humanName, _) in Full22BoneMap)
            {
                if (Enum.TryParse<HumanBodyBones>(humanName.Replace(" ", ""), true, out var hb))
                {
                    if (anim == null || anim.GetBoneTransform(hb) == null)
                    {
                        missing++;
                        Debug.LogError("[BerfynSetupTool] Eksik kemik dönüşümü: " + humanName);
                    }
                }
            }
            var smr = temp.GetComponentInChildren<SkinnedMeshRenderer>();
            int tris = smr != null && smr.sharedMesh != null ? smr.sharedMesh.triangles.Length / 3 : 0;
            Debug.Log($"[BerfynSetupTool] Doğrulama tamam: human={anim != null && anim.isHuman}, tris={tris}, missingBones={missing}, leftSole={anim?.leftFeetBottomHeight:F4}, rightSole={anim?.rightFeetBottomHeight:F4}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temp);
        }
    }

    private static Avatar FindAvatarInAsset(string assetPath)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (obj is Avatar av) return av;
        }
        return null;
    }

    private static void EnsureAssetFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string leaf = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureAssetFolder(parent);
        if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(leaf))
            AssetDatabase.CreateFolder(parent, leaf);
    }
}

/// <summary>
/// Berfyn FBX veya palet dokuları projeye eklendiğinde kurulumu otomatik tetikler.
/// </summary>
public class BerfynAssetPostprocessor : AssetPostprocessor
{
    static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (BerfynSetupTool.IsRunningSetup || importedAssets == null) return;
        for (int i = 0; i < importedAssets.Length; i++)
        {
            string p = importedAssets[i].Replace('\\', '/');
            if (p == BerfynSetupTool.FbxPath || p == BerfynSetupTool.PaletteTexPath || p == BazdeHeroSetupTool.FbxPath)
            {
                BerfynSetupTool.QueueEnsureSetup(forceRefresh: true);
                return;
            }
        }
    }
}
