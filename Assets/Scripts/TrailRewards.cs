using UnityEngine;
using UnityEngine.UI;
using static TrailOptions;

public static class TrailRewards
{
    static readonly Color[] Dyes={Color.white,new Color(.04f,.65f,.76f),new Color(.88f,.095f,.085f),new Color(1,.68f,.08f),new Color(.55f,.28f,1)};
    static readonly int[] Goals={0,8,32,72,0};
    static int Outfit=>Mathf.Clamp(PlayerPrefs.GetInt("trail.outfit"),0,4);
    static bool Open(int i)=>i==4?PlayerPrefs.HasKey("trail.secret"):SaveManager.TotalSunsCollected>=Goals[i];
    static string Name(int i)=>i switch{
        1=>L("Turkuaz","Fîrûze"),2=>L("Nar","Hinar"),3=>L("Altın","Zêr"),4=>L("Zagros","Zagros"),_=>L("Klasik","Klasîk")};

    public static void Menu(Transform parent,System.Action<int> play){
        int n=TrailRun.Daily;
        RuntimeUIFactory.CreateButton("Daily",parent,L("Günlük","Rojane")+"  •  "+n.ToString("00")+(TrailRun.Done?"  +":""),Vector2.zero,new Vector2(300,82),new Vector2(211,138),UIButtonStyle.Primary,()=>play(n),28);
        Button outfit=null;
        string Label()=>L("Şal","Şal")+"  •  "+Name(Outfit);
        outfit=RuntimeUIFactory.CreateButton("Scarf",parent,Label(),Vector2.zero,new Vector2(316,82),new Vector2(536,138),UIButtonStyle.Secondary,()=>{
            int i=Outfit;
            do{i=(i+1)%5;}while(!Open(i));
            PlayerPrefs.SetInt("trail.outfit",i);PlayerPrefs.Save();
            outfit.GetComponentInChildren<Text>().text=Label();
            var actor=Object.FindAnyObjectByType<MenuHeroShowcaseAnimator>();
            if(actor)Dress(actor.GetComponentInChildren<Animator>());
            MenuHeroShowcaseAnimator.TriggerCelebrate();
        },26);
        int next=0;
        for(int i=1;i<=3;i++)if(!Open(i)){next=Goals[i];break;}
        RuntimeUIFactory.CreateLabel("ScarfGoal",parent,next>0?L("Yeni şal","Şala nû")+"  "+SaveManager.TotalSunsCollected+"/"+next+"  "+Loc.T("Güneş"):Open(4)?L("Zagros açıldı","Zagros vebû"):L("Gizli rota • 01","Rêya veşartî • 01"),22,Color.white,TextAnchor.MiddleCenter,Vector2.zero,new Vector2(460,42),new Vector2(536,69));
    }
    public static void Dress(Animator a){
        if(!a || !a.isHuman)return;
        Transform neck=a.GetBoneTransform(HumanBodyBones.Neck);
        if(!neck)return;
        var old=neck.Find("TrailScarf");
        if(old)Object.Destroy(old.gameObject);
    }

    // Short out-and-back route. It doesn't bypass any checkpoint or change the sun total.
    public static void Secret(){
        var pad=GameObject.Find("UTurn_1 (1)");
        if(!pad)return;
        var col=pad.GetComponentInChildren<Collider>();
        if(!col)return;
        var start=col.bounds.center;start.y=col.bounds.max.y;
        for(int i=1;i<=2;i++){
            Vector3 point=start+new Vector3(0,.12f*i,3.65f*i);
            var block=Object.Instantiate(pad,pad.transform.parent);
            block.transform.localScale=Vector3.Scale(pad.transform.localScale,new Vector3(.72f,1,.72f));
            block.name="HiddenStep"+i;
            block.transform.position+=point-start;
            if(i==2)block.AddComponent<TrailSecret>().target=point;
        }
    }
}
public sealed class TrailSecret:MonoBehaviour
{
    public Vector3 target;
    PlayerController hero;
    void Start(){hero=FindAnyObjectByType<PlayerController>();}
    void Update(){
        if(!hero || !hero.IsGroundedForEffects || (hero.GetWorldFootPosition()-target).sqrMagnitude>1.8f)return;
        PlayerPrefs.SetInt("trail.secret",1);PlayerPrefs.Save();
        if(LevelHUD.Instance)LevelHUD.Instance.ShowToast(TrailOptions.L("Zagros şalı açıldı!","Şala Zagrosê vebû!"));
        enabled=false;
    }
}
