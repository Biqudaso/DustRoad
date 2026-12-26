using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;

public sealed class TripSave:MonoBehaviour
{
    [System.Serializable] class Snapshot
    {
        public bool spareUsed;
        public int version,cash,karma,ammo;
        public Loadout rounds;
        public Vector3 car,person;
        public Quaternion rotation;
        public float yaw,hp,armor,fuel,hour,engineHp;
        public float[] tires,pumps;
        public string mount,weapon,passenger,modules,events;
        public bool scatter,rifle,flame,rotary,knifeOwned,gunOwned,flashlight,driving,inside,first,spikes,engine,wheels,suspension,tank,beacon;
        public List<RoadTrade.Entry> items;
        public List<Vector3> searched=new List<Vector3>();
    }
    static Snapshot pending;
    public static string Folder=>Path.Combine(Application.persistentDataPath,"Journeys");
    static string PathFor(bool auto)=>Path.Combine(Folder,auto?"auto.json":"manual.json");
    float next;
    RoadGame g;
    RoadTrade trade;
    DriveSim sim;
    public void Setup(RoadGame game)
    {
        g=game;
        trade=GetComponent<RoadTrade>();
        sim=GetComponent<DriveSim>();
        next=Time.time+90;
        if(pending==null)return;
        var s=pending;
        pending=null;
        g.car.SetPositionAndRotation(s.car,s.rotation);
        g.driving=s.driving;g.inside=s.inside;g.firstPerson=s.first;
        g.person.SetPositionAndRotation(s.person,Quaternion.Euler(0,s.yaw,0));
        g.person.GetComponent<CapsuleCollider>().enabled=!g.driving&&!g.inside;
        g.RestoreLook(s.yaw);
        if(g.driving)sim.Seat(g);
        g.hp=s.hp;g.armor=s.armor;g.fuel=s.fuel;g.ammo=s.ammo;g.rounds=s.rounds??new Loadout();g.cash=s.cash;g.karma=s.karma;
        g.passenger=s.passenger;g.hasFlame=s.flame || s.mount=="喷火器";g.hasRotary=s.rotary || s.mount=="加特林";g.weapon=s.weapon;g.Sky.hour=s.hour;
        g.tank=s.tank;g.tires=s.wheels;g.suspension=s.suspension;g.engine=s.engine;g.spikes=s.spikes;
        g.Cond.spareUsed=s.spareUsed;
        g.Cond.engineHp=s.engineHp;
        for(int i=0;i<4;i++){g.Cond.tireHp[i]=s.tires[i];g.Cond.burst[i]=s.tires[i]<=0;}
        trade.RestoreEquipment(s.knifeOwned,s.gunOwned);
        g.hasRifle=s.rifle||g.weapon=="步枪";g.hasScatter=s.scatter||g.weapon=="霰弹枪";
        g.flashlight=s.flashlight && !s.driving;
        trade.RestoreItems(s.items,s.beacon);
        g.Refuel.Restore(s.pumps);
        GetComponent<MobileBase>().Restore(s.modules);
        GetComponent<Journey>().Restore(s.events);
        foreach(var c in FindObjectsByType<LootContainer>(FindObjectsSortMode.None))
            if(s.searched.Exists(p=>(c.transform.position-p).sqrMagnitude<.0001f))c.searched=true;
        Physics.SyncTransforms();
        g.Notice("已继续旅程");
    }
    public bool Write(bool auto)
    {
        if(g.hp<=0 || sim.Vaulting || sim.Airborne || sim.RolledOver || g.HoldingNozzle)
        {if(!auto)g.Notice("请先还枪或等待落地再保存");return false;}
        var s=new Snapshot{spareUsed=g.Cond.spareUsed,version=1,car=g.car.position,rotation=g.car.rotation,person=g.person.position,
            driving=g.driving,inside=g.inside,first=g.firstPerson,yaw=g.Heading.eulerAngles.y,hp=g.hp,
            armor=g.armor,fuel=g.fuel,ammo=g.ammo,rounds=g.rounds,cash=g.cash,karma=g.karma,passenger=g.passenger,
            scatter=g.hasScatter,rifle=g.hasRifle,flame=g.hasFlame,rotary=g.hasRotary,weapon=g.weapon,hour=g.Sky.hour,tank=g.tank,wheels=g.tires,suspension=g.suspension,
            engine=g.engine,spikes=g.spikes,engineHp=g.Cond.engineHp,tires=g.Cond.tireHp,pumps=g.Refuel.Stocks,
            knifeOwned=trade.HasKnife,gunOwned=trade.HasGun,flashlight=g.flashlight,
            items=trade.CaptureItems(),beacon=trade.BeaconOnline,modules=GetComponent<MobileBase>().SaveState(),
            events=GetComponent<Journey>().SaveState()};
        foreach(var c in g.Scav.Containers) if(c && c.searched)s.searched.Add(c.transform.position);
        try
        {
            Directory.CreateDirectory(Folder);
            string path=PathFor(auto);
            File.WriteAllText(path+".part",JsonUtility.ToJson(s));
            if(File.Exists(path))File.Replace(path+".part",path,path+".bak");
            else File.Move(path+".part",path);
            if(!auto)g.Notice("手动存档完成 · F9 读取");
            return true;
        }
        catch(System.Exception e){Debug.LogWarning(e.Message);g.Notice("无法写入存档");return false;}
    }
    public void Read(bool auto)
    {
        foreach(string suffix in new[]{"",".bak"})
        {
            try{
                var file=PathFor(auto)+suffix;
                if(!File.Exists(file))continue;
                var s=JsonUtility.FromJson<Snapshot>(File.ReadAllText(file));
                if(s==null||s.version!=1||s.tires?.Length!=4||s.items==null||s.searched==null)continue;
                pending=s;
                Time.timeScale=1;
                SceneManager.LoadScene(0);
                return;
            }catch(System.Exception e){Debug.LogWarning(e.Message);}
        }
        g.Notice(auto?"还没有可用的自动存档":"还没有手动存档，试试 F10");
    }
    void Update()
    {
        if(GetComponent<RoadTrade>().Shopping)return;
        if(Input.GetKeyDown(KeyCode.F9)){Read(false);return;}
        if(Input.GetKeyDown(KeyCode.F10)){Read(true);return;}
        if(Input.GetKeyDown(KeyCode.F5))Write(false);
        if(Time.timeScale>0 && Time.time>=next && g.hp>0 && !WorldPlan.IsSafe(g.car.position))
            next=Time.time+(Write(true)?90:6);
    }
}
