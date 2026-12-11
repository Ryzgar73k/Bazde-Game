using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hibrit akıllı kamera yönlendiricisi.
/// Mevcut ThirdPersonCamera'yı besler; yeni bir kamera sistemi kurmaz.
/// - Gerçek hareket hızını (velocity) referans alır.
/// - Checkpoint hattından çıkarılan parkur yolunu ileriye bakış için kullanır.
/// - Havadayken iniş noktasını tahmin eder ve kamerayı oraya doğru yönlendirir.
/// - Manuel bakış bırakıldığında yumuşakça otomatik moda döner (ThirdPersonCamera yönetir).
/// </summary>
[DefaultExecutionOrder(40)]
public class SmartCameraDirector : MonoBehaviour
{
    [Header("Referanslar")]
    public PlayerController player;
    public ThirdPersonCamera followCamera;

    [Header("Genel")]
    public bool enableSmartYaw = true;
    [Tooltip("Bu hızın altında kamera gereksiz yere dönmez.")]
    public float minSpeed = 0.4f;
    public float velocitySmoothing = 8f;
    [Tooltip("Hedef yön mevcut bakışa bu kadar yakınsa dönüş uygulanmaz (derece).")]
    public float yawDeadzone = 3f;
    [Tooltip("Hedef yönün kendi içinde yumuşatılması.")]
    public float targetYawSmoothing = 8f;

    [Header("Çerçeveleme (Mevcut Kameraya Uygulanır)")]
    public bool applyFraming = true;
    public float cameraDistance = 6f;
    [Tooltip("Kameranın karakter seviyesinden yaklaşık yüksekliği (pitch hesabı için).")]
    public float cameraHeight = 4f;
    [Tooltip("Look-at / pivot yüksekliği.")]
    public float lookAtHeight = 1.2f;
    [Tooltip("Otomatik dönüş yumuşaklığı (sn).")]
    public float autoTurnSmoothTime = 0.3f;
    [Tooltip("Otomatik dönüş hızı çarpanı.")]
    public float autoTurnSpeed = 5f;
    [Tooltip("Manuel kontrolden otomatiğe dönüş süresi (sn).")]
    public float manualToAutoTime = 1.2f;

    [Header("Checkpoint Yolu")]
    public bool useCheckpointRoute = true;
    [Tooltip("Kameranın yol üzerinde ne kadar ileriye bakacağı (metre).")]
    public float routeLookAhead = 14f;
    [Range(0f, 1f)] public float routeWeightGrounded = 0.45f;
    [Tooltip("Oyuncu yoldan bu kadar uzaktaysa checkpoint yönü kullanılmaz.")]
    public float maxRouteDistance = 6f;
    public float progressWindow = 35f;
    public float reacquireDistance = 10f;

    [Header("İniş / Hedef Platform Tahmini")]
    public bool predictLanding = true;
    public LayerMask landingMask = ~0;
    public float predictionTime = 1.4f;
    public float predictionStep = 0.1f;
    public float landingProbeInterval = 0.05f;
    [Range(0f, 1f)] public float landingWeightAirborne = 0.6f;
    [Range(0f, 1f)] public float landingPitchStrength = 0.7f;
    public float landingSmoothSpeed = 6f;

    [Header("Durum Ağırlıkları")]
    public float groundYawWeight = 1f;
    public float jumpYawWeight = 0.9f;
    public float fallYawWeight = 1f;
    public float mantleYawWeight = 0.35f;
    public float landingHoldTime = 0.35f;
    public float landingPitch = 8f;

    Vector3 smoothedVelocity;
    float smoothedTargetYaw;
    bool hasSmoothedTargetYaw;
    float lastNonZeroYaw;

    float landingProbeTimer;
    bool hasLanding;
    Vector3 smoothedLanding;
    float landingHoldTimer;

    Vector3[] route;
    Vector2[] routeXZ;
    float[] routeCumulative;
    float routeLength;
    float progressS;
    float routeDistance;
    bool routeReady;

    readonly RaycastHit[] landingHits = new RaycastHit[8];

