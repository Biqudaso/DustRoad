using System.Collections.Generic;
using UnityEngine;

public partial class RoadTrade : MonoBehaviour
{
    readonly List<BoxCollider> goods = new List<BoxCollider>();
    readonly Stack<BoxCollider> trunk = new Stack<BoxCollider>();
    readonly Vector3 market = new Vector3(-60, 0, 2);
    readonly Vector3 arms = new Vector3(-68, 0, 5);
    readonly Vector3 mods = new Vector3(-51, 0, 5);
    static readonly int[] DropAngles = { 0, 35, -35, 70, -70, 105, -105, 140, -140, 180 };
    DriveSim sim;
    RoadGame game;
    BoxCollider hand;
    public float CarryReach {get;private set;}=.65f;
    public float HoldAngle { get; private set; }
    GameObject rider;
    public Transform Rider=>rider.transform;

    public bool Carrying => hand != null;
    public Transform Held => Carrying ? hand.transform : null;
    public int Count => trunk.Count;
    public Scavenging Scav;
    readonly Dictionary<BoxCollider,int> values = new Dictionary<BoxCollider,int>();
    public static readonly string[] GoodsNames={"损坏的引擎","电子元件","急救包","旧蓄电池","备用油桶","罐头食品"};
    readonly int[] prices={115,75,65,85,50,45};
    public string Cargo => "货厢 " + trunk.Count + "/12" + (Carrying ? "  "+hand.name : $"   {CargoKg:0.#} kg");

    static bool Near(Vector3 a, Vector3 b, float range)
    {
        Vector3 delta = a - b;
        delta.y = 0;
        return delta.sqrMagnitude < range * range;
    }

    public static readonly string[] Models={"BadEngine","Circuit","Medkit","Battery","Jerrycan","Rations"};
    public float Weight(BoxCollider item)=>weights[System.Array.IndexOf(GoodsNames,item.name)];
    readonly float[] weights={38,.4f,1.2f,14,24,1.8f};
    public float HandKg=>hand?Weight(hand):0;
    public float CargoKg {get{float sum=0;foreach(var item in trunk)sum+=Weight(item);return sum;}}
    void SpawnItem(RoadGame g,int i,Vector3 p)
    {
        var item=g.Model(Models[i],Relief.Ground(p));
        item.name=GoodsNames[i];
        item.transform.rotation=Quaternion.Euler(0,Random.Range(-75,76),0);
        var box=item.GetComponent<BoxCollider>();
        goods.Add(box);
        values[box]=prices[i];
    }

