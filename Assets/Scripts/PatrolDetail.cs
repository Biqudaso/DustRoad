using System.Collections.Generic;
using UnityEngine;

public sealed partial class PatrolDetail:MonoBehaviour
{
    readonly Dictionary<Material,Material> finishes=new Dictionary<Material,Material>();
    readonly Dictionary<string,GameObject> kits=new Dictionary<string,GameObject>();
    Texture noise;
    Shader shader;
    RoadGame g;
    void Wear(GameObject part)
    {
        foreach(var r in part.GetComponentsInChildren<Renderer>(true)){
            if(!(r is MeshRenderer || r is SkinnedMeshRenderer))continue;
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                var old=mats[i];
                if(!old || old.shader.name!="Standard" || old.mainTexture)continue;
                if(!finishes.TryGetValue(old,out var worn)){
                    worn=new Material(shader){mainTexture=noise,color=old.color};
                    worn.SetFloat("_Glossiness",Mathf.Clamp(old.GetFloat("_Glossiness"),.16f,.52f));
                    worn.SetFloat("_Metallic",old.GetFloat("_Metallic"));
                    finishes.Add(old,worn);
                }
                mats[i]=worn;
            }
            r.sharedMaterials=mats;
        }
    }
    Transform Kit(string id,Transform parent,Vector3 pos,float scale=1,float yaw=0)
    {
        if(!kits.TryGetValue(id,out var prefab))kits[id]=prefab=Resources.Load<GameObject>("Patrol"+id);
        var t=Instantiate(prefab,parent,false).transform;
        t.localPosition=pos;t.localRotation=Quaternion.Euler(0,yaw+180,0)*t.localRotation;t.localScale*=scale;
        if(id!="Envelope"&&id!="Cottage"&&id!="Lining"&&id!="Bench"&&id!="Drawers"&&id!="Bunk")Wear(t.gameObject);
        return t;
    }
    public void Dress(GameObject item,string name)
    {
        int ix=System.Array.IndexOf(RoadTrade.Models,name);
        if(name=="Person" || name=="Zombie" || ix>=0)Wear(item);
        if(ix>=0){
            var box=item.GetComponent<BoxCollider>();
            if(!box)return;
            float side=box.size.z>box.size.x?90:0;
            Vector3 n=Quaternion.Euler(0,side,0)*Vector3.forward;
            var center=box.center+n*(Mathf.Min(box.size.z,box.size.x)*.5f-.002f);
            center.y-=box.size.y*.08f;
            var tag=Kit("Serial",item.transform,center,Mathf.Min(1,box.size.y*6),side);
            tag.gameObject.layer=item.layer;
        }
    }
    public void Setup(RoadGame game)
    {
        g=game;noise=Resources.Load<Texture2D>("Mottled");shader=Resources.Load<Shader>("Workwear");
        Wear(g.person.gameObject);
        RestoreHomes();
        UpperRooms.Build(this);
        foreach(var t in g.person.GetComponentsInChildren<Transform>(true))if(t.name=="Spine"){
            var vest=Kit("Harness",g.person,Vector3.up*1.02f);
            var pouch=Instantiate(Resources.Load<GameObject>("DressingPouch"),g.person,false);
            pouch.transform.localPosition=new Vector3(.17f,1.02f,-.10f);pouch.transform.SetParent(t,true);
            vest.SetParent(t,true);break;
        }
        foreach(var t in g.person.GetComponentsInChildren<Transform>(true))if(t.name=="Head"){
            var mask=Kit("Filter",g.person,Vector3.up*1.51f);
            mask.SetParent(t,true);break;
        }
        foreach(var label in FindObjectsByType<TextMesh>()){
            if(label.name!="Shop sign")continue;
            var root=label.transform.parent;
            Kit("Arcade",root,new Vector3(0,2.99f,-3.7f));
            for(int j=-1;j<=1;j+=2)Kit("Vine",root,new Vector3(j*3.84f,4.34f,-3.92f),j<0?.97f:.62f);
        }
        var rng=new System.Random(137);
        foreach(var t in FindObjectsByType<Transform>()){
            if(t.name=="Creeper"){
                var leaf=t.GetComponent<MeshRenderer>();
                if(leaf)leaf.enabled=false;
                continue;
            }
            if(t.name!="Balcony" && t.name!="Sill")continue;
            bool rail=t.name=="Balcony";
            if(!rail && rng.Next(4)!=0)continue;
            var p=t.position;
            float side=p.z>0?-1:1;
            p.z+=side*(rail?.72f:.37f);
            if(rail)Kit("Rail",transform,p+Vector3.up*.09f,1,side<0?180:0);
            p.x+=rail?.7f*side:(float)rng.NextDouble()*2-1;
            p.y+=rail?1.07f:.17f;p.z+=side*.22f;
            Kit("Vine",transform,p,.61f+(float)rng.NextDouble()*.63f,side>0?180:0);
        }
    }
    void Start(){
        var root=g.car.GetComponent<VehicleMotion>().BodyFrame;
        var front=Kit("Rescue",root,new Vector3(0,.87f,3.99f));
        foreach(var r in front.GetComponentsInChildren<Renderer>())r.gameObject.layer=16;
        Wear(g.gun.gameObject);Wear(g.knife.gameObject);
        Wear(g.gunKit);Wear(g.flameKit);
        Debug.Log("Field gear "+front.GetComponentInChildren<Renderer>().bounds.size+" variants "+kits.Count);
    }
    void OnDestroy(){foreach(var m in finishes.Values)Destroy(m);}
}
