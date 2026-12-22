using UnityEngine;
public sealed class Journey:MonoBehaviour
{
    [System.Serializable] class State
    {
        public int rescue;
        public bool drop,met,claimed;
        public Vector3 landing;
        public float fall,untilDrop=42,untilPack=15;
    }
    State s=new State();
    public bool Active=>s.drop;
    public Vector3 Target=>s.landing;
    public string Hint {get;private set;}="";
    RoadGame g;
    DriveSim drive;
    RoadTrade trade;
    Transform box,canopy,friend;
    public string SaveState()=>JsonUtility.ToJson(s);
    public void Restore(string json)
    {
        if(!string.IsNullOrEmpty(json))s=JsonUtility.FromJson<State>(json);
        if(s.drop)CreateDrop();
    }
    public void Setup(RoadGame game)
    {
        g=game;drive=GetComponent<DriveSim>();trade=GetComponent<RoadTrade>();
    }
    void CreateDrop()
    {
        box=g.Model("Crate",s.landing+Vector3.up*s.fall).transform;
        box.GetComponent<BoxCollider>().enabled=false;
        box.Find("Contact shadow").gameObject.SetActive(false);
        canopy=new GameObject("Cargo parachute").transform;
        canopy.SetParent(box,false);
        var material=new Material(Shader.Find("Standard")){color=new Color(.96f,.28f,.065f)};
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;
            var outward=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var dome=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dome.GetComponent<Collider>());
            dome.transform.SetParent(canopy,false);
            dome.transform.localScale=new Vector3(2.5f,1.12f,2.5f);
            dome.transform.localPosition=outward*.98f+Vector3.up*4.8f;
            dome.GetComponent<Renderer>().sharedMaterial=material;
            var cord=dome.AddComponent<LineRenderer>();
            cord.useWorldSpace=false;
            cord.sharedMaterial=material;
            cord.widthMultiplier=.008f;
            cord.SetPosition(0,dome.transform.InverseTransformPoint(box.position+outward*.3f+Vector3.up*.6f));
            cord.SetPosition(1,dome.transform.InverseTransformPoint(box.position+outward*1.85f+Vector3.up*4.7f));
        }
        var glow=box.gameObject.AddComponent<Light>();
        glow.color=new Color(1,.32f,.065f);glow.range=6;glow.intensity=3;
    }
    public bool Dispatch()
    {
        if(s.drop)return false;
        var p=g.Actor.position;
        for(int i=0;i<60;i++)
        {
            var v=Random.insideUnitCircle.normalized*Random.Range(70,185);
            var q=Relief.Ground(p+new Vector3(v.x,0,v.y));
            if(q.x< -580||q.x>1780||Mathf.Abs(q.z)>880||Relief.Water(q)||WorldPlan.IsSafe(q))continue;
            float d=WorldPlan.Distance(new Vector2(q.x,q.z));
            if(d<6 || d>22 || Physics.CheckCapsule(q+Vector3.up,q+Vector3.up*16,1.1f,(1<<8)|(1<<9)))continue;
            s.landing=q;s.drop=true;s.fall=65;
            CreateDrop();
            g.Notice("收到空投坐标 · M 查看橙色空投标记");
            return true;
        }
        return false;
    }
    public bool RescueActive=>s.rescue==1||s.rescue==2;
    public Vector3 RescuePoint=>Relief.Ground(s.rescue==2?new Vector3(-50,0,-4):new Vector3(184,0,5.5f));
    public string RescueLabel=>s.rescue==2?"西镇安置点":"求救信号";
    Transform evac;
    public bool RescuedAboard=>s.rescue==2;
    bool WithinReach(Vector3 p)=>s.rescue==1 && Vector3.Distance(p,RescuePoint)<2.6f && drive.ClearPath(p,RescuePoint);
    void Rescue()
    {
        if(s.rescue==0 && Vector3.Distance(g.Actor.position,RescuePoint)<90){
            s.rescue=1;g.Notice("无线电 · 东边公路有人求救，地图已标记");
        }
        if(s.rescue==1){
            if(!evac){
                evac=g.Model("Person",RescuePoint).transform;
                evac.rotation=Quaternion.Euler(0,195,0);
            }
            if(!g.driving&&!g.inside&&!g.Carrying&&!g.HoldingNozzle&&WithinReach(g.Actor.position))
                Hint="E 接应幸存者 · 送往西镇";
        }
        if(s.rescue==2 && drive.Parked && Vector3.Distance(g.car.position,RescuePoint)<9){
            s.rescue=3;g.cash+=180;g.karma+=2;g.rounds.dressings++;
            g.Notice("安置完成 · 现金 +180 · 善意 +2 · 绷带 +1");
        }
        if(s.rescue==3&&!evac)evac=g.Model("Person",new Vector3(-50,0,-7)).transform;
    }
    public bool TryInteract()
    {
        if(g.driving || g.inside || g.Carrying || g.HoldingNozzle)return false;
        var p=g.Actor.position;
        if(WithinReach(p)){
            if(!drive.Parked || Vector3.Distance(g.car.position,RescuePoint)>12)g.Notice("把车停在求救者 12 米内");
            else if(drive.Enemies!=null&&drive.Enemies.NearDanger(p))g.Notice("先引开或清除附近的怪物");
            else{
                s.rescue=2;
                if(evac)Destroy(evac.gameObject);
                g.Notice("幸存者已搭车 · 开到西镇安置点停车");
            }
            return true;
        }
        if(s.drop && s.fall==0 && Vector3.Distance(p,s.landing)<2.3f && drive.ClearPath(p,s.landing))
        {
            g.ammo+=45;
            trade.SpawnLoot(2,s.landing+Vector3.right*.7f,Vector3.forward);
            trade.SpawnLoot(Random.Range(3,6),s.landing-Vector3.right*.7f,Vector3.back);
            s.drop=false;
            Destroy(canopy.GetComponentInChildren<MeshRenderer>(true).sharedMaterial);
            Destroy(box.gameObject);
            g.Notice("获得 45 发弹药 · 地上还有补给");
            return true;
        }
        if(g.passenger=="done" && !s.met && friend && Vector3.Distance(p,friend.position)<2.6f && drive.ClearPath(p,friend.position))
        {
            s.met=true; g.ammo+=30;g.hp=Mathf.Min(100,g.hp+25);
            g.Notice("“上回多亏你送我回镇。”  弹药 +30 · 生命 +25");
            return true;
        }
        return false;
    }
    void Update()
    {
        if(!g||Time.timeScale<=0||g.hp<=0)return;
        Hint="";
        Rescue();
        float dt=Time.deltaTime;
        var p=g.Actor.position;
        if(!WorldPlan.IsSafe(p))
        {
            if(!s.drop && (s.untilDrop-=dt)<=0) s.untilDrop=Dispatch()?Random.Range(140,220):8;
            if(g.Sky.IsNight && (s.untilPack-=dt)<=0 && drive.Enemies!=null)
            {
                s.untilPack=Random.Range(72,130);
                var h=Random.insideUnitCircle.normalized*55;
                drive.Enemies.Horde(p+new Vector3(h.x,0,h.y));
            }
        }
        bool free=!g.driving&&!g.inside&&!g.Carrying&&!g.HoldingNozzle;
        if(s.drop)
        {
            s.fall=Mathf.Max(0,s.fall-dt*4);
            box.position=s.landing+Vector3.up*s.fall;
            canopy.gameObject.SetActive(s.fall>0);
            if(free && s.fall==0 && Vector3.Distance(p,s.landing)<2.3f && drive.ClearPath(p,s.landing))
            {
                Hint="E 打开空投 · 弹药和应急物资";

            }
        }
        if(g.passenger!="done"||s.met)return;
        if(!friend)
        {
            friend=g.Model("Person",new Vector3(356,0,-7)).transform;
            friend.rotation=Quaternion.Euler(0,15,0);
        }
        if(free && Vector3.Distance(p,friend.position)<2.6f && drive.ClearPath(p,friend.position))
        {
            Hint="在矿区油站重逢了搭车人 · 下车靠近按 E 领取回礼";

        }
    }
}
