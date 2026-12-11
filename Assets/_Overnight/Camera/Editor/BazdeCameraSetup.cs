using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Kamera gorevi kurulumu (stencil tabanli duvar arkasi silueti):
///  - "PlayerSilhouette" katmani (6) + oyuncu renderer'larini bu katmana tasima (tum sahneler)
///  - Iki Render Objects feature'i (mask + siluet), HER IKISI de PC ve Mobile renderer'da
///  - Mask (1. asama): ZTest LEqual, ColorMask 0, Stencil Replace 1 -> gorunen oyuncu pikselleri
///  - Siluet (2. asama): ZTest Greater, Stencil NotEqual 1 -> yalnizca duvar arkasi pikseller
/// Menu: Tools/Parkur/Kamera - Katman ve Duvar Arkasi Kurulumu
/// </summary>
public static class BazdeCameraSetup
{
    public const string SilhouetteLayerName = "PlayerSilhouette";
    public const int SilhouetteLayerIndex = 6;

    const string MaskShaderPath = "Assets/_Overnight/Camera/PlayerStencilMask.shader";
    const string SilhouetteShaderPath = "Assets/_Overnight/Camera/PlayerOccludedSilhouette.shader";
    const string MaskMatPath = "Assets/_Overnight/Camera/Mat_PlayerStencilMask.mat";
    const string SilhouetteMatPath = "Assets/_Overnight/Camera/Mat_PlayerOccludedSilhouette.mat";

    const string MaskFeatureName = "PlayerStencilMask";
    const string SilhouetteFeatureName = "PlayerOccludedSilhouette";

    // Onceki (ZTest Greater, stencil'siz) denemenin adlari: kurulumda temizlenir.
    static readonly string[] LegacyFeatureNames =
    {
        "Bazde Player Silhouette",
        "Bazde Player Silhouette Dither"
    };

    static readonly string[] RendererPaths =
    {
        "Assets/Settings/PC_Renderer.asset",
        "Assets/Settings/Mobile_Renderer.asset"
    };

    static readonly string[] ScenePaths =
    {
        "Assets/Scenes/Tutorial.unity",
        "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity", "Assets/Scenes/Level4.unity",
        "Assets/Scenes/Level5.unity", "Assets/Scenes/Level6.unity",
        "Assets/Scenes/Level7.unity", "Assets/Scenes/Level8.unity",
        "Assets/Scenes/Level9.unity", "Assets/Scenes/Level10.unity",
        "Assets/Scenes/Level11.unity", "Assets/Scenes/Level12.unity"
    };

