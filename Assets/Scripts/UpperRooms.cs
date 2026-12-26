using System.Collections.Generic;
using UnityEngine;

// The two wings share a floor plan. Local +Z always points away from the road.
public static class UpperRooms
{
    public const float Rise=3.32f;
    public static readonly Vector3[] Centers={new Vector3(73,0,22),new Vector3(114,0,-19)};
    static bool Local(Vector3 p,out float x,out float z){
        var c=p.z>0?Centers[0]:Centers[1];
        x=p.x-c.x;z=(p.z-c.z)*Mathf.Sign(c.z);
        return x>=-5.6f&&x<=6.02f&&z>=-5.14f&&z<=5.12f;
    }
    public static bool InWing(Vector3 p)=>Local(p,out _,out _);
    public static Vector3 Step(Vector3 from,Vector3 bounded){
        if(!InWing(bounded) && !ValleySchool.GarageFloor(bounded,out _))return bounded;
        bounded.y=from.y;
        var dest=Floor(bounded);
        return Mathf.Abs(from.y-dest.y)>.42f?from:dest;
    }
    public static Vector3 Floor(Vector3 p){
        if(ValleySchool.GarageFloor(p,out var deck))return deck;
        var g=Relief.Ground(p);
        if(!Local(p,out float x,out float z))return g;
        if(x>2.85f && z>=-2.8f && z<=2.50f)
            g.y=Rise*Mathf.Clamp01((z+2.8f)/5.3f);
        else if(p.y>2.02f)g.y=Rise;
        return g;
    }
    public static void Build(PatrolDetail art){
        var parts=Object.FindObjectsByType<Transform>();
        var cache=new Dictionary<string,Material>();
        Material Finish(string hex,bool wood=false){
            string key=hex+(wood?"w":"s");
            if(cache.TryGetValue(key,out var m))return m;
            ColorUtility.TryParseHtmlString("#"+hex,out Color pigment);
            m=new Material(Resources.Load<Shader>("Masonry")){color=pigment,enableInstancing=true};
            m.mainTexture=Resources.Load<Texture2D>(wood?"weathered_brown_planks_Diffuse":"rough_plaster_03_Diffuse");
            m.SetFloat("_Scale",wood?1.42f:3.46f);
            return cache[key]=m;
        }
        var type=Shader.Find("Road/ShopSign");
        var signMat=new Material(type);
        int repaired=0;
        // Independent solid backing remains in place when cabinet fronts swing or slide.
        void Liner(Transform parent,Vector3 size,Vector3 position,Material mat){
            var liner=GameObject.CreatePrimitive(PrimitiveType.Cube);
            liner.name="Opaque backing";liner.transform.SetParent(parent,false);
            liner.transform.localPosition=position;liner.transform.localScale=size;
            var hit=liner.GetComponent<Collider>();hit.enabled=false;Object.Destroy(hit);
            liner.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        foreach(var t in parts){
            if(t.TryGetComponent<LootContainer>(out var loot)&&t.TryGetComponent<BoxCollider>(out var bounds)){
                if(t.name=="旧书桌"||t.name=="储备柜"||t.name=="诊疗台"||t.name=="维修台"){
                    Liner(t,new Vector3(1.45f,.74f,.06f),new Vector3(0,0,.315f),Finish("554536",true));
                    foreach(int k in new[]{-1,1})
                        Liner(t,new Vector3(.048f,.70f,.59f),new Vector3(.707f*k,0,0),Finish("705b44",true));
                }else if(loot.kind==0||loot.kind==1||loot.kind==2||loot.kind==3||loot.kind==6||loot.kind==7){
                    var size=bounds.size;
                    Liner(t,new Vector3(size.x*.98f,size.y*.97f,.035f),bounds.center+Vector3.back*(size.z*.5f-.022f),Finish("51483a",true));
                }
            }
            bool barrier=t.name=="Palisade"||t.name=="Blast wall"||t.name=="Reinforcement"||t.name=="Parapet";
            bool cabinet=t.name=="Carcass"||t.name=="Cabinet"||t.name=="Locker body"||t.name=="Drawer body"||t.name=="Door"&&t.GetComponentInParent<LootContainer>();
            if((barrier||cabinet)&&t.TryGetComponent<MeshRenderer>(out var renderer)){
                var old=renderer.sharedMaterial;
                string paint=old&&old.HasProperty("_Color")?ColorUtility.ToHtmlStringRGB(old.color):"746953";
                renderer.sharedMaterial=Finish(paint,cabinet);
                renderer.enabled=true;repaired++;
                if(t.name=="Palisade"||t.name=="Blast wall")
                    Liner(t,new Vector3(.994f,.998f,.994f),Vector3.zero,renderer.sharedMaterial);
            }
        }
        foreach(var c in Centers){
            float s=Mathf.Sign(c.z);
            var root=new GameObject(s>0?"HOTEL • East wing":"PLAZA • East wing").transform;
            root.position=c;
            foreach(var t in parts){
                var v=t.position-c;
                float depth=v.z*s;
                if(v.x< -6.04f||v.x>6.5f||depth>5.6f||depth< -9.5f)continue;
                if(t.name=="Shell"){
                    // Retain all storeys above the new two-storey interior.
                    float h=t.localScale.y-6.60f;
                    t.gameObject.SetActive(false);
                    if(h>.01f)Part("Upper masonry",v.x,6.60f+h*.5f,depth,3.98f,h,8,s>0?"956347":"988c6e");
                    continue;
                }
                if(v.y>6.52f)continue;
                switch(t.name){
                    case "Slab":case "Lintel":case "Column":case "Interior":case "Broken panel":
                    case "Spandrel":case "Sill":case "Mullion":case "Window":case "Balcony":
                    case "Iron rail":case "Beam":case "Creeper":case "Rubble":
                        if(depth>=-6.6f||Mathf.Abs(v.x)<2)t.gameObject.SetActive(false);
                        break;
                }
            }
            Transform Part(string name,float x,float y,float z,float w,float h,float d,string color,bool solid=true,bool wood=false){
                var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;
                o.transform.SetParent(root,false);o.transform.localPosition=new Vector3(x,y,z*s);
                o.transform.localScale=new Vector3(w,h,d);
                o.GetComponent<MeshRenderer>().sharedMaterial=Finish(color,wood);
                if(solid)o.layer=8;
                else{var collider=o.GetComponent<Collider>();collider.enabled=false;Object.Destroy(collider);}
                return o.transform;
            }
            string stone=s>0?"ad805d":"9eaa97",dark="403b35",trim="475a56";
            Part("Back wall",.2f,3.27f,4.97f,11.6f,6.54f,.24f,stone);
            foreach(float x in new[]{-5.47f,5.86f})Part("Wing wall",x,3.27f,0,.24f,6.54f,10,stone);
            Part("Ceiling",.2f,6.47f,0,11.6f,.22f,10.5f,"777465");
            Part("Lobby tiles",.2f,.008f,0,11.4f,.016f,9.98f,"806f59",false);
            Part("Gallery floor",-1.36f,3.18f,0,8.44f,.20f,10,trim);
            Part("Landing",4.43f,3.18f,3.75f,3.14f,.20f,2.5f,trim);
            Part("Front gallery",4.43f,3.18f,-4.05f,3.14f,.2f,1.9f,trim);
            Part("Stair divider",2.86f,1.64f,-.29f,.18f,3.28f,5.64f,stone);
            Part("Landing rail",2.86f,3.85f,-.29f,.12f,1.14f,5.64f,trim);
            Part("Stair head guard",4.38f,3.85f,-3.1f,3.05f,1.14f,.14f,trim);
            for(int j=0;j<19;j++){
                float z=-2.8f+(j+.5f)*5.3f/19,h=(j+1)*Rise/19;
                Part("Tread",4.35f,h*.5f,z,2.82f,h,5.3f/19+.002f,"796951",true,true);
                Part("Nosing",4.35f,h-.02f,z-.136f,2.82f,.042f,.034f,"c19c52",false);
            }
            Part("Handrail",5.62f,2.53f,-.15f,.089f,.09f,6.25f,dark,false).localRotation=Quaternion.Euler(-s*32.06f,0,0);
            for(int level=0;level<2;level++){
                float y=level*Rise;
                Part("Lintel",.2f,y+2.79f,-4.98f,11.58f,.79f,.27f,stone);
                foreach(float x in new[]{-5.23f,-2.9f,-1.42f,1.42f,3.2f,5.6f})
                    Part("Facade pier",x,y+1.22f,-4.98f,.42f,2.44f,.27f,stone);
                foreach(float x in new[]{-3.37f,3.67f})
                    Part("Window sill",x,y+.51f,-4.98f,x<0?4.24f:4.59f,1.02f,.29f,stone);
                if(level==1)Part("Balustrade",0,y+.57f,-4.98f,2.92f,1.14f,.26f,trim);
                Part("Cornice",.18f,y+3.2f,-5.12f,11.72f,.19f,.48f,dark,false);
                Part("Room partition",-2.55f,y+1.54f,2.86f,.17f,3.08f,3.8f,stone);
                Part("Dado",-2.55f,y+.55f,2.86f,.20f,1.1f,3.8f,trim,false,true);
                Part("Room partition",-2.55f,y+1.54f,-3.55f,.17f,3.08f,2.68f,stone);
                Part("Back skirting",.1f,y+.24f,4.82f,11.22f,.48f,.09f,dark,false,true);
                Part("Light fitting",0,y+2.94f,0,2.6f,.13f,.34f,trim,false);
                for(int j=0;j<3;j++)Part("Panel",-5.29f,y+1.6f,j*2-2,.055f,1.57f,1.46f,trim,false,true);
                art.RoomFurniture(root,new Vector3(-4.3f,y,3.52f*s),s,level==0?4:3);
                art.RoomFurniture(root,new Vector3(.38f,y,4.23f*s),s,level==0?0:7);
                art.RoomBed(root,new Vector3(-4.31f,y,-3.12f*s));
            }
            for(int j=0;j<2;j++){
                float y=j*Rise;
                for(int k=0;k<2;k++){
                    float x=k==0?-3.52f:3.54f;
                    Part("Window trim",x,y+1.04f,-5.13f,4.32f,.1f,.42f,trim,false);
                    Part("Steel section",x,y+1.81f,-4.99f,4.29f,.055f,.08f,dark,false);
                    for(int i=0;i<5;i++)Part("Glazing bar",x-1.78f+i*.89f,y+1.7f,-4.99f,.045f,1.38f,.089f,dark,false);
                }
                foreach(float x in new[]{-1.32f,1.32f})Part("Portal trim",x,y+1.21f,-5.155f,.18f,2.43f,.18f,trim,false);
                Part("Pipe",1.94f,y+2.89f,0,.085f,.089f,9.85f,dark,false);
                Part("Conduit",2.19f,y+2.92f,0,.069f,.07f,9.85f,trim,false);
                for(int i=0;i<6;i++)
                    Part("Joist",.13f,y+3.005f,-4.4f+i*1.65f,11.3f,.135f,.16f,dark,false,true);
                Part("Wainscot",-5.32f,y+.534f,0,.08f,1.05f,9.68f,trim,false,true);
                Part("Wall stripe",.12f,y+1.48f,4.83f,11.28f,.19f,.075f,trim,false);
                for(int i=0;i<3;i++){
                    Part("Noticeboard",-1.29f+i*1.58f,y+1.8f,4.79f,1.36f,.95f,.06f,dark,false,true);
                    for(int k=0;k<4;k++)Part("Notice",-1.73f+i*1.58f+k*.27f,y+1.91f-.12f*(k%2),4.75f,.235f,.36f,.015f,k==1?"ae7341":"dacead",false);
                }
            }
            Part("Stair skirting",2.74f,.55f,-.25f,.12f,1.08f,5.64f,trim,false,true);
            Part("Stair marker",2.86f,1.78f,-3.14f,.87f,.84f,.079f,trim,false);
            Part("Arrow stem",2.86f,1.75f,-3.19f,.08f,.49f,.04f,"e7d59a",false);
            foreach(int k in new[]{-1,1})Part("Arrow head",2.86f+.088f*k,1.91f,-3.19f,.076f,.29f,.04f,"e7d59a",false).localRotation=Quaternion.Euler(0,0,42*k);
            Part("Entry sign",0,2.83f,-5.18f,3.64f,.69f,.13f,trim,false);
            var label=new GameObject("Wing name").AddComponent<TextMesh>();
            label.transform.SetParent(root,false);
            label.transform.localPosition=new Vector3(0,2.83f,-5.26f*s);
            label.transform.localRotation=Quaternion.Euler(0,s>0?0:180,0);
            label.GetComponent<MeshRenderer>().sharedMaterial=signMat;
            label.anchor=TextAnchor.MiddleCenter;label.characterSize=.074f;label.fontSize=64;
            label.text=s>0?"HOTEL  /  02":"PLAZA  /  02";
        }
        ValleySchool.Build(art);
        Physics.SyncTransforms();
        Debug.Log("Two wings built. Opaque finishes "+repaired);
    }
}


