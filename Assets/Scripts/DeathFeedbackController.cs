using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Kaybetme, tuzak çarpması, savrulma ve yeniden doğma anlarının tüm duyusal geri bildirimini
/// (hit-stop, kamera sarsıntısı, biyoma duyarlı parçacıklar, UGUI vignette/kararma, ses ve mobil titreşim)
/// gerçek zamanlı (unscaledDeltaTime) olarak yönetir.
/// </summary>
public class DeathFeedbackController : MonoBehaviour
{
    public static DeathFeedbackController Instance { get; private set; }

    [Header("Zamanlama (Gerçek Zaman - Saniye)")]
    public float fallFadeDelay = 0.22f;
    public float trapTumbleDuration = 0.28f;
    public float trapHitStopDuration = 0.09f;
    public float trapHitStopScale = 0.06f;
    public float knockbackHitStopDuration = 0.04f;
    public float knockbackHitStopScale = 0.12f;
    public float fadeOutDuration = 0.24f;
    public float blackHoldDuration = 0.06f;
    public float fadeInDuration = 0.22f;

    [Header("Doğuş Koruması ve Pop")]
    public float spawnGraceDuration = 0.60f;
    public float spawnPopDuration = 0.20f;
    public float spawnControlLock = 0.14f;

    [Header("Suya Düşme Prefabı (Boşsa Resources/Prefabs/WaterSplashEffect Yüklenir)")]
    public GameObject waterSplashPrefab;

    [Header("Özel Ses Klipleri (Opsiyonel - Boşsa Prosedürel Çalar)")]
    public AudioClip fallWhooshClip;
    public AudioClip waterSplashClip;
    public AudioClip mistPoofClip;
    public AudioClip trapImpactClip;
    public AudioClip knockbackClip;
    public AudioClip respawnChimeClip;

    private int hitStopId;
    private bool ownsTimeScale;
    private float lastHapticTime = -10f;

    private GameObject overlayCanvasGO;
    private Image vignetteImage;
    private Image fadeImage;
    private Coroutine vignetteRoutine;

    private static Sprite cachedVignetteSprite;
    private static GameObject cachedWaterSplashPrefab;
    private static bool waterSplashPrefabLoaded;
    private static Texture2D cachedParticleTexture;
    private static Material cachedParticleMaterial;
    private static Texture2D cachedDropletTexture;
    private static Material cachedDropletMaterial;
    private static Texture2D cachedRippleTexture;
    private static Material cachedRippleMaterial;

    private enum BiomeFeedbackKind
    {
        Lake,
        River,
        SunsetMist,
        CloudSea
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        EnsureOverlayUI();
    }

    void OnDisable()
    {
        RestoreTimeScaleIfOwned();
    }

    void OnDestroy()
    {
        RestoreTimeScaleIfOwned();
        if (Instance == this)
            Instance = null;
    }

    public void NotifyFallingTowardAbyss()
    {
        // Havada düşüş efekt sesi kapatıldı; suya düşüşte yalnızca fall-2.mp3 çalar.
        if (fallWhooshClip != null)
            ProceduralGameAudio.Play(fallWhooshClip, null, 0.72f, 0.05f);
    }

    /// <summary>
    /// Karakter normal zıplama süresini +0.5 sn aşıp boşluğa düşmeye başladığında çağrılır:
    /// idare.mp3 çalar, etrafında yukarı savrulan rüzgâr çizgileri ve hafif ekran efekti üretir.
    /// </summary>
    public void NotifyCertainWaterFall(Vector3 playerPos)
    {
        EnsureOverlayUI();
        if (fallWhooshClip != null)
            GameAudioManager.PlaySfxClip(fallWhooshClip, 0.95f, 0.02f);
        else
            GameAudioManager.PlaySfx(SoundId.CertainFallWarn, 1f);

        var cam = ResolveMainCameraController();
        if (cam != null)
            cam.AddTrauma(0.24f);

        PulseVignette(new Color(0.18f, 0.45f, 0.85f, 1f), 0.30f, 0.55f);
        SpawnFallingWindEffect(playerPos);
    }

