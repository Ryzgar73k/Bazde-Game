using UnityEngine;

/// <summary>
/// Canlı 3D Ana Menü sahnesi için yumuşak nefes alan sinematik kamera hareketi.
/// BazdeHero'yu ve Zagros manzarasını ekranın sol yarısında netçe çerçeveler,
/// sağ yarıyı canlı menü butonlarına ferah bırakır.
/// </summary>
public class MainMenuCameraShowcase : MonoBehaviour
{
    public Vector3 focusPoint = new Vector3(0.4f, 1.55f, 0f);
    public Vector3 baseOffset = new Vector3(0.9f, 1.95f, -6.2f);
    public float swayAmplitudeX = 0.55f;
    public float swayAmplitudeY = 0.18f;
    public float swaySpeed = 0.38f;

    private void LateUpdate()
    {
        float t = TrailOptions.Motion ? Time.unscaledTime * swaySpeed*.78f : 0;
        Vector3 sway = new Vector3(
            Mathf.Sin(t) * swayAmplitudeX,
            Mathf.Cos(t * 0.7f) * swayAmplitudeY,
            Mathf.Sin(t*.7f)*.12f);
        transform.position = focusPoint + baseOffset + sway;
        transform.LookAt(focusPoint, Vector3.up);
    }
}
