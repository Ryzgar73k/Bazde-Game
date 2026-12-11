using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Duvar arkasindaki oyuncu icin gorunurluk modu.</summary>
public enum PlayerVisibilityMode
{
    Off = 0,
    Silhouette = 1,
    Dither = 2,
    Both = 3
}

/// <summary>
/// URP Render Objects feature'larini calisma aninda acip kapatarak
/// duvar arkasindaki oyuncu siluetini yonetir.
/// Fullscreen pass yazmaz: mevcut Render Objects + ZTest Greater shader kullanilir.
/// </summary>
public static class PlayerVisibilityController
{
    public const string SilhouetteFeatureName = "Bazde Player Silhouette";
    public const string DitherFeatureName = "Bazde Player Silhouette Dither";

    static RenderObjects silhouetteFeature;
    static RenderObjects ditherFeature;
    static PlayerVisibilityMode appliedMode = (PlayerVisibilityMode)(-1);
    static bool appliedOccluded = true;

    /// <summary>Renderer assetlerinden feature referanslarini bulur (bir kez).</summary>
    public static bool EnsureResolved()
    {
        if (silhouetteFeature != null && ditherFeature != null) return true;

        UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return false;

        var list = urp.rendererDataList;
        for (int i = 0; i < list.Length; i++)
        {
            ScriptableRendererData data = list[i];
            if (data == null) continue;
            foreach (var f in data.rendererFeatures)
            {
                if (f == null) continue;
                if (f.name == SilhouetteFeatureName) silhouetteFeature = f as RenderObjects;
                else if (f.name == DitherFeatureName) ditherFeature = f as RenderObjects;
            }
            if (silhouetteFeature != null && ditherFeature != null) break;
        }

        return silhouetteFeature != null || ditherFeature != null;
    }

    /// <summary>
    /// Gorunurluk modunu uygular.
    /// <paramref name="occluded"/> false ise siluet tamamen kapatilir: boylece karakter
    /// kendi govdesinin arkasinda kalan kollari/parcalari yanlislikla siluet olarak cizilmez.
    /// </summary>
    public static void Apply(PlayerVisibilityMode mode, bool occluded = true)
    {
        if (mode == appliedMode && occluded == appliedOccluded) return;
        if (!EnsureResolved()) return;

        appliedMode = mode;
        appliedOccluded = occluded;

        bool enabled = mode != PlayerVisibilityMode.Off && occluded;
        bool solid = enabled && (mode == PlayerVisibilityMode.Silhouette || mode == PlayerVisibilityMode.Both);
        bool dithered = enabled && mode == PlayerVisibilityMode.Dither;

        if (silhouetteFeature != null && silhouetteFeature.isActive != solid) silhouetteFeature.SetActive(solid);
        // "Both" ayni pikselleri iki kez cizmesin diye tarama yalnizca tek basina secildiginde acilir.
        if (ditherFeature != null && ditherFeature.isActive != dithered) ditherFeature.SetActive(dithered);
    }

    /// <summary>Editor/testlerde feature'larin gercekten bulunup bulunmadigini raporlar.</summary>
    public static string Describe()
    {
        EnsureResolved();
        return "silhouette=" + (silhouetteFeature != null ? silhouetteFeature.name : "YOK") +
               " dither=" + (ditherFeature != null ? ditherFeature.name : "YOK") +
               " mode=" + appliedMode;
    }
}
