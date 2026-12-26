using System.Collections.Generic;
using UnityEngine;

// The FBX files share a rest skeleton. Solve in world space to keep the
// feet level even when the pelvis tilts or the spine twists.
public sealed class RoadMotion : MonoBehaviour
{
    public bool infected;
    float reachStart=-10f;
    Vector3 reachPoint;
    public float ReachWeight => Mathf.Sin(Mathf.PI*Mathf.Clamp01((Time.time-reachStart)/.48f));
    public Vector3 ReachPoint=>reachPoint;
    public void Reach(Vector3 point){reachPoint=point;reachStart=Time.time;}
    public bool passengerSeat;
    public float passengerAlarm;
    public float Stride=>phase*2*Mathf.PI;
    public float Gait=>airborne||vaultPose>.01f?0:weight*Mathf.Lerp(.28f,1f,run);
    public RoadTrade trade;
    public DriveSim sim;
    public RoadGame game;
    public Transform gun, knife;
    public float enemySwing = -10;
    [System.NonSerialized] public Combat.Enemy opponent;
    float coil, extension, lead, howl;
    bool grab;
    Combat.Breed kind;

    void SampleAttack()
    {
        coil=extension=howl=0;
        lead=1;
        if(opponent==null || frozen)return;
        kind=opponent.breed;
        grab=kind==Combat.Breed.Listener || kind==Combat.Breed.Gazer || kind==Combat.Breed.Mimic;
        if(opponent.screaming)
        {
            float t=Time.time-opponent.attack;
            howl=Mathf.SmoothStep(0,1,t/.21f)*Mathf.SmoothStep(0,1,(1.05f-t)/.19f);
        }
        else if(opponent.winding || opponent.recover>Time.time)
        {
            lead=opponent.swingSide;
            opponent.AttackPose(out coil,out extension);
        }
        else if(Time.time-enemySwing<.56f && enemySwing>opponent.attack)
        {
            // Echo imitates the player's gesture out of range, without dealing damage.
            float t=Time.time-enemySwing;
            float drive=Mathf.SmoothStep(0,1,(t-.12f)/.15f);
            coil=Mathf.SmoothStep(0,1,t/.12f)*(1-drive);
            extension=drive*Mathf.SmoothStep(0,1,(.56f-t)/.29f);
        }
    }

    void Claw(float side,ref Vector3 target,ref float wrist)
    {
        if(howl>0)
        {
            target=Vector3.Lerp(target,new Vector3(.53f*side,1.63f,.16f),howl);
            wrist+=17*howl;
            return;
        }
        float blend=coil+extension;
        if(blend<.001f)return;
        Vector3 ready,contact;
        if(grab)
        {
            float y=kind==Combat.Breed.Gazer?1.73f:kind==Combat.Breed.Mimic?1.01f:1.36f;
            ready=new Vector3(.64f*side,y,.14f);
            contact=new Vector3(.125f*side,y*.47f+.64f,.94f);
        }
        else if(side!=lead)
        {
            ready=new Vector3(.18f*side,1.22f,.69f);
            contact=new Vector3(.55f*side,1.08f,-.08f);
        }
        else if(kind==Combat.Breed.Clown)
        {
            ready=new Vector3(.66f*side,1.39f,.02f);
            contact=new Vector3(-.23f*side,1.36f,.87f);
        }
        else if(kind==Combat.Breed.Nightstalker)
        {
            ready=new Vector3(.55f*side,.81f,.11f);
            contact=new Vector3(.04f*side,1.52f,.9f);
        }
        else
        {
            ready=new Vector3(.39f*side,kind==Combat.Breed.Climber?1.96f:1.74f,.12f);
            contact=new Vector3(-.06f*side,1.14f,.96f);
        }
        target=target*(1-blend)+ready*coil+contact*extension;
        wrist+=coil*14-extension*36;
    }
    public float stagger = -10;
    public bool mimic;
    public bool dormant, frozen;
    public Transform Skull => head;
    float crouchPose, limpPose, vaultPose;

