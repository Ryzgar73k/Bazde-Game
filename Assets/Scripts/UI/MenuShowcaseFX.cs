using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Bayrak mesh'ini her karede düşük maliyetle, çift frekanslı rüzgar dalgasıyla deforme eder.
/// Sol kenar (X=0) direğe sabit, sağ kenar serbesttir; pin faktörü kare alınarak
/// gerçekçi bir sönümleme sağlanır. Kare başına managed allocation yapmaz.
/// </summary>
public class MenuFlagWave : MonoBehaviour
{
    public float flagWidth = 3.2f;
    public float waveSpeed = 3.6f;
    public float waveAmplitude = 0.24f;
    public float waveFrequency = 2.1f;

    private MeshFilter meshFilter;
    private Mesh mesh;
    private Vector3[] baseVertices;
    private Vector3[] workingVertices;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            enabled = false;
            return;
        }

        mesh = meshFilter.mesh;
        mesh.MarkDynamic();

        baseVertices = mesh.vertices;
        workingVertices = new Vector3[baseVertices.Length];
    }

    private void Update()
    {
        if (mesh == null || baseVertices == null || workingVertices == null)
            return;

        float t = Time.time;
        float invWidth = flagWidth > 0.0001f ? 1f / flagWidth : 0f;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 v = baseVertices[i];

            float pin = Mathf.Clamp01(v.x * invWidth);
            pin *= pin;

            // Çift frekanslı rüzgar dalgası (ana + ikincil harmonik) -> local Z
            float primary = Mathf.Sin(v.x * waveFrequency - t * waveSpeed);
            float secondary = Mathf.Sin(v.x * waveFrequency * 2.17f - t * waveSpeed * 1.63f) * 0.42f;
            float zOffset = (primary + secondary) * waveAmplitude * pin;

            // Hafif dikey titreşim -> local Y
            float flutter = Mathf.Sin(v.x * waveFrequency * 1.5f - t * waveSpeed * 1.31f)
                            * waveAmplitude * 0.16f * pin;

            workingVertices[i] = new Vector3(v.x, v.y + flutter, v.z + zOffset);
        }

        mesh.vertices = workingVertices;
        mesh.RecalculateNormals();
    }

    private void OnDestroy()
    {
        if (mesh != null)
        {
            Destroy(mesh);
        }
    }
}

/// <summary>
/// Zagros gökyüzündeki 21 ışınlı güneşi kendi local Z ekseninde yavaşça döndürür
/// ve hafif bir nefes alma (scale pulse) efekti uygular.
/// </summary>
public class MenuSunRotator : MonoBehaviour
{
    public float degreesPerSecond = 8f;
    public float pulseSpeed = 1.1f;
    public float pulseAmount = 0.035f;

    private Vector3 baseScale;
    private float startTime;

    private void Awake()
    {
        baseScale = transform.localScale;
        startTime = Time.time;
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime, Space.Self);

        float t = Time.time - startTime;
        float pulse = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmount;
        transform.localScale = baseScale * pulse;
    }
}

/// <summary>
/// BazdeHero_Showcase için canlılık katmanı: selamlama, rastgele idle çeşitliliği
/// ve fareye doğru yumuşak yaw takibi. Animator'da olmayan trigger'lar için uyarı üretmez.
/// </summary>
public class MenuHeroShowcaseAnimator : MonoBehaviour
{
    public float maxYaw = 12f;
    public float yawSmoothTime = 0.35f;
    public float greetingDelay = 0.35f;
    public float idleMinInterval = 7f;
    public float idleMaxInterval = 11f;

    private static MenuHeroShowcaseAnimator activeInstance;

    private Animator animator;
    private bool hasWave;
    private bool hasCelebrate;
    private bool hasLookAround;
    private bool hasIsSad;
    private bool isSad;

    private Quaternion baseLocalRotation;
    private float currentYaw;
    private float yawVelocity;

    private float greetingTimer;
    private bool greetingFired;
    private float nextIdleTime;

