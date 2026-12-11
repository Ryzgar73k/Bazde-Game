using UnityEngine;

/// <summary>
/// Harici ses dosyası olmadığında çalışma zamanında hafif prosedürel AudioClip üreten
/// ve 2B AudioSource üzerinden pitch/volüm çeşitliliğiyle çalan yardımcı ses sistemi.
/// </summary>
public static class ProceduralGameAudio
{
    private const int SampleRate = 44100;
    private const float MaxPeak = 0.85f;

    private static AudioSource sharedSource;
    private static AudioClip fallWhooshClip;
    private static AudioClip waterSplashClip;
    private static AudioClip mistCloudPoofClip;
    private static AudioClip trapImpactClip;
    private static AudioClip knockbackHitClip;
    private static AudioClip respawnChimeClip;
    private static AudioClip footstepSoftClip;
    private static AudioClip jumpWhooshClip;
    private static AudioClip landThudClip;

    private static AudioClip cachedFallAudio;
    private static AudioClip cachedTrampolineJumpAudio;
    private static AudioClip cachedCheckpointAudio;
    private static AudioClip cachedCertainFallAudio;
    private static AudioClip cachedCoinAudio;
    private static AudioClip cachedStarterAudio;
    private static AudioClip cachedLevel12FinalAudio;
    private static AudioClip cachedBigJumpAudio;
    private static AudioClip cachedHighJumpAudio;
    private static AudioClip cachedTrapDeathAudio;
    private static AudioClip waterAmbienceClip;
    private static AudioClip windAmbienceClip;
    private static bool sceneHookRegistered;

    public static AudioClip DefaultFallAudio
    {
        get
        {
            if (cachedFallAudio == null)
            {
                cachedFallAudio = Resources.Load<AudioClip>("Audio/fall-2");
            }
            return cachedFallAudio != null ? cachedFallAudio : FallWhooshClip;
        }
    }

    public static AudioClip TrampolineJumpAudio => cachedTrampolineJumpAudio ??= Resources.Load<AudioClip>("Audio/jump");
    public static AudioClip CheckpointAudio => cachedCheckpointAudio ??= Resources.Load<AudioClip>("Audio/checkp");
    public static AudioClip CertainFallAudio => cachedCertainFallAudio ??= Resources.Load<AudioClip>("Audio/idare");
    public static AudioClip CoinAudio => cachedCoinAudio ??= Resources.Load<AudioClip>("Audio/coin");
    public static AudioClip StarterAudio => cachedStarterAudio ??= Resources.Load<AudioClip>("Audio/starter");
    public static AudioClip Level12FinalAudio => cachedLevel12FinalAudio ??= Resources.Load<AudioClip>("Audio/level12final");
    public static AudioClip NormalJumpAudio => cachedBigJumpAudio ??= Resources.Load<AudioClip>("Audio/big-jump");
    public static AudioClip HighJumpAudio => cachedHighJumpAudio ??= Resources.Load<AudioClip>("Audio/hii");
    public static AudioClip TrapDeathAudio => cachedTrapDeathAudio ??= Resources.Load<AudioClip>("Audio/cartoon-hammer");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void PreloadAudioClips()
    {
        EnsureSource();
        WarmClip(JumpWhooshClip);
        WarmClip(DefaultFallAudio);
        WarmClip(TrampolineJumpAudio);
        WarmClip(CheckpointAudio);
        WarmClip(CertainFallAudio);
        WarmClip(CoinAudio);
        WarmClip(StarterAudio);
        WarmClip(Level12FinalAudio);
        WarmClip(NormalJumpAudio);
        WarmClip(HighJumpAudio);
        WarmClip(TrapDeathAudio);

        if (!sceneHookRegistered)
        {
            sceneHookRegistered = true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        TryPlayStarterForScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        TryPlayStarterForScene(scene.name);
    }

    private static void TryPlayStarterForScene(string sceneName)
    {
        if (string.Equals(sceneName, "Level1", System.StringComparison.OrdinalIgnoreCase))
            Play(null, StarterAudio, 0.5f, 0f);
    }

    private static void WarmClip(AudioClip clip)
    {
        if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
    }

    public static AudioClip FallWhooshClip => Keep(ref fallWhooshClip, BuildFallWhooshClip);
    public static AudioClip WaterSplashClip => Keep(ref waterSplashClip, BuildWaterSplashClip);
    public static AudioClip MistCloudPoofClip => Keep(ref mistCloudPoofClip, BuildMistCloudPoofClip);
    public static AudioClip TrapImpactClip => Keep(ref trapImpactClip, BuildTrapImpactClip);
    public static AudioClip KnockbackHitClip => Keep(ref knockbackHitClip, BuildKnockbackHitClip);
    public static AudioClip RespawnChimeClip => Keep(ref respawnChimeClip, BuildRespawnChimeClip);
    public static AudioClip FootstepSoftClip => Keep(ref footstepSoftClip, BuildFootstepSoftClip);
    public static AudioClip JumpWhooshClip => Keep(ref jumpWhooshClip, BuildJumpWhooshClip);
    public static AudioClip LandThudClip => Keep(ref landThudClip, BuildLandThudClip);

    // --- Ambiyans donguleri (kesintisiz, bas/son eslesmeli) ---
    public static AudioClip WaterAmbienceClip => Keep(ref waterAmbienceClip, BuildWaterAmbienceClip);
    public static AudioClip WindAmbienceClip => Keep(ref windAmbienceClip, BuildWindAmbienceClip);

    public static void Play(AudioClip overrideClip, AudioClip fallbackClip, float volumeScale = 1f, float pitchJitter = 0.06f)
    {
        float gain = GameFeelSettings.EffectiveSfxGain;
        if (gain <= 0.0001f) return;

        AudioClip clip = overrideClip != null ? overrideClip : fallbackClip;
        if (clip == null) return;

        AudioSource source = EnsureSource();
        if (source == null) return;

        source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        source.PlayOneShot(clip, Mathf.Clamp01(volumeScale * gain));
    }

    private static AudioSource EnsureSource()
    {
        if (sharedSource != null) return sharedSource;

        var go = new GameObject("ProceduralGameAudioSource");
        Object.DontDestroyOnLoad(go);
        sharedSource = go.AddComponent<AudioSource>();
        sharedSource.playOnAwake = false;
        sharedSource.loop = false;
        sharedSource.spatialBlend = 0f;
        return sharedSource;
    }

    private static AudioClip BuildFallWhooshClip()
    {
        const float duration = 0.38f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(1041);

        float lp1 = 0f;
        float lp2 = 0f;
        float phase = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float env = Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t * 0.35f, 0.7f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

            float cutoff = Mathf.Lerp(0.14f, 0.03f, t);
            lp1 += (noise - lp1) * cutoff;
            lp2 += (lp1 - lp2) * (cutoff * 0.9f);

            float freq = Mathf.Lerp(320f, 115f, t);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float tone = Mathf.Sin(phase) * 0.22f;

            data[i] = (lp2 * 1.4f + tone) * env;
        }

        return CreateNormalizedClip("Proc_FallWhoosh", data);
    }

