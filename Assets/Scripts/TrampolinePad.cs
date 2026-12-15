using System.Collections;
using UnityEngine;

/// <summary>
/// Yay sıkışıp açılırken çarpışma yüzeyi ve fırlatma yüksekliği sabit kalır.
/// </summary>
public class TrampolinePad : MonoBehaviour
{
    [Header("Trambolin Ayarları")]
    [Tooltip("Üstünde durmaya devam edilirse kaç saniyede bir yeniden fırlatsın?")]
    public float bounceInterval = 0.25f;

    [Tooltip("Oyuncuyu kaç metre yükseğe fırlatsın?")]
    public float bounceHeight = 6f;

    [Tooltip("Oyuncu üstüne bastığında beklemeden hemen fırlatsın mı?")]
    public bool bounceImmediatelyOnStep = true;

    [Tooltip("Üzerinde oyuncuyu algılama mesafesi (metre)")]
    public float detectionPadding = 0.28f;

    [Tooltip("Düz koşarken yayın yan kenarına dokununca da takılmadan fırlatsın mı?")]
    public bool allowSideEntryBounce = true;

    [Tooltip("Yandan koşarak girişte erken algılama payı (metre)")]
    public float sideEntryPadding = 0.22f;

    [Tooltip("Fırlatma sesi (boşsa Resources/Audio/jump.mp3 çalar)")]
    public AudioClip bounceSound;

    public const int LatestConfigVersion = 3;

    [HideInInspector] public int configVersion = 0;

    private float timer;
    private Collider padCollider;
    private Renderer padRenderer;
    private PlayerController cachedPlayer;
    private CharacterController cachedPlayerCC;
    private bool playerTouchReported;
    private const float Compression = 0.41f;
    private const float PressTime = 0.045f;
    private const float RetriggerCooldown = 0.18f;
    private float lastLaunchTime = -10f;
    private MeshFilter padFilter;
    private Mesh sourceMesh, springMesh;
    private Vector3[] vertices;
    private float[] restY, travel;
    private Transform riderModel;
    private Vector3 riderRest;
    private Coroutine squashRoutine;

    public void ApplyConfigMigration()
    {
        if (configVersion < 2)
        {
            bounceImmediatelyOnStep = true;
            if (bounceInterval >= 1.5f) bounceInterval = 0.25f;
            configVersion = 2;
        }
        if (configVersion < 3)
        {
            if (detectionPadding > 0.5f) detectionPadding = 0.28f;
            configVersion = 3;
        }
    }

    void Awake()
    {
        var all = GetComponents<TrampolinePad>();
        if (all.Length > 1 && all[0] != this) { enabled = false; return; }
        ApplyConfigMigration();
        padCollider = GetComponent<Collider>();
        padRenderer = GetComponent<Renderer>();
        timer = bounceImmediatelyOnStep ? bounceInterval : 0f;
    }

    void OnDisable()
    {
        if (squashRoutine != null)
        {
            StopCoroutine(squashRoutine);
            squashRoutine = null;
        }
        SetTravel(0f);
        riderModel = null;
        playerTouchReported = false;
    }

    void OnDestroy()
    {
        if (springMesh == null) return;
        if (padFilter != null && padFilter.sharedMesh == springMesh)
            padFilter.sharedMesh = sourceMesh;
        Destroy(springMesh);
    }

    bool PrepareSpring()
    {
        if (springMesh != null) return true;
        padFilter = GetComponent<MeshFilter>();
        if (padFilter == null) return false;
        sourceMesh = padFilter.sharedMesh;
        if (sourceMesh == null || !sourceMesh.isReadable) return false;

        // Platformun altına kıvrılan uç sabit kalır. Tabla yerel Y=0.75'te başlar.
        springMesh = padFilter.mesh;
        springMesh.MarkDynamic();
        vertices = springMesh.vertices;
        restY = new float[vertices.Length];
        travel = new float[vertices.Length];
        Bounds bounds = sourceMesh.bounds;
        for (int i = 0; i < vertices.Length; i++)
        {
            restY[i] = vertices[i].y;
            travel[i] = Mathf.Clamp01(restY[i] / 0.75f);
        }
        bounds.Expand(new Vector3(0f, 0.32f, 0f));
        springMesh.bounds = bounds;
        return true;
    }

