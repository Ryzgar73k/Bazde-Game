using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

/// <summary>
/// Level 12 (Newroz Finali) için ışıklı Kürdistan Güneş Çemberi (Boost Gate).
/// Oyuncu içinden geçtiğinde standart hız artışı, kırmızı-beyaz-yeşil-altın kıvılcım patlaması,
/// parlak ışık vurgusu ve zil sesi tetikler.
/// Çemberin dış kasnağı (16 segment) ve alt dikey direği katı (solid) collider'larla çevrilidir;
/// iç delik tamamen açıktır ve trigger yalnızca iç delikten geçilince tetiklenir.
/// </summary>
[Preserve]
public class NewrozBoostGate : MonoBehaviour
{
    public float speedBonus = 1.4f;
    public float boostDuration = 2.0f;
    public float cooldown = 0.65f;
    public Color gateGlowColor = new Color(1.0f, 0.82f, 0.18f);
    public Light gateLight;
    public Material sparkParticleMaterial;

    [Header("Ring Frame")]
    public float ringRadius = 1.70f;
    public float ringTubeThickness = 0.36f;
    public int ringColliderSegments = 16;

    [Header("Pass-Through Launch")]
    public float passThroughLaunchSpeed = 5.5f;
    public float passThroughUpLift = 1.05f;
    public float launchCooldown = 0.55f;

    private float nextTriggerTime;
    private float nextLaunchTime;
    private float baseLightIntensity = 2.8f;
    private float flashTimer;

    private Vector3 ringLocalCenter = new Vector3(0f, 3.0f, 0f);
    private Quaternion ringLocalRotation = Quaternion.identity;
    private float resolvedRingRadius = 1.52f;
    private float resolvedTubeDepth = 0.54f;
    private float pedestalBottomY = 0f;
    private float pedestalTopY = 1.45f;
    private bool isAngledHoop;
    private float angledLegHalfSpanX = 1.66f;
    private Transform ringColliderContainer;

    private static bool autoAttachRegistered;
    private static readonly Dictionary<PlayerController, BoostState> ActiveBoosts = new Dictionary<PlayerController, BoostState>();
    private static Material fallbackSparkMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        autoAttachRegistered = false;
        ActiveBoosts.Clear();
        fallbackSparkMaterial = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterAutoAttach()
    {
        if (autoAttachRegistered) return;
        autoAttachRegistered = true;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        AttachToAllHoopsInActiveScene();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToAllHoopsInActiveScene();
    }

