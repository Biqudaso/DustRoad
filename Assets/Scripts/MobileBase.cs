using System.Collections.Generic;
using UnityEngine;

public sealed class MobileBase : MonoBehaviour
{
    [System.Serializable]
    class State
    {
        public bool bench, fridge, cot, lamp;
        public int meals;
        public float hunger, thirst, fatigue, infection;
        public int water = 3;
        public bool optic;
        public float charge=65;
    }
    State state=new State();
    RoadGame game;
    RoadTrade trade;
    DriveSim drive;
    GameObject bench, fridge, cot;
    Light lamp;
    readonly Dictionary<string,Material> palette=new Dictionary<string,Material>();
    bool open;
    float nextNeedsNotice;
    public bool HasOptic=>state.optic;
    public bool IsOpen=>open;
    public void TogglePanel()=>open=!open;
    string status="在西镇安装设备，开车为电池充电";
    Font font;
    bool Town=>WorldPlan.IsSafe(game.car.position);
    public string SaveState()=>JsonUtility.ToJson(state);
    public void Restore(string json)
    {
        if(string.IsNullOrEmpty(json)) return;
        state=JsonUtility.FromJson<State>(json)??new State();
        state.meals=Mathf.Clamp(state.meals,0,6);
        state.charge=Mathf.Clamp(state.charge,0,100);
        if(bench) Sync();
    }
    GameObject Module(string name)
    {
        var obj=new GameObject(name);
        obj.transform.SetParent(game.car.GetComponent<VehicleMotion>().BodyFrame,false);
        return obj;
    }
    Transform Part(GameObject module,string hex,float x,float y,float z,float w,float h,float d)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.layer=16;
        o.GetComponent<Collider>().enabled=false;
        Destroy(o.GetComponent<Collider>());
        o.transform.SetParent(module.transform,false);
        o.transform.localPosition=new Vector3(x,y,z);
        o.transform.localScale=new Vector3(w,h,d);
        if(!palette.TryGetValue(hex,out var m))
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            m=new Material(Shader.Find("Standard")){color=color};
            m.SetFloat("_Glossiness",.32f);
            m.enableInstancing=true;
            palette.Add(hex,m);
        }
        o.GetComponent<MeshRenderer>().sharedMaterial=m;
        return o.transform;
    }
    public void Setup(RoadGame g)
    {
        game=g; trade=g.GetComponent<RoadTrade>();drive=g.GetComponent<DriveSim>();
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei"},24);
        const string iron="34444b",edge="bcc5bd", orange="ec9c43",dark="1b2528",moss="5e705c";
        bench=Module("Service bench");
        fridge=Module("Cold locker");
        cot=Module("Folded stretcher");
        Part(bench,iron,-.973f,1.89f,.06f,.49f,.084f,1.36f);
        Part(bench,"b78456",-.973f,1.948f,.06f,.485f,.032f,1.36f);
        Part(bench,orange,-.725f,1.889f,.06f,.018f,.04f,1.36f);
        foreach(float z in new[]{-.57f,.69f})
            Part(bench,iron,-.815f,1.42f,z,.055f,.865f,.055f);
        Part(bench,dark,-1.05f,1.46f,.434f,.365f,.75f,.418f);
        for(int n=0;n<4;n++){
            Part(bench,"944c39",-.857f,1.2f+n*.176f,.434f,.032f,.157f,.385f);
            Part(bench,edge,-.834f,1.23f+n*.176f,.434f,.029f,.025f,.24f);
        }
        Part(bench,iron,-1.202f,2.159f,.09f,.047f,.39f,1.19f);
        for(int i=0;i<7;i++){
            float z=-.32f+.122f*i;
            Part(bench,edge,-1.167f,2.178f,z,.032f,.186f+i*.012f,.025f);
            Part(bench,i%2==0?orange:dark,-1.16f,2.113f,z,.045f,.11f,.049f);
            Part(bench,edge,-1.16f,2.27f+i*.006f,z,.04f,.04f,.078f);
        }
        Part(fridge,"8fa9a0",-1.003f,1.41f,-.173f,.411f,.79f,.634f);
        Part(fridge,dark,-.79f,1.41f,-.173f,.025f,.748f,.61f);
        Part(fridge,"e5dfcc",-.761f,1.41f,-.173f,.04f,.711f,.567f);
        Part(fridge,iron,-.725f,1.61f,.037f,.04f,.191f,.033f);
        for(int i=0;i<4;i++)Part(fridge,iron,-.739f,1.12f+i*.028f,-.17f,.013f,.011f,.39f);
        Part(cot,iron,-1.163f,2.674f,.07f,.11f,.493f,1.32f);
        Part(cot,moss,-1.07f,2.674f,.07f,.126f,.447f,1.285f);
        Part(cot,"e9d5aa",-1.001f,2.674f,.46f,.094f,.349f,.347f);
        foreach(float z in new[]{-.396f,.321f}){
            Part(cot,"7c4c39",-.95f,2.675f,z,.031f,.523f,.066f);
            Part(cot,edge,-.929f,2.642f,z,.015f,.085f,.103f);
        }
        var housing=Module("Cabin lantern");
        Part(housing,iron,-.56f,2.99f,.07f,.095f,.103f,.81f);
        Part(housing,"f6d692",-.56f,2.94f,.07f,.082f,.043f,.76f);
        lamp=housing.AddComponent<Light>();
        // Lamp has its own local offset; keep housing geometry aligned with the ceiling.
        lamp.enabled=false;
        housing.transform.localPosition=new Vector3(-.39f,2.79f,-.36f);
        foreach(Transform t in housing.transform)t.localPosition-=housing.transform.localPosition;
        lamp.type=LightType.Point;lamp.range=4;lamp.intensity=2.8f;lamp.color=new Color(1,.78f,.48f);
        Sync();
    }
    void Sync()
    {
        bench.SetActive(state.bench);
        fridge.SetActive(state.fridge);
        cot.SetActive(state.cot);
        lamp.enabled=state.lamp && state.charge>0;
    }
    string Install(ref bool built,int price)
    {
        if(!Town) return "安装需要返回西镇";
        if(game.cash<price)return "现金不足";
        game.cash-=price;built=true;
        return "设备已固定在左侧舱壁";
    }
    string Act(int key)
    {
        switch(key)
        {
            case 1:
                if(!state.bench)return Install(ref state.bench,180);
                if(state.charge<15)return "电量不足";
                var c=game.Cond;
                if(!c.PatchWheel() && c.engineHp>=100 && game.armor>=100)return "车辆状态良好";
                c.engineHp=Mathf.Min(100,c.engineHp+25);
                game.armor=Mathf.Min(100,game.armor+20);
                state.charge-=15;drive.MakeNoise(18);
                return "完成检修，金属敲击声可能引来怪物";
            case 2:
                if(!state.fridge)return Install(ref state.fridge,100);
                if(state.meals>4)return "冷藏柜需要两个空位";
                if(!trade.ConsumeCargo(5))return "先将罐头食品装上货架";
                state.meals=Mathf.Min(6,state.meals+2);
                return "已分装罐头";
            case 3:
                if(!state.cot)return Install(ref state.cot,140);
                if(!game.Sky.IsNight)return "仅夜间可以过夜";
                if(!Town && (!string.IsNullOrEmpty(drive.Threat) || game.armor<50 || Weather.Current!="晴"))
                    return "野营需晴天、装甲至少 50 且附近无威胁";
                if(state.meals<1 || state.charge<20)return "过夜需要 1 餐和 20 电量";
                state.meals--;state.charge-=20;state.fatigue=0;state.hunger=Mathf.Max(0,state.hunger-40);
                game.Sky.AddHours(Mathf.Repeat(31-game.Sky.hour,24));
                game.hp=Mathf.Min(100,game.hp+35);
                return "休息至次日早上 07:00";
            case 4:
                if(state.meals==0 || (game.hp>=100 && state.hunger<1))return "无存餐或生命已满";
                state.hunger=Mathf.Max(0,state.hunger-70);state.meals--;game.hp=Mathf.Min(100,game.hp+20);
                return "已进食，恢复生命";
            case 5:
                if(state.charge<1 && !state.lamp)return "电量不足";
                state.lamp=!state.lamp;return state.lamp?"舱灯开启":"舱灯关闭";
            default:
                if(game.fuel<4 || state.charge>=100)return "油量不足或已充满";
                game.fuel-=4;state.charge=Mathf.Min(100,state.charge+35);
                drive.MakeNoise(25);
                return "发电机充电完成，附近可能听到噪声";
        }
    }
    void Update()
    {
        if(!game || Time.timeScale==0 || game.paused || game.hp<=0)return;
        float dt=Time.deltaTime;
        state.hunger=Mathf.Min(100,state.hunger+dt*.043f);
        state.thirst=Mathf.Min(100,state.thirst+dt*.075f);
        state.fatigue=Mathf.Min(100,state.fatigue+dt*(game.driving?.023f:.042f));
        if(game.rounds.bleeding>0)state.infection=Mathf.Min(100,state.infection+dt*.55f);
        if(state.thirst>=95 || state.hunger>=95 || state.infection>=55 || state.fatigue>=95)
            game.hp=Mathf.Max(1,game.hp-dt*.06f);
        if(Time.time>nextNeedsNotice && (state.thirst>75 || state.hunger>75 || state.fatigue>75 || state.infection>40)){
            string need=state.infection>40?"感染加重，请回镇消毒":state.thirst>75?"口渴，请回车厢饮水":state.hunger>75?"饥饿，请回车厢进食":"疲劳，请停车休息";
            if(string.IsNullOrEmpty(game.message))game.Notice(need);
            nextNeedsNotice=Time.time+45;
        }
        float gain=game.driving?Mathf.Min(1,Mathf.Abs(drive.Speed)*.08f):0;
        state.charge=Mathf.Clamp(state.charge+Time.deltaTime*(gain-(state.lamp ? .14f : 0)),0,100);
        if(state.charge<=0){state.lamp=false;lamp.enabled=false;}
        if(!game.inside){open=false;return;}

        if(!open)return;
        if(Input.GetKeyDown(KeyCode.Alpha0)){
            if(state.bench && !state.optic && trade.ConsumeCargo(1)){state.optic=true;status="已组装步枪瞄具";}
            else status=state.optic?"瞄具已装配":"需要维修台及货架上的电子元件";
            return;
        }
        if(Input.GetKeyDown(KeyCode.Alpha7) && !Town && Mathf.Abs(game.car.position.x-1200)<48 && Mathf.Abs(game.car.position.z)<45){
            if(trade.ConsumeCargo(2)){game.cash+=95;game.karma++;status="东村诊所收到急救包，获得 95 元及 1 善意";}
            else status="诊所急需急救包，请先将它装上货架";
            return;
        }
        if(Input.GetKeyDown(KeyCode.Alpha8)){
            if(Town)state.water=4;
            if(state.water>0){state.water--;state.thirst=0;status="已饮水";}
            else status="水壶已空，进镇补水";
            return;
        }
        if(Input.GetKeyDown(KeyCode.Alpha9)){
            if(Town && game.cash>=20 && state.infection>0){game.cash-=20;state.infection=0;status="已在镇内消毒";}
            else status="消毒需在镇内，有感染且持有 20 元";
            return;
        }
        if(Town && game.Sky.IsNight && Input.GetKeyDown(KeyCode.Alpha7)){
            game.Sky.AddHours(Mathf.Repeat(31-game.Sky.hour,24));state.fatigue=0;status="在西镇休息至 07:00";return;
        }
        for(int i=1;i<=6;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i))){
            status=Act(i);Sync();break;
        }
    }
    void OnGUI()
    {
        if(!open || !game || !game.inside || Time.timeScale==0 || game.hp<=0)return;
        float scale=Mathf.Min(Screen.width/1200f,Screen.height/720f);
        var prior=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f),Quaternion.identity,Vector3.one*scale);
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=18,alignment=TextAnchor.MiddleLeft};
        void Row(int n,string text,Color color){
            style.normal.textColor=color;
            GUI.Label(new Rect(-282,-166+n*37,564,34),text,style);
        }
        Color amber=new Color(1,.79f,.42f);
        GUI.color=new Color(.039f,.083f,.1f,.97f);
        GUI.DrawTexture(new Rect(-300,-181,600,470),Texture2D.whiteTexture);
        GUI.color=Color.white;
        Row(0,$"行车营地     电量 {state.charge:0}%     存餐 {state.meals}/6     E 收起",amber);
        Row(1,state.bench?"1    检修发动机、装甲和一条轮胎    −15 电":"1    安装维修台    180 元",Color.white);
        Row(2,state.fridge?"2    将货架上的罐头分装为两餐":"2    安装冷藏柜    100 元",Color.white);
        Row(3,state.cot?"3    睡到 07:00    −1 餐   −20 电   恢复 35 生命":"3    安装折叠床    140 元",Color.white);
        Row(4,"4    吃一餐    恢复 20 生命",Color.white);
        Row(5,state.lamp?"5    关闭舱灯":"5    开启舱灯",Color.white);
        Row(6,"6    启动发电机    −4 升燃油    +35 电",Color.white);
        Row(7,status,amber);
        Row(8,Town && game.Sky.IsNight?"7    西镇安全区免费休息至 07:00":"面板开启期间时间继续流逝",new Color(.54f,.81f,.74f));
        Row(9,$"饥饿 {state.hunger:0}   口渴 {state.thirst:0}   疲劳 {state.fatigue:0}   感染 {state.infection:0}",Color.white);
        Row(10,$"8   饮水（余 {state.water}）/ 镇内补水     9   镇内消毒 20 元",Color.white);
        Row(11,"0   组装步枪瞄具     7   东村诊所交付急救包",Color.white);
        GUI.matrix=prior;
    }
    void OnDestroy()
    {
        foreach(var m in palette.Values)Destroy(m);
        if(font)Destroy(font);
    }
}

