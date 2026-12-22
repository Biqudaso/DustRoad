using UnityEngine;
public sealed class RearMirror:MonoBehaviour
{
    RoadGame game;
    DriveSim drive;
    Camera rear;
    RenderTexture image;
    void Start(){game=GetComponent<RoadGame>();drive=GetComponent<DriveSim>();}
    void LateUpdate()
    {
        bool reversing=game.driving&&!game.paused&&game.hp>0&&Time.timeScale>0&&drive.Speed<-.25f;
        if(reversing&&!rear){
            rear=new GameObject("Tail camera").AddComponent<Camera>();
            var motion=game.car.GetComponent<VehicleMotion>();
            rear.transform.SetParent(motion&&motion.BodyFrame?motion.BodyFrame:game.car,false);
            rear.transform.localPosition=new Vector3(0,2.7f,-4.12f);
            rear.transform.localRotation=Quaternion.Euler(16,180,0);
            rear.fieldOfView=53;rear.nearClipPlane=.1f;rear.farClipPlane=115;
            rear.cullingMask=game.view.cullingMask&~((1<<15)|(1<<16));
            rear.allowHDR=false;rear.allowMSAA=false;
            image=new RenderTexture(480,200,24);
            rear.targetTexture=image;
        }
        if(rear)rear.enabled=reversing;
    }
    public void Draw(float width){
        if(!rear||!rear.enabled)return;
        float w=276;
        var r=new Rect((width-w)*.5f,108,w,w/2.4f);
        GUI.Box(new Rect(r.x-4,104,w+8,r.height+8),"");
        GUI.DrawTextureWithTexCoords(r,image,new Rect(1,0,-1,1));
    }
    void OnDestroy(){
        if(rear){rear.targetTexture=null;Destroy(rear.gameObject);}
        if(image){image.Release();Destroy(image);}
    }
}
