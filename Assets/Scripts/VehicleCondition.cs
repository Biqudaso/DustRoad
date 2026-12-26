using System.Collections.Generic;
using UnityEngine;

// Everything that can wear down, fall off or be opened on the truck:
// hinged cab doors with mirrors, sliding cargo door, roller shutter, engine hatch,
// wipers, brake/reverse lamps, exhaust, per-wheel tires, engine wear and mesh dents.
public sealed class VehicleCondition : MonoBehaviour
{
    public float engineHp = 100f;
    public readonly float[] tireHp = { 100f, 100f, 100f, 100f }; // FL FR RL RR
    public readonly bool[] burst = new bool[4];
    public bool RearOpen => rearT>=.95f;
    public bool SideOpen => boxT>=.95f;
    bool sideRequest,rearRequest;
    public int DoorAtPlayer()
    {
        if(game.driving || game.HoldingNozzle)return 0;
        var p=transform.InverseTransformPoint(game.person.position);
        if(p.z < -2.12f && p.z > -5.85f && Mathf.Abs(p.x)<1.65f)return 2;
        if(p.x>-.45f && p.x<3.24f && Mathf.Abs(p.z+.17f)<1.27f)return 1;
        return 0;
    }
    public bool TryDoor()
    {
        int door=DoorAtPlayer();
        if(door==0)return false;
        bool rear=door==2;
        var p=transform.InverseTransformPoint(game.person.position);
        bool occupied=game.inside && (rear?p.z < -3.38f && rearRequest:p.x>.86f && sideRequest);
        if(occupied) game.Notice("请先离开门槛");
        else
        {
            var contact=rear?new Vector3(.12f,1.35f,-3.90f):new Vector3(1.43f,2.04f,.20f);
            game.person.GetComponent<RoadMotion>().Reach(motion.BodyFrame.TransformPoint(contact));
            if(rear)rearRequest=!rearRequest;
            else sideRequest=!sideRequest;
            Ambience.Instance?.Play(Ambience.Sfx.Door,.42f,rear?.8f:1.08f);
            sim.MakeNoise(7);
        }
        return true;
    }
    readonly Material[] lenses = new Material[2], blinkers = new Material[2];
    int turnSide;
    float blinkAge, signalHold;
    public float HeadlightFactor(float side)
    {
        float cutoff = side < 0 ? 21f : 7f;
        return Mathf.InverseLerp(cutoff, cutoff + 24f, engineHp);
    }
    void UpdateSignals(float dt)
    {
        int demand = game.driving && Mathf.Abs(sim.Steering) > .48f ? (sim.Steering < 0 ? -1 : 1) : 0;
        if (demand != 0){
            if (turnSide != demand) blinkAge = 0;
            turnSide = demand;
            signalHold = .65f;
        } else if ((signalHold -= dt) <= 0 || !game.driving) turnSide = 0;
        blinkAge += dt;
        for(int i=0;i<2;i++)
            blinkers[i].SetFloat("_Light", turnSide == i*2-1 && blinkAge % .76f < .38f ? 4f : 0f);
    }
    public void SetBeams(bool on,bool high) { for(int i=0;i<2;i++) if(lenses[i]) lenses[i].SetFloat("_Light",on?(high?4f:2.2f)*HeadlightFactor(i*2-1):0); }
    Transform serviceHinge,driverBelt,riderBelt,speedNeedle,fuelNeedle;
    readonly Transform[] bumperEnds=new Transform[2];
    float hatchAngle;
    public bool AtHood {
        get {
            if(game.driving || game.inside || !sim.Parked) return false;
            var p=transform.InverseTransformPoint(game.person.position);
            return Mathf.Abs(p.x)<1.25f && p.z>3.25f && p.z<5.65f;
        }
    }
    public bool spareUsed;
    public bool NeedsRoadsideSpare(){
        int wheel=NearbyWheel();
        return wheel>=0 && burst[wheel] && !spareUsed;
    }
    public void FitSpare(){
        if(!NeedsRoadsideSpare())return;
        PatchWheel(NearbyWheel());
        spareUsed=true;
        game.Notice("已更换备用轮胎 · 可前往改装店补充备胎");
        Ambience.Instance?.Play(Ambience.Sfx.Door,.28f,.72f);
    }
    public int NearbyWheel(){
        if(game.driving || game.inside || !sim.Parked) return -1;
        var p=transform.InverseTransformPoint(game.person.position);
        if(Mathf.Abs(p.x)<.85f || Mathf.Abs(p.x)>2.8f || Mathf.Abs(Mathf.Abs(p.z)-2.47f)>1.03f) return -1;
        return (p.x<0?0:1)+(p.z<0?2:0);
    }
    public void ToggleHood(){
        game.person.GetComponent<RoadMotion>().Reach(motion.BodyFrame.TransformPoint(0,1.45f,3.92f));
        HoodOpen=!HoodOpen;
        game.Notice(HoodOpen?"检修盖已打开 · 拿损坏引擎按 E 更换零件":"检修盖已合上");
        Ambience.Instance?.Play(Ambience.Sfx.Door,.3f,1.18f);
    }
    public bool HoodOpen { get; private set; }
    public bool Braking { get; private set; }
    public bool Reversing { get; private set; }

