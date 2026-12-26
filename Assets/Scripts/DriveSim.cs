using System.Collections.Generic;
using UnityEngine;

public class DriveSim : MonoBehaviour
{
    RoadCollision collision;
    Combat combat;
    VehicleCondition cond;
    RoadGame game;
    Vector3 walkVelocity;
    public string Threat => combat?.Threat ?? "";
    public float Speed { get; private set; }
    public float Steering { get; private set; }
    public float Lateral { get; private set; }
    public float YawRate { get; private set; }
    public bool Drifting { get; private set; }
    public float Noise { get; private set; }
    public float NoisePulse { get; private set; }
    public float NoiseLevel => Mathf.Max(Noise, NoisePulse);
    public float Stamina { get; private set; } = 100f;
    public bool Sprinting { get; private set; }
    public bool Crouching => game && game.crouching && !game.driving && !game.inside;
    public bool Limp => game && game.hp > 0 && game.hp < 38f;
    public float VaultProgress=>vaultDur>0?Mathf.Clamp01(1f-vaultT/vaultDur):0f;
    public bool Vaulting => vaultT > 0;
    public float LastAttackTime => combat?.LastAttackTime ?? -10;
    public bool CanDrop(Vector3 center) => collision.CanDrop(center);
    public bool ClearPath(Vector3 from, Vector3 to) => collision.ClearPath(from, to);
    public float Grip { get; private set; } = 1f;
    public string SurfaceName { get; private set; } = "公路";
    public Combat Enemies => combat;

    public void MakeNoise(float radius) => NoisePulse = Mathf.Max(NoisePulse, radius);

    void Awake()
    {
        game = GetComponent<RoadGame>();
        if (game && game.car && game.person)
            collision = new RoadCollision(game.car, game.person);
    }

    public bool Parked => !RolledOver && Mathf.Abs(Speed)<.45f && Mathf.Abs(Lateral)<.45f;
    public bool Airborne => height > .001f;
    float shiftDelay;
    float height, verticalSpeed;

    // rollover
    const float RollTime = 2.9f;
    float rolloverT;
    public bool RolledOver => rolloverT > 0;
    float rollStress;

    // vault
    float vaultT, vaultDur, vaultArc;
    Vector3 vaultFrom, vaultTo;

    public void Flip(string reason)
    {
        if (rolloverT > 0) return;
        rolloverT = RollTime;
        rollStress = 0;
        Speed = 0; Lateral = 0; YawRate = 0; Drifting = false;
        if (cond == null) cond = game ? game.Cond : null;
        if (cond != null) cond.Chew(12);
        Ambience.Instance?.Play(Ambience.Sfx.Crash, 1f, .72f);
        game.Notice(reason + " · 车辆侧翻，正在自救复位");
    }

    // External shove (behemoth charge, explosions): changes forward and sideways velocity at once.
    public void Knock(float forwardDelta, float sideDelta)
    {
        Speed = Mathf.Clamp(Speed + forwardDelta, -10f, 34f);
        Lateral = Mathf.Clamp(Lateral + sideDelta, -12f, 12f);
    }

    public void Seat(RoadGame g)
    {
        g.person.GetComponent<CapsuleCollider>().enabled = false;
        g.person.SetPositionAndRotation(g.car.TransformPoint(-.58f, .72f, 2.26f), g.car.rotation);
        g.person.gameObject.SetActive(true);
    }

    public void ChangeSeat(RoadGame g)
    {
        if (!Parked || (!g.inside && !g.driving)) { g.Notice("请先刹停车辆，再切换座位");return; }
        g.driving=!g.driving;
        g.inside=!g.driving;
        Speed=Steering=Lateral=YawRate=shiftDelay=verticalSpeed=height=0;
        walkVelocity=Vector3.zero;
        Drifting=false;
        if(g.driving)Seat(g);
        else g.person.SetPositionAndRotation(g.car.TransformPoint(0,1,1.32f),g.car.rotation*Quaternion.Euler(0,180,0));
        g.FaceSeat();
        g.Notice(g.driving?"已入座 · W 前进 / S 制动或倒车":"已离座 · 向车尾走，按 E 开门");
        Ambience.Instance?.Play(Ambience.Sfx.Door,.45f,g.driving?.85f:1.1f);
    }

