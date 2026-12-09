using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Tüm bölümleri (Level 1–12) mobil performans için manuel sahne düzenlemelerini bozmadan optimize eder:
/// 1) Level 2–12'de WavySeaSurface'ı yalnızca görünen vadi/dağ çemberi kadar daraltır (Level 1'deki manuel ayara dokunmaz).
/// 2) Uzak dekoratif objelerde (ağaç, kaya, bulut, kartal, deniz) gereksiz gölge hesaplamasını kapatır.
/// 3) Sabit çevre objelerini BatchingStatic işaretler (draw call azaltır).
/// 4) Tüm Point Light'larda mobil FPS düşmanı olan gölgeyi kapatır.
/// </summary>
[InitializeOnLoad]
public static class MobilePerformanceOptimizer
{
    private const string PendingMarker = "Assets/Environment/Generated/.pending_optimize_all_levels";

    static MobilePerformanceOptimizer()
    {
        EditorApplication.delayCall += TryRunPending;
    }

    static void TryRunPending()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(PendingMarker)) return;

        try { File.Delete(PendingMarker); } catch { return; }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isDirty)
        {
            bool ok = EditorUtility.DisplayDialog(
                "Mobil Performans Optimizasyonu",
                "Tüm bölümlerde (Level 1–12) deniz boyutu daraltma, gölge/batching ve ışık optimizasyonları uygulanacak.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Optimize Et",
                "İptal (Daha Sonra Menüden Çalıştır)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        OptimizeAllLevels();
    }

    [MenuItem("Tools/Parkur/Tum Levelleri Mobil Icin Optimize Et")]
    public static void OptimizeAllLevels()
    {
        string prevScenePath = SceneManager.GetActiveScene().path;
        int optimizedScenes = 0;

        foreach (string scenePath in KayKitLevelKit.BuildScenePaths)
        {
            if (!File.Exists(scenePath)) continue;

            Scene s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!s.IsValid()) continue;

            bool isLevel1 = scenePath.EndsWith("Level1.unity", System.StringComparison.OrdinalIgnoreCase);
            bool changed = OptimizeScene(s, cropSea: !isLevel1);

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s);
                optimizedScenes++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[MobilePerformanceOptimizer] Toplam {optimizedScenes} sahne mobil performans için optimize edildi!");

        if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
    }

    static bool OptimizeScene(Scene scene, bool cropSea)
    {
        bool changed = false;

        // Parkur sınırlarını hesapla (denizi yalnızca görünen alana sığdırmak için)
        Bounds courseBounds = new Bounds(Vector3.zero, new Vector3(60f, 20f, 60f));
        bool boundsInit = false;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == KurdistanEnvironmentBuilder.EnvRootName || root.name == "--- GAMEPLAY & MANAGERS ---")
                continue;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!boundsInit) { courseBounds = r.bounds; boundsInit = true; }
                else courseBounds.Encapsulate(r.bounds);
            }
        }

        // WavySeaPlane mesh'i 1100m genişliğinde (halfExtent = 550f).
        // Görünür vadi için parkur yarıçapı + 95m yeterli!
        float neededHalfX = Mathf.Clamp(courseBounds.extents.x + 95f, 130f, 260f);
        float neededHalfZ = Mathf.Clamp(courseBounds.extents.z + 95f, 130f, 260f);
        float scaleX = Mathf.Clamp(neededHalfX / 550f, 0.24f, 0.48f);
        float scaleZ = Mathf.Clamp(neededHalfZ / 550f, 0.24f, 0.48f);

        foreach (var root in scene.GetRootGameObjects())
        {
            // 1. Point Light optimizasyonu (mobilde nokta ışık gölgeleri kapalı, aşırı menzil sınırlı)
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (l.type == LightType.Point)
                {
                    if (l.shadows != LightShadows.None) { l.shadows = LightShadows.None; changed = true; }
                    if (l.range > 18f) { l.range = 18f; changed = true; }
                }
            }

            // 2. Çevre kökündeki deniz, ağaç, kaya, bulut, kartal optimizasyonları
            if (root.name != KurdistanEnvironmentBuilder.EnvRootName) continue;

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (cropSea && t.name == "WavySeaSurface")
                {
                    t.localScale = new Vector3(scaleX, 1f, scaleZ);
                    t.position = new Vector3(courseBounds.center.x, t.position.y, courseBounds.center.z);
                    EditorUtility.SetDirty(t);
                    changed = true;
                }

                if (t.name.StartsWith("FirTree_"))
                {
                    Vector3 e = t.localEulerAngles;
                    if (Mathf.Abs(Mathf.DeltaAngle(e.x, -90f)) > 5f)
                    {
                        t.localRotation = Quaternion.Euler(-90f, e.y, 0f);
                        // Gövde tabanı kayaya/yamaca otursun
                        Vector3 p = t.position;
                        p.y -= 0.6f;
                        t.position = p;
                        EditorUtility.SetDirty(t);
                        changed = true;
                    }
                }

                bool isDecor = t.name.StartsWith("FirTree_")
                    || t.name.StartsWith("Rock_")
                    || t.name.StartsWith("Cloud_")
                    || t.name.StartsWith("MountainEagle_")
                    || t.name == "WavySeaSurface"
                    || t.name.EndsWith("_RockRoot");

                if (isDecor)
                {
                    var mr = t.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        if (mr.shadowCastingMode != ShadowCastingMode.Off) { mr.shadowCastingMode = ShadowCastingMode.Off; changed = true; }
                        if (mr.receiveShadows) { mr.receiveShadows = false; changed = true; }
                    }
                }

                bool isStaticEnv = t.name.StartsWith("FirTree_")
                    || t.name.StartsWith("Rock_")
                    || t.name.EndsWith("_RockRoot")
                    || t.name == "ValleyRim"
                    || t.name == "HorizonMountainRange";

                if (isStaticEnv && !GameObjectUtility.AreStaticEditorFlagsSet(t.gameObject, StaticEditorFlags.BatchingStatic))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                    changed = true;
                }
            }
        }

        return changed;
    }
}
