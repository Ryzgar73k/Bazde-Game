using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bölüm üzerinde surekli suzulen kus surusu. Kanatlar gercekten cirpar: govde ve iki kanat
/// ayri mesh olarak uretilir, kanatlar omuz noktasindan doner. Boylece uzaktan "donmus ucak"
/// gibi degil, canli kus gibi gorunur.
///
/// Kus mesh'i C# ile prosedurel uretilir (bu gorevde kus icin serbest); kaya/foliyaj meshleri
/// ise mevcut paket varliklaridir. Malzemeler Resources'tan yuklenir (Mat_BirdDark/Mat_BirdLight).
/// </summary>
[DefaultExecutionOrder(55)]
public class NatureBirdFlock : MonoBehaviour
{
    class Bird
    {
        public Transform root;
        public Transform wingL;
        public Transform wingR;
        public Vector3 center;
        public float radius;
        public float height;
        public float speed;
        public float phase;
        public float flapRate;
        public float flapPhase;
        public float glideBias;
        public int direction;
    }

    [Header("Suru")]
    public int birdCount = 6;
    [Tooltip("Ucus halkasinin yaricapi (metre).")]
    public Vector2 radiusRange = new Vector2(26f, 52f);
    [Tooltip("Parkur ust yuzeyine gore ucus yuksekligi.")]
    public Vector2 heightRange = new Vector2(11f, 20f);
    public float orbitSpeed = 0.20f;

    [Header("Kanat")]
    public float flapAngle = 46f;
    public Vector2 flapRateRange = new Vector2(7.5f, 11.5f);

    readonly List<Bird> birds = new List<Bird>();
    Transform container;
    Material matDark;
    Material matLight;

