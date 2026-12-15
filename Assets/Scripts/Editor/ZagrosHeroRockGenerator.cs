using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ana menü kahramanı için üstü düz çimenli, yanları keskin low-poly fasetli
/// doğal Zagros yassı kayası (mesa) üretir ve asset olarak kaydeder.
/// </summary>
public static class ZagrosHeroRockGenerator
{
    private const string MeshDir = "Assets/Environment/Generated/Meshes";
    private const string MatDir = "Assets/Environment/Generated/Materials";
    private const string MeshPath = MeshDir + "/MenuHeroZagrosRock.asset";
    private const string StoneMatPath = MatDir + "/Mat_MenuRockStone.mat";
    private const string MossMatPath = MatDir + "/Mat_MenuRockMossTop.mat";

    public static GameObject CreateStylizedHeroRockMesa(Transform parent, Vector3 topCenterPos, string name = "HeroShowcaseIsland")
    {
        EnsureDir(MeshDir);
        EnsureDir(MatDir);

        Mesh mesh = BuildAndSaveRockMesh();
        Material stoneMat = CreateOrUpdateLitMat(StoneMatPath, new Color(0.50f, 0.47f, 0.42f, 1f), 0.08f);
        Material mossMat = CreateOrUpdateLitMat(MossMatPath, new Color(0.29f, 0.62f, 0.30f, 1f), 0.10f);

        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = topCenterPos;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { stoneMat, mossMat };

        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = mesh;

        return go;
    }

    private static Mesh BuildAndSaveRockMesh()
    {
        const int segs = 16;

        // 5 kaya gövdesi halkası (y=0 üst düz kaya yüzeyi; yanlardan fasetli taş kenar net görünür!)
        float[] ringY = { 0.0f, -0.36f, -1.45f, -3.05f, -4.65f };
        float[] ringR = { 3.15f, 3.36f, 3.85f, 4.35f, 3.90f };
        float[] ringTwist = { 0f, 0.08f, -0.06f, 0.10f, 0.02f };

        Vector3[,] rockRings = new Vector3[ringY.Length, segs];
        for (int r = 0; r < ringY.Length; r++)
        {
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f + ringTwist[r];
                float noise = 1f
                    + 0.095f * Mathf.Sin(a * 2f + 0.6f + r * 0.35f)
                    + 0.070f * Mathf.Cos(a * 3f - 0.9f + r * 0.55f)
                    + 0.040f * Mathf.Sin(a * 5f + 1.4f - r * 0.40f);
                float rad = ringR[r] * noise;
                float yJitter = (r > 0 && r < ringY.Length - 1)
                    ? 0.11f * Mathf.Sin(a * 3f + r * 1.7f)
                    : 0f;
                rockRings[r, i] = new Vector3(Mathf.Cos(a) * rad, ringY[r] + yJitter, Mathf.Sin(a) * rad);
            }
        }

        // Üst kaya yüzeyi + içinde doğal organik çimen/yosun yaması (kaya kenarları etraftan görünür!)
        Vector3[] topInner = new Vector3[segs];
        Vector3[] topOuter = new Vector3[segs];
        for (int i = 0; i < segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            float noise = 1f
                + 0.095f * Mathf.Sin(a * 2f + 0.6f)
                + 0.070f * Mathf.Cos(a * 3f - 0.9f)
                + 0.040f * Mathf.Sin(a * 5f + 1.4f);
            float mossNoise = 1f
                + 0.12f * Mathf.Cos(a * 3f + 0.4f)
                + 0.07f * Mathf.Sin(a * 5f - 0.7f);
            float innerR = 2.25f * mossNoise;
            float outerR = 2.60f * mossNoise;
            topInner[i] = new Vector3(Mathf.Cos(a) * innerR, 0.035f, Mathf.Sin(a) * innerR);
            topOuter[i] = new Vector3(Mathf.Cos(a) * outerR, -0.01f, Mathf.Sin(a) * outerR);
        }

        var verts = new List<Vector3>(1024);
        var uvs = new List<Vector2>(1024);
        var stoneTris = new List<int>(1024);
        var mossTris = new List<int>(512);

        void AddTri(List<int> target, Vector3 a, Vector3 b, Vector3 c)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            uvs.Add(new Vector2(a.x * 0.15f + 0.5f, a.z * 0.15f + 0.5f));
            uvs.Add(new Vector2(b.x * 0.15f + 0.5f, b.z * 0.15f + 0.5f));
            uvs.Add(new Vector2(c.x * 0.15f + 0.5f, c.z * 0.15f + 0.5f));
            target.Add(idx);
            target.Add(idx + 1);
            target.Add(idx + 2);
        }

        // Submesh 0: Kaya yan duvarları (dışa bakan saat yönü winding)
        for (int r = 0; r < ringY.Length - 1; r++)
        {
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                Vector3 tl = rockRings[r, i];
                Vector3 tr = rockRings[r, next];
                Vector3 bl = rockRings[r + 1, i];
                Vector3 br = rockRings[r + 1, next];

                if ((i + r) % 2 == 0)
                {
                    AddTri(stoneTris, tl, tr, br);
                    AddTri(stoneTris, tl, br, bl);
                }
                else
                {
                    AddTri(stoneTris, tl, tr, bl);
                    AddTri(stoneTris, tr, br, bl);
                }
            }
        }

        // Kaya üst düz taş yüzeyi (+Y normal, çimen yamasının etrafında geniş taş çerçeve bırakır)
        Vector3 stoneTopCenter = Vector3.zero;
        for (int i = 0; i < segs; i++)
        {
            int next = (i + 1) % segs;
            AddTri(stoneTris, stoneTopCenter, rockRings[0, next], rockRings[0, i]);
        }

        // Kaya alt kapağı
        Vector3 bottomCenter = new Vector3(0f, ringY[ringY.Length - 1], 0f);
        int lastRing = ringY.Length - 1;
        for (int i = 0; i < segs; i++)
        {
            int next = (i + 1) % segs;
            AddTri(stoneTris, bottomCenter, rockRings[lastRing, i], rockRings[lastRing, next]);
        }

        // Submesh 1: Kaya üstündeki doğal çimen/yosun yaması
        Vector3 topCenter = new Vector3(0f, 0.035f, 0f);
        for (int i = 0; i < segs; i++)
        {
            int next = (i + 1) % segs;
            // Üst düz çimen (+Y normal)
            AddTri(mossTris, topCenter, topInner[next], topInner[i]);

            // Kaya yüzeyine yumuşak inen çimen kenarı
            AddTri(mossTris, topInner[i], topInner[next], topOuter[next]);
            AddTri(mossTris, topInner[i], topOuter[next], topOuter[i]);
        }

        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        Mesh mesh = existing != null ? existing : new Mesh { name = "MenuHeroZagrosRock" };
        mesh.Clear();
        mesh.subMeshCount = 2;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(stoneTris, 0);
        mesh.SetTriangles(mossTris, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (existing == null)
            AssetDatabase.CreateAsset(mesh, MeshPath);
        else
            EditorUtility.SetDirty(mesh);

        return mesh;
    }

    private static Material CreateOrUpdateLitMat(string path, Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (shader != null)
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureDir(string dir)
    {
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }
}
