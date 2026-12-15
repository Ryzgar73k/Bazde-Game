using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level 10 (Newroz Finali) için ışıklı Kürdistan Güneş Çemberi (Boost Gate).
/// Oyuncu içinden geçtiğinde geçici keyifli hız artışı, kırmızı-beyaz-yeşil-altın kıvılcım patlaması,
/// parlak ışık vurgusu ve hoş bir zil sesi tetikler.
/// Çemberin dış kasnağı katı (solid) collider'larla çevrilidir; iç delik tamamen açıktır ve
/// oyuncu içinden geçerken anti-stall fırlatma ile asla ortada takılı kalamaz.
/// </summary>
public class NewrozBoostGate : MonoBehaviour
{
    public float speedBonus = 1.1f;
    public float boostDuration = 1.5f;
    public float cooldown = 1.4f;
    public Color gateGlowColor = new Color(1.0f, 0.82f, 0.18f);
    public Light gateLight;
    public Material sparkParticleMaterial;

    [Header("Ring Frame")]
    public float ringRadius = 1.65f;
    public float ringTubeThickness = 0.28f;
    public int ringColliderSegments = 12;

    [Header("Pass-Through Launch")]
    public float passThroughLaunchSpeed = 5.2f;
    public float passThroughUpLift = 0.9f;
    public float launchCooldown = 0.22f;

    private float nextTriggerTime;
    private float nextLaunchTime;
    private float baseLightIntensity = 2.8f;
    private float flashTimer;

    private Vector3 ringLocalCenter = Vector3.zero;
    private float resolvedRingRadius = 1.65f;
    private Transform ringColliderContainer;

    private static readonly Dictionary<PlayerController, BoostState> ActiveBoosts = new Dictionary<PlayerController, BoostState>();

    private class BoostState
    {
        public float originalRunSpeed;
        public float expireTime;
        public Coroutine routine;
    }

    void Awake()
    {
        // Sahnelere önceden serialize edilmiş yüksek itme değerlerini yumuşak destek aralığına çek.
        passThroughLaunchSpeed = Mathf.Min(passThroughLaunchSpeed, 5.2f);
        passThroughUpLift = Mathf.Min(passThroughUpLift, 0.9f);
        speedBonus = Mathf.Min(speedBonus, 1.1f);
        boostDuration = Mathf.Min(boostDuration, 1.5f);

        ResolveRingFrame();
        BuildRingFrameColliders();
        EnsureGateTriggerCollider();
        EnsureCenterSunCollectible();
    }

    void Start()
    {
        if (gateLight != null)
            baseLightIntensity = gateLight.intensity;
    }

