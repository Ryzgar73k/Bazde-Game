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
            Application.targetFrameRate = 60;
        }
    }
}
