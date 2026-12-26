using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Parkur rotasını veya oyuncunun elle belirlediği bakış yönünü takip eder.
/// </summary>
[DefaultExecutionOrder(50)]
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    [Header("Kamera Mesafesi")]
    public float distance = 2.4f;      // Yakın ve dinamik takip
    public float height = 0.9f;        // Karakterin omuz hizası
    public float minPitch = -20f;
    public float maxPitch = 60f;
    [Header("Takip Yumuşatma (İnterpolasyon)")]
    [Tooltip("Yatay (X/Z) takip yumuşatma hızı")]
    public float horizontalFollowSpeed = 24f;
    [Tooltip("Dikey (Y) takip yumuşatma hızı (ufak engel titreşimlerini emer)")]
    public float verticalFollowSpeed = 9.5f;
    [Tooltip("Büyük zıplama/düşüşte dikey maksimum kamera gecikmesi (metre)")]
    public float maxVerticalLag = 0.85f;
    [Tooltip("Kamera bakış dönüş (Yaw/Pitch) yumuşatma hızı")]
    public float lookSmoothing = 26f;
    [Tooltip("Zıplama ve ani hareketlerde anında kilitlenme (titreme önlemek için kapalı tutulur)")]
    public bool lockInstant = false;

    [Header("Otomatik parkur takibi")]
    [Min(0f)] public float manualLookDelay = 1.6f;
    [Min(1f)] public float maxTurnSpeed = 180f;
    [Min(0f)] public float routeDistance = 3.6f;
    CourseCameraRoute route;
    float manualLookRemaining;
    float turnVelocity;
    float assistedDistance;

    [HideInInspector] public int configVersion = 0;
    public const int LatestConfigVersion = 3;

    [Header("Engel / Duvar Çarpışması")]
    [Tooltip("Kameranın içinden geçmesini önleyeceği çarpışma katmanları")]
    public LayerMask collisionMask = ~0;
    public float cameraRadius = 0.22f;
    public float minCollisionDistance = 0.6f;
    public float collisionSnapSpeed = 30f;
    public float collisionRecoverSpeed = 12f;

    [Header("Kamera Sarsıntısı (Trauma)")]
    public float traumaDecay = 1.6f;
    public Vector3 maxShakeOffset = new Vector3(0.32f, 0.24f, 0.14f);
    public float maxShakeRoll = 5.5f;

    [Header("Düşüş İzleme (Fall-Watch)")]
    public bool enableFallWatch = true;
    public float fallWatchMarginAboveThreshold = 4.0f;

    float yaw;
    float pitch = 20f;
    float targetYaw;
    float targetPitch = 20f;
    float initialYaw;
    float initialPitch = 20f;
    bool hasInitialPose;
    Vector3 smoothedTarget;
    float currentDistance;
    float trauma;
    float shakeClock;
    bool isDeathWatchLocked;
    Vector3 lockedCameraPos;
    Transform deathLookTarget;
    Vector3 deathLookFallbackPoint;

    bool isVictoryShowcaseActive;
    bool victoryShowcaseIsGrandFinale;
    Transform victoryFlagTarget;
    Vector3 victoryLookPoint;
    Vector3 victoryApproachDir;
    float victoryShowcaseDist;
    float victoryShowcaseHeight;
    float victoryOrbitAmpDeg;
    float victoryOrbitSpeed;
    float victoryBlendRate;
    float victoryShowcaseElapsed;

    readonly RaycastHit[] hitBuffer = new RaycastHit[16];
    readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>(8);

    public void ApplyConfigMigration()
    {
        if (configVersion < 2)
        {
            lockInstant = false;
            configVersion = 2;
        }
        if (configVersion < 3)
        {
            distance = 2.4f;
            height = 0.9f;
            configVersion = 3;
        }
    }

    void Awake()
    {
        ApplyConfigMigration();
        initialYaw = transform.eulerAngles.y;
        initialPitch = pitch;
        hasInitialPose = true;
    }

    void Start()
    {
        route = new CourseCameraRoute(gameObject.scene.name, Object.FindObjectsByType<PressureButton>());
        if (target != null) smoothedTarget = target.position;
        yaw = initialYaw;
        targetYaw = yaw;
        targetPitch = pitch;
        currentDistance = distance;
        ResetRoute();

        // PC editöründe fareyi ekranda kilitle (istediğin gibi serbestçe dönmek için)
        if (!Application.isMobilePlatform)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    public void LockDeathWatch(Transform lookTarget, Vector3 fallbackPoint)
    {
        lockedCameraPos = transform.position;
        isDeathWatchLocked = true;
        deathLookTarget = lookTarget;
        deathLookFallbackPoint = fallbackPoint;
    }

    public void UnlockDeathWatch()
    {
        isDeathWatchLocked = false;
        deathLookTarget = null;
    }

    public bool IsVictoryShowcaseActive => isVictoryShowcaseActive;

    public void StartVictoryFlagShowcase(Transform flagTarget, bool isGrandFinale)
    {
        isDeathWatchLocked = false;
        deathLookTarget = null;
        trauma = 0f;
        isVictoryShowcaseActive = true;
        victoryShowcaseIsGrandFinale = isGrandFinale;
        victoryFlagTarget = flagTarget;
        victoryShowcaseElapsed = 0f;

        Vector3 forward = Vector3.forward;
        if (flagTarget != null)
        {
            Vector3 flatFwd = Vector3.ProjectOnPlane(flagTarget.forward, Vector3.up);
            if (flatFwd.sqrMagnitude > 0.001f)
                forward = flatFwd.normalized;
            else
            {
                Vector3 camFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (camFwd.sqrMagnitude > 0.001f) forward = camFwd.normalized;
            }
        }
        victoryApproachDir = forward;

        // Bayrağın göndere çekilmiş halindeki bez merkezini hedefle (henüz yükseliyorken bile doğru kadraj)
        Vector3 targetPoint;
        if (flagTarget != null)
        {
            var hoist = flagTarget.GetComponentInChildren<HoistableFlag>();
            var wave = flagTarget.GetComponentInChildren<WavingFlagMesh>();
            if (hoist != null && hoist.movingTarget != null)
            {
                float widthOffset = wave != null ? wave.width * 0.48f : 1.55f;
                Vector3 localRaisedCenter = new Vector3(widthOffset, hoist.raisedLocalY, 0f);
                Vector3 oldLocalPos = hoist.movingTarget.localPosition;
                Vector3 raisedLocalPos = new Vector3(oldLocalPos.x, hoist.raisedLocalY, oldLocalPos.z);
                Vector3 worldDelta = hoist.movingTarget.TransformVector(new Vector3(widthOffset, 0f, 0f));
                Vector3 raisedPos = flagTarget.TransformPoint(raisedLocalPos);
                targetPoint = raisedPos + worldDelta;
            }
            else if (wave != null)
            {
                var mr = wave.GetComponent<MeshRenderer>();
                targetPoint = mr != null ? mr.bounds.center : (flagTarget.position + Vector3.up * 4.5f);
            }
            else
            {
                targetPoint = flagTarget.position + Vector3.up * 3.8f;
            }
        }
        else
        {
            targetPoint = transform.position + forward * 5f;
        }

        if (isGrandFinale)
        {
            // Üst %70'te bayraklar + dev güneş + havai fişekler, alt %25'te kompakt final şeridi için nefes payı
            victoryLookPoint = targetPoint - Vector3.up * 0.65f;
            victoryShowcaseDist = 7.0f;
            victoryShowcaseHeight = -0.35f;
            victoryOrbitAmpDeg = 18f;
            victoryOrbitSpeed = 0.42f;
            victoryBlendRate = 2.6f;
        }
        else
        {
            victoryLookPoint = targetPoint;
            victoryShowcaseDist = 5.2f;
            victoryShowcaseHeight = 0.25f;
            victoryOrbitAmpDeg = 6f;
            victoryOrbitSpeed = 0.35f;
            victoryBlendRate = 3.8f;
        }
    }

    public void StopVictoryShowcase()
    {
        isVictoryShowcaseActive = false;
        victoryFlagTarget = null;
    }

    /// <summary>Yeniden doğma sonrası kamerayı oyun başındaki veya belirtilen bakış yönüne döndürür.</summary>
    public void ResetView(float? overrideYaw = null)
    {
        UnlockDeathWatch();
        StopVictoryShowcase();
        trauma = 0f;

        if (!hasInitialPose)
        {
            initialYaw = transform.eulerAngles.y;
            initialPitch = pitch;
            hasInitialPose = true;
        }

        yaw = targetYaw = overrideYaw ?? initialYaw;
        pitch = targetPitch = initialPitch;
        if (target != null) smoothedTarget = target.position;
        currentDistance = distance;
        ResetRoute();

        Vector3 pivot = smoothedTarget + Vector3.up * height;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 castDir = -(rot * Vector3.forward);
        currentDistance = ResolveCameraCollision(pivot, castDir, assistedDistance);
        transform.SetPositionAndRotation(pivot + castDir * currentDistance, rot);
    }

    void ResetRoute()
    {
        turnVelocity = manualLookRemaining = 0f;
        assistedDistance = distance;
        route?.Reset();
        if (route == null || !route.AutoGuidanceEnabled || !target || !ControlSettings.AutoCamera) return;
        if (route.TryHeading(target.position, out float heading))
        {
            yaw = targetYaw = heading;
            assistedDistance = Mathf.Max(distance, routeDistance);
        }
    }

    void UpdateLook(float dt, bool falling)
    {
        var look = PlayerInputState.ConsumeLook();
        bool guided = ControlSettings.AutoCamera && route != null && route.AutoGuidanceEnabled;
        bool manual = PlayerInputState.TouchLookHeld || look.sqrMagnitude > .0001f;
        if (manual)
            manualLookRemaining = manualLookDelay;
        else
            manualLookRemaining = Mathf.Max(0, manualLookRemaining - dt);

        if (guided && !manual && !falling && !PlayerInputState.InputBlocked && manualLookRemaining <= 0f
            && route.TryHeading(target.position, out float heading))
        {
            targetYaw = Mathf.SmoothDampAngle(targetYaw, heading, ref turnVelocity,
                .22f, maxTurnSpeed, dt);
            targetPitch = Mathf.MoveTowards(targetPitch, initialPitch, 34f * dt);
        }
        else
        {
            turnVelocity = 0f;
            targetYaw += look.x;
            targetPitch = Mathf.Clamp(targetPitch - look.y, minPitch, maxPitch);
        }
        float desired = guided ? Mathf.Max(distance, routeDistance) : distance;
        assistedDistance = Mathf.Lerp(assistedDistance, desired, 1f - Mathf.Exp(-5f * dt));
        float lookFactor = lookSmoothing > 0.01f ? (1f - Mathf.Exp(-lookSmoothing * dt)) : 1f;
        yaw = Mathf.LerpAngle(yaw, targetYaw, lookFactor);
        pitch = Mathf.Lerp(pitch, targetPitch, lookFactor);
    }

    void Update()
    {
        if (isVictoryShowcaseActive)
        {
            PlayerInputState.ConsumeLook();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if (VictoryUI.IsAnyVictoryVisible || PauseMenuUI.IsPaused)
        {
            // Duraklatma sırasında biriken bakış girdisi devam ederken kamerayı savurmasın.
            PlayerInputState.ConsumeLook();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        // ESC tuşuyla fareyi serbest bırak / UI üzerine tıklanmıyorsa tıkla geri kilitle.
        // PauseMenuUI varsa ESC onun; ancak sol tıkla imleci geri kilitleme her zaman çalışsın.
        if (!Application.isMobilePlatform)
        {
            if (PauseMenuUI.Instance == null
                && UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (UnityEngine.InputSystem.Mouse.current != null
                && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame
                && Cursor.lockState != CursorLockMode.Locked
                && !IsPointerOverControlUI())
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    bool IsPointerOverControlUI()
    {
        if (EventSystem.current == null || UnityEngine.InputSystem.Mouse.current == null) return false;
        var ped = new PointerEventData(EventSystem.current)
        {
            position = UnityEngine.InputSystem.Mouse.current.position.ReadValue()
        };
        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(ped, uiRaycastResults);
        foreach (var r in uiRaycastResults)
        {
            if (r.gameObject == null) continue;
            if (r.gameObject.GetComponentInParent<LookPad>() != null) continue;
            return true;
        }
        return false;
    }

    Camera trailCamera;
    float trailFov;
    CharacterController runner;
    void LateUpdate()
    {
        if (PauseMenuUI.IsPaused)
        {
            // Kamera donar: konum/dönüş korunur, sadece imleç serbest kalır.
            PlayerInputState.ConsumeLook();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if(!trailCamera && TryGetComponent(out trailCamera)) trailFov=trailCamera.fieldOfView;
        if(target && !runner) runner=target.GetComponentInParent<CharacterController>();
        if(trailCamera && runner){
            Vector3 speed=runner.velocity;speed.y=0;
            float extra=TrailOptions.Motion && !isVictoryShowcaseActive ? Mathf.SmoothStep(0,3.2f,Mathf.InverseLerp(1.8f,5.2f,speed.magnitude)) : 0;
            trailCamera.fieldOfView=Mathf.Lerp(trailCamera.fieldOfView,trailFov+extra,1-Mathf.Exp(-5*Time.deltaTime));
        }
        if (isVictoryShowcaseActive)
        {
            PlayerInputState.ConsumeLook();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            float showcaseDt = Time.unscaledDeltaTime;
            victoryShowcaseElapsed += showcaseDt;

            float orbitAngle = Mathf.Sin(victoryShowcaseElapsed * victoryOrbitSpeed) * victoryOrbitAmpDeg;
            Vector3 orbitOffsetDir = Quaternion.Euler(0f, orbitAngle, 0f) * (-victoryApproachDir);
            Vector3 desiredPos = victoryLookPoint + orbitOffsetDir * victoryShowcaseDist + Vector3.up * victoryShowcaseHeight;

            Vector3 toLook = victoryLookPoint - desiredPos;
            Quaternion desiredRot = toLook.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(toLook.normalized, Vector3.up)
                : transform.rotation;

            float blend = 1f - Mathf.Exp(-victoryBlendRate * showcaseDt);
            Vector3 nextPos = Vector3.Lerp(transform.position, desiredPos, blend);
            Quaternion nextRot = Quaternion.Slerp(transform.rotation, desiredRot, blend);
            transform.SetPositionAndRotation(nextPos, nextRot);
            return;
        }

        if (VictoryUI.IsAnyVictoryVisible)
        {
            // Kamera donar: konum/dönüş korunur, sadece imleç serbest kalır.
            PlayerInputState.ConsumeLook();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        float unscaledDt = Time.unscaledDeltaTime;
        if (trauma > 0f)
        {
            trauma = Mathf.Max(0f, trauma - traumaDecay * unscaledDt);
            shakeClock += unscaledDt * 30f;
        }

        float shakeStrength = trauma * trauma * GameFeelSettings.ShakeStrength;
        Vector3 shakeOffset = shakeStrength > 0.0001f
            ? new Vector3(
                maxShakeOffset.x * shakeStrength * Mathf.Sin(shakeClock * 1.7f),
                maxShakeOffset.y * shakeStrength * Mathf.Sin(shakeClock * 2.3f),
                maxShakeOffset.z * shakeStrength * Mathf.Sin(shakeClock * 1.4f))
            : Vector3.zero;
        float shakeRoll = shakeStrength > 0.0001f
            ? maxShakeRoll * shakeStrength * Mathf.Sin(shakeClock * 1.1f)
            : 0f;

        if (isDeathWatchLocked)
        {
            // Tüketilmemiş bakış girdisini temizle ki yeniden doğuşta kamera sıçramasın
            PlayerInputState.ConsumeLook();

            Vector3 lookTarget = deathLookTarget != null
                ? deathLookTarget.position + Vector3.up * 0.4f
                : deathLookFallbackPoint;
            Vector3 toTarget = lookTarget - lockedCameraPos;
            Quaternion desiredRot = toTarget.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(toTarget.normalized, Vector3.up)
                : transform.rotation;

            float rotFactor = 1f - Mathf.Exp(-8f * unscaledDt);
            Quaternion baseRot = Quaternion.Slerp(transform.rotation, desiredRot, rotFactor);
            Quaternion finalRot = baseRot * Quaternion.Euler(0f, 0f, shakeRoll);
            transform.SetPositionAndRotation(lockedCameraPos + baseRot * shakeOffset, finalRot);
            return;
        }

        if (target == null) return;

        float dt = Time.deltaTime;
        Vector3 rawTarget = target.position;
        bool isFallWatching = false;
        float minWatchY = float.NegativeInfinity;
        if (enableFallWatch && RespawnManager.Instance != null && RespawnManager.Instance.autoCheckFall)
        {
            minWatchY = RespawnManager.Instance.fallThresholdY + fallWatchMarginAboveThreshold;
            if (rawTarget.y < minWatchY)
                isFallWatching = true;
        }

        if (dt <= 0f) { PlayerInputState.ConsumeLook(); return; }
        UpdateLook(dt, isFallWatching);
        if (lockInstant || (!isFallWatching && (rawTarget - smoothedTarget).sqrMagnitude > 16f))
        {
            smoothedTarget = rawTarget;
            if (isFallWatching)
                smoothedTarget.y = Mathf.Max(smoothedTarget.y, minWatchY);
        }
        else
        {
            float horizSpeed = Mathf.Max(1f, horizontalFollowSpeed);
            float horizFactor = 1f - Mathf.Exp(-horizSpeed * dt);
            float newX = Mathf.Lerp(smoothedTarget.x, rawTarget.x, horizFactor);
            float newZ = Mathf.Lerp(smoothedTarget.z, rawTarget.z, horizFactor);

            float targetY = isFallWatching ? Mathf.Max(rawTarget.y, minWatchY) : rawTarget.y;

            // Küçük engel yükseklik dalgalanmalarını yavaşça sönümle, büyük sıçrama/düşüşlerde hızla yetiş
            float dy = Mathf.Abs(targetY - smoothedTarget.y);
            float vertSpeed = Mathf.Lerp(verticalFollowSpeed, Mathf.Max(verticalFollowSpeed, 22f), Mathf.InverseLerp(0.35f, 1.2f, dy));
            float vertFactor = 1f - Mathf.Exp(-Mathf.Max(1f, vertSpeed) * dt);
            float newY = Mathf.Lerp(smoothedTarget.y, targetY, vertFactor);

            if (!isFallWatching && maxVerticalLag > 0.05f && Mathf.Abs(targetY - newY) > maxVerticalLag)
            {
                newY = targetY - Mathf.Sign(targetY - newY) * maxVerticalLag;
            }
            if (isFallWatching)
                newY = Mathf.Max(newY, minWatchY);

            smoothedTarget = new Vector3(newX, newY, newZ);
        }

        Vector3 pivot = smoothedTarget + Vector3.up * height;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 castDir = -(rot * Vector3.forward);

        float targetDist = ResolveCameraCollision(pivot, castDir, assistedDistance);
        float blendSpeed = targetDist < currentDistance ? collisionSnapSpeed : collisionRecoverSpeed;
        float distFactor = 1f - Mathf.Exp(-blendSpeed * dt);
        currentDistance = Mathf.Lerp(currentDistance, targetDist, distFactor);

        Vector3 camPos = pivot + castDir * currentDistance;
        if (isFallWatching)
        {
            Vector3 toFaller = (rawTarget + Vector3.up * 0.4f) - camPos;
            if (toFaller.sqrMagnitude > 0.01f)
            {
                Quaternion lookDownRot = Quaternion.LookRotation(toFaller.normalized, Vector3.up);
                float tiltBlend = Mathf.Clamp01((minWatchY - rawTarget.y) / Mathf.Max(1f, fallWatchMarginAboveThreshold));
                rot = Quaternion.Slerp(rot, lookDownRot, tiltBlend * 0.72f);
            }
        }

        transform.SetPositionAndRotation(camPos + rot * shakeOffset, rot * Quaternion.Euler(0f, 0f, shakeRoll));
    }

    float ResolveCameraCollision(Vector3 pivot, Vector3 castDir, float maxDist)
    {
        int count = Physics.SphereCastNonAlloc(
            pivot,
            cameraRadius,
            castDir,
            hitBuffer,
            maxDist,
            collisionMask,
            QueryTriggerInteraction.Ignore);

        float bestDist = maxDist;
        Transform targetRoot = target != null ? target.root : null;

        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hitBuffer[i];
            if (h.collider == null || h.collider.isTrigger) continue;
            if (target != null && (h.collider.transform == target || h.collider.transform.IsChildOf(target))) continue;
            if (targetRoot != null && h.collider.transform.IsChildOf(targetRoot)) continue;
            if (h.distance <= 0.001f && h.point == Vector3.zero) continue;

            float safeDist = Mathf.Max(minCollisionDistance, h.distance - 0.05f);
            if (safeDist < bestDist)
                bestDist = safeDist;
        }

        return bestDist;
    }
}
