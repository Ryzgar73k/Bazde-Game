using UnityEngine;

/// <summary>
/// Labirent bolumlerinde oyuncunun ileriyi gormesini zorlastiran atmosfer sisi.
///
/// Mesafeye bagli calisir, yukseklige degil: kurs yukari ciktigi icin sabit
/// yukseklik referansli sis en tepede kor ederdi. Burada sis karakterin
/// etrafindaki net yaricapin disinda kalinlasir; nerede durursaniz durun
/// ayni sekilde calisir.
///
/// Gorsel dil:
///  - Net yaricap (clearRadius): yakin geometri okunur kalir.
///  - Gorunurluk yaricapi (viewRadius): bu mesafeden sonra sis iyice koyulasir.
///  - Iki katmanli, yavas kayan gurultu: sis banka banka gorunur, duz perde degil.
///  - Gunes'e bakinca sisin ici aydinlanir (in-scattering).
///
/// Sis, URP tam ekran pass'i ile cizilir (Bazde/AtmosphericFog + Atmosfer Sisi
/// renderer feature). Degerler global shader degiskenleri uzerinden surulur.
/// </summary>
public class LabyrinthFog : MonoBehaviour
{
    [Header("Gorunum")]
    public Color fogColor = new Color(0.56f, 0.58f, 0.62f, 1f);

    [Tooltip("Sisin gucu. 0 = sis yok.")]
    [Range(0f, 1f)] public float strength = 1f;

    [Tooltip("Yogunluk. Buyudukce gorunurluk yaricapindan sonra daha hizli koyulasir.")]
    public float fogDensity = 0.055f;

    [Header("Yaricap")]
    [Tooltip("Karakterin etrafinda tamamen net kalan yaricap (metre).")]
    public float clearRadius = 7f;

    [Tooltip("Sisin tam gucune ulastigi yaricap (metre). Dar tutmak bolumu zorlastirir.")]
    public float viewRadius = 30f;

    [Tooltip("Kameranin ustunde kalan yuksekligin sisi ne kadar inceltmesi. Yukan baktiginda gokyuzu beyaz perde olmaz.")]
    public float upTaper = 0.10f;

    [Tooltip("Gurultu kirilmasi. 0 = duz perde, 1 = belirgin sis bankalari.")]
    [Range(0f, 1f)] public float noiseStrength = 0.85f;

    [Tooltip("Isiga dogru bakinca sisin aydinlanma miktari.")]
    public float sunBoost = 0.45f;

    [Header("Uzak Mesafe (RenderSettings)")]
    [Tooltip("Arka plani siluetleyen hafif mesafe sisi. Ana etki tam ekran pass'ten gelir.")]
    public float distanceFogDensity = 0.004f;

    [Header("Gecis")]
    [Tooltip("Sahne acilisinda sisten hedef gucune gecis suresi (saniye).")]
    public float blendDuration = 1.5f;

    private float blendTimer;
    private bool applied;
    private bool previousFog;
    private Color previousFogColor;
    private float previousFogDensity;

    const string AmountId = "_BazdeFogAmount";

    void Awake()
    {
        // Onceki sahnenin ayarlarini sakla, cikista geri koy.
        previousFog = RenderSettings.fog;
        previousFogColor = RenderSettings.fogColor;
        previousFogDensity = RenderSettings.fogDensity;

        blendTimer = 0f;
        applied = false;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = distanceFogDensity;

        Shader.SetGlobalFloat(AmountId, 0f);
        PushGlobals();
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat(AmountId, 0f);
        RenderSettings.fog = previousFog;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogDensity = previousFogDensity;
    }

    void PushGlobals()
    {
        Shader.SetGlobalColor("_BazdeFogColor", fogColor);
        Shader.SetGlobalFloat("_BazdeFogDensity", fogDensity);
        Shader.SetGlobalFloat("_BazdeFogNear", clearRadius);
        Shader.SetGlobalFloat("_BazdeFogRadius", Mathf.Max(viewRadius, clearRadius + 1f));
        Shader.SetGlobalFloat("_BazdeFogUpTaper", upTaper);
        Shader.SetGlobalFloat("_BazdeFogNoise", noiseStrength);
        Shader.SetGlobalFloat("_BazdeFogSunBoost", sunBoost);
    }

    void Update()
    {
        PushGlobals();

        if (blendDuration <= 0f)
        {
            Shader.SetGlobalFloat(AmountId, strength);
            applied = true;
            return;
        }

        if (!applied)
        {
            blendTimer += Time.deltaTime;
            float t = Mathf.Clamp01(blendTimer / blendDuration);
            float eased = t * t * (3f - 2f * t);
            Shader.SetGlobalFloat(AmountId, strength * eased);
            if (t >= 1f) applied = true;
        }
        else
        {
            Shader.SetGlobalFloat(AmountId, strength);
        }
    }

    void OnValidate()
    {
        if (Application.isPlaying)
        {
            PushGlobals();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
        }
    }
}
