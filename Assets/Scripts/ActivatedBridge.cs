using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Düğme ile aktive olduğunda kapalı konumdan açık konuma pürüzsüzce kayan köprü veya kapı.
///
/// Yaşam döngüsü:
///   Kapalı (aşağıda) --Activate()--> Açık (yukarıda) --holdDuration--> İniyor --vanishDuration--> Yok
///   Yok --vanishDuration sonunda--> Kapalı (aşağıda, yeniden açılabilir)
///
/// İniş sırasında ve sonrasında köprünün üstünde kalan oyuncu, köprü yok olunca
/// altında bir şey kalmadığı için suya düşer.
/// </summary>
[UnityEngine.Scripting.Preserve]
public class ActivatedBridge : MonoBehaviour
{
    public Vector3 activeOffset = new Vector3(0f, 6.0f, 0f);
    public float moveSpeed = 6f;

    [Header("Otomatik Geri İniş")]
    [Tooltip("Aktif kaldıktan sonra köprünün açık konumda kalacağı süre (saniye). 0 veya altı = hiç inmez.")]
    public float holdDuration = 0f;
    [Tooltip("Açık konumdan kapalı konuma iniş hızı. 0 ise moveSpeed kullanılır.")]
    public float lowerSpeed = 0f;

    [Header("İniş Öncesi Uyarı Sarsıntısı")]
    [Tooltip("İnişten hemen önce köprünün sarsılacağı süre (saniye).")]
    public float preLowerShakeDuration = 0.85f;
    [Tooltip("Sarsıntının maksimum genliği.")]
    public float preLowerShakeAmplitude = 0.09f;
    [Tooltip("Sarsıntının frekansı.")]
    public float preLowerShakeFrequency = 34f;

    [Header("İniş Sonrası Kaybolma")]
    [Tooltip("Köprü aşağı indikten sonra kaç saniye görünmez kalacak. Üstünde kalan oyuncu düşer. 0 = yok olmaz.")]
    public float vanishDuration = 0f;

    public bool IsActivated { get; private set; }
    public bool IsLowering { get; private set; }
    public bool IsVanished { get; private set; }

    private Vector3 closedPos;
    private Vector3 openPos;
    private float activatedAt;
    private float vanishedAt;

    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<Collider> colliders = new List<Collider>();

    void Awake()
    {
        closedPos = transform.position;
        openPos = closedPos + activeOffset;

        // Süreli yükselen her köprü aşağı indikten sonra mutlaka kaybolsun ki oyuncu üstünde takılı kalmasın.
        if (holdDuration > 0f && activeOffset.y > 0.5f && vanishDuration <= 0f)
            vanishDuration = 2.5f;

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
        // Yok olmuş köprü, düğmeye basıldığında anında geri gelir.
        if (IsVanished) Reveal();

        if (!IsActivated) activatedAt = Time.time;
        IsActivated = true;
        IsLowering = false;
    }

    /// <summary>Çağrıldığı anda köprüyü kapalı konumda görünür ve aktif hâle getirir.</summary>
    public void ForceResetToClosed()
    {
        transform.position = closedPos;
        Reveal();
        IsActivated = false;
        IsLowering = false;
        IsVanished = false;
        activatedAt = float.NegativeInfinity;
        Physics.SyncTransforms();
    }

    void SetVisible(bool visible)
    {
        for (int i = 0; i < renderers.Count; i++)
            if (renderers[i] != null) renderers[i].enabled = visible;

        for (int i = 0; i < colliders.Count; i++)
            if (colliders[i] != null) colliders[i].enabled = visible;
    }

    void Vanish()
    {
        IsVanished = true;
        vanishedAt = Time.time;
        SetVisible(false);
    }

    void Reveal()
    {
        IsVanished = false;
        SetVisible(true);
    }

    void Update()
    {
        if (IsVanished)
        {
            if (Time.time - vanishedAt >= vanishDuration)
            {
                // Kapalı konumda yeniden görünür: düğme tekrar basılabilir.
                transform.position = closedPos;
                Reveal();
                activatedAt = float.NegativeInfinity;
                Physics.SyncTransforms();
            }
            return;
        }

        if (!IsActivated && !IsLowering) return;

        bool shouldLower = holdDuration > 0f && Time.time - activatedAt >= holdDuration;
        if (shouldLower && !IsLowering)
        {
            // İniş başlarken açık konuma oturt (sarsıntıdan kalan ofseti temizle).
            if ((transform.position - openPos).sqrMagnitude < 0.05f)
                transform.position = openPos;

            IsLowering = true;
            IsActivated = false;
        }

        // İniş öncesi uyarı sarsıntısı.
        if (IsActivated && !IsLowering && holdDuration > 0f)
        {
            float remaining = holdDuration - (Time.time - activatedAt);
            float shakeWindow = Mathf.Min(preLowerShakeDuration, holdDuration * 0.6f);
            bool nearOpen = (transform.position - openPos).sqrMagnitude < 0.05f;

            if (shakeWindow > 0f && remaining > 0f && remaining <= shakeWindow && nearOpen)
            {
                float t = 1f - Mathf.Clamp01(remaining / shakeWindow);
                float amp = preLowerShakeAmplitude * Mathf.Lerp(0.25f, 1f, t);
                float phase = Time.time * preLowerShakeFrequency * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Sin(phase), 0f, Mathf.Cos(phase * 0.7f)) * amp;
                transform.position = openPos + offset;
                Physics.SyncTransforms();
                return;
            }
        }

        Vector3 target = IsLowering ? closedPos : openPos;
        if ((transform.position - target).sqrMagnitude < 0.0001f)
        {
            transform.position = target;
            if (IsLowering)
            {
                IsLowering = false;
                if (vanishDuration > 0f) Vanish();
                else activatedAt = float.NegativeInfinity;
            }
            Physics.SyncTransforms();
            return;
        }

        float speed = IsLowering ? (lowerSpeed > 0f ? lowerSpeed : moveSpeed) : moveSpeed;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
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