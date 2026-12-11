using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Atmosfer sisi için tam ekran pass kurulumu.
/// Shader + materyal oluşturur, PC ve Mobile renderer'lara FullScreenPassRendererFeature ekler.
/// Menü: Tools/Parkur/Sis - Tam Ekran Kurulumu
/// </summary>
public static class BazdeFogSetup
{
    const string ShaderPath = "Assets/Environment/Shaders/AtmosphericFog.shader";
    const string MatPath = "Assets/Environment/Generated/Materials/AtmosphericFog.mat";

    static readonly string[] RendererPaths =
    {
        "Assets/Settings/PC_Renderer.asset",
        "Assets/Settings/Mobile_Renderer.asset"
    };

    [MenuItem("Tools/Parkur/Sis - Tam Ekran Kurulumu")]
    public static void Install()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null)
        {
            Debug.LogError("[BazdeFogSetup] Shader bulunamadı: " + ShaderPath);
            return;
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        else
        {
            mat.shader = shader;
        }
        EditorUtility.SetDirty(mat);

        int added = 0;
        foreach (string path in RendererPaths)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
            if (renderer == null)
            {
                Debug.LogWarning("[BazdeFogSetup] Renderer bulunamadı: " + path);
                continue;
            }

            FullScreenPassRendererFeature feature = null;
            foreach (var f in renderer.rendererFeatures)
            {
                var candidate = f as FullScreenPassRendererFeature;
                if (candidate != null && candidate.passMaterial == mat)
                {
                    feature = candidate;
                    break;
                }
            }

            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name = "Bazde Atmospheric Fog";
                feature.passMaterial = mat;
                feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
                feature.requirements = ScriptableRenderPassInput.Depth;
                feature.passIndex = 0;
                // Sahne rengini _BlitTexture'a kopyalar; bu olmadan pass ekranı ezer.
                feature.fetchColorBuffer = true;
                feature.bindDepthStencilAttachment = false;

                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
                added++;
            }

            feature.passMaterial = mat;
            feature.requirements = ScriptableRenderPassInput.Depth;
            feature.fetchColorBuffer = true;
            feature.SetActive(true);

            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[BazdeFogSetup] Atmosfer sisi kuruldu. Yeni feature: {added}, materyal: {MatPath}");
    }
}