    void SetTravel(float offset)
    {
        if (springMesh == null) return;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i].y = restY[i] + travel[i] * offset;
        springMesh.SetVertices(vertices, 0, vertices.Length,
            UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        if (riderModel != null)
            riderModel.localPosition = riderRest + riderModel.parent.InverseTransformVector(
                transform.TransformVector(Vector3.up * offset));
    }

    public void NotifyPlayerStepped(PlayerController player)
    {
        cachedPlayer = player;
        if (cachedPlayerCC == null && player != null)
            cachedPlayerCC = player.GetComponent<CharacterController>();
        if (IsPlayerOnTrampoline())
            playerTouchReported = true;
    }

    void Update()
    {
        if (squashRoutine != null || Time.deltaTime <= 0f) return;
        if (cachedPlayer == null)
        {
            cachedPlayer = Object.FindAnyObjectByType<PlayerController>();
            if (cachedPlayer != null)
                cachedPlayerCC = cachedPlayer.GetComponent<CharacterController>();
        }

        if (cachedPlayer == null || cachedPlayerCC == null)
            return;

        bool onPad = cachedPlayer.canControl && cachedPlayer.VerticalVelocity <= 0f
            && (playerTouchReported || IsPlayerOnTrampoline());
        playerTouchReported = false;

        if (onPad)
        {
            timer += Time.deltaTime;
            if (timer >= bounceInterval && Time.time - lastLaunchTime >= RetriggerCooldown)
            {
                timer = 0f;
                if (PrepareSpring())
                    squashRoutine = StartCoroutine(SquashStretchRoutine(cachedPlayer));
                else
                    Launch(cachedPlayer);
            }
        }
        else
        {
            // Oyuncu trambolinden indiğinde sayacı sıfırla
            timer = bounceImmediatelyOnStep ? bounceInterval : 0f;
        }
    }

    void Launch(PlayerController player)
    {
        if (bounceSound != null)
            GameAudioManager.PlaySfxClip(bounceSound, 0.95f, 0.04f);
        else
            GameAudioManager.PlaySfx(SoundId.TrampolineBounce, 1f);
        lastLaunchTime = Time.time;
        player.Bounce(bounceHeight);
    }

    IEnumerator SquashStretchRoutine(PlayerController player)
    {
        if (player.animator != null && player.animator.transform.parent == player.transform)
        {
            riderModel = player.animator.transform;
            riderRest = riderModel.localPosition;
        }
        float t = 0f;
        while (t < PressTime)
        {
            t += Time.deltaTime;
            SetTravel(-Compression * Mathf.Sin(Mathf.Clamp01(t / PressTime) * Mathf.PI * .5f));
            yield return null;
        }

        if (player != null && player.canControl && player.VerticalVelocity <= 0f
            && !player.IsMantling && player == cachedPlayer)
        {
            bool canLaunch = IsPlayerOnTrampoline();
            if (!canLaunch)
            {
                Bounds b = GetPadBounds();
                Vector3 feet = player.GetWorldFootPosition();
                float dx = feet.x - b.center.x;
                float dz = feet.z - b.center.z;
                float distXZ = Mathf.Sqrt(dx * dx + dz * dz);
                float maxRadius = Mathf.Max(b.extents.x, b.extents.z);
                canLaunch = distXZ <= maxRadius + 0.35f;
            }

            if (canLaunch && Time.time - lastLaunchTime >= RetriggerCooldown)
                Launch(player);
        }

        // Hızlı açılma, ardından iki küçük sönümlü salınım.
        for (t = 0f; t < .32f;)
        {
            t += Time.deltaTime;
            float offset = -Compression * Mathf.Exp(-15f*t) * Mathf.Cos(32f*t);
            if (riderModel != null && (offset >= 0f || t >= .05f))
            {
                riderModel.localPosition = riderRest;
                riderModel = null;
            }
            SetTravel(offset);
            yield return null;
        }
        SetTravel(0f);
        playerTouchReported = false;
        squashRoutine = null;
    }

