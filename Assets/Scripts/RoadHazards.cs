using UnityEngine;
using Object=UnityEngine.Object;

// Encounters activate on entering a biome, with independent repeat timers.
// Weather boundaries are crossed by the actor, never by moving the camera.
public sealed class RoadHazards
{
    public enum Hazard { Clear, Sand, Gale, Gas, Rockfall, Thunder }
    public string Label { get; private set; }="晴";
    readonly RoadGame g;
    readonly DriveSim sim;
    readonly float[] cooldown=new float[6];
    readonly Transform root;
    readonly Transform[] debris=new Transform[16];
    readonly LineRenderer warning,bolt;
    readonly Light flash;
    readonly Material light,stone,vapour;
    readonly Texture2D puff;
    Hazard active;
    float age, duration, nextWave, delay, elapsed;
    Vector3 centre,side;
    bool hit;

    static Hazard Region(string name)
    {
        switch(name)
        {
            case "沙漠": case "南部沙丘": case "南部荒原": return Hazard.Sand;
            case "森林": case "北部林海": case "伐木营地": case "风电场": return Hazard.Gale;
            case "沼泽": case "湿地": case "水处理厂": return Hazard.Gas;
            case "盘山道": case "红岩矿坑": case "红岩高地": case "雪松垭口": return Hazard.Rockfall;
            case "游乐场": case "港区": case "东港": case "卫星站": case "镜湖": case "铁桥": return Hazard.Thunder;
            default: return Hazard.Clear;
        }
    }

    public RoadHazards(RoadGame game)
    {
        g=game;
        sim=g.GetComponent<DriveSim>();
        root=new GameObject("Regional hazards").transform;
        flash=new GameObject("Lightning flash").AddComponent<Light>();
        flash.transform.SetParent(root);
        flash.range=38;
        flash.color=new Color(.62f,.8f,1);
        flash.enabled=false;
        light=new Material(Shader.Find("Sprites/Default"));
        stone=new Material(Shader.Find("Standard")){color=new Color(.32f,.29f,.265f)};
        stone.SetFloat("_Glossiness",.06f);
        puff=new Texture2D(64,64,TextureFormat.RGBA32,false);
        puff.wrapMode=TextureWrapMode.Clamp;
        for(int x=0;x<64;x++)for(int y=0;y<64;y++)
        {
            float r=new Vector2(x-31.5f,y-31.5f).magnitude/31.5f;
            puff.SetPixel(x,y,new Color(.69f,.83f,.19f,.59f*Mathf.SmoothStep(1,0,r)));
        }
        puff.Apply();
        vapour=new Material(light){mainTexture=puff};
        warning=Line("Impact zone",40,.12f);
        warning.loop=true;
        bolt=Line("Discharge",21,.24f);
        bolt.startColor=Color.white;
        bolt.endColor=new Color(.54f,.73f,1);
        root.gameObject.SetActive(false);
    }

    LineRenderer Line(string name,int count,float width)
    {
        var line=new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(root);
        line.positionCount=count;
        line.numCornerVertices=2;
        line.widthMultiplier=width;
        line.sharedMaterial=light;
        line.enabled=false;
        return line;
    }

    void Begin(Hazard kind)
    {
        active=kind;
        age=nextWave=0;
        duration=kind==Hazard.Thunder?10:kind==Hazard.Sand?13:kind==Hazard.Gas?15:9;
        cooldown[(int)kind]=Time.time+Random.Range(55f,92f);
        Label=kind switch {
            Hazard.Sand=>"沙尘暴",
            Hazard.Gale=>"林区狂风",
            Hazard.Gas=>"毒沼喷发",
            Hazard.Rockfall=>"落石",
            _=>"雷暴"};
        string tip=kind switch {
            Hazard.Sand=>"减速，留意路侧反光桩",
            Hazard.Gale=>"横风卷起落叶，注意路况",
            Hazard.Gas=>"避开绿雾，车内安全",
            Hazard.Rockfall=>"避开橙色落点",
            _=>"远离闪电落点"};
        g.Notice(Label+" · "+tip);
        root.gameObject.SetActive(true);
        if(kind!=Hazard.Gas && kind!=Hazard.Rockfall) return;
        for(int i=0;i<debris.Length;i++)
        {
            var o=GameObject.CreatePrimitive(kind==Hazard.Gas?PrimitiveType.Quad:PrimitiveType.Cube);
            var collider=o.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            var mesh=o.GetComponent<Renderer>();
            mesh.sharedMaterial=kind==Hazard.Gas?vapour:stone;
            if(kind==Hazard.Gas) mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            debris[i]=o.transform;
            o.transform.SetParent(root);
        }
    }

    void Clear()
    {
        root.gameObject.SetActive(false);
        warning.enabled=bolt.enabled=flash.enabled=false;
        foreach(var d in debris) if(d) Object.Destroy(d.gameObject);
        active=Hazard.Clear;
        Label="晴";
    }

