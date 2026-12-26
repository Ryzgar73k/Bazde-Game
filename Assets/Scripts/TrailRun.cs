using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static TrailOptions;

public sealed class TrailRun : MonoBehaviour
{
    LevelGoal goal;
    PlayerController hero;
    int level,index;
    readonly List<Vector4> samples=new();
    Vector4[] best;
    GameObject echo;
    Mesh silhouette;
    Material ink;
    string PathName=>Path.Combine(Application.persistentDataPath,"run_"+level+".bin");
    static int Today=>DateTime.Now.Date.Subtract(new DateTime(2020,1,1)).Days;
    public static int Daily {
        get {
            if(PlayerPrefs.GetInt("trail.day",-1)!=Today){
                PlayerPrefs.SetInt("trail.day",Today);
                PlayerPrefs.SetInt("trail.route",1+Today%Mathf.Clamp(SaveManager.HighestUnlockedLevel,1,12));
            }
            return Mathf.Clamp(PlayerPrefs.GetInt("trail.route",1),1,SaveManager.HighestUnlockedLevel);
        }
    }
    public static bool Done=>PlayerPrefs.GetInt("trail.done",-1)==Today;
    public static string Medal(int n)=> PlayerPrefs.GetInt("trail.rank"+n) switch {
        3=>L("ALTIN","ZÊR"), 2=>L("GÜMÜŞ","ZÎV"), 1=>L("BRONZ","BRONZ"),_=>""};
    public static string Award {get; private set;}
    public static void ResetAwards(){
        for(int i=1;i<=12;i++)PlayerPrefs.DeleteKey("trail.rank"+i);
        foreach(string k in new[]{"day","route","done","outfit","secret"})PlayerPrefs.DeleteKey("trail."+k);
    }

    void Start(){
        Award="";
        goal=GetComponent<LevelGoal>();hero=FindAnyObjectByType<PlayerController>();
        if(!hero || !LevelCatalog.TryParseLevelNumber(gameObject.scene.name,out level)){enabled=false;return;}
        hero.OnLanded+=Landing;
        var save=SaveManager.GetLevel(level);
        if(save.HasBestTime && File.Exists(PathName)){
            try{
                using var reader=new BinaryReader(File.OpenRead(PathName));
                float time=reader.ReadSingle();
                int count=reader.ReadInt32();
                if(count<2 || count>18000 || Mathf.Abs(time-save.bestTimeSeconds)>.02f || reader.BaseStream.Length!=8+count*16)return;
                var data=new Vector4[count];
                for(int i=0;i<count;i++)data[i]=new Vector4(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                best=data;
            }catch(IOException){best=null;}catch(UnauthorizedAccessException){best=null;}
        }
    }
    void Landing(Vector3 pos,float speed,float duration){
        if(duration<.52f || !hero.canControl || speed<4 || !LevelHUD.Instance)return;
        Vector3 p=hero.GetWorldFootPosition()+Vector3.up*.22f;
        foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
            if(!Physics.Raycast(p+d*.54f,Vector3.down,.55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return;
        if(Time.time-lastPraise<9)return;
        lastPraise=Time.time;
        LevelHUD.Instance.ShowToast(L("Temiz iniş!","Daketina xweş!"),.72f);
    }
    float lastPraise=-10;
    void LateUpdate(){
        if(!hero || goal.IsFinished || Time.deltaTime<=0)return;
        float t=goal.LevelElapsedTime;
        if(samples.Count<18000 && (samples.Count==0 || t-samples[samples.Count-1].w>=.095f)){
            var p=hero.transform.position;samples.Add(new Vector4(p.x,p.y,p.z,t));
        }
        if(best==null)return;
        while(index+1<best.Length && best[index+1].w<t)index++;
        if(!Ghost || index+1>=best.Length){if(echo)echo.SetActive(false);return;}
        Vector3 a=best[index],b=best[index+1];
        Vector3 target=(b-a).sqrMagnitude>9?a:Vector3.Lerp(a,b,Mathf.InverseLerp(best[index].w,best[index+1].w,t));
        if(!echo) CreateEcho();
        if(!echo)return;
        echo.SetActive((hero.transform.position-target).sqrMagnitude>1.4f);
        echo.transform.position=target;
        Vector3 dir=b-a;dir.y=0;
        if(dir.sqrMagnitude>.001f)echo.transform.rotation=Quaternion.LookRotation(dir);
    }
    void CreateEcho(){
        var skin=hero.GetComponentInChildren<SkinnedMeshRenderer>();
        var shader=Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        if(!skin || !shader){best=null;return;}
        echo=new GameObject("Personal best");
        var body=new GameObject("Silhouette",typeof(MeshFilter),typeof(MeshRenderer));
        body.transform.SetParent(echo.transform,false);
        body.transform.localPosition=hero.transform.InverseTransformPoint(skin.transform.position);
        body.transform.localRotation=Quaternion.Inverse(hero.transform.rotation)*skin.transform.rotation;
        silhouette=new Mesh();skin.BakeMesh(silhouette,true);
        body.GetComponent<MeshFilter>().sharedMesh=silhouette;
        ink=new Material(shader){color=new Color(.15f,.88f,1,.23f)};
        var r=body.GetComponent<MeshRenderer>();r.sharedMaterial=ink;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public void Finish(int suns,int total,int deaths,bool record){
        if(!enabled || level<1)return;
        if(echo)echo.SetActive(false);
        int rank=1+(deaths==0?1:0)+(total>0 && suns>=total?1:0);
        string key="trail.rank"+level;
        PlayerPrefs.SetInt(key,Math.Max(rank,PlayerPrefs.GetInt(key)));
        bool daily=level==Daily && !Done;
        if(daily) PlayerPrefs.SetInt("trail.done",Today);
        Award=(daily?L("GÜNLÜK • ","ROJANE • "):"")+(rank==3?L("ALTIN","ZÊR"):deaths==0?L("KUSURSUZ","BÊ KÊMASÎ"):rank==2?L("GÜMÜŞ","ZÎV"):L("BRONZ","BRONZ"));
        PlayerPrefs.Save();
        if(!record || samples.Count<2 || samples.Count>=18000)return;
        try{
            using var writer=new BinaryWriter(File.Create(PathName));
            writer.Write(goal.LevelElapsedTime);writer.Write(samples.Count);
            foreach(var p in samples){writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);writer.Write(p.w);}
        }catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException){ Debug.LogWarning("Replay unavailable: "+ex.Message); }
    }
    void OnDestroy(){
        if(hero)hero.OnLanded-=Landing;
        if(silhouette)Destroy(silhouette);
        if(ink)Destroy(ink);
        if(echo)Destroy(echo);
    }
}
