using UnityEngine;

// Stock belongs to the current run, independent of district prefab lifetimes.
[DefaultExecutionOrder(120)]
public sealed class Refueling : MonoBehaviour
{
    const int Count=3;
    const float Reach=1.65f, Length=12;
    readonly float[] stock=new float[WorldPlan.Pumps.Length*Count];
    readonly TextMesh[] displays=new TextMesh[Count];
    readonly Transform[] guns=new Transform[Count];
    readonly LineRenderer[] hoses=new LineRenderer[Count];
    RoadGame game;
    Transform filler, glove, wrist;
    GameObject court;
    Material rubber;
    int site=-1,held=-1;
    float time,litres;
    int cost;
    public float[] Stocks=>stock;
    public void Restore(float[] saved)
    {
        if(saved==null || saved.Length!=stock.Length) return;
        saved.CopyTo(stock,0);
        Refresh();
        if(site>=0) for(int j=0;j<Count;j++) Display(j);
    }
    public bool Holding=>held>=0;
    public bool Flowing {get;private set;}
    public Vector3 Port=>filler.position+filler.forward*.06f;
    public static Vector3 Station(int index)
    {
        var p=WorldPlan.Pumps[index];
        return Relief.Ground(new Vector3(p.x,0,p.y));
    }
    static string Owner(int index)=>index switch {0=>"西镇",3=>"东村",7=>"东港",_=>null};
    public static bool Staffed(int index)=>Owner(index)!=null;
    string Rate=>Staffed(site)?Owner(site)+"值守 · 1 元/升（不足 1 升按 1 升）":"无人值守 · 免费";
    Vector3 Rack(int j)=>court.transform.position+new Vector3((j-1)*4.5f+.39f,1.1f,.57f);
    int Key(int j)=>site*Count+j;

    public void Setup(RoadGame g)
    {
        game=g;
        glove=g.GetComponent<DriverView>().RightHand;
        wrist=g.gun;
        filler=Instantiate(Resources.Load<GameObject>("Actors/Filler"),g.car).transform;
        filler.localPosition=new Vector3(1.39f,1.33f,-1.31f);
        filler.localRotation=Quaternion.Euler(0,90,0);
        rubber=new Material(Shader.Find("Standard")){color=new Color(.065f,.071f,.073f)};
        var rand=new System.Random();
        for(int i=0;i<WorldPlan.Pumps.Length;i++)
        {
            for(int j=0;j<Count;j++) stock[i*Count+j]=rand.Next(100)<32?0:rand.Next(12,61);
            if(Staffed(i)) stock[i*Count+1]=65;
        }
        stock[0]=0;
        stock[Count]=42;
        Refresh();
    }

    void Display(int j)
    {
        var panel=displays[j];
        float left=stock[Key(j)];
        panel.text=left>0?$"{left:0.#} L":"EMPTY";
        panel.color=left>0?new Color(.015f,.13f,.1f):new Color(.65f,.05f,.02f);
    }

    void Refresh()
    {
        if(site>=0)
        {
            if((game.Actor.position-Station(site)).sqrMagnitude<65*65) return;
            Destroy(court);
            site=held=-1;
            Flowing=false;
        }
        for(int i=0;i<WorldPlan.Pumps.Length;i++)
        {
            var p=Station(i);
            if((game.Actor.position-p).sqrMagnitude>50*50) continue;
            site=i;
            court=new GameObject("Fuel service");
            court.transform.position=p;
            if(Staffed(i))
            {
                var clerk=game.Model("Person",p+new Vector3(-6.2f,0,-.4f));
                clerk.transform.SetParent(court.transform,true);
                clerk.transform.rotation=Quaternion.Euler(0,34,0);
                clerk.layer=8;
                var body=clerk.AddComponent<CapsuleCollider>();
                body.center=Vector3.up*.89f;body.height=1.78f;body.radius=.32f;
            }
            for(int j=0;j<Count;j++)
            {
                var panel=new GameObject("Fuel meter").AddComponent<TextMesh>();
                panel.transform.SetParent(court.transform,false);
                panel.transform.localPosition=new Vector3((j-1)*4.5f,1.55f,.54f);
                panel.transform.localRotation=Quaternion.Euler(0,180,0);
                panel.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                panel.GetComponent<MeshRenderer>().sharedMaterial=panel.font.material;
                panel.fontSize=72;
                panel.fontStyle=FontStyle.Bold;
                panel.characterSize=.022f;
                panel.anchor=TextAnchor.MiddleCenter;
                displays[j]=panel;
                Display(j);
                guns[j]=Instantiate(Resources.Load<GameObject>("Actors/Nozzle"),court.transform).transform;
                var line=new GameObject("Rubber hose").AddComponent<LineRenderer>();
                line.transform.SetParent(court.transform,false);
                line.sharedMaterial=rubber;
                line.widthMultiplier=.037f;
                line.positionCount=22;
                line.numCornerVertices=3;
                line.generateLightingData=true;
                hoses[j]=line;
            }
            return;
        }
    }

