using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

public static partial class RoadScene
{
    static Material Surface(string name,string shader)
    {
        string path="Assets/Paint/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat)
        {
            mat=new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(mat,path);
        }
        return mat;
    }

    static Light LightAt(string name,Transform parent,Vector3 location,Color color,float range,float intensity)
    {
        var lamp=new GameObject(name).AddComponent<Light>();
        lamp.type=LightType.Point;
        lamp.transform.SetParent(parent,false);
        lamp.transform.localPosition=location;
        lamp.color=color;
        lamp.range=range;
        lamp.intensity=intensity;
        return lamp;
    }

    static void HandGear()
    {
        game.gun=new GameObject("Sidearm").transform;
        game.gun.SetParent(game.person,false);
        Box("Slide",new Vector3(0,.05f,.07f),new Vector3(.05f,.054f,.23f),"343b40",game.gun);
        Box("Grip",new Vector3(0,-.02f,0),new Vector3(.049f,.14f,.067f),"382f29",game.gun).localRotation=Quaternion.Euler(-12,0,0);
        Box("Sight",new Vector3(0,.08f,.154f),new Vector3(.01f,.015f,.016f),"fa4436",game.gun);
        game.knife=new GameObject("Knife").transform;
        game.knife.SetParent(game.person,false);
        Box("Blade",new Vector3(0,.01f,.172f),new Vector3(.01f,.044f,.236f),"b9c2c1",game.knife);
        Box("Guard",new Vector3(0,0,.062f),new Vector3(.035f,.1f,.013f),"343b40",game.knife);
        Box("Handle",Vector3.zero,new Vector3(.028f,.036f,.14f),"5c4736",game.knife);
        game.gun.gameObject.SetActive(false);
        game.knife.gameObject.SetActive(false);
    }

    static void Ground(string name,float height,Vector3 size,string color,bool road=false,float center=0)
    {
        var mat=Surface(name,"Road/Weathered");
        mat.color=ColorOf(color);
        mat.SetFloat("_Road",road ? 1 : 0);
        EditorUtility.SetDirty(mat);
        var slab=Box(name,new Vector3(center,height-.15f,0),size,color);
        slab.GetComponent<Renderer>().sharedMaterial=mat;
        slab.gameObject.layer=14;
        slab.gameObject.AddComponent<BoxCollider>();
    }

    static Transform Barrier(string name,Vector3 pos,Vector3 size,string color)
    {
        var part=Box(name,pos,size,color);
        part.gameObject.layer=8;
        part.gameObject.AddComponent<BoxCollider>();
        return part;
    }

    static void Station(string name,float x,float z,float size,string tint)
    {
        var shop=Place("Garage",x,z);
        Block(shop,new Vector3(10,4.35f,7.25f));
        shop.localScale=Vector3.one*size;
        var sign=new GameObject("Shop sign").AddComponent<TextMesh>();
        sign.transform.SetParent(shop,false);
        sign.transform.localPosition=new Vector3(0,3.56f,-3.677f);
        sign.text=name;
        sign.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sign.GetComponent<MeshRenderer>().sharedMaterial=Surface("Sign","Road/ShopSign");
        sign.anchor=TextAnchor.MiddleCenter;
        sign.fontStyle=FontStyle.Bold;
        sign.fontSize=92;
        sign.characterSize=.085f;
        sign.color=ColorOf(tint);
        for(int i=-1;i<=1;i+=2)
        {
            Box("Light bar",new Vector3(3.85f*i,3.54f,-3.686f),new Vector3(1,.09f,.058f),tint,shop);
            LightAt("Porch",shop,new Vector3(i*2.7f,2.72f,-4),ColorOf(tint),4.8f,1.22f);
        }
    }

