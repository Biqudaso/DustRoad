using UnityEngine;
public sealed partial class Combat
{
    readonly AudioClip[,] calls=new AudioClip[System.Enum.GetValues(typeof(Breed)).Length,6];
    readonly int[,] callSequence=new int[System.Enum.GetValues(typeof(Breed)).Length,3];
    float nextAmbient,nextAttackVoice,nextDeathVoice;
    readonly string[] families={"Boot","Paw","Claw","Drag","Silt","Brush"};
    readonly AudioClip[,] steps=new AudioClip[6,3];
    void Footfall(Enemy e,float distance)
    {
        float moved=Flat(e.pos,e.lastFoot);
        e.lastFoot=e.pos;
        if(distance>32 || moved<.0001f || moved>2 || e.dormant || e.clinging || e.submerged ||
           e.impulse.sqrMagnitude>.04f || e.stunUntil>Time.time)return;
        bool drag=e.breed==Breed.Maw || e.breed==Breed.Sickle;
        bool heavy=e.breed==Breed.Behemoth || e.breed==Breed.Bear;
        bool claw=e.breed==Breed.Hook || e.breed==Breed.Crawler;
        float speed=moved/Mathf.Max(.001f,Time.deltaTime);
        float stride=drag?1.72f:heavy?1.12f:claw?.63f:.76f;
        e.traveled+=moved;
        if(Time.time<e.nextStep || e.traveled<stride*Mathf.Lerp(.93f,1.66f,Mathf.Clamp01(speed/7)))return;
        e.nextStep=Time.time+(drag?.41f:claw?.105f:.15f);
        e.traveled=0;
        if(!e.feet)
        {
            var o=new GameObject("Ground contact");
            o.transform.SetParent(e.body,false);
            o.transform.localPosition=Vector3.up*.15f;
            var a=e.feet=o.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=1;a.dopplerLevel=0;
            a.rolloffMode=AudioRolloffMode.Linear;a.minDistance=1.5f;
            a.maxDistance=heavy?32:claw?25:22;
        }
        int type=drag?3:heavy?1:claw?2:0;
        bool road=WorldPlan.Distance(new Vector2(e.pos.x,e.pos.z))<4.6f;
        bool wet=Weather.Wetness>.52f || WorldPlan.Region(e.pos)=="沼泽";
        bool occluded=Physics.Linecast(e.pos+Vector3.up,g.view.transform.position,(1<<8)|(1<<14));
        float gain=(occluded?.32f:1)*(g.driving||g.inside?.6f:1)*Mathf.Lerp(.36f,.72f,Mathf.Clamp01(speed/6));
        int v=++e.sequence%3;
        e.feet.pitch=Random.Range(.94f,1.055f)*(heavy?.83f:e.breed==Breed.Sickle?1.29f:1);
        AudioClip Clip(int family)=>steps[family,v]??=Resources.Load<AudioClip>("Drive/"+families[family]+v);
        e.feet.PlayOneShot(Clip(type),gain*(heavy?1.14f:drag?.72f:1));
        if(!road || wet)e.feet.PlayOneShot(Clip(wet?4:5),gain*.42f);
    }
    void Voice(Enemy e,int action)
    {
        if(e.submerged||e.dormant||Time.time<e.voiceUntil && action!=2)return;
        float dist=Vector3.Distance(e.chest,g.view.transform.position);
        if(dist>(action==0?27:42))return;
        if(action==0 && (Time.time<nextAmbient||e.voice && e.voice.isPlaying))return;
        if(action==1 && Time.time<nextAttackVoice && dist>3)return;
        if(action==2 && Time.time<nextDeathVoice){if(e.voice)e.voice.Stop();return;}
        if(!e.voice)
        {
            var mount=new GameObject("Call").transform;
            mount.SetParent(e.body,false);
            mount.position=e.chest;
            var a=e.voice=mount.gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=1;a.dopplerLevel=.12f;
            a.rolloffMode=AudioRolloffMode.Linear;a.minDistance=2;
            e.filter=mount.gameObject.AddComponent<AudioLowPassFilter>();
        }
        int variant=callSequence[(int)e.breed,action]++ & 1;
        ref AudioClip call=ref calls[(int)e.breed,action*2+variant];
        if(!call)call=Resources.Load<AudioClip>("Calls/"+e.breed+action+(variant==0?"A":"B"));
        if(!call)call=Resources.Load<AudioClip>("Calls/"+e.breed+action);
        if(!call)return;
        bool blocked=Physics.Linecast(e.chest,g.view.transform.position,(1<<8)|(1<<14));
        e.filter.cutoffFrequency=blocked?860:g.inside||g.driving?1880:Mathf.Lerp(6400,2400,dist/42);
        e.voice.clip=call;
        e.voice.maxDistance=action==0?28:43;
        e.voice.volume=(blocked?.27f:1)*(g.driving||g.inside?.72f:1)*(action==0?.24f:action==1?.54f:.39f);
        e.voice.pitch=Random.Range(.968f,1.034f);
        e.voice.Play();
        e.voiceUntil=Time.time+(action==0?.09f:1.05f);
        nextAmbient=Time.time+(action==0?Random.Range(3.1f,5.1f):1.85f);
        if(action==1)nextAttackVoice=Time.time+.29f;
        if(action==2)nextDeathVoice=Time.time+.24f;
    }
}
