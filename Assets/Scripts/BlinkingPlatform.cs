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

    Renderer[] renderers;
    Collider[] colliders;
    float cycle;
    bool initialized;
    bool lastSolid;
    bool lastShow;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        cycle = Mathf.Max(0.5f, visibleTime + warningTime + hiddenTime);
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.time + phaseOffset, cycle);
        bool solid, show;
        if (t < visibleTime)
        {
            solid = true; show = true;
        }
        else if (t < visibleTime + warningTime)
        {
            solid = true;
            show = Mathf.FloorToInt((t - visibleTime) * 12f) % 2 == 0;
        }
        else
        {
            solid = false; show = false;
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
