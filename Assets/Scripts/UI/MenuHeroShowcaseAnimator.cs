using UnityEngine;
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
    public float idleMinInterval = 7f;
    public float idleMaxInterval = 11f;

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
    private float currentYaw;
    private float yawVelocity;

    private float greetingTimer;
    private bool greetingFired;
    private float nextIdleTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeInstance = null;
    }

    private void Awake()
    {
        activeInstance = this;
        baseLocalRotation = transform.localRotation;
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
            CacheTriggers();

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

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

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
