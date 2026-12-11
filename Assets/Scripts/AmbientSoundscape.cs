using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Oyun alanini dolduran surekli ambiyans sesi (su sapirtisi + ruzgar).
/// Neden prosedurel: projede ortam dongusu sesi yoktu ve dis kaynakli CC0 dongu
/// indirmek bu ortamda mumkun olmadi (bkz. GOREV5_SES.md). Prosedurel uretim
/// lisanssiz, deterministik ve depo boyutunu buyutmuyor.
///
/// Ses seviyesi oyuncunun su yuzeyine yakinligina gore ayarlanir: su kenarindayken
/// dalga sapirtisi duyulur, yuksekte/platformlarda ruzgar baskin hale gelir.
/// </summary>
[DefaultExecutionOrder(60)]
public class AmbientSoundscape : MonoBehaviour
{
    [Header("Genel")]
    [Tooltip("Ambiyans toplam sesi (SFX kanalindan gecer).")]
    [Range(0f, 1f)] public float masterLevel = 0.55f;
    [Tooltip("Sahne basina tekrar baslatilmasin.")]
    public bool persistAcrossScenes = true;

    [Header("Karistirma")]
    [Tooltip("Su yuzeyine bu mesafede dalga sesi tam gucte.")]
    public float waterFullDistance = 4f;
    [Tooltip("Bu mesafede dalga sesi sifir.")]
    public float waterSilentDistance = 26f;
    [Tooltip("Ruzgar taban seviyesi (su sesinden bagimsiz).")]
    [Range(0f, 1f)] public float windBaseLevel = 0.35f;
    [Tooltip("Yukseklikle ruzgar artisi (metre).")]
    public float windHeightGain = 30f;

    AudioSource waterSource;
    AudioSource windSource;
    Renderer waterSurface;
    float waterY;
    bool hasWater;
    float waterTarget;
    float windTarget;

    static AmbientSoundscape instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureExists();
    }

    public static AmbientSoundscape EnsureExists()
    {
        if (instance != null) return instance;

        var go = new GameObject("AmbientSoundscape");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<AmbientSoundscape>();
        instance.Build();
        return instance;
    }

    void Build()
    {
        waterSource = gameObject.AddComponent<AudioSource>();
        ConfigureLoop(waterSource, ProceduralGameAudio.WaterAmbienceClip, 0f);

        windSource = gameObject.AddComponent<AudioSource>();
        ConfigureLoop(windSource, ProceduralGameAudio.WindAmbienceClip, 0f);

        SceneManager.sceneLoaded += OnSceneLoaded;
        ResolveWater(SceneManager.GetActiveScene());
    }

    static void ConfigureLoop(AudioSource src, AudioClip clip, float volume)
    {
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = volume;
        src.dopplerLevel = 0f;
        if (clip != null) src.Play();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResolveWater(scene);
    }

    /// <summary>Sahnedeki su yuzeyini bulur (yoksa yalnizca ruzgar calar).</summary>
    void ResolveWater(Scene scene)
    {
        waterSurface = null;
        hasWater = false;

        foreach (var root in scene.GetRootGameObjects())
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || r.sharedMaterial == null) continue;
                var sh = r.sharedMaterial.shader;
                if (sh == null) continue;
                if (sh.name != "Bazde/StylizedWaterVariants" &&
                    sh.name != "Bazde/StylizedWavySea") continue;

                waterSurface = r;
                waterY = r.bounds.center.y;
                hasWater = true;
                return;
            }
        }
    }

    /// <summary>Testler ve editor araci icin karistirma durumunu dondurur.</summary>
    public string Describe()
    {
        return string.Format(
            "water={0} clip={1} vol={2:F2} | wind clip={3} vol={4:F2} | gain={5:F2}",
            hasWater ? waterY.ToString("F1") : "-",
            waterSource != null && waterSource.clip != null ? waterSource.clip.name : "YOK",
            waterSource != null ? waterSource.volume : 0f,
            windSource != null && windSource.clip != null ? windSource.clip.name : "YOK",
            windSource != null ? windSource.volume : 0f,
            GameFeelSettings.EffectiveSfxGain);
    }

    void Update()
    {
        float gain = GameFeelSettings.EffectiveSfxGain;
        float dt = Mathf.Max(0.0001f, Time.deltaTime);

        ComputeTargets(ResolveListenerPosition(), out float waterGoal, out float windGoal);

        // Yumusak gecis: ani kesilme olmasin.
        float k = 1f - Mathf.Exp(-2.2f * dt);
        waterTarget = Mathf.Lerp(waterTarget, waterGoal, k);
        windTarget = Mathf.Lerp(windTarget, windGoal, k);

        if (waterSource != null) waterSource.volume = Mathf.Clamp01(waterTarget * masterLevel * gain);
        if (windSource != null) windSource.volume = Mathf.Clamp01(windTarget * masterLevel * 0.75f * gain);
    }

    /// <summary>
    /// Dinleyici konumuna gore hedef karisimi hesaplar (0..1).
    /// Su sesi: su yuzeyine yakinlik (dikey mesafe) ve yatay kaplama alani.
    /// Ruzgar: taban seviye + su uzerindeki yukseklik.
    /// Ayri metot: editor testinde deterministik dogrulanabilsin.
    /// </summary>
    public void ComputeTargets(Vector3 listener, out float water, out float wind)
    {
        water = 0f;
        if (hasWater && waterSurface != null)
        {
            float dy = Mathf.Abs(listener.y - waterY);
            water = Mathf.InverseLerp(waterSilentDistance, waterFullDistance, dy);

            float extent = Mathf.Max(waterSurface.bounds.extents.x, waterSurface.bounds.extents.z);
            float flat = new Vector2(listener.x - waterSurface.bounds.center.x,
                                     listener.z - waterSurface.bounds.center.z).magnitude;
            float edgeFade = Mathf.Clamp01(1f - Mathf.Max(0f, flat - extent) / 30f);
            water *= edgeFade;
        }

        wind = windBaseLevel;
        if (hasWater)
        {
            float heightAbove = Mathf.Max(0f, listener.y - waterY);
            wind = Mathf.Clamp01(windBaseLevel + heightAbove / Mathf.Max(1f, windHeightGain) * (1f - windBaseLevel));
        }
    }

    static Vector3 ResolveListenerPosition()
    {
        var cam = Camera.main;
        if (cam != null) return cam.transform.position;
        return Vector3.zero;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }
}
