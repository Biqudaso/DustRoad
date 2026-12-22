using UnityEngine;

public sealed class Ambience : MonoBehaviour
{
    public enum Sfx { Step, Thud, Door, Crash, Shot, Click, Splash }
    public static Ambience Instance { get; private set; }

    RoadGame game;
    DriveSim sim;
    AudioSource wind, rain, near, far;
    AudioClip stepClip, thudClip, doorClip, crashClip, shotClip, clickClip, splashClip;
    AudioClip windClip, rainClip;
    float stride, rpm=720, load;
    int gear;
    readonly float[] ratios={294,175,119,91,77};
    readonly int[] bands={720,1320,2040,2640};
    readonly AudioSource[] motors=new AudioSource[4];
    AudioSource air;
    AudioSource Loop(string id)
    {
        var s=Source(id,0);
        s.clip=Resources.Load<AudioClip>("Drive/"+id);
        s.loop=true;s.Play();
        return s;
    }
    void Motor(float speed,float dt)
    {
        bool running=game.fuel>0 && game.hp>0 && game.Cond.engineHp>0 && (game.driving || speed>.55f);
        float gas=game.driving?Input.GetAxisRaw("Vertical"):0;
        float target=gas*sim.Speed<-.3f?0:Mathf.Abs(gas);
        load=Mathf.Lerp(load,target,1-Mathf.Exp(-6*dt));
        if(sim.Speed<0)gear=0;
        else if(gear<4 && speed*ratios[gear]>2320)gear++;
        else if(gear>0 && speed*ratios[gear]<1170)gear--;
        float demand=Mathf.Clamp(speed*ratios[gear]+load*130,720+load*240,2640);
        rpm=Mathf.Lerp(rpm,demand,1-Mathf.Exp(-5.2f*dt));
        float gain=running?(.265f+.23f*load+.06f*speed/30)*(game.firstPerson?.84f:1):0;
        for(int i=0;i<4;i++)
        {
            int neighbour=Mathf.Clamp(rpm<bands[i]?i-1:i+1,0,3);
            float weight=neighbour==i?1:Mathf.InverseLerp(bands[neighbour],bands[i],rpm);
            motors[i].pitch=Mathf.Clamp(rpm/bands[i],.65f,1.52f)*(game.engine?.91f:1);
            motors[i].volume=Mathf.MoveTowards(motors[i].volume,gain*Mathf.Sqrt(weight),dt*2.8f);
        }
        air.pitch=.75f+.4f*rpm/2640;
        air.volume=Mathf.MoveTowards(air.volume,running?load*(game.engine?.18f:.085f):0,dt*.5f);
    }
    Vector3 lastPos;
    bool primed;

    const int Rate = 22050;