    private void Awake()
    {
        activeInstance = this;
        baseLocalRotation = transform.localRotation;
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            CacheTriggers();
        }

        greetingTimer = greetingDelay;
        nextIdleTime = Time.unscaledTime + Random.Range(idleMinInterval, idleMaxInterval);
    }

    private void CacheTriggers()
    {
        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter p = parameters[i];
            if (p.type == AnimatorControllerParameterType.Bool && p.name == "IsSad")
            {
                hasIsSad = true;
                continue;
            }
            if (p.type != AnimatorControllerParameterType.Trigger)
                continue;

            switch (p.name)
            {
                case "Wave": hasWave = true; break;
                case "Celebrate": hasCelebrate = true; break;
                case "LookAround": hasLookAround = true; break;
            }
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (!greetingFired)
        {
            greetingTimer -= dt;
            if (greetingTimer <= 0f)
            {
                greetingFired = true;
                if (hasWave && animator != null)
                {
                    animator.SetTrigger("Wave");
                }
            }
        }

        if (Time.unscaledTime >= nextIdleTime)
        {
            nextIdleTime = Time.unscaledTime + Random.Range(idleMinInterval, idleMaxInterval);
            if (!isSad)
                PlayRandomIdle();
        }

        UpdateYaw(dt);
    }

    private void PlayRandomIdle()
    {
        if (animator == null)
            return;

        if (hasLookAround && hasCelebrate)
        {
            if (Random.value < 0.5f)
                animator.SetTrigger("LookAround");
            else
                animator.SetTrigger("Celebrate");
        }
        else if (hasLookAround)
        {
            animator.SetTrigger("LookAround");
        }
        else if (hasCelebrate)
        {
            animator.SetTrigger("Celebrate");
        }
    }

    private void UpdateYaw(float dt)
    {
        float screenW = Screen.width > 0 ? Screen.width : 1f;
        float pointerX = Mouse.current != null ? Mouse.current.position.ReadValue().x : screenW * 0.5f;
        float normalized = Mathf.Clamp01(pointerX / screenW) * 2f - 1f;
        float targetYaw = normalized * maxYaw;

        currentYaw = Mathf.SmoothDamp(
            currentYaw, targetYaw, ref yawVelocity, yawSmoothTime, Mathf.Infinity, dt);

        transform.localRotation = baseLocalRotation * Quaternion.Euler(0f, currentYaw, 0f);
    }

    /// <summary>
    /// MainMenuUI panelleri açarken kahramanın neşeyle tepki vermesini sağlar.
    /// Animator'da "Celebrate" trigger'ı yoksa sessizce hiçbir şey yapmaz.
    /// </summary>
    public static void TriggerCelebrate()
    {
        if (activeInstance == null || activeInstance.animator == null)
            return;

        if (!activeInstance.hasCelebrate)
            return;

        activeInstance.animator.SetTrigger("Celebrate");
    }

    /// <summary>
    /// Çıkış butonunun üzerine gelindiğinde veya çıkış tetiklendiğinde kahramanı üzgün moda geçirir.
    /// </summary>
    public static void SetSad(bool sad)
    {
        if (activeInstance == null || activeInstance.animator == null)
            return;

        activeInstance.isSad = sad;
        if (!activeInstance.hasIsSad)
            return;

        activeInstance.animator.SetBool("IsSad", sad);
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
            activeInstance = null;
    }
}

/// <summary>
/// Ana menüdeki oyuncu isim rozetini 3D kahramanın (BazdeHero_Showcase) kafa kemiğiyle
/// birebir aynı karede (kamera hareket ettikten hemen sonra) takip ettirir.
/// </summary>
[DefaultExecutionOrder(200)]
public class MenuHeroNameplateTracker : MonoBehaviour
{
    public Transform heroTarget;
    public Vector3 worldOffset = new Vector3(0f, 1.98f, 0f);
    public float headBoneVerticalOffset = 0.56f;