    public bool CanTake=>Nearby()>=0;
    int Nearby()
    {
        if(site<0 || game.driving || game.inside || game.Carrying) return -1;
        for(int j=0;j<Count;j++)
        {
            var p=game.person.position+Vector3.up*1.1f;
            if(Vector3.Distance(p,Rack(j))<Reach && !Physics.Linecast(p,Rack(j),(1<<8)|(1<<11))) return j;
        }
        return -1;
    }
    bool Aligned()
    {
        var p=game.person.position+Vector3.up*1.3f;
        return Vector3.Distance(p,Port)<Reach && Vector3.Dot(p-Port,filler.forward)>.02f &&
               Vector3.Distance(Rack(held),Port)<=Length && !Physics.Linecast(p,Port,1<<8);
    }
    string StopReason()
    {
        if(stock[Key(held)]<=0) return "该枪已空，请换枪";
        if(game.fuel>=game.Capacity) return "油箱已满";
        if(Staffed(site) && game.cash<1) return "现金不足";
        return null;
    }

    public bool Tick(bool use,bool release,bool squeeze,float dt)
    {
        Refresh();
        if(!Holding)
        {
            if(!use) return false;
            int j=Nearby();
            if(j<0) return false;
            if(stock[Key(j)]<=0){game.Notice("这把枪没有油，试试旁边的加油机");return true;}
            Flowing=false;
            held=j;
            time=litres=0;
            cost=0;
            game.Notice("已取枪，走到车身右侧黄色加油口");
            return true;
        }
        bool stretched=Vector3.Distance(Rack(held),game.person.position+Vector3.up)>Length;
        if(release || stretched || (use && Nearby()==held))
        {
            game.Notice((stretched?"油管到达极限，已收回":"已还枪")+$" · {litres:0.0} 升 · {cost} 元");
            held=-1;Flowing=false;
            return true;
        }
        if(squeeze)Flowing=!Flowing;
        if(!Flowing || !Aligned() || StopReason()!=null){time=0;Flowing=false;return true;}
        time+=dt;
        while(time>=.2f && StopReason()==null)
        {
            time-=.2f;
            float amount=Mathf.Min(1,Mathf.Min(stock[Key(held)],game.Capacity-game.fuel));
            game.fuel+=amount;
            stock[Key(held)]-=amount;
            litres+=amount;
            Display(held);
            if(Staffed(site)){game.cash--;cost++;}
        }
        return true;
    }

    public string Hint()
    {
        if(site<0 || game.inside || game.Carrying) return null;
        if(Holding)
        {
            string action=StopReason() ?? (Aligned()?(Flowing?"正在加油 · 左键停止":"单击左键加油"):
                $"走到车身右侧加油口 · 距离 {Vector3.Distance(Port,game.person.position+Vector3.up):0.0} 米");
            return $"{action}    {Rate}    余 {stock[Key(held)]:0.#} L    已加 {litres:0.#} L · {cost} 元";
        }
        if(Vector3.Distance(game.Actor.position,court.transform.position)>13) return null;
        if(game.driving) return $"{Rate}    右侧靠近加油机停车，按 E 离座，走出车厢取枪";
        int j=Nearby();
        if(j<0) return Rate+"    走到加油机正面按 E 取枪";
        float left=stock[Key(j)];
        return $"{Rate}    {j+1} 号枪    "+(left>0?$"余油 {left:0.#} L    E 取枪":"无油，请换枪");
    }

    void LateUpdate()
    {
        if(site<0) return;
        for(int j=0;j<Count;j++)
        {
            var gun=guns[j];
            var rack=Rack(j);
            if(j!=held) gun.SetPositionAndRotation(rack,Quaternion.Euler(-72,180,0));
            else if(Flowing)
            {
                gun.SetPositionAndRotation(Port+filler.forward*.33f-filler.up*.036f,
                    Quaternion.LookRotation(-filler.forward,filler.up));
                if(game.firstPerson)
                {
                    var grip=gun.TransformPoint(.026f,-.044f,-.055f);
                    var elbow=game.view.transform.TransformPoint(.24f,-.32f,.02f);
                    glove.SetPositionAndRotation(grip,Quaternion.LookRotation(grip-elbow,game.car.up));
                }
            }
            else
            {
                var grip=game.firstPerson?glove:wrist;
                gun.SetPositionAndRotation(grip.position+grip.up*.028f,grip.rotation*Quaternion.Euler(15,0,0));
            }
            var start=rack+new Vector3(-.74f,-.28f,-.08f);
            var end=gun.TransformPoint(0,-.1f,-.15f);
            for(int k=0;k<22;k++)
            {
                float t=k/21f,curve=4*t*(1-t);
                var p=Vector3.Lerp(start,end,t);
                p.y=Mathf.Max(court.transform.position.y+.035f,p.y-curve*(held==j?1.5f:.73f));
                p.z+=curve*.18f;
                hoses[j].SetPosition(k,p);
            }
        }
    }
    void OnDestroy()
    {
        if(rubber) Destroy(rubber);
        if(court) Destroy(court);
    }
}



