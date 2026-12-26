using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(60)]
public sealed class VehicleMotion : MonoBehaviour
{
    public DriveSim sim;
    public Transform BodyFrame { get; private set; }
    public Transform BodyTransform { get; private set; }

    sealed class Wheel
    {
        public Transform mesh;
        public Vector3 center;
        public Quaternion rest;
        public float compression, velocity;
        public bool burst;
    }

    readonly List<Wheel> wheels = new List<Wheel>();
    Transform steering;
    Quaternion bodyRest, steeringRest;
    Vector3 last, column;
    RoadGame game;
    float dust = .09f;
    float spin, previousSpeed, rollover;
    float rollDeg,pitchDeg,heave;
    TruckHardware hardware;

    void Awake()
    {
        foreach (var part in GetComponentsInChildren<Transform>())
        {
            Quaternion rest = Quaternion.Inverse(transform.rotation) * part.rotation;
            if (part.name.StartsWith("Wheel_"))
                wheels.Add(new Wheel { mesh = part, center = transform.InverseTransformPoint(part.position), rest = rest });
            if (part.name == "SM_Expedition")
            {
                BodyTransform = part;
                bodyRest = rest;
            }
            if (part.name == "Steering")
            {
                steering = part;
                steeringRest = rest;
                column = transform.InverseTransformPoint(part.position);
            }
        }
        BodyFrame=new GameObject("Sprung chassis").transform;
        BodyFrame.SetParent(transform,false);
        foreach(var lamp in GetComponentsInChildren<Light>(true))
            if(lamp.name.StartsWith("Headlamp"))lamp.transform.SetParent(BodyFrame,true);
        last = transform.position;
    }

    // FL FR RL RR, matching VehicleCondition.burst.
    public void SetBurst(int index, bool value)
    {
        foreach (var wheel in wheels)
        {
            int id = (wheel.center.z > 0 ? 0 : 2) + (wheel.center.x > 0 ? 1 : 0);
            if (id == index) wheel.burst = value;
        }
    }

    public void SetRollover(float degrees) => rollover = degrees;

    void Start()
    {
        game=sim.GetComponent<RoadGame>();
        foreach(var kit in new[]{game.spikeKit,game.gunKit,game.flameKit})
            if(kit)kit.transform.SetParent(BodyFrame,true);
        hardware=new TruckHardware(BodyFrame);
        hardware.Sync(game);
    }

