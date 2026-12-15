using UnityEngine;

/// <summary>
/// Eski çağrı noktalarıyla tam uyumlu ses köprüsü.
/// Tüm eski yer tutucu sesler kaldırıldı; artık tüm çağrılar doğrudan
/// GameAudioManager (10 kanallı SFX havuzu + sahne izole müzik) üzerinden çalışır.
/// Yeni ses dosyalarını Assets/Resources/Audio/SFX ve Music klasörlerine koyduğunda
/// otomatik olarak devreye girer (AUDIO_ASSET_GUIDE.md).
/// </summary>
public static class ProceduralGameAudio
{
    public static AudioClip DefaultFallAudio => null;
    public static AudioClip TrampolineJumpAudio => null;
    public static AudioClip CheckpointAudio => null;
    public static AudioClip CertainFallAudio => null;
    public static AudioClip CoinAudio => null;
    public static AudioClip StarterAudio => null;
    public static AudioClip Level12FinalAudio => null;
    public static AudioClip NormalJumpAudio => null;
    public static AudioClip HighJumpAudio => null;
    public static AudioClip TrapDeathAudio => null;

    public static AudioClip FallWhooshClip => null;
    public static AudioClip WaterSplashClip => null;
    public static AudioClip MistCloudPoofClip => null;
    public static AudioClip TrapImpactClip => null;
    public static AudioClip KnockbackHitClip => null;
    public static AudioClip RespawnChimeClip => null;
    public static AudioClip FootstepSoftClip => null;
    public static AudioClip JumpWhooshClip => null;
    public static AudioClip LandThudClip => null;

    /// <summary>
    /// Harici bir AudioClip verilmişse GameAudioManager havuzu üzerinden çalar.
    /// Yeni kodlarda doğrudan GameAudioManager.PlaySfx(SoundId.*) kullanın.
    /// </summary>
    public static void Play(AudioClip overrideClip, AudioClip fallbackClip, float volumeScale = 1f, float pitchJitter = 0.06f)
    {
        AudioClip clip = overrideClip != null ? overrideClip : fallbackClip;
        if (clip != null)
            GameAudioManager.PlaySfxClip(clip, volumeScale, pitchJitter);
    }
}
