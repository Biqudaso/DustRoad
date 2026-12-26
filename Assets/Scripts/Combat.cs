using UnityEngine;
using System.Collections.Generic;

public sealed partial class Combat
{
    public enum Breed { Listener, Screamer, Climber, Mimic, Gazer, Burrower, Behemoth, Nightstalker, Bear, Crawler, Clown, Echo, Sickle, Maw, Hook }

    public sealed class Enemy
    {
        public int den;
        public AudioSource voice, feet;
        public Vector3 lastFoot;
        public float traveled,nextStep;
        public int sequence;
        public AudioLowPassFilter filter;
        public float voiceUntil,nextCall,notice,sampleAt;
        public Vector3 memory,patrol;
        public float searchEnd,waitEnd;
        public Breed breed;
        public WildPredator predator;
        public Aberration rig;
        public Transform body;
        public RoadMotion pose;
        public Vector3 pos, home, charge, impulse, target;
        public float attack = -10, nextAttack, nextRush, rushEnd = -1, nextScream, nextCry, stagger = -10, died = -1;
        public float alertUntil, stunUntil, wakeAt, nextChew, nextWander, hintAt, lastSaw;
        public int health, maxHealth;
        public bool winding, dormant, revealed, submerged, clinging, screaming;
        public Vector3 clingLocal, detour, climbFrom;
        public float climbAt;
        public Vector3 strikeAxis;
        public bool strikeCar;
        public float windTime, returnTime, swingSide=1;
        // Smooth anticipation, a short accelerating strike and a slower release.
        public void AttackPose(out float load,out float strike)
        {
            load=strike=0;
            float age=Time.time-attack;
            if(windTime<=0 || age<0 || age>windTime+returnTime || stagger>=attack)return;
            float onset=windTime-Mathf.Min(.19f,windTime*.39f);
            float drive=Mathf.SmoothStep(0,1,Mathf.InverseLerp(onset,windTime,age));
            load=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,onset,age))*(1-drive);
            strike=drive*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(windTime+.04f,windTime+returnTime,age)));
        }
        public float detourUntil, recover, strafe;
        public bool consumed;
        public float feeding;
        public Quaternion start, end;
        public Vector3 chest => pos + Vector3.up * (breed==Breed.Sickle?1.98f:breed==Breed.Maw?1.76f:breed==Breed.Hook?1.32f:breed == Breed.Crawler ? .38f : breed == Breed.Bear ? 1f : breed == Breed.Burrower ? (submerged ? .2f : .7f) : breed == Breed.Behemoth ? 1.5f : 1.19f);
    }

    readonly RoadGame g;
    readonly RoadCollision collision;
    readonly List<Enemy> enemies = new List<Enemy>();
    readonly Queue<(float t,Vector3 position,bool crouch,bool strike)> trail=new Queue<(float,Vector3,bool,bool)>();
    (float t,Vector3 position,bool crouch,bool strike) echo;
    float spawnAt, hurtUntil, nextSample, firstBreed;
    float behemothHintAt, refugeHintAt, behemothChargeAt;
    public float LastAttackTime { get; private set; } = -10;
    public string Threat { get; private set; } = "";

    public Combat(RoadGame game, RoadCollision physics)
    {
        g = game;
        collision = physics;
    }

    static float Flat(Vector3 a, Vector3 b)
    {
        a.y = 0; b.y = 0;
        return Vector3.Distance(a, b);
    }

    // ------------------------------------------------------------------ tick
    public void Tick(float dt)
    {

        Transform playerT = (g.inside || g.driving) ? g.car : g.person;
        Vector3 position = playerT.position;
        if(Time.time>=nextSample)
        {
            nextSample=Time.time+.075f;
            trail.Enqueue((Time.time,position,g.crouching,Time.time-LastAttackTime<.11f));
            while(trail.Count>0 && trail.Peek().t<Time.time-1.15f) echo=trail.Dequeue();
        }
        Populate(position);
        PlayerAttack();
        if(g.hasFlame)Turret(g.flamer,true,dt);
        if(g.hasRotary)Turret(g.rotary,false,dt);
        float nearest = 46;
        Threat = "";
        bool inCar = g.driving || g.inside;
        bool indoors = g.Scav && g.Scav.Indoors && !inCar;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy e = enemies[i];
            float distance = Flat(e.pos, position);
            if ((e.den>0 && distance > 242 && e.died < 0 && !InView(e.pos)) || (e.died >= 0 && Time.time - e.died > 22))
            {
                Object.Destroy(e.body.gameObject);
                enemies.RemoveAt(i);
                continue;
            }
            if (e.died >= 0) { Fall(e, dt); continue; }
            if(distance>155 && !e.clinging)continue;
            Footfall(e,distance);
            if (WorldPlan.IsSafe(position))
            {
                if (e.clinging) Detach(e, 0f);
                e.winding=e.screaming=false;
                e.searchEnd=e.rushEnd=0;
                if(!e.submerged && !e.dormant && e.stunUntil<=Time.time) Patrol(e,dt,distance);
                continue;
            }
            if(e.impulse.sqrMagnitude>.04f && !e.submerged && !e.clinging)
            {
                collision.Walk(e.body,e.impulse*dt);
                e.impulse*=Mathf.Exp(-9*dt);
                e.pos=e.body.position;
                continue;
            }
            
            bool located=Perceive(e,position,inCar,dt);
            if(distance<nearest && (located || e.searchEnd>Time.time) && (!e.submerged || e.alertUntil>Time.time))
            {
                Threat=(located?"":"搜索中 · ")+Label(e.breed);
                nearest=distance;
            }
            if(distance<25 && Time.time>e.nextCall && !e.winding && !e.screaming)
            {
                e.nextCall=Time.time+Random.Range(8f,16f);
                Voice(e,0);
            }
            if(located)Act(e,playerT,position,inCar,indoors,dt);
        }
    }

    static string Label(Breed breed)
    {
        switch (breed)
        {
            case Breed.Sickle: return "双面织刃 · 镰刀抬起时后撤";
            case Breed.Maw: return "涡喉 · 保持距离，避开腹口";
            case Breed.Hook: return "棘翼猎兽 · 展翼后向侧面闪避";
            case Breed.Listener: return "盲听者 · 蹲下(C)缓行可避开";
            case Breed.Screamer: return "尖叫者 · 优先击杀，别让它召唤尸群";
            case Breed.Climber: return "攀附者 · 急转弯把它甩下车顶";
            case Breed.Mimic: return "拟声怪 · 靠近前先仔细观察";
            case Breed.Gazer: return "凝视者 · 保持注视，不要移开视线";
            case Breed.Burrower: return "地穴蠕虫 · 驶上岩石地带或停车";
            case Breed.Behemoth: return "铁甲巨兽 · 绕到背后攻击";
            case Breed.Bear: return "病熊 · 低吼后直线冲刺，侧移躲开";
            case Breed.Crawler: return "镰爪爬行怪 · 低头瞄准，避开扑跳";
            case Breed.Clown: return "失控小丑 · 蛇形接近，笑声后突袭";
            case Breed.Echo: return "仿影 · 追随你一秒前的脚步，别走回头路";
            default: return "夜行者 · 天黑前寻找庇护所";
        }
    }

    static int Cost(Breed b)
    {
        switch (b)
        {
            case Breed.Behemoth: return 3;
            case Breed.Screamer: return 2;
            case Breed.Nightstalker: return 1;
            case Breed.Burrower: return 2;
            default: return 1;
        }
    }

    // ------------------------------------------------------------------ spawning
    Breed PickBreed(Vector3 player, bool night)
    {
        float x = player.x, z = player.z;
        if (night && Random.value < .14f) return Breed.Nightstalker;
        if (x>=901 && x<1110 && Mathf.Abs(z)<150 && Random.value<.5f) return Random.value<.5f?Breed.Clown:Breed.Echo;
        if (z>220 && x<700 && Count(Breed.Bear)<1 && Random.value<.38f) return Breed.Bear;
        if (!WorldPlan.IsSand(player) && Random.value<.19f) return Breed.Crawler;
        if (x >= 640 && x < 940 && Mathf.Abs(z) < 220)
            return Random.value < .28f ? Breed.Behemoth : Breed.Burrower;
        if (x >= 930 && x < 1130 && Mathf.Abs(z) < 200)
        {
            float r = Random.value;
            return r < .34f ? Breed.Screamer : r < .68f ? Breed.Mimic : Breed.Climber;
        }
        if (x >= 495 && x < 655 && Mathf.Abs(z) < 220)
        {
            float r = Random.value;
            return r < .5f ? Breed.Gazer : r < .8f ? Breed.Mimic : Breed.Climber;
        }
        if (x >= 230 && x < 495 && z > -200)
        {
            float r = Random.value;
            return r < .45f ? Breed.Listener : r < .68f ? Breed.Mimic : r < .86f ? Breed.Climber : Breed.Screamer;
        }
        if (x < 230)
        {
            float r = Random.value;
            return r < .48f ? Breed.Listener : r < .76f ? Breed.Mimic : Breed.Gazer;
        }
        {
            float r = Random.value;
            return r < .34f ? Breed.Climber : r < .64f ? Breed.Gazer : r < .86f ? Breed.Mimic : Breed.Screamer;
        }
    }

    int Count(Breed? only = null)
    {
        int n = 0;
        foreach (var e in enemies)
        {
            if (e.died >= 0) continue;
            if (only.HasValue && e.breed != only.Value) continue;
            n++;
        }
        return n;
    }

    bool TrySpawnAt(Breed kind, Vector3 spot, Vector3 lookAt, Enemy alertSource = null)
    {
        spot = UpperRooms.Floor(spot);
        if (WorldPlan.IsSafe(spot) || Relief.Water(spot)) return false;
        if (!collision.CanStand(spot)) return false;

        bool beast = kind == Breed.Bear || kind == Breed.Crawler || kind == Breed.Behemoth || kind == Breed.Burrower;
        Transform body;
        if (kind == Breed.Mimic) body = g.Model("Person", spot).transform;
        else if (beast || (int)kind>=(int)Breed.Sickle) body = new GameObject(kind.ToString()).transform;
        else body = g.Model("Zombie", spot).transform;
        body.position=spot;
        var e = new Enemy { body = body, breed = kind, pos = spot, home = spot, target = lookAt, nextCry = Time.time + Random.Range(1.5f, 4f), nextWander = Time.time, nextRush = Time.time + Random.Range(3f, 6f), wakeAt = Time.time + Random.Range(.6f, 1.4f) };
        e.lastFoot=spot;
        e.nextCall=Time.time+Random.Range(2f,8f);
        e.maxHealth = e.health = kind switch
        {
            Breed.Sickle=>165, Breed.Maw=>210, Breed.Hook=>190, Breed.Behemoth => 430, Breed.Burrower => 110, Breed.Screamer => 65, Breed.Mimic => 85,
            Breed.Bear => 245, Breed.Crawler => 52, Breed.Clown => 95, Breed.Echo => 65,
            Breed.Gazer => 85, Breed.Climber => 75, Breed.Nightstalker => 55, _ => 70
        };
        if (!beast) e.pose = body.GetComponent<RoadMotion>();
        if (e.pose) e.pose.opponent=e;
        if (beast)
        {
            e.predator = body.gameObject.AddComponent<WildPredator>();
            e.predator.Setup(e);
            body.localScale = Vector3.one * (kind == Breed.Behemoth ? 1.3f : kind == Breed.Burrower ? 1.22f : 1f);
        }
        if((int)kind>=(int)Breed.Sickle)e.rig=body.gameObject.AddComponent<Aberration>().Setup(e);
        else Dress(e);
        Vector3 facing = lookAt - spot; facing.y = 0;
        if (facing.sqrMagnitude > .01f) body.forward = facing.normalized;
        collision.AddZombie(body);
        var capsule = body.GetComponent<CapsuleCollider>();
        if((int)kind>=(int)Breed.Sickle){capsule.radius=kind==Breed.Hook?.58f:.44f;capsule.height=kind==Breed.Hook?1.84f:2.84f;capsule.center=Vector3.up*(kind==Breed.Hook?.94f:1.61f);}
        if (kind == Breed.Bear) { capsule.radius=.48f;capsule.height=1.56f;capsule.center=Vector3.up*.78f; }
        if (kind == Breed.Crawler) { capsule.radius=.29f;capsule.height=.62f;capsule.center=Vector3.up*.31f; }
        if (kind == Breed.Behemoth) { capsule.radius = .45f; capsule.height = 1.55f; capsule.center = Vector3.up * .8f; }
        if (kind == Breed.Burrower) { capsule.radius = .36f; capsule.height = .75f; capsule.center = Vector3.up * .38f; }
        if (kind == Breed.Burrower)
        {
            e.submerged = true;
            capsule.enabled = false;
            body.position = new Vector3(spot.x, -60f, spot.z);
        }
        if (kind == Breed.Nightstalker)
        {
            bool night = DayNight.Instance && DayNight.Instance.Night > .45f;
            if (!night) { e.dormant = true; if (e.pose) { e.pose.dormant = true; e.pose.frozen = true; } }
        }
        if (alertSource != null)
        {
            e.alertUntil = Time.time + 12f;
            e.target = alertSource.target;
        }
        enemies.Add(e);
        return true;
    }

    static void Dress(Enemy e)
    {
        var pose = e.pose;
        var body = e.body;
        switch (e.breed)
        {
            case Breed.Clown:
                Tint(Skin(body),new Color(.58f,.21f,.14f));
                Detail(pose.Skull,new Vector3(0,.13f,.061f),new Vector3(.26f,.3f,.21f),Color.white);
                Detail(pose.Skull,new Vector3(0,.118f,.177f),Vector3.one*.094f,Color.red);
                for(int i=-1;i<=1;i+=2)
                {
                    Detail(pose.Skull,new Vector3(i*.15f,.18f,0),Vector3.one*.17f,new Color(.76f,.05f,.08f));
                    Detail(pose.Skull,new Vector3(i*.049f,.17f,.151f),new Vector3(.047f,.067f,.03f),Color.black);
                    Detail(pose.Skull,new Vector3(i*.04f,.055f,.14f),new Vector3(.089f,.027f,.03f),Color.red);
                }
                break;
            case Breed.Echo:
                pose.mimic=true;
                Tint(Skin(body),new Color(.018f,.012f,.042f));
                for(int i=-1;i<=1;i+=2)
                    Detail(pose.Skull,new Vector3(i*.045f,.15f,.14f),new Vector3(.052f,.025f,.026f),Color.cyan);
                break;
            case Breed.Listener:
                body.localScale = new Vector3(.98f, 1f, .98f);
                Tint(Skin(body), new Color(.58f, .62f, .64f));
                for (int i = -1; i <= 1; i += 2)
                    Detail(pose.Skull, new Vector3(i * .165f, .16f, .0f), new Vector3(.095f, .21f, .075f), new Color(.4f, .43f, .44f));
                break;
            case Breed.Screamer:
                body.localScale = new Vector3(.9f, 1.13f, .9f);
                Tint(Skin(body), new Color(.56f, .3f, .25f));
                Detail(pose.Skull, new Vector3(0, .03f, .13f), new Vector3(.2f, .2f, .16f), new Color(.2f, .03f, .03f));
                Detail(pose.Skull, new Vector3(0, .09f, .2f), new Vector3(.14f, .05f, .05f), new Color(.9f, .86f, .76f));
                break;
            case Breed.Climber:
                body.localScale = new Vector3(.9f, 1.06f, .9f);
                Tint(Skin(body), new Color(.21f, .33f, .2f));
                for (int i = -1; i <= 1; i += 2)
                {
                    Detail(pose.Skull, new Vector3(i * .045f, .149f, .138f), new Vector3(.04f, .022f, .026f), new Color(1f, .82f, .2f) * 1.6f);
                    Detail(pose.Skull, new Vector3(i * .12f, .31f, -.04f), new Vector3(.05f, .19f, .05f), new Color(.12f, .18f, .1f));
                }
                break;
            case Breed.Mimic:
                if (pose) pose.mimic = false;
                for (int i = -1; i <= 1; i += 2)
                    Detail(pose.Skull, new Vector3(i * .043f, .15f, .132f), new Vector3(.042f, .022f, .026f), new Color(.02f, .02f, .03f));
                break;
            case Breed.Gazer:
                body.localScale = new Vector3(.95f, 1.08f, .95f);
                Tint(Skin(body), new Color(.7f, .73f, .77f));
                for (int i = -1; i <= 1; i += 2)
                    Detail(pose.Skull, new Vector3(i * .05f, .152f, .132f), new Vector3(.06f, .062f, .03f), new Color(.04f, .04f, .06f));
                break;
            case Breed.Nightstalker:
                body.localScale = new Vector3(.96f, 1.04f, .96f);
                Tint(Skin(body), new Color(.06f, .08f, .15f));
                for (int i = -1; i <= 1; i += 2)
                    Detail(pose.Skull, new Vector3(i * .045f, .149f, .138f), new Vector3(.048f, .026f, .03f), new Color(1f, .78f, .18f) * 2.2f);
                break;
            case Breed.Behemoth:
                var armor = new Color(.3f, .315f, .34f);
                Detail(body, new Vector3(-.42f, 1.12f, .16f), new Vector3(.46f, .42f, .78f), armor);
                Detail(body, new Vector3(.42f, 1.12f, .16f), new Vector3(.46f, .42f, .78f), armor);
                Detail(body, new Vector3(0, 1.3f, .55f), new Vector3(.56f, .34f, .5f), armor * 1.15f);
                Detail(body, new Vector3(0, 1.02f, .62f), new Vector3(.09f, .3f, .1f), new Color(.75f, .7f, .55f));
                Detail(body, new Vector3(0, 1.02f, .36f), new Vector3(.72f, .1f, .09f), armor * .8f);
                break;
        }
    }

    static SkinnedMeshRenderer Skin(Transform body) => body.GetComponentInChildren<SkinnedMeshRenderer>();

    static void Detail(Transform parent, Vector3 offset, Vector3 scale, Color color)
    {
        Transform part = Bead();
        part.position = parent.position + parent.rotation * offset;
        part.localScale = scale;
        part.SetParent(parent, true);
        Tint(part.GetComponent<Renderer>(), color);
    }

    static Transform Bead()
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(obj.GetComponent<Collider>());
        return obj.transform;
    }

    static void Tint(Renderer renderer, Color color)
    {
        if (!renderer) return;
        var block = new MaterialPropertyBlock();
        block.SetColor("_Color", color);
        renderer.SetPropertyBlock(block);
    }

    public void Horde(Vector3 origin)
    {
        // A migration reroutes existing residents only.
        var route=Random.insideUnitCircle.normalized;
        int moving=0;
        foreach(var e in enemies)
        {
            if(e.den<0 || e.died>=0 || e.submerged || e.dormant || e.clinging || e.searchEnd>Time.time ||
                Flat(e.pos,origin)>100 || Flat(e.pos,g.Actor.position)<28)continue;
            e.patrol=Relief.Ground(e.home+new Vector3(route.x,0,route.y)*39);
            e.nextWander=Time.time+38;
            if(++moving>=4)break;
        }
    }
    void SummonHorde(Enemy screamer,Vector3 player)
    {
        g.Notice("尖叫声惊动了附近的怪物");
        foreach(var e in enemies)
            if(e.died<0 && e!=screamer && Flat(e.pos,screamer.pos)<58 && !e.submerged)
            {
                e.memory=screamer.pos;
                e.searchEnd=Time.time+12;
            }
    }

    void Reveal(Enemy e)
    {
        if (e.revealed) return;
        e.revealed = true; e.dormant = false; e.wakeAt = 0;
        if (e.pose)
        {
            e.pose.infected = true;
            e.pose.enemySwing = Time.time;
        }
        Tint(Skin(e.body), new Color(.1f, .05f, .12f));
        for (int i = -1; i <= 1; i += 2)
            Detail(e.pose.Skull, new Vector3(i * .043f, .16f, .13f), new Vector3(.05f, .03f, .03f), new Color(.2f, 1f, .9f) * 2f);
        Voice(e,1);
        g.Notice("拟声怪现形！它一直在模仿求救声");
    }

    // ------------------------------------------------------------------ behaviour
    void Act(Enemy e, Transform playerT, Vector3 playerPos, bool inCar, bool indoors, float dt)
    {
        if(e.recover>Time.time) return;
        switch (e.breed)
        {
            case Breed.Hook: case Breed.Sickle: case Breed.Maw:
                ActAberration(e,playerPos,inCar,dt);break;
            case Breed.Echo: case Breed.Clown: case Breed.Bear: case Breed.Crawler:
                ActRegional(e,playerPos,inCar,dt); break;
            case Breed.Listener: ActListener(e, playerPos, inCar, dt); break;
            case Breed.Screamer: ActScreamer(e, playerPos, inCar, indoors, dt); break;
            case Breed.Climber: ActClimber(e, playerPos, inCar, dt); break;
            case Breed.Mimic: ActMimic(e, playerPos, inCar, dt); break;
            case Breed.Gazer: ActGazer(e, playerPos, inCar, dt); break;
            case Breed.Burrower: ActBurrower(e, playerPos, inCar, dt); break;
            case Breed.Behemoth: ActBehemoth(e, playerPos, inCar, dt); break;
            default: ActNightstalker(e, playerPos, inCar, indoors, dt); break;
        }
    }

    void ActRegional(Enemy e,Vector3 player,bool inCar,float dt)
    {
        bool bear=e.breed==Breed.Bear;
        float distance=Flat(e.pos,inCar?collision.NearestCarPoint(e.pos):player);
        Vector3 delta=player-e.pos;delta.y=0;
        if(e.breed==Breed.Echo)
        {
            bool copy=!inCar && distance>2.2f && echo.t>0 && Flat(echo.position,player)<18;
            e.pose.dormant=copy && echo.crouch;
            if(copy && echo.strike && Time.time-e.pose.enemySwing>.45f)e.pose.enemySwing=Time.time;
            if(!Melee(e,player,1.38f,11,.36f,1.26f,inCar))
                FaceMove(e,copy?echo.position-e.pos:delta,copy?6.5f:4.5f,dt,copy?.18f:1.1f);
            return;
        }
        if(e.breed==Breed.Clown)
        {
            if(Melee(e,player,1.5f,12,.37f,1.3f,inCar))return;
            float rhythm=Mathf.Repeat(Time.time-e.wakeAt,3.1f);
            if(rhythm>2.15f && rhythm<2.6f && distance<8)
            {
                if(Time.time>e.nextCry){e.nextCry=Time.time+2;Voice(e,1);}
                return;
            }
            if(distance>3 && rhythm<2.15f)delta+=Vector3.Cross(Vector3.up,delta)*Mathf.Sin(rhythm*4)*.73f;
            FaceMove(e,delta,rhythm>=2.6f?9.5f:4.35f,dt,1.09f);
            return;
        }
        float duration=bear?.79f:.44f;
        float remaining=e.rushEnd-Time.time;
        e.predator.Pose(Time.time-e.attack,Mathf.Sin(Mathf.Clamp01(remaining/duration)*Mathf.PI));
        if(remaining>duration)return;
        if(remaining>0)
        {
            if(distance<(bear?1.52f:1.04f) && collision.ClearPath(e.pos,player) &&
                Vector3.Dot(delta.normalized,e.charge)>.25f)
            {
                if(Time.time>=hurtUntil){ApplyHit(e,bear?23:8,inCar);hurtUntil=Time.time+.5f;}
                e.rushEnd=-1;e.recover=Time.time+.8f;e.attack=Time.time;e.windTime=0;
                return;
            }
            var before=e.pos;
            collision.Walk(e.body,e.charge*dt*(bear?13f:11.5f));
            e.pos=e.body.position;
            if(Flat(before,e.pos)<.001f || remaining<=dt)
            { e.rushEnd=-1;e.recover=Time.time+.6f;e.predator.Pose(1,0); }
            return;
        }
        if(Melee(e,player,bear?1.95f:1.21f,bear?18:6,bear?.48f:.28f,bear?1.7f:1f,inCar)) return;
        if(distance>2.5f && distance<(bear?11:5.6f) && Time.time>=e.nextRush &&
            Vector3.Dot(e.body.forward,delta.normalized)>.82f && collision.ClearPath(e.pos,player))
        {
            e.charge=delta.normalized;
            e.attack=Time.time;
            e.windTime=bear?.62f:.32f;e.returnTime=.26f;
            e.rushEnd=Time.time+duration+e.windTime;
            e.nextRush=Time.time+(bear?5.5f:3.3f);
            Voice(e,1);
            return;
        }
        FaceMove(e,delta,bear?4.4f:5.25f,dt,bear?1.54f:.92f,bear?210:390);
    }

    bool FaceMove(Enemy e, Vector3 direction, float speed, float dt, float stopAt = 0f, float turnSpeed = 520f)
    {
        direction.y = 0;
        float dist = direction.magnitude;
        if (dist < .0001f) return false;
        Vector3 dir = direction / dist;
        if(Time.time<e.detourUntil) dir=e.detour;
        else if(dist>1.4f && Physics.SphereCast(e.pos+Vector3.up*.82f,.31f,dir,out var wall,Mathf.Min(1.5f,dist-.25f),1<<8) && wall.collider.name!="Tread")
        {
            Vector3 tangent=Vector3.Cross(Vector3.up,wall.normal).normalized;
            if(e.strafe==0 || Time.time-e.detourUntil>1.4f)e.strafe=Vector3.Dot(tangent,dir)>=0?1:-1;
            dir=e.detour=(tangent*e.strafe+wall.normal*.17f).normalized;
            e.detourUntil=Time.time+.32f;
        }
        e.body.rotation = Quaternion.RotateTowards(e.body.rotation, Quaternion.LookRotation(dir), Mathf.Min(turnSpeed,355f) * dt);
        if (stopAt > 0f && dist <= stopAt) return false;
        float step = Mathf.Min(speed * dt, stopAt > 0f ? dist - stopAt : dist);
        step*=Mathf.Clamp01(Vector3.Dot(e.body.forward,dir)*1.35f);
        if (step <= 0) return false;
        Vector3 before = e.pos;
        collision.Walk(e.body, dir * step);
        if ((e.body.position - before).sqrMagnitude < 1e-7f && dist > 1.5f && Time.time>=e.detourUntil)
        {
            e.detour=Vector3.Cross(Vector3.up,dir);
            e.detourUntil=Time.time+.36f;
        }
        e.pos = e.body.position;
        return true;
    }

    void ApplyHit(Enemy e, int dmg, bool inCar)
    {
        if (inCar)
        {
            g.armor = Mathf.Max(0, g.armor - dmg);
            if (g.Cond) g.Cond.StrikePanel(e.pos,dmg,e.breed==Breed.Crawler || e.breed==Breed.Bear);
        }
        else
        {
            g.Injure(dmg,e.pos);
            if (g.hp <= 0) return;
        }
    }

    bool Melee(Enemy e, Vector3 target, float reach, int dmg, float windup, float cooldown, bool inCar)
    {
        Vector3 actual=inCar?collision.NearestCarPoint(e.pos):g.person.position;
        float d=Vector3.Distance(e.pos,actual);
        var dir=actual-e.pos;dir.y=0;
        bool facing=Vector3.Dot(e.body.forward,dir.normalized)>.36f || d<.42f;
        bool clear = collision.ClearPath(e.pos, inCar ? g.car.position : g.person.position);
        if (!e.winding)
        {
            if (d <= reach && Time.time >= e.nextAttack && clear && facing)
            {
                Voice(e,1); e.attack = Time.time; e.winding = true; e.nextAttack = Time.time + cooldown; e.rushEnd = -1;
                e.strikeCar=inCar;
                e.strikeAxis=d>.01f?dir.normalized:e.body.forward;
                e.windTime=windup;
                e.returnTime=e.breed==Breed.Maw?.68f:e.breed==Breed.Sickle?.5f:e.breed==Breed.Bear || e.breed==Breed.Behemoth?.47f:.29f;
                e.swingSide=-e.swingSide;
                if (e.pose) e.pose.enemySwing = Time.time;
                return true;
            }
            return false;
        }
        if (Time.time - e.attack < windup)
        {
            e.body.rotation=Quaternion.RotateTowards(e.body.rotation,Quaternion.LookRotation(e.strikeAxis),Time.deltaTime*265);
            return true;
        }
        e.winding = false;
        e.recover=Time.time+e.returnTime;
        float cone=e.breed==Breed.Sickle?.48f:e.breed==Breed.Maw?.82f:e.breed==Breed.Crawler?.78f:.66f;
        bool swept=d<.35f || Vector3.Dot(e.strikeAxis,dir.normalized)>=cone;
        bool level=inCar || Mathf.Abs(actual.y-e.pos.y)<(e.breed==Breed.Crawler?.56f:1.25f);
        if (Time.time-e.attack<=windup+.15f && e.strikeCar==inCar && swept && level && d <= reach + .12f && facing && clear && Time.time >= hurtUntil)
        {
            hurtUntil = Time.time + .45f;
            ApplyHit(e, dmg, inCar);
        }
        return true;
    }

    // 盲听者: no sight at all. It only reacts to the player's noise radius.
    void ActListener(Enemy e, Vector3 player, bool inCar, float dt)
    {
        DriveSim sim = g.GetComponent<DriveSim>();
        float hear = sim.NoiseLevel;
        float d = Flat(e.pos, player);
        if (d < 1.4f + hear * .1f || (d < hear + 1.5f && !WorldPlan.IsSafe(player)))
        {
            e.alertUntil = Time.time + 1.3f;
            e.target = player;
        }
        if (Time.time < e.alertUntil)
        {
            Vector3 delta = e.target - e.pos;
            float dd = delta.magnitude;
            if (Melee(e, e.target, 1.45f, 8, .3f, 1.3f, inCar)) return;
            FaceMove(e, delta, 5.1f, dt, 1.05f);
            return;
        }
        // idle pacing
        if (Time.time >= e.nextRush)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            e.charge = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            e.rushEnd = Time.time + Random.Range(.8f, 2.2f);
            e.nextRush = e.rushEnd + Random.Range(1.2f, 3f);
        }
        if (Time.time < e.rushEnd && Flat(e.pos, e.home) < 9f)
            FaceMove(e, e.charge, 1.2f, dt);
    }

    // 尖叫者: screams for ~1s then calls a pack; priority target.
    void ActScreamer(Enemy e, Vector3 player, bool inCar, bool indoors, float dt)
    {
        float d = Flat(e.pos, player);
        if (e.screaming)
        {
            Vector3 look = e.memory - e.pos; look.y = 0;
            if (look.sqrMagnitude > .01f) e.body.rotation = Quaternion.RotateTowards(e.body.rotation, Quaternion.LookRotation(look), dt * 300);
            if (Time.time - e.attack > 1.05f)
            {
                e.screaming = false;
                e.nextScream = Time.time + 9f;
                SummonHorde(e, player);
            }
            return;
        }
        bool sees = d < 26f && !indoors && collision.ClearPath(e.pos, inCar ? g.car.position : g.person.position);
        if (sees && Time.time >= e.nextScream && !WorldPlan.IsSafe(player))
        {
            e.screaming = true; e.attack = Time.time; e.winding = false; e.rushEnd = -1;
            if (e.pose) e.pose.enemySwing = Time.time;
            Voice(e,1);
            return;
        }
        if (d < 30f)
        {
            if (Melee(e, player, 1.35f, 6, .3f, 1.5f, inCar)) return;
            FaceMove(e, player - e.pos, 4.7f, dt, 1.1f);
        }
    }

    void Detach(Enemy e, float throwForce)
    {
        if (!e.clinging) return;
        e.clinging = false;
        e.stunUntil = Time.time + 1.3f;
        
        float side = Vector3.Dot(e.pos - g.car.position, g.car.right) >= 0 ? 1f : -1f;
        Vector3 spot = Relief.Ground(g.car.TransformPoint(side*2.35f,0,e.clingLocal.z));
        if (!collision.CanStand(spot))
            spot = Relief.Ground(g.car.TransformPoint(-side*2.35f,0,e.clingLocal.z));
        if (collision.CanStand(spot))
        {
            e.pos = spot;
            e.body.position = spot;
            Physics.SyncTransforms();
        }
        g.Notice("甩掉了攀附者");
        Voice(e,1);
        Hit(e, 22 + throwForce, g.car.position, 9);
    }

    // 攀附者: leaps on the truck roof and chews it; a hard swerve throws it off.
    void ActClimber(Enemy e, Vector3 player, bool inCar, float dt)
    {
        DriveSim sim = g.GetComponent<DriveSim>();
        if (e.clinging)
        {
            if (!inCar) { Detach(e,0); return; }
            float t=Mathf.Clamp01((Time.time-e.climbAt)/.67f);
            Vector3 climb=Vector3.Lerp(e.climbFrom,e.clingLocal,Mathf.SmoothStep(0,1,(t-.42f)/.58f));
            climb.y=Mathf.Lerp(e.climbFrom.y,e.clingLocal.y,1-(1-t)*(1-t))+.48f*Mathf.Sin(t*Mathf.PI);
            e.body.position=g.car.TransformPoint(climb);
            e.pos = new Vector3(e.body.position.x, g.car.position.y, e.body.position.z);
            Vector3 toCenter = g.car.position - e.pos; toCenter.y = 0;
            if (toCenter.sqrMagnitude > .01f)
                e.body.rotation = Quaternion.Slerp(e.body.rotation, Quaternion.LookRotation(toCenter) * Quaternion.Euler(58, 0, 0), dt * 8);
            if (Time.time >= e.nextChew)
            {
                e.nextChew = Time.time + 1.05f;
                g.armor = Mathf.Max(0, g.armor - 4);
                if (g.Cond) g.Cond.StrikePanel(e.body.position,8,false);
                Voice(e,1);
            }
            float lateralG = Mathf.Abs(sim.Speed * sim.YawRate * Mathf.Deg2Rad) + Mathf.Abs(sim.Lateral) * 2.4f + (sim.Drifting ? 5f : 0f);
            if (sim.RolledOver || lateralG > 11.5f) Detach(e, 6);
            return;
        }
        if (e.stunUntil > Time.time) return;
        float d = Flat(e.pos, player);
        if (inCar && collision.ClearPath(e.pos,player) && d < 2.9f && !sim.RolledOver && Time.time >= e.nextRush)
        {
            e.climbFrom=g.car.InverseTransformPoint(e.body.position);
            e.climbAt=Time.time;
            e.clinging=true;
            e.clingLocal=new Vector3(Mathf.Sign(e.climbFrom.x)*.89f,3.16f,Mathf.Clamp(e.climbFrom.z,-3.1f,2.3f));
            e.nextChew = Time.time + .7f;
            e.nextRush = Time.time + 6f;
            g.Notice("攀附者爬上了车顶 · 急转弯甩掉");
            Voice(e,1);
            return;
        }
        if (Melee(e, player, 1.4f, 9, .26f, 1.15f, inCar)) return;
        if (e.pose) e.pose.frozen = false;
        FaceMove(e, player - e.pos, 6.6f, dt, 1.15f);
    }

    // 拟声怪: stands still like a stranded survivor, crying for help. Approach carefully.
    void ActMimic(Enemy e, Vector3 player, bool inCar, float dt)
    {
        float d = Flat(e.pos, player);
        if (!e.revealed)
        {
            if (Time.time >= e.nextCry)
            {
                e.nextCry = Time.time + Random.Range(3.6f, 6f);
                Voice(e,1);
            }
            bool watched = IsWatched(e);
            if (watched && d < 9f && e.hintAt == 0)
            {
                e.hintAt = Time.time;
                g.Notice("那个\"幸存者\"站在原地一动不动…仔细看看");
            }
            if (inCar)
            {
                if (d < 6.5f && Mathf.Abs(g.GetComponent<DriveSim>().Speed) < 2f) Reveal(e);
                return;
            }
            if (d < 4.6f) { Reveal(e); return; }
            if (d < 10.5f && e.hintAt > 0)
            {
                if (!watched && Time.time - e.hintAt > .5f) { Reveal(e); return; }
                if (watched && d < 7f && Time.time - e.hintAt > 2.4f) { Reveal(e); return; }
            }
            return;
        }
        if (Melee(e, player, 1.45f, 12, .24f, 1.1f, inCar)) return;
        if (e.pose && e.pose.isActiveAndEnabled) e.pose.infected = true;
        FaceMove(e, player - e.pos, 8.2f, dt, 1.15f);
    }

    bool IsWatched(Enemy e)
    {
        Transform cam = g.view.transform;
        Vector3 chest = e.pos + Vector3.up * (e.breed == Breed.Behemoth ? 1.5f : 1.25f);
        Vector3 local = cam.InverseTransformPoint(chest);
        if (local.z <= .2f) return false;
        float halfV = Mathf.Tan(g.view.fieldOfView * .5f * Mathf.Deg2Rad) * local.z * 1.05f;
        float halfH = halfV * g.view.aspect * 1.05f;
        if (Mathf.Abs(local.x) > halfH || Mathf.Abs(local.y) > halfV) return false;
        return !Physics.Linecast(cam.position, chest, 1 << 8, QueryTriggerInteraction.Ignore);
    }

    // 凝视者: cannot move while the player is looking at it.
    void ActGazer(Enemy e, Vector3 player, bool inCar, float dt)
    {
        bool watched = IsWatched(e);
        if (e.pose) e.pose.frozen = watched;
        if (watched)
        {
            e.winding = false;
            return;
        }
        if (Melee(e, player, 1.55f, 15, .34f, 1.35f, inCar)) return;
        FaceMove(e, player - e.pos, 7.7f, dt, 1.2f);
    }

    void Submerge(Enemy e)
    {
        e.submerged = true;
        e.rushEnd = -1;
        var col = e.body.GetComponent<CapsuleCollider>();
        if (col) col.enabled = false;
        e.body.position = new Vector3(e.pos.x, -60f, e.pos.z);
    }

    // 地穴蠕虫: feels vehicle vibration through sand; rock outcrops and a parked car are safe.
    void ActBurrower(Enemy e, Vector3 player, bool inCar, float dt)
    {
        DriveSim sim = g.GetComponent<DriveSim>();
        if (e.submerged)
        {
            bool driving = g.driving || g.inside;
            bool refuge = WorldPlan.OnRock(g.car.position);
            bool sand = WorldPlan.IsSand(g.car.position);
            bool hears = Flat(e.pos,g.car.position)<44 && driving && sand && !refuge && Mathf.Abs(sim.Speed) > 3.2f && !WorldPlan.IsSafe(g.car.position);
            if (refuge && hearing(e) && Time.time > refugeHintAt)
            {
                refugeHintAt = Time.time + 4f;
                g.Notice("岩石地带 · 地穴蠕虫无法感知车辆震动");
            }
            if (hears)
            {
                e.target = g.car.position;
                e.alertUntil = Time.time + 2.4f;
            }
            if (Time.time < e.alertUntil)
            {
                Vector3 to = e.target - e.pos; to.y = 0;
                float dist = to.magnitude;
                if (dist > .01f) e.charge = to / dist;
                e.pos += e.charge * 10.5f * dt;
                e.pos.y = Relief.Height(e.pos.x, e.pos.z);
                e.body.position = new Vector3(e.pos.x, -60f, e.pos.z);
                if (dist < 4f)
                {
                    // breach!
                    e.submerged = false;
                    e.stunUntil = Time.time + 2.0f;
                    e.alertUntil = Time.time + 2f; // surfaced window
                    var col = e.body.GetComponent<CapsuleCollider>();
                    if (col) { col.enabled = true; }
                    e.body.position = e.pos;
                    Vector3 face = Flat(g.car.position, e.pos) > .1f ? g.car.position - e.pos : -e.body.forward;
                    face.y = 0;
                    if (face.sqrMagnitude > .01f) e.body.rotation = Quaternion.LookRotation(face.normalized);
                    Physics.SyncTransforms();
                    Ambience.Emit(Ambience.Sfx.Splash, e.pos, 1f, .7f);
                    Voice(e,1);
                    Burst(e.pos + Vector3.up * .3f, Vector3.up, 12, false);
                    g.Notice(driving ? "地穴蠕虫破土而出！驶上岩石地带或停车" : "地穴蠕虫扑了出来！");
                    if (Flat(e.pos,player)<3.6f && collision.ClearPath(e.pos,player))
                    {
                        if (driving) { g.armor = Mathf.Max(0, g.armor - 11); if (g.Cond) g.Cond.StrikePanel(e.pos,14,true); }
                        else g.Injure(16,e.pos);
                    }
                }
            }
            else if (Time.time >= e.nextWander)
            {
                e.nextWander = Time.time + Random.Range(2.5f, 5f);
                float a = Random.Range(0f, Mathf.PI * 2f);
                e.charge = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(3f, 7f);
            }
            else
            {
                Vector3 to = e.home - e.pos; to.y = 0;
                if (to.magnitude > 12f) e.charge = Vector3.Lerp(e.charge, -to.normalized * 3f, dt * 2);
                e.pos += e.charge * dt;
                e.pos.y = Relief.Height(e.pos.x, e.pos.z);
                e.body.position = new Vector3(e.pos.x, -60f, e.pos.z);
            }
            return;
        }
        // surfaced: vulnerable window
        if (e.predator) e.predator.Pose(0f, 0f);
        if (Time.time > e.stunUntil)
        {
            Vector3 away = g.car.position - e.pos; away.y = 0;
            if (away.sqrMagnitude < .01f) away = Random.insideUnitSphere;
            e.pos += away.normalized * -3f; // slip back down in place
            e.pos = Relief.Ground(e.pos);
            Submerge(e);
            e.nextWander = Time.time + Random.Range(3f, 6f);
        }
    }

    static bool hearing(Enemy e) => e.submerged && e.alertUntil > 0;

    // 铁甲巨兽: frontal armour shrugs off damage; charges in a straight line and flips cars.
    void ActBehemoth(Enemy e, Vector3 player, bool inCar, float dt)
    {
        DriveSim sim = g.GetComponent<DriveSim>();
        if (e.stunUntil > Time.time)
        {
            if (e.predator) e.predator.Pose(Time.time - e.attack, 0f);
            return;
        }
        if (e.rushEnd > Time.time)
        {
            // straight-line charge
            Vector3 before = e.pos;
            Vector3 step = e.charge * 10.5f * dt;
            collision.Walk(e.body, step);
            e.pos = e.body.position;
            Physics.SyncTransforms();
            if (e.predator) e.predator.Pose(Time.time - e.attack, 1f);
            if (inCar)
            {
                Vector3 nearest = collision.NearestCarPoint(e.pos);
                if (Flat(e.pos, nearest) < 1.35f && collision.ClearPath(e.pos,player))
                {
                    float side = Vector3.Dot(g.car.position - e.pos, g.car.right) >= 0 ? 1f : -1f;
                    float speedBefore = sim.Speed;
                    g.armor = Mathf.Max(0, g.armor - (g.spikes ? 15 : 22));
                    if (g.Cond) g.Cond.StrikePanel(e.pos,22,false);
                    sim.Knock(-Mathf.Abs(speedBefore) * .35f - 4f, side * 6f);
                    Burst(g.car.position + g.car.up * 1.3f + g.car.right * side * 1.3f, Vector3.up, 10, false);
                    Ambience.Instance?.Play(Ambience.Sfx.Crash, 1f, .7f);
                    g.Notice("铁甲巨兽撞上车辆 · 装甲 −" + (g.spikes ? 15 : 22) + "，稳住方向！");
                    if (Mathf.Abs(speedBefore) > 13f && Random.value < .4f) sim.Flip("铁甲巨兽把车撞翻");
                    e.rushEnd = 0;e.windTime=0;
                    e.stunUntil = Time.time + 1.7f;
                    e.attack = Time.time;
                    return;
                }
            }
            else if (Flat(e.pos, player) < 1.55f && collision.ClearPath(e.pos,player))
            {
                hurtUntil = Time.time + .8f;
                g.Injure(30,e.pos);
                e.rushEnd = 0;e.windTime=0;
                e.stunUntil = Time.time + 1.5f;
                e.attack = Time.time;
                g.Notice("被铁甲巨兽撞飞！");
                return;
            }
            if (Time.time > e.rushEnd || Flat(before, e.pos) < .001f)
            {
                e.rushEnd = 0;e.windTime=0;
                e.stunUntil = Time.time + 1.5f;
                e.attack = Time.time;
            }
            return;
        }
        float d = Flat(e.pos, player);
        bool los = collision.ClearPath(e.pos, inCar ? g.car.position : g.person.position);
        if (e.screaming)
        {
            Vector3 look = e.memory - e.pos; look.y = 0;
            if (look.sqrMagnitude > .01f) e.body.rotation = Quaternion.RotateTowards(e.body.rotation, Quaternion.LookRotation(look), dt * 90);
            if (e.predator) e.predator.Pose(Time.time - e.attack, 0f);
            if (Time.time - e.attack > .8f)
            {
                e.screaming = false;
                e.rushEnd = Time.time + .9f;
                e.charge = look.sqrMagnitude > .01f ? look.normalized : e.body.forward;
                Voice(e,1);
                if (behemothChargeAt < Time.time) { behemothChargeAt = Time.time + 2.5f; g.Notice("铁甲巨兽蓄力冲撞 · 横向避开，绕到背后"); }
            }
            return;
        }
        if (Time.time >= e.nextRush && d > 4.5f && d < 19f && los && !WorldPlan.IsSafe(player))
        {
            e.screaming = true;
            e.windTime=.8f;e.returnTime=.24f;
            e.attack = Time.time;
            e.nextRush = Time.time + Random.Range(5.5f, 7.5f);
            e.winding = false;
            return;
        }
        if (Melee(e, player, 2.7f, 24, .34f, 2.2f, inCar))
        {
            if (e.predator) e.predator.Pose(Time.time - e.attack, Mathf.Sin(Mathf.Clamp01((Time.time - e.attack) / .5f) * Mathf.PI));
            return;
        }
        if (e.predator) e.predator.Pose(Time.time - e.attack, 0f);
        FaceMove(e, player - e.pos, 3.6f, dt, 2.2f, 110f);
    }

    // 夜行者: sleeps through the day, hunts in packs after dark.
    void ActNightstalker(Enemy e, Vector3 player, bool inCar, bool indoors, float dt)
    {
        bool night = DayNight.Instance && DayNight.Instance.Night > .45f;
        if (!night && !e.revealed)
        {
            if (e.pose) { e.pose.dormant = true; e.pose.frozen = true; }
            return;
        }
        if (e.pose) { e.pose.dormant = false; e.pose.frozen = false; }
        DriveSim sim = g.GetComponent<DriveSim>();
        float d = Flat(e.pos, player);
        if (indoors && !e.revealed && sim.NoiseLevel < 7f)
        {
            // It can smell something inside but cannot reach the player: circles at a distance.
            if (d > 6.5f) FaceMove(e, player - e.pos, 4.6f, dt, 6.2f);
            return;
        }
        if (Melee(e, player, 1.4f, 9, .25f, 1.05f, inCar)) return;
        FaceMove(e, player - e.pos, 8.0f, dt, 1.15f);
    }

    // ------------------------------------------------------------------ damage
    public void ResolveRams(float speed)
    {
        foreach (var e in enemies)
        {
            if (e.died >= 0 || e.clinging || e.submerged) continue;
            if ((e.pos - g.car.position).sqrMagnitude > 36) continue;
            if ((e.pos - collision.NearestCarPoint(e.pos)).sqrMagnitude > .17f) continue;
            if (e.breed == Breed.Behemoth)
            {
                g.armor = Mathf.Max(0, g.armor - (g.spikes ? 5 : 9));
                Hit(e, 26 + (g.spikes ? 18 : 0), g.car.position, 7);
                continue;
            }
            if (Mathf.Abs(speed) < (g.spikes ? 3 : 7) && collision.PushFromCar(e.body))
            {
                e.pos = e.body.position;
                continue;
            }
            if (!g.spikes) g.armor = Mathf.Max(0, g.armor - 2);
            Hit(e, 200, g.car.position, 18);
        }
    }

    public void Hit(Enemy e, float damage, Vector3 source, float force)
    {
        if (e.died >= 0) return;
        if (e.breed == Breed.Burrower && e.submerged) return;
        bool plated=false;
        if (e.breed == Breed.Behemoth)
        {
            Vector3 toSource = source - e.pos; toSource.y = 0;
            Vector3 facing = Vector3.ProjectOnPlane(e.body.forward, Vector3.up).normalized;
            if (toSource.sqrMagnitude > .01f && Vector3.Dot(toSource.normalized, facing) > .2f)
            {
                plated=true;
                damage *= .12f;
                if (Time.time > behemothHintAt)
                {
                    behemothHintAt = Time.time + 2.2f;
                    g.Notice("正面装甲弹开 · 绕到背后攻击");
                }
                Burst(e.pos + Vector3.up * 1.2f + facing * .5f, facing, 5, false);
            }
            else damage *= 1.3f;
        }
        if (e.breed == Breed.Nightstalker && e.dormant)
        {
            e.revealed = true; e.dormant = false;
            if (e.pose) { e.pose.dormant = false; e.pose.frozen = false; }
        }
        if (e.breed == Breed.Mimic && !e.revealed)
        {
            Reveal(e);
            e.nextAttack=Time.time+.48f;
            e.attack = Time.time;
        }
        Vector3 dir = e.pos - source; dir.y = 0;
        if (dir.sqrMagnitude < .001f) dir = e.body.forward;
        dir.Normalize();
        float resist = e.breed == Breed.Behemoth ? .12f : e.breed == Breed.Burrower ? .35f : 1f;
        e.impulse = dir * force * resist;
        e.rushEnd = -1; e.screaming = false;
        e.stagger=Time.time;
        e.windTime=0;
        if(e.pose && e.winding)e.pose.enemySwing=-10;
        e.health -= Mathf.RoundToInt(damage);
        if(!e.submerged && !e.clinging)
        {
            e.memory=Relief.Ground(e.pos-dir*5);
            e.searchEnd=Time.time+5;
        }
        e.winding = false;
        if (e.pose) e.pose.stagger = Time.time;
        if(!plated && damage>=.5f)g.effects.Wound(e.chest,dir,false);
        if (e.health > 0) return;
        Voice(e,2);
        e.died = Time.time;
        if(e.den!=0)vacancies[e.den]=Time.time+300;
        e.submerged = false;
        if (e.pose) e.pose.enabled = false;
        var col = e.body.GetComponent<CapsuleCollider>();
        if (col) col.enabled = false;
        e.start = e.body.rotation;
        e.end = e.predator ? e.start * Quaternion.Euler(0, 0, 90) : Quaternion.AngleAxis(92, Vector3.Cross(Vector3.up, dir)) * e.start;
        if (e.breed == Breed.Behemoth) g.Notice("铁甲巨兽倒下了");
    }

    void Fall(Enemy e, float dt)
    {
        float age = Time.time - e.died;
        if (age > .9f) return;
        float t = Mathf.SmoothStep(0, 1, age / .64f);
        e.body.rotation = Quaternion.Slerp(e.start, e.end, t);
        Vector3 location = e.pos + e.impulse * dt;
        location.y = UpperRooms.Floor(location).y + t * (e.breed == Breed.Behemoth ? .52f : e.breed == Breed.Burrower ? .21f : .14f);
        if (Physics.Linecast(e.pos + Vector3.up * .3f + Vector3.up * .01f, location + Vector3.up * .3f, 1 << 8)) e.impulse = Vector3.zero;
        else e.body.position = location;
        e.impulse *= Mathf.Exp(-6 * dt);
    }

    // ------------------------------------------------------------------ player attacks
    // The truck uses a solid box for driving. Test the actual firing openings
    // in chassis space before omitting that enclosing box from a cabin shot.
    bool CabinBlocked(Vector3 start,Vector3 ray,out Vector3 contact,out Vector3 normal)
    {
        contact=start;normal=-ray;
        if(!g.driving&&!g.inside)return false;
        var frame=g.car.GetComponent<VehicleMotion>().BodyFrame;
        var p=frame.InverseTransformPoint(start);
        var d=frame.InverseTransformDirection(ray.normalized);
        float t=float.PositiveInfinity;
        Vector3 face=Vector3.zero;
        void Plane(float from,float slope,float low,float high,Vector3 axis){
            if(Mathf.Abs(slope)<.0001f)return;
            float dist=((slope>0?high:low)-from)/slope;
            if(dist>=0&&dist<t){t=dist;face=axis*Mathf.Sign(slope);}
        }
        Plane(p.x,d.x,-1.26f,1.26f,Vector3.right);
        Plane(p.y,d.y,1,3.04f,Vector3.up);
        Plane(p.z,d.z,-3.93f,3.36f,Vector3.forward);
        if(float.IsInfinity(t))return false;
        var q=p+d*t;
        contact=frame.TransformPoint(q);normal=frame.TransformDirection(-face);
        if(face.z>.5f && Mathf.Abs(q.x)<1.15f && q.y>1.99f && q.y<2.76f)return false;
        if(Mathf.Abs(face.x)>.5f && q.z>1.98f && q.z<3.15f && q.y>1.96f && q.y<2.73f)return false;
        if(face.x>.5f && g.Cond.SideOpen && Mathf.Abs(q.z+.177f)<.53f)return false;
        if(face.z<-.5f && g.Cond.RearOpen && Mathf.Abs(q.x)<1.14f)return false;
        return true;
    }
    Enemy Pick(Vector3 source, Vector3 forward, float range, bool automatic)
    {
        Enemy best = null;
        float score = float.MaxValue;
        foreach (var e in enemies)
        {
            if (e.died >= 0 || e.submerged) continue;
            Vector3 chest = e.chest;
            Vector3 aim = chest - source;
            float alignment = Vector3.Dot(forward, aim.normalized);
            if (aim.magnitude > range || (!automatic && alignment < .58f)) continue;
            if(!automatic && range>10 && alignment<Mathf.Lerp(.973f,.996f,g.rounds.aim))continue;
            float cost = automatic ? aim.magnitude : aim.magnitude + range * (range>10?12:1) * (1 - alignment);
            if (cost >= score || Physics.Linecast(source, chest, RoadCollision.ShotMask(automatic||g.inside||g.driving)|(1<<14))) continue;
            if(!automatic && CabinBlocked(source,aim,out _,out _))continue;
            best = e;
            score = cost;
        }
        return best;
    }

    float contactAt=-1;
    string strikingWith;
    AudioClip swish,thud;
    void Contact(){
        if(contactAt<0)return;
        if(g.driving || g.inside || g.HoldingNozzle || g.Carrying || g.hp<=0 || g.weapon!=strikingWith){contactAt=-1;return;}
        if(Time.time<contactAt)return;
        contactAt=-1;
        bool blade=strikingWith=="刀";
        var start=g.person.position+Vector3.up*(g.crouching?.86f:1.17f);
        var forward=g.view.transform.forward;
        var target=Pick(start,forward,blade?2.21f:1.65f,false);
        if(target==null)return;
        Hit(target,blade?56:29,start,6);
        if(!thud)thud=Resources.Load<AudioClip>("StrikeContact");
        if(thud)AudioSource.PlayClipAtPoint(thud,g.view.transform.position,.48f);
    }
    void PlayerAttack()
    {
        Contact();
        if(Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F) || g.inside&&g.GetComponent<MobileBase>().IsOpen)return;
        if ((g.driving || g.inside) && !g.Armed || g.HoldingNozzle || g.Carrying || Time.time - LastAttackTime < (g.weapon=="步枪"?.112f:g.weapon=="霰弹枪"?.87f:.43f)) return;
        if(g.Armed && g.rounds.Count(g.weapon)==0 && g.ammo>0)g.rounds.Begin(g);
        if (!Input.GetMouseButton(0)) return;
        Attack();
    }

    void Attack()
    {
        bool gun = g.Armed;
        bool blade = g.weapon == "刀";
        if (gun && !g.rounds.Spend(g))return;
        LastAttackTime = Time.time;
        if(!gun){
            strikingWith=g.weapon;
            contactAt=Time.time+(blade?.145f:.16f);
            g.GetComponent<DriveSim>().MakeNoise(blade?4.2f:2.6f);
            if(!swish)swish=Resources.Load<AudioClip>("StrikeAir");
            if(swish)AudioSource.PlayClipAtPoint(swish,g.view.transform.position,blade?.41f:.17f);
            return;
        }
        Vector3 start = g.person.position + Vector3.up * 1.31f;
        Vector3 forward = g.Heading * Vector3.forward;
        if(gun){
            start=g.firstPerson||g.inside?g.view.transform.position:g.driving?
                g.car.GetComponent<VehicleMotion>().BodyFrame.TransformPoint(-.58f,2.28f,2.38f):
                g.person.position+Vector3.up*(g.crouching?.93f:1.42f);
            forward=g.view.transform.forward;
            if(g.driving&&!g.firstPerson){
                var eye=g.view.transform;
                var mark=Physics.Raycast(eye.position,forward,out var hit,85,(1<<8)|(1<<14)|(1<<9))?hit.point:eye.position+forward*85;
                forward=(mark-start).normalized;
            }
        }
        var victim = Pick(start, forward, gun ? (g.weapon=="步枪"?58:g.weapon=="霰弹枪"?21:34) : blade ? 2.35f : 1.8f, false);
        if (gun)
        {
            var view=g.GetComponent<DriverView>();
            var camera=g.view.transform;
            bool aboard=g.driving||g.inside;
            int mask=RoadCollision.ShotMask(aboard)|(1<<14)|(1<<9);
            Vector3 origin=aboard?start:camera.position;
            Vector3 end=origin+forward*68;
            if(victim!=null)end=victim.chest;
            else if(Physics.Raycast(origin,forward,out var aimPoint,68,mask))end=aimPoint.point;
            var muzzle=view.Muzzle.position;
            if(Vector3.Dot(muzzle-start,forward)<0 || (muzzle-start).sqrMagnitude>2)muzzle=start+forward*.48f;
            if(aboard && CabinBlocked(start,end-start,out var pane,out var inward)){
                var firePoint=Vector3.Lerp(start,pane,.18f);
                view.Fire(forward);
                g.effects.Impact(pane,inward,true);
                g.effects.Report(firePoint,pane,false,false);
                g.GetComponent<DriveSim>().MakeNoise(38);
                return;
            }
            if(Physics.Linecast(start,muzzle,out var obstructed,mask))
            {
                victim=null;
                end=obstructed.point;
                muzzle=start;
                g.effects.Impact(end,obstructed.normal,obstructed.collider.gameObject.layer==11);
            }
            else if(Physics.Linecast(muzzle,end+forward*.023f,out var wall,mask))
            {
                victim=null;end=wall.point;
                g.effects.Impact(end,wall.normal,wall.collider.gameObject.layer==11);
            }
            var aim=(end-muzzle).normalized;
            if(g.weapon=="霰弹枪")
            {
                foreach(var e in enemies)
                {
                    if(e==victim || e.died>=0 || e.submerged)continue;
                    var path=e.chest-muzzle;
                    if(path.magnitude>18 || Vector3.Dot(path.normalized,aim)<.974f || Physics.Linecast(muzzle,e.chest,mask)
                       || CabinBlocked(start,e.chest-start,out _,out _))continue;
                    Hit(e,Mathf.Lerp(80,16,path.magnitude/18),muzzle,8);
                }
            }
            view.Fire(aim);
            g.effects.Report(muzzle,end,false,victim!=null);
            g.GetComponent<DriveSim>().MakeNoise(38f);
            if (!g.firstPerson && !aboard) g.person.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(aim, Vector3.up));
        }
        if(victim!=null)Hit(victim,g.weapon=="霰弹枪"?Mathf.Lerp(156,40,Flat(start,victim.pos)/21):g.weapon=="步枪"?43:83,start,10);
    }

    void Turret(RoofUnit unit,bool flame,float dt)
    {
        if(!unit.body || !unit.root.gameObject.activeInHierarchy)return;
        var start=unit.body.position;
        float reach=flame?12:36;
        bool ready=!WorldPlan.IsSafe(start) && (flame?g.fuel>=.18f:g.ammo>0);
        Enemy target=null;
        float score=float.MaxValue;
        var frame=unit.root.parent;
        if(ready)foreach(var e in enemies)
        {
            if(e.died>=0 || e.submerged || WorldPlan.IsSafe(e.pos))continue;
            var path=e.chest-start;
            float d=path.magnitude;
            if(d>reach || d<1.2f || Physics.Linecast(start,e.chest,(1<<8)|(1<<14)))continue;
            var local=frame.InverseTransformDirection(path.normalized);
            if(local.y<-.78f)continue;
            // Check the roof edge and the other mount before selecting a firing lane.
            var ray=new Ray(frame.InverseTransformPoint(start),local);
            if(new Bounds(new Vector3(0,1.6f,-1.51f),new Vector3(2.59f,3.2f,4.68f)).IntersectRay(ray,out float u) && u<d)continue;
            if(new Bounds(new Vector3(0,1.47f,2.15f),new Vector3(2.49f,2.94f,2.64f)).IntersectRay(ray,out u) && u<d)continue;
            var other=flame?g.rotary:g.flamer;
            if(other.root.gameObject.activeInHierarchy && other.body &&
                (Vector3.Cross(other.body.position-start,path.normalized).sqrMagnitude<.2f) &&
                Vector3.Dot(other.body.position-start,path)>0)continue;
            float cost=d+(flame?0:g.hasFlame && d<12?16:0);
            if(cost>=score)continue;
            target=e;score=cost;
        }
        if(!unit.Track(target?.chest,dt) || target==null || Time.time<unit.next)return;
        var muzzle=unit.muzzle.position;
        if(Physics.Linecast(muzzle,target.chest,(1<<8)|(1<<14)))return;
        unit.next=Time.time+(flame?.085f:.115f);
        g.GetComponent<DriveSim>().MakeNoise(flame?19:44);
        if(flame)
        {
            g.fuel=Mathf.Max(0,g.fuel-.18f);
            g.effects.Stream(muzzle,target.chest);
            foreach(var e in enemies)
            {
                var delta=e.chest-start;
                if(e.died>=0 || e.submerged || delta.magnitude>reach || WorldPlan.IsSafe(e.pos))continue;
                if(Vector3.Dot(unit.Direction,delta.normalized)>.945f && !Physics.Linecast(start,e.chest,(1<<8)|(1<<14)))
                    Hit(e,18,start,3.2f);
            }
        }
        else
        {
            g.ammo--;
            g.effects.Report(muzzle,target.chest,true,true);
            Hit(target,40,start,7);
        }
    }

    void Burst(Vector3 origin,Vector3 direction,int count,bool flame)
    {
        g.effects.Impact(origin,direction,count==5 || count==10);
    }
}