    static void Contact(Transform root,float width,float length)
    {
        var shade=GameObject.CreatePrimitive(PrimitiveType.Quad);
        shade.name="Contact shadow";
        Object.DestroyImmediate(shade.GetComponent<Collider>());
        shade.transform.SetParent(root,false);
        shade.transform.localPosition=Vector3.up*.014f;
        shade.transform.localRotation=Quaternion.Euler(90,0,0);
        shade.transform.localScale=new Vector3(width,length,1);
        var renderer=shade.GetComponent<Renderer>();
        renderer.sharedMaterial=Surface("Contact","Road/Contact");
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Rail(float x,float z,float length)
    {
        Barrier("Guardrail",new Vector3(x,.52f,z),new Vector3(length,.36f,.13f),"656e6c");
        Box("Oxidized lip",new Vector3(x,.52f,z),new Vector3(length,.081f,.22f),"414b49");
        for(float p=-length*.5f+.23f;p<length*.5f;p+=2.7f)
        {
            Box("Rail post",new Vector3(x+p,.42f,z),new Vector3(.13f,.84f,.16f),"535450");
            Box("Road marker",new Vector3(x+p,.74f,z),new Vector3(.16f,.13f,.18f),"fbad44");
        }
    }

    static void Wire(Vector3 from, Vector3 to, float sag)
    {
        Vector3 a=from;
        for (int i=1;i<=8;i++)
        {
            float t=i/8f;
            Vector3 b=Vector3.Lerp(from,to,t)-Vector3.up*(sag*t*(1-t)*4);
            Box("Cable",(a+b)*.5f,new Vector3(.037f,.037f,(b-a).magnitude),"262c30").rotation=Quaternion.LookRotation(b-a);
            a=b;
        }
    }

    static void PowerLines()
    {
        for(int x=-72;x<=90;x+=18)
        {
            Barrier("Utility pole",new Vector3(x,3.55f,-8.8f),new Vector3(.23f,7.1f,.23f),"4f4537");
            Box("Arm",new Vector3(x,6.63f,-8.8f),new Vector3(.18f,.17f,2.7f),"3f3834");
            foreach(int side in new[]{-1,1})
            {
                var point=new Vector3(x,6.93f,-8.8f+1.1f*side);
                Box("Insulator",point-Vector3.up*.1f,new Vector3(.15f,.31f,.15f),"536067");
                Wire(point,point+Vector3.right*18,.52f);
            }
            if(x%36!=0) continue;
            Box("Lamp arm",new Vector3(x,5.16f,-7.7f),new Vector3(.14f,.13f,2.4f),"353a3b");
            Box("Hood",new Vector3(x,5.1f,-6.6f),new Vector3(.79f,.22f,.45f),"343b40");
            Box("Sodium lamp",new Vector3(x,4.98f,-6.6f),new Vector3(.65f,.06f,.37f),"fbad44");
            LightAt("Streetlamp",scenery,new Vector3(x,4.82f,-6.6f),ColorOf("ffb552"),9,2.5f);
        }
        for(int x=0;x<=100;x+=50)
        {
            Place("Pylon",x,-27);
            foreach(int s in new[]{-1,1})
            {
                var point=new Vector3(x,15.9f,-27+s*6);
                Wire(point,point+Vector3.right*50,2.42f);
            }
        }
    }

    static void Wreck(float x,float z,float angle)
    {
        var wreck=Place("Wreck",x,z);
        wreck.Rotate(0,angle,0);
        Block(wreck,new Vector3(1.92f,1.22f,4.25f));
    }

    static void Verge()
    {
        foreach(int side in new[]{-1,1})
        {
            for(int i=0;i<75;i++)
            {
                float x=Random.Range(-25f,105f);
                float z=side*Random.Range(19f,44f);
                var tree=Place(i%4==0?"Snag":"Tree",x,z);
                Block(tree,new Vector3(.44f,4,.44f));
                tree.localScale=Vector3.one*Random.Range(.87f,2.23f);
                tree.Rotate(0,Random.Range(0,360),0);
            }
            for(int i=0;i<140;i++)
            {
                float x=Random.Range(-29f,94f);
                if(side==1 && x<-42) continue;
                float z=side*Random.Range(5.35f,18f);
                if(side>0 && x>24 && x<38 && z<14) continue;
                var grass=Place("Tuft",x,z);
                grass.Rotate(0,Random.Range(0,360),0);
                grass.localScale=Vector3.one*Random.Range(.68f,1.85f);
            }
            for(int i=0;i<42;i++)
            {
                float x=Random.Range(-29f,93f);
                if(x<-37 || side>0 && (x<-40 || x>21 && x<42 || x>67)) continue;
                float z=side*Random.Range(8,17);
                var rock=Barrier("Shale",new Vector3(x,0,z),new Vector3(Random.Range(.43f,1.32f),.65f,.81f),"54544b");
                rock.rotation=Random.rotation;
            }
            for(int i=0;i<14;i++)
            {
                float x=-85+i*13+Random.Range(-4,4);
                if(x<-37 || side>0 && (x<-40 || x>21 && x<42)) continue;
                var tree=Place(i%3==0?"Tree":"Snag",x,side*Random.Range(10,17));
                tree.localScale=Vector3.one*Random.Range(.87f,1.45f);
                Block(tree,new Vector3(.46f,4,.46f));
            }
        }
    }

    static void Landscape()
    {
        int first=scenery.childCount;
        Ground("West",-.022f,new Vector3(1180,.3f,2100),"615843",false,-160);
        Ground("Marsh",-.022f,new Vector3(180,.3f,2100),"494c39",false,590);
        Ground("Ochre",-.022f,new Vector3(222,.3f,2100),"bf8948",false,791);
        Ground("East",-.022f,new Vector3(1110,.3f,2100),"585346",false,1457);
        foreach(int sign in new[]{-1,1})
        {
            Ground("Bank",-.022f,new Vector3(70,.3f,930),"535346",false,465);
            scenery.GetChild(scenery.childCount-1).position+=Vector3.forward*(sign*616);
        }
        Ground("Shoulder",-.008f,new Vector3(88,.3f,10),"5b554b",false,465);
        Highways();
        for(int i=-72;i<-46;i+=3)
            Box("Parking line",new Vector3(i,.005f,5.54f),new Vector3(.085f,.01f,2.14f),"b0aa8d");
        Station("ARMORY",-68,10,.75f,"fbad44");
        Station("MARKET",-60,10,.72f,"ceeeed");
        Station("GARAGE",-51,10,.84f,"fbad44");
        Station("FREIGHT",31,11,1,"fbad44");
        Place("Foundry",-23,67).Rotate(0,165,0);
        Place("Foundry",57,67).Rotate(0,205,0);
        Place("Foundry",117,-68).Rotate(0,-75,0);
        Place("Foundry",-78,-65).Rotate(0,18,0);
        PowerLines();
        Rail(-11,-5.91f,27);
        Rail(-6,6.2f,15);
        Rail(55,6.22f,18);
        Rail(56,-6.45f,11);
        Wreck(-30,7.8f,70);
        Wreck(29,-9.66f,122);
        Wreck(49,10.06f,-51);
        Wreck(80,-8.26f,115);
        Verge();
        Outlands();
        Reclaimed();
        Interiors();
        ShoreDetails();
        // The old linear strip had props where the new junctions now run.
        for(int i=scenery.childCount-1;i>=first;i--)
        {
            var item=scenery.GetChild(i);
            var p=item.position;
            if(Mathf.Abs(p.z)<4.65f || Mathf.Abs(p.z)>61) continue;
            if(item.name=="Tree" || item.name=="Snag" || item.name=="Tuft" ||
                item.name=="Shale" || item.name=="Ruts" || item.name=="Saguaro")
                if(WorldPlan.Distance(new Vector2(p.x,p.z))<7.3f) Object.DestroyImmediate(item.gameObject);
        }
        Districts();
        for(int index=first;index<scenery.childCount;index++)
        {
            var obj=scenery.GetChild(index);
            foreach(var renderer in obj.GetComponentsInChildren<MeshRenderer>())
                if(!renderer.GetComponent<TextMesh>())
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
        }
        game.gameObject.AddComponent<Weather>();
    }
}