    private void SpawnFallingWindEffect(Vector3 pos)
    {
        var go = new GameObject("CertainFallWindVFX");
        go.transform.position = pos + Vector3.up * 0.6f;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.75f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 11.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
        main.maxParticles = 32;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.88f, 0.95f, 1.0f, 0.75f),
            new Color(0.55f, 0.80f, 1.0f, 0.55f));

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.55f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Stretch;
        rend.lengthScale = 3.2f;
        var mat = Resources.Load<Material>("Prefabs/WaterSplashParticle");
        if (mat != null) rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();
    }

    public void PlayNonLethalHitFeedback(Vector3 hitPos)
    {
        TriggerHitStop(knockbackHitStopDuration, knockbackHitStopScale);

        var cam = ResolveMainCameraController();
        if (cam != null)
            cam.AddTrauma(0.42f);

        PulseVignette(new Color(0.85f, 0.14f, 0.14f, 1f), 0.32f, 0.24f);
        SpawnKnockbackBurst(hitPos);
        ProceduralGameAudio.Play(knockbackClip, ProceduralGameAudio.KnockbackHitClip, 0.85f, 0.08f);
        TriggerHaptic();
    }

    public IEnumerator PlayDeathAndRespawnSequence(
        PlayerController target,
        DeathCause cause,
        Vector3 deathPos,
        Vector3 impactOrigin,
        float surfaceY,
        AudioClip extraDeathSound,
        GameObject extraDeathVFX,
        Action executeTeleport)
    {
        EnsureOverlayUI();
        var cam = ResolveMainCameraController();
        Vector3 lookPoint = cause == DeathCause.Fall
            ? new Vector3(deathPos.x, surfaceY + 0.1f, deathPos.z)
            : deathPos + Vector3.up * 0.5f;

        if (cam != null)
        {
            cam.LockDeathWatch(cause == DeathCause.Fall ? null : target.transform, lookPoint);
            cam.AddTrauma(cause == DeathCause.Fall ? 0.75f : 0.90f);
        }

        if (cause != DeathCause.Fall)
            TriggerHitStop(trapHitStopDuration, trapHitStopScale);

        bool usedWaterPrefab = false;
        bool waterPrefabHadAudio = false;
        if (cause == DeathCause.Fall)
        {
            GameObject splashPrefab = ResolveWaterSplashPrefab();
            if (splashPrefab != null)
            {
                Vector3 splashPos = new Vector3(deathPos.x, surfaceY + 0.08f, deathPos.z);
                GameObject splashInstance = Instantiate(splashPrefab, splashPos, Quaternion.identity);
                usedWaterPrefab = true;

                var src = splashInstance.GetComponentInChildren<AudioSource>(true);
                if (src != null && src.clip != null)
                {
                    src.volume = Mathf.Clamp01(src.volume * GameFeelSettings.EffectiveSfxGain);
                    if (!src.isPlaying) src.Play();
                    waterPrefabHadAudio = true;
                }

                Destroy(splashInstance, 3.5f);
            }
        }

        if (!usedWaterPrefab)
            SpawnDeathBurst(deathPos, cause, surfaceY);

        if (extraDeathVFX != null)
            Instantiate(extraDeathVFX, deathPos, Quaternion.identity);

        if (!waterPrefabHadAudio)
            PlayDeathAudio(cause, extraDeathSound, deathPos);
        TriggerHaptic();

        Color vignetteCol = cause == DeathCause.Fall
            ? GetFallVignetteColor(ResolveBiomeKind())
            : new Color(0.82f, 0.10f, 0.12f, 1f);
        float peakAlpha = cause == DeathCause.Fall ? 0.55f : 0.68f;
        PulseVignette(vignetteCol, peakAlpha, cause == DeathCause.Fall ? 0.42f : 0.48f);

        var ragdoll = target != null ? PlayerRagdollController.EnsureOn(target) : null;

        if (cause == DeathCause.Fall)
        {
            if (ragdoll != null && !ragdoll.IsRagdollActive)
                ragdoll.ActivateRagdoll(Vector3.down * 7f, Vector3.down * 2f);
            yield return WaitRealtime(Mathf.Max(fallFadeDelay, 0.42f));
        }
        else
        {
            Vector3 awayDir = deathPos - impactOrigin;
            awayDir.y = 0f;
            if (awayDir.sqrMagnitude < 0.001f)
                awayDir = -target.transform.forward;

            bool ragdolled = ragdoll != null && ragdoll.ActivateRagdoll(
                Vector3.zero,
                awayDir.normalized * 6.5f + Vector3.up * 4.2f);
            if (!ragdolled)
                target.PlayDeathTumble(awayDir, trapTumbleDuration);

            yield return WaitRealtime(Mathf.Max(trapTumbleDuration, 0.65f));
            SpawnImpactSmokePuff(target.transform.position + Vector3.up * 0.45f);
        }

        yield return FadeScreenAlpha(0f, 1f, fadeOutDuration);
        if (blackHoldDuration > 0f)
            yield return WaitRealtime(blackHoldDuration);

        // Orta noktada ragdoll sıfırlama, ışınlama ve kamera sıfırlama
        RestoreTimeScaleIfOwned();
        if (ragdoll != null) ragdoll.DeactivateAndReset();
        executeTeleport?.Invoke();

        Vector3 spawnPos = target != null ? target.transform.position : deathPos;
        SpawnRespawnBurst(spawnPos);
        if (respawnChimeClip != null)
            GameAudioManager.PlaySfxClip(respawnChimeClip, 0.78f, 0.03f);
        else
            GameAudioManager.PlaySfx(SoundId.RespawnChime, 0.85f);

        if (target != null)
        {
            target.PlayRespawnPop(spawnPopDuration, spawnControlLock);
            target.StartSpawnGrace(spawnGraceDuration);
        }

        yield return FadeScreenAlpha(1f, 0f, fadeInDuration);
    }

    private GameObject ResolveWaterSplashPrefab()
    {
        if (waterSplashPrefab != null) return waterSplashPrefab;
        if (!waterSplashPrefabLoaded)
        {
            cachedWaterSplashPrefab = Resources.Load<GameObject>("Prefabs/WaterSplashEffect");
            waterSplashPrefabLoaded = true;
        }
        return cachedWaterSplashPrefab;
    }

    private void TriggerHitStop(float duration, float slowScale)
    {
        if (duration <= 0.001f) return;
        StartCoroutine(HitStopRoutine(duration, Mathf.Clamp(slowScale, 0.01f, 1f)));
    }

    private IEnumerator HitStopRoutine(float duration, float slowScale)
    {
        hitStopId++;
        int myId = hitStopId;
        ownsTimeScale = true;
        Time.timeScale = slowScale;

        yield return new WaitForSecondsRealtime(duration);

        if (myId == hitStopId)
        {
            Time.timeScale = 1f;
            ownsTimeScale = false;
        }
    }

    private void RestoreTimeScaleIfOwned()
    {
        if (ownsTimeScale)
        {
            hitStopId++;
            Time.timeScale = 1f;
            ownsTimeScale = false;
        }
    }

    private void PlayDeathAudio(DeathCause cause, AudioClip extraDeathSound, Vector3 pos)
    {
        if (extraDeathSound != null)
        {
            AudioSource.PlayClipAtPoint(extraDeathSound, pos, GameFeelSettings.EffectiveSfxGain);
            return;
        }

        if (cause == DeathCause.Fall)
        {
            if (waterSplashClip != null) GameAudioManager.PlaySfxClip(waterSplashClip, 0.95f, 0.06f);
            else GameAudioManager.PlaySfx(SoundId.WaterSplash, 1f);
        }
        else if (cause == DeathCause.SpikeTrap)
        {
            if (trapImpactClip != null) GameAudioManager.PlaySfxClip(trapImpactClip, 0.95f, 0.04f);
            else GameAudioManager.PlaySfx(SoundId.SpikeHit, 1f);
        }
        else
        {
            if (trapImpactClip != null) GameAudioManager.PlaySfxClip(trapImpactClip, 0.95f, 0.04f);
            else GameAudioManager.PlaySfx(SoundId.HazardHit, 1f);
        }
    }

    private void TriggerHaptic()
    {
        if (!GameFeelSettings.HapticsEnabled) return;
        if (Time.unscaledTime - lastHapticTime < 0.25f) return;
        lastHapticTime = Time.unscaledTime;

#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    private void PulseVignette(Color color, float peakAlpha, float duration)
    {
        if (vignetteImage == null) return;
        if (GameFeelSettings.ReduceFlash)
            peakAlpha = Mathf.Min(peakAlpha, 0.35f);

        if (vignetteRoutine != null)
            StopCoroutine(vignetteRoutine);
        vignetteRoutine = StartCoroutine(VignetteRoutine(color, peakAlpha, duration));
    }

    private IEnumerator VignetteRoutine(Color baseColor, float peakAlpha, float duration)
    {
        float rise = Mathf.Min(0.06f, duration * 0.25f);
        float fall = Mathf.Max(0.05f, duration - rise);

        float elapsed = 0f;
        while (elapsed < rise)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, rise));
            SetImageColorAlpha(vignetteImage, baseColor, Mathf.Lerp(0f, peakAlpha, t));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < fall)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fall));
            float ease = 1f - Mathf.Pow(1f - t, 2f);
            SetImageColorAlpha(vignetteImage, baseColor, Mathf.Lerp(peakAlpha, 0f, ease));
            yield return null;
        }

        SetImageColorAlpha(vignetteImage, baseColor, 0f);
        vignetteRoutine = null;
    }

    private IEnumerator FadeScreenAlpha(float from, float to, float duration)
    {
        if (fadeImage == null) yield break;

        Color baseCol = new Color(0.05f, 0.07f, 0.11f, 1f);
        if (duration <= 0.001f)
        {
            SetImageColorAlpha(fadeImage, baseCol, to);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = t * t * (3f - 2f * t);
            SetImageColorAlpha(fadeImage, baseCol, Mathf.Lerp(from, to, smooth));
            yield return null;
        }

        SetImageColorAlpha(fadeImage, baseCol, to);
    }

    private static void SetImageColorAlpha(Image img, Color rgb, float alpha)
    {
        rgb.a = Mathf.Clamp01(alpha);
        img.color = rgb;
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        if (seconds > 0.001f)
            yield return new WaitForSecondsRealtime(seconds);
    }

    private void EnsureOverlayUI()
    {
        if (overlayCanvasGO != null) return;

        overlayCanvasGO = new GameObject("DeathFeedbackCanvas", typeof(Canvas), typeof(CanvasScaler));
        overlayCanvasGO.transform.SetParent(transform, false);

        var canvas = overlayCanvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        var scaler = overlayCanvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var vignetteGO = new GameObject("ImpactVignette", typeof(RectTransform), typeof(Image));
        vignetteGO.transform.SetParent(overlayCanvasGO.transform, false);
        StretchFull(vignetteGO.GetComponent<RectTransform>());
        vignetteImage = vignetteGO.GetComponent<Image>();
        vignetteImage.sprite = GetOrCreateVignetteSprite();
        vignetteImage.type = Image.Type.Simple;
        vignetteImage.color = new Color(1f, 0.2f, 0.2f, 0f);
        vignetteImage.raycastTarget = false;

        var fadeGO = new GameObject("TransitionFade", typeof(RectTransform), typeof(Image));
        fadeGO.transform.SetParent(overlayCanvasGO.transform, false);
        StretchFull(fadeGO.GetComponent<RectTransform>());
        fadeImage = fadeGO.GetComponent<Image>();
        fadeImage.color = new Color(0.05f, 0.07f, 0.11f, 0f);
        fadeImage.raycastTarget = false;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Sprite GetOrCreateVignetteSprite()
    {
        if (cachedVignetteSprite != null) return cachedVignetteSprite;

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.28f, dist));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        cachedVignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedVignetteSprite;
    }

    private void SpawnDeathBurst(Vector3 deathPos, DeathCause cause, float surfaceY)
    {
        if (cause == DeathCause.Fall)
        {
            Vector3 splashPos = new Vector3(deathPos.x, surfaceY + 0.12f, deathPos.z);
            BiomeFeedbackKind biome = ResolveBiomeKind();
            switch (biome)
            {
                case BiomeFeedbackKind.Lake:
                    SpawnWaterSplashEffect("SeaSplash_L1", splashPos,
                        new Color(0.18f, 0.78f, 0.88f, 0.96f), new Color(0.94f, 0.99f, 1f, 0.95f));
                    break;
                case BiomeFeedbackKind.River:
                    SpawnWaterSplashEffect("SeaSplash_L2", splashPos,
                        new Color(0.12f, 0.64f, 0.84f, 0.96f), new Color(0.94f, 0.99f, 1f, 0.95f));
                    break;
                case BiomeFeedbackKind.SunsetMist:
                    SpawnWaterSplashEffect("SeaSplash_L3", splashPos,
                        new Color(0.20f, 0.48f, 0.68f, 0.96f), new Color(1.0f, 0.88f, 0.72f, 0.95f));
                    break;
                default:
                    SpawnWaterSplashEffect("SeaSplash_L4", splashPos,
                        new Color(0.22f, 0.62f, 0.88f, 0.96f), new Color(0.96f, 0.99f, 1f, 0.95f));
                    break;
            }
        }
        else
        {
            Vector3 impactPos = deathPos + Vector3.up * 0.6f;
            SpawnBurst("TrapImpactSparks", impactPos,
                new Color(1.0f, 0.28f, 0.18f, 1f), new Color(1.0f, 0.78f, 0.22f, 1f),
                count: 24, minSpeed: 3.2f, maxSpeed: 7.4f, minSize: 0.16f, maxSize: 0.38f,
                gravity: 1.1f, lifetime: 0.48f, coneAngle: 85f, upBias: 0.5f);
        }
    }

    private void SpawnImpactSmokePuff(Vector3 pos)
    {
        SpawnBurst("DeathPuff", pos,
            new Color(0.85f, 0.86f, 0.9f, 0.72f), new Color(0.45f, 0.48f, 0.55f, 0.65f),
            count: 14, minSpeed: 1.2f, maxSpeed: 3.2f, minSize: 0.35f, maxSize: 0.75f,
            gravity: -0.25f, lifetime: 0.45f, coneAngle: 88f, upBias: 0.4f);
    }

    private void SpawnKnockbackBurst(Vector3 pos)
    {
        SpawnBurst("KnockbackSparks", pos,
            new Color(1.0f, 0.62f, 0.15f, 1f), new Color(1.0f, 0.92f, 0.45f, 1f),
            count: 12, minSpeed: 2.5f, maxSpeed: 5.8f, minSize: 0.14f, maxSize: 0.30f,
            gravity: 0.8f, lifetime: 0.36f, coneAngle: 85f, upBias: 0.4f);
    }

    private void SpawnRespawnBurst(Vector3 pos)
    {
        SpawnBurst("RespawnShimmer", pos + Vector3.up * 0.2f,
            new Color(0.35f, 1.0f, 0.65f, 0.95f), new Color(1.0f, 0.88f, 0.32f, 0.95f),
            count: 20, minSpeed: 1.8f, maxSpeed: 4.5f, minSize: 0.16f, maxSize: 0.34f,
            gravity: -0.35f, lifetime: 0.58f, coneAngle: 62f, upBias: 1f);
    }

    private void SpawnBurst(
        string effectName,
        Vector3 pos,
        Color colorA,
        Color colorB,
        int count,
        float minSpeed,
        float maxSpeed,
        float minSize,
        float maxSize,
        float gravity,
        float lifetime,
        float coneAngle,
        float upBias)
    {
        var go = new GameObject(effectName, typeof(ParticleSystem));
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        var ps = go.GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.25f;
        main.loop = false;
        main.useUnscaledTime = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;
        main.maxParticles = count + 4;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = 0.32f;
        shape.randomDirectionAmount = 1f - Mathf.Clamp01(upBias);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = GetOrCreateParticleMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
        Destroy(go, lifetime + 0.6f);
    }

    /// <summary>
    /// Harici asset gerektirmeden 3 katmanlı stilize su sıçraması üretir:
    /// 1) Hız yönünde uzayan keskin su damlaları (Stretch Billboard)
    /// 2) Su yüzeyinde genişleyen köpük halkaları (Horizontal Billboard)
    /// 3) Geniş açılı ince beyaz köpük serpintisi
    /// </summary>
    private void SpawnWaterSplashEffect(string effectName, Vector3 pos, Color waterColor, Color foamColor)
    {
        var root = new GameObject(effectName);
        root.transform.position = pos;

        // 1. Katman: Yukarı fışkırıp yerçekimiyle geri düşen, hareket yönünde uzayan su damlaları
        {
            var go = new GameObject("WaterDroplets", typeof(ParticleSystem));
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.loop = false;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.90f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 11.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(waterColor, foamColor);
            main.gravityModifier = 2.4f;
            main.maxParticles = 44;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 38) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.45f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.85f),
                new Keyframe(0.25f, 1.0f),
                new Keyframe(1f, 0.15f)));

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.14f;
            renderer.lengthScale = 1.6f;
            renderer.sharedMaterial = GetOrCreateDropletMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
        }

        // 2. Katman: Su yüzeyinde dışa doğru genişleyen köpük dalga halkaları
        {
            var go = new GameObject("SurfaceRippleRings", typeof(ParticleSystem));
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.06f, 0f);

            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.3f;
            main.loop = false;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 0.85f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 1.9f);
            main.startColor = new Color(foamColor.r, foamColor.g, foamColor.b, 0.88f);
            main.gravityModifier = 0f;
            main.maxParticles = 4;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, 1),
                new ParticleSystem.Burst(0.11f, 1)
            });

            var shape = ps.shape;
            shape.enabled = false;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.35f, 1.9f),
                new Keyframe(1f, 3.4f)));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(foamColor, 0f), new GradientColorKey(waterColor, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.65f, 0.45f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = GetOrCreateRippleMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
        }

        // 3. Katman: Çarpma noktasından yanlara saçılan küçük beyaz köpük serpintisi
        {
            var go = new GameObject("FoamSpray", typeof(ParticleSystem));
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.loop = false;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 6.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startColor = foamColor;
            main.gravityModifier = 1.9f;
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 66f;
            shape.radius = 0.55f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetOrCreateDropletMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
        }

        Destroy(root, 1.5f);
    }

    private static Material GetOrCreateDropletMaterial()
    {
        if (cachedDropletMaterial != null) return cachedDropletMaterial;

        if (cachedDropletTexture == null)
        {
            const int s = 64;
            cachedDropletTexture = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float c = (s - 1) * 0.5f;
            Color[] px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - c) / c;
                    float ny = (y - c) / c;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    // Işık topu gibi yumuşak değil, keskin kenarlı stilize su damlası
                    float alpha = 1f - Mathf.SmoothStep(0.72f, 0.96f, d);
                    float highlight = Mathf.Clamp01(1f - Mathf.Sqrt((nx + 0.25f) * (nx + 0.25f) + (ny - 0.25f) * (ny - 0.25f)) * 2.2f);
                    float shade = Mathf.Lerp(0.84f, 1.0f, highlight);
                    px[y * s + x] = new Color(shade, shade, 1f, alpha);
                }
            }
            cachedDropletTexture.SetPixels(px);
            cachedDropletTexture.Apply();
        }

        cachedDropletMaterial = CreateTransparentUnlitParticleMaterial(cachedDropletTexture);
        return cachedDropletMaterial;
    }

    private static Material GetOrCreateRippleMaterial()
    {
        if (cachedRippleMaterial != null) return cachedRippleMaterial;

        if (cachedRippleTexture == null)
        {
            const int s = 128;
            cachedRippleTexture = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float c = (s - 1) * 0.5f;
            Color[] px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - c) / c;
                    float ny = (y - c) / c;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    // Dışta keskin köpük halkası + içte ince ikinci halka
                    float outerRing = Mathf.SmoothStep(0.62f, 0.78f, d) * (1f - Mathf.SmoothStep(0.84f, 0.98f, d));
                    float innerRing = Mathf.SmoothStep(0.36f, 0.45f, d) * (1f - Mathf.SmoothStep(0.49f, 0.58f, d)) * 0.45f;
                    float alpha = Mathf.Clamp01(outerRing + innerRing);
                    px[y * s + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            cachedRippleTexture.SetPixels(px);
            cachedRippleTexture.Apply();
        }

        cachedRippleMaterial = CreateTransparentUnlitParticleMaterial(cachedRippleTexture);
        return cachedRippleMaterial;
    }

    private static Material CreateTransparentUnlitParticleMaterial(Texture2D tex)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Sprites/Default");

        var mat = new Material(shader);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return mat;
    }

    private static Material GetOrCreateParticleMaterial()
    {
        if (cachedParticleMaterial != null) return cachedParticleMaterial;

        if (cachedParticleTexture == null)
        {
            const int s = 64;
            cachedParticleTexture = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float c = (s - 1) * 0.5f;
            Color[] px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            cachedParticleTexture.SetPixels(px);
            cachedParticleTexture.Apply();
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Sprites/Default");

        cachedParticleMaterial = new Material(shader);
        if (cachedParticleMaterial.HasProperty("_BaseMap"))
            cachedParticleMaterial.SetTexture("_BaseMap", cachedParticleTexture);
        if (cachedParticleMaterial.HasProperty("_MainTex"))
            cachedParticleMaterial.SetTexture("_MainTex", cachedParticleTexture);
        if (cachedParticleMaterial.HasProperty("_BaseColor"))
            cachedParticleMaterial.SetColor("_BaseColor", Color.white);
        if (cachedParticleMaterial.HasProperty("_Surface"))
            cachedParticleMaterial.SetFloat("_Surface", 1f);
        if (cachedParticleMaterial.HasProperty("_Blend"))
            cachedParticleMaterial.SetFloat("_Blend", 0f);
        if (cachedParticleMaterial.HasProperty("_ZWrite"))
            cachedParticleMaterial.SetFloat("_ZWrite", 0f);
        if (cachedParticleMaterial.HasProperty("_SrcBlend"))
            cachedParticleMaterial.SetFloat("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (cachedParticleMaterial.HasProperty("_DstBlend"))
            cachedParticleMaterial.SetFloat("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        cachedParticleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        cachedParticleMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return cachedParticleMaterial;
    }

    private static BiomeFeedbackKind ResolveBiomeKind()
    {
        string sceneName = SceneManager.GetActiveScene().name.ToLowerInvariant();
        if (sceneName.Contains("level2")) return BiomeFeedbackKind.River;
        if (sceneName.Contains("level3")) return BiomeFeedbackKind.SunsetMist;
        if (sceneName.Contains("level4")) return BiomeFeedbackKind.CloudSea;
        return BiomeFeedbackKind.Lake;
    }

    private static Color GetFallVignetteColor(BiomeFeedbackKind biome)
    {
        switch (biome)
        {
            case BiomeFeedbackKind.SunsetMist:
                return new Color(0.16f, 0.28f, 0.48f, 1f);
            case BiomeFeedbackKind.CloudSea:
                return new Color(0.10f, 0.38f, 0.62f, 1f);
            default:
                return new Color(0.08f, 0.45f, 0.62f, 1f);
        }
    }

    private static ThirdPersonCamera ResolveMainCameraController()
    {
        if (Camera.main != null)
        {
            var cam = Camera.main.GetComponent<ThirdPersonCamera>();
            if (cam != null) return cam;
        }
        return FindAnyObjectByType<ThirdPersonCamera>();
    }
}
