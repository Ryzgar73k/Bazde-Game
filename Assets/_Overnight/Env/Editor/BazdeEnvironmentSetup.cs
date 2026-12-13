using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Cevre dekorumuz icin mevcut proje varliklarini (BOXOPHOBIC low-poly paketi) hazirlar.
/// Kaya/foliyaj icin prosedurel mesh URETILMEZ; yalnizca paketteki FBX meshleri Mesh
/// varligina kopyalanir ve calisma zamaninda Resources.Load ile kullanilabilir hale gelir.
///
/// Calistirma: Tools/Parkur/Cevre - Foliage Varliklarini Hazirla
/// </summary>
public static class BazdeEnvironmentSetup
{
    const string SourceMeshDir = "Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Meshes";
    const string EnvRoot = "Assets/_Overnight/Env";
    const string ResourcesDir = EnvRoot + "/Resources";

    struct MeshSource
    {
        public string fbx;
        public string assetName;
        public bool yUp; // paket modelleri Z-up; -90 X donusu gerekir
    }

    static readonly MeshSource[] Sources =
    {
        new MeshSource { fbx = "LowPoly - Grass A.FBX", assetName = "FoliageGrassA", yUp = false },
        new MeshSource { fbx = "LowPoly - Grass B.FBX", assetName = "FoliageGrassB", yUp = false },
        new MeshSource { fbx = "LowPoly - FirTree A.FBX", assetName = "FoliageSaplingA", yUp = false },
        new MeshSource { fbx = "LowPoly - Rock A.FBX", assetName = "FoliageStoneA", yUp = false },
    };

    [MenuItem("Tools/Parkur/Cevre - Foliage Varliklarini Hazirla")]
    public static void Prepare()
    {
        EnsureFolders();
        var report = new System.Text.StringBuilder();

        foreach (var src in Sources)
        {
            string fbxPath = SourceMeshDir + "/" + src.fbx;
            Mesh mesh = LoadFirstMesh(fbxPath);
            if (mesh == null)
            {
                report.AppendLine("EKSIK MESH: " + fbxPath);
                continue;
            }

            string assetPath = ResourcesDir + "/" + src.assetName + ".asset";
            var copy = Object.Instantiate(mesh);
            copy.name = src.assetName;

            // Z-up kaynaklari Unity'nin Y-up duzenine cevir (mesh kopyasina, FBX'e dokunmadan).
            if (!src.yUp) RotateMeshX(copy, -90f);

            copy.RecalculateBounds();

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                // Ayni varlik varsa icerigini guncelle (referanslar bozulmasin).
                EditorUtility.CopySerialized(copy, existing);
                existing.name = src.assetName;
                Object.DestroyImmediate(copy);
            }
            else
            {
                AssetDatabase.CreateAsset(copy, assetPath);
            }

            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            report.AppendLine(string.Format("{0,-18} vertex={1,4} bounds={2}",
                src.assetName, saved.vertexCount, saved.bounds.size.ToString("F2")));
        }

        var grassMatA = EnsureGrassMaterial("Mat_FoliageGrassA", new Color(0.38f, 0.68f, 0.26f));
        var grassMatB = EnsureGrassMaterial("Mat_FoliageGrassB", new Color(0.30f, 0.60f, 0.21f));
        var saplingMat = EnsureGrassMaterial("Mat_FoliageSapling", new Color(0.18f, 0.45f, 0.20f));
        var stoneMat = EnsureGrassMaterial("Mat_FoliageStone", new Color(0.42f, 0.40f, 0.37f));

        // Kus materyalleri calisma zamaninda (prosedurel kus mesh'i icin) yuklenir,
        // bu yuzden Resources klasorunde dururlar.
        var birdDark = EnsureRuntimeMaterial(ResourcesDir + "/Mat_BirdDark.asset", "Mat_BirdDark",
            new Color(0.19f, 0.15f, 0.12f));
        var birdLight = EnsureRuntimeMaterial(ResourcesDir + "/Mat_BirdLight.asset", "Mat_BirdLight",
            new Color(0.72f, 0.66f, 0.55f));

        report.AppendLine("materyaller: " + string.Join(", ",
            new[] { grassMatA, grassMatB, saplingMat, stoneMat, birdDark, birdLight }));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BazdeEnvironmentSetup]\n" + report);
    }

    [MenuItem("Tools/Parkur/Cevre - Foliage Dogrula")]
    public static void Verify()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var src in Sources)
        {
            string assetPath = ResourcesDir + "/" + src.assetName + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            sb.AppendLine((mesh != null ? "OK  " : "YOK ") + src.assetName +
                (mesh != null ? "  vertex=" + mesh.vertexCount + "  boyut=" + mesh.bounds.size.ToString("F2") : ""));
        }
        foreach (var n in new[] { "Mat_FoliageGrassA", "Mat_FoliageGrassB", "Mat_FoliageSapling", "Mat_FoliageStone" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(ResourcesDir + "/" + n + ".mat");
            sb.AppendLine((m != null ? "OK  " : "YOK ") + n + (m != null ? "  shader=" + m.shader.name : ""));
        }
        Debug.Log("[BazdeEnvironmentSetup Verify]\n" + sb);
    }

    static void EnsureFolders()
    {
        CreateFolder("Assets", "_Overnight");
        CreateFolder(EnvRoot, "Resources");
    }

    static void CreateFolder(string parent, string name)
    {
        string p = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder(parent, name);
    }

    static Mesh LoadFirstMesh(string fbxPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var a in assets)
            if (a is Mesh m) return m;
        return null;
    }

    /// <summary>Mesh vertexlerini X ekseninde dondurur (offset'i de tasir).</summary>
    static void RotateMeshX(Mesh mesh, float degrees)
    {
        var verts = mesh.vertices;
        var normals = mesh.normals;
        var q = Quaternion.Euler(degrees, 0f, 0f);

        for (int i = 0; i < verts.Length; i++) verts[i] = q * verts[i];

        if (normals != null && normals.Length == verts.Length)
            for (int i = 0; i < normals.Length; i++) normals[i] = q * normals[i];

        // Winding: negatif olcekli donus oldugu icin ucgen sirasi cevrilir.
        mesh.vertices = verts;
        if (normals != null && normals.Length == verts.Length) mesh.normals = normals;

        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var tris = mesh.GetTriangles(s);
            for (int i = 0; i < tris.Length; i += 3)
            {
                int t = tris[i + 1];
                tris[i + 1] = tris[i + 2];
                tris[i + 2] = t;
            }
            mesh.SetTriangles(tris, s);
        }

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    static string EnsureRuntimeMaterial(string assetPath, string name, Color color)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }

        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", 0.12f);
        mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return name;
    }

    static string EnsureGrassMaterial(string name, Color color)
    {
        string path = ResourcesDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", 0.05f);
        mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // iki yuzlu: ince yaprak/bicak
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return name;
    }
}
