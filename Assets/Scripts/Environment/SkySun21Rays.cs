using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Gökyüzünde Directional Light (güneş) yönünde konumlanan, kamerayı takip eden
/// ve hafifçe dönen 21 ışınlı (21 çizgili) altın güneş figürü.
/// Prefab (SkySun_21Rays.prefab) olarak sahnelere yerleştirilir; kalıcı materyal ve PNG ile sıfır yükle çalışır.
/// </summary>
public class SkySun21Rays : MonoBehaviour
{
    [Header("Konum ve Boyut")]
    [Tooltip("Kameradan uzaklık (farClipPlane 650m içinde kalmalıdır)")]
    public float skyDistance = 460f;
    [Tooltip("Gökyüzündeki güneşin dünya ölçeği")]
    public float sunScale = 128f;
    [Tooltip("Güneşin kendi ekseninde yavaş dönüş hızı (derece/sn)")]
    public float slowSpinSpeed = 4.5f;
    [Tooltip("Güneş ışığının açısı çok alçak veya yüksekse minimum yükseklik açısı")]
    public float minElevationDegrees = 18f;

    [Header("Prefab Materyali (Opsiyonel)")]
    public Material sunMaterialOverride;

    private static Texture2D cachedSunTexture;
    private static Material cachedSunMaterial;

    private Transform quadTransform;
    private Vector3 sunDirection;
    private float spinAngle;

    public static SkySun21Rays EnsureInScene(Transform parent)
    {
        var existing = FindAnyObjectByType<SkySun21Rays>();
        if (existing != null) return existing;

        var go = new GameObject("SkySun_21Rays");
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go.AddComponent<SkySun21Rays>();
    }

    void Start()
    {
        ResolveSunDirection();
        EnsureSunQuad();
        UpdatePlacement(0f);
    }

    void LateUpdate()
    {
        UpdatePlacement(Time.deltaTime);
    }

