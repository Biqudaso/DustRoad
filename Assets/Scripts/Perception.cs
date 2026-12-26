using UnityEngine;
using System.Collections.Generic;

public sealed partial class Combat
{
    // A permanent landscape grid fixes dens independently of the player and camera.
    const int Cell=61;
    readonly Dictionary<int,float> vacancies=new Dictionary<int,float>();
    readonly HashSet<int> occupied=new HashSet<int>();
    // Residents are placed at world creation, before the first frame. Never backfill a visible site.
    public static readonly (Breed kind,Vector2 point,string name)[] Lairs={
        (Breed.Sickle,new Vector2(142,12),"双面织刃"),
        (Breed.Hook,new Vector2(413,11),"棘翼猎兽"),
        (Breed.Maw,new Vector2(776,-11),"涡喉"),
        (Breed.Sickle,new Vector2(4,466),"双面织刃"),
        (Breed.Hook,new Vector2(318,441),"棘翼猎兽"),
        (Breed.Maw,new Vector2(830,500),"涡喉")
    };
    void Settle(Vector3 player)
    {
        for(int i=0;i<Lairs.Length;i++)
        {
            var site=Lairs[i];
            for(int n=0;n<64;n++)
            {
                var a=n*2.4f;
                var spot=Relief.Ground(new Vector3(site.point.x+Mathf.Cos(a)*n*.43f,0,site.point.y+Mathf.Sin(a)*n*.43f));
                if(Flat(spot,player)<22 || Physics.CheckCapsule(spot+Vector3.up*.73f,spot+Vector3.up*2.4f,.65f,1<<8))continue;
                if(!TrySpawnAt(site.kind,spot,spot+new Vector3(-.47f,0,site.point.y<0?1:-1)))continue;
                enemies[enemies.Count-1].den=-1-i;
                break;
            }
        }
    }
    readonly Dictionary<int,Breed> residents=new Dictionary<int,Breed>();
    bool prepared;
    DriveSim driver;
    int HabitatKey(int x,int z)=>x*1000+z;
    Vector3 Home(int x,int z)
    {
        var rng=new System.Random(unchecked(x*73856093 ^ z*19349663 ^ 449));
        return Relief.Ground(new Vector3(x*Cell+rng.Next(8,53),0,z*Cell+rng.Next(8,53)));
    }
    bool InView(Vector3 p)
    {
        var eye=g.view.transform.position;
        for(int i=0;i<5;i++)
        {
            var q=p+Vector3.up*(.18f+i*.82f);
            var v=g.view.WorldToViewportPoint(q);
            if(v.z>0 && v.x>-.15f && v.x<1.15f && v.y>-.15f && v.y<1.15f &&
               !Physics.Linecast(eye,q,1<<8))return true;
        }
        return false;
    }
    void Populate(Vector3 player)
    {
        if(Time.time<spawnAt)return;
        spawnAt=Time.time+.53f;
        bool night=g.Sky && g.Sky.IsNight;
        if(!prepared){
            Settle(player);
            int id=-500;
            foreach(var c in UpperRooms.Centers){
                float sign=Mathf.Sign(c.z);
                foreach(var offset in new[]{new Vector3(-4,0,-.46f),new Vector3(-.7f,UpperRooms.Rise,1.9f)}){
                    var spot=c+Vector3.Scale(offset,new Vector3(1,1,sign));
                    if(Vector3.Distance(player,spot)<3.5f)continue;
                    var breed=offset.y==0?Breed.Crawler:(sign>0?Breed.Listener:Breed.Climber);
                    if(TrySpawnAt(breed,spot,spot+Vector3.back*sign)){
                        enemies[enemies.Count-1].den=id--;
                        Debug.Log("Resident "+breed+" "+spot);
                    }
                }
            }
        }
        int cx=Mathf.FloorToInt(player.x/Cell),cz=Mathf.FloorToInt(player.z/Cell);
        occupied.Clear();
        foreach(var e in enemies) if(e.den!=0)occupied.Add(e.den);
        int made=0,alive=0,people=0;
        foreach(var e in enemies)if(e.den>0 && e.died<0){alive++;if(!e.predator)people++;}
        for(int r=0;r<=3;r++)
        for(int x=cx-r;x<=cx+r;x++)
        for(int z=cz-r;z<=cz+r;z++)
        {
            if(Mathf.Max(Mathf.Abs(x-cx),Mathf.Abs(z-cz))!=r)continue;
            int key=HabitatKey(x,z)+50000;
            if(occupied.Contains(key)||vacancies.TryGetValue(key,out float until)&&Time.time<until)continue;
            Vector3 p=Home(x,z);
            float d=Flat(p,player);
            if(d>195 || d<(prepared?125:55) || WorldPlan.IsSafe(p)||Relief.Water(p)||Mathf.Abs(p.z)>895 || p.x< -595 || p.x>1795)continue;
            if(prepared && InView(p))continue;
            if(alive>=16 || prepared && made>=2)continue;
            if((uint)key%3==0)continue;
            if(!residents.TryGetValue(key,out var b))
            {
                b=PickBreed(p,night);
                if(b==Breed.Burrower && !WorldPlan.IsSand(p))b=Breed.Crawler;
                if(b==Breed.Behemoth && Count(b)>=1)b=Breed.Crawler;
                if(!Feral(b) && b!=Breed.Echo && b!=Breed.Clown && (people>=5 || Random.value<.41f))
                    b=p.z>90 && Count(Breed.Bear)<2?Breed.Bear:Breed.Crawler;
                residents[key]=b;
            }
            if(!Feral(b) && people>=6)continue;
            Vector2 a=Random.insideUnitCircle.normalized;
            if(!TrySpawnAt(b,p,p+new Vector3(a.x,0,a.y)*4))continue;
            enemies[enemies.Count-1].den=key;
            made++;alive++;if(!Feral(b))people++;
        }
        prepared=true;
    }

