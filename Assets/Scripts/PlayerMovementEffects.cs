using UnityEngine;

/// <summary>
/// Koşma, zıplama, trambolin ve iniş anlarında havuzlu hafif toz parçacıkları
/// ve yumuşak prosedürel ses efektleri üreten hareket hissi bileşeni.
/// </summary>
[DisallowMultipleComponent]
public class PlayerMovementEffects : MonoBehaviour
{
    [Header("Koşma Efektleri")]
    public float minRunEffectSpeed = 2.4f;
    [Range(0f, 1f)] public float footstepVolume = 0.15f;

    [Header("Zıplama ve İniş Efektleri")]
    [Range(0f, 1f)] public float jumpVolume = 0.55f;
    [Range(0f, 1f)] public float trampolineVolume = 0.32f;
    [Range(0f, 1f)] public float landMinVolume = 0.22f;
    [Range(0f, 1f)] public float landMaxVolume = 0.32f;

    private static readonly Color DustColorLight = new Color(0.94f, 0.89f, 0.81f, 0.72f);
    private static readonly Color DustColorDark = new Color(0.85f, 0.79f, 0.68f, 0.62f);
    private static readonly Color TrampolineGold = new Color(1.00f, 0.89f, 0.48f, 0.86f);
    private static readonly Color TrampolineWhite = new Color(1.00f, 0.97f, 0.84f, 0.80f);

    private static Material cachedDustMaterial;
    private static Texture2D cachedDustTexture;

