using UnityEngine;

public sealed partial class Combat
{
    void ActAberration(Enemy e,Vector3 target,bool vehicle,float dt)
    {
        bool hunter=e.breed==Breed.Hook, maw=e.breed==Breed.Maw;
        Vector3 p=vehicle?collision.NearestCarPoint(e.pos):target;
        Vector3 delta=p-e.pos;delta.y=0;
        float d=delta.magnitude;
        if(hunter && Time.time<e.rushEnd)
        {
            if(Time.time-e.attack<.58f)return;
            if(d<1.72f && Vector3.Dot(delta.normalized,e.charge)>.25f && collision.ClearPath(e.pos,target))
            {
                if(Time.time>=hurtUntil && (vehicle || Mathf.Abs(target.y-e.pos.y)<1.35f))
                {
                    ApplyHit(e,18,vehicle);
                    hurtUntil=Time.time+.5f;
                }
                e.rushEnd=0;
                e.recover=Time.time+.9f;
            }
            else
            {
                Vector3 before=e.pos;
                collision.Walk(e.body,e.charge*12*dt);
                e.pos=e.body.position;
                if(Flat(before,e.pos)<.001f || Time.time+dt>=e.rushEnd)
                {
                    e.rushEnd=0;e.recover=Time.time+.64f;
                }
            }
            return;
        }
        if(hunter && d>4 && d<9 && Time.time>e.nextRush && !e.winding && Vector3.Dot(e.body.forward,delta.normalized)>.86f)
        {
            e.windTime=.58f;e.returnTime=.37f;
            e.attack=Time.time;e.charge=delta.normalized;e.nextRush=Time.time+6;e.rushEnd=Time.time+1.23f;
            Voice(e,1);
            return;
        }
        if(Melee(e,target,hunter?1.82f:maw?1.98f:2.48f,maw?21:14,hunter?.38f:maw?.88f:.64f,maw?2.65f:1.85f,vehicle))return;
        FaceMove(e,delta,hunter?6.9f:maw?2.65f:4.6f,dt,hunter?1.42f:maw?1.49f:1.92f,hunter?255:175);
    }
}