    public void Tick(RoadGame g, float dt)
    {
        game = g;
        if (cond == null) cond = g.Cond;
        Physics.SyncTransforms();
        combat ??= new Combat(g, collision);
        float x = Input.GetAxisRaw("Horizontal"), z = Input.GetAxisRaw("Vertical");
        NoisePulse *= Mathf.Exp(-dt * 3.6f);
        if (rolloverT > 0)
        {
            rolloverT -= dt;
            float phase = RollTime - rolloverT;
            float angle;
            if (phase < .7f) angle = Mathf.SmoothStep(0, 1, phase / .7f) * 86f;
            else if (phase < 1.95f) angle = 86f;
            else angle = (1f - Mathf.SmoothStep(0, 1, (phase - 1.95f) / .95f)) * 86f;
            if (rolloverT <= 0) { angle = 0; rolloverT = 0; g.Notice("车辆已复位"); }
            var motion = g.car.GetComponent<VehicleMotion>();
            if (motion) motion.SetRollover(angle);
            Speed = 0; Lateral = 0; Drifting = false; YawRate = 0;
            g.person.position = g.car.position;
            Noise = Mathf.Lerp(Noise, 3f, 1 - Mathf.Exp(-8 * dt));
            combat.Tick(dt);
            return;
        }
        if (g.driving)
        {
            Stamina = Mathf.Min(100f, Stamina + 22f * dt);
            Drive(g, x, z, dt);
            Noise=Mathf.Lerp(Noise,Mathf.Min(46,Mathf.Abs(Speed)*1.7f+(Drifting?12:0)),1-Mathf.Exp(-6*dt));
            Seat(g);
        }
        else
        {
            Move(g, x, z, dt, Input.GetKeyDown(KeyCode.Space));
            float n;
            if (g.inside) n = 2f;
            else if (Vaulting) n = 5f;
            else
            {
                float v = walkVelocity.magnitude;
                n = v < .4f ? 0f : Crouching ? 1.5f : Sprinting ? 13f : 6.2f * Mathf.Clamp01(v / 4.5f);
                if (g.Carrying && v > .5f) n *= .85f;
            }
            Noise = Mathf.Lerp(Noise, n, 1 - Mathf.Exp(-8 * dt));
        }
        combat.Tick(dt);
    }

    bool TryVault(RoadGame g)
    {
        Vector3 origin = g.person.position;
        Vector3 fwd = g.Heading * Vector3.forward;
        if (!Physics.Raycast(origin + Vector3.up * .62f, fwd, out var hit, 1.2f, 1 << 8, QueryTriggerInteraction.Ignore))
            return false;
        float top = hit.collider.bounds.max.y;
        float h = top - origin.y;
        if (h < .38f || h > 1.28f) return false;
        foreach (float reach in new[] { .78f, 1.02f, 1.26f })
        {
            Vector3 over = hit.point + fwd * reach;
            Vector3 landing = Relief.Ground(new Vector3(over.x, 0, over.z));
            if (Relief.Water(landing) || Mathf.Abs(landing.y - origin.y) > .8f) continue;
            if (!collision.CanStand(landing)) continue;
            // Sweep the upper clearance at ledge height. Road-level visibility rays intersect the ledge itself.
            Vector3 crest=new Vector3(hit.point.x,top+.48f,hit.point.z);
            Vector3 far=new Vector3(landing.x,top+.48f,landing.z);
            if(Physics.CheckCapsule(crest,far,.22f,1<<8,QueryTriggerInteraction.Ignore) ||
                Physics.CheckCapsule(far,landing+Vector3.up*.48f,.22f,1<<8,QueryTriggerInteraction.Ignore))continue;
            float span = Vector3.Distance(new Vector3(origin.x, 0, origin.z), new Vector3(landing.x, 0, landing.z));
            vaultFrom = origin;
            vaultTo = landing;
            vaultDur = h > .95f ? .56f : .44f;
            vaultT = vaultDur;
            vaultArc = Mathf.Max(.24f, top + .2f - Mathf.Max(origin.y, landing.y)) + Mathf.Clamp(span * .1f, 0, .18f);
            walkVelocity = Vector3.zero;
            verticalSpeed = 0;
            height = 0;
            Ambience.Instance?.Play(Ambience.Sfx.Thud, .3f, 1.25f);
            return true;
        }
        return false;
    }

