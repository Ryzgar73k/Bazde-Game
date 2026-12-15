using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

/// <summary>
/// KayKit floor_net_* ip ağı platformlarına sabit, güvenilir çarpışma yüzeyi koruyarak
/// görsel elastik esneme (yaylı çökme) hissi verir. Takla/zorunlu fırlatma yapmaz;
/// zıplama ve kenar tutunma dengesini hiç bozmaz.
/// </summary>
[Preserve]
public class RopeNetPlatform : MonoBehaviour
{
    public float restSagDepth = 0.065f;
    public float springStiffness = 150f;
    public float springDamping = 12f;

    private const float HorizontalMargin = 0.10f;
    private const float VerticalBelowTop = 0.28f;
    private const float VerticalAboveTop = 0.24f;
    private const float MaxSag = 0.06f;
    private const float MinSag = -0.14f;
    private const float RestEpsilon = 0.0005f;

    private static bool registered;

    private Collider col;
    private Transform visualTarget;
    private Vector3 visualBaseLocalPos;

    private PlayerController cachedPlayer;
    private float prevPlayerVy;
    private bool wasOnNet;
    private float currentSag;
    private float sagVelocity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        registered = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterAutoAttach()
    {
        if (registered) return;
        registered = true;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        AttachToAllInActiveScene();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToAllInActiveScene();
    }

    private static void AttachToAllInActiveScene()
    {
        MeshFilter[] filters = FindObjectsByType<MeshFilter>();
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter filter = filters[i];
            if (filter == null || filter.sharedMesh == null) continue;
            if (filter.sharedMesh.name.IndexOf("floor_net", StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (filter.GetComponent<RopeNetPlatform>() == null)
                filter.gameObject.AddComponent<RopeNetPlatform>();
        }
    }

    private void Awake()
    {
        col = GetComponent<Collider>();
        SetupDecoupledVisual();
    }

    /// <summary>
    /// Collider kök nesnede %100 sabit kalırken yalnızca görsel mesh'i hafifçe esnetir;
    /// böylece zıplama, coyote-time ve kenar tutunma asla bozulmaz.
    /// </summary>
    private void SetupDecoupledVisual()
    {
        var mf = GetComponent<MeshFilter>();
        var mr = GetComponent<MeshRenderer>();
        if (mf == null || mr == null || mf.sharedMesh == null) return;

        var visGO = new GameObject("NetVisual");
        visGO.transform.SetParent(transform, false);
        visGO.transform.localPosition = Vector3.zero;
        visGO.transform.localRotation = Quaternion.identity;
        visGO.transform.localScale = Vector3.one;

        var visMf = visGO.AddComponent<MeshFilter>();
        visMf.sharedMesh = mf.sharedMesh;
        var visMr = visGO.AddComponent<MeshRenderer>();
        visMr.sharedMaterials = mr.sharedMaterials;
        visMr.shadowCastingMode = mr.shadowCastingMode;
        visMr.receiveShadows = mr.receiveShadows;

        mr.enabled = false;
        visualTarget = visGO.transform;
        visualBaseLocalPos = Vector3.zero;
    }

    private void Update()
    {
        if (visualTarget == null) return;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        if (cachedPlayer == null)
            cachedPlayer = FindAnyObjectByType<PlayerController>();

        bool onNet = false;
        float playerVy = 0f;

        if (cachedPlayer != null)
        {
            playerVy = cachedPlayer.VerticalVelocity;
            Vector3 feet = cachedPlayer.GetWorldFootPosition();
            onNet = IsFeetOnNet(feet) && playerVy <= 0.8f;
        }

        if (onNet && !wasOnNet)
        {
            sagVelocity -= Mathf.Clamp(Mathf.Abs(prevPlayerVy) * 0.22f, 0.8f, 2.2f);
        }

        wasOnNet = onNet;
        prevPlayerVy = playerVy;

        float targetSag = onNet ? -restSagDepth : 0f;
        float force = (targetSag - currentSag) * springStiffness - sagVelocity * springDamping;
        sagVelocity += force * dt;
        currentSag = Mathf.Clamp(currentSag + sagVelocity * dt, MinSag, MaxSag);

        if (Mathf.Abs(currentSag) > RestEpsilon || Mathf.Abs(sagVelocity) > RestEpsilon)
        {
            visualTarget.localPosition = visualBaseLocalPos + Vector3.up * currentSag;
        }
        else if (visualTarget.localPosition != visualBaseLocalPos)
        {
            currentSag = 0f;
            sagVelocity = 0f;
            visualTarget.localPosition = visualBaseLocalPos;
        }
    }

    private bool IsFeetOnNet(Vector3 feet)
    {
        if (col == null) return false;
        Bounds bounds = col.bounds;

        if (feet.x < bounds.min.x - HorizontalMargin || feet.x > bounds.max.x + HorizontalMargin)
            return false;
        if (feet.z < bounds.min.z - HorizontalMargin || feet.z > bounds.max.z + HorizontalMargin)
            return false;

        float topY = bounds.max.y;
        return feet.y >= topY - VerticalBelowTop && feet.y <= topY + VerticalAboveTop;
    }

    private void OnDisable()
    {
        currentSag = 0f;
        sagVelocity = 0f;
        wasOnNet = false;
        prevPlayerVy = 0f;
        if (visualTarget != null)
            visualTarget.localPosition = visualBaseLocalPos;
    }
}
