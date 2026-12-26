using UnityEngine;

public sealed partial class CombatFX
{
    ParticleSystem droplets,marks;
    Texture2D spatter;
    static readonly int WoundPulse=Shader.PropertyToID("_WoundPulse");
    float woundedAt=-10,impactSide;

    void PrepareWounds()
    {
        droplets=Emitter("FlarePuff",false,false);
        var flight=droplets.main;
        flight.gravityModifier=1.22f;
        flight.maxParticles=260;
        var dr=droplets.GetComponent<ParticleSystemRenderer>();
        dr.renderMode=ParticleSystemRenderMode.Stretch;
        dr.velocityScale=.031f;
        dr.lengthScale=1.15f;

        // One shared irregular splatter sprite. Separate its RNG from the simulation.
        const int dim=128;
        var dots=new Color32[dim*dim];
        var rng=new System.Random(773);
        float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
        for(int i=0;i<57;i++){
            float angle=R(0,6.2832f),d=i<13?R(0,15):R(17,52);
            float cx=64+Mathf.Cos(angle)*d, cy=64+Mathf.Sin(angle)*d;
            float radius=i<13?R(7,16):R(1,4);
            for(int x=Mathf.Max(0,(int)(cx-radius-2));x<Mathf.Min(dim,cx+radius+2);x++)
            for(int y=Mathf.Max(0,(int)(cy-radius-2));y<Mathf.Min(dim,cy+radius+2);y++){
                float dist=Mathf.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy));
                byte value=(byte)(255*Mathf.Clamp01(radius+.5f-dist+R(-.8f,.8f)));
                if(value>dots[x+y*dim].r)dots[x+y*dim]=new Color32(value,0,0,255);
            }
        }
        spatter=new Texture2D(dim,dim,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp};
        spatter.SetPixels32(dots);spatter.Apply(true,true);
        marks=Emitter("CloudPuff",false,false);
        var stamp=marks.main;
        stamp.startRotation3D=true;
        stamp.maxParticles=36;
        var size=marks.sizeOverLifetime;
        size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
            new Keyframe(0,0),new Keyframe(.03f,0),new Keyframe(.046f,1),new Keyframe(1,1)));
        var mr=marks.GetComponent<ParticleSystemRenderer>();
        mr.sharedMaterial.mainTexture=spatter;
        mr.alignment=ParticleSystemRenderSpace.World;
        mr.allowRoll=false;
    }

    public void Wound(Vector3 point,Vector3 direction,bool player)
    {
        if(!g || !g.view)return;
        var camera=g.view.transform;
        var axis=direction.sqrMagnitude>.001f?direction.normalized:Vector3.forward;
        if(player){
            woundedAt=Time.time;
            impactSide=-Vector3.Dot(axis,camera.right);
        }
        if((camera.position-point).sqrMagnitude>85*85)return;
        var state=Random.state;
        var origin=point-axis*.23f;
        for(int i=0;i<14;i++){
            var v=axis*(i<6?-1.35f:1.85f)+Random.insideUnitSphere*1.62f+Vector3.up*.59f;
            var tint=new Color(Random.Range(.36f,.67f),.022f,.018f,.96f);
            Emit(droplets,origin+Random.insideUnitSphere*.095f,v,Random.Range(.031f,.094f),Random.Range(.21f,.48f),tint);
            if(i<4)Emit(dust,origin,v*.58f,.33f,.24f,new Color(.46f,.026f,.019f,.64f));
        }
        var p=Relief.Ground(point+axis*.23f);
        if(!Relief.Water(p) && Mathf.Abs(point.y-p.y)<3.6f){
            var normal=Relief.Normal(p);
            if(Physics.Raycast(p+Vector3.up*.45f,Vector3.down,out var floor,.51f,1<<8,QueryTriggerInteraction.Ignore)
                && floor.normal.y>.75f && floor.point.y>p.y){
                p=floor.point;normal=floor.normal;
            }
            Quaternion q=Quaternion.FromToRotation(Vector3.forward,normal)*Quaternion.AngleAxis(Random.Range(0,360),Vector3.forward);
            marks.Emit(new ParticleSystem.EmitParams{
                position=p+normal*.037f,rotation3D=q.eulerAngles,velocity=Vector3.zero,
                startSize=Random.Range(.52f,.88f),startLifetime=Weather.RainAmount>.35f?5:11,
                startColor=new Color(.23f,.018f,.013f,.81f)
            },1);
        }
        Random.state=state;
    }

    void WoundFeedback()
    {
        float age=Time.time-woundedAt;
        float fade=Mathf.Clamp01(1-age/.78f);
        Shader.SetGlobalVector(WoundPulse,new Vector4(fade*fade,impactSide,Mathf.Clamp01((40-g.hp)/36f)*(.76f+.24f*Mathf.Sin(Time.time*4.8f)),0));
        if(age>=.29f || g.driving || g.inside)return;
        float kick=Mathf.Sin(age*23)*Mathf.Exp(-age*11);
        g.view.transform.Rotate(-2.25f*kick,-impactSide*kick,1.6f*impactSide*kick,Space.Self);
    }
}
