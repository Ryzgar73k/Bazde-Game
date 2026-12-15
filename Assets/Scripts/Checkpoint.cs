using UnityEngine;

/// <summary>
/// Oyuncunun üzerinden geçtiğinde son geçerli checkpoint noktasını güncelleyen bileşen.
/// Görsel renk değişimi, URP Lit emisyonu, ışık ve ses efektlerini destekler.
/// </summary>
[SelectionBase]
[UnityEngine.Scripting.Preserve]
public class Checkpoint : MonoBehaviour
{
    [Header("Checkpoint Ayarları")]
    [Tooltip("İsteğe bağlı sıralama veya kimlik numarası")]
    public int checkpointIndex = 0;

    [Tooltip("Özel doğma noktası transformu. Boş bırakılırsa bu nesnenin transformu kullanılır.")]
    public Transform customSpawnPoint;

    [Tooltip("Doğma noktasına eklenecek dikey/yatay ofset (zemine gömülmeyi önler)")]
    public Vector3 spawnOffset = new Vector3(0f, 0.25f, 0f);

    [Tooltip("Oyuncu bu checkpoint'te doğduğunda checkpoint'in ileri baktığı yöne dönsün mü?")]
    public bool faceForwardOnRespawn = true;

    [Header("Görsel Geri Bildirim")]
    [Tooltip("Renk değişimi uygulanacak Renderer (boşsa çocuk nesnelerden otomatik aranır)")]
    public Renderer visualRenderer;

