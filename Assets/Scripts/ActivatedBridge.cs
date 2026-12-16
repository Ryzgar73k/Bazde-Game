using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Düğme ile aktive olduğunda kapalı konumdan açık konuma pürüzsüzce kayan köprü veya kapı.
///
/// Köprüler bir kez açıldıktan sonra kalıcı olarak açık kalır; süreli iniş,
/// sarsıntı veya kaybolma yoktur. Oyuncu düğmeye her seferinde yeniden basmak
/// zorunda kalmaz.
/// </summary>
[UnityEngine.Scripting.Preserve]
public class ActivatedBridge : MonoBehaviour
{
    public Vector3 activeOffset = new Vector3(0f, 6.0f, 0f);
    public float moveSpeed = 6f;

    // Eski sahnelerdeki serialize edilmiş değerlerle uyumluluk için tutulur.
    // Artık kullanılmaz; tüm köprüler kalıcı olarak açık kalır.
    [HideInInspector] public float holdDuration = 0f;
    [HideInInspector] public float lowerSpeed = 0f;
    [HideInInspector] public float vanishDuration = 0f;

    public bool IsActivated { get; private set; }
    public bool IsLowering => false;
    public bool IsVanished => false;

    private Vector3 closedPos;
    private Vector3 openPos;

    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<Collider> colliders = new List<Collider>();

    void Awake()
    {
        closedPos = transform.position;
        openPos = closedPos + activeOffset;

        // Zamanlı iniş/kaybolma tamamen kaldırıldı.
        holdDuration = 0f;
        lowerSpeed = 0f;
        vanishDuration = 0f;

        CacheComponents();
    }

    void CacheComponents()
    {
        renderers.Clear();
        colliders.Clear();
        GetComponentsInChildren(true, renderers);
        GetComponentsInChildren(true, colliders);
    }

    public void Activate()
    {
        if (IsActivated) return;
        IsActivated = true;
    }

    /// <summary>Çağrıldığı anda köprüyü kapalı konumda görünür ve pasif hâle getirir.</summary>
    public void ForceResetToClosed()
    {
        transform.position = closedPos;
        SetVisible(true);
        IsActivated = false;
        Physics.SyncTransforms();
    }

    void SetVisible(bool visible)
    {
        for (int i = 0; i < renderers.Count; i++)
            if (renderers[i] != null) renderers[i].enabled = visible;

        for (int i = 0; i < colliders.Count; i++)
            if (colliders[i] != null) colliders[i].enabled = visible;
    }

    void Update()
    {
        if (!IsActivated) return;

        if ((transform.position - openPos).sqrMagnitude < 0.0001f)
        {
            transform.position = openPos;
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, openPos, moveSpeed * Time.deltaTime);
        Physics.SyncTransforms();
    }

    void OnDrawGizmosSelected()
    {
        Vector3 start = Application.isPlaying ? closedPos : transform.position;
        Vector3 end = start + activeOffset;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireCube(end, Vector3.one * 0.8f);
    }
}