    public void Move(RoadGame g, float x, float z, float dt, bool jump)
    {
        var car = g.car;
        var actor = g.person;
        var input = g.Heading * Vector3.ClampMagnitude(new Vector3(x, 0, z), 1);
        if (vaultT > 0)
        {
            vaultT -= dt;
            float t = Mathf.Clamp01(1f - vaultT / vaultDur);
            actor.position = Vector3.Lerp(vaultFrom, vaultTo, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * vaultArc);
            walkVelocity = input * 3f;
            return;
        }
        if (g.inside)
        {
            var a = car.InverseTransformPoint(actor.position);
            var b = a + car.InverseTransformDirection(input) * dt * 2.65f;
            b.y = 1;
            bool side = a.x > .39f || (b.x > .39f && Mathf.Abs(b.z + .17f) < .38f);
            if (side) b.z = Mathf.Clamp(b.z, -.55f, .21f);
            b.x = Mathf.Clamp(b.x, -.39f, side ? 1.96f : .39f);
            b.z = Mathf.Clamp(b.z, -4.47f, 1.59f);
            if(cond && !cond.RearOpen)b.z=Mathf.Max(b.z,-3.44f);
            if(cond && !cond.SideOpen)b.x=Mathf.Min(b.x,.96f);
            if (b.z < -4.38f || b.x > 1.87f)
            {
                bool rear = b.z < -4.38f;
                var ground = Relief.Ground(car.TransformPoint(b));
                if (!collision.CanStand(ground)) { g.Notice("出口受阻，尝试另一侧"); return; }
                if (rear && !collision.ClearPath(car.position + Vector3.up, ground)) { g.Notice("车尾被挡住，无法下车"); return; }
                g.inside = false;
                actor.GetComponent<CapsuleCollider>().enabled = true;
                height = 1; verticalSpeed = 0;
                walkVelocity = input * 2.65f;
                Ambience.Instance?.Play(Ambience.Sfx.Step, .3f, .85f);
            }
            actor.SetPositionAndRotation(car.TransformPoint(b), g.Heading);
            return;
        }
        if (jump && !Airborne && !g.HoldingNozzle)
        {
            if (g.Carrying || !TryVault(g)) verticalSpeed = 6.45f;
        }
        verticalSpeed -= 16 * dt;
        height = Mathf.Max(0, height + verticalSpeed * dt);
        if (height <= 0) verticalSpeed = 0;
        var local = car.InverseTransformPoint(actor.position);
        var aim = car.InverseTransformDirection(input);
        bool rearEntry = local.z < -3.89f && local.z > -4.38f && Mathf.Abs(local.x) < .48f && aim.z > .3f;
        bool flank = local.x > 1.36f && local.x < 1.87f && Mathf.Abs(local.z + .17f) < .57f && aim.x < -.3f;
        if (height >= 1 && (rearEntry || flank) && !g.HoldingNozzle && !g.Carrying)
        {
            if (cond && (rearEntry ? !cond.RearOpen : !cond.SideOpen))
            {
                g.Notice("按 E 开门后跳入，手持物资请先按 F 装车");
            }
            else
            {
                g.inside = true;
                actor.GetComponent<CapsuleCollider>().enabled = false;
                height = verticalSpeed = 0;
                walkVelocity = Vector3.zero;
                if (flank) local.z = Mathf.Clamp(local.z, -.49f, .15f);
                local.y = 1;
                actor.position = car.TransformPoint(local);
                return;
            }
        }
        actor.position = UpperRooms.Floor(actor.position);
        Walk(g, x, z, dt);
        actor.position += Vector3.up * height;
    }