    static bool Feral(Breed b)=>b==Breed.Bear || b==Breed.Behemoth || b==Breed.Crawler || b==Breed.Burrower;
    bool Perceive(Enemy e,Vector3 p,bool vehicle,float dt)
    {
        if(e.clinging)return true;
        if(e.recover>Time.time || e.stunUntil>Time.time)return false;
        driver??=g.GetComponent<DriveSim>();
        float d=Flat(e.pos,p);
        if(e.breed==Breed.Burrower)return d<44 || !e.submerged || e.alertUntil>Time.time;
        if(e.breed==Breed.Nightstalker && !g.Sky.IsNight && !e.revealed)
        {
            e.dormant=true;
            if(e.pose){e.pose.dormant=true;e.pose.frozen=true;}
            return false;
        }
        if(e.dormant){e.dormant=false;if(e.pose){e.pose.dormant=false;e.pose.frozen=false;}}
        Vector3 head=e.pos+Vector3.up*(e.breed==Breed.Crawler?.42f:e.breed==Breed.Maw?2.61f:e.breed==Breed.Sickle?2.92f:1.48f);
        Vector3 mark=p+Vector3.up*(vehicle?1.55f:g.crouching?.88f:1.32f);
        Vector3 dir=Vector3.ProjectOnPlane(p-e.pos,Vector3.up).normalized;
        bool blind=e.breed==Breed.Listener;
        bool night=g.Sky.IsNight;
        float vision=vehicle?40:g.crouching?10:23;
        if(night && e.breed!=Breed.Nightstalker && !vehicle && !g.flashlight)vision*=.58f;
        if(Weather.Current=="沙尘暴")vision*=.42f;
        bool clear=d<65 && !Physics.Linecast(head,mark,(1<<8)|(1<<14)|(vehicle?0:1<<11));
        bool sees=!blind && clear && d<vision && (d<1.65f || Vector3.Dot(e.body.forward,dir)>.39f);
        float noise=driver.NoiseLevel*(blind?1.4f:1f)*(clear?1:.28f);
        bool hears=d<noise && noise>.5f;
        // A lit vehicle can draw attention even after its driver steps away.
        if(!blind && !sees && !hears && night && Time.time>=e.sampleAt &&
           g.Sky.Illuminates(head) && !Physics.Linecast(head,g.car.position+Vector3.up*1.5f,(1<<8)|(1<<14))){
            e.memory=g.car.position;
            e.searchEnd=Time.time+4;
            e.sampleAt=Time.time+1.1f;
        }
        if(!clear && Mathf.Abs(e.pos.y-p.y)>2.15f && (UpperRooms.InWing(p)||UpperRooms.InWing(e.pos)))hears=false;
        // A brief sighting builds suspicion. Sound records the source, never a tracking lock.
        e.notice=Mathf.MoveTowards(e.notice,sees?1:0,dt*(sees?(vehicle?4:g.crouching?1.25f:2.7f):1.6f));
        sees &= e.notice>=.99f || d<3 || e.lastSaw>Time.time;
        if(sees)e.lastSaw=Time.time+1.35f;
        if(e.den<=-500 && e.pose && (sees || hears || e.searchEnd>Time.time))e.pose.dormant=false;
        if(sees || (hears && Time.time>=e.sampleAt) || d<1.16f && clear)
        {
            if(!sees)e.sampleAt=Time.time+Random.Range(.65f,1.05f);
            e.memory=sees || (d<2 && clear)?p:Relief.Ground(new Vector3(Mathf.Round(p.x/3)*3,0,Mathf.Round(p.z/3)*3));
            e.searchEnd=Time.time+(sees?6:4);
            e.waitEnd=0;
            if(sees || (clear && d<2.2f))return true;
        }
        if(e.winding && blind && clear && d<1.6f)return true;
        if(e.winding){e.winding=false;e.recover=Time.time+.38f;return false;}
        if(e.screaming || (e.rushEnd>Time.time && e.breed!=Breed.Listener))return true;
        if(e.pose)e.pose.frozen=false;
        if(e.breed==Breed.Gazer)
        {
            var v=g.view.WorldToViewportPoint(head);
            if(v.z>0 && v.x>0 && v.x<1 && v.y>0 && v.y<1 && clear){if(e.pose)e.pose.frozen=true;return false;}
        }
        if(e.predator)e.predator.Pose(Time.time-e.attack,0);
        if(Time.time<e.searchEnd)
        {
            if(Flat(e.pos,e.memory)>1.1f)FaceMove(e,e.memory-e.pos,blind?3.6f:2.8f,dt,.85f,170);
            else e.body.Rotate(0,dt*69*Mathf.Cos(1.54f*(e.searchEnd-Time.time)),0);
            return false;
        }
        Patrol(e,dt,d);
        return false;
    }
    public bool NearDanger(Vector3 point)
    {
        foreach(var e in enemies)
            if(e.died<0&&!e.dormant&&!e.submerged&&Flat(e.pos,point)<8&&collision.ClearPath(e.pos,point))return true;
        return false;
    }
    bool Scavenge(Enemy e,float dt)
    {
        if(e.breed!=Breed.Bear&&e.breed!=Breed.Maw)return false;
        Enemy nearest=null;
        float best=14;
        foreach(var other in enemies){
            if(other.died<0||other.consumed||Time.time-other.died<1)continue;
            float range=Flat(e.pos,other.pos);
            if(range<best&&collision.ClearPath(e.pos,other.pos)){best=range;nearest=other;}
        }
        if(nearest==null){e.feeding=0;return false;}
        if(best<4f){
            foreach(var rival in enemies){
                if(rival==e || rival.died>=0 || rival.feeding<=0 || Flat(rival.pos,nearest.pos)>1.3f)continue;
                // The feeding animal holds the carcass. Smaller scavengers give it space.
                if(rival.maxHealth>=e.maxHealth){
                    e.feeding=0;
                    FaceMove(e,e.pos-rival.pos,1.25f,dt,.6f,100);
                    return true;
                }
                rival.feeding=0;
                rival.stunUntil=Time.time+.7f;
                rival.impulse=(rival.pos-e.pos).normalized*2.4f;
                Voice(e,1);
                break;
            }
        }
        if(best>1.22f){
            e.feeding=0;
            FaceMove(e,nearest.pos-e.pos,1.55f,dt,.85f,105);
        }else if((e.feeding+=dt)>1.6f){
            nearest.consumed=true;e.feeding=0;
            e.health=Mathf.Min(e.maxHealth,e.health+35);
        }
        return true;
    }
    void Patrol(Enemy e,float dt,float d)
    {
        if(e.den<=-500){
            // Daytime roosting ends as soon as perception registers a disturbance.
            bool roost=!g.Sky.IsNight && e.notice<.02f && Time.time>e.searchEnd+9 &&
                Mathf.Sin(Time.time*.072f+e.den)>-.25f;
            if(e.pose)e.pose.dormant=roost;
            if(roost)return;
            if(Time.time>=e.nextWander){
                e.nextWander=Time.time+Random.Range(3f,7f);
                e.patrol=e.home+new Vector3(Random.Range(-.48f,.48f),0,Random.Range(-.85f,.85f));
            }
            FaceMove(e,e.patrol-e.pos,.72f,dt,.38f,85);
            return;
        }
        if(Scavenge(e,dt))return;
        if(Time.time>=e.nextWander)
        {
            var v=Random.insideUnitCircle*(e.den<0?6:11);
            e.patrol=Relief.Ground(e.home+new Vector3(v.x,0,v.y));
            e.nextWander=Time.time+Random.Range(7f,14f);
            e.waitEnd=Time.time+Random.Range(.9f,3.4f);
        }
        if(Time.time>e.waitEnd && Flat(e.pos,e.patrol)>.5f && e.breed!=Breed.Gazer && e.breed!=Breed.Mimic && !WorldPlan.IsSafe(e.patrol))
            FaceMove(e,e.patrol-e.pos,.88f,dt,.55f,92);
        if(e.breed==Breed.Mimic && Time.time>e.nextCry)
        {
            e.nextCry=Time.time+Random.Range(9f,18f);
            if(d<26)Voice(e,0);
        }
    }
}