    private static AudioClip BuildWaterSplashClip()
    {
        const float duration = 0.48f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(2083);

        float lp = 0f;
        float prevLp = 0f;
        float plopPhase = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

            // Başlangıç sıçraması + kabarcık süzgeci
            float cutoff = Mathf.Lerp(0.45f, 0.12f, t);
            lp += (noise - lp) * cutoff;
            float hp = lp - prevLp * 0.72f;
            prevLp = lp;

            float splashEnv = Mathf.Exp(-t * 6.5f);
            float plopFreq = Mathf.Lerp(240f, 95f, Mathf.Clamp01(t * 4.5f));
            plopPhase += 2f * Mathf.PI * plopFreq / SampleRate;
            float plop = Mathf.Sin(plopPhase) * Mathf.Exp(-t * 14f) * 0.55f;

            float bubble = (Mathf.Sin(t * 78f) * 0.5f + 0.5f) * lp * Mathf.Exp(-t * 5f) * 0.45f;
            data[i] = (hp * splashEnv * 0.95f) + plop + bubble;
        }

        return CreateNormalizedClip("Proc_WaterSplash", data);
    }

    private static AudioClip BuildMistCloudPoofClip()
    {
        const float duration = 0.42f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(3097);

        float lp1 = 0f;
        float lp2 = 0f;
        float phase = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float cutoff = Mathf.Lerp(0.18f, 0.04f, t);
            lp1 += (noise - lp1) * cutoff;
            lp2 += (lp1 - lp2) * 0.12f;

            float freq = Mathf.Lerp(110f, 48f, Mathf.Clamp01(t * 2.5f));
            phase += 2f * Mathf.PI * freq / SampleRate;
            float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 11f) * 0.55f;
            float airyEnv = Mathf.Sin(Mathf.Min(1f, t * 2.2f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 4.8f);

            data[i] = lp2 * airyEnv * 1.45f + thump;
        }

        return CreateNormalizedClip("Proc_MistCloudPoof", data);
    }

    private static AudioClip BuildTrapImpactClip()
    {
        const float duration = 0.30f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(4129);

        float phaseSub = 0f;
        float phaseClang = 0f;
        float prevNoise = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float subFreq = Mathf.Lerp(130f, 42f, Mathf.Pow(t, 0.55f));
            phaseSub += 2f * Mathf.PI * subFreq / SampleRate;
            float sub = Mathf.Sin(phaseSub) * Mathf.Exp(-t * 12f);

            // Metalik diken çıtırısı
            phaseClang += 2f * Mathf.PI * 920f / SampleRate;
            float clang = (Mathf.Sin(phaseClang) + 0.5f * Mathf.Sin(phaseClang * 1.63f)) * Mathf.Exp(-t * 24f) * 0.35f;

            float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float crunch = (rawNoise - prevNoise * 0.5f) * Mathf.Exp(-t * 20f) * 0.55f;
            prevNoise = rawNoise;

            data[i] = sub * 0.85f + clang + crunch;
        }

        return CreateNormalizedClip("Proc_TrapImpact", data);
    }

    private static AudioClip BuildKnockbackHitClip()
    {
        const float duration = 0.18f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(5171);

        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float freq = Mathf.Lerp(190f, 68f, t);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float thwack = Mathf.Sin(phase) * Mathf.Exp(-t * 18f);
            float pop = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 30f) * 0.32f;
            data[i] = thwack * 0.9f + pop;
        }

        return CreateNormalizedClip("Proc_KnockbackHit", data);
    }

    private static AudioClip BuildRespawnChimeClip()
    {
        const float duration = 0.40f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];

        // Sıcak C5 -> E5 -> G5 yükselen akor ışıltısı
        float[] freqs = { 523.25f, 659.25f, 783.99f };
        float[] starts = { 0.00f, 0.06f, 0.12f };
        float[] phases = new float[3];

        for (int i = 0; i < len; i++)
        {
            float timeSec = (float)i / SampleRate;
            float sum = 0f;

            for (int n = 0; n < 3; n++)
            {
                if (timeSec < starts[n]) continue;
                float localT = timeSec - starts[n];
                float env = Mathf.Min(1f, localT / 0.012f) * Mathf.Exp(-localT * 8.5f);
                phases[n] += 2f * Mathf.PI * freqs[n] / SampleRate;
                sum += (Mathf.Sin(phases[n]) + 0.2f * Mathf.Sin(phases[n] * 2f)) * env * 0.42f;
            }

            data[i] = sum;
        }

        return CreateNormalizedClip("Proc_RespawnChime", data);
    }

    private static AudioClip BuildFootstepSoftClip()
    {
        const float duration = 0.07f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(6203);

        float lp = 0f;
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.14f;

            float freq = Mathf.Lerp(110f, 65f, t);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float thud = Mathf.Sin(phase) * Mathf.Exp(-t * 28f) * 0.55f;
            float brush = lp * Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-t * 14f) * 0.65f;
            data[i] = thud + brush;
        }

        return CreateNormalizedClip("Proc_FootstepSoft", data);
    }

    private static AudioClip BuildJumpWhooshClip()
    {
        const float duration = 0.16f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(7309);

        float lp1 = 0f;
        float lp2 = 0f;
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float cutoff = Mathf.Lerp(0.10f, 0.24f, t);
            lp1 += (noise - lp1) * cutoff;
            lp2 += (lp1 - lp2) * 0.22f;

            float freq = Mathf.Lerp(180f, 440f, Mathf.Pow(t, 0.72f));
            phase += 2f * Mathf.PI * freq / SampleRate;
            float env = Mathf.Sin(Mathf.Min(1f, t * 2.5f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 11f);
            float tone = Mathf.Sin(phase) * 0.42f * env;
            float air = lp2 * Mathf.Sin(t * Mathf.PI) * 0.70f;
            data[i] = tone + air;
        }

        return CreateNormalizedClip("Proc_JumpWhoosh", data);
    }

    private static AudioClip BuildLandThudClip()
    {
        const float duration = 0.14f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[len];
        System.Random rng = new System.Random(8419);

        float lp = 0f;
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.18f;

            float freq = Mathf.Lerp(135f, 52f, Mathf.Pow(t, 0.6f));
            phase += 2f * Mathf.PI * freq / SampleRate;
            float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 19f) * 0.78f;
            float dust = lp * Mathf.Exp(-t * 16f) * 0.45f;
            data[i] = thump + dust;
        }

        return CreateNormalizedClip("Proc_LandThud", data);
    }

    /// <summary>
    /// Su sapirtisi ambiyansi: iki katman alcalak frekansli gurultu (dalga) + yavas
    /// genlik dalgalanmasi. Bas ve son %8'de capraz gecis yaparak kesintisiz dongu saglar.
    /// </summary>
    private static AudioClip BuildWaterAmbienceClip()
    {
        const float duration = 8f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        int fade = Mathf.RoundToInt(len * 0.08f);
        float[] data = new float[len];
        System.Random rng = new System.Random(7301);

        float lp1 = 0f;
        float lp2 = 0f;
        float lp3 = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

            // Uc kademeli alcak geciren: yumusak su gurultusu
            lp1 += (noise - lp1) * 0.035f;
            lp2 += (lp1 - lp2) * 0.05f;
            lp3 += (lp2 - lp3) * 0.09f;

            // Iki farkli periyotta dalga kabarmasi (asallar -> dongu icinde tekrar etmez)
            float swell = 0.62f + 0.26f * Mathf.Sin(t * Mathf.PI * 2f * 3f + 0.7f)
                                + 0.12f * Mathf.Sin(t * Mathf.PI * 2f * 7f + 2.1f);

            // Hafif kabarcik hissi: cok yavas genlik modulasyonu
            float bubble = 1f + 0.10f * Mathf.Sin(t * Mathf.PI * 2f * 41f);

            data[i] = lp3 * 3.1f * swell * bubble;
        }

        data = CrossfadeLoop(data, fade);
        return CreateNormalizedClip("Proc_WaterAmbience", data);
    }

    /// <summary>
    /// Ruzgar ambiyansi: bant geciren gurultu + yavas esinti dalgalanmasi.
    /// Yukseklikle artan ruzgar hissi icin tiz bilesen hafifce eklenir.
    /// </summary>
    private static AudioClip BuildWindAmbienceClip()
    {
        const float duration = 9f;
        int len = Mathf.RoundToInt(SampleRate * duration);
        int fade = Mathf.RoundToInt(len * 0.08f);
        float[] data = new float[len];
        System.Random rng = new System.Random(8807);

        float lpLow = 0f;
        float lpHigh = 0f;
        float prevLow = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

            lpLow += (noise - lpLow) * 0.012f;       // cok alcak: ugultu
            lpHigh += (noise - lpHigh) * 0.22f;      // daha tiz: esinti hisi

            float hiss = lpHigh - prevLow;           // bant geciren benzeri
            prevLow = lpLow;

            // Yavas esinti dalgalanmasi (gust)
            float gust = 0.55f + 0.30f * Mathf.Sin(t * Mathf.PI * 2f * 2f + 1.3f)
                                + 0.15f * Mathf.Sin(t * Mathf.PI * 2f * 5f + 4.2f);

            data[i] = (lpLow * 2.4f + hiss * 0.55f) * gust;
        }

        data = CrossfadeLoop(data, fade);
        return CreateNormalizedClip("Proc_WindAmbience", data);
    }

    /// <summary>
    /// Dairesel capraz gecis (circular crossfade): dongu noktasini tamponun icine tasir.
    /// Bastaki <paramref name="fade"/> ornek, sondaki ayni uzunluktaki bolumle harmanlanir;
    /// yeni dongu noktasi tamponun ici (komsu ornekler) oldugu icin dikissiz duyulur.
    /// </summary>
    private static float[] CrossfadeLoop(float[] data, int fade)
    {
        if (fade <= 1 || fade * 2 >= data.Length) return data;

        int n = data.Length;
        int outLen = n - fade;
        var result = new float[outLen];

        for (int i = fade; i < outLen; i++) result[i] = data[i];
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            result[i] = Mathf.Lerp(data[n - fade + i], data[i], w);
        }
        return result;
    }

    /// <summary>
    /// Calisma zamaninda uretilen klipler icin guvenli onbellek.
    /// Neden <c>??=</c> degil: sahne yuklemesinde Resources.UnloadUnusedAssets uretilen
    /// AudioClip'i yok eder, fakat static alanda "yok edilmis" C# referansi kalir.
    /// <c>??=</c> yalnizca gercek null'a bakar ve yok edilmis klibi dondururdu;
    /// Unity'nin <c>!= null</c> operatoru yok edilmis nesneyi de null sayar.
    /// </summary>
    private static AudioClip Keep(ref AudioClip cache, System.Func<AudioClip> build)
    {
        if (cache != null) return cache;
        cache = build();
        if (cache != null) cache.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return cache;
    }

    /// <summary>
    /// Ornekleri tepe noktasina gore normalize edip 1 kanalli AudioClip uretir.
    /// </summary>
    private static AudioClip CreateNormalizedClip(string clipName, float[] samples)
    {
        float max = 0.0001f;
        for (int i = 0; i < samples.Length; i++)
        {
            float a = Mathf.Abs(samples[i]);
            if (a > max) max = a;
        }

        float scale = MaxPeak / max;
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = Mathf.Clamp(samples[i] * scale, -1f, 1f);
        }

        var clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
