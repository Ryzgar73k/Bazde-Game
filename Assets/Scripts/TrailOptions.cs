using UnityEngine;
using UnityEngine.UI;

public static class TrailOptions
{
    public static string L(string tr,string ku) => Loc.IsKurdish ? ku : tr;
    public static int Revision {get;private set;}
    public static float Size => PlayerPrefs.GetFloat("trail.size",1);
    public static float Height => PlayerPrefs.GetFloat("trail.height",0);
    public static float Inset => PlayerPrefs.GetFloat("trail.inset",0);
    public static float Alpha => PlayerPrefs.GetFloat("trail.alpha",.86f);
    public static bool Eco => PlayerPrefs.GetInt("trail.eco",0)==1;
    public static bool Ghost => PlayerPrefs.GetInt("trail.ghost",1)==1;
    public static bool Motion => PlayerPrefs.GetInt("trail.motion",1)==1;
    static readonly Sprite[] icons = new Sprite[2];
    public static Sprite Arrow(bool high)
    {
        int i=high?1:0;
        if(icons[i]) return icons[i];
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++){
            float u=(x-127.5f)/126, v=(y-127.5f)/126;
            float d=Mathf.Sqrt(u*u+v*v);
            float line=v+Mathf.Abs(u)*.83f;
            bool arrow=Mathf.Abs(u)<.46f && (Mathf.Abs(line-(high?.42f:.2f))<.108f || high && Mathf.Abs(line+.025f)<.108f);
            Color c=Color.Lerp(new Color(.035f,.09f,.16f,.84f),new Color(.16f,.32f,.42f,.86f),v*.5f+.5f);
            if(arrow || d>.906f && d<.957f) c=high?new Color(1,.82f,.38f):new Color(.78f,.97f,1);
            if(d>1)c=Color.clear;
            pixels[y*n+x]=c;
        }
        tex.SetPixels32(pixels);tex.Apply(true,false);
        return icons[i]=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    public static void Tap()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!GameFeelSettings.HapticsEnabled) return;
        try {
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            using var window=activity.Call<AndroidJavaObject>("getWindow");
            using var view=window.Call<AndroidJavaObject>("getDecorView");
            view.Call<bool>("performHapticFeedback",3);
        } catch(AndroidJavaException) { }
#endif
    }

    public static void Open(RectTransform parent)
    {
        var center=Vector2.one*.5f;
        var card=RuntimeUIFactory.CreateRect("FineTune",parent,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        RuntimeUIFactory.CreateImage(card,new Color(.045f,.085f,.14f),true,true);
        void Row(string id,string label,float min,float max,float value,int y){
            RuntimeUIFactory.CreateLabel(id,card,label,32,Color.white,TextAnchor.MiddleLeft,center,new Vector2(440,65),new Vector2(-450,y));
            var number=RuntimeUIFactory.CreateLabel("Value",card,"",30,RuntimeUIFactory.Gold,TextAnchor.MiddleCenter,center,new Vector2(160,70),new Vector2(600,y));
            string Format(float v)=>max<=2? v.ToString("P0"):v.ToString("0");
            number.text=Format(value);
            RuntimeUIFactory.CreateSlider(id+"Slider",card,center,new Vector2(640,64),new Vector2(150,y),min,max,value,v=>{
                PlayerPrefs.SetFloat("trail."+id,v);number.text=Format(v);Revision++;
            });
        }
        Row("size",L("Tuş boyutu","Mezinahî"),.84f,1.2f,Size,315);
        Row("alpha",L("Görünürlük","Dîtin"),.4f,1,Alpha,210);
        Row("height",L("Yukarı kaydır","Ber bi jor"),-30,100,Height,105);
        Row("inset",L("İçe kaydır","Ber bi hundir"),-24,100,Inset,0);
        void Toggle(string id,string label,bool current,int x){
            string Title()=>label+"  "+(current?L("Açık","Vekirî"):L("Kapalı","Girtî"));
            Button b=null;
            b=RuntimeUIFactory.CreateButton(id,card,Title(),center,new Vector2(448,84),new Vector2(x,-150),UIButtonStyle.Secondary,()=>{
                current=!current;
                PlayerPrefs.SetInt("trail."+id,current?1:0);
                b.GetComponentInChildren<Text>().text=Title();
                if(id=="eco") Application.targetFrameRate=current?30:60;
            },26);
        }
        Toggle("eco",L("Pil tasarrufu","Parastina pîlê"),Eco,-490);
        Toggle("ghost",L("Hayalet","Sî"),Ghost,0);
        Toggle("motion",L("Kamera efekti","Efekta kamerayê"),Motion,490);
        RuntimeUIFactory.CreateButton("Done",card,Loc.T("Kapat"),center,new Vector2(460,90),new Vector2(0,-303),UIButtonStyle.Primary,()=>{
            PlayerPrefs.Save(); Object.Destroy(card.gameObject);
        },32);
    }
}