    IEnumerator Start()
    {
        float wait = 0f;
        while (wait < 5f && (FindAnyObjectByType<PlayerController>() == null || Camera.main == null))
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (followCamera == null && Camera.main != null)
            followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
        if (followCamera == null)
            followCamera = FindAnyObjectByType<ThirdPersonCamera>();

        if (player == null || followCamera == null)
        {
            Debug.LogWarning("[SmartCameraDirector] PlayerController veya ThirdPersonCamera bulunamadı; devre dışı.");
            enabled = false;
            yield break;
        }

        player.OnLanded += HandleLanded;

        ApplyFraming();
        BuildRoute();

        smoothedVelocity = player.HorizontalVelocity;
        lastNonZeroYaw = followCamera.transform.eulerAngles.y;
        if (routeReady)
            progressS = FindProgress(Flat(player.transform.position), 0f, true);

        yield return null;
    }

    void OnDisable()
    {
        if (player != null) player.OnLanded -= HandleLanded;
        if (followCamera != null) followCamera.ClearSmartLook();
    }

    void ApplyFraming()
    {
        if (!applyFraming || followCamera == null) return;

        float elevation = Mathf.Max(0.1f, cameraHeight - lookAtHeight);
        float pitch = Mathf.Atan2(elevation, Mathf.Max(0.1f, cameraDistance)) * Mathf.Rad2Deg;

        followCamera.ApplyFraming(cameraDistance, lookAtHeight, pitch);
        followCamera.smartYawResponsiveness = Mathf.Max(autoTurnSpeed, 1f / Mathf.Max(0.05f, autoTurnSmoothTime));
        followCamera.smartMaxTurnSpeed = Mathf.Max(30f, autoTurnSpeed * 24f);
        followCamera.manualReturnDelay = Mathf.Max(0f, manualToAutoTime);
    }

    void HandleLanded(Vector3 position, float impactSpeed, float airDuration)
    {
        landingHoldTimer = landingHoldTime;
        smoothedLanding = position;
        hasLanding = false;
    }

