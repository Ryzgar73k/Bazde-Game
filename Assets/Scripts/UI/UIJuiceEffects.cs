using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Butonlara Fall Guys / Stumble Guys tarzı dokunsal basma-ezilme (squash-stretch) ve hover tepkisi verir.
/// unscaledDeltaTime kullandığı için Pause/Victory (timeScale=0) ekranlarında da akıcı çalışır.
/// </summary>
public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    private Vector3 baseScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private bool baseCaptured;
    private bool isHovered;
    private bool isPressed;

    private void Awake()
    {
        baseScale = transform.localScale;
        targetScale = baseScale;
        baseCaptured = true;
    }

    private void OnEnable()
    {
        if (!baseCaptured)
        {
            baseScale = transform.localScale;
            baseCaptured = true;
        }
        isHovered = false;
        isPressed = false;
        transform.localScale = baseScale;
        targetScale = baseScale;
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, 1f - Mathf.Exp(-22f * dt));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        targetScale = new Vector3(baseScale.x * 0.93f, baseScale.y * 0.89f, baseScale.z);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        transform.localScale = new Vector3(baseScale.x * 1.05f, baseScale.y * 1.06f, baseScale.z);
        targetScale = isHovered ? baseScale * 1.03f : baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        if (!isPressed) targetScale = baseScale * 1.03f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        if (!isPressed) targetScale = baseScale;
    }
}

/// <summary>
/// Panellere ve kartlara açılışta yaylı (ease-out-back) pop-in + fade animasyonu verir.
/// </summary>
public class UIPanelPopIn : MonoBehaviour
{
    public float duration = 0.24f;
    private Coroutine animRoutine;

    private void OnEnable()
    {
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(PopInRoutine());
    }

    private IEnumerator PopInRoutine()
    {
        var cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.05f, duration));
            // Ease-out-back
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float back = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.84f, 1f, back);
            cg.alpha = Mathf.Clamp01(p * 1.6f);
            yield return null;
        }
        transform.localScale = Vector3.one;
        cg.alpha = 1f;
        animRoutine = null;
    }
}

/// <summary>
/// Zafer ekranında skorun 0'dan hedef puana akıcı biçimde artarak (count-up) dolmasını sağlar.
/// </summary>
public class UIScoreCounter : MonoBehaviour
{
    private Coroutine routine;

    public void AnimateTo(Text label, int targetScore, string prefix = "", string suffix = "", float duration = 0.85f)
    {
        if (label == null) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(CountRoutine(label, targetScore, prefix, suffix, duration));
    }

    private IEnumerator CountRoutine(Text label, int targetScore, string prefix, string suffix, float duration)
    {
        float t = 0f;
        while (t < duration && label != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.05f, duration));
            float eased = 1f - Mathf.Pow(1f - p, 3f);
            int cur = Mathf.RoundToInt(targetScore * eased);
            label.text = $"{prefix}{cur:N0}{suffix}";
            yield return null;
        }
        if (label != null)
            label.text = $"{prefix}{targetScore:N0}{suffix}";
        routine = null;
    }
}
