using UnityEngine;

/// <summary>
/// Döngüsel olarak kaybolup yeniden beliren platform (YENİ MEKANİK - Level 7+).
/// Döngü: görünür -> uyarı (hızlı yanıp sönme, hâlâ katı) -> gizli (çarpıştırıcı kapalı, düşersin).
/// Yalnızca durum değiştiğinde renderer/collider günceller (kare başına sıfır ek yük).
/// </summary>
public class BlinkingPlatform : MonoBehaviour
{
    public float visibleTime = 2.0f;
    public float warningTime = 0.6f;
    public float hiddenTime = 0.9f;
    public float phaseOffset = 0f;

    public bool shakeDuringWarning = true;
    public float warningShakeAmplitude = 0.06f;
    public float warningShakeFrequency = 38f;

    Renderer[] renderers;
    Collider[] colliders;
    float cycle;
    bool initialized;
    bool lastSolid;
    bool lastShow;
    Vector3 baseLocalPos;
    bool positionDirty;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        cycle = Mathf.Max(0.5f, visibleTime + warningTime + hiddenTime);
        baseLocalPos = transform.localPosition;
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.time + phaseOffset, cycle);
        bool solid, show;
        bool inWarning = false;
        float warningProgress = 0f;

        if (t < visibleTime)
        {
            solid = true; show = true;
        }
        else if (t < visibleTime + warningTime)
        {
            solid = true;
            show = Mathf.FloorToInt((t - visibleTime) * 12f) % 2 == 0;
            inWarning = true;
            warningProgress = (t - visibleTime) / Mathf.Max(0.05f, warningTime);
        }
        else
        {
            solid = false; show = false;
        }

        if (inWarning && shakeDuringWarning)
        {
            float scale = Mathf.Lerp(0.3f, 1f, warningProgress);
            float phase = Time.time * warningShakeFrequency;
            float x = Mathf.Sin(phase) * warningShakeAmplitude * scale;
            float z = Mathf.Cos(phase * 1.13f) * warningShakeAmplitude * scale;
            float y = Mathf.Sin(phase * 0.87f) * warningShakeAmplitude * 0.25f * scale;
            transform.localPosition = baseLocalPos + new Vector3(x, y, z);
            positionDirty = true;
        }
        else if (positionDirty)
        {
            transform.localPosition = baseLocalPos;
            positionDirty = false;
        }

        if (initialized && solid == lastSolid && show == lastShow) return;
        initialized = true;
        lastSolid = solid;
        lastShow = show;

        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].enabled = show;
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null) colliders[i].enabled = solid;
    }
}