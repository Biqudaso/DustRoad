using UnityEngine;
using System.Collections.Generic;
public sealed partial class PatrolDetail
{
    readonly Dictionary<string,Material> salvaged=new Dictionary<string,Material>();
    void SurfaceKit(Transform model,Vector3 origin,int variant){
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>()){
            var mats=r.sharedMaterials;
            for(int j=0;j<mats.Length;j++){
                var key=mats[j].name.Replace("Patrol","").Replace(" (Instance)","");
                string surface=key=="Plaster"?key+variant:key;
                if(!salvaged.TryGetValue(surface,out var m)){
                    string id="weathered_brown_planks";
                    Color tint=new Color(.83f,.72f,.59f);
                    float tile=1.85f,metal=0;
                    switch(key){
                        case "Plaster":id=variant==2?"painted_plaster_wall":"peeling_painted_wall";tile=3.35f;
                            tint=variant==0?new Color(.78f,.94f,.87f):variant==1?new Color(1,.82f,.63f):Color.white;break;
                        case "Brick":id="rough_plaster_03";tile=1.2f;tint=new Color(.62f,.58f,.51f);break;
                        case "Sheet":id="corrugated_iron";tile=2.25f;metal=.36f;tint=Color.white;break;
                        case "Iron":case "Zinc":case "Patina":case "Rust":id="rust_coarse_01";tile=.92f;metal=.31f;tint=key=="Iron"?new Color(.45f,.52f,.54f):Color.white;break;
                        case "Shingle":case "Enamel":tint=new Color(.51f,.71f,.65f);break;
                        case "Floor":tile=2.58f;tint=new Color(.87f,.79f,.68f);break;
                        case "Boot":tint=new Color(.46f,.42f,.36f);break;
                        case "Tag":case "Dye":id="rough_plaster_03";tile=.9f;tint=key=="Tag"?Color.white:new Color(.51f,.55f,.44f);break;
                    }
                    m=new Material(Resources.Load<Shader>("Salvaged")){name=surface,mainTexture=Resources.Load<Texture2D>(id+"_Diffuse"),color=tint};
                    m.SetTexture("_Normal",Resources.Load<Texture2D>(id+"_nor_gl"));
                    m.SetTexture("_Rough",Resources.Load<Texture2D>(id+"_Rough"));
                    m.SetFloat("_Tile",tile);m.SetFloat("_Metal",metal);salvaged[surface]=m;
                }
                mats[j]=m;
            }
            r.sharedMaterials=mats;
            var b=new MaterialPropertyBlock();b.SetVector("_Foot",new Vector4(origin.x,origin.y,origin.z,origin.z>0?1:-1));r.SetPropertyBlock(b);
        }
    }
    public void RoomBed(Transform parent,Vector3 point){
        var t=Kit("Bunk",parent,point+Vector3.up*.03f);
        SurfaceKit(t,parent.position,0);
        var b=new GameObject("Bed frame");b.layer=8;b.transform.SetParent(parent,false);
        b.transform.localPosition=point+Vector3.up*.32f;
        b.AddComponent<BoxCollider>().size=new Vector3(.95f,.59f,1.96f);
    }
    public void RoomFurniture(Transform parent,Vector3 point,float side,int kind){
        float yaw=side>0?0:180;
        var desk=Kit("Bench",parent,point+Vector3.up*.03f,1,yaw);
        SurfaceKit(desk,parent.position,0);
        var t=new GameObject("Supply desk").transform;t.gameObject.layer=8;
        t.SetParent(parent,false);t.localPosition=point+Vector3.up*.48f;t.localRotation=Quaternion.Euler(0,yaw,0);
        t.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.57f,.91f,.76f);
        var c=t.gameObject.AddComponent<LootContainer>();
        c.kind=kind;c.slide=true;c.label=kind==3?"楼上药柜":kind==7?"楼上储物柜":kind==4?"工具柜":"前台抽屉";
        c.lid=Kit("Drawers",t,new Vector3(0,.316f,-.38f));SurfaceKit(c.lid,parent.position,0);
        c.openOffset=Vector3.back*.265f;
    }
    void RestoreHomes()
    {
        var legacy=new HashSet<string>{"Pitched roof","Window frame","Shattered pane","Planks","Gable","Ridge","Door","Chimney"};
        var homes=new List<Vector3>();
        var parts=FindObjectsByType<Transform>();
        foreach(var t in parts)if(t.name=="Abandoned house"){
            var p=Relief.Ground(t.position);homes.Add(p);t.gameObject.SetActive(false);
            foreach(var trim in parts)
                if(trim.parent==t.parent && legacy.Contains(trim.name) && Mathf.Abs(trim.position.x-p.x)<4.1f && Mathf.Abs(trim.position.z-p.z)<4)
                    trim.gameObject.SetActive(false);
        }
        foreach(var p in homes){
            var root=new GameObject("Enterable 旧民居").transform;
            root.SetPositionAndRotation(p,Quaternion.Euler(0,p.z>0?0:180,0));
            int variant=Mathf.Abs(Mathf.RoundToInt(p.x+3*p.z))%3;
            Transform Shell(string id,Vector3 pos,float yaw=0){
                var t=Kit(id,root,pos,1,yaw);
                SurfaceKit(t,p,variant);
                var group=t.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(id=="Cottage"?.009f:.027f,t.GetComponentsInChildren<Renderer>())});group.RecalculateBounds();
                return t;
            }
            void Wall(float x,float y,float z,float w,float h,float d){
                var hit=root.gameObject.AddComponent<BoxCollider>();
                hit.center=new Vector3(x,y,z);hit.size=new Vector3(w,h,d);
            }
            root.gameObject.layer=8;
            // Keep the closed backing visible after the high-detail walls cull.
            // The envelope is visual only; it has no colliders and matches the apertures.
            var backing=Kit("Envelope",root,Vector3.zero);
            SurfaceKit(backing,p,variant);
            Shell("Cottage",Vector3.zero);
            Shell("Lining",Vector3.zero);
            var paint=new MaterialPropertyBlock();
            Wall(0,3.28f,0,8,.19f,7);
            Wall(0,1.62f,3.39f,7.85f,3.24f,.22f);
            Wall(0,2.85f,-3.39f,1.5f,.8f,.22f);
            foreach(int s in new[]{-1,1}){
                Wall(3.9f*s,1.62f,0,.21f,3.24f,6.95f);
                Wall(2.38f*s,.46f,-3.39f,3.24f,.92f,.22f);
                Wall(2.38f*s,2.85f,-3.39f,3.24f,.79f,.22f);
                foreach(float u in new[]{1.14f,3.62f})Wall(u*s,1.69f,-3.39f,.78f,1.54f,.22f);
                Wall(2.38f*s,1.69f,-3.39f,.08f,1.54f,.22f);
            }
            int side=variant==1?-1:1;
            Shell("Bunk",new Vector3(-side*3,.03f,.77f));
            Wall(-side*3,.32f,.77f,.95f,.59f,1.96f);
            if(variant==0){
                Shell("Bunk",new Vector3(-side*3,.03f,-1.65f));
                Wall(-side*3,.32f,-1.65f,.95f,.59f,1.96f);
            }
            void Desk(float x,float z,int kind,string label){
                Shell("Bench",new Vector3(x,.03f,z));
                var t=new GameObject(label).transform;t.SetParent(root,false);
                t.localPosition=new Vector3(x,.47f,z);
                t.gameObject.layer=8;
                t.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.57f,.94f,.76f);
                var c=t.gameObject.AddComponent<LootContainer>();
                c.label=label;c.kind=kind;c.slide=true;
                c.lid=Shell("Drawers",new Vector3(x,.796f,z-.38f));
                c.openOffset=new Vector3(0,0,-.265f);
            }
            Desk(2.25f*side,2.7f,variant==0?3:variant==1?4:6,variant==0?"诊疗台":variant==1?"维修台":"储备柜");
            Desk(-.92f*side,2.7f,0,"旧书桌");
            Kit("Vine",root,new Vector3(3.42f*side,3.24f,-3.7f),1.18f);
            Kit("Vine",root,new Vector3(-3.21f*side,3.24f,-3.7f),.62f);
            if(variant==0){
                foreach(var v in new[]{new Vector3(.15f,.51f,.042f),new Vector3(.51f,.15f,.042f)}){
                    var cross=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(cross.GetComponent<Collider>());cross.transform.SetParent(root,false);
                    cross.transform.localPosition=new Vector3(0,3.83f,-3.76f);cross.transform.localScale=v;
                    paint.SetColor("_Color",new Color(.64f,.114f,.062f));cross.GetComponent<Renderer>().SetPropertyBlock(paint);
                }
            }
        }
        Physics.SyncTransforms();
        Debug.Log("Reopened homes "+homes.Count+" materials "+string.Join(",",salvaged.Keys));
    }
}
