using UnityEngine;

public sealed class TrailContact:MonoBehaviour
{
    static Sprite disc;
    SpriteRenderer shade;
    PlayerController player;
    readonly RaycastHit[] hits=new RaycastHit[8];
    void Start(){
        player=GetComponent<PlayerController>();
        if(!disc){
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float d=new Vector2(x-31.5f,y-31.5f).magnitude/31;
                texture.SetPixel(x,y,new Color(.04f,.055f,.11f,1-Mathf.SmoothStep(0,1,d)));
            }
            texture.Apply();
            disc=Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
        }
        shade=new GameObject("Ground contact").AddComponent<SpriteRenderer>();
        shade.sprite=disc;
    }
    void LateUpdate(){
        if(!shade || !player)return;
        Vector3 foot=player.GetWorldFootPosition();
        int n=Physics.RaycastNonAlloc(foot+Vector3.up*.29f,Vector3.down,hits,2.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float distance=3;
        for(int i=0;i<n;i++){
            var hit=hits[i];
            if(hit.distance>=distance || hit.normal.y<.66f || hit.transform.IsChildOf(transform))continue;
            distance=hit.distance;
            shade.transform.SetPositionAndRotation(hit.point+hit.normal*.012f,Quaternion.FromToRotation(Vector3.back,hit.normal));
        }
        shade.enabled=distance<2.4f && player.canControl;
        if(shade.enabled){
            shade.transform.localScale=new Vector3(1.05f,.74f,1)*(1+.13f*distance);
            shade.color=new Color(1,1,1,.49f*(1-distance/2.4f));
        }
    }
    void OnDestroy(){if(shade)Destroy(shade.gameObject);}
}
