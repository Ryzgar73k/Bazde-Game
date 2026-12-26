using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;

/// <summary>
/// BazdeHero_Showcase için canlılık katmanı: selamlama, rastgele idle çeşitliliği,
/// panik modu, süpürme düşüşü ve fareye doğru yumuşak yaw takibi.
/// </summary>
[Preserve]
public class MenuHeroShowcaseAnimator : MonoBehaviour
{
    public float maxYaw = 12f;
    public float yawSmoothTime = 0.35f;
    public float greetingDelay = 0.35f;
    public float idleMinInterval = 4f;
    public float idleMaxInterval = 8f;

    private static MenuHeroShowcaseAnimator activeInstance;

    private Animator animator;
    private bool hasWave;
    private bool hasCelebrate;
    private bool hasLookAround;
    private bool hasIsPanic;
    private bool isPanic;
    private bool hasSweepFall;
    private bool isFalling;

    private Quaternion baseLocalRotation;
    private bool hasBaseLocalRotation;
    private float currentYaw;
    private float yawVelocity;

    public Quaternion BaseLocalRotation => hasBaseLocalRotation ? baseLocalRotation : transform.localRotation;

    private float greetingTimer;
    private bool greetingFired;
    private float nextIdleTime;
    private float lastTapWaveTime = -10f;
    private Renderer[] cachedRenderers;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeInstance = null;
    }

    private void Awake()
    {
        activeInstance = this;
        baseLocalRotation = transform.localRotation;
        hasBaseLocalRotation = true;
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
            CacheTriggers();

        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        greetingTimer = greetingDelay;
        nextIdleTime = Time.unscaledTime + Random.Range(idleMinInterval, idleMaxInterval);
    }

    private void CacheTriggers()
    {
        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter p = parameters[i];
            if (p.type == AnimatorControllerParameterType.Bool && p.name == "IsPanic")
            {
                hasIsPanic = true;
                continue;
            }
            if (p.type != AnimatorControllerParameterType.Trigger)
                continue;

            switch (p.name)
            {
                case "Wave": hasWave = true; break;
                case "Celebrate": hasCelebrate = true; break;
                case "LookAround": hasLookAround = true; break;
                case "SweepFall": hasSweepFall = true; break;
            }
        }
    }

    Vector3 restPose;
    bool basePoseReady;
    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if(!isFalling && !isPanic && animator && animator.transform!=transform){
            if(!basePoseReady){restPose=animator.transform.localPosition;basePoseReady=true;}
            animator.transform.localPosition=restPose+Vector3.up*(.009f*Mathf.Sin(Time.unscaledTime*2.35f));
        }

        if (!greetingFired && !isFalling && !isPanic)
        {
            greetingTimer -= dt;
            if (greetingTimer <= 0f)
            {
                greetingFired = true;
                if (hasWave && animator != null)
                    animator.SetTrigger("Wave");
            }
        }

        if (Time.unscaledTime >= nextIdleTime)
        {
            nextIdleTime = Time.unscaledTime + Random.Range(idleMinInterval, idleMaxInterval);
            if (!isPanic && !isFalling)
                PlayRandomIdle();
        }

        if (!isFalling)
        {
            UpdateYaw(dt);
            if (!isPanic)
                CheckHeroTapToWave();
        }
    }

    private void CheckHeroTapToWave()
    {
        if (animator == null || !hasWave) return;

        bool pressed = false;
        Vector2 screenPos = Vector2.zero;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Mouse.current.position.ReadValue();
        }

        if (!pressed) return;
        if (Time.unscaledTime - lastTapWaveTime < 0.35f) return;

        // UI butonlarına tıklamaları yoksay
        if (EventSystem.current != null)
        {
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, hits);
            if (hits.Count > 0) return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(screenPos);
        if (!RayHitsHeroBounds(ray)) return;

        lastTapWaveTime = Time.unscaledTime;
        greetingFired = true;
        nextIdleTime = Time.unscaledTime + Random.Range(idleMinInterval, idleMaxInterval);

        if (hasLookAround) animator.ResetTrigger("LookAround");
        if (hasCelebrate) animator.ResetTrigger("Celebrate");
        animator.CrossFadeInFixedTime("Wave", 0.12f, 0, 0f);
        GameAudioManager.PlayUi(SoundId.UiClick);
    }

    private bool RayHitsHeroBounds(Ray ray)
    {
        if (cachedRenderers == null || cachedRenderers.Length == 0)
            cachedRenderers = GetComponentsInChildren<Renderer>(true);

        bool hasBounds = false;
        Bounds b = default;
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            Renderer r = cachedRenderers[i];
            if (r == null || !r.enabled) continue;
            if (!hasBounds)
            {
                b = r.bounds;
                hasBounds = true;
            }
            else
            {
                b.Encapsulate(r.bounds);
            }
        }

        if (!hasBounds) return false;
        // Mobil dokunuş rahatlığı için kapsama kutusunu hafif genişlet
        b.Expand(0.35f);
        return b.IntersectRay(ray);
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

    public void PlayWaveNow()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null) return;
        if (!hasWave) CacheTriggers();
        if (!hasWave || isFalling || isPanic) return;

        greetingFired = true;
        nextIdleTime = Time.unscaledTime + Random.Range(idleMinInterval, idleMaxInterval);
        if (hasLookAround) animator.ResetTrigger("LookAround");
        if (hasCelebrate) animator.ResetTrigger("Celebrate");
        animator.CrossFadeInFixedTime("Wave", 0.12f, 0, 0f);
    }

    public static void TriggerCelebrate()
    {
        if (activeInstance == null || activeInstance.animator == null || !activeInstance.hasCelebrate)
            return;
        activeInstance.animator.SetTrigger("Celebrate");
    }

    public static void SetPanic(bool panic)
    {
        if (activeInstance == null)
            return;

        activeInstance.isPanic = panic;
        if (!activeInstance.hasIsPanic || activeInstance.animator == null)
            return;

        activeInstance.animator.SetBool("IsPanic", panic);
    }

    public static void TriggerSweepFall()
    {
        if (activeInstance == null)
            return;

        activeInstance.isFalling = true;
        activeInstance.isPanic = false;

        Animator anim = activeInstance.animator;
        if (anim == null)
            return;

        // IsPanic bool'unu kapatmiyoruz: kapatmak Panic -> Idle gecisini ayni karede
        // tetikleyip SweepFall gecisiyle yaristiriyor. CrossFadeInFixedTime dogrudan
        // SweepFall state'ine gecer.
        if (activeInstance.hasWave)
            anim.ResetTrigger("Wave");
        if (activeInstance.hasCelebrate)
            anim.ResetTrigger("Celebrate");
        if (activeInstance.hasLookAround)
            anim.ResetTrigger("LookAround");

        // SweepFall.fbx ilk 0.55s ayakta hazirlik; ayaklarin yerden kesildigi andan baslat.
        anim.CrossFadeInFixedTime("SweepFall", 0.08f, 0, 0.55f);
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
            activeInstance = null;
    }
}