    public int BurstCount { get { int n = 0; foreach (bool b in burst) if (b) n++; return n; } }
    public float EngineFactor => engineHp<=0?0:Mathf.Lerp(.42f, 1f, Mathf.Clamp01(engineHp / 100f));
    public float SteerFactor => Mathf.Lerp(.74f, 1f, Mathf.Clamp01(engineHp / 100f));
    public float BurstSpeedFactor => BurstCount == 0 ? 1f : BurstCount == 1 ? .68f : BurstCount == 2 ? .48f : .36f;
    public float TireGripFactor => BurstCount == 0 ? 1f : BurstCount == 1 ? .8f : .62f;
    public bool EngineSmoking => engineHp < 42f;

    public float WheelPull
    {
        get
        {
            float p = 0;
            if (burst[0]) p -= 8.5f;
            if (burst[1]) p += 8.5f;
            if (burst[2]) p -= 5.5f;
            if (burst[3]) p += 5.5f;
            p += (tireHp[0] + tireHp[2] - tireHp[1] - tireHp[3]) * -.016f;
            return p;
        }
    }

    public string Summary
    {
        get
        {
            string tires = BurstCount == 0 ? "轮胎正常" : $"爆胎 {BurstCount}";
            return $"引擎 {(int)Mathf.Max(0, engineHp)}% · {tires}";
        }
    }

    // ------------------------------------------------------------------ setup
    RoadGame game;
    DriveSim sim;
    VehicleMotion motion;
    Transform boxDoor, wiperL, wiperR;
    readonly Transform[] shutter=new Transform[15];
    int wiperMode;
    void RollShutter()
    {
        // Each rigid slat follows the same quarter-circle track into the roof.
        const float radius=.19f;
        for(int i=0;i<shutter.Length;i++)
        {
            float run=(i+.5f)*.131f+Mathf.SmoothStep(0,2.09f,rearT)-1.84f;
            float turn=Mathf.Clamp(run/radius,0,Mathf.PI*.5f);
            float h=2.84f+Mathf.Min(0,run)+radius*Mathf.Sin(turn);
            float z=-3.894f+radius*(1-Mathf.Cos(turn))+Mathf.Max(0,run-radius*Mathf.PI*.5f);
            shutter[i].localPosition=new Vector3(0,h,z);
            shutter[i].localRotation=Quaternion.Euler(turn*Mathf.Rad2Deg,0,0);
        }
    }
    Material tailMat, reverseMat, smokeMat, exhaustMat, sparkMat, dustMat, glassMat, paintMat, trimMat;
    float boxT, rearT, wiperPhase;
    bool exhaustSide;
    float exhaustAt, noiseAt, dentAt, noticeAt, smokeAt;


    // mesh deformation
    Mesh bodyMesh;
    Vector3[] verts;

    sealed class Puff
    {
        public Transform t;
        public Vector3 vel;
        public float age, life, size, grow, gravity;
        public Material mat;
        public bool active;
    }
    readonly List<Puff> puffs = new List<Puff>();
    MeshRenderer puffRenderer;
    MaterialPropertyBlock block;
    Transform puffRoot;

    static Material Coach(string hex, float metallic, float gloss, float coat, float light = 0f)
    {
        var mat = new Material(Shader.Find("Road/Coachwork"));
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        mat.color = c;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", gloss);
        mat.SetFloat("_Coat", coat);
        mat.SetFloat("_Light", light);
        return mat;
    }

