using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

/// <summary>
/// KayKit konveyör platformları üzerinde yürüyen oyuncuyu bant yönünde
/// sabit ve pürüzsüz bir hızla iten/çeken; iç bant dokusunu (threads) temiz
/// siyah-beyaz kaydırıp dış çerçeve rengini doğrudan orijinal KayKit renk mesh'ine
/// (yeşil = hızlandıran, kırmızı = geri iten, sarı = yana kaydıran) çeviren bileşen.
/// </summary>
[Preserve]
public class ConveyorBelt : MonoBehaviour
{
    [Tooltip("Bant yönündeki itme hızı (m/sn). Pozitif = ileri, Negatif = geri/yavaşlatan.")]
    public float speed = 2.8f;

    [Tooltip("Yerel eksen yönü (varsayılan +Z)")]
    public Vector3 localDirection = Vector3.forward;

    [Header("Görsel Bant Animasyonu")]
    [Tooltip("KayKit threads submesh'inde 1 metre bant uzunluğuna karşılık gelen UV mesafesi")]
    public float uvPerMeter = 0.20f;

    [Header("Kenar Collider Kırpma")]
    public bool trimEdgeCollider = true;
    public float edgeTrimLength = 0.58f;
    public float edgeTrimWidth = 0.24f;

    private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");
    private static readonly int MainTexStId = Shader.PropertyToID("_MainTex_ST");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private static ConveyorMeshPalette meshPalette;
    private static bool meshPaletteLoaded;
    private static string cachedRouteScene;
    private static CourseCameraRoute cachedRoute;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        meshPalette = null;
        meshPaletteLoaded = false;
        cachedRouteScene = null;
        cachedRoute = null;
    }

    private MeshRenderer beltRenderer;
    private MeshFilter frameMeshFilter;
    private int beltMaterialIndex = -1;
    private Material beltMaterialInstance;
    private float uvOffsetY;
    private float tilingY = 1f;
    private float lastAppliedSpeed = float.NaN;
    private Vector3 lastAppliedDir;
    private string lastAppliedColorKey;
    private bool edgeColliderTrimmed;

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
        CacheFrameMeshFilter();
        TrimEdgeCollider();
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
            if (sharedMats[i] != null && sharedMats[i].name.IndexOf("thread", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                beltMaterialIndex = i;
                break;
            }
        }

        if (beltMaterialIndex < 0 && sharedMats.Length >= 2 && sharedMats[1] != null)
            beltMaterialIndex = 1;

        if (beltMaterialIndex < 0) return;

        // Yalnızca bu konveyörün iç bant materyalini kopyala ki her bant kendi hızıyla aksın.
        Material[] mats = beltRenderer.materials;
        beltMaterialInstance = mats[beltMaterialIndex];
    }

    private void CacheFrameMeshFilter()
    {
        if (beltRenderer != null)
            frameMeshFilter = beltRenderer.GetComponent<MeshFilter>();

        if (frameMeshFilter == null)
            frameMeshFilter = GetComponentInChildren<MeshFilter>(true);
    }

    private void TrimEdgeCollider()
    {
        if (!trimEdgeCollider || edgeColliderTrimmed) return;

        BoxCollider[] colliders = GetComponentsInChildren<BoxCollider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            BoxCollider box = colliders[i];
            if (box == null || box.isTrigger) continue;

            Vector3 size = box.size;
            size.z = Mathf.Max(1.0f, size.z - edgeTrimLength);
            size.x = Mathf.Max(0.8f, size.x - edgeTrimWidth);
            box.size = size;

            edgeColliderTrimmed = true;
            break;
        }
    }

    private void ApplyDirectionVisuals()
    {
        lastAppliedSpeed = speed;
        lastAppliedDir = localDirection;

        // 1) Dış KayKit çerçeve rengini gerçek renkli mesh ile değiştir (kırmızı overlay yok!)
        string targetColor = ResolveFrameColorKey();
        if (targetColor != lastAppliedColorKey)
        {
            ApplyFrameColorMesh(targetColor);
            lastAppliedColorKey = targetColor;
        }

        if (beltMaterialInstance == null) return;

        // 2) İç bant (threads) tamamen temiz siyah-beyaz kalır; sadece ok yönü + akış ayarlanır.
        float signedSpeed = GetSignedVisualSpeed();
        tilingY = signedSpeed >= 0f ? -1f : 1f;

        if (beltMaterialInstance.HasProperty(BaseColorId))
            beltMaterialInstance.SetColor(BaseColorId, Color.white);
        else if (beltMaterialInstance.HasProperty(ColorId))
            beltMaterialInstance.SetColor(ColorId, Color.white);

        if (beltMaterialInstance.HasProperty(EmissionColorId))
        {
            beltMaterialInstance.DisableKeyword("_EMISSION");
            beltMaterialInstance.SetColor(EmissionColorId, Color.black);
        }

        Vector4 st = new Vector4(1f, tilingY, 0f, uvOffsetY);
        if (beltMaterialInstance.HasProperty(BaseMapStId))
            beltMaterialInstance.SetVector(BaseMapStId, st);
        if (beltMaterialInstance.HasProperty(MainTexStId))
            beltMaterialInstance.SetVector(MainTexStId, st);
    }

    private string ResolveFrameColorKey()
    {
        // Oyunda yana iten bant yok: parkur yönüne göre ileri itenler her zaman YEŞİL,
        // geri iten/yavaşlatanlar her zaman KIRMIZI olur.
        Vector3 wv = WorldVelocity;
        if (wv.sqrMagnitude > 0.0001f)
        {
            string sceneName = gameObject.scene.name;
            if (cachedRoute == null || cachedRouteScene != sceneName)
            {
                cachedRouteScene = sceneName;
                cachedRoute = new CourseCameraRoute(sceneName, null);
            }

            if (cachedRoute != null && cachedRoute.TryHeading(transform.position, out float yaw))
            {
                Vector3 courseFwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                return Vector3.Dot(wv.normalized, courseFwd) < 0f ? "red" : "green";
            }
        }

        return GetSignedVisualSpeed() < 0f ? "red" : "green";
    }

    private void ApplyFrameColorMesh(string targetColor)
    {
        if (frameMeshFilter == null || frameMeshFilter.sharedMesh == null) return;

        if (!meshPaletteLoaded)
        {
            meshPalette = Resources.Load<ConveyorMeshPalette>("ConveyorMeshPalette");
            meshPaletteLoaded = true;
        }
        if (meshPalette == null) return;

        Mesh replacement = meshPalette.FindMesh(frameMeshFilter.sharedMesh.name, targetColor);
        if (replacement != null && frameMeshFilter.sharedMesh != replacement)
            frameMeshFilter.sharedMesh = replacement;
    }

    private float GetSignedVisualSpeed()
    {
        Vector3 dir = localDirection.sqrMagnitude > 0.0001f ? localDirection.normalized : Vector3.forward;
        bool isSideways = Mathf.Abs(dir.x) > Mathf.Abs(dir.z) + 0.05f;
        float axisSign = isSideways ? Mathf.Sign(dir.x) : Mathf.Sign(dir.z);
        return speed * axisSign;
    }
}
