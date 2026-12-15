using UnityEngine;

/// <summary>
/// KayKit konveyör platformları üzerinde yürüyen oyuncuyu bant yönünde
/// sabit ve pürüzsüz bir hızla iten/çeken ve iç bant dokusunu (threads)
/// itme yönü + hızına göre gerçek koşu bandı gibi kaydırıp renklendiren bileşen.
/// </summary>
public class ConveyorBelt : MonoBehaviour
{
    [Tooltip("Bant yönündeki itme hızı (m/sn). Pozitif = ileri, Negatif = geri/yavaşlatan.")]
    public float speed = 2.8f;

    [Tooltip("Yerel eksen yönü (varsayılan +Z)")]
    public Vector3 localDirection = Vector3.forward;

    [Header("Görsel Bant Animasyonu")]
    [Tooltip("KayKit threads submesh'inde 1 metre bant uzunluğuna karşılık gelen UV mesafesi")]
    public float uvPerMeter = 0.20f;

    [Tooltip("İleri iten (hızlandıran) bant ok rengi")]
    public Color forwardBeltTint = new Color(0.42f, 1.0f, 0.52f, 1f);

    [Tooltip("Geri iten (yavaşlatan) bant ok rengi")]
    public Color reverseBeltTint = new Color(1.0f, 0.34f, 0.32f, 1f);

    [Tooltip("Yana kaydıran (drift) bant ok rengi")]
    public Color sidewaysBeltTint = new Color(1.0f, 0.84f, 0.28f, 1f);

    [Range(0f, 1.5f)]
    public float emissionStrength = 0.26f;

    private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");
    private static readonly int MainTexStId = Shader.PropertyToID("_MainTex_ST");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MeshRenderer beltRenderer;
    private int beltMaterialIndex = -1;
    private Material beltMaterialInstance;
    private float uvOffsetY;
    private float tilingY = 1f;
    private float lastAppliedSpeed = float.NaN;
    private Vector3 lastAppliedDir;

    public Vector3 WorldVelocity
    {
        get
        {
            Vector3 dir = transform.TransformDirection(localDirection);
            dir.y = 0f;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized * speed : Vector3.zero;
        }
    }

    void Awake()
    {
        CacheBeltMaterial();
        ApplyDirectionVisuals();
    }

    void Update()
    {
        if (beltMaterialInstance == null) return;

        if (!Mathf.Approximately(speed, lastAppliedSpeed) || localDirection != lastAppliedDir)
            ApplyDirectionVisuals();

        float effectiveSpeed = GetSignedVisualSpeed();
        if (Mathf.Abs(effectiveSpeed) < 0.001f) return;

        // KayKit top yüzeyinde +Z boyunca V koordinatı -uvPerMeter/m azalır:
        // sampledV = meshV * tilingY + offsetY => sabit doku noktası için offsetY += uvPerMeter * v * tilingY * dt
        uvOffsetY = Mathf.Repeat(uvOffsetY + uvPerMeter * effectiveSpeed * tilingY * Time.deltaTime, 1f);

        Vector4 st = new Vector4(1f, tilingY, 0f, uvOffsetY);
        if (beltMaterialInstance.HasProperty(BaseMapStId))
            beltMaterialInstance.SetVector(BaseMapStId, st);
        if (beltMaterialInstance.HasProperty(MainTexStId))
            beltMaterialInstance.SetVector(MainTexStId, st);
    }

    void OnDestroy()
    {
        if (beltMaterialInstance != null)
            Destroy(beltMaterialInstance);
    }

    private void CacheBeltMaterial()
    {
        beltRenderer = GetComponentInChildren<MeshRenderer>();
        if (beltRenderer == null) return;

        Material[] sharedMats = beltRenderer.sharedMaterials;
        if (sharedMats == null || sharedMats.Length == 0) return;

        // KayKit konveyörlerde 2. materyal ("threads") sadece siyah-beyaz üçgenli iç banttır.
        for (int i = 0; i < sharedMats.Length; i++)
        {
            if (sharedMats[i] != null && sharedMats[i].name.IndexOf("thread", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                beltMaterialIndex = i;
                break;
            }
        }

        if (beltMaterialIndex < 0 && sharedMats.Length >= 2 && sharedMats[1] != null)
            beltMaterialIndex = 1;

        if (beltMaterialIndex < 0) return;

        // Yalnızca bu konveyörün iç bant materyalini kopyala ki her bant kendi hız ve rengiyle aksın.
        Material[] mats = beltRenderer.materials;
        beltMaterialInstance = mats[beltMaterialIndex];
    }

    private void ApplyDirectionVisuals()
    {
        lastAppliedSpeed = speed;
        lastAppliedDir = localDirection;

        if (beltMaterialInstance == null) return;

        bool isSideways = Mathf.Abs(localDirection.x) > Mathf.Abs(localDirection.z) + 0.05f;
        float signedSpeed = GetSignedVisualSpeed();

        // KayKit threads.png okları +V yönüne bakar, mesh top yüzeyinde ise dV/dz = -0.20 (ters).
        // Bu yüzden yerel +Z itişinde okların +Z'ye bakması için tilingY = -1,
        // yerel -Z itişinde okların -Z'ye bakması için tilingY = +1 olmalıdır.
        tilingY = signedSpeed >= 0f ? -1f : 1f;

        Color tint = isSideways
            ? sidewaysBeltTint
            : (speed >= 0f ? forwardBeltTint : reverseBeltTint);

        if (beltMaterialInstance.HasProperty(BaseColorId))
            beltMaterialInstance.SetColor(BaseColorId, tint);
        else if (beltMaterialInstance.HasProperty(ColorId))
            beltMaterialInstance.SetColor(ColorId, tint);

        if (beltMaterialInstance.HasProperty(EmissionColorId))
        {
            beltMaterialInstance.EnableKeyword("_EMISSION");
            beltMaterialInstance.SetColor(EmissionColorId, tint * emissionStrength);
        }

        Vector4 st = new Vector4(1f, tilingY, 0f, uvOffsetY);
        if (beltMaterialInstance.HasProperty(BaseMapStId))
            beltMaterialInstance.SetVector(BaseMapStId, st);
        if (beltMaterialInstance.HasProperty(MainTexStId))
            beltMaterialInstance.SetVector(MainTexStId, st);
    }

    private float GetSignedVisualSpeed()
    {
        Vector3 dir = localDirection.sqrMagnitude > 0.0001f ? localDirection.normalized : Vector3.forward;
        bool isSideways = Mathf.Abs(dir.x) > Mathf.Abs(dir.z) + 0.05f;
        float axisSign = isSideways ? Mathf.Sign(dir.x) : Mathf.Sign(dir.z);
        return speed * axisSign;
    }
}