    void OnDestroy()=>hardware?.Dispose();

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (dt <= 0 || !BodyTransform || wheels.Count != 4) return;
        float distance = Vector3.Dot(transform.position - last, transform.forward);
        last = transform.position;
        if (Mathf.Abs(distance) < 5)
            dust = Mathf.Clamp01(dust + Mathf.Abs(distance) * (WorldPlan.Distance(new Vector2(last.x, last.z)) > 5 ? .0015f : .00008f) - Shader.GetGlobalFloat("_Rain") * dt * .026f);
        Shader.SetGlobalFloat("_Dust", dust);
        Shader.SetGlobalFloat("_Damage", Mathf.Clamp01(1 - game.armor * .01f));
        spin = (spin + distance / .52f * Mathf.Rad2Deg) % 360;
        float acceleration = Mathf.Clamp((sim.Speed - previousSpeed) / dt, -48, 24);
        previousSpeed = sim.Speed;
        float lift = 0, pitch = 0, roll = 0;
        float spring = game.suspension ? 272 : 191;
        float damping = game.suspension ? 32 : 24;
        float lateralAccel = Mathf.Clamp(sim.Speed * sim.YawRate * Mathf.Deg2Rad, -16f, 16f);
        bool tipped = rollover > .5f;
        hardware.Sync(game);
        int wheelIndex=0;
        foreach (var wheel in wheels)
        {
            var point = transform.TransformPoint(wheel.center);
            float ground = 0;
            if (!tipped && Physics.Raycast(point + Vector3.up, Vector3.down, out var hit, 2.2f, 1 << 14))
                ground = Mathf.Clamp(1.52f - hit.distance, -.22f, .22f);
            float roughness=(1f-sim.Grip)*.17f;
            float ripple=Mathf.PerlinNoise(point.x*.91f,point.z*.85f)-.5f;
            ground+=roughness*ripple*Mathf.Clamp01(Mathf.Abs(sim.Speed)*.38f);
            float turn = wheel.center.z > 0 ? DriveSim.RoadWheelAngle(sim.Speed,sim.Steering) : 0;
            if (wheel.burst) ground -= .15f;
            if (tipped) continue;
            var axle=transform.rotation * Quaternion.Euler(spin, turn, 0);
            wheel.mesh.SetPositionAndRotation(point + Vector3.up * ground,
                axle * wheel.rest * (wheel.burst ? Quaternion.Euler(0, 0, 11) : Quaternion.identity));
            hardware.Align(wheelIndex++,wheel.center.x,wheel.mesh.position,axle,wheel.burst);
            float front = Mathf.Sign(wheel.center.z);
            float side = Mathf.Sign(wheel.center.x);
            float transfer = Mathf.Clamp(acceleration,-20,16)*front*.38f + lateralAccel*side*.52f;
            float target = ground + (transfer - game.Load * .62f) / spring;
            // Substep the damped spring independently at each axle corner.
            for (int i = 0; i < 4; i++)
            {
                wheel.velocity += ((target - wheel.compression) * spring - damping * wheel.velocity) * dt * .25f;
                wheel.compression += wheel.velocity * dt * .25f;
            }
            lift += wheel.compression * .25f;
            pitch -= front * wheel.compression / 9.88f;
            roll += side * wheel.compression / 4.372f;
        }
        // Body leans out of hard cornering; a blown tire pulls that corner down.
        foreach (var wheel in wheels)
            if (wheel.burst) roll += (wheel.center.x > 0 ? -1f : 1f) * .035f;
        float settle=1-Mathf.Exp(-dt*9.5f);
        float cap=game.suspension?2.15f:3.45f;
        pitchDeg=Mathf.Lerp(pitchDeg,Mathf.Clamp(pitch*Mathf.Rad2Deg,-2.4f,2.4f),settle);
        rollDeg=Mathf.Lerp(rollDeg,Mathf.Clamp(roll*Mathf.Rad2Deg,-cap,cap),settle);
        heave=Mathf.Lerp(heave,Mathf.Clamp(lift,-.14f,.14f)+(game.suspension?.074f:0f),settle);
        var tilt = Quaternion.Euler(pitchDeg, 0, rollDeg + rollover);
        var rotation = transform.rotation * tilt;
        var origin = transform.position + Vector3.up * (heave + (tipped ? .22f * Mathf.Abs(Mathf.Sin(rollover * Mathf.Deg2Rad)) : 0f));
        BodyTransform.SetPositionAndRotation(origin, rotation * bodyRest);
        BodyFrame.SetPositionAndRotation(origin,rotation);
        if(game.driving)
        {
            game.person.SetPositionAndRotation(BodyFrame.TransformPoint(-.58f,.72f,2.26f),rotation);
            if(game.firstPerson)
            {
                var eye=game.view.transform;
                eye.SetPositionAndRotation(BodyFrame.TransformPoint(-.58f,2.28f,2.38f),
                    transform.rotation*Quaternion.Euler(pitchDeg*.46f,0,rollDeg*.42f+rollover)*Quaternion.Inverse(transform.rotation)*eye.rotation);
            }
        }
        if (tipped)
        {
            foreach (var wheel in wheels)
            {
                var p = origin + rotation * wheel.center;
                wheel.mesh.SetPositionAndRotation(p, rotation * wheel.rest);
                hardware.Align(wheelIndex++,wheel.center.x,p,rotation,wheel.burst);
            }
        }
        if (steering)
            steering.SetPositionAndRotation(origin + rotation * column,
                rotation * Quaternion.AngleAxis(sim.Steering * 105, new Vector3(0, .45f, -.89f)) * steeringRest);
    }
}
