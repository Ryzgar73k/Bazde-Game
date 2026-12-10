using System;
using UnityEngine;

/// <summary>
/// Reklam sağlayıcı arayüzü. Gerçek SDK (AdMob, Unity LevelPlay vb.) bağlanırken
/// bu arayüzü uygulayan bir sınıf yazıp <see cref="AdManager.RegisterProvider"/> ile kaydedin.
/// </summary>
public interface IRewardedAdProvider
{
    /// <summary>Ödüllü reklam yüklü ve gösterilmeye hazır mı?</summary>
    bool IsReady { get; }

    /// <summary>Reklamı gösterir. Kullanıcı ödülü hak ederse onComplete(true), aksi halde (kapattı/hata) onComplete(false).</summary>
    void Show(Action<bool> onComplete);
}

/// <summary>
/// Ödüllü reklam altyapısı (şimdilik SDK bağlı değil).
/// SDK bağlanana kadar <see cref="SimulateRewardWithoutProvider"/> true ise reklam hemen "izlenmiş" sayılır.
/// </summary>
public static class AdManager
{
    /// <summary>
    /// Sağlayıcı yokken ödülü doğrudan ver (test amaçlı).
    /// !!! SDK bağlandığında veya yayına çıkmadan önce false yapın !!!
    /// </summary>
    public static bool SimulateRewardWithoutProvider = true;

    private static IRewardedAdProvider provider;

    public static bool HasProvider => provider != null;

    public static void RegisterProvider(IRewardedAdProvider newProvider)
    {
        provider = newProvider;
    }

    public static bool IsRewardedAdAvailable =>
        provider != null ? provider.IsReady : SimulateRewardWithoutProvider;

    /// <summary>Ödüllü reklam gösterir; sonuç callback ile döner (true = ödül verilmeli).</summary>
    public static void ShowRewardedAd(Action<bool> onComplete)
    {
        if (provider != null)
        {
            if (!provider.IsReady) { onComplete?.Invoke(false); return; }
            provider.Show(onComplete);
            return;
        }

        Debug.Log("[AdManager] Reklam sağlayıcısı bağlı değil. Simülasyon: " + SimulateRewardWithoutProvider);
        onComplete?.Invoke(SimulateRewardWithoutProvider);
    }
}
