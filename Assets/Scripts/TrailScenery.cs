using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only visual meshes are replaced. Colliders and project assets retain their original geometry.
public sealed class TrailScenery : MonoBehaviour
{
    readonly Dictionary<Mesh,Mesh> copies=new();
    readonly List<Transform> trees=new();
    readonly List<Quaternion> rest=new();
    Mesh fire;
    Texture2D stone;
    public static void Ensure(){
        if(!FindAnyObjectByType<TrailScenery>())new GameObject("Trail scenery").AddComponent<TrailScenery>();
    }
    Texture2D water;
    static readonly int Map=Shader.PropertyToID("_BaseMap");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){
        SceneManager.sceneLoaded-=Loaded;
        SceneManager.sceneLoaded+=Loaded;
    }
    static void Loaded(Scene scene,LoadSceneMode mode){
        if(mode!=LoadSceneMode.Single || !(scene.name=="MainMenu" || scene.name=="Tutorial" || LevelCatalog.IsGameplayScene(scene.name))) return;
        Ensure();
    }
    void Start(){
        var scene=gameObject.scene.name;
        var runner=FindAnyObjectByType<PlayerController>();
        if(runner){TrailRewards.Dress(runner.animator);runner.gameObject.AddComponent<TrailContact>();}
        var actor=FindAnyObjectByType<MenuHeroShowcaseAnimator>();
        if(actor)TrailRewards.Dress(actor.GetComponentInChildren<Animator>());
        if(scene=="Level1")TrailRewards.Secret();
        if(!RenderSettings.fog && scene!="Level9" && scene!="Level10" && scene!="Level11"){
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=46;
            RenderSettings.fogEndDistance=250;
            RenderSettings.fogColor=Color.Lerp(RenderSettings.ambientSkyColor,new Color(.59f,.72f,.81f),scene=="Level12"?.16f:.63f);
            RenderSettings.fog=true;
        }
        foreach(var f in FindObjectsByType<MeshFilter>()){
            var mesh=f.sharedMesh;
            if(!mesh || !f.TryGetComponent<MeshRenderer>(out var renderer) || renderer.isPartOfStaticBatch) continue;
            string id=mesh.name;
            if(f.name=="BrazierStone" || f.name=="TorchPedestal"){
                if(!copies.TryGetValue(mesh,out var bowl))copies[mesh]=bowl=Bowl(f.name=="BrazierStone");
                f.sharedMesh=bowl;
                if(!stone)stone=Stone();
                var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
                block.SetTexture(Map,stone);renderer.SetPropertyBlock(block);
                continue;
            }
            if(id=="FlameCore" || f.name=="TorchFlame" || f.name=="NewrozFlame"){
                if(!fire) fire=Flame();
                f.sharedMesh=fire;
                continue;
            }
            if(id=="WavySeaPlane"){
                if(!TrailOptions.Eco){
                    if(!copies.TryGetValue(mesh,out var sea)) copies[mesh]=sea=Sea(mesh.bounds);
                    f.sharedMesh=sea;
                }
                continue;
            }
            if(f.name.StartsWith("WavySea") || id.StartsWith("WavySea")){
                var mat=renderer.sharedMaterial;
                if(mat && mat.HasProperty(Map) && !mat.GetTexture(Map)){
                    if(!water) water=Ripples();
                    var props=new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(props);props.SetTexture(Map,water);renderer.SetPropertyBlock(props);
                }
            }
            if(!TrailOptions.Eco && trees.Count<48 && f.name.StartsWith("FirTree_") && !f.gameObject.isStatic && !f.GetComponent<Collider>()){
                trees.Add(f.transform);rest.Add(f.transform.localRotation);
            }
            if(!mesh.isReadable || mesh.vertexCount>65000 || mesh.vertexCount<3) continue;
            if(f.name.StartsWith("FirTree_") || id.Contains("Tree") || id.Contains("Bush") || id.Contains("Mountain") && !id.Contains("Flag") || id.Contains("Pedestal") || id.Contains("Rock") || f.name.StartsWith("ValleyRock") || id.Contains("WavySea") || id.Contains("Cylinder") || id=="Cube" && (f.name.Contains("Platform") || f.name.Contains("Step"))){
                if(!copies.TryGetValue(mesh,out Mesh copy)){
                    copy=id=="Cube"?RoundedBlock():Smooth(mesh);
                    copies.Add(mesh,copy);
                }
                f.sharedMesh=copy;
            }
        }
    }
    void Update(){
        if(Time.frameCount%2!=0)return;
        for(int i=0;i<trees.Count;i++) if(trees[i])
            trees[i].localRotation=rest[i]*Quaternion.Euler(0,0,.68f*Mathf.Sin(Time.time*1.35f+i*1.8f));
    }
    // More samples near the parkour route, unchanged world-space extent and wave shader.
    static Mesh Sea(Bounds bounds){
        const int n=112;
        var vertices=new Vector3[(n+1)*(n+1)];
        var uv=new Vector2[vertices.Length];
        var tri=new int[n*n*6];int j=0;
        float Axis(float u){float s=u*2-1;return s*(.075f+.925f*Mathf.Abs(s));}
        for(int z=0;z<=n;z++)for(int x=0;x<=n;x++){
            int i=z*(n+1)+x;
            Vector2 q=new Vector2(x,z)/n;
            uv[i]=q;vertices[i]=new Vector3(Axis(q.x)*bounds.extents.x,0,Axis(q.y)*bounds.extents.z);
            if(x==n || z==n)continue;
            tri[j++]=i;tri[j++]=i+n+1;tri[j++]=i+n+2;
            tri[j++]=i;tri[j++]=i+n+2;tri[j++]=i+1;
        }
        var m=new Mesh{name="Smooth water",vertices=vertices,uv=uv,triangles=tri,bounds=bounds};
        m.RecalculateNormals();return m;
    }
    static Mesh Smooth(Mesh source){
        Mesh m=Instantiate(source);
        var vertices=m.vertices; var normals=m.normals;
        if(normals.Length!=vertices.Length){m.RecalculateNormals();normals=m.normals;}
        var sums=new Dictionary<Vector3Int,Vector3>();
        Vector3Int Key(int i)=>Vector3Int.RoundToInt(vertices[i]*1000);
        for(int i=0;i<normals.Length;i++){
            var key=Key(i);sums.TryGetValue(key,out var n);sums[key]=n+normals[i];
        }
        for(int i=0;i<normals.Length;i++){
            var n=sums[Key(i)].normalized;
            if(Vector3.Dot(n,normals[i])>.38f) normals[i]=Vector3.Slerp(normals[i],n,.84f).normalized;
        }
        m.normals=normals;
        return m;
    }
    static Mesh RoundedBlock(){
        var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
        float[] p={-.5f,-.482f,.482f,.5f};
        foreach(var face in new[]{Vector3.up,Vector3.down,Vector3.forward,Vector3.back,Vector3.right,Vector3.left}){
            var a=face.y==0?Vector3.up:Vector3.right;
            var b=Vector3.Cross(face,a);
            for(int y=0;y<4;y++)for(int x=0;x<4;x++){
                Vector3 outer=face*.5f+a*p[x]+b*p[y];
                Vector3 inner=Vector3.Max(Vector3.one*-.482f,Vector3.Min(outer,Vector3.one*.482f));
                Vector3 normal=(outer-inner).normalized;
                int j=v.Count;v.Add(inner+normal*.018f);n.Add(normal);uv.Add(new Vector2(.5f+p[x],.5f+p[y]));
                if(x*y!=0)t.AddRange(new[]{j-5,j-4,j,j-5,j,j-1});
            }
        }
        var m=new Mesh{name="Chamfer"};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateTangents();return m;
    }
    static Texture2D Stone(){
        const int n=128;
        var t=new Texture2D(n,n,TextureFormat.RGB24,true);
        var colors=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=x/(float)n,v=y/(float)n;
            float c=.78f+.12f*Mathf.PerlinNoise(11*u,24*v)+.10f*Mathf.PerlinNoise(72*u,92*v);
            c+=.03f*Mathf.Sin(v*94.248f+Mathf.Sin(u*18.8496f)*2);
            colors[y*n+x]=new Color(c,c*.985f,c*.95f);
        }
        t.SetPixels32(colors);t.Apply(true,true);return t;
    }
    static Mesh Bowl(bool large){
        Vector2[] profile=large?
            new Vector2[]{new(0,0),new(.69f,0),new(.72f,.04f),new(.57f,.25f),new(.53f,.28f),new(.36f,.29f),new(.32f,.35f),new(.27f,.74f),new(.31f,.82f),new(.52f,.93f),new(.83f,1.17f),new(.9f,1.24f),new(.88f,1.34f),new(.82f,1.38f),new(.69f,1.38f),new(.55f,1.31f),new(0,1.31f)}:
            new Vector2[]{new(0,0),new(.39f,0),new(.4f,.04f),new(.31f,.2f),new(.28f,.22f),new(.19f,.23f),new(.15f,1.53f),new(.18f,1.6f),new(.36f,1.81f),new(.38f,1.86f),new(.355f,1.88f),new(0,1.88f)};
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();var normals=new List<Vector3>();
        const int segments=32;
        for(int j=0;j<profile.Length;j++){
            var slope=profile[Mathf.Min(j+1,profile.Length-1)]-profile[Mathf.Max(0,j-1)];
            for(int i=0;i<=segments;i++){
                float u=i/(float)segments;
                Vector3 radial=new Vector3(Mathf.Cos(u*2*Mathf.PI),0,Mathf.Sin(u*2*Mathf.PI));
                int a=v.Count;
                v.Add(radial*profile[j].x+Vector3.up*profile[j].y);
                normals.Add((radial*slope.y-Vector3.up*slope.x).normalized);
                uv.Add(new Vector2(u*3,profile[j].y));
                if(i<segments && j+1<profile.Length){int b=a+segments+1;t.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
            }
        }
        var m=new Mesh{name="Carved stone"};m.SetVertices(v);m.SetNormals(normals);m.SetTriangles(t,0);m.SetUVs(0,uv);m.RecalculateTangents();return m;
    }
    static Mesh Flame(){
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int k=0;k<3;k++){
            int start=v.Count;
            for(int y=0;y<=10;y++){
                float h=y*.1f, side=k==0?0:k==1?1:-1;
                float r=(k==0?.203f:.108f)*Mathf.Pow(1-h,.78f)*(.71f+.48f*Mathf.Sin(h*5));
                float dx=side*(.135f+.074f*h)+.051f*Mathf.Sin(h*6+k)*h;
                for(int x=0;x<16;x++){
                    float angle=Mathf.PI*x/8;
                    v.Add(new Vector3(dx+r*Mathf.Cos(angle),h*(k==0?.78f:k==1?.53f:.42f),side*.06f+r*Mathf.Sin(angle)));
                    uv.Add(new Vector2(x/16f,h));
                    int a=start+y*16+x,b=start+y*16+(x+1)%16;
                    if(y<10)t.AddRange(new[]{a,a+16,b,b,a+16,b+16});
                }
            }
        }
        var mesh=new Mesh{name="Newroz"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();return mesh;
    }
    static Texture2D Ripples(){
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGB24,true);
        var colors=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=2*Mathf.PI*x/n,v=2*Mathf.PI*y/n;
            float wave=Mathf.Sin(19*v+2*Mathf.Sin(5*u+3*v)+Mathf.Sin(8*u-v));
            float c=.91f+.045f*wave+.045f*Mathf.Sin(9*v+3*u);
            colors[y*n+x]=new Color(c*.92f,c,Mathf.Min(c*1.07f,1));
        }
        tex.SetPixels32(colors);tex.Apply(true,true);return tex;
    }
    void OnDestroy(){
        foreach(var m in copies.Values)Destroy(m);
        if(fire)Destroy(fire);
        if(water)Destroy(water);
        if(stone)Destroy(stone);
    }
}
