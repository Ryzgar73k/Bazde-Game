using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ortam görsel düzeltmeleri (her biri ayrı menüden çalıştırılabilir):
///  A) Dağ/tepe ağlarında kopuk ve testere dişli kar hattını temizler.
///  B) Ağaç ve kayaları vadi yamacı yüzeyine oturtur (gömülü/havada kalanları düzeltir).
///  C) Yön tabelalarının meşale/bayrak/platformlarla çakışmasını giderir ve
///     platforma gömük yay pedlerini yüzeye çıkarır.
/// </summary>
public static class BazdeVisualFixes
{
    const string MeshFolder = "Assets/Environment/Generated/Meshes";

    static readonly string[] AllScenePaths =
    {
        "Assets/Scenes/Tutorial.unity",
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity",
        "Assets/Scenes/Level4.unity",
        "Assets/Scenes/Level5.unity",
        "Assets/Scenes/Level6.unity",
        "Assets/Scenes/Level7.unity",
        "Assets/Scenes/Level8.unity",
        "Assets/Scenes/Level9.unity",
        "Assets/Scenes/Level10.unity",
        "Assets/Scenes/Level11.unity",
        "Assets/Scenes/Level12.unity"
    };

    // ------------------------------------------------------------------
    // A) KAR HATTI
    // ------------------------------------------------------------------
    [MenuItem("Tools/Parkur/A - Kar Hattini Duzelt")]
    public static void FixSnowLines()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[BazdeVisualFixes] Play Mode sırasında çalıştırılamaz.");
            return;
        }

        int fixedCount = 0;
        string[] guids = AssetDatabase.FindAssets("t:Mesh", new[] { MeshFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!file.StartsWith("MountainRing_L") && !file.StartsWith("ValleyRim_L")) continue;

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null || mesh.subMeshCount != 3) continue;

            int level = ParseLevel(file);
            if (ReclassifySnow(mesh, level))
            {
                EditorUtility.SetDirty(mesh);
                fixedCount++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[BazdeVisualFixes] Kar hattı düzeltilen dağ ağı: {fixedCount}.");
    }

    static int ParseLevel(string name)
    {
        int i = name.LastIndexOf("_L", System.StringComparison.Ordinal);
        if (i < 0) return 1;
        int value;
        return int.TryParse(name.Substring(i + 2), out value) ? value : 1;
    }

    static bool ReclassifySnow(Mesh mesh, int level)
    {
        Vector3[] verts = mesh.vertices;
        var tris = new List<int>[3];
        for (int s = 0; s < 3; s++) tris[s] = new List<int>(mesh.GetTriangles(s));

        // Mevcut kar üçgenlerinin en alt kotu eşik kabul edilir.
        float snowThreshold = float.PositiveInfinity;
        for (int i = 0; i + 2 < tris[2].Count; i += 3)
        {
            float cy = (verts[tris[2][i]].y + verts[tris[2][i + 1]].y + verts[tris[2][i + 2]].y) / 3f;
            if (cy < snowThreshold) snowThreshold = cy;
        }
        if (float.IsPositiveInfinity(snowThreshold)) return false;

        var result = new List<int>[3] { new List<int>(), new List<int>(), new List<int>() };
        bool changed = false;

        for (int s = 0; s < 3; s++)
        {
            var list = tris[s];
            for (int i = 0; i + 2 < list.Count; i += 3)
            {
                Vector3 a = verts[list[i]];
                Vector3 b = verts[list[i + 1]];
                Vector3 c = verts[list[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (n.sqrMagnitude < 0.0001f) n = Vector3.up;

                float minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                float maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float cy = (a.y + b.y + c.y) / 3f;

                // Doğal ve sürekli kar sınırı için hafif yatay gürültü.
                float angle = Mathf.Atan2(c.z, c.x);
                float wobble = (Mathf.PerlinNoise(angle * 0.35f + level * 1.73f, level * 3.11f) - 0.5f) * 2.6f;

                int target;
                if (n.y >= 0.56f && minY >= snowThreshold + wobble)
                    target = 2; // kar: üçgenin TAMAMI eşiğin üstünde olmalı -> sarkık beyaz dikenler oluşmaz
                else if (n.y < 0.76f || maxY >= snowThreshold * 0.72f)
                    target = 1; // kaya
                else
                    target = 0; // etek

                if (target != s) changed = true;
                result[target].Add(list[i]);
                result[target].Add(list[i + 1]);
                result[target].Add(list[i + 2]);
            }
        }

        if (!changed) return false;

        for (int i = 0; i < 3; i++)
            mesh.SetTriangles(result[i], i, false);

        mesh.RecalculateBounds();
        return true;
    }

    // ------------------------------------------------------------------
    // B) AĞAÇ / KAYA ZEMİNE OTURTMA
    // ------------------------------------------------------------------
    [MenuItem("Tools/Parkur/B - Agac ve Kayalari Zemine Oturt")]
    public static void SnapNatureToGround()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        string previous = SceneManager.GetActiveScene().path;
        int moved = 0;

        foreach (string path in AllScenePaths)
        {
            if (!System.IO.File.Exists(path)) continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Transform rim = FindDeep(scene, "ValleyRim");
            if (rim == null) continue;

            var mf = rim.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            var collider = rim.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mf.sharedMesh;

            bool changed = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    bool isTree = t.name.StartsWith("FirTree_");
                    bool isRock = t.name.StartsWith("ValleyRock_");
                    if (!isTree && !isRock) continue;

                    var r = t.GetComponentInChildren<Renderer>(true);
                    if (r == null) continue;

                    var origin = new Vector3(r.bounds.center.x, 400f, r.bounds.center.z);
                    var hits = Physics.RaycastAll(origin, Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore);
                    float ground = float.NaN;
                    foreach (var h in hits)
                    {
                        if (h.collider == collider) { ground = h.point.y; break; }
                    }
                    if (float.IsNaN(ground)) continue;

                    float sink = isTree ? 0.18f : 0.45f;
                    float delta = ground - r.bounds.min.y + sink;
                    if (Mathf.Abs(delta) < 0.08f) continue;

                    t.position += new Vector3(0f, delta, 0f);
                    EditorUtility.SetDirty(t);
                    moved++;
                    changed = true;
                }
            }

            Object.DestroyImmediate(collider);
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        Debug.Log($"[BazdeVisualFixes] Zemine oturtulan ağaç/kaya: {moved}.");
        if (!string.IsNullOrEmpty(previous) && System.IO.File.Exists(previous))
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
    }

    // ------------------------------------------------------------------
    // C) TABELA ÇAKIŞMALARI + GÖMÜK YAY PEDLERİ
    // ------------------------------------------------------------------
    [MenuItem("Tools/Parkur/C - Tabela Cakismalarini Gider")]
    public static void FixSignOverlaps()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        string previous = SceneManager.GetActiveScene().path;
        int movedSigns = 0;
        int raisedPads = 0;

        foreach (string path in AllScenePaths)
        {
            if (!System.IO.File.Exists(path)) continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool changed = false;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (IsArrowSign(t) && ResolveSignOverlap(t))
                    {
                        movedSigns++;
                        changed = true;
                    }
                }
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var rootT in root.GetComponentsInChildren<Transform>(true))
                {
                    string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(rootT.gameObject);
                    if (string.IsNullOrEmpty(prefab) || prefab.IndexOf("spring_pad", System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                    var r = rootT.GetComponentInChildren<Renderer>(true);
                    if (r == null) continue;

                    var origin = new Vector3(r.bounds.center.x, r.bounds.max.y + 6f, r.bounds.center.z);
                    var hits = Physics.RaycastAll(origin, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
                    float surface = float.NaN;
                    foreach (var h in hits)
                    {
                        if (h.collider.transform.IsChildOf(rootT)) continue;
                        if (h.collider.isTrigger) continue;
                        if (h.collider.bounds.size.y > 20f) continue;
                        surface = h.point.y;
                        break;
                    }
                    if (float.IsNaN(surface)) continue;

                    float delta = surface - r.bounds.min.y + 0.02f;
                    if (delta > 0.2f)
                    {
                        rootT.position += new Vector3(0f, delta, 0f);
                        EditorUtility.SetDirty(rootT);
                        raisedPads++;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        Debug.Log($"[BazdeVisualFixes] Kaydırılan tabela: {movedSigns}, yüzeye alınan yay: {raisedPads}.");
        if (!string.IsNullOrEmpty(previous) && System.IO.File.Exists(previous))
            EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
    }

    static bool IsArrowSign(Transform t)
    {
        var r = t.GetComponentInChildren<Renderer>(true);
        if (r == null) return false;
        string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
        return !string.IsNullOrEmpty(prefab) &&
               prefab.IndexOf("signage_arrows_", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
               PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject) == t.gameObject;
    }

    static bool ResolveSignOverlap(Transform sign)
    {
        var renderer = sign.GetComponentInChildren<Renderer>(true);
        if (renderer == null) return false;

        Bounds startBounds = renderer.bounds;
        if (!HasBlockingOverlap(sign, renderer, 0.9f)) return false;

        Vector3 basePos = sign.position;
        Vector3 away = Vector3.zero;
        foreach (var col in FindBlockers(sign, renderer, 0f))
        {
            away += startBounds.center - col.bounds.center;
        }
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = sign.right;
        away.Normalize();

        Vector3[] dirs = { sign.right, -sign.right, away, -away, sign.forward, -sign.forward };
        float[] distances = { 1.2f, 1.8f, 2.4f, 3.0f };

        foreach (float dist in distances)
        {
            foreach (var dir in dirs)
            {
                Vector3 candidate = basePos + dir * dist;
                float ground;
                if (!TryFindGround(sign, candidate, basePos.y + 0.2f, out ground)) continue;
                sign.position = new Vector3(candidate.x, ground, candidate.z);

                if (!HasBlockingOverlap(sign, renderer, 0.9f))
                {
                    EditorUtility.SetDirty(sign);
                    return true;
                }
            }
        }

        sign.position = basePos;
        Debug.LogWarning($"[BazdeVisualFixes] Tabela çakışması çözülemedi: {sign.name} ({sign.position})");
        return false;
    }

    static List<Collider> FindBlockers(Transform sign, Renderer renderer, float margin)
    {
        var blockers = new List<Collider>();
        Bounds b = renderer.bounds;
        var hits = Physics.OverlapBox(b.center, b.extents + Vector3.one * margin, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h == null) continue;
            if (h.transform.IsChildOf(sign) || sign.IsChildOf(h.transform)) continue;
            if (h.bounds.size.y < 1.1f) continue;      // zemin/platform
            if (h.bounds.size.magnitude > 30f) continue; // dağ/vadi ağı
            blockers.Add(h);
        }
        return blockers;
    }

    static bool HasBlockingOverlap(Transform sign, Renderer renderer, float margin)
    {
        return FindBlockers(sign, renderer, margin).Count > 0;
    }

    static bool TryFindGround(Transform self, Vector3 worldPos, float expectedY, out float groundY)
    {
        groundY = expectedY;
        var origin = new Vector3(worldPos.x, expectedY + 4f, worldPos.z);
        var hits = Physics.RaycastAll(origin, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit.collider.transform.IsChildOf(self)) continue;
            if (Mathf.Abs(hit.point.y - expectedY) > 1.2f) continue;
            if (hit.collider.bounds.size.y > 20f) continue;
            groundY = hit.point.y + 0.005f;
            return true;
        }
        return false;
    }

    static Transform FindDeep(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }
}
