using UnityEngine;

/// <summary>
/// KayKit dönen süpürücüler (swiper), dönen testereler (saw_trap) ve sarkaç çekiçler (hammer_spikes) için
/// genel dönüş/salınım ve temas tepkisi (itme veya checkpoint respawn) bileşeni.
/// </summary>
[UnityEngine.Scripting.Preserve]
[DefaultExecutionOrder(-20)]
public class RotatingHazard : MonoBehaviour
{
    public enum MotionType { ContinuousSpin, PendulumSwing }
    public enum HitBehavior { Knockback, InstantRespawn, None }

    [Header("Hareket")]
    public MotionType motionType = MotionType.ContinuousSpin;
    public Vector3 localAxis = Vector3.up;
    [Tooltip("ContinuousSpin: derece/sn. PendulumSwing: salınım frekansı (rad/sn).")]
    public float speed = 65f;
    [Tooltip("PendulumSwing maksimum açısı (derece).")]
    public float swingAngle = 55f;
    public float phaseOffset = 0f;

    [Header("Temas Tepkisi")]
    public HitBehavior hitBehavior = HitBehavior.Knockback;
    public float knockbackSpeed = 7.5f;
    public float knockbackUpSpeed = 3.5f;
    public float hitCooldown = 0.35f;

    private Quaternion baseLocalRotation;
    private float nextHitTime;

    void Awake()
    {
        baseLocalRotation = transform.localRotation;
        EnsureParentHousingSolidCollider();

        // Hareketli/dönen tetikleyicilerin duran CharacterController ile çarpışması için kinematik Rigidbody
        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void EnsureParentHousingSolidCollider()
    {
        Transform parent = transform.parent;
        if (parent == null) return;

        MeshFilter meshFilter = parent.GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null) return;

        // Parent üzerinde zaten katı (non-trigger) bir collider varsa dokunma.
        Collider[] parentColliders = parent.GetComponents<Collider>();
        for (int i = 0; i < parentColliders.Length; i++)
        {
            if (parentColliders[i] != null && !parentColliders[i].isTrigger) return;
        }

        Transform existingHousing = parent.Find("HazardHousingSolid");
        if (existingHousing != null)
        {
            Collider[] housingColliders = existingHousing.GetComponents<Collider>();
            for (int i = 0; i < housingColliders.Length; i++)
            {
                if (housingColliders[i] != null && !housingColliders[i].isTrigger) return;
            }
        }

        Bounds bounds = meshFilter.sharedMesh.bounds;

        GameObject housing;
        if (existingHousing != null)
        {
            housing = existingHousing.gameObject;
        }
        else
        {
            housing = new GameObject("HazardHousingSolid");
            housing.transform.SetParent(parent, false);
            housing.transform.localPosition = Vector3.zero;
            housing.transform.localRotation = Quaternion.identity;
            housing.transform.localScale = Vector3.one;
        }

        BoxCollider box = housing.AddComponent<BoxCollider>();
        box.isTrigger = false;
        box.center = bounds.center;
        box.size = new Vector3(bounds.size.x * 0.94f, bounds.size.y, bounds.size.z * 0.94f);
    }

    void Update()
    {
        Vector3 axis = localAxis.sqrMagnitude > 0.0001f ? localAxis.normalized : Vector3.up;
        if (motionType == MotionType.ContinuousSpin)
        {
            transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
        }
        else
        {
            float angle = Mathf.Sin(Time.time * speed + phaseOffset) * swingAngle;
            transform.localRotation = baseLocalRotation * Quaternion.AngleAxis(angle, axis);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        HandleHit(other);
    }

    void OnTriggerStay(Collider other)
    {
        HandleHit(other);
    }

    private void HandleHit(Collider other)
    {
        if (hitBehavior == HitBehavior.None || Time.time < nextHitTime) return;

        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;
        if (RespawnManager.Instance != null && RespawnManager.Instance.IsRespawning) return;

        if (hitBehavior == HitBehavior.InstantRespawn)
        {
            if (player.IsSpawnInvulnerable) return;
            nextHitTime = Time.time + hitCooldown;
            var rm = RespawnManager.Instance != null ? RespawnManager.Instance : Object.FindAnyObjectByType<RespawnManager>();
            if (rm != null)
                rm.RespawnPlayer(player, DeathCause.Hazard, transform.position);
            else
                player.Teleport(Vector3.zero);
            return;
        }

        nextHitTime = Time.time + hitCooldown;

        // Knockback: oyuncuyu yatayda tuzaktan uzağa ve hafif yukarı fırlat
        Vector3 toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = -player.transform.forward;
        Vector3 pushDir = toPlayer.normalized;

        if (motionType == MotionType.ContinuousSpin)
        {
            Vector3 worldAxis = transform.TransformDirection(localAxis.sqrMagnitude > 0.0001f ? localAxis.normalized : Vector3.up);
            Vector3 tangent = Vector3.Cross(worldAxis * Mathf.Sign(speed), player.transform.position - transform.position);
            tangent.y = 0f;
            float radialDist = toPlayer.magnitude;
            float radialWeight = Mathf.Lerp(0.88f, 0.45f, Mathf.Clamp01(radialDist / 2.2f));
            if (tangent.sqrMagnitude > 0.01f)
                pushDir = (tangent.normalized * (1f - radialWeight) + pushDir * radialWeight).normalized;
        }

        player.ApplyKnockback(pushDir * knockbackSpeed + Vector3.up * knockbackUpSpeed, 0.28f);
        if (DeathFeedbackController.Instance != null)
            DeathFeedbackController.Instance.PlayNonLethalHitFeedback(player.transform.position + Vector3.up * 0.6f);
    }
}