    [MenuItem("Tools/Parkur/Kamera - Katman ve Duvar Arkasi Kurulumu")]
    public static void InstallAll()
    {
        EnsureLayer();
        var mask = EnsureMaterial(MaskMatPath, MaskShaderPath, false);
        var silhouette = EnsureMaterial(SilhouetteMatPath, SilhouetteShaderPath, true);
        EnsureFeatures(mask, silhouette);
        PatchPlayerLayersInAllScenes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BazdeCameraSetup] Stencil mask + siluet kurulumu tamam.");
    }

    // ---------------- Katman ----------------

    static void EnsureLayer()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) { Debug.LogError("TagManager okunamadi"); return; }

        var so = new SerializedObject(assets[0]);
        var layers = so.FindProperty("layers");
        if (layers == null) return;

        var entry = layers.GetArrayElementAtIndex(SilhouetteLayerIndex);
        if (string.IsNullOrEmpty(entry.stringValue) || entry.stringValue != SilhouetteLayerName)
        {
            // 6. katman bos degilse bos bir katman bul.
            int idx = SilhouetteLayerIndex;
            if (!string.IsNullOrEmpty(entry.stringValue) && entry.stringValue != SilhouetteLayerName)
            {
                for (int i = 8; i < layers.arraySize; i++)
                {
                    var e = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(e.stringValue)) { idx = i; break; }
                }
            }
            entry = layers.GetArrayElementAtIndex(idx);
            entry.stringValue = SilhouetteLayerName;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }

    static int ResolveLayerIndex()
    {
        int idx = LayerMask.NameToLayer(SilhouetteLayerName);
        return idx >= 0 ? idx : SilhouetteLayerIndex;
    }

    // ---------------- Materyaller ----------------

    static Material EnsureMaterial(string path, string shaderPath, bool silhouette)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        if (shader == null)
        {
            Debug.LogError("[BazdeCameraSetup] Shader bulunamadi: " + shaderPath);
            return null;
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else mat.shader = shader;

        if (silhouette)
        {
            mat.SetColor("_Color", new Color(1f, 0.82f, 0.25f, 1f));
            mat.SetFloat("_RimPower", 2.2f);
            mat.renderQueue = (int)RenderQueue.Geometry + 11;
        }
        else
        {
            mat.renderQueue = (int)RenderQueue.Geometry + 10;
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------------- Render Objects feature'lari ----------------

    static void EnsureFeatures(Material mask, Material silhouette)
    {
        int layer = ResolveLayerIndex();

        foreach (string path in RendererPaths)
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
            if (rendererData == null)
            {
                Debug.LogWarning("[BazdeCameraSetup] Renderer bulunamadi: " + path);
                continue;
            }

            RemoveLegacyFeatures(rendererData);

            // Feature sirasi ayni event'te onemli: once mask, sonra siluet.
            EnsureFeature(rendererData, MaskFeatureName, "UniversalForward", layer, mask,
                CompareFunction.LessEqual, false);
            EnsureFeature(rendererData, SilhouetteFeatureName, "UniversalForward", layer, silhouette,
                CompareFunction.Greater, true);

            EditorUtility.SetDirty(rendererData);
        }
    }

    static void RemoveLegacyFeatures(ScriptableRendererData rendererData)
    {
        var remove = new List<RenderObjects>();
        foreach (var f in rendererData.rendererFeatures)
        {
            if (f == null) continue;
            bool legacy = false;
            foreach (var n in LegacyFeatureNames)
                if (f.name == n) { legacy = true; break; }
            if (legacy) remove.Add(f as RenderObjects);
        }

        foreach (var f in remove)
        {
            rendererData.rendererFeatures.Remove(f);
            AssetDatabase.RemoveObjectFromAsset(f);
            Object.DestroyImmediate(f, true);
        }
    }

    static void EnsureFeature(ScriptableRendererData rendererData, string featureName, string passTag,
        int layer, Material mat, CompareFunction depthCompare, bool isSilhouette)
    {
        RenderObjects existing = null;
        foreach (var f in rendererData.rendererFeatures)
        {
            if (f != null && f.name == featureName && f is RenderObjects ro) { existing = ro; break; }
        }

        if (existing == null)
        {
            existing = ScriptableObject.CreateInstance<RenderObjects>();
            existing.name = featureName;
            AssetDatabase.AddObjectToAsset(existing, rendererData);
            rendererData.rendererFeatures.Add(existing);
        }

        var settings = existing.settings;
        settings.passTag = passTag;
        settings.Event = RenderPassEvent.AfterRenderingOpaques;
        settings.filterSettings.LayerMask = 1 << layer;
        settings.filterSettings.RenderQueueType = RenderQueueType.Opaque;
        settings.overrideMode = RenderObjects.RenderObjectsSettings.OverrideMaterialMode.Material;
        settings.overrideMaterial = mat;
        settings.overrideMaterialPassIndex = 0;
        settings.overrideDepthState = true;
        settings.depthCompareFunction = depthCompare;
        settings.enableWrite = false;
        existing.settings = settings;
        existing.SetActive(true);

        // Siluet kullanilmiyorsa derleyici uyarmasin.
        if (isSilhouette && mat == null) Debug.LogWarning("[BazdeCameraSetup] Siluet materyali yok.");

        EditorUtility.SetDirty(existing);
    }

    // ---------------- Sahne: oyuncu katmani ----------------

    static void PatchPlayerLayersInAllScenes()
    {
        int layer = ResolveLayerIndex();
        int patchedScenes = 0, patchedRenderers = 0;

        foreach (string scenePath in ScenePaths)
        {
            if (!File.Exists(scenePath)) continue;

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            bool dirty = false;

            foreach (var root in scene.GetRootGameObjects())
            {
                var controllers = root.GetComponentsInChildren<PlayerController>(true);
                foreach (var pc in controllers)
                {
                    foreach (var r in pc.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.gameObject.layer == layer) continue;
                        r.gameObject.layer = layer;
                        EditorUtility.SetDirty(r.gameObject);
                        patchedRenderers++;
                        dirty = true;
                    }
                }
            }

            if (dirty)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                patchedScenes++;
            }
        }

        Debug.Log($"[BazdeCameraSetup] Oyuncu katmani: {patchedRenderers} renderer, {patchedScenes} sahne.");
    }
}