    private Bounds GetPadBounds()
    {
        if (padCollider != null) return padCollider.bounds;
        if (padRenderer != null) return padRenderer.bounds;
        return new Bounds(transform.position, Vector3.zero);
    }

    private bool IsPlayerOnTrampoline()
    {
        if (cachedPlayer == null || cachedPlayerCC == null)
            return false;

        // Oyuncunun gerçek ayak tabanı pozisyonunu (skinWidth dahil) al
        Vector3 playerFeet = cachedPlayer.GetWorldFootPosition();
        float verticalPad = Mathf.Clamp(detectionPadding, 0.12f, 0.35f);

        Bounds bounds;
        if (padCollider != null)
            bounds = padCollider.bounds;
        else if (padRenderer != null)
            bounds = padRenderer.bounds;
        else
            return false;

        // --- Üst yüzeye iniş kontrolü (mevcut davranış korunur) ---
        if (padCollider != null)
        {
            Bounds colBounds = padCollider.bounds;
            float footRadius = Mathf.Clamp(cachedPlayerCC.radius * 0.6f, 0.06f, 0.11f);

            // İçbükey MeshCollider ClosestPoint desteklemediğinden dikey ışınla gerçek yüzey şeklini kontrol et
            if (padCollider is MeshCollider nonConvexMesh && !nonConvexMesh.convex)
            {
                Vector3 rayOrigin = new Vector3(playerFeet.x, colBounds.max.y + 0.12f, playerFeet.z);
                float rayDist = colBounds.size.y + 0.35f;
                if (nonConvexMesh.Raycast(new Ray(rayOrigin, Vector3.down), out RaycastHit hit, rayDist))
                {
                    if (playerFeet.y >= (hit.point.y - 0.15f) && playerFeet.y <= (hit.point.y + verticalPad))
                        return true;
                }
            }
            else
            {
                // Gerçek collider geometrisi (dairesel/çokgen MeshCollider vb.) ile şekil uyumlu kontrol
                Vector3 closest = padCollider.ClosestPoint(playerFeet);
                float dx = closest.x - playerFeet.x;
                float dz = closest.z - playerFeet.z;
                if ((dx * dx + dz * dz) <= (footRadius * footRadius))
                {
                    float minTopY = colBounds.max.y - Mathf.Min(0.25f, colBounds.size.y * 0.6f);
                    if (playerFeet.y >= minTopY
                        && playerFeet.y >= (closest.y - 0.12f)
                        && playerFeet.y <= (closest.y + verticalPad))
                        return true;
                }
            }
        }
        else if (padRenderer != null)
        {
            Bounds b = padRenderer.bounds;
            Vector2 centerXZ = new Vector2(b.center.x, b.center.z);
            Vector2 feetXZ = new Vector2(playerFeet.x, playerFeet.z);
            float maxRadius = Mathf.Min(b.extents.x, b.extents.z);
            if (Vector2.Distance(centerXZ, feetXZ) <= maxRadius
                && playerFeet.y >= (b.max.y - 0.25f) && playerFeet.y <= (b.max.y + verticalPad))
                return true;
        }

        // --- Yandan koşarak giriş kontrolü ---
        if (!allowSideEntryBounce)
            return false;

        if (playerFeet.y < bounds.min.y - 0.18f || playerFeet.y > bounds.max.y + verticalPad)
            return false;

        float rx = bounds.extents.x + cachedPlayerCC.radius + sideEntryPadding;
        float rz = bounds.extents.z + cachedPlayerCC.radius + sideEntryPadding;
        if (rx <= 0f || rz <= 0f)
            return false;

        float dxSide = playerFeet.x - bounds.center.x;
        float dzSide = playerFeet.z - bounds.center.z;
        float norm = (dxSide * dxSide) / (rx * rx) + (dzSide * dzSide) / (rz * rz);
        return norm <= 1f;
    }
}