    public static void AttachToAllHoopsInActiveScene()
    {
        MeshFilter[] filters = FindObjectsByType<MeshFilter>();
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter mf = filters[i];
            if (mf == null || mf.sharedMesh == null) continue;
            if (mf.sharedMesh.name.IndexOf("hoop", StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (mf.GetComponentInParent<NewrozBoostGate>() != null) continue;
            mf.gameObject.AddComponent<NewrozBoostGate>();
        }
    }

    private class BoostState
    {
        public float originalRunSpeed;
        public float expireTime;
        public Coroutine routine;
    }

    void Awake()
    {
        // Tüm yüzük kapılarında sahne override'larından bağımsız tutarlı, standart geçiş değerleri uygula.
        speedBonus = 1.4f;
        boostDuration = 2.0f;
        cooldown = 0.65f;
        passThroughLaunchSpeed = 5.5f;
        passThroughUpLift = 1.05f;
        launchCooldown = 0.55f;
        ringTubeThickness = Mathf.Clamp(ringTubeThickness, 0.28f, 0.42f);
        ringColliderSegments = Mathf.Max(16, ringColliderSegments);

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
        float outerRadius = Mathf.Max(0.4f, ringRadius);
        float tube = Mathf.Clamp(ringTubeThickness, 0.28f, 0.42f);
        resolvedRingRadius = Mathf.Max(0.25f, outerRadius - tube * 0.5f);
        resolvedTubeDepth = tube * 1.35f;
        ringLocalCenter = new Vector3(0f, 3.0f, 0f);
        ringLocalRotation = Quaternion.identity;
        pedestalBottomY = 0f;
        pedestalTopY = 1.45f;
        isAngledHoop = false;

        // Yerel MeshFilter.sharedMesh.bounds kullan (dünya AABB rotasyondan etkilenir; yerel bounds kesindir).
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null)
        {
            foreach (var childMf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (childMf == null || childMf.sharedMesh == null) continue;
                if (IsSunLike(childMf.transform.name)) continue;
                mf = childMf;
                break;
            }
        }

        if (mf == null || mf.sharedMesh == null) return;

        Bounds b = mf.sharedMesh.bounds;
        isAngledHoop = mf.sharedMesh.name.IndexOf("angled", StringComparison.OrdinalIgnoreCase) >= 0;

        if (isAngledHoop)
        {
            // KayKit hoop_angled_*: merkez (0, 3.00, 0), X ekseninde -39° eğimli çember + iki yan dikey ayak
            ringLocalCenter = new Vector3(b.center.x, 3.0f, b.center.z);
            ringLocalRotation = Quaternion.Euler(-39f, 0f, 0f);
            resolvedRingRadius = 1.58f;
            resolvedTubeDepth = Mathf.Max(0.46f, tube * 1.35f);
            angledLegHalfSpanX = Mathf.Max(1.2f, b.extents.x - 0.21f);
            pedestalBottomY = b.min.y;
            pedestalTopY = 3.0f;
            return;
        }

        if (b.extents.x > 0.2f)
            outerRadius = b.extents.x;

        // KayKit hoop_*: halka üstte, tek dikey direk altta
        resolvedRingRadius = Mathf.Max(0.25f, outerRadius - tube * 0.5f);
        resolvedTubeDepth = Mathf.Max(b.size.z * 0.72f, tube * 1.25f);
        ringLocalCenter = new Vector3(b.center.x, b.max.y - outerRadius, b.center.z);
        pedestalBottomY = b.min.y;
        pedestalTopY = b.max.y - outerRadius * 2f + 0.15f;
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

        // Halka segmentlerini merkez + eğim pivotu altında kur (hem düz hem eğimli hoop'a birebir oturur)
        var pivotGO = new GameObject("RingFramePivot");
        pivotGO.transform.SetParent(ringColliderContainer, false);
        pivotGO.transform.localPosition = ringLocalCenter;
        pivotGO.transform.localRotation = ringLocalRotation;
        pivotGO.transform.localScale = Vector3.one;

        int segments = Mathf.Max(12, ringColliderSegments);
        float radius = Mathf.Max(0.25f, resolvedRingRadius);
        float tube = Mathf.Clamp(ringTubeThickness, 0.28f, 0.42f);
        float circumference = 2f * Mathf.PI * radius;
        float segmentLength = (circumference / segments) * 1.18f;

        for (int i = 0; i < segments; i++)
        {
            float theta = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 pos = new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0f) * radius;

            var seg = new GameObject("RingSegment_" + i);
            seg.transform.SetParent(pivotGO.transform, false);
            seg.transform.localPosition = pos;
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, theta * Mathf.Rad2Deg + 90f);
            seg.transform.localScale = Vector3.one;