    sealed class Limb
    {
        public Transform upper, lower, end;
        public float first, second;
        public Quaternion endRest;
    }

    readonly Dictionary<string,Transform> joints = new Dictionary<string,Transform>();
    readonly Dictionary<Transform,Quaternion> rest = new Dictionary<Transform,Quaternion>();
    readonly Limb[] arms = new Limb[2], legs = new Limb[2];
    Transform pelvis, spine, head;
    Vector3 pelvisRest, previous;
    Vector3 travel=Vector3.forward;
    float driverLook, landing;
    bool airborne;
    float phase, weight, run, load, cycle, bodyDrop, stoop;
    float clockOffset;
    BladeStroke stroke;
    bool cutting;
    Vector3 cargoCenter;
    float cargoGrip;

    Limb Chain(string prefix, string upper, string lower, string end)
    {
        var a = joints[prefix + upper];
        var b = joints[prefix + lower];
        var c = joints[prefix + end];
        foreach (var bone in new[] {a, b, c}) rest[bone] = bone.localRotation;
        return new Limb {
            upper = a, lower = b, end = c,
            first = Vector3.Distance(a.position, b.position),
            second = Vector3.Distance(b.position, c.position),
            endRest = Quaternion.Inverse(transform.rotation) * c.rotation
        };
    }

    void Awake()
    {
        foreach (var joint in GetComponentsInChildren<Transform>(true)) joints[joint.name] = joint;
        pelvis = joints["Pelvis"];
        spine = joints["Spine"];
        head = joints["Head"];
        pelvisRest = pelvis.localPosition;
        foreach (var joint in new[] {pelvis, spine, head}) rest[joint] = joint.localRotation;
        for (int i = 0; i < 2; i++)
        {
            string prefix = i == 0 ? "L_" : "R_";
            legs[i] = Chain(prefix, "Thigh", "Calf", "Boot");
            arms[i] = Chain(prefix, "Arm", "Fore", "Hand");
        }
        clockOffset = Mathf.Abs(transform.position.GetHashCode() % 17);
    }

    void OnEnable()
    {
        previous = transform.position;
        weight = run = load = 0;
    }

    void Pose(Limb limb, Vector3 goal, Vector3 pole, Quaternion angle)
    {
        Vector3 vector = transform.TransformPoint(goal) - limb.upper.position;
        Vector3 axis = vector.normalized;
        float length = Mathf.Clamp(vector.magnitude, .075f, limb.first + limb.second - .001f);
        float reach = (length * length + limb.first * limb.first - limb.second * limb.second) / (2 * length);
        float bend = Mathf.Sqrt(Mathf.Max(0, limb.first * limb.first - reach * reach));
        Vector3 normal = Vector3.ProjectOnPlane(transform.TransformDirection(pole), axis).normalized;
        Vector3 toJoint = axis * reach + normal * bend;
        limb.upper.rotation = Quaternion.FromToRotation(limb.lower.position - limb.upper.position, toJoint) * limb.upper.rotation;
        limb.lower.rotation = Quaternion.FromToRotation(limb.end.position - limb.lower.position,
            axis * length - toJoint) * limb.lower.rotation;
        limb.end.rotation = transform.rotation * angle * limb.endRest;
    }