    void Update()
    {
        if (gateLight == null) return;
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(flashTimer / 0.45f);
            gateLight.intensity = Mathf.Lerp(baseLightIntensity, baseLightIntensity * 2.8f, t);
        }
        else
        {
            gateLight.intensity = baseLightIntensity + Mathf.Sin(Time.time * 3.4f + transform.position.z * 0.25f) * 0.45f;
        }
    }

    // ------------------------------------------------------------------
    //  RING FRAME (SOLID OUTER RIM, OPEN HOLE)
    // ------------------------------------------------------------------

    private void ResolveRingFrame()
    {
        ringLocalCenter = Vector3.zero;
        resolvedRingRadius = Mathf.Max(0.1f, ringRadius);

        MeshRenderer best = null;
        float bestVolume = 0f;

        foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null) continue;
            if (IsSunLike(mr.transform.name)) continue;
            if (ringColliderContainer != null && mr.transform.IsChildOf(ringColliderContainer)) continue;

            Bounds b = mr.bounds;
            float vol = b.size.x * b.size.y * b.size.z;
            if (vol > bestVolume)
            {
                bestVolume = vol;
                best = mr;
            }
        }

        if (best == null) return;

        ringLocalCenter = transform.InverseTransformPoint(best.bounds.center);
        Vector3 localExtents = transform.InverseTransformVector(best.bounds.extents);
        float r = Mathf.Max(Mathf.Abs(localExtents.x), Mathf.Abs(localExtents.y));
        if (r > 0.1f)
            resolvedRingRadius = r;
    }

    private void BuildRingFrameColliders()
    {
        Transform existing = transform.Find("RingSolidColliders");
        if (existing != null && existing.childCount > 0)
        {
            ringColliderContainer = existing;
            return;
        }

        if (existing == null)
        {
            var containerGO = new GameObject("RingSolidColliders");
            containerGO.transform.SetParent(transform, false);
            containerGO.transform.localPosition = Vector3.zero;
            containerGO.transform.localRotation = Quaternion.identity;
            containerGO.transform.localScale = Vector3.one;
            existing = containerGO.transform;
        }

        ringColliderContainer = existing;

        int segments = Mathf.Max(6, ringColliderSegments);
        float radius = Mathf.Max(0.2f, resolvedRingRadius);
        float circumference = 2f * Mathf.PI * radius;
        float segmentLength = (circumference / segments) * 1.25f;

        for (int i = 0; i < segments; i++)
        {
            float theta = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 pos = ringLocalCenter + new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0f) * radius;

            var seg = new GameObject("RingSegment_" + i);
            seg.transform.SetParent(ringColliderContainer, false);
            seg.transform.localPosition = pos;
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, theta * Mathf.Rad2Deg + 90f);
            seg.transform.localScale = Vector3.one;

            var box = seg.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = Vector3.zero;
            box.size = new Vector3(segmentLength, ringTubeThickness, ringTubeThickness * 1.35f);
        }

        BuildPedestalCollider();
    }

    private void BuildPedestalCollider()
    {
        float radius = Mathf.Max(0.2f, resolvedRingRadius);
        float thresholdY = ringLocalCenter.y - radius * 0.5f;

        foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null) continue;
            if (mr.transform == transform) continue;
            if (ringColliderContainer != null && mr.transform.IsChildOf(ringColliderContainer)) continue;
            if (IsSunLike(mr.transform.name)) continue;

            Vector3 localCenter = transform.InverseTransformPoint(mr.bounds.center);
            if (localCenter.y > thresholdY) continue;
            if (mr.GetComponent<Collider>() != null) continue;

            var box = mr.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = false;
            Vector3 localSize = mr.transform.InverseTransformVector(mr.bounds.size);
            box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
            box.center = mr.transform.InverseTransformPoint(mr.bounds.center);
        }
    }

    private void EnsureGateTriggerCollider()
    {
        foreach (var c in GetComponents<Collider>())
        {
            if (c != null && c.isTrigger)
                return;
        }

        var sphere = gameObject.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.center = ringLocalCenter;
        sphere.radius = Mathf.Max(0.5f, resolvedRingRadius * 0.85f);
    }

    // ------------------------------------------------------------------
    //  CENTER SUN COLLECTIBLE
    // ------------------------------------------------------------------

    private void EnsureCenterSunCollectible()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t == null || t == transform) continue;
            if (!IsSunLike(t.name)) continue;
            if (t.GetComponentInParent<CollectibleItem>() != null) continue;

            var col = t.GetComponent<Collider>();
            if (col == null)
            {
                var sphere = t.gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.center = Vector3.zero;
                sphere.radius = 0.9f;
            }
            else
            {
                col.isTrigger = true;
            }

            var item = t.gameObject.AddComponent<CollectibleItem>();
            item.faceCamera = false;
        }
    }

    private static bool IsSunLike(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        string n = name.ToLowerInvariant();
        return n.Contains("sun") || n.Contains("gunes") || n.Contains("güneş") || n.Contains("emblem");
    }

    // ------------------------------------------------------------------
    //  TRIGGER / PASS-THROUGH LAUNCH
    // ------------------------------------------------------------------

    void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        LaunchThroughRing(player);

        if (Time.time < nextTriggerTime) return;

        nextTriggerTime = Time.time + cooldown;
        flashTimer = 0.45f;

        ApplyTimedBoost(player);
        SpawnTricolorBurst(transform.position);
        GameAudioManager.PlaySfx(SoundId.BoostGate, 1f);
    }

    void OnTriggerStay(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        LaunchThroughRing(player);
    }

    private void LaunchThroughRing(PlayerController player)
    {
        if (Time.time < nextLaunchTime) return;
        nextLaunchTime = Time.time + launchCooldown;

        Vector3 passDir = transform.forward;
        if (passDir.sqrMagnitude < 0.0001f)
            passDir = Vector3.forward;

        Vector3 playerForward = player.transform.forward;
        if (Vector3.Dot(playerForward, passDir) < 0f)
            passDir = -passDir;

        Vector3 impulse = passDir * passThroughLaunchSpeed + Vector3.up * passThroughUpLift;
        player.ApplyKnockback(impulse, 0.09f);
    }

    // ------------------------------------------------------------------
    //  BOOST LOGIC
    // ------------------------------------------------------------------

    private void ApplyTimedBoost(PlayerController player)
    {
        if (!ActiveBoosts.TryGetValue(player, out BoostState state))
        {
            state = new BoostState
            {
                originalRunSpeed = player.runSpeed,
                expireTime = Time.time + boostDuration
            };
            ActiveBoosts[player] = state;
            player.runSpeed = state.originalRunSpeed + speedBonus;
            state.routine = player.StartCoroutine(RestoreSpeedRoutine(player, state));
        }
        else
        {
            state.expireTime = Time.time + boostDuration;
            player.runSpeed = state.originalRunSpeed + speedBonus;
        }
    }

    private static IEnumerator RestoreSpeedRoutine(PlayerController player, BoostState state)
    {
        while (player != null && Time.time < state.expireTime)
            yield return null;

        if (player != null)
            player.runSpeed = state.originalRunSpeed;

        ActiveBoosts.Remove(player);
    }

    private void SpawnTricolorBurst(Vector3 center)
    {
        Color[] palette =
        {
            new Color(0.95f, 0.14f, 0.18f, 1f), // Kırmızı (Sor)
            new Color(1.00f, 1.00f, 1.00f, 1f), // Beyaz (Spî)
            new Color(0.14f, 0.82f, 0.34f, 1f), // Yeşil (Kesk)
            new Color(1.00f, 0.84f, 0.16f, 1f)  // Altın Sarı (Zer)
        };

        var burstGO = new GameObject("NewrozGateBurst");
        burstGO.transform.position = center;
        var ps = burstGO.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.9f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 5.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
        main.gravityModifier = 0.25f;
        main.maxParticles = 40;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(palette[0], 0.0f),
                new GradientColorKey(palette[3], 0.33f),
                new GradientColorKey(palette[1], 0.66f),
                new GradientColorKey(palette[2], 1.0f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.4f;

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colOverLife.color = new ParticleSystem.MinMaxGradient(fade);

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        if (sparkParticleMaterial != null)
            rend.sharedMaterial = sparkParticleMaterial;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();
    }
}
