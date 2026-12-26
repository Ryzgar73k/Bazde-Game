#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Manual Play Mode smoke test. Only writes preview images and the test log.
public sealed class TrailPreviewPass : MonoBehaviour
{
    const string Folder="Assets/Resources/TrailCards";
    const string LogDir="Library/TrailReview";
    [MenuItem("Tools/Parkur/Trail Android preview %#F9")]
    static void Build(){
        if(Application.isPlaying || EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android || EditorUserBuildSettings.buildAppBundle)return;
        Directory.CreateDirectory(LogDir);
        var levels=new System.Collections.Generic.List<string>();
        foreach(var entry in EditorBuildSettings.scenes)if(entry.enabled)levels.Add(entry.path);
        string destination="Builds/Bazde-Preview-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".apk";
        string log=LogDir+"/build.txt";
        File.WriteAllText(log,destination+"\n");
        try{
            var result=BuildPipeline.BuildPlayer(levels.ToArray(),destination,BuildTarget.Android,BuildOptions.None);
            File.AppendAllText(log,result.summary.result+" errors="+result.summary.totalErrors+"\n");
            foreach(var step in result.steps)foreach(var msg in step.messages)
                if(msg.type==LogType.Error || msg.type==LogType.Exception)File.AppendAllText(log,msg.content+"\n");
        }catch(System.Exception ex){File.AppendAllText(log,ex.ToString());}
    }
    [MenuItem("Tools/Parkur/Trail preview pass %#F8")]
    static void Run(){
        if(!Application.isPlaying || SceneManager.GetActiveScene().name!="MainMenu" || FindAnyObjectByType<TrailPreviewPass>())return;
        var obj=new GameObject("Preview capture");DontDestroyOnLoad(obj);
        obj.AddComponent<TrailPreviewPass>();
    }
    void Report(string msg,string stack,LogType type){
        if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)
            File.AppendAllText(LogDir+"/report.txt",msg+" "+stack+"\n");
    }
    void OnDestroy(){Application.logMessageReceived-=Report;}
    IEnumerator Start(){
        Directory.CreateDirectory(Folder);Directory.CreateDirectory(LogDir);
        File.WriteAllText(LogDir+"/report.txt","Preview pass\n");
        Application.logMessageReceived+=Report;
        for(int i=-1;i<=12;i++){
            string label=i<0?"MainMenu":i==0?"Tutorial":"Level"+i;
            if(i>=0)yield return SceneManager.LoadSceneAsync(label);
            yield return new WaitForSecondsRealtime(.85f);
            yield return new WaitForEndOfFrame();
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(LogDir+"/"+label+".jpg",frame.EncodeToJPG(93));
            Destroy(frame);
            var p=FindAnyObjectByType<PlayerController>();
            File.AppendAllText(LogDir+"/report.txt",label+" scenery="+(FindAnyObjectByType<TrailScenery>()!=null)+" hero="+(p!=null)+" secret="+(FindAnyObjectByType<TrailSecret>()!=null)+"\n");
            if(i<=0)continue;
            var canvases=FindObjectsByType<Canvas>();
            foreach(var c in canvases)if(c)c.enabled=false;
            yield return null;
            yield return new WaitForEndOfFrame();
            frame=ScreenCapture.CaptureScreenshotAsTexture();
            var tmp=RenderTexture.GetTemporary(384,216,0,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            Graphics.Blit(frame,tmp);
            RenderTexture.active=tmp;
            var small=new Texture2D(384,216,TextureFormat.RGB24,false);
            small.ReadPixels(new Rect(0,0,384,216),0,0);small.Apply();
            RenderTexture.active=old;RenderTexture.ReleaseTemporary(tmp);
            File.WriteAllBytes(Folder+"/"+label+".jpg",small.EncodeToJPG(87));
            Destroy(frame);Destroy(small);
            if(i==1 && p){
                Vector3 origin=p.transform.position;
                PlayerInputState.TouchMove=Vector2.up;
                yield return new WaitForSeconds(.34f);
                PlayerInputState.TouchJumpPressed=true;
                PlayerInputState.TouchJumpHeld=true;
                PlayerInputState.LastJumpFromTouch=true;
                PlayerInputState.LastJumpWasSmall=false;
                yield return new WaitForSeconds(.29f);
                var diff=p.transform.position-origin;
                File.AppendAllText(LogDir+"/report.txt","Movement and jump delta="+diff+"\n");
                PlayerInputState.ResetTouchInput();
            }
        }
        yield return SceneManager.LoadSceneAsync("MainMenu");
        File.AppendAllText(LogDir+"/report.txt","Done\n");
        Destroy(gameObject);
        EditorApplication.isPlaying=false;
    }
}
#endif
