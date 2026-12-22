using UnityEngine;

// All moving actors are kinematic. Keep the colliders in world space for
// queries, and accept a pose only after its whole footprint has cleared.
public sealed class RoadCollision
{
    const int CarLayer = 11;
    const int PlayerLayer = 12;
    const int ZombieLayer = 13;
    const int Scenery = 1 << 8;
    const int Cargo = 1 << 9;
    const int Passenger = 1 << 10;
    const int Car = 1 << CarLayer;
    const int Actors = (1 << PlayerLayer) | (1 << ZombieLayer);
    const int Solid = Scenery | Cargo | Passenger | Car | Actors;
    const float Radius = .34f;
    const float Height = 1.78f;
    const float Step = .10f;
    const float Skin = .016f;
    static readonly Vector3 HalfCar = new Vector3(1.38f, 1.57f, 3.9f);
    static readonly Vector3 HalfCrate = new Vector3(.46f, .35f, .34f);
    readonly Collider[] overlaps = new Collider[16];
    readonly BoxCollider car;

    public RoadCollision(Transform vehicle, Transform player)
    {
        vehicle.gameObject.layer = CarLayer;
        car = vehicle.gameObject.AddComponent<BoxCollider>();
        car.center = Vector3.up * HalfCar.y;
        car.size = HalfCar * 2;
        AddBody(player, PlayerLayer);
        Physics.SyncTransforms();
    }

    static void AddBody(Transform actor, int layer)
    {
        actor.gameObject.layer = layer;
        var capsule = actor.gameObject.AddComponent<CapsuleCollider>();
        capsule.height = Height;
        capsule.radius = Radius;
        capsule.center = Vector3.up * (Height * .5f);
    }

    public void AddZombie(Transform zombie)
    {
        AddBody(zombie, ZombieLayer);
        Physics.SyncTransforms();
    }

    static Vector3 Bound(Vector3 point)
    {
        return Relief.Ground(new Vector3(Mathf.Clamp(point.x, WorldPlan.MinX, WorldPlan.MaxX), 0, Mathf.Clamp(point.z, WorldPlan.MinZ, WorldPlan.MaxZ)));
    }

    public bool CanDrop(Vector3 center)
    {
        Vector3 ground = Relief.Ground(center);
        if(Relief.Water(ground)) return false;
        return Bound(ground) == ground &&
            !Physics.CheckBox(center, HalfCrate, Quaternion.identity, Solid, QueryTriggerInteraction.Ignore);
    }

    public bool ClearPath(Vector3 from, Vector3 to)
    {
        from.y=UpperRooms.Floor(from).y+.65f;
        to.y=UpperRooms.Floor(to).y+.65f;
        int mask = Scenery;
        if (car.ClosestPoint(from) != from && car.ClosestPoint(to) != to) mask |= Car;
        return !Physics.Linecast(from, to, mask, QueryTriggerInteraction.Ignore);
    }

    public static int ShotMask(bool driving) => driving ? Scenery : Scenery | Car;

    public bool CanStand(Vector3 point)
    {
        return !Relief.Water(point) && Bound(point) == Relief.Ground(point) &&
            !Physics.CheckCapsule(point + Vector3.up * Radius, point + Vector3.up * (Height - Radius),
                Radius + Skin, Solid, QueryTriggerInteraction.Ignore);
    }

    public bool TryExit(out Vector3 point)
    {
        Transform vehicle = car.transform;
        foreach (float offset in new[] { 2.1f, -.85f })
        {
            var door = vehicle.position + vehicle.forward * offset;
            foreach (int side in new[] { 1, -1 })
            {
                point = Relief.Ground(door + vehicle.right * (2.12f * side));
                if (!CanStand(point)) continue;
                // Do not teleport across a narrow fence between door and landing.
                if (!Physics.SphereCast(door + Vector3.up * .5f, Radius, vehicle.right * side,
                        out _, 2.12f, Solid & ~Car, QueryTriggerInteraction.Ignore)) return true;
            }
        }
        point = Relief.Ground(vehicle.position - vehicle.forward * 4.6f);
        return CanStand(point) && ClearPath(vehicle.position,point);
    }

