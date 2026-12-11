using UnityEngine;

/// <summary>
/// Ayarlar kartini ekranin icine sigdirir.
/// Kart tasarimi 1920x1080 referansa gore cizilir; farkli en/boy oranlarinda (or. 4:3,
/// cok genis masaustu penceresi) kart ekrandan tasmasin diye gerekirse esit oranli kucultulur.
/// Ayni boyutta tekrar hesaplamaz; yonlendirme degisiminde bir sonraki karede gunceller.
/// </summary>
[DisallowMultipleComponent]
public class SettingsPanelFit : MonoBehaviour
{
    RectTransform card;
    RectTransform overlay;
    Vector2 lastOverlaySize;
    float designHeight;

    /// <summary>Karti overlay'e sigacak sekilde olceklendirir.</summary>
    public void Setup(RectTransform cardRect, float cardDesignHeight)
    {
        card = cardRect;
        overlay = transform as RectTransform;
        designHeight = cardDesignHeight;
        Apply();
    }

    void LateUpdate()
    {
        if (overlay == null) return;
        if (overlay.rect.size == lastOverlaySize) return;
        Apply();
    }

    void Apply()
    {
        if (card == null || overlay == null) return;

        Vector2 size = overlay.rect.size;
        lastOverlaySize = size;
        if (size.x <= 1f || size.y <= 1f) return;

        // Kenarlarda nefes payi birak.
        const float margin = 24f;
        float fitY = (size.y - margin) / Mathf.Max(1f, designHeight);
        float fitX = (size.x - margin) / Mathf.Max(1f, card.rect.width);
        float scale = Mathf.Min(1f, Mathf.Min(fitX, fitY));
        card.localScale = new Vector3(scale, scale, 1f);
    }
}