    private PlayerController player;
    private ParticleSystem dustParticles;
    private ParticleSystem trampolineAccentParticles;
    private float stepTimer;
    private int stepParity;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        EnsureParticleSystems();
    }

    void OnEnable()
    {
        if (player == null) player = GetComponent<PlayerController>();
        if (player != null)
        {
            player.OnJumped += HandleJumped;
            player.OnTrampolineLaunched += HandleTrampolineLaunched;
            player.OnLanded += HandleLanded;
        }
    }

    void OnDisable()
    {
        if (player != null)
        {
            player.OnJumped -= HandleJumped;
            player.OnTrampolineLaunched -= HandleTrampolineLaunched;
            player.OnLanded -= HandleLanded;
        }
    }

    void Update()
    {
        if (player == null || !player.IsGroundedForEffects)
        {
            stepTimer = 0f;
            return;
        }

        float speed = player.HorizontalSpeed;
        if (speed <= minRunEffectSpeed)
        {
            stepTimer = 0f;
            return;
        }

        float maxSpeed = Mathf.Max(minRunEffectSpeed + 0.5f, player.runSpeed);
        float speedNorm = Mathf.InverseLerp(minRunEffectSpeed, maxSpeed, speed);
        float interval = Mathf.Lerp(0.28f, 0.21f, speedNorm);

        stepTimer += Time.deltaTime;
        if (stepTimer >= interval)
        {
            stepTimer -= interval;
            EmitFootstep();
        }
    }

    private void EmitFootstep()
    {
        EnsureParticleSystems();
        Vector3 footPos = player != null ? player.GetWorldFootPosition() : transform.position;
        float side = (stepParity++ & 1) == 0 ? -1f : 1f;
        Vector3 spawnPos = footPos - transform.forward * 0.15f + transform.right * (side * 0.12f) + Vector3.up * 0.05f;

        if (dustParticles != null)
        {
            int count = 2 + (stepParity % 2);
            for (int i = 0; i < count; i++)
            {
                Vector3 jitter = new Vector3(Random.Range(-0.07f, 0.07f), Random.Range(0f, 0.04f), Random.Range(-0.07f, 0.07f));
                Vector3 vel = (-transform.forward * Random.Range(0.20f, 0.45f))
                            + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.22f, 0.52f), Random.Range(-0.22f, 0.22f));
                var emit = new ParticleSystem.EmitParams
                {
                    position = spawnPos + jitter,
                    velocity = vel,
                    startSize = Random.Range(0.11f, 0.18f),
                    startLifetime = Random.Range(0.24f, 0.34f),
                    startColor = Color.Lerp(DustColorLight, DustColorDark, Random.value)
                };
                dustParticles.Emit(emit, 1);
            }
        }

        float pitch=1;
        if(Physics.Raycast(footPos+Vector3.up*.18f,Vector3.down,out var floor,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            string surface=floor.collider.name.ToLowerInvariant();
            if(surface.Contains("wood") || surface.Contains("bridge") || surface.Contains("plank")) pitch=.79f;
            else if(surface.Contains("metal") || surface.Contains("conveyor") || floor.collider.GetComponentInParent<MovingPlatform>()) pitch=1.22f;
        }
        GameAudioManager.PlaySfx(SoundId.Footstep, footstepVolume,pitch+Random.Range(-.04f,.04f));
    }

    private void HandleJumped(Vector3 _)
    {
        EnsureParticleSystems();
        Vector3 footPos = player != null ? player.GetWorldFootPosition() : transform.position;
        EmitDustRing(footPos + Vector3.up * 0.04f, Random.Range(6, 9), 0.90f, 1.60f, 0.35f, 0.70f, 0.14f, 0.22f, 0.28f, 0.42f);

        if (PlayerInputState.LastJumpFromTouch && !ControlSettings.UsesSingleJumpButton)
        {
            SoundId jumpId = PlayerInputState.LastJumpWasSmall ? SoundId.JumpShort : SoundId.JumpHigh;
            GameAudioManager.PlaySfx(jumpId, jumpVolume);
        }
        else
        {
            StartCoroutine(PlayVariableJumpSoundRoutine());
        }
    }

    private System.Collections.IEnumerator PlayVariableJumpSoundRoutine()
    {
        yield return new WaitForSeconds(0.11f);
        SoundId jumpId = PlayerInputState.JumpHeld ? SoundId.JumpHigh : SoundId.JumpShort;
        GameAudioManager.PlaySfx(jumpId, jumpVolume);
    }

    private void HandleTrampolineLaunched(Vector3 _, float __)
    {
        EnsureParticleSystems();
        Vector3 footPos = player != null ? player.GetWorldFootPosition() : transform.position;
        EmitDustRing(footPos + Vector3.up * 0.05f, 8, 1.15f, 2.05f, 0.55f, 1.15f, 0.16f, 0.24f, 0.32f, 0.46f);

        if (trampolineAccentParticles != null)
        {
            int accentCount = GameFeelSettings.ReduceFlash ? 4 : 8;
            float alphaMult = GameFeelSettings.ReduceFlash ? 0.55f : 1f;
            for (int i = 0; i < accentCount; i++)
            {
                float angle = (Mathf.PI * 2f * i) / accentCount + Random.Range(-0.2f, 0.2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Color c = Color.Lerp(TrampolineGold, TrampolineWhite, Random.value);
                c.a *= alphaMult;
                var emit = new ParticleSystem.EmitParams
                {
                    position = footPos + dir * 0.16f + Vector3.up * 0.06f,
                    velocity = dir * Random.Range(0.75f, 1.45f) + Vector3.up * Random.Range(1.4f, 2.5f),
                    startSize = Random.Range(0.11f, 0.18f),
                    startLifetime = Random.Range(0.32f, 0.48f),
                    startColor = c
                };
                trampolineAccentParticles.Emit(emit, 1);
            }
        }

        GameAudioManager.PlaySfx(SoundId.TrampolineBounce, trampolineVolume);
    }

    private void HandleLanded(Vector3 _, float impactSpeed, float __)
    {
        EnsureParticleSystems();
        float intensity = Mathf.InverseLerp(4.5f, 13.0f, impactSpeed);
        int count = Mathf.RoundToInt(Mathf.Lerp(5f, 10f, intensity));
        float minRadSpeed = Mathf.Lerp(0.85f, 1.45f, intensity);
        float maxRadSpeed = Mathf.Lerp(1.35f, 2.25f, intensity);
        Vector3 footPos = player != null ? player.GetWorldFootPosition() : transform.position;

        EmitDustRing(footPos + Vector3.up * 0.04f, count, minRadSpeed, maxRadSpeed, 0.18f, 0.48f, 0.14f, 0.23f, 0.28f, 0.44f);

        float vol = Mathf.Lerp(landMinVolume, landMaxVolume, intensity);
        GameAudioManager.PlaySfx(intensity > 0.6f ? SoundId.LandHard : SoundId.LandSoft, vol);
    }

    private void EmitDustRing(
        Vector3 center,
        int count,
        float minRadialSpeed,
        float maxRadialSpeed,
        float minUpSpeed,
        float maxUpSpeed,
        float minSize,
        float maxSize,
        float minLife,
        float maxLife)
    {
        if (dustParticles == null || count <= 0) return;

        for (int i = 0; i < count; i++)
        {
            float angle = (Mathf.PI * 2f * i) / count + Random.Range(-0.28f, 0.28f);
            Vector3 radialDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var emit = new ParticleSystem.EmitParams
            {
                position = center + radialDir * Random.Range(0.08f, 0.20f),
                velocity = radialDir * Random.Range(minRadialSpeed, maxRadialSpeed) + Vector3.up * Random.Range(minUpSpeed, maxUpSpeed),
                startSize = Random.Range(minSize, maxSize),
                startLifetime = Random.Range(minLife, maxLife),
                startColor = Color.Lerp(DustColorLight, DustColorDark, Random.value)
            };
            dustParticles.Emit(emit, 1);
        }
    }

    private void EnsureParticleSystems()
    {
        if (dustParticles == null)
            dustParticles = CreatePooledSystem("MovementDustVFX", 48, DustColorLight);

        if (trampolineAccentParticles == null)
            trampolineAccentParticles = CreatePooledSystem("TrampolineAccentVFX", 24, TrampolineGold);
    }

    private ParticleSystem CreatePooledSystem(string childName, int maxParticles, Color baseColor)
    {
        Transform existing = transform.Find(childName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
        if (existing == null)
            go.transform.SetParent(transform, false);

        var ps = go.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = go.AddComponent<ParticleSystem>();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1.0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;
        main.startColor = baseColor;
        main.gravityModifier = 0.08f;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = false;

        var damping = ps.limitVelocityOverLifetime;
        damping.enabled = true;
        damping.limit = 0.4f;
        damping.dampen = 0.28f;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.72f),
            new Keyframe(0.25f, 1.0f),
            new Keyframe(1f, 0f)));

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.60f, 0.55f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = new ParticleSystem.MinMaxGradient(grad);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = GetOrCreateDustMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return ps;
    }

    private static Material GetOrCreateDustMaterial()
    {
        if (cachedDustMaterial != null) return cachedDustMaterial;

        if (cachedDustTexture == null)
        {
            const int size = 64;
            cachedDustTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float c = (size - 1) * 0.5f;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - c) / c;
                    float ny = (y - c) / c;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = 1f - Mathf.SmoothStep(0.32f, 0.96f, d);
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            cachedDustTexture.SetPixels(px);
            cachedDustTexture.Apply();
        }

        Shader shader = Shader.Find("Sprites/Default")
            ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Particles/Standard Unlit");
        cachedDustMaterial = new Material(shader)
        {
            mainTexture = cachedDustTexture
        };
        if (cachedDustMaterial.HasProperty("_BaseMap"))
            cachedDustMaterial.SetTexture("_BaseMap", cachedDustTexture);
        return cachedDustMaterial;
    }
}