    // Drops loot rolled by a container. Returns false when the spot is blocked.
    public bool SpawnLoot(int i, Vector3 p, Vector3 facing)
    {
        i = Mathf.Clamp(i, 0, Models.Length - 1);
        Vector3 pos = UpperRooms.Floor(p);
        if (Relief.Water(pos)) return false;
        var prefab = Resources.Load<GameObject>("Actors/" + Models[i]);
        var probe = prefab.GetComponent<BoxCollider>();
        if (Physics.CheckBox(pos + probe.center + Vector3.up * .03f, probe.size * .46f, Quaternion.identity, (1 << 8) | (1 << 11), QueryTriggerInteraction.Ignore))
            return false;
        var item = game.Model(Models[i], pos);
        item.name = GoodsNames[i];
        item.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg + Random.Range(-28f, 28f), 0);
        var box = item.GetComponent<BoxCollider>();
        goods.Add(box);
        values[box] = prices[i];
        Physics.SyncTransforms();
        return true;
    }

    System.Collections.IEnumerator Start()
    {
        yield return null;
        medic=GetComponent<RoadGame>().Model("Person",Relief.Ground(new Vector3(1198,0,6.5f))).transform;
        mechanic=GetComponent<RoadGame>().Model("Person",Relief.Ground(new Vector3(172,0,-6.7f))).transform;
        medic.rotation=Quaternion.Euler(0,180,0);
        if(restored) yield break;
        var g=GetComponent<RoadGame>();
        foreach(var wreck in GetComponent<StreamingValley>().Wrecks)
        {
            if(Random.value<.34f) continue;
            for(int k=0;k<8;k++)
            {
                var p=wreck+Random.insideUnitCircle.normalized*3.25f;
                var pos=Relief.Ground(new Vector3(p.x,0,p.y));
                if(WorldPlan.Distance(p)<5.7f || Relief.Water(pos) ||
                   Physics.CheckSphere(pos+Vector3.up*.32f,.65f,(1<<8)|(1<<9))) continue;
                SpawnItem(g,Random.Range(0,Models.Length),pos);
                break;
            }
        }
    }

    public void Setup(RoadGame g)
    {
        sim = GetComponent<DriveSim>();
        game = g;
        var caches=new List<Vector2>();
        foreach(int site in new[]{26,170,300,560,760,980,1200})
            caches.Add(new Vector2(site,site==26 ? 3 : 6));
        foreach(var site in WorldPlan.Landmarks.Values) caches.Add(site+new Vector2(-5,5));
        foreach(var point in caches)
        for(int i=0;i<6;i++)
        {
            var pos=new Vector3(point.x+2*i,0,point.y+i%2);
            if(point.x!=26)
            {
                if(Random.value<.17f) continue;
                pos.x+=Random.Range(-.48f,.48f);
                pos.z+=Random.Range(-.25f,1.15f);
                if(Physics.CheckSphere(Relief.Ground(pos)+Vector3.up*.32f,.47f,1<<8)) continue;
            }
            SpawnItem(g,i,pos);
        }
        rider = g.Model("Person", RoadGame.Stop);
        rider.transform.rotation = Quaternion.Euler(0, -120, 0);
        rider.layer = 10;
        var body = rider.AddComponent<CapsuleCollider>();
        body.radius = .32f;
        body.height = 1.8f;
        body.center = Vector3.up * .9f;
        rider.SetActive(g.passenger == "waiting");
        Physics.SyncTransforms();
    }

    BoxCollider Closest(Vector3 p)
    {
        BoxCollider best = null;
        float distance = 2.25f;
        foreach (var box in goods)
        {
            var point = box.transform.position;
            float d = Vector3.Distance(p, point);
            if (d >= distance || !sim.ClearPath(p, point)) continue;
            if (Physics.Linecast(p + Vector3.up * .5f, box.bounds.center, out var hit, 1 << 9)
                && hit.collider != box) continue;
            best = box;
            distance = d;
        }
        return best;
    }

    void PickUp(RoadGame g)
    {
        var item = Closest(g.person.position);
        if (!item)
        {
            g.Notice("靠近能直接够到的物品");
            return;
        }
        int slot=SpaceFor(item);
        if(slot<0)return;
        Stow();
        heldSlot=slot;
        hand=item;
        g.person.GetComponent<RoadMotion>().Reach(item.bounds.center);
        HoldAngle=0;
        goods.Remove(hand);
        hand.enabled = false;
        hand.transform.Find("Contact shadow").gameObject.SetActive(false);
    }

    // Crates already resting in the target column become a shelf: report lift and the supported collider.
    float StackSupport(Vector3 target, BoxCollider item, out Collider support)
    {
        support = null;
        if (!Physics.Raycast(target + Vector3.up * 1.9f, Vector3.down, out var hit, 2.1f, 1 << 9, QueryTriggerInteraction.Ignore)) return 0f;
        if (hit.collider == item) return 0f;
        var bounds = hit.collider.bounds;
        if (Mathf.Abs(target.x - bounds.center.x) > bounds.extents.x + .12f || Mathf.Abs(target.z - bounds.center.z) > bounds.extents.z + .12f) return 0f;
        support = hit.collider;
        return bounds.max.y - target.y;
    }

    bool StackClear(BoxCollider item, Vector3 position, Collider support,Quaternion rotation)
    {
        var all = Physics.OverlapBox(position + rotation*item.center, item.size * .485f, rotation, (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12) | (1 << 13), QueryTriggerInteraction.Ignore);
        foreach (var hit in all)
        {
            if (hit == item || hit == support) continue;

            return false;
        }
        return true;
    }

    void Drop(RoadGame g)
    {
        Vector3 origin = g.person.position;
        var rotation=Quaternion.Euler(0,g.person.eulerAngles.y+HoldAngle,0);
        foreach (int angle in DropAngles)
        {
            Vector3 direction = Quaternion.Euler(0, angle, 0) * g.person.forward;
            Vector3 target = UpperRooms.Floor(origin + direction * 1.15f);
            float lift = StackSupport(target, hand, out var support);
            if(Relief.Water(target)||!sim.ClearPath(origin,target))continue;
            Vector3 basePoint=target+Vector3.up*Mathf.Max(0,lift);
            if(!StackClear(hand,basePoint,support,rotation))continue;
            hand.transform.SetPositionAndRotation(basePoint,rotation);
            hand.enabled = true;
            hand.transform.Find("Contact shadow").gameObject.SetActive(lift < .02f);
            goods.Add(hand);
            hand = null;
            Physics.SyncTransforms();
            return;
        }
        g.Notice("周围放不下物品，移到空地再试");
    }

    bool AtTrunk(RoadGame g)
    {
        var local = g.car.InverseTransformPoint(g.person.position);
        var edge = new Vector3(Mathf.Clamp(local.x, -1.38f, 1.38f), 0, Mathf.Clamp(local.z, -3.9f, 3.9f));
        return local.z < 1.55f && Near(local, edge, 1.6f) && sim.ClearPath(g.person.position, g.car.position);
    }

    void Transfer(RoadGame g)
    {
        if (!AtTrunk(g))
        {
            g.Notice("靠近车侧或车尾再存取物品");
            return;
        }
        if (Carrying)
        {
            if (Count>=12) {g.Notice("货架已满");return;}
            RackItem(hand,Count);
            g.Notice("装入 "+hand.name);
            trunk.Push(hand);
            hand = null;
        }
        else if (trunk.Count > 0)
        {
            int slot=SpaceFor(trunk.Peek());
            if(slot<0)return;
            heldSlot=slot;
            HoldAngle=0;
            hand = trunk.Pop();
            hand.gameObject.SetActive(true);
            hand.transform.SetParent(null,true);
            hand.transform.localScale=Vector3.one;
        }
        else g.Notice("后备厢是空的");
    }

    bool AtPassengerStop(RoadGame g)
    {
        bool boarding = g.passenger == "waiting";
        if (!boarding && g.passenger != "aboard") return false;
        var destination = boarding ? RoadGame.Stop : market;
        float range = boarding ? 6 : 10;
        if (!Near(g.Actor.position, destination, range) || !Near(g.car.position, destination, range)) return false;
        return sim.ClearPath(g.car.position, destination)
            && (g.driving || sim.ClearPath(g.person.position, g.car.position));
    }

    void Passenger(RoadGame g)
    {
        if (!sim.Parked)
        {
            g.Notice("先停车再接送乘客");
            return;
        }
        if (g.passenger == "waiting")
        {
            g.passenger = "aboard";
            rider.GetComponent<CapsuleCollider>().enabled=false;
            g.Notice("乘客上车了，请送到西侧城镇。");
        }
        else
        {
            g.passenger = "done";
            g.karma += 2;
            g.Notice("乘客平安抵达，善意 +2。");
        }
    }

    void Sell(RoadGame g)
    {
        int count = 0, income=0;
        if (Carrying)
        {
            income+=values[hand];
            Destroy(hand.gameObject);
            hand = null;
            count++;
        }
        if (Near(g.car.position, market, 12))
        {
            while (trunk.Count > 0)
            {
                income+=values[trunk.Peek()];
                Destroy(trunk.Pop().gameObject);
                count++;
            }
        }
        if (count == 0)
        {
            g.Notice(trunk.Count > 0 ? "请把车开到集市附近" : "暂无货物可出售");
            return;
        }
        g.cash += income;
        g.Notice($"出售物资 {count} 件，收入 {income}。");
    }


    Transform medic, mechanic;
    bool AtMechanic(RoadGame g)=>mechanic && !g.driving && !g.inside && Vector3.Distance(mechanic.position,g.person.position)<2.7f;
    bool AtMedic(RoadGame g)=>medic && !g.driving && !g.inside && Vector3.Distance(medic.position,g.person.position)<2.7f;
    public bool BeaconOnline {get;private set;}
    public Vector3 Radio => Relief.Ground(new Vector3(314.9f,0,466.3f))+Vector3.up*1.1f;
    bool AtRadio(RoadGame g)=>!g.driving && !g.inside && Vector3.Distance(g.person.position+Vector3.up,Radio)<2 &&
        !Physics.Linecast(g.person.position+Vector3.up*1.32f,Radio,1<<8);

    void Supply(RoadGame g)
    {
        if(!Carrying) {g.Notice("手持物资按 E 使用");return;}
        if(AtMechanic(g) && (hand.name==GoodsNames[0] || hand.name==GoodsNames[1])){
            int pay=hand.name==GoodsNames[0]?115:55;g.cash+=pay;g.Notice($"矿村机修工收购零件 · +{pay} 元");
        }
        else if(AtMedic(g) && (hand.name==GoodsNames[2] || hand.name==GoodsNames[5])){
            int pay=hand.name==GoodsNames[2]?95:48;
            g.cash+=pay;g.karma++;
            g.Notice($"东村医护员收下补给 · +{pay} 元  +1 善意");
        }
        else if(hand.name==GoodsNames[3] && AtRadio(g) && !BeaconOnline)
        {
            ActivateBeacon();
            g.karma+=2;
            g.cash+=180;
            g.Notice("护林站已恢复通信 · 善意 +2   现金 +180");
        }
        else if(hand.name==GoodsNames[0] && (AtTrunk(g) || g.Cond.AtHood && g.Cond.HoodOpen) && (g.Cond.engineHp<100 || g.armor<100))
        {
            g.Cond.engineHp=Mathf.Min(100,g.Cond.engineHp+65);
            g.armor=Mathf.Min(100,g.armor+25);
            g.Notice("拆用引擎零件 · 动力与装甲已修复");
        }
        else if(hand.name==GoodsNames[1] && g.Cond.NearbyWheel()>=0 && g.Cond.PatchWheel(g.Cond.NearbyWheel()))
            g.Notice("已修复面前的轮胎");
        else if(hand.name==GoodsNames[1] && AtTrunk(g) && g.Cond.PatchWheel())
            g.Notice("拆用线束和胶套 · 已修复损耗最大的轮胎");
        else if(hand.name==GoodsNames[5] && g.hp<100)
        {
            g.hp=Mathf.Min(100,g.hp+18);
            g.Notice("吃掉罐头 · 恢复生命");
        }
        else if(hand.name=="急救包" && (g.hp<100||g.rounds.bleeding>0)){g.hp=Mathf.Min(100,g.hp+45);g.rounds.bleeding=0;g.rounds.dressings++;}
        else if(hand.name=="备用油桶" && AtTrunk(g) && g.fuel<g.Capacity)
            g.fuel=Mathf.Min(g.Capacity,g.fuel+30);
        else {g.Notice("当前无法使用，检查距离和损伤情况");return;}
        Destroy(hand.gameObject);
        hand=null;
    }

    bool AtSeat(RoadGame g)=>g.car.InverseTransformPoint(g.person.position).z>1.14f;

    // Only one context consumes a button edge, even if the action changes seats.
    public void Tick(RoadGame g)
    {
        Act(g,Input.GetKeyDown(KeyCode.E),Input.GetKeyDown(KeyCode.F),Input.GetMouseButtonDown(0));
        if(!hand)return;
        if(Input.GetKeyDown(KeyCode.Q))HoldAngle=Mathf.Repeat(HoldAngle+45,360);
        AdjustGrip(g);
    }

    void AdjustGrip(RoadGame g)
    {
        float theta=HoldAngle*Mathf.Deg2Rad;
        float depth=(Mathf.Abs(Mathf.Cos(theta))*hand.size.z+Mathf.Abs(Mathf.Sin(theta))*hand.size.x)*.5f;
        var eye=g.person.position+Vector3.up*(g.crouching?.72f:1.08f);
        var forward=g.person.forward;
        float reach=Mathf.Max(.65f,.2f+depth);
        var pose=g.person.rotation*Quaternion.Euler(0,HoldAngle,0);
        var half=hand.size*.48f;
        // Fold the elbows near door frames. A held item never pins the capsule.
        if(Physics.BoxCast(eye,half,forward,out var hit,pose,reach,(1<<8)|(1<<9)|(1<<10)|(1<<11),QueryTriggerInteraction.Ignore))
            reach=Mathf.Max(.18f+depth,hit.distance-.025f);
        CarryReach=Mathf.Min(reach,Mathf.MoveTowards(CarryReach,reach,Time.deltaTime*2.5f));
    }

    void Act(RoadGame g,bool interact,bool take,bool pump)
    {
        if(rider.activeSelf && g.passenger=="done")rider.SetActive(false);
        if(g.driving){
            if(interact){
                if(AtPassengerStop(g))Passenger(g);
                else sim.ChangeSeat(g);
            }
            return;
        }
        if(g.inside){
            if(!interact)return;
            var camp=g.GetComponent<MobileBase>();
            if(camp.IsOpen)camp.TogglePanel();
            else if(AtSeat(g))sim.ChangeSeat(g);
            else if(!g.Cond.TryDoor())camp.TogglePanel();
            return;
        }
        if(g.Refuel.Tick(interact,take,pump,Time.deltaTime))return;
        if(interact){
            if(!Carrying && AtPassengerStop(g))Passenger(g);
            else if(!Carrying && g.Cond.NeedsRoadsideSpare()){g.Cond.FitSpare();return;}
            else if(!Carrying && g.Cond.AtHood){g.Cond.ToggleHood();return;}
            else if(!Carrying && g.Cond.TryDoor())return;
            else if(g.GetComponent<Journey>().TryInteract())return;
            else if(Carrying)Supply(g);
            else g.Notice("靠近可互动目标，拾取物资请按 F");
            return;
        }
        if(!take)return;
        if(Carrying){
            if(AtTrunk(g) && Count<12)Transfer(g);
            else Drop(g);
            return;
        }
        if(Scav && Scav.TryUse(g,true))return;
        if(Closest(g.person.position))PickUp(g);
        else if(AtTrunk(g))Transfer(g);
        else g.Notice("附近没有可拾取的物资");
    }

    public string Hint(RoadGame g)
    {
        var p = g.Actor.position;
        if(g.inside)
        {
            if(g.GetComponent<MobileBase>().IsOpen)return "E 收起行车营地";
            if(AtSeat(g))return "E 入座    走到货架旁按 E 管理营地";
            int door=g.Cond.DoorAtPlayer();
            return door==0?"E 打开行车营地":door==1?"E 开关右侧滑门    走到货架旁可管理营地":"E 开关后卷门    走到货架旁可管理营地";
        }
        if(g.HoldingNozzle)return g.Refuel.Hint() ?? "F 收回油枪";
        if(AtMechanic(g))return "矿村机修工 · 坏引擎 115 元，电子元件 55 元 · 手持零件按 E";
        if(AtMedic(g))return "东村医护员 · 急救包 95 元，罐头 48 元 · 手持补给按 E 交付";
        if(AtRadio(g) && BeaconOnline) return "镜湖护林站 · 信标已上线";
        if(AtRadio(g) && !BeaconOnline) return "护林站电台 · 拿旧蓄电池按 E 接通电源    奖励 180 元和 2 善意";
        if(!Carrying && AtPassengerStop(g))
            return !sim.Parked?"请先刹停车辆再接送乘客":g.passenger=="waiting"?"E 接乘客上车":"E 送乘客下车";
        if(!Carrying && g.Cond.NeedsRoadsideSpare())return "E 用随车备胎更换爆胎";
        if(g.Cond.AtHood && !Carrying) return g.Cond.HoodOpen?"E 关闭检修盖":"E 打开发动机检修盖";
        if(Carrying && g.Cond.AtHood && hand.name==GoodsNames[0]) return g.Cond.HoodOpen?"E 更换发动机零件":"先放下零件，按 E 打开检修盖";
        if(Carrying && hand.name==GoodsNames[1] && g.Cond.NearbyWheel()>=0)return "E 修复面前的轮胎";
        int counter=Counter();
        if(counter>0)return counter==1?"E 浏览枪械店":counter==2?"E 浏览车辆改装店":"E 查看集市收购价";
        if(Carrying)
        {
            string use=hand.name switch {
                "损坏的引擎"=>"车侧 E 修复引擎和装甲",
                "电子元件"=>"车侧 E 修复一条轮胎",
                "旧蓄电池"=>BeaconOnline?"带回集市出售":"镜湖护林站电台旁 E 恢复供电",
                "备用油桶"=>"车侧 E 加油",
                _=>"E 恢复生命"
            };
            return $"{hand.name}   {use}    {(AtTrunk(g)?Count<12?"F 装车":"货架满 · F 放下":"F 放下")}   Q 旋转";
        }
        if(!g.driving && !Carrying && !AtPassengerStop(g) && g.Cond.DoorAtPlayer()!=0 && !g.Refuel.CanTake)
        {
            var cargo=Closest(p);
            string action=cargo?$"F 搬起{cargo.name}":AtTrunk(g)?$"F 取货（{Count} 件）":"";
            return (g.Cond.DoorAtPlayer()==1?"E 开关侧滑门":"E 开关后卷门")+$"   {action}   开门后向前跳入";
        }
        var hint=g.Refuel.Hint();
        if(hint!=null) return hint;
        if (g.driving) return "";
        var nearby=Closest(p);
        if (nearby) return $"F 搬起{nearby.name}    {Weight(nearby):0.#} kg   售价 {values[nearby]}";
        if (AtTrunk(g)) return $"F 取出货物 · 后备厢 {trunk.Count} 件　对准车尾或右侧开口向前跳";
        return "";
    }
}