    static AudioClip Build(string name, float seconds, System.Func<float, float> wave)
    {
        int n = Mathf.Max(64, Mathf.CeilToInt(Rate * seconds));
        var data = new float[n];
        float peak = .001f;
        for (int i = 0; i < n; i++)
        {
            data[i] = wave(i / (float)Rate);
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        }
        float gain = .82f / peak;
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i] * gain, -1f, 1f);
        // Short fades keep one-shots from clicking.
        int fade = Mathf.Min(n / 8, Rate / 90);
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            data[i] *= k;
            data[n - 1 - i] *= k;
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Noise(float t)
    {
        float x = Mathf.Sin(t * 127.1f + 311.7f) * 43758.5453f;
        return (x - Mathf.Floor(x)) * 2f - 1f;
    }

    void BuildClips()
    {
        windClip=Resources.Load<AudioClip>("Drive/Slipstream");
        rainClip=Resources.Load<AudioClip>("Drive/Shower");
        stepClip = Make("Step", .16f, t =>
        {
            float env = Mathf.Exp(-t * 38f);
            return Mathf.Sin(2 * Mathf.PI * 78 * t * (1 - t * 1.5f)) * .8f * env + Noise(t * 420) * .35f * Mathf.Exp(-t * 70f);
        });
        thudClip = Make("Thud", .3f, t =>
        {
            float env = Mathf.Exp(-t * 16f);
            return Mathf.Sin(2 * Mathf.PI * 62 * t) * env + Noise(t * 190) * .3f * Mathf.Exp(-t * 50f);
        });
        doorClip = Make("Door", .42f, t =>
        {
            float creak = Mathf.Sin(2 * Mathf.PI * (180 + 130 * t) * t) * .25f * Mathf.Sin(Mathf.Clamp01(t / .36f) * Mathf.PI);
            float latch = Noise(t * 640) * .7f * Mathf.Exp(-t * 90f) + Mathf.Sin(2 * Mathf.PI * 95 * t) * .6f * Mathf.Exp(-t * 30f);
            return creak + latch;
        });
        crashClip = Make("Crash", .55f, t =>
        {
            float env = Mathf.Exp(-t * 9f);
            return Noise(t * 140) * .9f * env + Mathf.Sin(2 * Mathf.PI * 48 * t) * .9f * Mathf.Exp(-t * 12f)
                + Mathf.Sin(2 * Mathf.PI * 310 * t + 3 * Mathf.Sin(t * 60)) * .25f * Mathf.Exp(-t * 22f);
        });
        shotClip = Make("Shot", .3f, t =>
        {
            return Noise(t * 1600) * .9f * Mathf.Exp(-t * 42f) + Mathf.Sin(2 * Mathf.PI * 90 * t) * .7f * Mathf.Exp(-t * 24f);
        });
        clickClip = Make("Click", .05f, t => Noise(t * 1800) * .6f * Mathf.Exp(-t * 140f));
        splashClip = Make("Splash", .38f, t =>
        {
            return Noise(t * 360) * .7f * Mathf.Exp(-t * 13f) * (.6f + .4f * Mathf.Sin(t * 70));
        });
    }

    AudioClip Make(string name, float seconds, System.Func<float, float> wave) => Build(name, seconds, wave);

    AudioSource Source(string name, float volume)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = false;
        s.spatialBlend = 0;
        s.volume = volume;
        return s;
    }

    public void Setup(RoadGame g)
    {
        Instance = this;
        game = g;
        sim = g.GetComponent<DriveSim>();
        if (Object.FindAnyObjectByType<AudioListener>() == null)
            g.view.gameObject.AddComponent<AudioListener>();
        BuildClips();
        for(int i=0;i<4;i++)motors[i]=Loop("Six"+bands[i]);
        air=Loop("Intake");
        wind = Source("Wind", 0); wind.clip = windClip; wind.loop = true; wind.Play();
        rain = Source("Rain", 0); rain.clip = rainClip; rain.loop = true; rain.Play();
        near = Source("Near", 1);
        far = Source("Far", 1);
        lastPos = g.person.position;

    }

    public void Play(Sfx kind, float volume = 1f, float pitch = 1f)
    {
        var clip = Clip(kind);
        if (clip == null) return;
        near.pitch = pitch;
        near.PlayOneShot(clip, volume);
    }

    AudioClip Clip(Sfx kind) => kind switch
    {
        Sfx.Step => stepClip, Sfx.Thud => thudClip, Sfx.Door => doorClip, Sfx.Crash => crashClip,
        Sfx.Shot => shotClip, Sfx.Splash => splashClip, _ => clickClip
    };

    public static void Emit(Sfx kind, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (!Instance) return;
        Instance.PlayAt(kind, position, volume, pitch);
    }

    void PlayAt(Sfx kind, Vector3 position, float volume, float pitch)
    {
        var clip = Clip(kind);
        if (clip == null) return;
        Vector3 delta = position - game.view.transform.position;
        float distance = delta.magnitude;
        if (distance > 46f) return;
        float gain = volume * Mathf.Clamp01(1 - distance / 46f);
        if (gain < .02f) return;
        far.panStereo = Mathf.Clamp(Vector3.Dot(delta.normalized, game.view.transform.right), -1f, 1f) * .85f;
        far.pitch = pitch;
        far.PlayOneShot(clip, gain);
    }

    void Update()
    {
        if (!game || game.paused) return;
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        float speed=Mathf.Abs(sim.Speed);
        Motor(speed,dt);
        float rush = Mathf.Clamp01(speed / 30f);
        wind.volume = Mathf.MoveTowards(wind.volume, .04f + .22f * rush * rush + (DayNight.Instance ? .05f * DayNight.Instance.Night : 0), dt * .4f);
        wind.pitch = .8f + rush * .7f;
        rain.volume = Mathf.MoveTowards(rain.volume, .34f * Weather.RainAmount, dt * .6f);

        // Footsteps follow actual distance covered on foot, so sliding against walls is silent.
        Vector3 pos = game.person.position;
        if (primed && !game.driving && !game.inside && !sim.Airborne)
        {
            Vector3 delta = pos - lastPos; delta.y = 0;
            float moved = delta.magnitude;
            if (moved < 1.5f && moved > .0001f)
            {
                stride += moved;
                bool crouch = game.crouching;
                float strideLength = crouch ? 2.1f : Input.GetKey(KeyCode.LeftShift) && !sim.Limp ? 2.35f : 1.72f;
                if (stride >= strideLength)
                {
                    stride = 0;
                    string region = WorldPlan.Region(pos);
                    float vol = crouch ? .1f : sim.Limp ? .24f : rush > .1f || Input.GetKey(KeyCode.LeftShift) ? .4f : .26f;
                    if (region == "镜湖" || region == "湿地" || region == "沼泽") Play(Sfx.Splash, vol * .8f, Random.Range(.85f, 1.1f));
                    else Play(Sfx.Step, vol, Random.Range(.88f, 1.08f));
                }
            }
        }
        lastPos = pos;
        primed = true;

    }
}