    // The front wheels keep their angle when reversing. Signed travel reverses the yaw.
    public static float RoadWheelAngle(float speed, float steer)
    {
        float v=Mathf.Abs(speed);
        float wheel=v<=12f?Mathf.Lerp(34f,19f,Mathf.InverseLerp(5f,12f,v))
                          :Mathf.Lerp(19f,6.5f,Mathf.InverseLerp(12f,27f,v));
        return steer*wheel;
    }
    public static float SteeringYaw(float speed,float steer)
        => speed * Mathf.Tan(RoadWheelAngle(speed,steer)*Mathf.Deg2Rad) / 4.94f * Mathf.Rad2Deg;

    public static float Longitudinal(float speed,float throttle,bool service,bool hand,bool powered,float slope,float limit,float mass,float traction,float dt,ref float shift)
    {
        bool reverseBrake=speed*throttle<-.001f;
        if(hand || service || reverseBrake){
            // Let opposite input brake first. Wait for the transmission before backing up.
            if(reverseBrake)shift=.18f;
            float stop=(hand?13.5f:service?10.8f:8.9f)*traction/mass;
            return Mathf.MoveTowards(speed,0,dt*Mathf.Max(2,stop+Mathf.Sign(speed)*slope*9.81f));
        }
        shift=Mathf.Max(0,shift-dt);
        if(shift>0 && Mathf.Abs(speed)<.02f)return 0;
        float v=Mathf.Abs(speed);
        float resistance=.93f+(1-traction)*4.6f+.0041f*v*v/mass;
        float pull=-9.81f*slope;
        if(powered && Mathf.Abs(throttle)>.05f){
            float top=throttle<0?Mathf.Min(8.5f,limit):limit;
            float force=(throttle<0?4.7f:7.6f)*traction/mass;
            pull+=throttle*force*(1-.4f*Mathf.Clamp01(v/Mathf.Max(1,top)));
            if(v>top)resistance+=Mathf.Min(7,(v-top)*3);
        }
        else if(v<.08f)return 0;
        float result=Mathf.MoveTowards(speed+pull*dt,0,dt*resistance);
        if((throttle==0 || !powered) && result*speed<0)return 0;
        return Mathf.Clamp(result,-11,34);
    }

