using System.Collections;
using UnityEngine;

/// <summary>
/// Level 10 Büyük Newroz Finali: Zirve meydanına ulaşıldığında (veya zafer tetiklendiğinde)
/// karanlık Zagros gökyüzünde Kürdistan bayrağı renklerinde (Kırmızı, Beyaz, Yeşil, Altın Sarı)
/// sürekli kutlama havai fişekleri ve altın Newroz kıvılcımları fırlatır.
/// </summary>
public class NewrozFireworksFinale : MonoBehaviour
{
    public Vector3 launchAreaCenterOffset = new Vector3(0f, 9.5f, 3.0f);
    public Vector3 launchAreaExtents = new Vector3(9.0f, 3.2f, 5.0f);
    public float burstInterval = 0.72f;
    public Material sparkParticleMaterial;
    public bool startOnTriggerEnter = true;

    private bool finaleActive;
    private LevelGoal linkedGoal;

    private static readonly Color[] KurdistanPalette =
    {
        new Color(0.96f, 0.14f, 0.18f, 1f), // Kırmızı (Sor)
        new Color(1.00f, 1.00f, 1.00f, 1f), // Beyaz (Spî)
        new Color(0.14f, 0.84f, 0.34f, 1f), // Yeşil (Kesk)
        new Color(1.00f, 0.84f, 0.14f, 1f)  // Altın Güneş Sarısı (Zer)
    };

    void Start()
    {
        linkedGoal = Object.FindAnyObjectByType<LevelGoal>();
        SpawnAmbientNewrozEmbers();
    }

    void Update()
    {
        if (!finaleActive && linkedGoal != null && linkedGoal.IsFinished)
            StartFinale();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!startOnTriggerEnter || finaleActive) return;
        if (other.GetComponentInParent<PlayerController>() != null)
            StartFinale();
    }

    public void StartFinale()
    {
        if (finaleActive) return;
        finaleActive = true;
        StartCoroutine(FireworksLoop());
    }

    private IEnumerator FireworksLoop()
    {
        // Açılışta 4 renkten eşzamanlı büyük salvo!
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = transform.position + launchAreaCenterOffset + new Vector3((i - 1.5f) * 4.2f, (i % 2) * 2.2f, 1.5f);
            SpawnFireworkBurst(p, KurdistanPalette[i], 58);
            yield return new WaitForSeconds(0.18f);
        }

        int idx = 0;
        while (true)
        {
            Vector3 randOffset = new Vector3(
                Random.Range(-launchAreaExtents.x, launchAreaExtents.x),
                Random.Range(-launchAreaExtents.y * 0.4f, launchAreaExtents.y),
                Random.Range(-launchAreaExtents.z, launchAreaExtents.z));
            Color c = KurdistanPalette[idx % KurdistanPalette.Length];
            idx++;
            SpawnFireworkBurst(transform.position + launchAreaCenterOffset + randOffset, c, 52);
            yield return new WaitForSeconds(burstInterval);
        }
    }

    private void SpawnFireworkBurst(Vector3 pos, Color color, int count)
    {
        var go = new GameObject("NewrozFirework");
        go.transform.position = pos;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1.6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
        main.gravityModifier = 0.42f;
        main.maxParticles = count + 12;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.35f));

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.65f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.95f, 0.6f), new GradientAlphaKey(0f, 1f) });
        colOverLife.color = new ParticleSystem.MinMaxGradient(fade);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        if (sparkParticleMaterial != null)
            rend.sharedMaterial = sparkParticleMaterial;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();

        // Kısa gökyüzü ışık parlaması
        var flash = go.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = color;
        flash.range = 24f;
        flash.intensity = 6.5f;
        StartCoroutine(FadeLight(flash, 0.55f));

        GameAudioManager.PlaySfx(SoundId.FireworksPop, 0.85f);
    }

    private IEnumerator FadeLight(Light l, float duration)
    {
        float start = l != null ? l.intensity : 0f;
        float t = 0f;
        while (l != null && t < duration)
        {
            t += Time.deltaTime;
            l.intensity = Mathf.Lerp(start, 0f, t / duration);
            yield return null;
        }
        if (l != null) l.enabled = false;
    }

    private void SpawnAmbientNewrozEmbers()
    {
        var emberGO = new GameObject("AmbientNewrozEmbers");
        emberGO.transform.SetParent(transform, false);
        emberGO.transform.localPosition = new Vector3(0f, 0.4f, 0f);

        var ps = emberGO.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 4f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.maxParticles = 45;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.84f, 0.18f, 0.85f),
            new Color(1.0f, 0.42f, 0.12f, 0.85f));

        var emission = ps.emission;
        emission.rateOverTime = 10f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(11f, 0.5f, 11f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        if (sparkParticleMaterial != null)
            rend.sharedMaterial = sparkParticleMaterial;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        ps.Play();
    }
}
