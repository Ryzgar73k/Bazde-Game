using UnityEngine;

/// <summary>
/// Mobil cihazlarda 60 FPS akıcılık ve kararlı kare süresi için başlangıçta hedef FPS'i ayarlar.
/// </summary>
public static class MobileFrameRateBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureMobileFrameRate()
    {
        if (Application.isMobilePlatform)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TrailOptions.Eco ? 30 : 60;
            // Ses tuşu / sistem arayüzü pencere odağını geçici aldığında oyunun donmasını önler
            // (Android arka plana atıldığında OS Activity'yi yine duraklatır).
            Application.runInBackground = true;
        }
    }
}