    void Step(int index, float side)
    {
        float t = Mathf.Repeat(phase + .5f * index, 1);
        float support = Mathf.Lerp(.55f, .274f, run);
        float span = cycle * support;
        float swing = Mathf.Clamp01((t - support) / (1 - support));
        float lift = Mathf.Sin(Mathf.PI * swing);
        float stride = 1f - .58f * crouchPose;
        if (limpPose > .01f && index == 1) stride *= 1f - .62f * limpPose;
        float forward = t < support ? span * (.5f - t / support)
            : span * (Mathf.SmoothStep(0, 1, swing) - .5f) - .09f * Mathf.Sin(2 * Mathf.PI * swing);
        forward *= stride;
        float ankle = .104f + weight * lift * Mathf.Lerp(.115f, .285f, run) * (1f - .5f * crouchPose) * (limpPose > .01f && index == 1 ? 1f - .5f * limpPose : 1f);
        float toe = weight * lift * Mathf.Lerp(66, -16, swing) * (1f - crouchPose);
        var goal = new Vector3(side * (.109f + .05f * crouchPose), ankle, 0);
        goal += new Vector3(travel.x*.63f,0,travel.z)*forward*weight;
        var pole = new Vector3(side * .075f, 0, 1);
        var foot = Quaternion.Euler(toe, side * 4, 0);
        if(!game || (!game.inside && !sim.Airborne && !sim.Vaulting))
        {
            var point=transform.TransformPoint(goal);
            float rise=Relief.Height(point.x,point.z)-Relief.Height(transform.position.x,transform.position.z);
            goal.y+=Mathf.Clamp(rise,-.16f,.16f);
            var normal=transform.InverseTransformDirection(Relief.Normal(point));
            foot=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),1-lift)*foot;
        }
        if (vaultPose > .01f)
        {
            goal = Vector3.Lerp(goal, new Vector3(side * .13f, .4f + (index == 1 ? .16f : 0), .28f), vaultPose);
            pole = Vector3.Lerp(pole, new Vector3(side * .25f, 1, .35f), vaultPose);
            foot = Quaternion.Slerp(foot, Quaternion.Euler(40, 0, 0), vaultPose);
        }
        Pose(legs[index], goal, pole, foot);
    }

    void Reach(int index, float side, float rhythm, float time)
    {
        float pendulum = side * rhythm * weight * travel.z;
        var target = new Vector3(side * (.287f + .032f * weight),
            .925f + .18f * weight + .084f * pendulum, .095f + .11f * weight + .285f * pendulum);
        float wrist = 18 + 48 * weight;
        if (infected && (!mimic || coil+extension>0 || Time.time-enemySwing < .56f))
        {
            float lunge = Mathf.Sin(time * 6 + side * 2);
            target = new Vector3(side * .25f, 1.23f + lunge * .107f + side * .095f, .46f + .1f * pendulum);
            wrist = 72 + lunge * 18;
            Claw(side,ref target,ref wrist);
        }
        else if (game)
        {
            if(airborne && !game.HoldingNozzle && string.IsNullOrEmpty(game.weapon))
            {
                target=new Vector3(side*.285f,1.04f,.24f);
                wrist=34;
            }
            float since = Time.time - sim.LastAttackTime;
            if(game.HoldingNozzle)
            {
                if(index==1) {target=new Vector3(.24f,1.17f,.43f);wrist=25;}
            }
            else if (game.Armed)
            {
                float recoil = game.GetComponent<DriverView>().Kick;
                target = new Vector3(side * .055f + .063f, 1.305f + recoil * .06f, .44f - recoil * .06f - side * .042f);
                if(game.weapon!="枪")
                {
                    target.z-=.15f;
                    if(index==0)target+=new Vector3(.032f,.006f,.205f);
                }
                float reload=Mathf.Sin(Mathf.PI*game.rounds.Progress);
                target.y-=reload*(index==0?.36f:.17f);
                target.z-=reload*.08f;
                target.x+=reload*(index==0?.08f:-.042f);
                wrist = 15+reload*24;
            }
            else if (cutting)
            {
                float wind=stroke.wind,hit=stroke.hit,follow=stroke.follow;
                if(index==1){
                    target=new Vector3(.29f+.22f*wind-.58f*follow,1.14f+.42f*wind-.09f*follow+.018f*hit+bodyDrop,
                        .32f-.18f*wind+.287f*hit+.053f*follow);
                    wrist=54+16*wind-22*follow;
                }else{
                    target=Vector3.Lerp(target,new Vector3(-.28f-.15f*follow,1.27f+bodyDrop,.35f-.26f*follow),.61f+.39f*stroke.Weight);
                    wrist=51;
                }
            }
            else if (index == 1 && since < .39f)
            {
                float punch=Mathf.Sin(Mathf.PI * since/.39f);
                target=Vector3.Lerp(target,new Vector3(.113f,1.35f,.665f),punch);
                wrist=Mathf.Lerp(wrist,82,punch);
            }
        }
        if(trade && trade.Held)
            target=Vector3.Lerp(target,cargoCenter+new Vector3(cargoGrip*side,-.036f,-.085f),Mathf.SmoothStep(0,1,load*1.7f));
        float wristAngle = -Mathf.Lerp(wrist, 76, load);
        if (crouchPose > .01f && !infected && !cutting && !(trade && trade.Carrying))
        {
            target = Vector3.Lerp(target, new Vector3(side * .24f, 1.0f + bodyDrop, .24f + .08f * weight), crouchPose);
            wristAngle = Mathf.Lerp(wristAngle, -34, crouchPose);
        }
        if (vaultPose > .01f && !(trade && trade.Carrying))
        {
            target = Vector3.Lerp(target, new Vector3(side * .29f, .95f + bodyDrop, .5f), vaultPose);
            wristAngle = Mathf.Lerp(wristAngle, -38, vaultPose);
        }
        float turn=cutting && index==1?32*stroke.wind-45*stroke.follow:0;
        if(index==1 && ReachWeight>.001f){
            Vector3 point=transform.InverseTransformPoint(reachPoint);
            var goal=new Vector3(Mathf.Clamp(point.x,-.18f,.63f),Mathf.Clamp(point.y,.58f,1.64f),Mathf.Clamp(point.z,.25f,.83f));
            target=Vector3.Lerp(target,goal,ReachWeight);
            wristAngle=Mathf.Lerp(wristAngle,-59f,ReachWeight);
        }
        Pose(arms[index],target,new Vector3(side*.52f,-.68f,-1),Quaternion.Euler(wristAngle,-9*side+turn,turn*.51f));
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0) return;
        foreach (var pair in rest) pair.Key.localRotation = pair.Value;
        pelvis.localPosition = pelvisRest;
        if(passengerSeat){
            float seatedBreath=Mathf.Sin(Time.time*1.9f+clockOffset);
            spine.Rotate(transform.right,6+seatedBreath+passengerAlarm*17,Space.World);
            head.Rotate(transform.up,Mathf.SmoothStep(-18f,30f,.5f+.5f*Mathf.Sin(Time.time*.47f+clockOffset))*(1f-passengerAlarm),Space.World);
            for(int i=0;i<2;i++){
                float side=i==0?-1:1;
                Pose(legs[i],new Vector3(side*.154f,.39f,.48f),new Vector3(side*.14f,1,.65f),Quaternion.Euler(-10,0,0));
                Pose(arms[i],new Vector3(side*.147f,.94f+passengerAlarm*.43f,.32f+passengerAlarm*.09f),new Vector3(side*.58f,-1,-.15f),Quaternion.Euler(-55,0,0));
            }
            previous=transform.position;
            return;
        }
        if(game && game.driving)
        {
            gun.gameObject.SetActive(game.Armed&&!game.firstPerson);
            knife.gameObject.SetActive(false);
            spine.Rotate(transform.right,7,Space.World);
            driverLook=Mathf.Lerp(driverLook,Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y,game.Heading.eulerAngles.y),-48,48),1-Mathf.Exp(-7*Time.deltaTime));
            head.Rotate(transform.up,driverLook*.7f+sim.Steering*10f,Space.World);
            spine.Rotate(transform.forward,-sim.Steering*Mathf.Clamp(sim.Speed*.28f,-2,6),Space.World);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                Pose(legs[i],new Vector3(side*.135f,.4f,.55f),new Vector3(side*.15f,1,.55f),Quaternion.Euler(-12,0,0));
                if(game.Armed && i==1){
                    var dir=transform.InverseTransformDirection(game.view.transform.forward);
                    var grip=new Vector3(.17f,1.31f,.12f)+dir*.34f;
                    Pose(arms[i],grip,new Vector3(.68f,-1,0),Quaternion.Euler(-68,0,0));
                    gun.SetPositionAndRotation(arms[i].end.position-transform.up*.044f,game.view.transform.rotation);
                }else Pose(arms[i],new Vector3(0,1.221f,.72f)+DriverView.Rim(side,sim.Steering),new Vector3(side*.55f,-1,0),Quaternion.Euler(-55,0,0));
            }
            previous=transform.position;
            return;
        }
        var displacement=Vector3.ProjectOnPlane(transform.position-previous,Vector3.up);
        float distance = displacement.magnitude;
        if(distance>.0001f && distance<1f)
            travel=Vector3.Lerp(travel,transform.InverseTransformDirection(displacement/distance),1-Mathf.Exp(-15*Time.deltaTime));
        if(game)
        {
            if(airborne && !sim.Airborne) landing=1;
            airborne=sim.Airborne;
            landing=Mathf.MoveTowards(landing,0,Time.deltaTime*4);
        }
        previous = transform.position;
        if (distance > 1 || frozen) distance = 0;
        float speed = distance / Time.deltaTime;
        weight = Mathf.MoveTowards(weight, Mathf.Clamp01(speed / 1.1f), Time.deltaTime * 10);
        run = Mathf.MoveTowards(run, Mathf.InverseLerp(1.7f, infected ? 4.2f : 6.6f, speed), Time.deltaTime * 6);
        bool carrying = trade && trade.Carrying;
        load = Mathf.MoveTowards(load, carrying ? 1 : 0, Time.deltaTime * (carrying ? 3.2f : 6));
        stoop = carrying ? Mathf.Sin(load * Mathf.PI) : 0;
        bool player = game && !infected;
        bool crouching = player && game.crouching && !game.driving && !game.inside;
        bool vaulting = player && sim && sim.Vaulting && !game.driving;
        bool limping = player && sim && sim.Limp && !game.driving && !game.inside;
        crouchPose = Mathf.MoveTowards(crouchPose, crouching || dormant ? 1f : 0f, Time.deltaTime * 5.5f);
        limpPose = Mathf.MoveTowards(limpPose, limping ? 1f : 0f, Time.deltaTime * 3f);
        vaultPose = Mathf.MoveTowards(vaultPose, vaulting ? 1f : 0f, Time.deltaTime * 10f);
        cycle = Mathf.Lerp(1.19f, infected ? 2.68f : 2.45f, run);
        if(!airborne)phase = Mathf.Repeat(phase + distance / cycle, 1);
        float time = Time.time + clockOffset;
        float rhythm = Mathf.Cos(2 * Mathf.PI * phase);
        float breath = Mathf.Sin(time * 2.3f);
        float twist = airborne?0:rhythm * weight;
        bodyDrop = -.016f - weight * (.061f + .023f * Mathf.Cos(4 * Mathf.PI * (phase - .13f))) - load * .022f - stoop * .194f
            - crouchPose * .34f - limpPose * .04f * (1f + Mathf.Sin(phase * 4 * Mathf.PI));
        bodyDrop-=Mathf.Sin(landing*Mathf.PI)*.077f;
        pelvis.position += transform.TransformVector(.023f * weight * Mathf.Sin(phase * 2 * Mathf.PI), bodyDrop, 0);
        pelvis.Rotate(transform.up, -6 * twist, Space.World);
        spine.Rotate(transform.up, (13 - load * 11) * twist, Space.World);
        spine.Rotate(transform.right, (infected ? 24 : 3) + run * 11 - load * 6 + breath * 1.3f + stoop * 32
            + crouchPose * 23f + vaultPose * 26f + limpPose * (7f + 2f * Mathf.Sin(breath)), Space.World);
        spine.Rotate(transform.forward, 7f * limpPose * Mathf.Sin(phase * 2 * Mathf.PI), Space.World);
        if(infected)
        {
            float recoil=Mathf.Clamp01(1-(Time.time-stagger)/.28f);
            SampleAttack();
            float dip=kind==Combat.Breed.Nightstalker?.15f:.052f;
            pelvis.position+=transform.forward*(.128f*extension-.056f*coil)
                -transform.up*(dip*coil+.06f*extension);
            float yaw=grab?0:lead*(24*coil-(kind==Combat.Breed.Clown?39:23)*extension);
            spine.Rotate(transform.right,14*extension-13*coil-33*recoil-24*howl-(mimic?21:0),Space.World);
            spine.Rotate(transform.up,yaw,Space.World);
            head.Rotate(transform.up,-.6f*yaw,Space.World);
            head.Rotate(transform.right,10*coil-11*extension-17*howl,Space.World);
        }
        cutting=player && !carrying && !game.HoldingNozzle && game.weapon=="刀";
        stroke=cutting?new BladeStroke(Time.time-sim.LastAttackTime):default;
        if(cutting){
            float yaw=28*stroke.wind-43*stroke.follow-13*stroke.hit;
            pelvis.Rotate(transform.up,yaw*.23f,Space.World);
            spine.Rotate(transform.up,yaw*.77f,Space.World);
            spine.Rotate(transform.right,-6*stroke.wind+8*stroke.hit+7*stroke.follow,Space.World);
            head.Rotate(transform.up,-.82f*yaw,Space.World);
        }
        else if(game && !carrying && !game.Armed)
            spine.Rotate(transform.up,-26*Mathf.Sin(Mathf.PI*Mathf.Clamp01((Time.time-sim.LastAttackTime)/.39f)),Space.World);
        head.Rotate(transform.right, (infected ? -18 : -3) - run * 8 + crouchPose * 17f - vaultPose * 16f + limpPose * 6f, Space.World);
        head.Rotate(transform.up, -6 * twist + Mathf.Sin(time * 1.2f) * (frozen ? .3f : 4f), Space.World);
        if (infected) head.Rotate(transform.forward, 11 + 6 * breath, Space.World);
        if(carrying){
            var box=trade.Held.GetComponent<BoxCollider>();
            var spin=Quaternion.Euler(0,trade.HoldAngle,0);
            float radians=trade.HoldAngle*Mathf.Deg2Rad;
            float halfWidth=.5f*(Mathf.Abs(Mathf.Cos(radians))*box.size.x+Mathf.Abs(Mathf.Sin(radians))*box.size.z);
            cargoGrip=Mathf.Clamp(halfWidth+.025f,.072f,.385f);
            float lift=Mathf.SmoothStep(0,1,load);
            cargoCenter=new Vector3(0,Mathf.Lerp(box.size.y*.5f+.018f,1.12f+bodyDrop,lift),trade.CarryReach);
            trade.Held.SetPositionAndRotation(transform.TransformPoint(cargoCenter-spin*box.center),transform.rotation*spin);
        }
        if (dormant) head.Rotate(transform.right, 24, Space.World);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            if(game && sim.Airborne)
                Pose(legs[i],new Vector3(side*.12f,.31f,.14f*side),new Vector3(side*.1f,0,1),Quaternion.Euler(20,0,0));
            else Step(i, side);
            Reach(i, side, rhythm, time);
        }
        if (gun && knife)
        {
            gun.gameObject.SetActive(game.Armed && !trade.Carrying && !game.firstPerson && !game.inside && !game.HoldingNozzle);
            knife.gameObject.SetActive(game.weapon == "刀" && !trade.Carrying && !game.firstPerson && !game.inside && !game.HoldingNozzle);
            var grip = arms[1].end.position - transform.up * .043f + transform.forward * .05f;
            gun.SetPositionAndRotation(grip, transform.rotation*Quaternion.Euler(-game.GetComponent<DriverView>().Kick*14,0,0));
            var knifeAngle=Quaternion.Euler(-33-23*stroke.wind+43*stroke.follow+16*stroke.hit,
                -12+53*stroke.wind-42*stroke.follow,13-27*stroke.wind+50*stroke.follow);
            knife.SetPositionAndRotation(arms[1].end.position+transform.rotation*knifeAngle*Vector3.forward*.043f,transform.rotation*knifeAngle);
        }
    }
}