public sealed class Aberration:MonoBehaviour
{
    Combat.Enemy actor;
    Transform model;
    readonly string[] names={"Head","Tail","ArmL","ArmR","LegL","LegR","WingL","WingR","Spiral"};
    Transform[] part=new Transform[9];
    Quaternion[] bind=new Quaternion[9];
    Vector3 last,rest;
    float phase,travel,speed,spin;
    bool beast,maw;
    Quaternion modelRest;
    Vector3 spiralRest;
    public Aberration Setup(Combat.Enemy a)
    {
        actor=a;
        beast=a.breed==Combat.Breed.Hook;
        maw=a.breed==Combat.Breed.Maw;
        model=Instantiate(Resources.Load<GameObject>(a.breed.ToString()),transform,false).transform;
        model.localPosition=Vector3.zero;
        if(beast){var crown=Instantiate(Resources.Load<GameObject>("KeratinCrown"),model,false);crown.transform.localPosition=new Vector3(0,1.47f,.55f);}
        var renderers=model.GetComponentsInChildren<Renderer>();
        var shader=Resources.Load<Shader>("Tissue");
        var map=Resources.Load<Texture2D>("Mottled");
        var skins=new System.Collections.Generic.Dictionary<Material,Material>();
        foreach(var r in renderers){
            var set=r.sharedMaterials;
            for(int j=0;j<set.Length;j++){
                var src=set[j];
                if(!src || src.name.Contains("Edge") || src.name.Contains("Rust"))continue;
                if(!skins.TryGetValue(src,out var m)){
                    string key=src.name;
                    bool tooth=key.Contains("Bone")||key.Contains("Ivory")||key.Contains("Fang")||key.Contains("Marrow");
                    bool eye=key.Contains("Eyes")||key.Contains("Vitreous")||key.Contains("Ember");
                    m=new Material(shader){color=src.color,mainTexture=map};
                    m.SetFloat("_Keratin",tooth?1:0);
                    m.SetFloat("_Gloss",tooth?.49f:eye?.89f:.61f);
                    m.SetFloat("_Eye",eye?1:0);skins.Add(src,m);materials.Add(m);
                }
                set[j]=m;
            }
            r.sharedMaterials=set;
        }
        Bounds bounds=renderers[0].bounds;
        foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        float scale=(beast?2.6f:maw?3f:3.3f)/bounds.size.y;
        model.localScale*=scale;
        rest=Vector3.up*((transform.position.y-bounds.min.y)*scale+(beast?0:.09f));
        model.localPosition=rest;
        foreach(var bone in model.GetComponentsInChildren<Transform>())
        {
            int i=System.Array.IndexOf(names,bone.name);
            if(i>=0){part[i]=bone;bind[i]=bone.localRotation;}
        }
        modelRest=model.localRotation;
        if(part[8])spiralRest=part[8].localScale;
        phase=Random.value*6.28f;last=transform.position;
        return this;
    }
    readonly System.Collections.Generic.List<Material> materials=new System.Collections.Generic.List<Material>();
    void OnDestroy(){foreach(var m in materials)Destroy(m);}
    void Rotate(int i,float x,float y,float z)
    {
        if(part[i])part[i].localRotation=Quaternion.Euler(x,y,z)*bind[i];
    }
    void LateUpdate()
    {
        if(actor==null || actor.died>=0 || Time.deltaTime<=0)return;
        float step=Vector3.Distance(last,transform.position);
        last=transform.position;
        travel+=step*3.55f;
        speed=Mathf.MoveTowards(speed,Mathf.Clamp01(step/Time.deltaTime),Time.deltaTime*6);
        float t=Time.time*2.7f+phase,wave=Mathf.Sin(t),walk=Mathf.Sin(travel)*speed;
        actor.AttackPose(out float lift,out float hit);
        float flight=beast && actor.rushEnd>Time.time?Mathf.Sin(Mathf.PI*Mathf.Clamp01((actor.rushEnd-Time.time)/.65f)):0;
        float side=actor.swingSide;
        float flinch=Mathf.Clamp01(1-(Time.time-actor.stagger)/.31f);
        float bob=beast?.027f*Mathf.Abs(walk)-.12f*lift+.32f*flight:.074f*wave+lift*.13f-hit*.15f;
        model.localPosition=rest+Vector3.up*bob+Vector3.forward*((maw?.5f:.29f)*hit-lift*.14f-flinch*.1f);
        float twist=beast?0:maw?lift*9-hit*8:side*(lift*32-hit*24);
        model.localRotation=Quaternion.Euler(beast?6*lift-8*flight:maw?-7*lift+10*hit:-5*lift+7*hit,
            twist,beast?flinch*8:side*(lift*6-hit*5))*modelRest;
        float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.67f)),26)*Mathf.Sin(t*8);
        float track=actor.lastSaw>Time.time?1:0;
        Rotate(0,3*wave+hit*18-lift*13-flinch*20+5*twitch,6*Mathf.Cos(t*.55f)+12*twitch,wave*5+(beast?4:maw?-19:21)*track);
        if(part[8])part[8].localScale=spiralRest*(1+.044f*wave+.12f*lift+.29f*hit);
        Rotate(1,wave*6-lift*14+hit*19,12*Mathf.Cos(t)-twist*.64f,6*wave);
        spin+=Time.deltaTime*(37+lift*310+hit*740);
        Rotate(8,0,0,spin);
        for(int i=0;i<2;i++)
        {
            float s=part[2+i] && part[2+i].localPosition.x<0?-1:1;
            if(beast)
            {
                Rotate(2+i,s*walk*25+lift*18-hit*52-flight*26,s*hit*13,s*(lift*23+hit*9));
                Rotate(4+i,-s*walk*21+lift*24+flight*34,0,0);
                Rotate(6+i,5*wave+lift*25-hit*38,s*(lift*29-hit*41),s*(wave*4+lift*34-hit*29));
            }
            else if(maw)
            {
                Rotate(2+i,wave*6-lift*24-hit*35,s*(lift*24-hit*72),s*(lift*34-hit*11));
            }
            else
            {
                float lead=s==side?1:.32f;
                Rotate(2+i,wave*6-lead*(lift*44+hit*67),s*lead*(lift*33-hit*18),s*(lift*26+3*wave-hit*7));
            }
        }
    }
}
