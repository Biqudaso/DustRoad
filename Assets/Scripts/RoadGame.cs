using UnityEngine;
using UnityEngine.SceneManagement;

public class RoadGame : MonoBehaviour
{
    public static readonly Vector3 Stop = new Vector3(74,0,3.4f);
    public Transform car, person;
    public bool driving = true, spikes, tires, engine;
    public float hp = 100, armor = 100;
    public string passenger = "waiting", weapon = "";
    public bool hasFlame, hasRotary,hasRifle,hasScatter;
    public bool Armed=>weapon=="枪" || weapon=="步枪" || weapon=="霰弹枪";
    public string VehicleArms=>hasFlame && hasRotary?"喷火器 + 加特林":hasFlame?"喷火器":hasRotary?"加特林":"";
    public RoofUnit rotary,flamer;
    public CombatFX effects;
    public int karma, cash = 1000;
    public Camera view;
    public GameObject spikeKit, gunKit, flameKit;
    public Transform gun, knife;
    public bool inside, suspension, firstPerson=true;
    public bool crouching, flashlight;
    public float fuel=200;
    public int ammo=80;
    public Loadout rounds=new Loadout();
    public VehicleCondition Cond { get; private set; }
    public Scavenging Scav { get; private set; }
    public DayNight Sky { get; private set; }
    public Ambience Sound { get; private set; }
    VehicleMotion motion;
    public int Load => trade ? trade.Count : 0;
    public float Capacity => tank ? 260 : 200;
    public bool tank;
    public Refueling Refuel {get;private set;}
    public bool HoldingNozzle => Refuel && Refuel.Holding;
    private DriverView hands;
    public bool Carrying => trade && trade.Carrying;
    public string message { get; private set; }
    public Transform Actor => driving ? car : person;
    public bool paused { get; private set; }
    float until;
    Atlas atlas;
    DriveSim sim;
    RoadTrade trade;
    float yaw, pitch = 7;
    float lastLook;
    float followDistance = 8.4f;
    Vector3 followOffset;
    bool wasDriving = true;
    public Quaternion Heading => Quaternion.Euler(0, yaw, 0);

    public GameObject Model(string model, Vector3 position)
    {
        var prefab = Resources.Load<GameObject>("Actors/" + model);
        var obj = Instantiate(prefab, position, Quaternion.identity);
        if (model=="Zombie" || model=="Person")
            obj.AddComponent<RoadMotion>().infected = model=="Zombie";
        GetComponent<PatrolDetail>()?.Dress(obj,model);
        return obj;
    }

    public void Notice(string text)
    {
        message = text;
        until = Time.time + 2.5f;
    }

    void Start()
    {
        Debug.Log($"Starting supplies: cash={cash} fuel={fuel} capacity={Capacity}");
        Time.timeScale = 1;
        Application.targetFrameRate = 60;
        atlas = GetComponent<Atlas>();
        sim = GetComponent<DriveSim>();
        trade = GetComponent<RoadTrade>();
        gameObject.AddComponent<PatrolDetail>().Setup(this);
        trade.Setup(this);
        foreach (var sign in FindObjectsByType<TextMesh>())
            sign.GetComponent<MeshRenderer>().sharedMaterial.mainTexture = sign.font.material.mainTexture;
        motion = car.gameObject.AddComponent<VehicleMotion>();
        motion.sim = sim;
        effects=gameObject.AddComponent<CombatFX>();
        effects.Setup(this);
        rotary=new RoofUnit(gunKit,false);
        flamer=new RoofUnit(flameKit,true);
        RoofUnit.Ram(spikeKit);
        Cond = car.gameObject.AddComponent<VehicleCondition>();
        Cond.Setup(this, sim, motion);
        var pose = person.gameObject.AddComponent<RoadMotion>();
        pose.trade = trade;
        pose.sim = sim;
        pose.game = this;
        pose.gun = gun;
        pose.knife = knife;
        yaw = car.eulerAngles.y;
        hands=gameObject.AddComponent<DriverView>();
        hands.Setup(this,sim);
        Refuel=gameObject.AddComponent<Refueling>();
        Refuel.Setup(this);
        Scav=gameObject.AddComponent<Scavenging>();
        Scav.Setup(this);
        trade.Scav=Scav;
        Sky=gameObject.AddComponent<DayNight>();
        Sky.Setup(this);
        Understory.Install(this);
        gameObject.AddComponent<Haven>();
        Sound=gameObject.AddComponent<Ambience>();
        Sound.Setup(this);
        lastLook = Time.time;
        Cursor.lockState = CursorLockMode.Locked;
        sim.Seat(this);
        gameObject.AddComponent<VisualSettings>();
        gameObject.AddComponent<MobileBase>().Setup(this);
        gameObject.AddComponent<Journey>().Setup(this);
        gameObject.AddComponent<RearMirror>();
        gameObject.AddComponent<Occupants>().Setup(this);
        gameObject.AddComponent<TripSave>().Setup(this);
    }