    static NatureBirdFlock instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureExists();
    }

    /// <summary>
    /// Tek ornek. Editor'de "Reload Domain" kapaliyken statik alan eski oturumdan
    /// kalabildigi icin once sahnede canli ornek aranir (cift suru olusmasin).
    /// </summary>
    public static NatureBirdFlock EnsureExists()
    {
        if (instance != null) return instance;

        var existing = Object.FindAnyObjectByType<NatureBirdFlock>();
        if (existing != null)
        {
            instance = existing;
            return instance;
        }

        var go = new GameObject("NatureBirdFlock");
        return go.AddComponent<NatureBirdFlock>(); // Awake gerisini yapar
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        LoadMaterials();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Rebuild(SceneManager.GetActiveScene());
    }

    void LoadMaterials()
    {
        matDark = Resources.Load<Material>("Mat_BirdDark");
        matLight = Resources.Load<Material>("Mat_BirdLight");

        if (matDark == null || matLight == null)
        {
            // Resources yoksa (or. eski build) sahne malzemesinden turet.
            var fallback = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (fallback != null)
            {
                if (matDark == null) matDark = new Material(fallback) { color = new Color(0.19f, 0.15f, 0.12f) };
                if (matLight == null) matLight = new Material(fallback) { color = new Color(0.72f, 0.66f, 0.55f) };
            }
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Rebuild(scene);
    }

    public void Rebuild(Scene scene)
    {
        Clear();
        if (matDark == null) return;

        if (!TryCourseCenter(scene, out Vector3 center, out float topY))
        {
            var cam = Camera.main;
            if (cam == null) return;
            center = cam.transform.position;
            topY = cam.transform.position.y;
        }

        container = new GameObject("Birds").transform;
        container.SetParent(transform, false);

        Mesh body = BuildBodyMesh();
        Mesh wingL = BuildWingMesh(-1f);
        Mesh wingR = BuildWingMesh(1f);

        var rng = new System.Random(4242 + scene.name.GetHashCode());
        for (int i = 0; i < birdCount; i++)
        {
            var bird = new Bird
            {
                center = center,
                radius = Mathf.Lerp(radiusRange.x, radiusRange.y, (float)rng.NextDouble()),
                height = topY + Mathf.Lerp(heightRange.x, heightRange.y, (float)rng.NextDouble()),
                speed = orbitSpeed * Mathf.Lerp(0.75f, 1.35f, (float)rng.NextDouble()),
                phase = (float)rng.NextDouble() * Mathf.PI * 2f,
                flapRate = Mathf.Lerp(flapRateRange.x, flapRateRange.y, (float)rng.NextDouble()),
                flapPhase = (float)rng.NextDouble() * Mathf.PI * 2f,
                glideBias = Mathf.Lerp(0.35f, 0.75f, (float)rng.NextDouble()),
                direction = ((i & 1) == 0) ? 1 : -1
            };

            var root = new GameObject("Bird_" + (i + 1)).transform;
            root.SetParent(container, false);
            root.localScale = Vector3.one * Mathf.Lerp(1.25f, 1.9f, (float)rng.NextDouble());

            AddPart(root, "Body", body, matDark);
            bird.wingL = AddPart(root, "Wing_L", wingL, matLight);
            bird.wingR = AddPart(root, "Wing_R", wingR, matLight);
            // Kanatlar omuz noktasindan donsun: kendi yercekimi merkezi omuzda.
            bird.wingL.localPosition = new Vector3(-0.10f, 0.02f, 0f);
            bird.wingR.localPosition = new Vector3(0.10f, 0.02f, 0f);
            bird.root = root;

            birds.Add(bird);
        }

        Debug.Log("[NatureBirdFlock] " + scene.name + ": kus=" + birds.Count +
                  " merkez=" + center.ToString("F1") + " ustY=" + topY.ToString("F1"));
    }

    static Transform AddPart(Transform parent, string name, Mesh mesh, Material mat)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go.transform;
    }

    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < birds.Count; i++)
        {
            Bird b = birds[i];
            if (b.root == null) continue;

            float ang = b.phase + t * b.speed * b.direction;
            float cos = Mathf.Cos(ang);
            float sin = Mathf.Sin(ang);

            // Hafif dalgalanma: tam daire yerine yumusak yukseklik salinimi.
            float y = b.height + Mathf.Sin(t * 0.55f + b.phase) * 1.8f;
            Vector3 pos = b.center + new Vector3(cos * b.radius, 0f, sin * b.radius);
            pos.y = y;
            b.root.position = pos;

            // Ucus yonu: daireye teget, yon isaretine gore.
            Vector3 tangent = new Vector3(-sin, 0f, cos) * b.direction;
            Quaternion look = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            float bank = -b.direction * 16f + Mathf.Sin(t * 0.7f + b.phase) * 4f;
            b.root.rotation = look * Quaternion.Euler(-4f, 0f, bank);

            // Kanat cirpma: hizli cirpma ile suzulme arasinda degisen genlik.
            // Suzulurken kanatlar duz kalir; taban V acisi (dihedral) ile dogal durur.
            float glide = 0.5f + 0.5f * Mathf.Sin(t * 0.38f + b.flapPhase); // 0..1
            float amp = Mathf.Lerp(1f - b.glideBias, 1f, glide);
            float flap = 8f + Mathf.Sin(t * b.flapRate + b.flapPhase) * flapAngle * amp;

            // Sol kanat -X yonunde uzandigi icin ayni yukseklik icin ters isaret gerekir:
            // boylece iki kanat ucu ayni anda yukari/asagi hareket eder.
            b.wingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
            b.wingR.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }

    /// <summary>Editor testleri/olcumleri icin ozet. Sahnedeki gercek cocuklardan sayar.</summary>
    public string Describe()
    {
        int live = 0;
        if (container != null)
            for (int i = 0; i < container.childCount; i++) live++;

        var sb = new System.Text.StringBuilder();
        sb.AppendFormat("kus={0}", live);
        if (container != null && container.childCount > 0)
        {
            var t0 = container.GetChild(0);
            var wl = t0.Find("Wing_L");
            var wr = t0.Find("Wing_R");
            sb.AppendFormat(" | ilk: konum={0} kanatL.z={1:F1} kanatR.z={2:F1}",
                t0.position.ToString("F1"),
                wl != null ? wl.localEulerAngles.z : -1f,
                wr != null ? wr.localEulerAngles.z : -1f);
        }
        return sb.ToString();
    }

    /// <summary>Belirli kusun kanat acilari (animasyon testi).</summary>
    public string WingAngles(int index)
    {
        if (container == null || index < 0 || index >= container.childCount) return "yok";
        var t = container.GetChild(index);
        var wl = t.Find("Wing_L");
        var wr = t.Find("Wing_R");
        if (wl == null || wr == null) return "yok";
        return string.Format("L={0:F1} R={1:F1} konum={2}",
            wl.localEulerAngles.z, wr.localEulerAngles.z, t.position.ToString("F1"));
    }

    /// <summary>Parkur kokunun sinirlarindan merkez ve ust yukseklik cikarir.</summary>
    static bool TryCourseCenter(Scene scene, out Vector3 center, out float topY)
    {
        center = Vector3.zero;
        topY = 0f;
        bool any = false;
        Bounds bounds = default;

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root == null) continue;
            if (!root.name.StartsWith("--- LEVEL") && !root.name.Contains("COURSE") &&
                !root.name.Contains("KAYKIT")) continue;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
        }

        if (!any) return false;

        center = new Vector3(bounds.center.x, 0f, bounds.center.z);
        topY = bounds.max.y;
        return true;
    }

    void Clear()
    {
        birds.Clear();
        if (container != null) Destroy(container.gameObject);
        container = null;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    // ---------------------------------------------------------------------
    // Prosedurel kus meshleri (yalnizca kus icin serbest)
    // ---------------------------------------------------------------------

    /// <summary>Govde: +Z yonunde uzanan ince, alti hafif dolgun bir sekil.</summary>
    static Mesh BuildBodyMesh()
    {
        var verts = new List<Vector3>
        {
            new Vector3(0f, 0.00f, 0.62f),    // 0 gaga ucu
            new Vector3(0f, 0.13f, 0.20f),    // 1 sirt tepesi
            new Vector3(0f, -0.13f, 0.20f),   // 2 karin
            new Vector3(-0.13f, 0.09f, 0.20f),// 3 sol omuz ust
            new Vector3(0.13f, 0.09f, 0.20f), // 4 sag omuz ust
            new Vector3(-0.13f, -0.09f, 0.20f),// 5 sol omuz alt
            new Vector3(0.13f, -0.09f, 0.20f), // 6 sag omuz alt
            new Vector3(-0.09f, 0.06f, -0.22f),// 7 sol arka ust
            new Vector3(0.09f, 0.06f, -0.22f), // 8 sag arka ust
            new Vector3(-0.09f, -0.06f, -0.22f),// 9 sol arka alt
            new Vector3(0.09f, -0.06f, -0.22f), // 10 sag arka alt
            new Vector3(0f, 0.06f, -0.48f),   // 11 kuyruk ust
            new Vector3(0f, -0.04f, -0.48f),  // 12 kuyruk alt
        };

        var tris = new List<int>
        {
            // Gaga -> omuz halkasi
            0, 3, 1, 0, 1, 4,
            0, 2, 5, 0, 6, 2,
            0, 1, 3, 0, 4, 1,
            0, 5, 2, 0, 2, 6,
            // Omuz -> arka halka
            3, 4, 8, 3, 8, 7,
            5, 9, 10, 5, 10, 6,
            3, 7, 9, 3, 9, 5,
            4, 6, 10, 4, 10, 8,
            // Arka -> kuyruk
            7, 8, 11,
            9, 12, 10,
            7, 11, 12, 7, 12, 9,
            8, 10, 12, 8, 12, 11,
            // Ters yuzler (govde kapali)
            1, 3, 0, 4, 1, 0,
            5, 2, 0, 2, 6, 0,
            8, 4, 3, 7, 8, 3,
            10, 9, 5, 6, 10, 5,
            9, 7, 3, 5, 9, 3,
            10, 6, 4, 8, 10, 4,
            11, 8, 7, 10, 12, 9,
            12, 11, 7, 9, 12, 7,
            12, 10, 8, 11, 12, 8
        };

        return BuildMesh("BirdBody", verts, tris);
    }

    /// <summary>
    /// Bir kanat: omuzdan disa dogru acilan, arka kenari genis bir kanat yuzeyi.
    /// Iki katman (ust/alt) yok; tek yuzey ve iki yuzlu (backface culling kapali) materyal.
    /// </summary>
    static Mesh BuildWingMesh(float side)
    {
        // side = -1 sol, +1 sag. Yerel eksen: +X disa, +Z ileri.
        var verts = new List<Vector3>
        {
            new Vector3(0.00f, 0f, 0.20f),                    // 0 omuz on
            new Vector3(0.00f, 0f, -0.24f),                   // 1 omuz arka
            new Vector3(side * 0.40f, 0.05f, 0.16f),          // 2 dirsek on
            new Vector3(side * 0.40f, 0.03f, -0.42f),         // 3 dirsek arka (genis)
            new Vector3(side * 0.88f, 0.09f, 0.02f),          // 4 kanat ucu on
            new Vector3(side * 0.88f, 0.07f, -0.36f),         // 5 kanat ucu arka
            new Vector3(side * 0.62f, 0.06f, -0.62f),         // 6 arka telek ucu
        };

        var tris = new List<int>
        {
            0, 2, 1, 1, 2, 3,
            2, 4, 3, 3, 4, 5,
            3, 5, 6,
            // ters yuz
            0, 1, 2, 1, 3, 2,
            2, 3, 4, 3, 5, 4,
            3, 6, 5
        };

        return BuildMesh(side < 0 ? "BirdWingL" : "BirdWingR", verts, tris);
    }

    static Mesh BuildMesh(string name, List<Vector3> verts, List<int> tris)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
