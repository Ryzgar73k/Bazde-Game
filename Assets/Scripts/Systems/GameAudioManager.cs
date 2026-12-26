using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum SoundId
{
    Footstep,
    JumpShort,
    JumpHigh,
    LandSoft,
    LandHard,
    TrampolineBounce,
    PressureButtonPress,
    PressureButtonRelease,
    BridgeExtend,
    BridgeRetract,
    CylinderBounce,
    SpikeExtend,
    BoostGate,
    SunCollect,
    Checkpoint,
    LevelStart,
    LevelVictory,
    FinaleVictory,
    FireworksPop,
    FallWhoosh,
    CertainFallWarn,
    WaterSplash,
    SpikeHit,
    HazardHit,
    RagdollImpact,
    RespawnChime,
    GameOver,
    UiClick,
    UiConfirm,
    UiBack,
    UiToggle,
    TutorialStep,
    TutorialComplete
}

public enum MusicTrack
{
    None,
    MainMenu,
    Tutorial,
    Gameplay,
    Finale
}

/// <summary>
/// Bazde-Game merkezi ses ve müzik yöneticisi.
/// - Ana Menü ve Bölüm müziklerini kesin olarak ayırır, sahne geçişinde bölüm SFX'lerini anında keser.
/// - 10 kanallı 2B SFX havuzuyla her efekt kendi pitch/volüm çeşitliliğiyle çalar.
/// - Resources/Audio/SFX altında tek dosya (sfx_jump_short) veya çoklu varyasyon (sfx_jump_short_01..06) destekler.
/// - Henüz eklenmemiş ses dosyaları sessizce atlanır (hata/uyarı üretmez).
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    private const int SfxPoolSize = 10;
    private const float MusicCrossfadeSeconds = 0.85f;
    private const float SunComboWindowSeconds = 8f;

    private struct SfxConfig
    {
        public string key;
        public float volume;
        public float pitchJitter;
        public float cooldown;

        public SfxConfig(string key, float volume, float pitchJitter, float cooldown)
        {
            this.key = key;
            this.volume = volume;
            this.pitchJitter = pitchJitter;
            this.cooldown = cooldown;
        }
    }

    private static readonly Dictionary<SoundId, SfxConfig> SfxConfigs = new Dictionary<SoundId, SfxConfig>
    {
        { SoundId.Footstep,              new SfxConfig("sfx_footstep",       0.42f, 0.12f, 0.14f) },
        { SoundId.JumpShort,             new SfxConfig("sfx_jump_short",     0.85f, 0.08f, 0.06f) },
        { SoundId.JumpHigh,              new SfxConfig("sfx_jump_high",      0.92f, 0.06f, 0.06f) },
        { SoundId.LandSoft,              new SfxConfig("sfx_land_soft",      0.55f, 0.10f, 0.10f) },
        { SoundId.LandHard,              new SfxConfig("sfx_land_hard",      0.82f, 0.08f, 0.12f) },
        { SoundId.TrampolineBounce,      new SfxConfig("sfx_trampoline",     0.95f, 0.07f, 0.08f) },
        { SoundId.PressureButtonPress,   new SfxConfig("sfx_button_press",   0.85f, 0.04f, 0.10f) },
        { SoundId.PressureButtonRelease, new SfxConfig("sfx_button_release", 0.65f, 0.04f, 0.10f) },
        { SoundId.BridgeExtend,          new SfxConfig("sfx_bridge_extend",  0.80f, 0.04f, 0.25f) },
        { SoundId.BridgeRetract,         new SfxConfig("sfx_bridge_retract", 0.72f, 0.04f, 0.25f) },
        { SoundId.CylinderBounce,        new SfxConfig("sfx_cylinder_bounce",0.92f, 0.09f, 0.15f) },
        { SoundId.SpikeExtend,           new SfxConfig("sfx_spike_extend",   0.65f, 0.07f, 0.18f) },
        { SoundId.BoostGate,             new SfxConfig("sfx_boost_gate",     0.88f, 0.06f, 0.15f) },
        { SoundId.SunCollect,            new SfxConfig("sfx_sun_collect",    0.92f, 0.03f, 0.05f) },
        { SoundId.Checkpoint,            new SfxConfig("sfx_checkpoint",     0.90f, 0.03f, 0.20f) },
        { SoundId.LevelStart,            new SfxConfig("sfx_level_start",    0.80f, 0.02f, 0.30f) },
        { SoundId.LevelVictory,          new SfxConfig("sfx_level_victory",  0.95f, 0.00f, 0.50f) },
        { SoundId.FinaleVictory,         new SfxConfig("sfx_finale_victory", 1.00f, 0.00f, 0.50f) },
        { SoundId.FireworksPop,          new SfxConfig("sfx_fireworks",      0.52f, 0.16f, 0.07f) },
        { SoundId.FallWhoosh,            new SfxConfig("sfx_fall_whoosh",    0.75f, 0.06f, 0.25f) },
        { SoundId.CertainFallWarn,       new SfxConfig("sfx_certain_fall",   0.92f, 0.03f, 0.50f) },
        { SoundId.WaterSplash,           new SfxConfig("sfx_water_splash",   0.95f, 0.08f, 0.20f) },
        { SoundId.SpikeHit,              new SfxConfig("sfx_spike_hit",      0.95f, 0.06f, 0.15f) },
        { SoundId.HazardHit,             new SfxConfig("sfx_hazard_hit",     0.95f, 0.06f, 0.15f) },
        { SoundId.RagdollImpact,         new SfxConfig("sfx_ragdoll_impact", 0.72f, 0.14f, 0.12f) },
        { SoundId.RespawnChime,          new SfxConfig("sfx_respawn",        0.80f, 0.03f, 0.25f) },
        { SoundId.GameOver,              new SfxConfig("sfx_gameover",       0.92f, 0.00f, 0.50f) },
        { SoundId.UiClick,               new SfxConfig("sfx_ui_click",       0.65f, 0.05f, 0.04f) },
        { SoundId.UiConfirm,             new SfxConfig("sfx_ui_confirm",     0.78f, 0.03f, 0.05f) },
        { SoundId.UiBack,                new SfxConfig("sfx_ui_back",        0.65f, 0.04f, 0.05f) },
        { SoundId.UiToggle,              new SfxConfig("sfx_ui_toggle",      0.68f, 0.05f, 0.04f) },
        { SoundId.TutorialStep,          new SfxConfig("sfx_tutorial_step",  0.80f, 0.03f, 0.15f) },
        { SoundId.TutorialComplete,      new SfxConfig("sfx_tutorial_complete", 0.92f, 0.00f, 0.30f) },
    };

    private static GameAudioManager instance;

    private readonly AudioSource[] sfxPool = new AudioSource[SfxPoolSize];
    private int sfxPoolCursor;
    private AudioSource uiSource;
    private AudioSource musicA;
    private AudioSource musicB;
    private bool usingMusicA = true;
    private MusicTrack currentTrack = MusicTrack.None;
    private Coroutine crossfadeRoutine;

    private readonly Dictionary<SoundId, AudioClip[]> clipCache = new Dictionary<SoundId, AudioClip[]>();
    private readonly Dictionary<SoundId, int> lastVariantIndex = new Dictionary<SoundId, int>();
    private readonly Dictionary<SoundId, float> lastPlayTime = new Dictionary<SoundId, float>();
    private readonly Dictionary<MusicTrack, AudioClip> musicCache = new Dictionary<MusicTrack, AudioClip>();

    private int sunComboCount;
    private float lastSunCollectTime = -99f;
    private bool musicDucked;
    private float currentDuckFactor = 1f;
    private float musicFadeWeightA = 1f;
    private float musicFadeWeightB = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
        instance.HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    public static GameAudioManager Instance => EnsureInstance();

    private static GameAudioManager EnsureInstance()
    {
        if (instance != null) return instance;
        var go = new GameObject("GameAudioManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudioManager>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < SfxPoolSize; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            sfxPool[i] = src;
        }

        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.playOnAwake = false;
        uiSource.loop = false;
        uiSource.spatialBlend = 0f;
        uiSource.ignoreListenerPause = true;

        musicA = CreateMusicSource();
        musicB = CreateMusicSource();

        SceneManager.sceneLoaded += HandleSceneLoaded;
        SaveManager.OnSettingsChanged += ApplyLiveMusicVolume;
        GameFeelSettings.OnAudioSettingsChanged += ApplyLiveMusicVolume;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SaveManager.OnSettingsChanged -= ApplyLiveMusicVolume;
            GameFeelSettings.OnAudioSettingsChanged -= ApplyLiveMusicVolume;
            instance = null;
        }
    }

    void Update()
    {
        float targetDuck = musicDucked ? 0.30f : 1f;
        if (!Mathf.Approximately(currentDuckFactor, targetDuck))
        {
            currentDuckFactor = Mathf.MoveTowards(currentDuckFactor, targetDuck, Time.unscaledDeltaTime * 2.5f);
            ApplyLiveMusicVolume();
        }
    }

    private AudioSource CreateMusicSource()
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
        return src;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Sahne değişince önceki bölümün tüm SFX'lerini kesin olarak sustur (Ana Menü'ye sızma biter)
        StopGameplaySfxInternal();
        sunComboCount = 0;
        lastSunCollectTime = -99f;
        musicDucked = false;

        MusicTrack target = ResolveTrackForScene(scene.name);
        PlayMusicInternal(target, immediate: false);

        if (target == MusicTrack.Gameplay || target == MusicTrack.Finale)
            PlaySfxInternal(SoundId.LevelStart, 1f, -1f);
    }

    private static MusicTrack ResolveTrackForScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return MusicTrack.None;
        if (sceneName.IndexOf("MainMenu", StringComparison.OrdinalIgnoreCase) >= 0)
            return MusicTrack.MainMenu;
        if (sceneName.IndexOf("Tutorial", StringComparison.OrdinalIgnoreCase) >= 0)
            return MusicTrack.Tutorial;
        if (sceneName.Equals("Level12", StringComparison.OrdinalIgnoreCase))
            return MusicTrack.Finale;
        if (sceneName.StartsWith("Level", StringComparison.OrdinalIgnoreCase))
            return MusicTrack.Gameplay;
        return MusicTrack.None;
    }

    // ---------- Public Static API ----------

    public static void PlaySfx(SoundId id, float volumeMul = 1f, float pitchOverride = -1f)
    {
        EnsureInstance().PlaySfxInternal(id, volumeMul, pitchOverride);
    }

    public static void PlaySfxClip(AudioClip clip, float volumeMul = 1f, float pitchJitter = 0.06f)
    {
        if (clip == null) return;
        EnsureInstance().PlayRawClipInternal(clip, volumeMul, pitchJitter);
    }

    public static void PlayUi(SoundId id, float volumeMul = 1f)
    {
        EnsureInstance().PlayUiInternal(id, volumeMul);
    }

    public static void PlayMusic(MusicTrack track, bool immediate = false)
    {
        EnsureInstance().PlayMusicInternal(track, immediate);
    }

    public static void StopGameplaySfx()
    {
        if (instance != null) instance.StopGameplaySfxInternal();
    }

    public static void SetMusicDuck(bool ducked)
    {
        if (instance != null) instance.musicDucked = ducked;
    }

    public static bool HasClips(SoundId id)
    {
        return EnsureInstance().GetClips(id).Length > 0;
    }

    // ---------- Internal Playback ----------

    private static float GetEffectiveSfxGain()
    {
        if (SaveManager.Settings.isMuted) return 0f;
        float master = Mathf.Clamp01(SaveManager.Settings.masterVolume);
        float sfx = Mathf.Clamp01(SaveManager.Settings.sfxVolume);
        float linear = master * sfx;
        return linear <= 0.0001f ? 0f : linear * linear;
    }

    private static float GetEffectiveMusicGain()
    {
        if (SaveManager.Settings.isMuted) return 0f;
        float master = Mathf.Clamp01(SaveManager.Settings.masterVolume);
        float music = Mathf.Clamp01(SaveManager.Settings.musicVolume);
        float linear = master * music;
        return linear <= 0.0001f ? 0f : linear * linear;
    }

    private void PlaySfxInternal(SoundId id, float volumeMul, float pitchOverride)
    {
        float gain = GetEffectiveSfxGain();
        if (gain <= 0.0001f) return;

        if (!SfxConfigs.TryGetValue(id, out SfxConfig cfg))
            return;

        float now = Time.unscaledTime;
        if (cfg.cooldown > 0f && lastPlayTime.TryGetValue(id, out float prev) && (now - prev) < cfg.cooldown)
            return;

        AudioClip clip = PickVariantClip(id);
        if (clip == null) return;

        lastPlayTime[id] = now;
        float pitch = pitchOverride > 0f
            ? pitchOverride
            : 1f + UnityEngine.Random.Range(-cfg.pitchJitter, cfg.pitchJitter);

        if (id == SoundId.SunCollect && pitchOverride <= 0f)
        {
            if (now - lastSunCollectTime <= SunComboWindowSeconds)
                sunComboCount = Mathf.Min(sunComboCount + 1, 6);
            else
                sunComboCount = 0;
            lastSunCollectTime = now;
            pitch = Mathf.Clamp(1f + sunComboCount * 0.05f + UnityEngine.Random.Range(-0.02f, 0.02f), 0.95f, 1.35f);
        }

        AudioSource src = AcquireSfxSource();
        src.clip = clip;
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        src.volume = Mathf.Clamp01(cfg.volume * volumeMul * gain);
        src.Play();
    }

    private void PlayRawClipInternal(AudioClip clip, float volumeMul, float pitchJitter)
    {
        float gain = GetEffectiveSfxGain();
        if (gain <= 0.0001f || clip == null) return;

        AudioSource src = AcquireSfxSource();
        src.clip = clip;
        src.pitch = Mathf.Clamp(1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter), 0.5f, 2f);
        src.volume = Mathf.Clamp01(volumeMul * gain);
        src.Play();
    }

    private void PlayUiInternal(SoundId id, float volumeMul)
    {
        float gain = GetEffectiveSfxGain();
        if (gain <= 0.0001f || uiSource == null) return;
        if (!SfxConfigs.TryGetValue(id, out SfxConfig cfg)) return;

        AudioClip clip = PickVariantClip(id);
        if (clip == null) return;

        uiSource.pitch = 1f + UnityEngine.Random.Range(-cfg.pitchJitter, cfg.pitchJitter);
        uiSource.PlayOneShot(clip, Mathf.Clamp01(cfg.volume * volumeMul * gain));
    }

    private AudioSource AcquireSfxSource()
    {
        for (int i = 0; i < SfxPoolSize; i++)
        {
            int idx = (sfxPoolCursor + i) % SfxPoolSize;
            if (!sfxPool[idx].isPlaying)
            {
                sfxPoolCursor = (idx + 1) % SfxPoolSize;
                return sfxPool[idx];
            }
        }
        AudioSource fallback = sfxPool[sfxPoolCursor];
        sfxPoolCursor = (sfxPoolCursor + 1) % SfxPoolSize;
        fallback.Stop();
        return fallback;
    }

    private void StopGameplaySfxInternal()
    {
        for (int i = 0; i < SfxPoolSize; i++)
        {
            if (sfxPool[i] != null && sfxPool[i].isPlaying)
                sfxPool[i].Stop();
        }
    }

    // ---------- Music Crossfade ----------

    private void PlayMusicInternal(MusicTrack track, bool immediate)
    {
        AudioClip nextClip = LoadMusicClip(track);
        AudioSource active = usingMusicA ? musicA : musicB;

        if (track == currentTrack && active.clip == nextClip && (nextClip == null || active.isPlaying))
        {
            ApplyLiveMusicVolume();
            return;
        }

        currentTrack = track;
        if (crossfadeRoutine != null) StopCoroutine(crossfadeRoutine);

        AudioSource incoming = usingMusicA ? musicB : musicA;
        AudioSource outgoing = active;
        usingMusicA = !usingMusicA;

        if (nextClip == null)
        {
            incoming.Stop();
            incoming.clip = null;
        }
        else
        {
            incoming.clip = nextClip;
            incoming.loop = true;
            incoming.Play();
        }

        if (immediate || MusicCrossfadeSeconds <= 0.01f)
        {
            outgoing.Stop();
            musicFadeWeightA = usingMusicA ? 1f : 0f;
            musicFadeWeightB = usingMusicA ? 0f : 1f;
            ApplyLiveMusicVolume();
        }
        else
        {
            crossfadeRoutine = StartCoroutine(CrossfadeRoutine(outgoing, incoming));
        }
    }

    private IEnumerator CrossfadeRoutine(AudioSource outgoing, AudioSource incoming)
    {
        float t = 0f;
        while (t < MusicCrossfadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / MusicCrossfadeSeconds);
            musicFadeWeightA = usingMusicA ? p : (1f - p);
            musicFadeWeightB = usingMusicA ? (1f - p) : p;
            ApplyLiveMusicVolume();
            yield return null;
        }
        outgoing.Stop();
        musicFadeWeightA = usingMusicA ? 1f : 0f;
        musicFadeWeightB = usingMusicA ? 0f : 1f;
        ApplyLiveMusicVolume();
        crossfadeRoutine = null;
    }

    private void ApplyLiveMusicVolume()
    {
        float gain = GetEffectiveMusicGain() * currentDuckFactor;
        if (musicA != null) musicA.volume = gain * musicFadeWeightA;
        if (musicB != null) musicB.volume = gain * musicFadeWeightB;
    }

    // ---------- Resource Loading ----------

    private AudioClip LoadMusicClip(MusicTrack track)
    {
        if (track == MusicTrack.None) return null;
        if (musicCache.TryGetValue(track, out AudioClip cached)) return cached;

        AudioClip clip = null;
        switch (track)
        {
            case MusicTrack.MainMenu:
                clip = Resources.Load<AudioClip>("Audio/Music/bgm_menu");
                break;
            case MusicTrack.Tutorial:
                clip = Resources.Load<AudioClip>("Audio/Music/bgm_tutorial")
                    ?? Resources.Load<AudioClip>("Audio/Music/bgm_gameplay");
                break;
            case MusicTrack.Finale:
                clip = Resources.Load<AudioClip>("Audio/Music/bgm_finale")
                    ?? Resources.Load<AudioClip>("Audio/Music/bgm_gameplay");
                break;
            case MusicTrack.Gameplay:
                clip = Resources.Load<AudioClip>("Audio/Music/bgm_gameplay");
                break;
        }

        if(!clip)return TrailMusic.Get(track);
        musicCache[track] = clip;
        return clip;
    }

    private AudioClip[] GetClips(SoundId id)
    {
        if (clipCache.TryGetValue(id, out AudioClip[] cached))
            return cached;

        if (!SfxConfigs.TryGetValue(id, out SfxConfig cfg))
            return Array.Empty<AudioClip>();

        var found = new List<AudioClip>();
        AudioClip baseClip = Resources.Load<AudioClip>("Audio/SFX/" + cfg.key);
        if (baseClip != null) found.Add(baseClip);

        for (int i = 1; i <= 6; i++)
        {
            AudioClip variant = Resources.Load<AudioClip>($"Audio/SFX/{cfg.key}_{i:00}");
            if (variant != null) found.Add(variant);
        }

        AudioClip[] arr = found.ToArray();
        clipCache[id] = arr;
        return arr;
    }

    private AudioClip PickVariantClip(SoundId id)
    {
        AudioClip[] clips = GetClips(id);
        if (clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        lastVariantIndex.TryGetValue(id, out int prev);
        int idx = UnityEngine.Random.Range(0, clips.Length);
        if (idx == prev) idx = (idx + 1) % clips.Length;
        lastVariantIndex[id] = idx;
        return clips[idx];
    }
}
