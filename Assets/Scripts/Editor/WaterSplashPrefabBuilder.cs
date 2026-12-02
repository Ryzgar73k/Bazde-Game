using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tüm bölümlerde ortak kullanılan suya düşme efekt prefabını
/// (Assets/Resources/Prefabs/WaterSplashEffect.prefab) — ses (AudioSource) + su damlacıkları + yüzey halkası —
/// tek yerden düzenlenebilir kalıcı Prefab olarak oluşturur.
/// </summary>
[InitializeOnLoad]
public static class WaterSplashPrefabBuilder
{
    public const string PrefabPath = "Assets/Resources/Prefabs/WaterSplashEffect.prefab";
    private const string MatPath = "Assets/Resources/Prefabs/WaterSplashParticle.mat";

    static WaterSplashPrefabBuilder()
    {
        EditorApplication.delayCall += EnsurePrefabExists;
    }

    static void EnsurePrefabExists()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists(PrefabPath)) return;
        BuildWaterSplashPrefab();
    }

    [MenuItem("Tools/Parkur/Su Sicrama Prefabini Olustur")]
    public static void BuildWaterSplashPrefab()
    {
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Prefabs");

        Material particleMat = EnsureParticleMaterial();

        var root = new GameObject("WaterSplashEffect");

        // 1. Ses (AudioSource — fall-2.mp3 varsayılan olarak atanır, Prefab'dan kolayca değiştirilebilir)
        var audio = root.AddComponent<AudioSource>();
        audio.clip = Resources.Load<AudioClip>("Audio/fall-2");
        audio.playOnAwake = true;
        audio.loop = false;
        audio.spatialBlend = 0f;
        audio.volume = 0.95f;

        // 2. Su Damlacıkları (SplashDroplets)
        var dropletsGO = new GameObject("SplashDroplets");
        dropletsGO.transform.SetParent(root.transform, false);
        var psDrop = dropletsGO.AddComponent<ParticleSystem>();
        psDrop.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var dropMain = psDrop.main;
        dropMain.duration = 1.2f;
        dropMain.loop = false;
        dropMain.playOnAwake = true;
        dropMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.90f);
        dropMain.startSpeed = new ParticleSystem.MinMaxCurve(4.2f, 9.2f);
        dropMain.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        dropMain.gravityModifier = 1.65f;
        dropMain.maxParticles = 64;
        dropMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.86f, 0.96f, 1.0f, 0.95f),
            new Color(0.32f, 0.78f, 0.98f, 0.92f));

        var dropEm = psDrop.emission;
        dropEm.rateOverTime = 0f;
        dropEm.SetBursts(new[] { new ParticleSystem.Burst(0f, 42) });

        var dropShape = psDrop.shape;
        dropShape.shapeType = ParticleSystemShapeType.Cone;
        dropShape.angle = 36f;
        dropShape.radius = 0.45f;
        dropShape.rotation = new Vector3(-90f, 0f, 0f);

        var dropCol = psDrop.colorOverLifetime;
        dropCol.enabled = true;
        var dropFade = new Gradient();
        dropFade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.7f, 0.92f, 1f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.65f), new GradientAlphaKey(0f, 1f) });
        dropCol.color = new ParticleSystem.MinMaxGradient(dropFade);

        var dropRend = dropletsGO.GetComponent<ParticleSystemRenderer>();
        dropRend.sharedMaterial = particleMat;
        dropRend.shadowCastingMode = ShadowCastingMode.Off;
        dropRend.receiveShadows = false;

        // 3. Yüzey Köpük Halkası (SplashRing)
        var ringGO = new GameObject("SplashRing");
        ringGO.transform.SetParent(root.transform, false);
        ringGO.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        var psRing = ringGO.AddComponent<ParticleSystem>();
        psRing.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var ringMain = psRing.main;
        ringMain.duration = 0.9f;
        ringMain.loop = false;
        ringMain.playOnAwake = true;
        ringMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
        ringMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
        ringMain.startSize = new ParticleSystem.MinMaxCurve(0.30f, 0.65f);
        ringMain.gravityModifier = 0.1f;
        ringMain.maxParticles = 32;
        ringMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.95f, 0.99f, 1.0f, 0.85f),
            new Color(0.55f, 0.88f, 1.0f, 0.75f));

        var ringEm = psRing.emission;
        ringEm.rateOverTime = 0f;
        ringEm.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

        var ringShape = psRing.shape;
        ringShape.shapeType = ParticleSystemShapeType.Circle;
        ringShape.radius = 0.35f;
        ringShape.rotation = new Vector3(-90f, 0f, 0f);

        var ringCol = psRing.colorOverLifetime;
        ringCol.enabled = true;
        ringCol.color = new ParticleSystem.MinMaxGradient(dropFade);

        var ringRend = ringGO.GetComponent<ParticleSystemRenderer>();
        ringRend.sharedMaterial = particleMat;
        ringRend.shadowCastingMode = ShadowCastingMode.Off;
        ringRend.receiveShadows = false;

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"[WaterSplashPrefabBuilder] Ortak su sıçrama prefabı oluşturuldu: {PrefabPath}");
    }

    static Material EnsureParticleMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat != null) return mat;

        var shared = KurdistanEnvironmentAssets.EnsureSharedAssets();
        if (shared.FlameParticleMat != null)
        {
            mat = new Material(shared.FlameParticleMat);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            AssetDatabase.CreateAsset(mat, MatPath);
            return mat;
        }

        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Particles/Standard Unlit")
            ?? Shader.Find("Sprites/Default");
        mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, MatPath);
        return mat;
    }

    static void EnsureFolder(string parent, string name)
    {
        string full = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, name);
    }
}