    void LateUpdate()
    {
        if (player == null || followCamera == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 rawVelocity = player.HorizontalVelocity;
        smoothedVelocity = Vector3.Lerp(smoothedVelocity, rawVelocity,
            1f - Mathf.Exp(-Mathf.Max(0.1f, velocitySmoothing) * dt));

        if (!enableSmartYaw)
        {
            followCamera.ClearSmartLook();
            return;
        }

        if (routeReady)
            progressS = FindProgress(Flat(player.transform.position), progressS, false);

        UpdateLandingProbe(dt);
        if (landingHoldTimer > 0f) landingHoldTimer = Mathf.Max(0f, landingHoldTimer - dt);

        float speed = smoothedVelocity.magnitude;
        bool moving = speed >= minSpeed;
        bool airborne = player.IsAirborne;
        bool falling = airborne && player.VerticalVelocity < -0.5f;
        bool grounded = player.IsGrounded;

        float velocityYaw = moving
            ? Mathf.Atan2(smoothedVelocity.x, smoothedVelocity.z) * Mathf.Rad2Deg
            : float.NaN;
        float routeYaw = routeReady && routeDistance <= maxRouteDistance
            ? ComputeRouteYaw(progressS)
            : float.NaN;

        float yawTarget = float.NaN;
        float yawWeight = 0f;
        float pitchTarget = 0f;
        float pitchWeight = 0f;

        if (player.IsMantling)
        {
            yawTarget = ResolveBaseYaw(velocityYaw, routeYaw);
            yawWeight = mantleYawWeight;
        }
        else if (airborne)
        {
            // Havada gerçek hız yönü esastır; checkpoint yönü yalnızca hız yoksa yedektir.
            float baseYaw = ResolveBaseYaw(velocityYaw, routeYaw);

            if (predictLanding && hasLanding)
            {
                Vector3 playerPos = player.transform.position;
                Vector2 flatLanding = Flat(smoothedLanding);
                Vector2 flatPlayer = Flat(playerPos);
                float horizontal = Vector2.Distance(flatLanding, flatPlayer);

                if (horizontal > 1.5f)
                {
                    float landingYaw = Mathf.Atan2(
                        smoothedLanding.x - playerPos.x,
                        smoothedLanding.z - playerPos.z) * Mathf.Rad2Deg;
                    baseYaw = BlendAngle(baseYaw, landingYaw, landingWeightAirborne);
                }

                float drop = (playerPos.y + lookAtHeight) - smoothedLanding.y;
                pitchTarget = Mathf.Atan2(drop, Mathf.Max(0.75f, horizontal)) * Mathf.Rad2Deg;
                pitchWeight = landingPitchStrength * (falling ? 1f : 0.65f);
            }
            else if (falling)
            {
                pitchTarget = 24f;
                pitchWeight = 0.25f;
            }

            yawTarget = baseYaw;
            yawWeight = falling ? fallYawWeight : jumpYawWeight;
        }
        else if (grounded)
        {
            if (!moving)
            {
                // Dururken kamera kendi kendine dönmesin. İniş sonrası kısa süre yönü koru.
                if (landingHoldTimer > 0f)
                {
                    yawTarget = ResolveBaseYaw(velocityYaw, routeYaw);
                    yawWeight = 0.35f;
                    pitchTarget = landingPitch;
                    pitchWeight = 0.25f;
                }
            }
            else
            {
                float baseYaw = ResolveBaseYaw(velocityYaw, routeYaw);
                if (routeYaw == routeYaw)
                    baseYaw = BlendAngle(baseYaw, routeYaw, routeWeightGrounded);

                yawTarget = baseYaw;
                yawWeight = groundYawWeight;

                if (landingHoldTimer > 0f)
                {
                    pitchTarget = landingPitch;
                    pitchWeight = 0.25f;
                }
            }
        }

        if (yawTarget == yawTarget && yawWeight > 0.0001f)
        {
            if (!hasSmoothedTargetYaw)
            {
                smoothedTargetYaw = yawTarget;
                hasSmoothedTargetYaw = true;
            }
            else
            {
                smoothedTargetYaw = Mathf.LerpAngle(smoothedTargetYaw, yawTarget,
                    1f - Mathf.Exp(-Mathf.Max(0.1f, targetYawSmoothing) * dt));
            }

            float currentYaw = followCamera.transform.eulerAngles.y;
            if (Mathf.Abs(Mathf.DeltaAngle(currentYaw, smoothedTargetYaw)) <= yawDeadzone)
                yawWeight = 0f;
            else
                lastNonZeroYaw = smoothedTargetYaw;
        }
        else
        {
            yawWeight = 0f;
        }

        followCamera.SetSmartLook(lastNonZeroYaw, yawWeight, pitchTarget, pitchWeight);
    }

    float ResolveBaseYaw(float velocityYaw, float routeYaw)
    {
        if (velocityYaw == velocityYaw) return velocityYaw;
        if (routeYaw == routeYaw) return routeYaw;
        return lastNonZeroYaw;
    }

    static float BlendAngle(float from, float to, float t)
    {
        return Mathf.Repeat(from + Mathf.DeltaAngle(from, to) * Mathf.Clamp01(t), 360f);
    }

    static Vector2 Flat(Vector3 v)
    {
        return new Vector2(v.x, v.z);
    }

    void UpdateLandingProbe(float dt)
    {
        if (!predictLanding || player == null || !player.IsAirborne)
        {
            hasLanding = false;
            return;
        }

        landingProbeTimer -= dt;
        if (landingProbeTimer > 0f) return;
        landingProbeTimer = Mathf.Max(0.02f, landingProbeInterval);

        Vector3 pos = player.transform.position + Vector3.up * 0.2f;
        Vector3 velocity = player.CurrentVelocity;
        float step = Mathf.Max(0.02f, predictionStep);
        float elapsed = 0f;
        bool found = false;
        Vector3 foundPoint = Vector3.zero;

        while (elapsed < predictionTime)
        {
            velocity.y += player.gravity * step;
            pos += velocity * step;
            elapsed += step;

            Vector3 origin = pos + Vector3.up * 1.0f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, landingHits, 3.0f,
                landingMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = landingHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.transform == player.transform ||
                    hit.collider.transform.IsChildOf(player.transform)) continue;
                if (hit.normal.y < 0.45f) continue;

                found = true;
                foundPoint = hit.point;
                break;
            }

            if (found || pos.y < -200f) break;
        }

        hasLanding = found;
        if (!found) return;