    void Target()
    {
        elapsed=0;
        hit=false;
        bool gas=active==Hazard.Gas;
        delay=gas?1.4f:1.95f;
        nextWave=age+(gas?7:active==Hazard.Thunder?4.8f:4.3f);
        float speed=g.driving?sim.Speed:0;
        Vector3 aim=g.driving?g.car.forward:g.Heading*Vector3.forward;
        side=Vector3.Cross(Vector3.up,aim).normalized;
        float distance=Mathf.Abs(speed)>1?speed*delay:gas?5:Random.Range(2.8f,7);
        centre=Relief.Ground(g.Actor.position+aim*distance+side*Random.Range(-1.7f,1.7f));
        for(int i=0;i<warning.positionCount;i++)
        {
            float a=i*2*Mathf.PI/warning.positionCount;
            var p=centre+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(gas?4:2.6f);
            warning.SetPosition(i,Relief.Ground(p)+Vector3.up*.15f);
        }
        if(active==Hazard.Thunder)
        {
            flash.transform.position=centre+Vector3.up*4;
            for(int i=0;i<bolt.positionCount;i++)
                bolt.SetPosition(i,centre+Vector3.up*i*4+side*(i*.62f+(i==0?0:Random.Range(-2f,2f))));
        }
    }

    bool Exposed(Vector3 p,float radius)
    {
        if(WorldPlan.IsSafe(g.Actor.position)) return false;
        if(g.driving || g.inside)
        {
            var v=g.car.InverseTransformPoint(p);
            var d=new Vector2(Mathf.Max(0,Mathf.Abs(v.x)-1.38f),Mathf.Max(0,Mathf.Abs(v.z)-3.9f));
            return d.sqrMagnitude<radius*radius;
        }
        return (g.person.position-p).sqrMagnitude<radius*radius;
    }

    void Act(float dt)
    {
        if(age>=nextWave && duration-age>3) Target();
        elapsed+=dt;
        float t=elapsed-delay;
        bool gas=active==Hazard.Gas;
        warning.enabled=t<0;
        warning.startColor=warning.endColor=gas?new Color(.63f,.69f,.24f,.38f+.14f*Mathf.Sin(t*9)):new Color(1,.53f,.15f,.48f+.3f*Mathf.Sin(t*12));
        if(gas)
        {
            float size=Mathf.Clamp01(t)*Mathf.Clamp01(5.5f-t);
            Vector3 origin=Relief.Ground(centre+side*(Mathf.Max(0,t)*.75f));
            for(int i=0;i<debris.Length;i++)
            {
                var cloud=debris[i];
                float a=i*2.4f+t*.37f;
                var drift=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*(i%5*.61f);
                cloud.position=Relief.Ground(origin+drift)+Vector3.up*(.98f+.65f*Mathf.Sin(2*a));
                cloud.rotation=g.view.transform.rotation;
                cloud.localScale=Vector3.one*size*(3+i%3);
            }
            if(!g.inside && !g.driving && size>.1f && Exposed(origin,3.65f*size))
                g.hp=Mathf.Max(0,g.hp-6*dt);
            return;
        }
        bool lightning=active==Hazard.Thunder;
        if(lightning)
        {
            bolt.enabled=flash.enabled=t>=0 && t<.28f;
            flash.intensity=12*Mathf.Clamp01(1-t/.28f);
        }
        else for(int i=0;i<debris.Length;i++)
        {
            float a=i*2.4f;
            float scatter=i==0?0:.43f+i%6*.32f;
            Vector3 offset=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*scatter;
            float y=t<0 ? 19*Mathf.Max(0,1-elapsed*elapsed/(delay*delay)):
                Mathf.Abs(Mathf.Sin(t*6))*Mathf.Max(0,1.3f-t);
            float scale=(i==0?1.47f:.17f+i%4*.13f)*Mathf.Clamp01(2-t);
            var rock=debris[i];
            rock.position=Relief.Ground(centre+offset*(1+Mathf.Max(t,0)))+Vector3.up*(y+.38f*scale);
            rock.localScale=new Vector3(.86f,.62f,1)*scale;
            rock.rotation=Quaternion.Euler(a*43,t*187,a*66);
        }
        if(t>=0 && !hit)
        {
            hit=true;
            if(!Exposed(centre,2.6f)) return;
            if(g.driving || g.inside) g.armor=Mathf.Max(0,g.armor-10);
            else g.Injure(13,centre);
            g.Notice((lightning?"雷击":"落石")+(g.inside||g.driving?" · 装甲 −10":" · 生命 −13"));
        }
    }

    public Hazard Step(float dt)
    {
        Hazard region=Region(WorldPlan.Region(g.Actor.position));
        if(active!=Hazard.Clear && (region!=active || age>=duration)) Clear();
        if(active==Hazard.Clear && region!=Hazard.Clear && Time.time>=cooldown[(int)region]) Begin(region);
        age+=dt;
        if(active==Hazard.Gas || active==Hazard.Thunder || active==Hazard.Rockfall) Act(dt);
        return active;
    }

    public void Dispose()
    {
        if(root) Object.Destroy(root.gameObject);
        Object.Destroy(stone);
        Object.Destroy(light);
        Object.Destroy(vapour);
        Object.Destroy(puff);
    }
}


