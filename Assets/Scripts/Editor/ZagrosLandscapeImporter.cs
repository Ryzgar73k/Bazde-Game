using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Each small .zagros source produces the render meshes at import time.
// Original terrain assets remain the placement surface for existing props.
[ScriptedImporter(4, "zagros")]
public sealed class ZagrosLandscapeImporter : ScriptedImporter
{
    const string Folder = "Assets/Environment/Generated/";
    const string ShaderPath = "Assets/Environment/Shaders/ZagrosLandscape.shader";

    [Serializable]
    class Profile
    {
        public int level;
        public int groves;
        public float snowLine;
        public string meadow, shade, leaf, rock;
    }

    sealed class Batch
    {
        readonly List<Vector3> positions = new();
        readonly List<Color32> colors = new();

        public void Face(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            positions.Add(a); positions.Add(b); positions.Add(c);
            colors.Add(ca); colors.Add(cb); colors.Add(cc);
        }

        public void Solid(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            color.a = 0;
            Face(a,b,c,color,color,color);
        }

        public Mesh Finish(string id)
        {
            var mesh = new Mesh { name = id };
            if (positions.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetTriangles(Enumerable.Range(0, positions.Count).ToArray(), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    Profile profile;
    System.Random rng;
    Vector3[] valley;
    float inner, summit;
    Vector3 flag;
    List<Vector3> trees;
    Color meadow, shade, leaf, rock;
    readonly Vector3 up = Vector3.up;

    static Color Tint(string hex)
    {
        if (!ColorUtility.TryParseHtmlString("#" + hex, out var c)) throw new FormatException(hex);
        return c.linear;
    }

    float R(float a, float b) => Lerp(a,b,(float)rng.NextDouble());
    static Vector3 Radial(float a) => new Vector3(Cos(a),0,Sin(a));
    float Noise(Vector3 v, float scale) =>
        PerlinNoise(35 + profile.level * 7 + v.x * scale, 58 + v.z * scale);

    public override void OnImportAsset(AssetImportContext ctx)
    {
        profile = JsonUtility.FromJson<Profile>(File.ReadAllText(ctx.assetPath));
        rng = new System.Random(profile.level * 7283);
        meadow = Tint(profile.meadow);
        shade = Tint(profile.shade);
        leaf = Tint(profile.leaf);
        rock = Tint(profile.rock);

        Mesh Source(string name)
        {
            string path = $"{Folder}Meshes/{name}_L{profile.level}.asset";
            ctx.DependsOnSourceAsset(path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        ctx.DependsOnSourceAsset(ShaderPath);
        var mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath)) { name = "Zagros" };
        ctx.AddObjectToAsset("Landscape", mat);
        ctx.SetMainObject(mat);

        var rim = Source("ValleyRim");
        var peaks = Source("MountainRing");
        flag = Source("MountainFlagDrape").bounds.center;
        valley = rim.vertices;
        inner = rim.bounds.extents.x - 110;
        summit = peaks.bounds.max.y;
        BuildTerrain(ctx, peaks, true);

        // Separate quadrants allow frustum culling without thousands of GameObjects.
        var sectors = new[] { new Batch(), new Batch(), new Batch(), new Batch() };
        trees = new List<Vector3>();
        for (int i = 0; i < profile.groves; i++)
        {
            float angle = (i + R(-.3f,.3f)) * 2 * PI / profile.groves;
            var outwards = Radial(angle);
            var along = Radial(angle + PI/2);
            var center = outwards * (inner + R(28,54));
            var batch = sectors[(center.x > 0 ? 1 : 0) + (center.z > 0 ? 2 : 0)];
            int species = (i+profile.level)%3;
            int count = rng.Next(3,6);
            float height = R(15,23);
            for (int j = 0; j < count; j++)
            {
                // Keep the tallest crown behind a lower, asymmetric fan of saplings.
                float side = (j%2==0 ? 1 : -1) * ((j+1)/2) * R(7,9);
                var p = center + along*side - outwards*(j==0 ? 0 : R(2,12));
                if (!Ground(ref p) || p.y < -10 || trees.Exists(t => (t-p).sqrMagnitude < 40)) continue;
                trees.Add(p);
                Tree(batch,p,height*(j==0 ? 1 : R(.49f,.83f)),species);
            }

            var basePoint = center - outwards*R(10,16) + along*R(-9,9);
            bool stone = i%3!=0;
            var tint = stone ? Color.Lerp(rock,Tint("B9B5A5"),.48f) : Color.Lerp(leaf,meadow,.25f);
            for (int j=0; j<3; j++)
            {
                var p = basePoint + along*(j==0 ? 0 : j==1 ? 4 : -3) - outwards*j;
                if (!Ground(ref p) || p.y < -10) continue;
                float size = (j==0 ? 4.5f : 2.5f) * R(.82f,1.18f);
                Blob(batch,p,new Vector3(size,size*(stone ? .94f : .69f),size*.84f),tint*R(.87f,1.1f));
            }
            for (int j=0; j<5; j++)
            {
                var p = basePoint + along*R(-12,12) - outwards*R(2,7);
                if (Ground(ref p) && p.y > -10) Grass(batch,p);
            }
        }
        BuildTerrain(ctx, rim, false);
        for (int i = 0; i < sectors.Length; i++)
        {
            string id = "Grove_" + i;
            ctx.AddObjectToAsset(id,sectors[i].Finish(id));
        }
    }

    // Vertical projection onto the original flat triangles, including uneven crests.
    bool Ground(ref Vector3 p)
    {
        float radius = p.magnitude;
        if (radius < inner + 9 || radius > inner + 63) return false;
        for (int i = 0; i < valley.Length; i += 3)
        {
            var a = valley[i];
            var b = valley[i+1]-a;
            var c = valley[i+2]-a;
            var d = p-a;
            float det = b.x*c.z - c.x*b.z;
            if (Abs(det) < .001f) continue;
            float u = (d.x*c.z - c.x*d.z)/det;
            float v = (b.x*d.z - d.x*b.z)/det;
            if (u < 0 || v < 0 || u+v > 1) continue;
            p.y = a.y + u*b.y + v*c.y;
            return true;
        }
        return false;
    }

    void BuildTerrain(AssetImportContext ctx, Mesh source, bool mountain)
    {
        var batch = new Batch();
        var v = source.vertices;
        for (int i = 0; i < v.Length; i += 3)
        {
            var a = mountain ? Ridge(v[i]) : BackSlope(v[i]);
            var b = mountain ? Ridge(v[i+1]) : BackSlope(v[i+1]);
            var c = mountain ? Ridge(v[i+2]) : BackSlope(v[i+2]);
            batch.Face(a,b,c,Paint(a,mountain),Paint(b,mountain),Paint(c,mountain));
        }
        string id = mountain ? "HorizonMountainRange" : "ValleyRim";
        ctx.AddObjectToAsset(id,batch.Finish(id));
    }

    // Close the channel behind the meadow without moving the planted face.
    Vector3 BackSlope(Vector3 p)
    {
        float r = new Vector2(p.x,p.z).magnitude - inner;
        p.y = Lerp(p.y,Max(p.y,-3f),InverseLerp(67,90,r));
        return p;
    }

    Vector3 Ridge(Vector3 p)
    {
        float mask = InverseLerp(60,110,Vector2.Distance(new Vector2(p.x,p.z),new Vector2(flag.x,flag.z)));
        float angle = Atan2(p.z,p.x);
        float spurs = Sin(10*angle + profile.level + 1.4f*Sin(5*angle))*.18f
                    + Sin(17*angle + .3f*profile.level)*.09f;
        p.y += mask * Max(0,p.y) * spurs;
        return p;
    }

    Color Paint(Vector3 p, bool mountain)
    {
        float variation = Noise(p,.012f);
        var col = Color.Lerp(shade,meadow,.42f + .49f*variation);
        col.a = 0;
        if (!mountain) return col;

        float height = p.y / summit;
        var cliff = Color.Lerp(rock,Tint("7691A5"),.54f);
        col = Color.Lerp(Color.Lerp(shade,meadow,.25f),cliff,InverseLerp(.01f,.33f,height));
        // Broad tongues of snow follow alternating folds, with no tiled texture.
        float azimuth = Atan2(p.z,p.x);
        float drift = .105f * Sin(25*azimuth + profile.level + 2*Sin(7*azimuth))
                    + .12f*(Noise(p,.014f)-.5f);
        col.a = Clamp01(.5f + (height + drift - profile.snowLine)*1.2f);
        return col;
    }

    void Tree(Batch batch, Vector3 p, float h, int species)
    {
        var bark = Tint("825036");
        // A small contact patch follows the hillside at the foot of each trunk.
        var shadow = Color.Lerp(shade,meadow,.30f);
        var edge = new Vector3[8];
        for (int i=0; i<edge.Length; i++)
        {
            var q = p + Radial(i*PI/4)*(.23f*h);
            q.y = 0;
            if (!Ground(ref q)) q = p;
            edge[i] = q+up*.09f;
        }
        for (int i=0; i<edge.Length; i++)
            batch.Solid(p+up*.12f,edge[(i+1)%8],edge[i],shadow);
        float angle = R(0,6.28f);
        for (int i=0; i<5; i++)
        {
            var a = p + Radial(angle+i*2*PI/5)*(.046f*h) - up*1.2f;
            var b = p + Radial(angle+(i+1)*2*PI/5)*(.046f*h) - up*1.2f;
            batch.Solid(a,p+up*(.81f*h),b,bark);
        }
        var crown = Color.Lerp(leaf,shade,R(0,.27f))*R(.96f,1.17f);
        if (species == 0)
        {
            // Broad crowns with asymmetric side lobes.
            crown = Color.Lerp(crown,meadow,.23f);
            var center = p + up*(.68f*h);
            Blob(batch,center,Vector3.one*(.39f*h),crown);
            for (int j=0; j<2; j++)
                Blob(batch,center + Radial(angle+j*2.6f)*(.26f*h) - up*.09f*h,
                    Vector3.one*(.25f*h),crown*R(.8f,1.25f));
        }
        else if (species == 1)
        {
            Blob(batch,p+up*.60f*h,new Vector3(.205f,.44f,.205f)*h,
                Color.Lerp(crown,meadow,.36f));
        }
        else
        {
            crown = Color.Lerp(crown,Tint("106957"),.65f);
            for (int j=0; j<2; j++)
            {
                var basePos = p + up*(.20f+.265f*j)*h;
                float radius = h*(.32f-.079f*j);
                for (int i=0; i<7; i++)
                {
                    var a = basePos + Radial(angle+i*2*PI/7)*radius;
                    var b = basePos + Radial(angle+(i+1)*2*PI/7)*radius;
                    batch.Solid(a,basePos+up*.55f*h,b,crown*(.72f+.48f*j));
                    batch.Solid(basePos,a,b,crown*.38f);
                }
                angle += .39f;
            }
        }
    }

    void Blob(Batch batch, Vector3 p, Vector3 size, Color color)
    {
        float phase = R(0,2*PI);
        var belt = new Vector3[10];
        for (int i=0; i<10; i++)
        {
            var offset = Radial(phase+i*PI/5)*R(.9f,1.07f) + up*((i%2==0 ? -.35f : .42f)+R(-.055f,.055f));
            belt[i] = p+Vector3.Scale(offset,size);
        }
        for (int i=0; i<10; i+=2)
        {
            var a = belt[i]; var b = belt[i+1];
            var c = belt[(i+2)%10]; var d = belt[(i+3)%10];
            batch.Solid(a,b,c,color*.83f);
            batch.Solid(c,b,d,color);
            batch.Solid(p+up*size.y,d,b,color*1.12f);
            batch.Solid(p-up*size.y,a,c,color*.62f);
        }
    }

    void Grass(Batch batch, Vector3 p)
    {
        var color = Color.Lerp(leaf,meadow,R(.19f,.57f));
        float h = R(1.1f,2.1f);
        for (int i=0; i<4; i++)
        {
            var dir = Radial(i*2.4f);
            var center = p + dir*.23f - up*.38f;
            var w = Vector3.Cross(dir,up)*.58f;
            var tip = p + dir*R(.34f,1.02f) + up*h*R(.47f,1);
            batch.Solid(center-w,tip,center+w,color);
            batch.Solid(center+w,tip,center-w,color);
        }
    }

    public static void Apply(GameObject root, int level)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath($"{Folder}Landscapes/L{level}.zagros");
        var mat = assets.OfType<Material>().Single();
        var meshes = assets.OfType<Mesh>().ToArray();
        if (meshes.Length != 6 || ShaderUtil.ShaderHasError(mat.shader))
            throw new InvalidOperationException($"Landscape import failed for L{level}");
        foreach (var mesh in meshes)
        {
            var child = root.transform.Find(mesh.name);
            if (!child)
            {
                child = new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
                child.SetParent(root.transform,false);
            }
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { mat };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    public static void UpdatePrefab(int level)
    {
        string path = $"{Folder}Prefabs/Biomes/ZagrosMountains_L{level}.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Apply(root,level);
            PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
            if (!saved) throw new IOException(path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
