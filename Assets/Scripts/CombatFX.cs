using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(145)]
public sealed partial class CombatFX:MonoBehaviour
{
    ParticleSystem smoke,hot,streak,fire,dust;
    AudioSource gun,roof,hiss;
    readonly List<Material> materials=new List<Material>();
    RoadGame g;
    Light[] pulses=new Light[3];
    float[] lit=new float[3];
    float shot=-10,hit=-10,nextRush;
    public float Kick=>Mathf.Exp(-16*(Time.time-shot));
    public bool Confirmed=>Time.time-hit<.13f;
    readonly Transform[] glow=new Transform[3];
    readonly Material[] plume=new Material[3];
    Vector3 jet;
    DriverView hands;
    void SetupGlow(int index)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(o.GetComponent<Collider>());
        o.transform.SetParent(transform,false);
        glow[index]=o.transform;
        var renderer=o.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var m=plume[index]=new Material(Resources.Load<Shader>("Burn"));
        materials.Add(m);
        m.SetFloat("_Mode",index==2?1:0);
        m.SetTexture("_Noise",Resources.Load<Texture2D>("Mottled"));
        renderer.sharedMaterial=m;
        o.SetActive(false);
    }
    void Follow(int i,float fade)
    {
        var t=glow[i];
        var cam=g.view.transform;
        Vector3 src=i==0?hands.Muzzle.position:i==1?g.rotary.muzzle.position:g.flamer.muzzle.position;
        if(i==2)
        {
            var span=jet-src;
            if(span.sqrMagnitude<.04f)return;
            t.position=src+span*.5f;
            var perp=Vector3.Cross(span,cam.position-src);
            if(perp.sqrMagnitude>.00001f)
                t.rotation=Quaternion.LookRotation(Vector3.Cross(span,perp),perp);
            t.localScale=new Vector3(span.magnitude,1.35f,1);
        }
        else
        {
            t.SetPositionAndRotation(src+cam.forward*.026f,cam.rotation);
            t.localScale=Vector3.one*(i==0?g.weapon=="枪"?.208f:g.weapon=="步枪"?.315f:.45f:.48f)*Mathf.Lerp(.6f,1,fade);
        }
        t.gameObject.SetActive(true);
        pulses[i].transform.position=src+Vector3.up*.087f;
        plume[i].SetFloat("_Fade",fade);
    }
    public void Setup(RoadGame game)
    {
        g=game;
        PrepareWounds();
        smoke=Emitter("CloudPuff",false,true);
        dust=Emitter("CloudPuff",false,true);
        hot=Emitter("FlarePuff",true,false);
        fire=Emitter("CloudPuff",true,true);
        streak=Emitter("ShotTrail",true,false,true);
        for(int j=0;j<3;j++)
        {
            SetupGlow(j);
            var o=new GameObject("Flash bounce");
            o.transform.SetParent(transform,false);
            var l=pulses[j]=o.AddComponent<Light>();
            l.color=new Color(1,.53f,.19f);
            l.range=j==0?4.1f:6.4f;l.enabled=false;l.renderMode=LightRenderMode.ForcePixel;
        }
        gun=Sound("SideReport",game.view.transform,false);
        roof=Sound("RoofReport",game.gunKit.transform,true);
        hiss=Sound("FireRush",game.flameKit.transform,true);
    }
    AudioSource Sound(string id,Transform parent,bool spatial)
    {
        var s=parent.gameObject.AddComponent<AudioSource>();
        s.playOnAwake=false;s.clip=Resources.Load<AudioClip>(id);
        s.spatialBlend=spatial?.84f:0;s.dopplerLevel=0;
        s.minDistance=4;s.maxDistance=52;
        return s;
    }
    ParticleSystem Emitter(string id,bool add,bool grow,bool line=false)
    {
        var o=new GameObject(id);o.transform.SetParent(transform,false);
        var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.playOnAwake=false;main.loop=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=320;main.startSpeed=0;main.gravityModifier=line?.85f:0;
        var emission=ps.emission;emission.enabled=false;
        var shape=ps.shape;shape.enabled=false;
        var size=ps.sizeOverLifetime;size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,grow?.38f:1,1,grow?1.66f:.12f));
        var fade=ps.colorOverLifetime;fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(id=="CloudPuff"&&add?new Color(.97f,.11f,.014f):Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.74f,.37f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        var r=ps.GetComponent<ParticleSystemRenderer>();
        var mat=new Material(Resources.Load<Shader>("FXBillboard"));
        mat.mainTexture=Resources.Load<Texture2D>(id);
        mat.SetFloat("_Target",add?1:10);materials.Add(mat);r.sharedMaterial=mat;
        if(line){r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.018f;r.lengthScale=2.9f;}
        return ps;
    }
    void Emit(ParticleSystem ps,Vector3 p,Vector3 v,float size,float life,Color tint)
    {
        ps.Emit(new ParticleSystem.EmitParams{position=p,velocity=v,startSize=size,startLifetime=life,startColor=tint,rotation=ps==streak?0:Random.Range(0,360)},1);
    }
    void LightAt(int i,Vector3 p)
    {
        var l=pulses[i];lit[i]=Time.time;
        l.transform.position=p;l.enabled=true;l.intensity=i==0?1.6f:2.8f;
    }
    void LateUpdate()
    {
        WoundFeedback();
        if(!hands)hands=g.GetComponent<DriverView>();
        for(int i=0;i<3;i++)if(pulses[i].enabled || glow[i].gameObject.activeSelf){
            float age=(Time.time-lit[i])/(i==2?.155f:.076f);
            pulses[i].intensity=(i==0?1.6f:2.8f)*Mathf.Clamp01(1-age);
            pulses[i].enabled=age<1;
            if(age>=1)glow[i].gameObject.SetActive(false);
            else Follow(i,i==2?Mathf.Clamp01((1-age)*2.7f):Mathf.Clamp01((1-age)*1.62f));
        }
        if(Kick>.001f)
            g.view.transform.Rotate(-Kick*1.34f,.18f*Kick,-Kick*.29f,Space.Self);
    }
    public void Report(Vector3 p,Vector3 end,bool mounted,bool contact)
    {
        Vector3 v=(end-p).normalized;
        int idx=mounted?1:0;
        if(!mounted){shot=Time.time;if(contact)hit=Time.time;}
        var s=mounted?roof:gun;s.pitch=Random.Range(.94f,1.06f)*(mounted?1:g.weapon=="步枪"?1.14f:g.weapon=="霰弹枪"?.75f:1);s.PlayOneShot(s.clip,mounted?.46f:.78f);
        LightAt(idx,p+v*.2f);
        Color amber=new Color(1,.44f,.095f,.96f);
        for(int i=0;i<6;i++)
        {
            Vector3 jitter=Random.insideUnitSphere*.021f;
            Emit(hot,p+jitter+v*i*.034f,v*2.3f,.125f+i*.015f,.056f,i<3?new Color(1,.88f,.59f):amber);
        }
        for(int i=0;i<5;i++)
            Emit(smoke,p+v*.12f,v*Random.Range(.46f,1.73f)+Vector3.up*.31f+Random.insideUnitSphere*.25f,.19f,.63f,new Color(.56f,.53f,.48f,.28f));
        for(int i=0;i<6;i++)
            Emit(streak,p,v*Random.Range(3,6)+Random.insideUnitSphere*1.72f,.021f,.114f,amber);
        float d=Vector3.Distance(p,end);
        if(d>2.2f){
            float speed=Mathf.Min(170,d/.065f);
            Emit(streak,p+v*.32f,v*speed,.052f,Mathf.Min(.19f,(d-.32f)/speed),new Color(1,.76f,.34f,.86f));
        }
    }
    public void Impact(Vector3 p,Vector3 normal,bool metal)
    {
        for(int i=0;i<9;i++)
        {
            var v=normal*Random.Range(.6f,2.7f)+Random.insideUnitSphere*1.26f;
            Emit(dust,p,v,.14f,.38f,new Color(.38f,.33f,.27f,.58f));
            if(metal)Emit(streak,p,v*2.1f,.03f,Random.Range(.08f,.36f),new Color(1,.66f,.21f));
        }
    }
    public void Stream(Vector3 from,Vector3 to)
    {
        jet=to;
        if(Time.time>nextRush){nextRush=Time.time+.245f;hiss.PlayOneShot(hiss.clip,.58f);}
        LightAt(2,from+(to-from).normalized*.73f);
        float range=Vector3.Distance(to,from);
        Vector3 dir=(to-from).normalized;
        for(int i=0;i<20;i++)
        {
            float k=i/20f;
            var v=dir*24+Random.insideUnitSphere*2.15f+Vector3.up*1.56f;
            Emit(fire,from+dir*k*.88f,v,.58f+k*.85f,Mathf.Clamp((range-k*.88f)/24,.045f,.52f),new Color(1,.29f+.31f*k,.056f,.21f));
            if(i%4==0)Emit(hot,from+dir*k*.21f,v,.59f,.083f,new Color(1,.82f,.39f));
        }
        Emit(smoke,to,Vector3.up*2.4f,1.12f,.97f,new Color(.19f,.15f,.13f,.49f));
    }
    void OnDestroy(){
        Shader.SetGlobalVector(WoundPulse,Vector4.zero);
        if(spatter)Destroy(spatter);
        foreach(var mat in materials)Destroy(mat);
    }
}