    static Material Flat(Color c, bool bright = false)
    {
        var mat = new Material(Shader.Find("Standard")) { color = c };
        mat.SetFloat("_Glossiness", bright ? .6f : .08f);
        if (bright)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * 2.4f);
        }
        return mat;
    }

    static Transform Part(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(obj.GetComponent<Collider>());
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj.transform;
    }

    public void Setup(RoadGame g, DriveSim drive, VehicleMotion visual)
    {
        game = g;
        sim = drive;
        motion = visual;
        paintMat = Coach("c4542e", .36f, .79f, 1f);
        trimMat = Coach("22262c", .09f, .22f, 0f);
        glassMat = new Material(Shader.Find("Road/Glass"));
        tailMat = Coach("e02a1e", .1f, .7f, 0f, 1.2f);
        reverseMat = Coach("e9e4d0", .1f, .7f, 0f, 0f);
        smokeMat = Flat(new Color(.13f, .13f, .14f));
        exhaustMat = Flat(new Color(.42f, .41f, .39f));
        dustMat = Flat(new Color(.62f, .58f, .5f));
        sparkMat = Flat(new Color(1f, .62f, .18f), true);

        BuildParts();
        CoachFinish.Bind(g.car);
        BuildPuffs();

        foreach (var mf in GetComponentsInChildren<MeshFilter>())
        {
            if (mf.transform==motion.BodyTransform && mf.sharedMesh && mf.sharedMesh.isReadable)
            {
                bodyMesh = mf.mesh;
                bodyMesh.MarkDynamic();
                verts = bodyMesh.vertices;
                RemoveParkedWipers();
                break;
            }
        }
    }

    // Suppress only the two baked, stationary blades in the local mesh copy.
    // Their triangles occupy a narrow strip outside the inclined windshield.
    void RemoveParkedWipers()
    {
        var frame=transform.worldToLocalMatrix*motion.BodyTransform.localToWorldMatrix;
        var baked=new bool[verts.Length];
        for(int i=0;i<verts.Length;i++)
        {
            var p=frame.MultiplyPoint3x4(verts[i]);
            baked[i]=Mathf.Abs(p.x)<1.01f && p.y>1.936f && p.y<2.044f && p.z>3.47f && p.z<3.57f;
        }
        var indices=new List<int>();
        for(int j=0;j<bodyMesh.subMeshCount;j++)
        {
            bodyMesh.GetTriangles(indices,j);
            int write=0;
            for(int i=0;i<indices.Count;i+=3)
            {
                if(baked[indices[i]] && baked[indices[i+1]] && baked[indices[i+2]])continue;
                indices[write++]=indices[i];
                indices[write++]=indices[i+1];
                indices[write++]=indices[i+2];
            }
            if(write==indices.Count)continue;
            indices.RemoveRange(write,indices.Count-write);
            bodyMesh.SetTriangles(indices,j,false);
        }
    }

    void BuildParts()
    {
        var parts = new GameObject("Truck fittings").transform;
        parts.SetParent(motion.BodyFrame,false);

        foreach(int sign in new[]{-1,1})
        {
            int i = sign<0 ? 0 : 1;
            var lamps=lenses[i]=Coach("fff3c5",.25f,.86f,0);
            var amber=blinkers[i]=Coach("db8534",.18f,.68f,0);
            Part("Front indicator",parts,new Vector3(sign*1.08f,1.46f,3.878f),new Vector3(.09f,.079f,.037f),amber);
            Part("Rear indicator",parts,new Vector3(sign*1.097f,.98f,-3.91f),new Vector3(.113f,.08f,.028f),amber);
            var lens=Part("Projector lens",parts,new Vector3(sign*.936f,1.46f,3.864f),new Vector3(.149f,.149f,.036f),lamps);
            var round=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lens.GetComponent<MeshFilter>().sharedMesh=round.GetComponent<MeshFilter>().sharedMesh;
            Destroy(round);
            Part("Brake",parts,new Vector3(sign*1.097f,.833f,-3.9f),new Vector3(.111f,.127f,.02f),tailMat);
            Part("Reverse",parts,new Vector3(sign*.959f,.833f,-3.9f),new Vector3(.111f,.127f,.02f),reverseMat);
        }
        var alloy=Coach("867d69",.76f,.48f,.1f);
        var ivory=Coach("a89e83",.26f,.58f,.45f);
        boxDoor=Part("Sliding freight door",parts,new Vector3(1.292f,2.08f,-.177f),new Vector3(.104f,2.13f,1.118f),ivory);
        Part("Kick plate",boxDoor,new Vector3(.51f,-.337f,0),new Vector3(.24f,.279f,.998f),paintMat);
        for(int i=-2;i<=2;i++)Part("Pressed rib",boxDoor,new Vector3(.51f,.178f,i*.196f),new Vector3(.2f,.595f,.024f),alloy);
        Part("Door pull",boxDoor,new Vector3(.86f,-.024f,.34f),new Vector3(.75f,.16f,.041f),trimMat);
        Part("Grab",boxDoor,new Vector3(-.8f,-.03f,.34f),new Vector3(.73f,.12f,.04f),trimMat);
        foreach(float y in new[]{1.016f,3.147f})Part("Slide rail",parts,new Vector3(1.42f,y,-.927f),new Vector3(.066f,.051f,2.92f),alloy);
        foreach(float side in new[]{-1f,1f})Part("Rear guide",parts,new Vector3(side*1.063f,1.98f,-3.891f),new Vector3(.048f,1.94f,.076f),alloy);
        for(int i=0;i<shutter.Length;i++)
            shutter[i]=Part("Steel slat",parts,Vector3.zero,new Vector3(2.1f,.132f,.064f),i%5==0?paintMat:trimMat);
        Part("Latch",shutter[0],new Vector3(0,0,-.78f),new Vector3(.19f,.62f,.78f),alloy);
        RollShutter();
        var winch=Instantiate(Resources.Load<GameObject>("Recovery"),parts,false);
        winch.transform.localRotation=Quaternion.Euler(0,180,0);
        var drum=Instantiate(Resources.Load<GameObject>("RecoveryDrum"),parts,false);
        drum.transform.localPosition=new Vector3(0,.83f,4.04f);
        var zinc=Coach("a8a999",.91f,.51f,.12f);
        var signal=Coach("e39732",.48f,.59f,.64f);
        foreach(var r in winch.GetComponentsInChildren<MeshRenderer>())
        {
            var skin=r.sharedMaterials;
            for(int k=0;k<skin.Length;k++)
                skin[k]=skin[k].name.StartsWith("Signal")?signal:skin[k].name.StartsWith("Zinc")?zinc:skin[k].name.StartsWith("Hose")?trimMat:alloy;
            r.sharedMaterials=skin;
        }
        Part("Tailpipe", parts, new Vector3(-.92f, .47f, -4.03f), new Vector3(.12f, .12f, .14f), trimMat);

        serviceHinge=new GameObject("Engine access hinge").transform;
        serviceHinge.SetParent(parts,false);
        serviceHinge.localPosition=new Vector3(0,1.73f,3.904f);
        Part("Service grille",serviceHinge,new Vector3(0,-.239f,.018f),new Vector3(1.40f,.47f,.053f),trimMat);
        for(int i=0;i<5;i++) Part("Grille louvre",serviceHinge,new Vector3(0,-.073f-i*.074f,.05f),new Vector3(1.32f,.026f,.025f),alloy);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            bumperEnds[i]=Part("Bumper end",parts,new Vector3(side*.78f,.89f,3.935f),new Vector3(.97f,.145f,.20f),alloy);
        }
        Transform Belt(float seat,int direction){
            var top=new Vector3(seat+direction*.21f,2.04f,2.41f);
            var low=new Vector3(seat-direction*.18f,1.56f,2.54f);
            var belt=Part("Three point restraint",parts,(top+low)*.5f,new Vector3(.06f,(top-low).magnitude,.018f),trimMat);
            belt.localRotation=Quaternion.FromToRotation(Vector3.up,(top-low).normalized);
            return belt;
        }
        driverBelt=Belt(-.58f,-1);
        riderBelt=Belt(.58f,1);
        Transform Dial(float x,string name){
            var pivot=new GameObject(name).transform;
            pivot.SetParent(parts,false);pivot.localPosition=new Vector3(x,1.975f,3.07f);
            Part("Instrument housing",pivot,Vector3.zero,new Vector3(.215f,.157f,.027f),trimMat);
            for(int i=0;i<9;i++){
                float a=Mathf.Lerp(-113,113,i/8f)*Mathf.Deg2Rad;
                Part("Graduation",pivot,new Vector3(Mathf.Sin(a)*.084f,Mathf.Cos(a)*.064f,-.019f),new Vector3(.008f,.009f,.008f),ivory);
            }
            var needle=new GameObject("Pointer").transform;needle.SetParent(pivot,false);
            Part("Needle",needle,new Vector3(0,.031f,-.028f),new Vector3(.007f,.062f,.007f),signal);
            return needle;
        }
        speedNeedle=Dial(-.69f,"Speedometer");
        fuelNeedle=Dial(-.46f,"Fuel");
        var slope=new GameObject("Glass plane").transform;
        slope.SetParent(parts,false);
        slope.localPosition=new Vector3(0,1.976f,3.509f);
        slope.localRotation=Quaternion.Euler(-19,0,0);
        wiperL=Wiper(slope,new Vector3(-.914f,0,0));
        wiperR=Wiper(slope,new Vector3(.172f,0,0));
    }

    Transform Wiper(Transform parent, Vector3 pos)
    {
        var pivot = new GameObject("Wiper").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pos;
        Part("Link",pivot,new Vector3(0,.187f,0),new Vector3(.026f,.374f,.022f),trimMat);
        Part("Carrier",pivot,new Vector3(0,.395f,-.016f),new Vector3(.033f,.495f,.023f),trimMat);
        Part("Rubber",pivot,new Vector3(0,.403f,-.035f),new Vector3(.018f,.614f,.018f),trimMat);
        return pivot;
    }

    void BuildPuffs()
    {
        puffRoot = new GameObject("Truck effects").transform;
        puffRoot.SetParent(transform, false);
        for (int i = 0; i < 46; i++)
        {
            var bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(bead.GetComponent<Collider>());
            bead.transform.SetParent(puffRoot, false);
            bead.SetActive(false);
            puffs.Add(new Puff { t = bead.transform });
        }
    }

    Puff SpawnPuff(Vector3 worldPos, Vector3 velocity, float life, float size, Material mat, float grow, float gravity)
    {
        Puff chosen = null;
        foreach (var p in puffs) if (!p.active) { chosen = p; break; }
        if (chosen == null) return null;
        chosen.active = true;
        chosen.age = 0;
        chosen.life = life;
        chosen.size = size;
        chosen.grow = grow;
        chosen.gravity = gravity;
        chosen.vel = velocity;
        chosen.mat = mat;
        chosen.t.position = worldPos;
        chosen.t.localScale = Vector3.one * size;
        chosen.t.GetComponent<Renderer>().sharedMaterial = mat;
        chosen.t.gameObject.SetActive(true);
        return chosen;
    }

    public void Sparks(Vector3 at, Vector3 normal, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 v = (normal * Random.Range(1.5f, 4f) + Random.insideUnitSphere * 2.6f) + Vector3.up * Random.Range(.5f, 2.2f);
            float life = Random.Range(.18f, .42f);
            SpawnPuff(at + Random.insideUnitSphere * .12f, v, life, Random.Range(.035f, .075f), sparkMat, -.5f, 9f);
        }
    }

    // --------------------------------------------------------------- damage API
    public void BlowTire(int index)
    {
        if (index < 0 || index > 3 || burst[index]) return;
        burst[index] = true;
        tireHp[index] = 0;
        if (motion) motion.SetBurst(index, true);
        game.Notice("轮胎爆裂 · 车辆跑偏，尽快减速");
        Ambience.Instance?.Play(Ambience.Sfx.Thud, .9f, .8f);
        Vector3 wp = transform.TransformPoint(index % 2 == 0 ? -1.05f : 1.05f, .4f, index < 2 ? 2.55f : -2.45f);
        Sparks(wp, Vector3.up, 8);
    }

    public bool PatchWheel()
    {
        int worst=0;
        for(int i=1;i<4;i++) if(tireHp[i]<tireHp[worst]) worst=i;
        return PatchWheel(worst);
    }
    public bool PatchWheel(int worst)
    {
        if(worst<0 || worst>=4 || tireHp[worst]>=100) return false;
        burst[worst]=false;
        tireHp[worst]=100;
        motion.SetBurst(worst,false);
        return true;
    }

    public void DamageTire(int index, float amount)
    {
        if (index < 0 || index > 3 || burst[index]) return;
        tireHp[index] = Mathf.Max(0, tireHp[index] - amount);
        if (tireHp[index] <= 0) BlowTire(index);
    }

    public void DamageEngine(float amount)
    {
        engineHp = Mathf.Max(0, engineHp - amount);
    }

    // Called by monsters and hazards that hurt the truck.
    public void Chew(float armorDamage, bool targetTire = false)
    {
        game.armor = Mathf.Max(0, game.armor - armorDamage);
        if (targetTire || Random.value < .25f) DamageTire(Random.Range(0, 4), Random.Range(10f, 22f));
        Sparks(transform.position + Vector3.up * 1.6f + Random.insideUnitSphere, Vector3.up, 3);
    }

    float sideLatchWear, rearLatchWear;
    public void StrikePanel(Vector3 attacker, float force, bool lowAttack)
    {
        Vector3 at=transform.InverseTransformPoint(attacker);
        float nearest=2.05f;
        int wheel=-1;
        for(int i=0;i<4;i++){
            Vector3 hub=new Vector3(i%2==0?-1.03f:1.03f,.5f,i<2?2.55f:-2.45f);
            float distance=Vector3.Distance(at,hub);
            if(distance<nearest){wheel=i;nearest=distance;}
        }
        if(wheel>=0 && (lowAttack || nearest<1.35f)){
            DamageTire(wheel,force*1.4f);
        }else if(at.z<-2.85f && !rearRequest){
            rearLatchWear+=force;
            if(rearLatchWear>=30){rearRequest=true;rearLatchWear=0;game.Notice("后门锁扣被撞开");}
        }else if(at.x>.55f && Mathf.Abs(at.z+.17f)<1.45f && !sideRequest){
            sideLatchWear+=force;
            if(sideLatchWear>=25){sideRequest=true;sideLatchWear=0;game.Notice("货厢侧门被撞开");}
        }
        Vector3 contact=transform.TransformPoint(new Vector3(Mathf.Clamp(at.x,-1.3f,1.3f),
            Mathf.Clamp(at.y+.6f,.5f,2.8f),Mathf.Clamp(at.z,-3.88f,3.85f)));
        Sparks(contact,Vector3.up,3);
    }

    public void Impact(Vector3 worldPoint, Vector3 worldNormal, float speed)
    {
        if (speed < 2.4f) return;
        float sev = speed - 2.4f;
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        float armorLoss = Mathf.Clamp(Mathf.Round(sev * .9f), 1f, 30f);
        game.armor = Mathf.Max(0, game.armor - armorLoss);
        bool front = local.z > 1.3f && Mathf.Abs(local.x) < 1.5f;
        float engineLoss = front ? Mathf.Min(34f, sev * 1.15f) : local.z < -1.6f ? Mathf.Min(14f, sev * .28f) : 0f;
        engineHp = Mathf.Max(0, engineHp - engineLoss);
        if(front && sev>3){
            int end=local.x<0?0:1;
            var bumper=bumperEnds[end];var pos=bumper.localPosition;
            pos.z=Mathf.Max(3.70f,pos.z-sev*.008f);
            bumper.localPosition=pos;
            bumper.localRotation=Quaternion.Euler(0,(end==0?-1:1)*(3.935f-pos.z)*55f,0);
        }
        bool tireLost = false;
        for (int i = 0; i < 4; i++)
        {
            Vector3 wheel = transform.TransformPoint(i % 2 == 0 ? -1.03f : 1.03f, .5f, i < 2 ? 2.55f : -2.45f);
            float d = Vector3.Distance(worldPoint, wheel);
            if (d > 1.2f + sev * .04f) continue;
            tireHp[i] = Mathf.Max(0, tireHp[i] - sev * (d < .7f ? 11f : 6f));
            if (tireHp[i] <= 0 && !burst[i]) { BlowTire(i); tireLost = true; }
        }
        Vector3 localNormal = transform.InverseTransformDirection(worldNormal);
        Dent(local, localNormal, sev);
        Sparks(worldPoint, worldNormal, Mathf.Clamp(4 + (int)sev, 4, 16));
        Ambience.Instance?.Play(Ambience.Sfx.Crash, Mathf.Clamp01(.25f + sev / 14f), Random.Range(.85f, 1.05f));
        if (Time.time > noticeAt)
        {
            noticeAt = Time.time + .7f;
            string msg = $"碰撞 · 装甲 −{armorLoss:0}";
            if (engineLoss > 4) msg += " · 引擎受损";
            if (tireLost) msg += " · 爆胎";
            game.Notice(msg);
        }
    }

    void Dent(Vector3 localPoint, Vector3 localNormal, float sev)
    {
        if (bodyMesh == null || Time.time < dentAt) return;
        dentAt = Time.time + .1f;
        float radius = Mathf.Clamp(.5f + sev * .04f, .55f, 1.4f);
        float depth = Mathf.Clamp(sev * .03f, .035f, .26f);
        var frame=transform.worldToLocalMatrix*motion.BodyTransform.localToWorldMatrix;
        Vector3 dir = frame.inverse.MultiplyVector(localNormal.normalized);
        float sq = radius * radius;
        int changed = 0;
        for (int i = 0; i < verts.Length; i++)
        {
            float d = (frame.MultiplyPoint3x4(verts[i]) - localPoint).sqrMagnitude;
            if (d >= sq) continue;
            float k = 1f - Mathf.Sqrt(d) / radius;
            verts[i] += dir * (depth * k * k);
            changed++;
        }
        if (changed == 0) return;
        bodyMesh.vertices = verts;
        bodyMesh.RecalculateNormals();
        bodyMesh.RecalculateBounds();
    }

    // ------------------------------------------------------------------ runtime
    void LateUpdate()
    {
        if(!wiperL)return;
        Shader.SetGlobalMatrix("_PaneSpace",wiperL.parent.worldToLocalMatrix);
        Shader.SetGlobalVector("_PaneState",new Vector4(Mathf.Clamp01((90-engineHp)/60f),Weather.RainAmount,wiperPhase,wiperPhase>0?1:0));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (game == null) return;
        if (Time.timeScale <= 0 || game.hp <= 0) return;

        if(game.driving){sideRequest=false;rearRequest=false;}
        boxT=Mathf.MoveTowards(boxT,sideRequest?1:0,dt*1.34f);
        boxDoor.localPosition=new Vector3(1.292f+.23f*Mathf.SmoothStep(0,1,boxT*4),2.08f,-.177f-1.25f*Mathf.SmoothStep(0,1,(boxT-.25f)/.75f));
        rearT=Mathf.MoveTowards(rearT,rearRequest?1:0,dt*1.14f);
        RollShutter();
        if(game.driving && Input.GetKeyDown(KeyCode.K))
        {
            wiperMode=(wiperMode+1)%3;
            game.Notice(wiperMode==1?"雨刷 · 常开":wiperMode==2?"雨刷 · 关闭":"雨刷 · 自动");
        }
        bool wiping=(wiperMode==1 || wiperMode==0 && Weather.RainAmount>.04f) && (game.driving || game.inside);
        if(wiping || wiperPhase>0)wiperPhase+=dt*(3.6f+Weather.RainAmount*3.65f);
        if(wiperPhase>=Mathf.PI*2)wiperPhase=wiping?wiperPhase%(Mathf.PI*2):0;
        float sweep=Mathf.Lerp(-85f,11f,.5f-.5f*Mathf.Cos(wiperPhase));
        wiperL.localRotation=wiperR.localRotation=Quaternion.Euler(0,0,sweep);

        if(game.driving)HoodOpen=false;
        hatchAngle=Mathf.MoveTowards(hatchAngle,HoodOpen?-95:0,dt*155);
        serviceHinge.localRotation=Quaternion.Euler(hatchAngle,0,0);
        driverBelt.gameObject.SetActive(game.driving);
        riderBelt.gameObject.SetActive(game.passenger=="aboard" || game.GetComponent<Journey>().RescuedAboard);
        speedNeedle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(113,-113,Mathf.Abs(sim.Speed)*3.6f/110f));
        fuelNeedle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(113,-113,game.fuel/game.Capacity));
        UpdateSignals(dt);
        // Brake and reverse lamps.
        int v = 0;
        if (game.driving)
        {
            v = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? -1 : 0;
        }
        Braking = game.driving && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.Space) || (v < 0 && sim.Speed > .5f));
        Reversing = game.driving && sim.Speed < -.4f;
        float lit = Braking ? 3.4f : (game.driving || (DayNight.Instance && DayNight.Instance.Night > .25f)) ? 1.15f : 0f;
        if (tailMat) tailMat.SetFloat("_Light", lit);
        if (reverseMat) reverseMat.SetFloat("_Light", Reversing ? 2.6f : 0f);

        for (int i = 0; i < 4; i++)
            if (burst[i] && motion) motion.SetBurst(i, true);

        float speed = Mathf.Abs(sim.Speed);
        bool engineOn = engineHp>0 && game.fuel > 0 && (game.driving || speed > .3f);
        // Exhaust.
        if (engineOn)
        {
            exhaustAt -= dt;
            if (exhaustAt <= 0)
            {
                float throttle = game.driving ? Mathf.Clamp01(v) : 0f;
                exhaustAt = Mathf.Lerp(.115f, .04f, throttle) * (EngineSmoking ? .6f : 1f) + Random.value * .02f;
                exhaustSide=!exhaustSide;
                var frame=motion.BodyFrame;
                Vector3 origin=game.engine?frame.TransformPoint(exhaustSide?1.414f:-1.414f,3.83f,.776f):frame.TransformPoint(-.92f,.47f,-4.06f);
                var direction=game.engine?new Vector3(0,1,-.47f):new Vector3(-.12f,.35f+throttle*.45f,-1f);
                Vector3 dir=frame.TransformDirection(direction)*(1.1f+throttle*1.4f);
                SpawnPuff(origin + Random.insideUnitSphere * .03f, dir + Random.insideUnitSphere * .25f,
                    EngineSmoking ? Random.Range(.8f, 1.2f) : Random.Range(.4f, .7f), EngineSmoking ? .14f : .075f,
                    EngineSmoking ? smokeMat : exhaustMat, EngineSmoking ? .9f : .55f, -.35f);
            }
            if (EngineSmoking)
            {
                smokeAt -= dt;
                if (smokeAt <= 0)
                {
                    smokeAt = Random.Range(.08f, .18f);
                    Vector3 origin = transform.TransformPoint(Random.Range(-.6f, .6f), 1.65f, 3.6f);
                    SpawnPuff(origin, transform.up * Random.Range(1.1f, 2f) + Random.insideUnitSphere * .3f, Random.Range(.9f, 1.4f),
                        Random.Range(.14f, .24f), smokeMat, .95f, -.15f);
                }
            }
        }
        // Tire smoke while drifting, sparks from bare rims.
        if (game.driving && sim.Drifting && speed > 4f)
        {
            for (int i = 2; i < 4; i++)
            {
                Vector3 wheel = transform.TransformPoint(i % 2 == 0 ? -1.05f : 1.05f, .1f, -2.5f);
                SpawnPuff(wheel + Random.insideUnitSphere * .14f, -transform.forward * speed * .18f + Vector3.up * Random.Range(.4f, 1f),
                    Random.Range(.5f, .9f), Random.Range(.16f, .26f), dustMat, 1.1f, -.1f);
            }
        }
        for (int i = 0; i < 4; i++)
        {
            if (!burst[i] || speed < 3f) continue;
            if (Random.value < dt * (4f + speed * .25f))
            {
                Vector3 wheel = transform.TransformPoint(i % 2 == 0 ? -1.05f : 1.05f, .12f, i < 2 ? 2.55f : -2.45f);
                Sparks(wheel, Vector3.up, 1);
            }
        }
        UpdatePuffs(dt);
    }

    void UpdatePuffs(float dt)
    {
        foreach (var p in puffs)
        {
            if (!p.active) continue;
            p.age += dt;
            if (p.age >= p.life)
            {
                p.active = false;
                p.t.gameObject.SetActive(false);
                continue;
            }
            p.vel.y -= p.gravity * dt;
            p.t.position += p.vel * dt;
            float k = p.age / p.life;
            float fade = 1f - Mathf.Clamp01((k - .6f) / .4f);
            float scale = p.size * (1f + p.grow * k) * fade;
            p.t.localScale = new Vector3(scale, scale, scale);
        }
    }

    void OnDestroy()
    {
        foreach(var m in lenses) if(m) Destroy(m);
        foreach(var m in blinkers) if(m) Destroy(m);
        if (paintMat) Destroy(paintMat);
        if (trimMat) Destroy(trimMat);
        if (glassMat) Destroy(glassMat);
        if (tailMat) Destroy(tailMat);
        if (reverseMat) Destroy(reverseMat);
        if (smokeMat) Destroy(smokeMat);
        if (exhaustMat) Destroy(exhaustMat);
        if (dustMat) Destroy(dustMat);
        if (sparkMat) Destroy(sparkMat);
    }
}