    void Drive(RoadGame g, float horizontal, float vertical, float dt)
    {
        if (cond == null) cond = g.Cond;
        float x = Mathf.Abs(horizontal) < .08f ? 0f : horizontal;
        bool handbrake = Input.GetKey(KeyCode.Space);
        bool brake = Input.GetKey(KeyCode.LeftShift);

        // Surface under the tires decides grip, top speed and how easily the truck bogs down.
        float surfaceGrip = 1f, surfaceLimit = 1f;
        string surface = "公路";
        float roadDist = WorldPlan.Distance(new Vector2(g.car.position.x, g.car.position.z));
        if (roadDist > 6.4f)
        {
            string region = WorldPlan.Region(g.car.position);
            if (region == "沼泽" || region == "湿地" || region == "水处理厂" || region == "南部湿地")
            { surfaceGrip = .46f; surfaceLimit = .56f; surface = "泥地"; }
            else if (region == "沙漠" || region == "南部沙丘" || region == "游乐场")
            { surfaceGrip = .72f; surfaceLimit = .82f; surface = "沙地"; }
            else if (region == "盘山道" || region == "红岩高地" || region == "雪松垭口")
            { surfaceGrip = .86f; surfaceLimit = .9f; surface = "山路"; }
            else { surfaceGrip = .8f; surfaceLimit = .86f; surface = "荒地"; }
        }
        Grip = surfaceGrip; SurfaceName = surface;
        SurfaceName = surface + (roadDist > 6.4f ? " · 越野" : "");

        float engine = cond ? cond.EngineFactor : 1f;
        float burstFactor = cond ? cond.BurstSpeedFactor : 1f;
        float tireGrip = cond ? cond.TireGripFactor : 1f;
        float limit = (g.engine ? 30f : 22f) * engine * burstFactor * surfaceLimit;
        float grade = Mathf.Clamp(g.car.forward.y,-.48f,.48f);
        float payload=g.GetComponent<RoadTrade>().CargoKg;
        float loadPenalty = 1 + payload*(g.suspension?.00092f:.00165f);
        var startPos = g.car.position;
        float traction = Mathf.Lerp(.55f, 1f, surfaceGrip) * Mathf.Lerp(.78f, 1f, tireGrip);
        Speed=Longitudinal(Speed,vertical,brake,handbrake,g.fuel>0 && engine>.01f,grade,limit,loadPenalty,traction,dt,ref shiftDelay);
        float speedAbs = Mathf.Abs(Speed);
        Steering = Mathf.MoveTowards(Steering, x, dt * (x==0f?4.1f:Mathf.Lerp(3.7f,2.6f,speedAbs/24f)));

        // Yaw and lateral slip: rotating the chassis leaves the old velocity pointing sideways,
        // then tire grip pulls the slide back in line. Handbrake or mud keeps it sliding.
        float grip = surfaceGrip * tireGrip * (g.tires ? 1f : .9f);
        float steerLoad = Mathf.Clamp01(speedAbs / Mathf.Max(6f, limit));
        float turnRate = SteeringYaw(Speed,Steering);
        if (handbrake) turnRate *= 1.55f;
        if (surfaceGrip < .6f) turnRate *= .82f;
        turnRate *= cond ? cond.SteerFactor : 1f;
        turnRate += (cond ? cond.WheelPull : 0f) * Mathf.Clamp(Speed / 5f, -1f, 1f);
        float yaw = turnRate * dt;
        YawRate = turnRate;
        if (Speed != 0) Lateral -= Speed * yaw * Mathf.Deg2Rad;
        float gripRate = Mathf.Lerp(1.5f, 9.5f, grip);
        if (handbrake) gripRate *= .22f;
        else if (Mathf.Abs(Speed * Steering) * steerLoad > 19f) gripRate *= .7f;
        Lateral *= Mathf.Exp(-gripRate * dt);
        Lateral = Mathf.Clamp(Lateral, -14f, 14f);
        if (speedAbs > 1f) Speed -= Mathf.Sign(Speed) * Mathf.Min(Mathf.Abs(Speed), Mathf.Abs(Lateral) * .3f * dt * (1.25f - surfaceGrip));
        Drifting = Mathf.Abs(Lateral) > 1.9f && speedAbs > 3.5f;

        // Sustained lateral acceleration on soft or worn tires can tip the tall truck over.
        float latG = Mathf.Abs(Speed * turnRate * Mathf.Deg2Rad);
        float rollLimit = (g.suspension ? 30f : 22f) * (surfaceGrip < .6f ? .82f : 1f) * (tireGrip < 1f ? .8f : 1f);
        rollStress = Mathf.Max(0, rollStress + ((latG - rollLimit) / rollLimit) * dt * 2.2f - dt * .38f);
        if (rollStress > .34f) { rollStress = 0; Flip("急转导致侧翻"); return; }

        if (Mathf.Abs(Speed) < .001f && Mathf.Abs(Lateral) < .01f)
        {
            Speed = 0; Lateral = 0; Drifting = false;
            g.person.position = g.car.position;
            return;
        }
        Vector3 fwd = Vector3.ProjectOnPlane(g.car.forward, Vector3.up).normalized;
        Vector3 sideDir = Vector3.Cross(Vector3.up, fwd);
        // The collision pivot is halfway between axles, not on the rear axle.
        float tracking=2.47f * turnRate * Mathf.Deg2Rad * (handbrake?.24f:1f);
        Vector3 velocity = fwd * Speed + sideDir * (Lateral+tracking);
        bool canRam = Mathf.Abs(Speed) > 5f && !brake;
        bool clear = collision.Drive(velocity, dt, yaw, canRam, out bool hitPassenger, out Vector3 hitNormal, out Vector3 hitPoint);
        Physics.SyncTransforms();
        if (hitPassenger && g.passenger == "waiting")
        {
            g.passenger = "dead";
            g.karma -= 5;
            g.Notice("路人遇难 · 善意 −5");
        }
        combat.ResolveRams(Speed);
        if (collision.DisplacedCargo) Speed *= .94f;
        if (!clear)
        {
            float impact = Mathf.Max(0, -Vector3.Dot(velocity, hitNormal));
            if (impact > 2.2f && cond) cond.Impact(hitPoint, hitNormal, impact);
            Vector3 coast=hitNormal.sqrMagnitude>.2f ? Vector3.ProjectOnPlane(velocity,hitNormal)*.77f+hitNormal*impact*(impact>6f?.15f:.045f):Vector3.zero;
            Speed=Vector3.Dot(coast,fwd);
            Lateral=Vector3.Dot(coast,sideDir);
            if(Mathf.Abs(Speed)<.4f)Speed=0;
        }
        g.fuel = Mathf.Max(0, g.fuel - Vector3.Distance(startPos, g.car.position) * .022f * loadPenalty * (cond ? Mathf.Lerp(1.22f, 1f, cond.EngineFactor) : 1f));
        g.person.position = g.car.position;
    }