    private void ResolveSunDirection()
    {
        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    sun = lights[i];
                    break;
                }
            }
        }

        if (sun != null)
            sunDirection = -sun.transform.forward.normalized;
        else
            sunDirection = new Vector3(0.35f, 0.45f, 0.82f).normalized;

        // Güneşin ufkun altında kalmamasını sağla
        float minSin = Mathf.Sin(minElevationDegrees * Mathf.Deg2Rad);
        if (sunDirection.y < minSin)
        {
            Vector2 horiz = new Vector2(sunDirection.x, sunDirection.z);
            if (horiz.sqrMagnitude < 0.0001f) horiz = Vector2.up;
            horiz.Normalize();
            float cos = Mathf.Sqrt(Mathf.Max(0.01f, 1f - minSin * minSin));
            sunDirection = new Vector3(horiz.x * cos, minSin, horiz.y * cos).normalized;
        }
    }

    private void EnsureSunQuad()
    {
        if (quadTransform != null) return;

        Transform existing = transform.Find("Sun21RaysQuad");
        if (existing != null)
        {
            quadTransform = existing;
            quadTransform.localPosition = Vector3.zero;
            quadTransform.localScale = Vector3.one * sunScale;
            var existingMr = quadTransform.GetComponent<MeshRenderer>();
            if (existingMr != null && existingMr.sharedMaterial == null)
                existingMr.sharedMaterial = sunMaterialOverride != null ? sunMaterialOverride : GetOrCreateSunMaterial();
            return;
        }

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Sun21RaysQuad";
        quad.transform.SetParent(transform, false);
        quad.transform.localPosition = Vector3.zero;
        quad.transform.localScale = Vector3.one * sunScale;

        var col = quad.GetComponent<Collider>();
        if (col != null) Destroy(col);

        var mr = quad.GetComponent<MeshRenderer>();
        mr.sharedMaterial = sunMaterialOverride != null ? sunMaterialOverride : GetOrCreateSunMaterial();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        quadTransform = quad.transform;
    }

    private void UpdatePlacement(float dt)
    {
        if (quadTransform == null) return;

        Camera cam = Camera.main;
        Vector3 origin = cam != null ? cam.transform.position : Vector3.zero;

        float dist = skyDistance;
        if (cam != null && dist > cam.farClipPlane * 0.86f)
            dist = cam.farClipPlane * 0.86f;

        transform.position = origin + sunDirection * dist;

        spinAngle = Mathf.Repeat(spinAngle + slowSpinSpeed * dt, 360f);
        Quaternion faceCam = Quaternion.LookRotation(sunDirection, Vector3.up);
        quadTransform.rotation = faceCam * Quaternion.Euler(0f, 0f, spinAngle);
    }

    private static Material GetOrCreateSunMaterial()
    {
        if (cachedSunMaterial != null) return cachedSunMaterial;

        if (cachedSunTexture == null)
        {
            cachedSunTexture = Resources.Load<Texture2D>("Textures/SkySun21Rays");
            if (cachedSunTexture == null)
                cachedSunTexture = Generate21RaySunTexture(512);
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Sprites/Default");

        cachedSunMaterial = new Material(shader);
        if (cachedSunMaterial.HasProperty("_BaseMap"))
            cachedSunMaterial.SetTexture("_BaseMap", cachedSunTexture);
        if (cachedSunMaterial.HasProperty("_MainTex"))
            cachedSunMaterial.SetTexture("_MainTex", cachedSunTexture);
        if (cachedSunMaterial.HasProperty("_BaseColor"))
            cachedSunMaterial.SetColor("_BaseColor", Color.white);
        if (cachedSunMaterial.HasProperty("_Surface"))
            cachedSunMaterial.SetFloat("_Surface", 1f);
        if (cachedSunMaterial.HasProperty("_Blend"))
            cachedSunMaterial.SetFloat("_Blend", 0f);
        if (cachedSunMaterial.HasProperty("_ZWrite"))
            cachedSunMaterial.SetFloat("_ZWrite", 0f);
        if (cachedSunMaterial.HasProperty("_SrcBlend"))
            cachedSunMaterial.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (cachedSunMaterial.HasProperty("_DstBlend"))
            cachedSunMaterial.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);

        cachedSunMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        cachedSunMaterial.renderQueue = (int)RenderQueue.Transparent - 50;
        return cachedSunMaterial;
    }

    private static Texture2D Generate21RaySunTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Tex_SkySun_21Rays",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        const int rayCount = 21;
        const float innerRadius = 0.255f;
        const float outerRadius = 0.56f;
        const float edgeSoftness = 0.008f;

        Color coreGold = new Color(1.0f, 0.87f, 0.14f, 1f);
        Color rayGold = new Color(1.0f, 0.76f, 0.05f, 1f);
        Color glowColor = new Color(1.0f, 0.86f, 0.35f, 1f);

        float half = (size - 1) * 0.5f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float ny = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float angle = Mathf.Atan2(ny, nx);

                float sector = (angle + Mathf.PI) / (2f * Mathf.PI) * rayCount;
                float frac = sector - Mathf.Floor(sector);
                float tri = 1f - Mathf.Abs(frac * 2f - 1f);
                float rayTipR = Mathf.Lerp(innerRadius, outerRadius, tri);

                float sunMask = 1f - Mathf.SmoothStep(rayTipR - edgeSoftness, rayTipR + edgeSoftness, r);
                float halo = Mathf.Pow(Mathf.Clamp01(1f - r / 0.96f), 2.8f) * 0.42f;
                float gradT = Mathf.Clamp01((r - innerRadius * 0.4f) / (outerRadius - innerRadius * 0.4f));
                Color sunCol = Color.Lerp(coreGold, rayGold, gradT);

                float finalAlpha = Mathf.Clamp01(Mathf.Max(sunMask, halo));
                Color finalCol = Color.Lerp(glowColor, sunCol, sunMask);
                finalCol.a = finalAlpha;

                pixels[y * size + x] = finalCol;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(true, true);
        return tex;
    }
}
