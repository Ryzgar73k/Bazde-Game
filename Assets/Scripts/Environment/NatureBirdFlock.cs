using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bölüm üzerinde sürekli süzülen martı sürüsü.
///
/// Mesh artık Blender MCP ile üretilen <c>Env_StylizedBird</c> prefab'ından gelir
/// (flat-shaded, 108 üçgen, omuz pivotlu WingPivot_L/R). Sürü prefab'ı bir kez
/// örnekler, kanat pivotlarını Z ekseninde döndürerek çırpma/süzülme üretir.
/// Animator yoktur.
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

    [Header("Prefab")]
    [Tooltip("Blender MCP ile üretilen kuş prefab'ı (Env_StylizedBird).")]
    public string prefabPath = "_Overnight/EnvPack/Prefabs/Env_StylizedBird";

    [Header("Sürü")]
    public int birdCount = 6;
    [Tooltip("Uçuş halkasının yarıçapı (metre).")]
    public Vector2 radiusRange = new Vector2(26f, 52f);
    [Tooltip("Parkur üst yüzeyine göre uçuş yüksekliği.")]
    public Vector2 heightRange = new Vector2(11f, 20f);
    public float orbitSpeed = 0.20f;
    [Tooltip("Kuş modelinin dünya ölçeği (kanat açıklığı ≈1.16 m x ölçek).")]
    public Vector2 scaleRange = new Vector2(0.6f, 1.0f);

    [Header("Kanat")]
    public float flapAngle = 46f;
    public Vector2 flapRateRange = new Vector2(7.5f, 11.5f);

    readonly List<Bird> birds = new List<Bird>();
    Transform container;
    GameObject birdPrefab;

    static NatureBirdFlock instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureExists();
    }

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
        return go.AddComponent<NatureBirdFlock>();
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

        LoadPrefab();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Rebuild(SceneManager.GetActiveScene());
    }

    void LoadPrefab()
    {
        // Resources altında değil; doğrudan asset yolundan değil,
        // editör öncesi kopyalanmış Resources referansından yüklenir.
        birdPrefab = Resources.Load<GameObject>("Env_StylizedBird");
        if (birdPrefab == null)
        {
            // Build içinde Resources'a kopyalanmamışsa sessizce geç.
            Debug.LogWarning("[NatureBirdFlock] Env_StylizedBird Resources'ta yok; " +
                             "Project Settings > Parkur > Kus Resources'a Kopyala calistirilmali.");
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Rebuild(scene);
    }

    public void Rebuild(Scene scene)
    {
        Clear();
        if (birdPrefab == null) return;

        if (!TryCourseCenter(scene, out Vector3 center, out float topY))
        {
            var cam = Camera.main;
            if (cam == null) return;
            center = cam.transform.position;
            topY = cam.transform.position.y;
        }

        container = new GameObject("Birds").transform;
        container.SetParent(transform, false);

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

            var inst = Instantiate(birdPrefab, container);
            inst.name = "Bird_" + (i + 1);
            var root = inst.transform;
            root.localScale = Vector3.one * Mathf.Lerp(scaleRange.x, scaleRange.y, (float)rng.NextDouble());

            foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            bird.wingL = FindDeep(root, "WingPivot_L");
            bird.wingR = FindDeep(root, "WingPivot_R");
            bird.root = root;

            birds.Add(bird);
        }
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    void Update()
    {
        float t = Time.time;
        // Kuş modeli +Z ileri bakar (Blender +Y ileri -> Unity +Z).
        for (int i = 0; i < birds.Count; i++)
        {
            Bird b = birds[i];
            if (b.root == null) continue;

            float ang = b.phase + t * b.speed * b.direction;
            float cos = Mathf.Cos(ang);
            float sin = Mathf.Sin(ang);

            float y = b.height + Mathf.Sin(t * 0.55f + b.phase) * 1.8f;
            Vector3 pos = b.center + new Vector3(cos * b.radius, 0f, sin * b.radius);
            pos.y = y;
            b.root.position = pos;

            Vector3 tangent = new Vector3(-sin, 0f, cos) * b.direction;
            // Modelin gagası -Z'ye bakar; ileri yön için ters çevir.
            Quaternion look = Quaternion.LookRotation(-tangent.normalized, Vector3.up);
            float bank = -b.direction * 16f + Mathf.Sin(t * 0.7f + b.phase) * 4f;
            b.root.rotation = look * Quaternion.Euler(-4f, 0f, bank);

            float glide = 0.5f + 0.5f * Mathf.Sin(t * 0.38f + b.flapPhase);
            float amp = Mathf.Lerp(1f - b.glideBias, 1f, glide);
            float flap = 6f + Mathf.Sin(t * b.flapRate + b.flapPhase) * flapAngle * amp;

            // Kanatlar ±X yönünde uzanır. Pivot'un yerel Y ekseni gövde
            // eksenine denk gelir; ters işaretli dönüş kanat uçlarını simetrik
            // olarak yukarı/aşağı kaldırır.
            if (b.wingL != null) b.wingL.localRotation = Quaternion.Euler(0f, -flap, 0f);
            if (b.wingR != null) b.wingR.localRotation = Quaternion.Euler(0f, flap, 0f);
        }
    }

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
            var wl = FindDeep(t0, "WingPivot_L");
            var wr = FindDeep(t0, "WingPivot_R");
            sb.AppendFormat(" | ilk: konum={0} kanatL={1:F1} kanatR={2:F1}",
                t0.position.ToString("F1"),
                wl != null ? SignedEulerY(wl.localRotation) : -1f,
                wr != null ? SignedEulerY(wr.localRotation) : -1f);
        }
        return sb.ToString();
    }

    /// <summary>Y ekseni dönüşünü -180..180 aralığına indirir (kanat açısı).</summary>
    static float SignedEulerY(Quaternion q)
    {
        float a = q.eulerAngles.y;
        return a > 180f ? a - 360f : a;
    }

    public string WingAngles(int index)
    {
        if (container == null || index < 0 || index >= container.childCount) return "yok";
        var t = container.GetChild(index);
        var wl = FindDeep(t, "WingPivot_L");
        var wr = FindDeep(t, "WingPivot_R");
        if (wl == null || wr == null) return "yok";
        return string.Format("L={0:F1} R={1:F1} konum={2}",
            SignedEulerY(wl.localRotation), SignedEulerY(wr.localRotation), t.position.ToString("F1"));
    }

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
}
