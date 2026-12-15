using UnityEngine;
using UnityEngine.Scripting;

/// <summary>
/// Zagros gökyüzündeki 21 ışınlı güneşi kendi local Z ekseninde yavaşça döndürür
/// ve hafif bir nefes alma (scale pulse) efekti uygular.
/// </summary>
[Preserve]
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