    private Transform headBone;
    private RectTransform rectTransform;
    private RectTransform canvasRect;
    private Canvas parentCanvas;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
            canvasRect = parentCanvas.GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    private void LateUpdate()
    {
        UpdatePositionNow();
    }

    public void UpdatePositionNow()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        if (canvasRect == null && parentCanvas != null) canvasRect = parentCanvas.GetComponent<RectTransform>();

        if (heroTarget == null)
        {
            var heroGO = GameObject.Find("BazdeHero_Showcase");
            if (heroGO != null)
            {
                heroTarget = heroGO.transform;
                var anim = heroGO.GetComponentInChildren<Animator>(true);
                if (anim != null && anim.isHuman)
                    headBone = anim.GetBoneTransform(HumanBodyBones.Head);
            }
        }
        if (heroTarget == null || rectTransform == null || canvasRect == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPos = headBone != null
            ? headBone.position + new Vector3(0f, headBoneVerticalOffset, 0f)
            : heroTarget.position + worldOffset;

        Vector3 vp = cam.WorldToViewportPoint(worldPos);
        if (vp.z <= 0.01f)
        {
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            return;
        }
        if (canvasGroup != null) canvasGroup.alpha = 1f;

        Vector2 size = canvasRect.rect.size;
        float x = (vp.x - 0.5f) * size.x;
        float y = (vp.y - 0.5f) * size.y;
        rectTransform.anchoredPosition = new Vector2(x, y);
    }
}

/// <summary>
/// Gökyüzündeki Zagros kartalını ve stilize kuşları eliptik yörüngede kanat yatırarak uçurur.
/// </summary>
public class MenuBirdFlight : MonoBehaviour
{
    public Vector3 orbitCenter = new Vector3(-4.5f, 7.8f, 24f);
    public float radiusX = 12f;
    public float radiusZ = 8f;
    public float angularSpeed = 0.36f;
    public float bobAmplitude = 0.85f;
    public float bobSpeed = 1.25f;
    public float phase = 0f;
    public float bankAngle = 18f;

    private void Update()
    {
        float t = Time.time;
        float angle = phase + t * angularSpeed;
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);

        Vector3 pos = orbitCenter + new Vector3(
            cos * radiusX,
            Mathf.Sin(t * bobSpeed + phase) * bobAmplitude,
            sin * radiusZ);

        Vector3 tangent = new Vector3(-sin * radiusX, 0f, cos * radiusZ) * Mathf.Sign(angularSpeed);
        transform.position = pos;
        if (tangent.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            float bank = -Mathf.Sign(angularSpeed) * bankAngle;
            transform.rotation = look * Quaternion.Euler(0f, 0f, bank);
        }
    }
}

/// <summary>
/// Gökyüzündeki low-poly bulutları çok yumuşak hızda yatayda süzerek sahneye canlılık katar.
/// </summary>
public class MenuCloudDrift : MonoBehaviour
{
    public float speed = 0.45f;
    public float wrapLimitX = 36f;

    private void Update()
    {
        Vector3 p = transform.localPosition;
        p.x += speed * Time.deltaTime;
        if (p.x > wrapLimitX) p.x = -wrapLimitX;
        else if (p.x < -wrapLimitX) p.x = wrapLimitX;
        transform.localPosition = p;
    }
}

/// <summary>
/// Çıkış butonuna basıldığında kahramanın altındaki adayı ve ÜZERİNDEKİ TÜM İTEMLERİ
/// (mangal, meşale, çalı, çiçek, taş, kaya kökü) birlikte titretip savurarak aşağı düşürür,
/// kahramanla beraber suya çakıldıktan sonra oyunu kapatır.
/// </summary>
public class MenuQuitTrapSequence : MonoBehaviour
{
    private static bool running;

    private struct FallingProp
    {
        public Transform transform;
        public Vector3 velocity;
        public Vector3 angularVelocity;
    }