    float leftTap=-1,rightTap=-1,evadeUntil=-1;
    Vector3 evade;
    void Walk(RoadGame g, float horizontal, float vertical, float dt)
    {
        if(!Airborne&&!g.Carrying&&!g.HoldingNozzle&&!Crouching && Stamina>=23 && Time.time>evadeUntil+.36f){
            bool left=Input.GetKeyDown(KeyCode.A);
            if(left||Input.GetKeyDown(KeyCode.D)){
                if(Time.time-(left?leftTap:rightTap)<.26f){
                    evadeUntil=Time.time+.24f;Stamina-=23;
                    evade=g.Heading*Vector3.right*(left?-1:1);
                    walkVelocity=Vector3.zero;MakeNoise(9);
                }
                if(left)leftTap=Time.time;else rightTap=Time.time;
            }
        }
        if(Time.time<evadeUntil){collision.Walk(g.person,evade*dt*8.4f);return;}
        var input = Vector3.ClampMagnitude(new Vector3(horizontal, 0, vertical), 1);
        bool moving = input.sqrMagnitude > .01f;
        bool crouch = Crouching;
        bool limp = Limp;
        bool sprint = Input.GetKey(KeyCode.LeftShift) && moving && !crouch && !limp && !g.Carrying && !g.HoldingNozzle && Stamina > .5f;
        Sprinting = sprint;
        if (sprint) Stamina = Mathf.Max(0, Stamina - 15f * dt);
        else Stamina = Mathf.Min(100f, Stamina + (moving ? 8f : 17f) * dt);
        float speed;
        if (g.Carrying) speed = Mathf.Lerp(4.25f, 2.1f, g.GetComponent<RoadTrade>().HandKg / 38f);
        else if (crouch) speed = 1.95f;
        else if (limp) speed = 2.95f;
        else speed = sprint ? 6.9f : 4.5f;
        if (limp && sprint) Stamina = Mathf.Max(0, Stamina - 6f * dt);
        speed=Mathf.Min(speed,Mathf.Lerp(6.9f,2.1f,g.GetComponent<RoadTrade>().PackKg/38f));
        var target = g.Heading * input * speed;
        walkVelocity = Vector3.MoveTowards(walkVelocity, target, (sprint ? 34f : 26f) * dt);
        var before = g.person.position;
        if (g.Carrying)
        {
            g.person.rotation=g.firstPerson?g.Heading:Quaternion.RotateTowards(g.person.rotation,g.Heading,480*dt);
            collision.Walk(g.person,walkVelocity*dt,height);
            return;
        }
        collision.Walk(g.person, walkVelocity * dt,height);
        var movement = g.person.position - before;
        movement.y = 0;
        if (g.firstPerson || g.rounds.aim>.05f || Input.GetMouseButton(0))
            g.person.rotation = g.Heading;
        else if (movement.sqrMagnitude > .000001f)
            g.person.rotation = Quaternion.RotateTowards(g.person.rotation,
                Quaternion.LookRotation(movement), 570 * dt);
    }
}
