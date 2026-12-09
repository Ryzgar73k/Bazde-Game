using UnityEngine;

/// <summary>
/// Tek tür toplanabilir: Kürdistan güneşi. Sahnedeki bütün toplanabilirler bunu kullanır.
/// Düz bir disk olduğu için kameraya bakar ve kendi düzleminde yavaşça döner.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CollectibleItem : MonoBehaviour
{
    [Header("Animasyon")]
    public float spinSpeed = 110f;
    public float bobAmplitude = 0.18f;
    public float bobFrequency = 2.4f;

    [Tooltip("Güneş diski hep kameraya baksın (yandan kaybolmasın).")]
    public bool faceCamera = true;

    public bool IsCollected { get; private set; }

    private Vector3 basePosition;
    private float bobPhase;
    private float spinAngle;
    private Camera cachedCamera;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        basePosition = transform.position;
        bobPhase = (basePosition.x + basePosition.z) * 0.35f;
        spinAngle = (basePosition.x * 37f + basePosition.z * 71f) % 360f;
    }

    void Update()
    {
        if (IsCollected) return;

        spinAngle += spinSpeed * Time.deltaTime;

        if (faceCamera)
        {
            Camera cam = ResolveCamera();
            if (cam != null)
            {
                Vector3 toCamera = cam.transform.position - transform.position;
                if (toCamera.sqrMagnitude > 0.0001f)
                {
                    // Diskin normali yerel +Y: onu kameraya çevir,
                    // sonra normal etrafında (ekran düzleminde) döndür.
                    Quaternion face = Quaternion.FromToRotation(Vector3.up, toCamera.normalized);
                    transform.rotation = face * Quaternion.Euler(0f, spinAngle, 0f);
                }
            }
        }
        else
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }

        float y = basePosition.y + Mathf.Sin(Time.time * bobFrequency + bobPhase) * bobAmplitude;
        transform.position = new Vector3(basePosition.x, y, basePosition.z);
    }

    private Camera ResolveCamera()
    {
        if (cachedCamera != null && cachedCamera.isActiveAndEnabled) return cachedCamera;
        cachedCamera = Camera.main;
        if (cachedCamera == null)
        {
            var cams = FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
            foreach (var cam in cams)
            {
                if (cam.isActiveAndEnabled) { cachedCamera = cam; break; }
            }
        }
        return cachedCamera;
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsCollected) return;

        var player = other.GetComponentInParent<PlayerController>();
        if (player == null && !other.CompareTag("Player")) return;

        IsCollected = true;
        ProceduralGameAudio.Play(null, ProceduralGameAudio.CoinAudio, 0.90f, 0.05f);
        if (LevelHUD.Instance != null)
            LevelHUD.Instance.NotifyCollected(this);

        gameObject.SetActive(false);
    }
}