    public static bool TryStart(System.Action onFinished)
    {
        if (running) return true;
        var hero = GameObject.Find("BazdeHero_Showcase");
        var islandGroup = GameObject.Find("HeroIslandGroup") ?? GameObject.Find("HeroShowcaseIsland");
        if (hero == null || islandGroup == null)
            return false;

        running = true;
        var runnerGO = new GameObject("MenuQuitTrapRunner");
        var seq = runnerGO.AddComponent<MenuQuitTrapSequence>();
        seq.StartCoroutine(seq.RunRoutine(hero.transform, islandGroup.transform, onFinished));
        return true;
    }

    private System.Collections.IEnumerator RunRoutine(Transform hero, Transform islandGroup, System.Action onFinished)
    {
        Vector3 groupOrigin = islandGroup.position;
        MenuHeroShowcaseAnimator.SetSad(true);

        // 1. Aşama: Kısa, net uyarı titremesi (0.24 sn)
        const float shakeDur = 0.24f;
        float t = 0f;
        while (t < shakeDur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / shakeDur);
            float mag = Mathf.Lerp(0.05f, 0.20f, p * p);
            Vector3 jitter = new Vector3(
                Random.Range(-mag, mag),
                Random.Range(-mag * 0.4f, mag * 0.4f),
                Random.Range(-mag, mag));

            if (islandGroup != null)
                islandGroup.position = groupOrigin + jitter;
            yield return null;
        }

        if (islandGroup != null)
            islandGroup.position = groupOrigin;

        // 2. Aşama: Adadaki TÜM parçalar (platform, kaya kökü, mangal, meşale, çalılar, çiçekler)
        // kendi savrulma hızıyla yerçekimine kapılıp aşağı düşer — havada HİÇBİR şey kalmaz!
        GameAudioManager.PlaySfx(SoundId.UiBack);

        var props = new System.Collections.Generic.List<FallingProp>();
        if (islandGroup != null)
        {
            if (islandGroup.childCount > 0)
            {
                for (int i = 0; i < islandGroup.childCount; i++)
                {
                    Transform child = islandGroup.GetChild(i);
                    bool isMainIsland = child.name == "HeroShowcaseIsland" || child.name == "HeroIslandRockRoot";
                    props.Add(new FallingProp
                    {
                        transform = child,
                        velocity = isMainIsland
                            ? new Vector3(0f, -4.2f, 0f)
                            : new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(-2.5f, -0.5f), Random.Range(-1.5f, 1.5f)),
                        angularVelocity = isMainIsland
                            ? new Vector3(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f))
                            : new Vector3(Random.Range(-95f, 95f), Random.Range(-80f, 80f), Random.Range(-95f, 95f))
                    });
                }
            }
            else
            {
                props.Add(new FallingProp
                {
                    transform = islandGroup,
                    velocity = new Vector3(0f, -3.5f, 0f),
                    angularVelocity = new Vector3(14f, 0f, -12f)
                });
            }
        }

        var showcaseAnim = hero != null ? hero.GetComponent<MenuHeroShowcaseAnimator>() : null;
        if (showcaseAnim != null) showcaseAnim.enabled = false;

        float heroVelY = -2.4f; // havada asılı kalmadan kaya ile anında düşüş
        const float gravity = 40f;
        const float fallDur = 0.44f;
        t = 0f;
        while (t < fallDur)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;

            for (int i = 0; i < props.Count; i++)
            {
                FallingProp fp = props[i];
                if (fp.transform == null) continue;
                fp.velocity.y -= gravity * dt;
                fp.transform.position += fp.velocity * dt;
                fp.transform.Rotate(fp.angularVelocity * dt, Space.Self);
                props[i] = fp;
            }

            heroVelY -= gravity * dt;
            if (hero != null)
            {
                hero.position += new Vector3(0f, heroVelY * dt, 0f);
                hero.Rotate(new Vector3(48f, 24f, -32f) * dt, Space.Self);
            }

            yield return null;
        }

        running = false;
        onFinished?.Invoke();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        running = false;
    }
}