    [Tooltip("Checkpoint henüz alınmamışken kullanılacak renk")]
    public Color inactiveColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Tooltip("Checkpoint aktifleştiğinde kullanılacak renk")]
    public Color activeColor = new Color(0.15f, 0.95f, 0.35f, 1f);

    [Tooltip("Aktifleştiğinde URP Lit emisyon parlaması açılsın mı?")]
    public bool useEmission = true;

    [Tooltip("Aktif emisyon rengi ve parlaklığı")]
    [ColorUsage(true, true)]
    public Color activeEmissionColor = new Color(0.2f, 1.2f, 0.5f, 1f);

    [Header("Işık ve Efektler")]
    [Tooltip("Opsiyonel nokta ışığı (aktifleşince yeşile döner veya açılır)")]
    public Light checkpointLight;

    [Tooltip("Aktifleştiğinde yukarı çekilip yeşile dönecek bayrak bileşeni")]
    public HoistableFlag checkpointFlag;

    [Tooltip("Aktifleştiğinde açılacak parçacık efekti veya dekoratif nesne")]
    public GameObject activeVFX;

    [Tooltip("Aktifleştiğinde çalacak ses efekti")]
    public AudioClip activateSound;

    [Range(0f, 1f)]
    public float soundVolume = 0.85f;

    /// <summary>Bu checkpoint daha önce tetiklendi mi?</summary>
    public bool IsActivated { get; private set; }

    private PlayerController cachedPlayer;
    private float nextProximityCheckTime;

    static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
    static readonly int LegacyColorProp = Shader.PropertyToID("_Color");
    static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        if (visualRenderer == null)
            visualRenderer = GetComponentInChildren<Renderer>();

        if (checkpointLight == null)
            checkpointLight = GetComponentInChildren<Light>();

        if (checkpointFlag == null)
            checkpointFlag = GetComponentInChildren<HoistableFlag>(true);

        var col = GetComponent<Collider>();
        if (col == null)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3f, 2.5f, 3f);
            box.center = new Vector3(0f, 1.25f, 0f);
        }
        else
        {
            col.isTrigger = true;
        }

        UpdateVisuals(false);

        if (activeVFX != null)
            activeVFX.SetActive(false);
    }

    private RespawnManager ResolveRespawnManager() => RespawnManager.Instance != null ? RespawnManager.Instance : FindAnyObjectByType<RespawnManager>();

    void OnTriggerEnter(Collider other)
    {
        var rm = ResolveRespawnManager();
        if (rm != null && rm.IsRespawning) return;

        var player = other.GetComponentInParent<PlayerController>();
        if (player != null || other.CompareTag("Player"))
        {
            if (!IsActivated)
            {
                ActivateCheckpoint();
            }
            else if (rm != null && (rm.CurrentCheckpoint == null || checkpointIndex > rm.CurrentCheckpoint.checkpointIndex))
            {
                rm.SetActiveCheckpoint(this);
            }
        }
    }

    /// <summary>
    /// CharacterController altında ragdoll kemik Rigidbody'leri bulunduğunda Unity fizik motoru
    /// hızlı geçişlerde OnTriggerEnter'ı atlayabilir. Bu hafif yakınlık kontrolü Checkpoint'in
    /// %100 güvenilir şekilde tetiklenmesini garanti eder.
    /// </summary>
    void Update()
    {
        if (Time.time < nextProximityCheckTime) return;
        nextProximityCheckTime = Time.time + 0.08f;

        var rm = ResolveRespawnManager();
        if (rm != null && rm.IsRespawning) return;

        if (cachedPlayer == null)
            cachedPlayer = FindAnyObjectByType<PlayerController>();
        if (cachedPlayer == null) return;

        Vector3 p = cachedPlayer.GetWorldFootPosition();
        Vector3 c = transform.position;
        float dx = p.x - c.x;
        float dz = p.z - c.z;
        float dy = Mathf.Abs(p.y - c.y);
        if ((dx * dx + dz * dz) <= 3.6f * 3.6f && dy <= 3.0f)
        {
            if (!IsActivated)
            {
                ActivateCheckpoint();
            }
            else if (rm != null && (rm.CurrentCheckpoint == null || checkpointIndex > rm.CurrentCheckpoint.checkpointIndex))
            {
                rm.SetActiveCheckpoint(this);
            }
        }
    }

    /// <summary>
    /// Checkpoint'i aktif hale getirir, RespawnManager'a bildirir ve görsel efektleri oynatır.
    /// </summary>
    public void ActivateCheckpoint()
    {
        if (IsActivated) return;
        IsActivated = true;

        var rm = ResolveRespawnManager();
        if (rm != null)
            rm.SetActiveCheckpoint(this);

        UpdateVisuals(true);

        if (checkpointFlag != null)
            checkpointFlag.Raise();

        if (activeVFX != null)
            activeVFX.SetActive(true);

        if (activateSound != null)
            GameAudioManager.PlaySfxClip(activateSound, soundVolume, 0.03f);
        else
            GameAudioManager.PlaySfx(SoundId.Checkpoint, soundVolume);
    }

    /// <summary>
    /// URP Lit materyali ve ışık renklerini günceller.
    /// </summary>
    public void UpdateVisuals(bool active)
    {
        Color targetColor = active ? activeColor : inactiveColor;

        if (visualRenderer != null)
        {
            Material mat = visualRenderer.material;
            if (mat != null)
            {
                if (mat.HasProperty(BaseColorProp))
                    mat.SetColor(BaseColorProp, targetColor);
                else if (mat.HasProperty(LegacyColorProp))
                    mat.SetColor(LegacyColorProp, targetColor);

                if (useEmission && mat.HasProperty(EmissionColorProp))
                {
                    if (active)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor(EmissionColorProp, activeEmissionColor);
                    }
                    else
                    {
                        mat.SetColor(EmissionColorProp, Color.black);
                    }
                }
            }
        }

        if (checkpointLight != null)
        {
            checkpointLight.color = targetColor;
            checkpointLight.enabled = active || checkpointLight.enabled;
        }
    }

    public Vector3 GetSpawnPosition()
    {
        if (customSpawnPoint != null)
            return customSpawnPoint.position + spawnOffset;

        return transform.position + spawnOffset;
    }

    public Quaternion GetSpawnRotation()
    {
        if (customSpawnPoint != null)
            return customSpawnPoint.rotation;

        return faceForwardOnRespawn ? transform.rotation : Quaternion.identity;
    }

    void OnDrawGizmos()
    {
        Vector3 spawnPos = customSpawnPoint != null ? customSpawnPoint.position + spawnOffset : transform.position + spawnOffset;
        Gizmos.color = IsActivated ? new Color(0.2f, 1f, 0.4f, 0.7f) : new Color(1f, 0.9f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(spawnPos, 0.5f);

        Vector3 forward = (customSpawnPoint != null ? customSpawnPoint.forward : transform.forward) * 1.5f;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(spawnPos, forward);
    }
}