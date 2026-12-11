using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sahnedeki mevcut doga dekorlarinin (cam agaclari, kaya bloklari, adalar) cevresine
/// yer seviyesi foliyaj serper: cim tutamlari ve kucuk fidanlar.
///
/// Kaya/foliyaj meshleri PROSEDUREL DEGILDIR; BOXOPHOBIC low-poly paketinden alinan
/// mevcut mesh varliklari kullanilir (Assets/_Overnight/Env/Resources).
///
/// Neden gercek GameObject: <c>Graphics.DrawMeshInstanced</c> denendi fakat sahne
/// goruntusunde gorunmedi (editor onizleme karesinde enjekte cizim yok) ve frustum
/// disi culling/isin almayi da kaybediyordu. Ayni mesh + materyal kullanan GameObject'ler
/// materyalin GPU instancing'i (enableInstancing) sayesinde tek cizim cagrisinda birlesir.
/// </summary>
[DefaultExecutionOrder(50)]
public class NatureFoliageScatter : MonoBehaviour
{
    [Header("Yogunluk")]
    [Tooltip("Agac/kaya basina serpilen cim tutami.")]
    public int clumpsPerAnchor = 16;
    [Tooltip("Ada cevresine serpilen tutam (metre basina).")]
    public float shoreClumpsPerMeter = 0.75f;
    [Tooltip("Toplam ust sinir (mobil guvenli).")]
    public int maxInstances = 900;
    [Tooltip("Fidan orani (her N tutamda 1).")]
    public int saplingEvery = 23;
    [Tooltip("Kucuk tas orani (her N tutamda 1).")]
    public int pebbleEvery = 11;
    [Tooltip("Tas olcek araligi.")]
    public Vector2 pebbleScale = new Vector2(0.28f, 0.75f);

    [Header("Olcek")]
    public Vector2 grassScale = new Vector2(0.85f, 1.9f);
    public Vector2 saplingScale = new Vector2(0.30f, 0.55f);

    [Header("Zemin")]
    [Tooltip("Zemin aramasi bu yukseklikten asagi dogru yapilir.")]
    public float probeUp = 4f;
    public float probeDown = 26f;

    struct Anchor
    {
        public Vector3 center;
        public float baseY;
        public float radius;
    }

    Mesh grassA, grassB, sapling, stone;
    Material grassMatA, grassMatB, saplingMat, stoneMat;

    Transform container;
    readonly List<GameObject> spawned = new List<GameObject>();

    int instanceCount;
    int placed;
    int skipped;