    public void Injure(float amount,Vector3 source)
    {
        if(amount<=0 || hp<=0 || inside || driving)return;
        hp=Mathf.Max(0,hp-amount);
        if(amount>=12 && hp>0){rounds.bleeding=24;Notice("伤口流血 · 按 B 包扎或使用急救包");}
        var chest=person.position+Vector3.up*(crouching?.88f:1.24f);
        effects.Wound(chest,person.position-source,true);
    }

    public void RestoreLook(float angle){yaw=angle;wasDriving=driving;lastLook=Time.time;}
    public void FaceSeat()
    {
        yaw=car.eulerAngles.y+(inside?180:0);
        pitch=7;
        followOffset=Vector3.zero;
        wasDriving=driving;
    }

    void Update()
    {
        if (!paused && hp>0 && !atlas.Open && trade.ShopInput()) return;
        if (!paused && hp>0 && (Input.GetKeyDown(KeyCode.M) || (atlas.Open && Input.GetKeyDown(KeyCode.Escape))))
        {
            atlas.Toggle();
            Time.timeScale=atlas.Open ? 0 : 1;
            Cursor.lockState=atlas.Open ? CursorLockMode.None : CursorLockMode.Locked;
            return;
        }
        if (atlas.Open) return;
        if (Input.GetKeyDown(KeyCode.Escape) && hp > 0)
        {
            paused = !paused;
            Time.timeScale = paused ? 0 : 1;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        }
        if (paused || hp <= 0)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                Time.timeScale = 1;
                SceneManager.LoadScene(0);
            }
            if (Input.GetKeyDown(KeyCode.Q)) Application.Quit();
            return;
        }
        if (Time.time > until) message = "";
        if (Input.GetKeyDown(KeyCode.V)) firstPerson=!firstPerson;
        if (!driving && Input.GetKeyDown(KeyCode.L)) { flashlight=!flashlight; Notice(flashlight?"手电筒 开":"手电筒 关"); }
        if (Input.GetKeyDown(KeyCode.F12))
        {
            string shot = System.IO.Path.Combine(Application.persistentDataPath, "shot_" + System.DateTime.Now.ToString("HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(shot);
            Debug.Log("Screenshot: " + shot);
        }
        if (Input.GetKeyDown(KeyCode.C) && !driving && !inside) crouching=!crouching;
        if (driving || inside) crouching=false;
        if(rounds.bleeding>0){
            float loss=Mathf.Min(rounds.bleeding,Time.deltaTime);
            rounds.bleeding-=loss;if(hp>1)hp=Mathf.Max(1,hp-loss*.48f);
            if(Input.GetKeyDown(KeyCode.B) && !driving){
                if(rounds.dressings>0){rounds.dressings--;rounds.bleeding=0;hands.ShowDressing();Sound.Play(Ambience.Sfx.Click,.38f,.82f);Notice("已止血 · 剩余绷带 "+rounds.dressings);}
                else Notice("绷带用尽 · 使用急救包");
            }
        }
        bool panel=inside&&GetComponent<MobileBase>().IsOpen;
        if(!panel)trade.ReadSlots();
        rounds.Tick(this,!panel&&Input.GetMouseButton(1),!panel&&Input.GetKeyDown(KeyCode.R));
        float sensitivity=1-.45f*rounds.aim;
        float look = Input.GetAxisRaw("Mouse X")*sensitivity;
        yaw += look * 3;
        pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2*sensitivity, firstPerson || inside || rounds.aim>.01f ? -58 : 4, firstPerson || inside ? 72 : 47);
        if (Mathf.Abs(look) > .02f) lastLook = Time.time;
        if (driving && rounds.aim<.02f && !Input.GetMouseButton(0) && Time.time > lastLook + 1.2f)
            yaw = Mathf.LerpAngle(yaw, car.eulerAngles.y, 1 - Mathf.Exp(-5 * Time.deltaTime));
        float priorAngle = car.eulerAngles.y;
        sim.Tick(this, Mathf.Min(Time.deltaTime, .05f));
        if(driving)flashlight=false;
        if(driving) yaw+=Mathf.DeltaAngle(priorAngle,car.eulerAngles.y);
        trade.Tick(this);
        spikeKit.SetActive(spikes);
        gunKit.SetActive(hasRotary);
        flameKit.SetActive(hasFlame);
    }

    void LateUpdate()
    {
        bool eye = firstPerson || inside;
        hands.Show(eye);
        float grade = driving ? Vector3.SignedAngle(Heading*Vector3.forward,Vector3.ProjectOnPlane(Heading*Vector3.forward,Relief.Normal(car.position)),Heading*Vector3.right) : 0;
        if (eye)
        {
            var point=driving ? car.TransformPoint(-.58f,2.28f,2.38f) : person.position+Vector3.up*(crouching?1.08f:1.63f);
            view.fieldOfView=Mathf.Lerp(driving?80:76,weapon=="步枪"?(GetComponent<MobileBase>().HasOptic?34:49):56,rounds.aim);
            view.transform.SetPositionAndRotation(point,Quaternion.Euler(pitch+grade,yaw,0));
            wasDriving=driving;
            followOffset=Vector3.zero;
            return;
        }
        view.fieldOfView=Mathf.Lerp(59,44,rounds.aim);
        if (driving != wasDriving)
        {
            wasDriving = driving;
            followOffset = (driving ? person : car).position - Actor.position;
        }
        float blend = 1 - Mathf.Exp(-10 * Time.deltaTime);
        followOffset = Vector3.Lerp(followOffset, Vector3.zero, blend);
        bool indoors = Scav != null && Scav.Indoors;
        followDistance = Mathf.Lerp(followDistance, driving ? 11.5f : crouching ? 3.6f : indoors ? 2.05f : Mathf.Lerp(4.3f,2.15f,rounds.aim), blend);
        var anchor = Actor.position + Vector3.up * (driving ? 2.42f : crouching ? .98f : 1.42f);
        var rotation = Quaternion.Euler(pitch+grade, yaw, 0);
        var shoulder = followOffset + (driving ? Vector3.zero : Heading * Vector3.right * .48f);
        var cameraPoint=FollowPoint(anchor,shoulder,rotation*Vector3.back,followDistance);
        // Hide the player's head if a wall pushes the camera onto the actor.
        if(!driving && (cameraPoint-anchor).sqrMagnitude<.32f*.32f)view.cullingMask&=~(1<<15);
        view.transform.SetPositionAndRotation(cameraPoint, rotation);
    }

    internal Vector3 FollowPoint(Vector3 anchor,Vector3 shoulder,Vector3 back,float reach)
    {
        int mask=driving ? 1<<8 : (1<<8)|(1<<11);
        float halfHeight=view.nearClipPlane*Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad);
        float radius=Mathf.Max(.24f,Mathf.Sqrt(view.nearClipPlane*view.nearClipPlane+
            halfHeight*halfHeight*(1+view.aspect*view.aspect))+.015f);
        // SphereCast ignores colliders overlapping the start. Never begin the
        // backwards sweep at an unchecked shoulder offset or inside a wall.
        if(Physics.CheckSphere(anchor,radius,mask,QueryTriggerInteraction.Ignore))return anchor;
        var pivot=anchor;
        float shift=shoulder.magnitude;
        if(shift>.0001f){
            var side=shoulder/shift;
            if(Physics.SphereCast(anchor,radius,side,out var sideHit,shift,mask,QueryTriggerInteraction.Ignore))
                shift=Mathf.Max(0,sideHit.distance-.025f);
            pivot+=side*shift;
        }
        if(Physics.SphereCast(pivot,radius,back,out var hit,reach,mask,QueryTriggerInteraction.Ignore))
            reach=Mathf.Max(0,hit.distance-.035f);
        var point=pivot+back*reach;
        // The two sweeps can skirt a corner and still obscure the actor.
        var offset=point-anchor;
        if(offset.sqrMagnitude>.0001f&&Physics.SphereCast(anchor,radius,offset.normalized,out var cross,offset.magnitude,mask,QueryTriggerInteraction.Ignore))
            point=anchor+offset.normalized*Mathf.Max(0,cross.distance-.025f);
        return point;
    }
}










