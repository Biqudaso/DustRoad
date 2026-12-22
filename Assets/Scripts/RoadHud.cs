using UnityEngine;

public class RoadHud : MonoBehaviour
{
    RoadGame game;
    RoadTrade trade;
    DriveSim sim;
    Font font;
    GUIStyle label;
    readonly Color ink = new Color(.046f,.083f,.095f,.92f);
    readonly Color gold = new Color(1,.77f,.32f);
    readonly Color mint = new Color(.49f,.9f,.79f);
    readonly Color red = new Color(1,.45f,.32f);
    float width;

    void Awake()
    {
        game = GetComponent<RoadGame>();
        trade = GetComponent<RoadTrade>();
        sim = GetComponent<DriveSim>();
        font = Font.CreateDynamicFontFromOSFont(new []{"Microsoft YaHei","SimHei","Arial"}, 24);
    }

    void Panel(float x,float y,float w,float h,Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Text(float x,float y,float w,string text,Color tint,int size=17,bool centered=false)
    {
        label.fontSize = size;
        label.normal.textColor = tint;
        label.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,w,34),text,label);
    }

    void Pin(Vector3 p,string name,Color tint)
    {
        var pos = game.view.WorldToViewportPoint(p);
        float x = pos.x * width, y = (1-pos.y)*Screen.height*width/Screen.width;
        if ((p-game.Actor.position).sqrMagnitude>38*38) return;
        if (pos.z <= 0 || x < 48 || x > width-48 || y < 92 || y > 595) return;
        if(Physics.Linecast(game.view.transform.position,p,1<<8,QueryTriggerInteraction.Ignore))return;
        Panel(x-44,y-17,88,32,ink);
        Panel(x-44,y+14,88,2,tint);
        Text(x-44,y-19,88,name,tint,16,true);
    }

    void OnGUI()
    {
        var atlas=GetComponent<Atlas>();
        if (!game.car || atlas.Open || trade.DrawShop()) return;
        if (label == null) label = new GUIStyle(GUI.skin.label){font=font, padding=new RectOffset()};
        float scale = Mathf.Min(Screen.height / 720f, Screen.width / 1120f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
        width = Screen.width / scale;
        float bottom = Screen.height / scale;
        float x = game.Actor.position.x;
        bool town = WorldPlan.IsSafe(game.Actor.position);
        var sky = game.Sky;
        bool night = sky && sky.Night > .5f;
        Panel(20,18,246,112,ink);
        Panel(20,18,4,112,town?mint:night?new Color(.72f,.5f,1f):red);
        Text(37,23,225,town?"西镇   /   安全区":night?"野外   /   夜行者出没":"野外   /   尸群出没",town?mint:night?new Color(.78f,.66f,1f):red,19);
        Text(37,55,225,$"生命  {game.hp:0}     装甲  {game.armor:0}",Color.white);
        string clock = sky ? $"{sky.Clock} {sky.Phase}" : "";
        string shelter = game.Scav != null && game.Scav.Indoors ? " · 室内" : "";
        Text(37,84,226,$"{clock}{shelter}{(game.flashlight?" · 手电":"")}",night?new Color(.8f,.82f,1f):mint,16);
        // Stamina bar under the vitals panel
        float stamina = sim.Stamina;
        if(game.rounds.bleeding>0){
            Panel(20,168,246,32,ink);
            Text(28,170,235,game.driving?"流血 · 停车离座后包扎":$"流血   B 包扎   剩余 {game.rounds.dressings}",red,16);
        }
        Panel(20,136,246,27,ink);
        Panel(23,140,240*Mathf.Clamp01(stamina/100f),19,stamina<22?red:sim.Sprinting?gold:mint);
        Text(23,138,240,$"体力 {stamina:0}"+(game.crouching?" · 潜行":sim.Limp?" · 受伤":sim.Sprinting?" · 冲刺":""),ink,16,true);
        Panel(width-267,18,247,80,ink);
        Text(width-251,23,225,$"现金  {game.cash}     善意  {game.karma}",gold,19);
        Text(width-251,55,225,trade.Cargo,Color.white);
        if(game.Cond!=null)
        {
            Panel(width-267,102,247,30,ink);
            Text(width-251,103,228,game.Cond.Summary,game.Cond.BurstCount>0||game.Cond.EngineSmoking?red:new Color(.82f,.9f,.86f),15);
        }
        float middle=width/2;
        string area = WorldPlan.Region(game.Actor.position);
        Panel(middle-251,18,502,79,ink);
        Text(middle-243,20,486,$"{area}   {x:0} m    {Weather.Current}   油 {game.fuel:0}/{game.Capacity:0} L   弹 {game.ammo}",game.fuel<12?red:gold,16,true);
        Text(middle-245,55,490,atlas.Bearings(),mint,16,true);
        for(int i=0;i<WorldPlan.Pumps.Length;i++)
            Pin(Refueling.Station(i)+Vector3.up*4,Refueling.Staffed(i)?"收费油站":"免费油站",gold);
        if(game.HoldingNozzle)
        {
            Pin(game.Refuel.Port+Vector3.up*.31f,"加油口",mint);
            Panel(middle-160,bottom-177,320,9,ink);
            Panel(middle-160,bottom-177,320*game.fuel/game.Capacity,9,mint);
        }
        foreach(var poi in WorldPlan.Landmarks.Values) Pin(new Vector3(poi.x,2,poi.y+5),"物资点",mint);
        foreach(int site in new[]{170,300,560,760,980,1200}) Pin(new Vector3(site+5,2,6),"物资点",mint);
        var scav=GetComponent<Scavenging>();
        if(scav!=null)
        {
            foreach(var c in scav.Containers)
            {
                if(c.searched || (c.transform.position-game.Actor.position).sqrMagnitude>15*15) continue;
                Pin(c.transform.position+Vector3.up*1.95f,c.label,mint);
            }
        }
        if(game.driving)GetComponent<RearMirror>()?.Draw(width);
        if(!string.IsNullOrEmpty(sim.Threat)) Text(20,game.rounds.bleeding>0?204:172,560,sim.Threat,red,18);
        if(game.Armed || (!game.driving && !game.inside && game.firstPerson))
        {
            float cy=bottom*.5f;
            Panel(middle-1.5f,cy-1.5f,3,3,Color.white);
            if(game.Armed && !game.Carrying)
            {
                float r=(game.weapon=="霰弹枪"?14:7)*(1-.49f*game.rounds.aim)+game.effects.Kick*8;
                var mag=game.rounds;
                string gun=game.weapon=="枪"?"手枪":game.weapon;
                string caption=mag.Reloading?"换弹中":gun;
                Panel(width-222,bottom-208,200,47,ink);
                Text(width-217,bottom-204,190,$"{caption}    {mag.Count(game.weapon)} / {game.ammo}",mag.Count(game.weapon)==0?gold:Color.white,18);
                if(mag.Reloading)Panel(width-222,bottom-165,200*mag.Progress,4,mint);
                var tint=game.effects.Confirmed?gold:new Color(1,1,1,.74f);
                for(int side=-1;side<=1;side+=2){
                    Panel(middle+side*(r+2)-2.5f,cy-.7f,5,1.4f,tint);
                    Panel(middle-.7f,cy+side*(r+2)-2.5f,1.4f,5,tint);
                }
            }
        }
        Pin(new Vector3(-68,2,6),"枪械店",gold);
        Pin(new Vector3(-60,2,5),"集市",mint);
        Pin(new Vector3(-51,2,6),"改装店",gold);
        Pin(new Vector3(31,2,4),"物资点",gold);
        if(game.passenger=="waiting") Pin(RoadGame.Stop+Vector3.up*2.6f,"搭车人",mint);
        if(!game.driving && !game.inside && !game.HoldingNozzle) Pin(game.car.position+Vector3.up*2.5f,"车辆",mint);
        if(!game.HoldingNozzle) Pin(trade.Radio,trade.BeaconOnline?"已通电":"待供电",trade.BeaconOnline?mint:gold);
        var trip=game.GetComponent<Journey>();
        if(trip.RescueActive)Pin(trip.RescuePoint+Vector3.up*2.15f,trip.RescueLabel,mint);
        if(trip.Active)Pin(trip.Target+Vector3.up*1.55f,"空投",gold);
        string hint=trade.Carrying?trade.Hint(game):(scav!=null && scav.Hint!="" ? scav.Hint : trade.Hint(game));
        if(trip.Hint!="" && !game.Refuel.CanTake)hint=trip.Hint;
        if (hint=="")
        {
            if (game.passenger=="aboard") hint="乘客在车上    向西返回集市，按 E 送达";
            else if (town) hint=game.driving?"停车E 离座    或按 W 向东前往物资点":"靠近店铺查看商品，或进民居搜刮物资";
            else if (game.driving && Mathf.Abs(x-31)<11) hint="E 离座    靠近物资按 F 搬起，回车边按 F 装车";
            else if(game.fuel<12) hint="油量不足   地图青色免费，橙色收费，停车后下车取枪";
            else if(Mathf.Abs(game.Actor.position.z)<40 && x<95 && game.passenger=="waiting") hint="东侧 74 m 路肩有搭车人，靠近停车后按 E";
            else if(game.driving) hint=trade.BeaconOnline?"护林站已恢复通信    M 地图标记":"M 地图标记    可选任务 · 送旧蓄电池至镜湖护林站";
            else if(night) hint="天黑后夜行者成群出没 · 找有屋顶的房屋或回到车内躲避";
            else hint="返回西镇集市出售物资 · 路边建筑可进入搜刮";
        }
        bool belt=!game.driving && !game.inside && !game.HoldingNozzle;
        if(belt)
        {

            int slots=game.hasScatter?8:game.hasRifle?7:6;
            for(int slot=1;slot<=slots;slot++)
            {
                float left=middle-slots*58+(slot-1)*116;
                bool active=trade.Selected==slot;
                Panel(left,bottom-140,112,36,active?mint:ink);
                Text(left,bottom-139,112,(slot+"  ")+trade.LabelFor(slot),active?ink:Color.white,15,true);
            }
        }
        if(!string.IsNullOrEmpty(game.message))
        {
            Panel(middle-230,bottom-(belt?185:143),460,38,ink);
            Text(middle-230,bottom-(belt?183:141),460,game.message,mint,18,true);
        }
        Panel(20,bottom-94,width-40,76,ink);
        Text(40,bottom-92,width-80,hint,gold,19,true);
        var equipped=game.driving?game.VehicleArms:game.weapon;
        if (equipped=="") equipped=game.driving?"无车载武器":"徒手";
        string controls = game.HoldingNozzle ? "左键 开始 / 停止加油    E 在原机归还    F 收回油管" : game.inside ? "WASD 走动    E 互动    L 手电    3/7/8 选枪    左键射击    R 换弹" :
            game.driving ? $"WASD 驾驶    Shift 刹车   空格 手刹    E 离座    V 视角    3/7/8 选枪    1 收枪    {equipped} · 自动" :
            $"E 互动 / 使用    F 拾取 / 存取    滚轮 切换    空格 跳跃    L 手电    {(game.Carrying?"F 放下 / 装车":game.Armed?"左键射击  右键瞄准  R 换弹":"左键 "+equipped)}";
        Text(40,bottom-57,width-80,controls,Color.white,16,true);
        if(game.paused || game.hp<=0)
        {
            Panel(0,0,width,bottom,new Color(0,.04f,.06f,.78f));
            Text(0,bottom/2-58,width,game.paused?"旅途暂停":"未能生还",gold,28,true);
            Text(0,bottom/2+80,width,"Shift 冲刺 / 刹车    C 蹲下    Q 转动物资    K 雨刷    V 视角    M 地图    Tab 切换装备",mint,16,true);
            Text(0,bottom/2+45,width,"F5 手动保存     F9 读取手动档     F10 读取自动档     F6 画质 · "+VisualSettings.Label,mint,18,true);
            Text(0,bottom/2,width,(game.paused?"Esc 继续       ":"")+"R 重新出发       Q 退出",Color.white,20,true);
        }
    }
}