    bool BodyBlocked(Transform actor, Vector3 from,Vector3 position, out Vector3 normal)
    {
        int count = Physics.OverlapCapsuleNonAlloc(position + Vector3.up * Radius,
            position + Vector3.up * (Height - Radius), Radius + Skin, overlaps, Solid,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var obstacle=overlaps[i];
            if (obstacle.transform == actor)continue;
            if (UpperRooms.InWing(position) && (obstacle.name=="Tread" || obstacle.name=="Landing" && position.y>2.86f))continue;
            var body=actor.GetComponent<CapsuleCollider>();
            if(obstacle.bounds.max.y<=position.y+.15f && obstacle.gameObject.layer==9)continue;
            if(body && Physics.ComputePenetration(body,position,actor.rotation,obstacle,obstacle.transform.position,obstacle.transform.rotation,out normal,out var depth)){
                // Allow escape from a pre-existing contact, never push farther into it.
                if(normal.y>.72f && obstacle.bounds.max.y<position.y+.65f && obstacle.gameObject.layer!=CarLayer)continue;
                if(Vector3.Dot(position-from,normal)>0 &&
                   Physics.ComputePenetration(body,from,actor.rotation,obstacle,obstacle.transform.position,obstacle.transform.rotation,out _,out var prior)
                   && prior>depth)continue;
            }else if(obstacle is MeshCollider)continue;
            else {
                var center=position+Vector3.up*.85f;
                normal=center-obstacle.ClosestPoint(center);
                if(Vector3.Dot(position-from,normal)>0)continue;
            }
            normal.y=0;normal.Normalize();
            return true;
        }
        normal = Vector3.zero;
        return false;
    }

