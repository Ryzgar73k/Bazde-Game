using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level 10 (Newroz Finali) için ışıklı Kürdistan Güneş Çemberi (Boost Gate).
/// Oyuncu içinden geçtiğinde geçici keyifli hız artışı, kırmızı-beyaz-yeşil-altın kıvılcım patlaması,
/// parlak ışık vurgusu ve hoş bir zil sesi tetikler.
/// </summary>
public class NewrozBoostGate : MonoBehaviour
{
    public float speedBonus = 1.85f;
    public float boostDuration = 2.3f;
    public float cooldown = 1.4f;
    public Color gateGlowColor = new Color(1.0f, 0.82f, 0.18f);
    public Light gateLight;
    public Material sparkParticleMaterial;

    private float nextTriggerTime;
    private float baseLightIntensity = 2.8f;
    private float flashTimer;

    private static readonly Dictionary<PlayerController, BoostState> ActiveBoosts = new Dictionary<PlayerController, BoostState>();

    private class BoostState
    {
        public float originalRunSpeed;
        public float expireTime;
        public Coroutine routine;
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

    void OnTriggerEnter(Collider other)
    {
        if (Time.time < nextTriggerTime) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        nextTriggerTime = Time.time + cooldown;
        flashTimer = 0.45f;

        ApplyTimedBoost(player);
        SpawnTricolorBurst(transform.position);
        ProceduralGameAudio.Play(null, ProceduralGameAudio.RespawnChimeClip, 0.55f, 0.08f);
    }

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
