// Editör-zamanı çevre yerleşimci (baker).
//
// Runtime'da hiç raycast/serpme yapmaz: tüm çevre objeleri editörde sahneye
// "bake" edilir ve materyal başına Mesh.CombineMeshes ile tek MeshRenderer'a
// indirilir. Böylece sahne açılışında 450+ GameObject oluşmaz.
//
// Kurallar:
//  - Oynanabilir parkur (course root altındaki renderer/collider) bounds'u
//    yatayda +1.5 m (deniz kayaları +4.5 m) büyütülüp YASAKLI BÖLGE sayılır.
//  - Zon A: deniz kayaları (Env_SeaStack_A / Env_SeaRock_B) su yüzeyinde.
//  - Zon B: yamaç foliyajı (Env_Bush_A / Env_GrassClump_B / Env_WildFlower_C)
//    arazi mesh'lerinden üçgen örneklemeyle, 3-6 parçalık gruplar.
//  - Zon C: yamaç kaya düzeltmesi (Env_CliffRock_C) + eski ValleyRock_* kaldırma.

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BazdeEnvironmentBaker
{
    const string PackDir = "Assets/_Overnight/EnvPack";
    const string PrefabDir = PackDir + "/Prefabs";
    const string BakedDir = PackDir + "/Baked";
    const string BakedMeshDir = BakedDir + "/Meshes";
    const string BakedRootName = "ENV_Baked";

    // Yasaklı bölge payları
    const float PlatformMargin = 1.5f;
    const float SeaRockMargin = 4.5f;

    // Deniz kayası yerleşimi
    const int SeaRockTargetCount = 34;
    // Su üstünde görünen yükseklik (m): kuleler net siluet verir, kayalar kapak olmaz.
    const float SeaStackExposedMin = 2.5f;
    const float SeaStackExposedMax = 6.0f;
    const float SeaRockExposedMin = 1.0f;
    const float SeaRockExposedMax = 2.5f;
    // Tabanın su altında kalma derinliği (hava da durmasın, kapak da olmasın)
    const float SeaRockMinSubmerge = 1.5f;
    // Yamaç foliyaj grubu sayısı
    const int HillGroupTargetCount = 110;
    // Yamaç foliyajı parkura bu yarıçap halkasında yoğunlaşır (m)
    const float HillNearRadius = 10f;
    const float HillFarRadius = 110f;
    // Deniz kayaları parkur merkezine bu halkada yerleşir (m)
    const float SeaNearRadius = 26f;
    const float SeaFarRadius = 95f;

    static readonly string[] SceneNames =
    {
        "Tutorial", "Level1", "Level2", "Level3", "Level4", "Level5", "Level6",
        "Level7", "Level8", "Level9", "Level10", "Level11", "Level12"
    };

    // ------------------------------------------------------------------
    // Menü / giriş
    // ------------------------------------------------------------------

    [MenuItem("Tools/Parkur/Cevre - Tum Sahneleri Yeniden Yerlestir")]
    public static void BakeAll()
    {
        var sb = new StringBuilder();
        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < SceneNames.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Cevre bake", SceneNames[i], (float)i / SceneNames.Length);
                sb.AppendLine(BakeScene(SceneNames[i]));
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[EnvBaker] Tamamlandi:\n" + sb);
    }

    [MenuItem("Tools/Parkur/Cevre - Aktif Sahneyi Yeniden Yerlestir")]
    public static void BakeActive()
    {
        var scene = SceneManager.GetActiveScene();
        Debug.Log("[EnvBaker] " + BakeScene(scene.name));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static string BakeScene(string sceneName)
    {
        string path = "Assets/Scenes/" + sceneName + ".unity";
        if (System.IO.File.Exists(path) == false)
            return sceneName + ": sahne yok";

        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool hadMissingScripts = CountMissingScripts() > 0;

        // Sahne değişince prefab parça önbelleği yerel tutulur (BuildBatches içinde).

        var platforms = CollectPlatformBounds();
        var terrain = CollectTerrainSources();
        var water = FindWater();

        if (terrain.Count == 0)
            return sceneName + ": arazi mesh'i bulunamadi (atlandi)";

        var rng = new System.Random(1337 + sceneName.GetHashCode());

        // 1) Eski hatalı çevreyi kaldır
        int removedFoliage = RemoveOldFoliage();
        int removedValleyRocks = RemoveValleyRocks();

        // 2) Yeni placement listesi
        var placements = new List<Placement>();

        // Zon A: deniz kayaları
        int seaRocks = PlaceSeaRocks(rng, platforms, water, placements);

        // Zon B + C: yamaç foliyajı ve kaya kümeleri
        var hillStats = PlaceHillGroups(rng, platforms, terrain, placements);

        // 3) Materyal bazında birleştir
        var batches = BuildBatches(placements);
        int renderers = EmitBatches(sceneName, scene, batches);

        // 4) Doğrulama için sayaçlar
        int onPlatform = CountPlacementsOnPlatforms(placements, platforms);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return string.Format(
            "{0}: denizKayasi={1} yamacGrubu={2} (cali={3} ot={4} cicek={5} kaya={6}) " +
            "toplamObje={7} birlesikRenderer={8} platformUstu={9} " +
            "eskiFoliyaj={10} eskiValleyRock={11} missingScript={12}",
            sceneName, seaRocks, hillStats.groups, hillStats.bushes, hillStats.grass,
            hillStats.flowers, hillStats.rocks, placements.Count, renderers, onPlatform,
            removedFoliage, removedValleyRocks, hadMissingScripts);
    }

    // ------------------------------------------------------------------
    // Veri toplama
    // ------------------------------------------------------------------

    /// <summary>Course root'ları altındaki tüm oynanabilir platform bounds'ları.</summary>
    static List<Bounds> CollectPlatformBounds()
    {
        var list = new List<Bounds>();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root == null) continue;
            bool course = root.name.Contains("LEVEL") || root.name.Contains("COURSE") ||
                          root.name.Contains("KAYKIT") || root.name.Contains("PARKUR");
            if (course == false) continue;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                if (r is MeshRenderer || r is SkinnedMeshRenderer) list.Add(r.bounds);
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
            {
                if (c == null || !c.enabled) continue;
                if (c is MeshCollider || c is BoxCollider || c is CapsuleCollider || c is SphereCollider)
                    list.Add(c.bounds);
            }
        }
        return list;
    }

    /// <summary>Arazi yamaç mesh'leri (foothill materyali olan büyük mesh'ler).</summary>
    static List<MeshSource> CollectTerrainSources()
    {
        var list = new List<MeshSource>();
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (mr == null) continue;
            var mat = mr.sharedMaterial;
            if (mat == null) continue;
            if (mat.name.Contains("Foothill") == false) continue;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (mf.sharedMesh.triangles.Length < 3) continue;
            list.Add(new MeshSource { mesh = mf.sharedMesh, matrix = mr.transform.localToWorldMatrix });
        }
        return list;
    }

    struct WaterInfo
    {
        public bool valid;
        public float topY;
        public float surfaceY;
        public Bounds bounds;
    }

    static WaterInfo FindWater()
    {
        var info = new WaterInfo();
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (mr == null) continue;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            // Su mesh'i: büyük, yatay ve "Surface" materyalli
            var mat = mr.sharedMaterial;
            if (mat == null || mat.name.Contains("Surface") == false) continue;
            var s = mr.bounds.size;
            if (s.x < 100f || s.z < 100f) continue;
            info.valid = true;
            info.bounds = mr.bounds;
            info.topY = mr.bounds.max.y;
            info.surfaceY = mr.bounds.center.y;
            break;
        }
        return info;
    }

    // ------------------------------------------------------------------
    // Eski çevre temizliği
    // ------------------------------------------------------------------

    static int RemoveOldFoliage()
    {
        int removed = 0;
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root == null) continue;
            if (root.name == "NatureFoliageScatter" || root.name == "Foliage")
            {
                Object.DestroyImmediate(root);
                removed++;
                continue;
            }
            var t = root.transform.Find("Foliage");
            if (t != null)
            {
                Object.DestroyImmediate(t.gameObject);
                removed++;
            }
        }

        // Sahnede kalmış eski örnekleri de süpür
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t == null || t.parent == null) continue;
            if (t.name.StartsWith("Foliage_") == false) continue;
            Object.DestroyImmediate(t.gameObject);
            removed++;
        }
        return removed;
    }

    static int RemoveValleyRocks()
    {
        int removed = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t == null) continue;
            if (t.name.StartsWith("ValleyRock") == false) continue;
            Object.DestroyImmediate(t.gameObject);
            removed++;
        }
        return removed;
    }

    // ------------------------------------------------------------------
    // Yerleşim
    // ------------------------------------------------------------------

    class Placement
    {
        public GameObject prefab;
        public Vector3 position;
        public Quaternion rotation;
        public float scale;
    }

    struct HillStats
    {
        public int groups, bushes, grass, flowers, rocks;
    }

    static int PlaceSeaRocks(System.Random rng, List<Bounds> platforms, WaterInfo water,
                             List<Placement> output)
    {
        if (water.valid == false) return 0;

        var stacks = LoadPrefabs(new[] { "Env_SeaStack_A", "Env_SeaRock_B" });
        if (stacks.Count == 0) return 0;

        int placed = 0;
        int attempts = 0;
        var b = water.bounds;
        Vector3 courseCenter = CourseCenter(platforms);

        while (placed < SeaRockTargetCount && attempts < SeaRockTargetCount * 60)
        {
            attempts++;

            // Parkur çevresinde halka: kıyıya değil, görüş koridoruna yakın.
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float dist = Mathf.Lerp(SeaNearRadius, SeaFarRadius, Mathf.Sqrt((float)rng.NextDouble()));
            Vector3 p = new Vector3(
                courseCenter.x + Mathf.Cos(ang) * dist, 0f,
                courseCenter.z + Mathf.Sin(ang) * dist);

            // Su dışına taşma
            if (p.x < b.min.x + 10f || p.x > b.max.x - 10f) continue;
            if (p.z < b.min.z + 10f || p.z > b.max.z - 10f) continue;

            // Parkur/görüş koridoru yasak
            if (IsBlocked(p, platforms, SeaRockMargin)) continue;

            // Kümeler halinde: %60 ihtimalle yakında 1-2 kardeş kaya
            var prefab = stacks[rng.Next(stacks.Count)];
            AddSeaRock(p, prefab, rng, water.surfaceY, output);
            placed++;

            int siblings = rng.Next(100) < 60 ? rng.Next(1, 3) : 0;
            for (int s = 0; s < siblings; s++)
            {
                float sa = (float)rng.NextDouble() * Mathf.PI * 2f;
                float sd = Mathf.Lerp(4.5f, 11f, (float)rng.NextDouble());
                Vector3 sp = p + new Vector3(Mathf.Cos(sa) * sd, 0f, Mathf.Sin(sa) * sd);
                if (IsBlocked(sp, platforms, SeaRockMargin)) continue;
                if (sp.x < b.min.x + 10f || sp.x > b.max.x - 10f) continue;
                if (sp.z < b.min.z + 10f || sp.z > b.max.z - 10f) continue;
                AddSeaRock(sp, stacks[rng.Next(stacks.Count)], rng, water.surfaceY, output, 0.75f);
            }
        }
        return placed;
    }

    /// <summary>
    /// Kayanın tabanını suyun altında tutarken su üstünde okunur bir siluet
    /// bırakır: taban Y = surfaceY + gorunen - (meshYuksekligi * olcek).
    /// </summary>
    static void AddSeaRock(Vector3 p, GameObject prefab, System.Random rng,
                           float surfaceY, List<Placement> output, float scaleBias = 1f)
    {
        float height = PrefabHeight(prefab);
        if (height <= 0.01f) return;

        // Kule mi kaya mı: FBX yüksekliğine göre ayır (kule ≈ 8.3 m, kaya ≈ 3.3 m).
        bool isStack = height > 5f;
        float scale = isStack
            ? Mathf.Lerp(0.80f, 1.35f, (float)rng.NextDouble())
            : Mathf.Lerp(1.00f, 2.00f, (float)rng.NextDouble());
        scale *= scaleBias;

        float worldHeight = height * scale;
        float exposedMin = isStack ? SeaStackExposedMin : SeaRockExposedMin;
        float exposedMax = isStack ? SeaStackExposedMax : SeaRockExposedMax;

        // Taban en az SeaRockMinSubmerge su altında kalsın.
        exposedMax = Mathf.Min(exposedMax, worldHeight - SeaRockMinSubmerge);
        if (exposedMax < exposedMin) exposedMin = exposedMax * 0.6f;

        float exposed = Mathf.Lerp(exposedMin, exposedMax, (float)rng.NextDouble());
        float baseY = surfaceY + exposed - worldHeight;

        output.Add(new Placement
        {
            prefab = prefab,
            position = new Vector3(p.x, baseY, p.z),
            rotation = Quaternion.Euler(
                Mathf.Lerp(-6f, 6f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * 360f,
                Mathf.Lerp(-6f, 6f, (float)rng.NextDouble())),
            scale = scale
        });
    }

    static readonly Dictionary<GameObject, float> PrefabHeightCache = new Dictionary<GameObject, float>();

    /// <summary>
    /// Prefab'ın kendi (metre) ölçeğindeki dünya yüksekliği. Prefab kökü FBX
    /// 100× ölçeğini zaten taşıdığı için ek çarpan gerekmez.
    /// </summary>
    static float PrefabHeight(GameObject prefab)
    {
        if (prefab == null) return 0f;
        if (PrefabHeightCache.TryGetValue(prefab, out float cached)) return cached;

        var inst = (GameObject)Object.Instantiate(prefab);
        inst.hideFlags = HideFlags.HideAndDontSave;
        var bounds = new Bounds();
        bool first = true;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        float h = first ? 0f : bounds.size.y;
        Object.DestroyImmediate(inst);

        PrefabHeightCache[prefab] = h;
        return h;
    }

    /// <summary>
    /// Yamaç üçgenlerinden örnek alıp 3-6 parçalık doğal gruplar yerleştirir.
    /// Grup: 1 kaya + 1 çalı + 2 ot/çiçek (rastgele çeşitlenir).
    /// </summary>
    static HillStats PlaceHillGroups(System.Random rng, List<Bounds> platforms,
                                     List<MeshSource> terrain, List<Placement> output)
    {
        var stats = new HillStats();
        var bush = LoadPrefabs(new[] { "Env_Bush_A" });
        var grass = LoadPrefabs(new[] { "Env_GrassClump_B" });
        var flower = LoadPrefabs(new[] { "Env_WildFlower_C" });
        var cliff = LoadPrefabs(new[] { "Env_CliffRock_C" });
        if (bush.Count == 0 || grass.Count == 0) return stats;

        // Arazi yüzey örnekleri (normal yukarı bakan, parkur dışı)
        var allSamples = SampleTerrain(terrain, HillGroupTargetCount * 140, rng, platforms, 1.5f);
        if (allSamples.Count == 0) return stats;

        // Yamaç foliyajını parkurun çevresindeki görünür halkaya yoğunlaştır:
        // uzaktaki 700 m'lik araziye serpmek görsel olarak kaybolur.
        Vector3 courseCenter = CourseCenter(platforms);
        // Parkur büyükse görünür halka da büyümeli.
        float farRadius = HillFarRadius;
        {
            var cb = platforms[0];
            for (int i = 1; i < platforms.Count; i++) cb.Encapsulate(platforms[i]);
            farRadius = Mathf.Max(HillFarRadius, Mathf.Max(cb.extents.x, cb.extents.z) * 1.8f + 20f);
        }
        var samples = new List<Sample>(allSamples.Count);
        foreach (var s in allSamples)
        {
            float d = new Vector2(s.position.x - courseCenter.x, s.position.z - courseCenter.z).magnitude;
            if (d < HillNearRadius || d > farRadius) continue;
            samples.Add(s);
        }
        if (samples.Count == 0) samples = allSamples;

        int target = Mathf.Min(HillGroupTargetCount, samples.Count);
        int cursor = 0;
        int groupAttempts = 0;
        int maxGroupAttempts = target * 14;
        for (int g = 0; g < target && groupAttempts < maxGroupAttempts; g++)
        {
            groupAttempts++;
            cursor = (cursor + rng.Next(1, 4)) % samples.Count;
            var s = samples[cursor];
            Vector3 c = s.position;

            // Grup merkezi de yasak bölgeden uzak olsun; değilse başka örnek dene.
            if (IsBlocked(c, platforms, PlatformMargin)) { g--; continue; }

            float groupRadius = Mathf.Lerp(2.2f, 5.0f, (float)rng.NextDouble());
            int parts = rng.Next(4, 8);
            bool rockPlaced = false;
            stats.groups++;

            for (int i = 0; i < parts; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = Mathf.Sqrt((float)rng.NextDouble()) * groupRadius;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                if (IsBlocked(p, platforms, PlatformMargin)) continue;

                // Bu noktanın gerçek zeminini meshlerden bul (grup merkezinden farklı olabilir)
                if (TrySampleGroundAt(terrain, p, out Vector3 gp, out Vector3 gn) == false) continue;
                if (gn.y < 0.42f) continue; // çok dik yamaç atla

                int roll = rng.Next(100);

                if (rockPlaced == false && roll < 40 && cliff.Count > 0)
                {
                    // Büyük yamaç kayası (Zon C): hafif toprağa gömülü
                    float sc = Mathf.Lerp(0.7f, 1.35f, (float)rng.NextDouble());
                    output.Add(new Placement
                    {
                        prefab = cliff[rng.Next(cliff.Count)],
                        position = gp - Vector3.up * (0.35f * sc),
                        rotation = Quaternion.Euler(
                            Mathf.Lerp(-4f, 4f, (float)rng.NextDouble()),
                            (float)rng.NextDouble() * 360f,
                            Mathf.Lerp(-4f, 4f, (float)rng.NextDouble())),
                        scale = sc
                    });
                    rockPlaced = true;
                    stats.rocks++;
                }
                else if (roll < 68)
                {
                    float sc = Mathf.Lerp(0.95f, 1.9f, (float)rng.NextDouble());
                    output.Add(new Placement
                    {
                        prefab = bush[rng.Next(bush.Count)],
                        position = gp - Vector3.up * (0.20f * sc),
                        rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        scale = sc
                    });
                    stats.bushes++;
                }
                else if (roll < 90)
                {
                    float sc = Mathf.Lerp(1.40f, 2.60f, (float)rng.NextDouble());
                    output.Add(new Placement
                    {
                        prefab = grass[rng.Next(grass.Count)],
                        position = gp - Vector3.up * (0.06f * sc),
                        rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        scale = sc
                    });
                    stats.grass++;
                }
                else if (flower.Count > 0)
                {
                    float sc = Mathf.Lerp(1.3f, 2.2f, (float)rng.NextDouble());
                    output.Add(new Placement
                    {
                        prefab = flower[rng.Next(flower.Count)],
                        position = gp - Vector3.up * (0.04f * sc),
                        rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        scale = sc
                    });
                    stats.flowers++;
                }
            }
        }
        return stats;
    }

    struct MeshSource
    {
        public Mesh mesh;
        public Matrix4x4 matrix;
    }

    struct Sample
    {
        public Vector3 position;
        public Vector3 normal;
    }

    /// <summary>Arazi mesh'lerinden alan-ağırlıklı rastgele yüzey örnekleri.</summary>
    static List<Sample> SampleTerrain(List<MeshSource> terrain, int count, System.Random rng,
                                      List<Bounds> platforms, float margin)
    {
        var result = new List<Sample>();

        // Her mesh için toplam alan ve kümülatif üçgen ağırlıkları
        var meshes = new List<(Mesh mesh, Matrix4x4 mtx, float[] cum, Vector3[] v)>();
        float totalArea = 0f;

        foreach (var src in terrain)
        {
            var m = src.mesh;
            var verts = m.vertices;
            var tris = m.triangles;
            int triCount = tris.Length / 3;
            if (triCount == 0) continue;

            var cum = new float[triCount];
            // Dünya uzayına dönüştürülmüş vertex'ler (her üçgen için 3 tane ayrı)
            var worldVerts = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
                worldVerts[i] = src.matrix.MultiplyPoint3x4(verts[i]);

            float acc = 0f;
            for (int t = 0; t < triCount; t++)
            {
                Vector3 a = worldVerts[tris[t * 3 + 0]];
                Vector3 b = worldVerts[tris[t * 3 + 1]];
                Vector3 c = worldVerts[tris[t * 3 + 2]];
                acc += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                cum[t] = acc;
            }
            totalArea += acc;
            meshes.Add((m, src.matrix, cum, worldVerts));
        }

        if (totalArea <= 0f) return result;

        int attempts = 0;
        int maxAttempts = count * 4;
        while (result.Count < count && attempts < maxAttempts)
        {
            attempts++;

            // Mesh seç (alan ağırlıklı)
            float pick = (float)rng.NextDouble() * totalArea;
            int mi = meshes.Count - 1;
            for (int i = 0; i < meshes.Count; i++)
            {
                float meshArea = meshes[i].cum[meshes[i].cum.Length - 1];
                if (pick <= meshArea) { mi = i; break; }
            }
            var entry = meshes[mi];
            float localPick = pick - (mi > 0 ? meshes[mi - 1].cum[meshes[mi - 1].cum.Length - 1] : 0f);

            // Üçgen seç
            int lo = 0, hi = entry.cum.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (entry.cum[mid] < localPick) lo = mid + 1;
                else hi = mid;
            }
            int tri = lo;

            var tris = entry.mesh.triangles;
            Vector3 va = entry.v[tris[tri * 3 + 0]];
            Vector3 vb = entry.v[tris[tri * 3 + 1]];
            Vector3 vc = entry.v[tris[tri * 3 + 2]];

            float u = (float)rng.NextDouble();
            float v = (float)rng.NextDouble();
            if (u + v > 1f) { u = 1f - u; v = 1f - v; }
            Vector3 p = va + (vb - va) * u + (vc - va) * v;

            Vector3 n = Vector3.Cross(vb - va, vc - va).normalized;
            if (n.y < 0f) n = -n;
            if (n.y < 0.35f) continue;
            if (IsBlocked(p, platforms, margin)) continue;

            result.Add(new Sample { position = p, normal = n });
        }
        return result;
    }

    /// <summary>Verilen XZ noktasının altındaki en yüksek arazi yüzeyini bulur.</summary>
    static bool TrySampleGroundAt(List<MeshSource> terrain, Vector3 p,
                                  out Vector3 groundPos, out Vector3 groundNormal)
    {
        groundPos = Vector3.zero;
        groundNormal = Vector3.up;
        bool found = false;
        float bestY = float.NegativeInfinity;
        const float maxDist = 60f;

        foreach (var src in terrain)
        {
            var m = src.mesh;
            var verts = m.vertices;
            var tris = m.triangles;

            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = src.matrix.MultiplyPoint3x4(verts[tris[t]]);
                Vector3 b = src.matrix.MultiplyPoint3x4(verts[tris[t + 1]]);
                Vector3 c = src.matrix.MultiplyPoint3x4(verts[tris[t + 2]]);

                // XZ üçgen içinde mi (barycentric)
                if (PointInTriangleXZ(p, a, b, c, out float u, out float v, out float w) == false) continue;

                float y = a.y * u + b.y * v + c.y * w;
                if (y > bestY && Mathf.Abs(y - p.y) < maxDist)
                {
                    bestY = y;
                    Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                    if (n.y < 0f) n = -n;
                    groundNormal = n;
                    found = true;
                }
            }
        }

        if (found) groundPos = new Vector3(p.x, bestY, p.z);
        return found;
    }

    static bool PointInTriangleXZ(Vector3 p, Vector3 a, Vector3 b, Vector3 c,
                                  out float u, out float v, out float w)
    {
        u = v = w = 0f;
        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
        if (Mathf.Abs(d) < 1e-6f) return false;
        u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
        v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
        w = 1f - u - v;
        return u >= 0f && v >= 0f && w >= 0f;
    }

    /// <summary>Tüm platform bounds'larının yatay merkezi (yükseklik yok sayılır).</summary>
    static Vector3 CourseCenter(List<Bounds> platforms)
    {
        if (platforms.Count == 0) return Vector3.zero;
        var b = platforms[0];
        for (int i = 1; i < platforms.Count; i++) b.Encapsulate(platforms[i]);
        return new Vector3(b.center.x, 0f, b.center.z);
    }

    static bool IsBlocked(Vector3 p, List<Bounds> platforms, float margin)
    {
        for (int i = 0; i < platforms.Count; i++)
        {
            var b = platforms[i];
            if (p.x >= b.min.x - margin && p.x <= b.max.x + margin &&
                p.z >= b.min.z - margin && p.z <= b.max.z + margin)
            {
                // Dikey olarak parkurun çok altındaysa (deniz dibi) serbest bırak
                if (p.y > b.min.y - 6f && p.y < b.max.y + 6f) return true;
            }
        }
        return false;
    }

    static int CountPlacementsOnPlatforms(List<Placement> placements, List<Bounds> platforms)
    {
        int bad = 0;
        foreach (var pl in placements)
        {
            if (IsBlocked(pl.position, platforms, PlatformMargin)) bad++;
        }
        return bad;
    }

    static List<GameObject> LoadPrefabs(string[] names)
    {
        var list = new List<GameObject>();
        foreach (var n in names)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + n + ".prefab");
            if (go != null) list.Add(go);
        }
        return list;
    }

    // ------------------------------------------------------------------
    // Mesh.CombineMeshes
    // ------------------------------------------------------------------

    class Batch
    {
        public Material material;
        public readonly List<CombineInstance> parts = new List<CombineInstance>();
    }

    /// <summary>Prefab'ın parçalarını bir kez okuyup lokal matrislerini önbelleğe alır.</summary>
    class PrefabParts
    {
        public GameObject prefab;
        public Vector3 rootScale = Vector3.one;
        public readonly List<(Mesh mesh, Matrix4x4 local, Material mat)> parts =
            new List<(Mesh, Matrix4x4, Material)>();
    }

    static PrefabParts GetParts(GameObject prefab, Dictionary<GameObject, PrefabParts> cache)
    {
        if (cache.TryGetValue(prefab, out var cached)) return cached;

        var info = new PrefabParts { prefab = prefab };
        var inst = (GameObject)Object.Instantiate(prefab);
        inst.hideFlags = HideFlags.HideAndDontSave;
        // FBX kökü 100 ölçekli: lokal uzaydaki parçalar 1/100 boyutta.
        // Yerleşim matrisi bu ölçeği telafi etmeli.
        info.rootScale = inst.transform.lossyScale;
        var rootInv = inst.transform.worldToLocalMatrix;

        foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var mat = mr.sharedMaterial;
            if (mat == null) continue;

            // FBX içine gömülü materyal dönerse paket materyaline çöz:
            // aksi halde aynı isimli materyal farklı nesne olur ve batch'ler çakışır.
            string matPath = AssetDatabase.GetAssetPath(mat);
            if (string.IsNullOrEmpty(matPath) || matPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                var resolved = AssetDatabase.LoadAssetAtPath<Material>(
                    PackDir + "/Materials/" + mat.name + ".mat");
                if (resolved != null) mat = resolved;
            }

            Matrix4x4 local = rootInv * mr.transform.localToWorldMatrix;
            info.parts.Add((mf.sharedMesh, local, mat));
        }
        Object.DestroyImmediate(inst);
        cache[prefab] = info;
        return info;
    }

    static Dictionary<Material, Batch> BuildBatches(List<Placement> placements)
    {
        var batches = new Dictionary<Material, Batch>();
        var cache = new Dictionary<GameObject, PrefabParts>();

        foreach (var pl in placements)
        {
            if (pl.prefab == null) continue;
            var info = GetParts(pl.prefab, cache);
            Matrix4x4 placement = Matrix4x4.TRS(
                pl.position, pl.rotation, info.rootScale * pl.scale);

            foreach (var part in info.parts)
            {
                if (batches.TryGetValue(part.mat, out var batch) == false)
                {
                    batch = new Batch { material = part.mat };
                    batches[part.mat] = batch;
                }
                batch.parts.Add(new CombineInstance
                {
                    mesh = part.mesh,
                    transform = placement * part.local,
                    subMeshIndex = 0
                });
            }
        }
        return batches;
    }

    static int EmitBatches(string sceneName, Scene scene, Dictionary<Material, Batch> batches)
    {
        // Önce eski bake kökünü sil
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root == null) continue;
            var old = FindDeep(root.transform, BakedRootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        if (batches.Count == 0) return 0;

        if (AssetDatabase.IsValidFolder(BakedDir) == false)
            AssetDatabase.CreateFolder(PackDir, "Baked");
        if (AssetDatabase.IsValidFolder(BakedMeshDir) == false)
            AssetDatabase.CreateFolder(BakedDir, "Meshes");

        var container = new GameObject(BakedRootName);
        SceneManager.MoveGameObjectToScene(container, scene);

        // Sahnenin mevcut çevre grubunun altına koy (varsa)
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root == null) continue;
            if (root.name.Contains("ENVIRONMENT") == false) continue;
            container.transform.SetParent(root.transform, false);
            break;
        }

        int count = 0;
        foreach (var kv in batches)
        {
            var batch = kv.Value;
            if (batch.parts.Count == 0) continue;

            int vertexTotal = 0;
            foreach (var p in batch.parts)
                if (p.mesh != null) vertexTotal += p.mesh.vertexCount;

            var mesh = new Mesh
            {
                name = sceneName + "_" + SanitizeName(batch.material.name),
                indexFormat = (vertexTotal > 65000) ?
                    UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.CombineMeshes(batch.parts.ToArray(), true, true);
            mesh.RecalculateBounds();

            // Paket materyalleri düz renk (doku yok): kullanılmayan UV/tangent
            // kanallarını at, birleşik mesh asset'lerinin boyutunu yarıya indir.
            mesh.uv = null;
            mesh.uv2 = null; mesh.uv3 = null; mesh.uv4 = null;
            mesh.uv5 = null; mesh.uv6 = null; mesh.uv7 = null; mesh.uv8 = null;
            mesh.tangents = null;

            string meshPath = BakedMeshDir + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var go = new GameObject("ENV_" + SanitizeName(batch.material.name),
                typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(container.transform, false);
            go.isStatic = true;

            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = batch.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            count++;
        }
        return count;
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

    static string SanitizeName(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (char.IsLetterOrDigit(c)) sb.Append(c);
            else if (c == '_' || c == '-') sb.Append(c);
            else sb.Append('_');
        }
        return sb.ToString();
    }

    static int CountMissingScripts()
    {
        int n = 0;
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
        {
            if (go == null) continue;
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0) n++;
        }
        return n;
    }
}