        if (smoothedLanding == Vector3.zero ||
            Vector3.Distance(smoothedLanding, foundPoint) > 15f)
        {
            smoothedLanding = foundPoint;
        }
        else
        {
            smoothedLanding = Vector3.Lerp(smoothedLanding, foundPoint,
                1f - Mathf.Exp(-Mathf.Max(0.1f, landingSmoothSpeed) * landingProbeInterval));
        }
    }

    void BuildRoute()
    {
        routeReady = false;
        if (!useCheckpointRoute || player == null) return;

        var points = new List<Vector3>(16) { player.transform.position };

        var checkpoints = FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (checkpoints != null && checkpoints.Length > 1)
            Array.Sort(checkpoints, (a, b) => a.checkpointIndex.CompareTo(b.checkpointIndex));

        if (checkpoints != null)
        {
            foreach (var cp in checkpoints)
            {
                if (cp == null) continue;
                AddRoutePoint(points, cp.transform.position);
            }
        }

        var goal = FindAnyObjectByType<LevelGoal>();
        if (goal != null) AddRoutePoint(points, goal.transform.position);

        if (points.Count < 2) return;

        route = points.ToArray();
        routeXZ = new Vector2[route.Length];
        routeCumulative = new float[route.Length];
        for (int i = 0; i < route.Length; i++)
            routeXZ[i] = Flat(route[i]);
        for (int i = 1; i < route.Length; i++)
            routeCumulative[i] = routeCumulative[i - 1] + Vector2.Distance(routeXZ[i - 1], routeXZ[i]);

        routeLength = routeCumulative[routeCumulative.Length - 1];
        routeReady = routeLength > 1f;
    }

    static void AddRoutePoint(List<Vector3> points, Vector3 p)
    {
        if (points.Count > 0 && Vector3.Distance(points[points.Count - 1], p) < 0.5f) return;
        points.Add(p);
    }

    float FindProgress(Vector2 pos, float hint, bool forceGlobal)
    {
        float bestS = hint;
        float bestDist = float.MaxValue;
        bool found = false;

        if (!forceGlobal)
        {
            ScanSegment(pos, Mathf.Max(0f, hint - progressWindow), Mathf.Min(routeLength, hint + progressWindow),
                ref bestS, ref bestDist, ref found);

            if (found && bestDist <= reacquireDistance)
            {
                routeDistance = bestDist;
                return bestS;
            }

            found = false;
            bestDist = float.MaxValue;
        }

        ScanSegment(pos, 0f, routeLength, ref bestS, ref bestDist, ref found);
        routeDistance = found ? bestDist : float.MaxValue;
        return found ? bestS : hint;
    }

    void ScanSegment(Vector2 pos, float sMin, float sMax, ref float bestS, ref float bestDist, ref bool found)
    {
        for (int i = 0; i < routeXZ.Length - 1; i++)
        {
            float segStart = routeCumulative[i];
            float segEnd = routeCumulative[i + 1];
            float segLen = segEnd - segStart;
            if (segLen < 0.01f) continue;

            float lo = Mathf.Max(segStart, sMin);
            float hi = Mathf.Min(segEnd, sMax);
            if (lo > hi) continue;

            Vector2 a = routeXZ[i];
            Vector2 ab = routeXZ[i + 1] - a;
            float t = Mathf.Clamp01(Vector2.Dot(pos - a, ab) / ab.sqrMagnitude);
            t = Mathf.Clamp(t, (lo - segStart) / segLen, (hi - segStart) / segLen);

            Vector2 projected = a + ab * t;
            float dist = Vector2.Distance(pos, projected);
            if (!found || dist < bestDist)
            {
                found = true;
                bestDist = dist;
                bestS = segStart + t * segLen;
            }
        }
    }

    float ComputeRouteYaw(float s)
    {
        Vector3 ahead = SampleRoutePoint(Mathf.Min(routeLength, s + routeLookAhead));
        Vector3 behind = SampleRoutePoint(Mathf.Max(0f, s - 2f));
        Vector3 dir = ahead - behind;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
        {
            int last = routeXZ.Length - 1;
            Vector2 d = routeXZ[last] - routeXZ[last - 1];
            return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }

        return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
    }

    Vector3 SampleRoutePoint(float s)
    {
        s = Mathf.Clamp(s, 0f, routeLength);
        for (int i = 0; i < routeXZ.Length - 1; i++)
        {
            float segStart = routeCumulative[i];
            float segEnd = routeCumulative[i + 1];
            if (s <= segEnd || i == routeXZ.Length - 2)
            {
                float segLen = Mathf.Max(0.0001f, segEnd - segStart);
                float t = Mathf.Clamp01((s - segStart) / segLen);
                return Vector3.Lerp(route[i], route[i + 1], t);
            }
        }
        return route[route.Length - 1];
    }
}
