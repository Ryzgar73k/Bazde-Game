using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tüm levellerdeki (Level 1–10) döner silindirleri manuel sahne düzenlemelerine dokunmadan günceller:
/// 1) Uçları yuvarlak CapsuleCollider yerine tüm boyu uçtan uca düz kaplayan Cylinder MeshCollider ekler.
/// 2) Açık duran iki ucu (ön ve arka) beyaz düz kapaklarla (EndCap_Front / EndCap_Back) kapatır.
/// </summary>
[InitializeOnLoad]
public static class Level5CylinderFixTool
{
    private const string PendingAllMarker = "Assets/Environment/Generated/.pending_fix_all_cylinders";

    static Level5CylinderFixTool()
    {
        EditorApplication.delayCall += TryRunPendingFix;
    }

    static void TryRunPendingFix()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(PendingAllMarker)) return;

        try { File.Delete(PendingAllMarker); } catch { return; }

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isDirty)
        {
            bool ok = EditorUtility.DisplayDialog(
                "Tüm Silindir Düzeltmesi",
                "Tüm levellerdeki (Level 1–10) döner silindirlere uçtan uca düz collider ve beyaz kapak uygulanacak.\nAçık sahnedeki değişiklikler önce kaydedilsin mi?",
                "Kaydet ve Tümüne Uygula",
                "İptal (Daha Sonra Menüden Uygula)");
            if (!ok) return;
            EditorSceneManager.SaveScene(active);
        }

        FixAllLevelsCylinders();
    }

    [MenuItem("Tools/Parkur/Tum Levellerdeki Silindirleri Duzelt (Beyaz Kapak + Tam Collider)")]
    public static void FixAllLevelsCylinders()
    {
        string prevScenePath = SceneManager.GetActiveScene().path;
        int totalFixed = 0;
        int touchedScenes = 0;

        foreach (string scenePath in KayKitLevelKit.BuildScenePaths)
        {
            if (!File.Exists(scenePath)) continue;

            Scene s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!s.IsValid()) continue;

            int sceneCount = 0;
            foreach (var root in s.GetRootGameObjects())
            {
                foreach (var cyl in root.GetComponentsInChildren<RotatingCylinderObstacle>(true))
                {
                    if (cyl == null) continue;
                    UpgradeCylinder(cyl.gameObject);
                    sceneCount++;
                }
            }

            if (sceneCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s);
                totalFixed += sceneCount;
                touchedScenes++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[CylinderFixTool] Toplam {touchedScenes} sahnede {totalFixed} döner silindir güncellendi (uçtan uca düz collider + beyaz kapak)!");

        if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
    }

    public static void UpgradeCylinder(GameObject roller)
    {
        float radius = 0.96f * 1.15f;
        float totalLen = 8.0f;

        var oldCap = roller.GetComponent<CapsuleCollider>();
        if (oldCap != null)
        {
            radius = oldCap.radius;
            totalLen = oldCap.height;
            Object.DestroyImmediate(oldCap);
        }
        else
        {
            Transform existingFlat = roller.transform.Find("FlatCylinderCollider");
            if (existingFlat != null)
            {
                radius = existingFlat.localScale.x * 0.5f;
                totalLen = existingFlat.localScale.y * 2.0f;
            }
        }

        RemoveChildIfExists(roller.transform, "FlatCylinderCollider");
        RemoveChildIfExists(roller.transform, "EndCap_Front");
        RemoveChildIfExists(roller.transform, "EndCap_Back");

        var tempPrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Mesh cylinderMesh = tempPrim.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(tempPrim);

        // 1. Uçtan uca düz silindir MeshCollider (convex=true)
        var colGO = new GameObject("FlatCylinderCollider");
        colGO.transform.SetParent(roller.transform, false);
        colGO.transform.localPosition = Vector3.zero;
        colGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        colGO.transform.localScale = new Vector3(radius * 2.0f, totalLen * 0.5f, radius * 2.0f);
        var mc = colGO.AddComponent<MeshCollider>();
        mc.sharedMesh = cylinderMesh;
        mc.convex = true;

        // 2. İki ucu kapatan beyaz düz kapaklar
        Material whiteCapMat = GetWhiteCapMaterial();
        float halfLen = totalLen * 0.5f;
        float capRadius = radius * 1.01f;
        CreateEndCap(roller.transform, "EndCap_Front", new Vector3(0f, 0f, -halfLen + 0.04f), capRadius, cylinderMesh, whiteCapMat);
        CreateEndCap(roller.transform, "EndCap_Back", new Vector3(0f, 0f, halfLen - 0.04f), capRadius, cylinderMesh, whiteCapMat);

        EditorUtility.SetDirty(roller);
    }

    static void CreateEndCap(Transform parent, string name, Vector3 localPos, float radius, Mesh mesh, Material mat)
    {
        var cap = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        cap.transform.SetParent(parent, false);
        cap.transform.localPosition = localPos;
        cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cap.transform.localScale = new Vector3(radius * 2.0f, 0.06f, radius * 2.0f);

        cap.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = cap.GetComponent<MeshRenderer>();
        if (mat != null) mr.sharedMaterial = mat;
    }

    static Material GetWhiteCapMaterial()
    {
        var shared = KurdistanEnvironmentAssets.EnsureSharedAssets();
        return shared.AccentWhiteMat;
    }

    static void RemoveChildIfExists(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
    }
}