    public void Walk(Transform actor, Vector3 delta,float elevation=0)
    {
        if (delta.sqrMagnitude < .00000001f) return;
        int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / Step));
        Vector3 step = delta / steps;
        Vector3 point = actor.position;
        for (int i = 0; i < steps; i++)
        {
            Vector3 next = UpperRooms.Step(point,Bound(point+step));
            if(Relief.Water(next)) break;
            if (BodyBlocked(actor, point+Vector3.up*elevation, next+Vector3.up*elevation, out var normal))
            {
                next = UpperRooms.Step(point,Bound(point+Vector3.ProjectOnPlane(step,normal)));
                if (Relief.Water(next) || BodyBlocked(actor, point+Vector3.up*elevation, next+Vector3.up*elevation, out _)) break;
            }
            point = next;
        }
        actor.position = point;
        Physics.SyncTransforms();
    }

    bool PushCrate(Collider box,Vector3 direction)
    {
        var candidate=Relief.Ground(box.transform.position+direction*.24f);
        if(Bound(candidate)!=candidate) return false;
        var center=candidate+Vector3.up*.35f;
        foreach(var item in Physics.OverlapBox(center,HalfCrate,Quaternion.identity,Solid))
            if(item!=box && item!=car) return false;
        box.transform.position=candidate;
        Physics.SyncTransforms();
        return true;
    }

    public bool DisplacedCargo {get;private set;}

    bool HitsWall(Vector3 point, Quaternion rotation, out Vector3 normal)
    {
        int count = Physics.OverlapBoxNonAlloc(point + rotation*car.center, HalfCar, overlaps, rotation,
            Scenery | Cargo, QueryTriggerInteraction.Ignore);
        normal = Vector3.zero;
        if(count==1 && overlaps[0].gameObject.layer==9)
        {
            var push=(point-car.transform.position).normalized;
            if(push.sqrMagnitude>.5f && PushCrate(overlaps[0],push))
            {
                DisplacedCargo=true;
                count=Physics.OverlapBoxNonAlloc(point+rotation*car.center,HalfCar,overlaps,rotation,Scenery|Cargo);
            }
        }
        float deepest=0;
        for(int i=0;i<count;i++){
            var obstacle=overlaps[i];
            if(!Physics.ComputePenetration(car,point,rotation,obstacle,obstacle.transform.position,
                obstacle.transform.rotation,out var n,out float depth) || depth<=deepest)continue;
            if(Physics.ComputePenetration(car,car.transform.position,car.transform.rotation,obstacle,obstacle.transform.position,
                obstacle.transform.rotation,out _,out var old) && depth<old)continue;
            deepest=depth;n.y=0;normal=n.normalized;
        }
        return deepest>0;
    }

    // Include the corner's angular travel in the step length. A rotating
    // bumper can otherwise skip a bollard even at very low forward speed.
    // velocity is the world-space horizontal travel velocity; lateral slip is
    // carried in it, so the chassis can slide sideways into a wall.
    public bool Drive(Vector3 velocity, float dt, float yaw, bool canRamPassenger, out bool hitPassenger,
        out Vector3 hitNormal, out Vector3 hitPoint)
    {
        hitPassenger = false;
        DisplacedCargo = false;
        hitNormal = Vector3.zero;
        Transform vehicle = car.transform;
        hitPoint = vehicle.position + Vector3.up * .9f;
        float travel = velocity.magnitude * dt;
        if (travel < .00001f && Mathf.Abs(yaw) < .0001f) return true;
        int steps = Mathf.Max(1, Mathf.CeilToInt((travel +
            Mathf.Abs(yaw) * Mathf.Deg2Rad * HalfCar.magnitude) / Step));
        var turn = Quaternion.Euler(0, yaw / steps, 0);
        float stepDt = dt / steps;
        Vector3 stepVel = velocity;
        for (int i = 0; i < steps; i++)
        {
            stepVel = turn * stepVel;
            var rotation = Quaternion.Euler(0, vehicle.eulerAngles.y, 0) * turn;
            var delta = stepVel * stepDt;
            delta.y = 0;
            var next = Bound(vehicle.position + delta);
            if (delta.sqrMagnitude > 1e-10f)
            {
                if (Relief.Water(next + delta.normalized * 3.9f) || Relief.Water(next))
                {
                    hitNormal = -delta.normalized;
                    hitPoint = vehicle.position + Vector3.up * .9f;
                    return false;
                }
            }
            // Preserve the horizontal bearing when the chassis tilts on a cross-slope.
            var up = Relief.Normal(next);
            var facing = rotation * Vector3.forward;
            facing.y = -Vector3.Dot(facing, up) / up.y;
            rotation = Quaternion.LookRotation(facing, up);
            if (next == vehicle.position && delta.sqrMagnitude > 1e-10f)
            {
                hitNormal = -delta.normalized;
                hitPoint = vehicle.position + Vector3.up * .9f;
                return false;
            }
            if (HitsWall(next, rotation, out var normal))
            {
                // Preserve motion along a wall, but never rotate through one.
                rotation = vehicle.rotation;
                var slide = Vector3.ProjectOnPlane(delta, normal);
                next = Bound(vehicle.position + slide);
                if (slide.sqrMagnitude < delta.sqrMagnitude * .08f || HitsWall(next, rotation, out _))
                {
                    hitNormal = normal;
                    hitPoint = vehicle.position + delta + Vector3.up * .85f;
                    return false;
                }
                // Scrub speed along the touched panel and keep sliding.
                stepVel = Vector3.ProjectOnPlane(stepVel, normal) * .9f;
            }
            if (!hitPassenger && Physics.CheckBox(next + rotation*car.center, HalfCar, rotation,
                    Passenger, QueryTriggerInteraction.Ignore))
            {
                if (!canRamPassenger) return false;
                hitPassenger = true;
            }
            vehicle.SetPositionAndRotation(next, rotation);
        }
        return true;
    }

    public Vector3 NearestCarPoint(Vector3 point)
    {
        Vector3 nearest = car.ClosestPoint(point + Vector3.up * .8f);
        nearest=Relief.Ground(nearest);
        return nearest;
    }

    public bool PushFromCar(Transform zombie)
    {
        var local = car.transform.InverseTransformPoint(zombie.position);
        float side = HalfCar.x + Radius + Skin * 2;
        float end = HalfCar.z + Radius + Skin * 2;
        if (side - Mathf.Abs(local.x) < end - Mathf.Abs(local.z))
            local.x = Mathf.Sign(local.x) * side;
        else
            local.z = Mathf.Sign(local.z) * end;
        var target = Relief.Ground(car.transform.TransformPoint(local));
        if (Bound(target) != target || BodyBlocked(zombie,zombie.position,target, out _)) return false;
        zombie.position = target;
        Physics.SyncTransforms();
        return true;
    }
}