    static NatureFoliageScatter instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureExists();
    }

    /// <summary>
    /// Tek ornek. Editor'de "Reload Domain" kapaliyken (hizli play mode) statik alan
    /// eski oturumdan kalabiliyor; bu yuzden once sahnede canli ornek aranir, yoksa
    /// yeni GameObject kurulur. Cift bootstrap'i bu yol engeller.
    /// </summary>
    public static NatureFoliageScatter EnsureExists()
    {
        if (instance != null) return instance;

        var existing = Object.FindAnyObjectByType<NatureFoliageScatter>();
        if (existing != null)
        {
            instance = existing;
            return instance;
        }

        var go = new GameObject("NatureFoliageScatter");
        return go.AddComponent<NatureFoliageScatter>(); // Awake gerisini yapar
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

        // Mobilde ornek yogunlugunu yariya indir: ayni gorunum, daha az cizim.
        if (Application.isMobilePlatform)
        {
            clumpsPerAnchor = Mathf.Max(2, clumpsPerAnchor / 2);
            shoreClumpsPerMeter *= 0.5f;
            maxInstances = Mathf.Max(60, maxInstances / 2);
        }

        LoadAssets();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Rebuild(SceneManager.GetActiveScene());
    }

    void LoadAssets()
    {
        grassA = Resources.Load<Mesh>("FoliageGrassA");
        grassB = Resources.Load<Mesh>("FoliageGrassB");
        sapling = Resources.Load<Mesh>("FoliageSaplingA");
        stone = Resources.Load<Mesh>("FoliageStoneA");

        grassMatA = Resources.Load<Material>("Mat_FoliageGrassA");
        grassMatB = Resources.Load<Material>("Mat_FoliageGrassB");
        saplingMat = Resources.Load<Material>("Mat_FoliageSapling");
        stoneMat = Resources.Load<Material>("Mat_FoliageStone");
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Rebuild(scene);
    }

    /// <summary>Sahneyi tarar ve tum foliyaj orneklerini yeniden uretir.</summary>
    public void Rebuild(Scene scene)
    {
        Clear();
        if (grassA == null || grassMatA == null) return;

        var rng = new System.Random(9001 + scene.name.GetHashCode());
        int budget = maxInstances;

        container = new GameObject("Foliage").transform;
        container.SetParent(transform, false);

        // Zemin collider'lari sahnede yok (daglar sadece gorsel mesh); bu yuzden
        // yukseklik, agac/kaya/ada nesnesinin kendi render sinirlarindan alinir.
        var anchors = new List<Anchor>();
        var islands = new List<Bounds>();

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                string n = t.name;

                if (n.StartsWith("FirTree"))
                {
                    if (TryBounds(t, out Bounds tb))
                        anchors.Add(new Anchor { center = t.position, baseY = tb.min.y, radius = 4.5f });
                }
                else if (n.StartsWith("ValleyRock"))
                {
                    if (TryBounds(t, out Bounds rb))
                        anchors.Add(new Anchor { center = t.position, baseY = rb.min.y, radius = 3.4f });
                }
                else if (n == "StartIsland" || n == "VictorySummitArena" ||
                         (n.StartsWith("Checkpoint") && n.EndsWith("_Island")))
                {
                    if (TryBounds(t, out Bounds b)) islands.Add(b);
                }
            }
        }

        // 1) Agac ve kayalarin dibine tutamlar: dogal kumeler olusur.
        foreach (var a in anchors)
        {
            for (int i = 0; i < clumpsPerAnchor && budget > 0; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = Mathf.Lerp(0.7f, a.radius, Mathf.Sqrt((float)rng.NextDouble()));
                Vector3 p = a.center + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                if (TryPlace(p, a.baseY, rng)) budget--;
            }
        }

        // 2) Ada kenarlarina tutamlar: platform kirigi daha canli gorunur.
        foreach (var s in islands)
        {
            Vector3 c = s.center;
            float rx = Mathf.Max(1f, s.extents.x);
            float rz = Mathf.Max(1f, s.extents.z);
            float perimeter = Mathf.PI * (rx + rz);
            int count = Mathf.Clamp(Mathf.RoundToInt(perimeter * shoreClumpsPerMeter), 6, 320);

            for (int i = 0; i < count && budget > 0; i++)
            {
                float ang = ((float)i / count) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.10f;
                float inset = Mathf.Lerp(0.88f, 0.99f, (float)rng.NextDouble());
                Vector3 p = new Vector3(c.x + Mathf.Cos(ang) * rx * inset, s.max.y, c.z + Mathf.Sin(ang) * rz * inset);
                if (TryPlace(p, s.max.y, rng, requireGround: true)) budget--;
            }
        }

        Debug.Log(string.Format("[NatureFoliageScatter] {0}: ornek={1} yerlesen={2} atlanan={3}",
            scene.name, instanceCount, placed, skipped));
    }

    /// <summary>
    /// Verilen noktaya tutam ornegi ekler. Zemin yuksekligi once raycast ile denenir;
    /// collider yoksa (dag yamaci) verilen taban yuksekligi kullanilir.
    /// <paramref name="requireGround"/> true ise raycast tutmazsa veya ray ada yuzeyine
    /// degmezse ornek konmaz: platform/yol ustune cimen dusmesini onler.
    /// </summary>
    bool TryPlace(Vector3 around, float groundY, System.Random rng, bool requireGround = false)
    {
        float y = groundY;

        Vector3 origin = new Vector3(around.x, groundY + probeUp, around.z);
        bool hitGround = Physics.Raycast(origin, Vector3.down, out RaycastHit hit, probeUp + probeDown,
            ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y - groundY) < 3f;

        if (hitGround)
        {
            if (requireGround && !IsIslandSurface(hit.collider)) { skipped++; return false; }
            if (hit.normal.y < 0.5f) { skipped++; return false; }
            y = hit.point.y;
            placed++;
        }
        else
        {
            if (requireGround) { skipped++; return false; }
            placed++;
        }

        // Tutam govdesi hafif topraga gomsun: havada durmasin.
        Vector3 pos = new Vector3(around.x, y - 0.12f, around.z);

        bool saplingRoll = sapling != null && saplingMat != null && (instanceCount % Mathf.Max(1, saplingEvery) == 0);
        if (saplingRoll)
        {
            float ss = Mathf.Lerp(saplingScale.x, saplingScale.y, (float)rng.NextDouble());
            Spawn(sapling, saplingMat, pos, ss, (float)rng.NextDouble() * 360f, 0f);
        }
        else if (stone != null && stoneMat != null && (instanceCount % Mathf.Max(1, pebbleEvery) == 0))
        {
            float ps = Mathf.Lerp(pebbleScale.x, pebbleScale.y, (float)rng.NextDouble());
            float tilt = Mathf.Lerp(-18f, 18f, (float)rng.NextDouble());
            Spawn(stone, stoneMat, pos + Vector3.up * 0.05f, ps, (float)rng.NextDouble() * 360f, tilt);
        }
        else
        {
            bool altB = (instanceCount & 1) == 1;
            Mesh m = altB && grassB != null ? grassB : grassA;
            Material mat = altB && grassMatB != null ? grassMatB : grassMatA;
            float s = Mathf.Lerp(grassScale.x, grassScale.y, (float)rng.NextDouble());
            float tilt = Mathf.Lerp(-8f, 8f, (float)rng.NextDouble());
            Spawn(m, mat, pos, s, (float)rng.NextDouble() * 360f, tilt);
        }

        return true;
    }

    void Spawn(Mesh mesh, Material mat, Vector3 pos, float scale, float yaw, float tilt)
    {
        if (instanceCount >= maxInstances) return;

        var go = new GameObject("Foliage_" + (instanceCount + 1),
            typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(container, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(tilt, yaw, tilt * 0.6f);
        go.transform.localScale = Vector3.one * scale;

        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        spawned.Add(go);
        instanceCount++;
    }

    /// <summary>Editor testleri icin ozet. Sahnedeki gercek cocuklardan sayar.</summary>
    public string Describe()
    {
        int grass = 0, trees = 0, stones = 0;
        if (container != null)
        {
            for (int i = 0; i < container.childCount; i++)
            {
                var mf = container.GetChild(i).GetComponent<MeshFilter>();
                if (mf == null) continue;
                Mesh m = mf.sharedMesh;
                if (m == sapling) trees++;
                else if (m == stone) stones++;
                else grass++;
            }
        }
        return string.Format("ornek={0} cim={1} fidan={2} tas={3} yerlesen={4} atlanan={5}",
            (container != null ? container.childCount : 0), grass, trees, stones, placed, skipped);
    }

    static bool IsIslandSurface(Collider c)
    {
        if (c == null) return false;
        string n = c.name;
        return n == "StartIsland" || n == "VictorySummitArena" ||
               (n.StartsWith("Checkpoint") && n.EndsWith("_Island"));
    }

    static bool TryBounds(Transform t, out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled) continue;
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return any;
    }

    void Clear()
    {
        for (int i = 0; i < spawned.Count; i++)
            if (spawned[i] != null) Destroy(spawned[i]);
        spawned.Clear();

        if (container != null) Destroy(container.gameObject);
        container = null;

        instanceCount = 0;
        placed = 0;
        skipped = 0;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }
}