            var box = seg.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = Vector3.zero;
            box.size = new Vector3(segmentLength, tube, resolvedTubeDepth);
        }

        float stemHeight = pedestalTopY - pedestalBottomY;
        if (stemHeight > 0.15f)
        {
            if (isAngledHoop)
            {
                // Eğimli hoop'un sol ve sağ dikey ayakları için 2 katı collider
                float[] signs = { -1f, 1f };
                string[] names = { "RingLeg_L", "RingLeg_R" };
                for (int i = 0; i < 2; i++)
                {
                    var leg = new GameObject(names[i]);
                    leg.transform.SetParent(ringColliderContainer, false);
                    leg.transform.localPosition = new Vector3(
                        ringLocalCenter.x + signs[i] * angledLegHalfSpanX,
                        (pedestalBottomY + pedestalTopY) * 0.5f,
                        ringLocalCenter.z);
                    leg.transform.localRotation = Quaternion.identity;
                    leg.transform.localScale = Vector3.one;

                    var legBox = leg.AddComponent<BoxCollider>();
                    legBox.isTrigger = false;
                    legBox.center = Vector3.zero;
                    legBox.size = new Vector3(0.44f, stemHeight, 0.44f);
                }
            }
            else
            {
                var stem = new GameObject("RingPedestalCollider");
                stem.transform.SetParent(ringColliderContainer, false);
                stem.transform.localPosition = new Vector3(ringLocalCenter.x, (pedestalBottomY + pedestalTopY) * 0.5f, ringLocalCenter.z);
                stem.transform.localRotation = Quaternion.identity;
                stem.transform.localScale = Vector3.one;

                var stemBox = stem.AddComponent<BoxCollider>();
                stemBox.isTrigger = false;
                stemBox.center = Vector3.zero;
                stemBox.size = new Vector3(0.48f, stemHeight, 0.48f);
            }
        }
    }

    private void EnsureGateTriggerCollider()
    {
        float tube = Mathf.Clamp(ringTubeThickness, 0.28f, 0.42f);
        float innerHoleDiam = Mathf.Max(1.1f, (resolvedRingRadius - tube * 0.55f) * 1.75f);

        if (isAngledHoop)
        {
            // Eğimli hoop için trigger'ı halka eğimine hizalı çocuk nesneye koy;
            // kök üzerindeki kinematik Rigidbody tüm trigger olaylarını bu bileşene iletir.
            foreach (var c in GetComponents<Collider>())
                if (c != null && c.isTrigger) c.enabled = false;

            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            Transform trigT = transform.Find("RingHoleTrigger");
            GameObject trigGO = trigT != null ? trigT.gameObject : new GameObject("RingHoleTrigger");
            trigGO.transform.SetParent(transform, false);
            trigGO.transform.localPosition = ringLocalCenter;
            trigGO.transform.localRotation = ringLocalRotation;
            trigGO.transform.localScale = Vector3.one;

            var trigBox = trigGO.GetComponent<BoxCollider>();
            if (trigBox == null) trigBox = trigGO.AddComponent<BoxCollider>();
            trigBox.isTrigger = true;
            trigBox.center = Vector3.zero;
            trigBox.size = new Vector3(innerHoleDiam, innerHoleDiam, 0.52f);
            return;
        }

        BoxCollider box = null;
        foreach (var c in GetComponents<Collider>())
        {
            if (c == null) continue;
            if (c is BoxCollider existingBox && box == null)
            {
                box = existingBox;
                continue;
            }
            if (c.isTrigger)
                c.enabled = false;
        }

        if (box == null)
            box = gameObject.AddComponent<BoxCollider>();

        box.isTrigger = true;
        box.center = ringLocalCenter;
        box.size = new Vector3(innerHoleDiam, innerHoleDiam, 0.48f);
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
        SpawnTricolorBurst(transform.TransformPoint(ringLocalCenter));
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

        Vector3 ringWorldCenter = transform.TransformPoint(ringLocalCenter);
        Vector3 toRing = ringWorldCenter - player.transform.position;
        toRing.y = 0f;
        Vector3 refDir = toRing.sqrMagnitude > 0.04f ? toRing : player.transform.forward;
        if (Vector3.Dot(refDir, passDir) < 0f)
            passDir = -passDir;

        Vector3 impulse = passDir * passThroughLaunchSpeed + Vector3.up * passThroughUpLift;
        player.ApplyKnockback(impulse, 0.10f);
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
        rend.sharedMaterial = sparkParticleMaterial != null ? sparkParticleMaterial : GetOrCreateSparkMaterial();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();
    }

    private static Material GetOrCreateSparkMaterial()
    {
        if (fallbackSparkMaterial != null) return fallbackSparkMaterial;

        // Build-safe: Resources altindaki URP Particles/Unlit materyalini veya Sprites/Default'u klonla
        Material template = Resources.Load<Material>("Prefabs/WaterSplashParticle");
        Shader s = template != null
            ? template.shader
            : (Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));

        fallbackSparkMaterial = template != null ? new Material(template) : new Material(s);
        fallbackSparkMaterial.name = "NewrozGateSparkRuntimeMat";
        if (fallbackSparkMaterial.HasProperty("_BaseColor")) fallbackSparkMaterial.SetColor("_BaseColor", Color.white);
        if (fallbackSparkMaterial.HasProperty("_Color")) fallbackSparkMaterial.SetColor("_Color", Color.white);

        // Yumuşak yuvarlak parlama dokusu üret (pembe/kare parçacık görünmesin)
        const int sz = 32;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - dist);
                a *= a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        if (fallbackSparkMaterial.HasProperty("_BaseMap")) fallbackSparkMaterial.SetTexture("_BaseMap", tex);
        if (fallbackSparkMaterial.HasProperty("_MainTex")) fallbackSparkMaterial.SetTexture("_MainTex", tex);
        return fallbackSparkMaterial;
    }
}
