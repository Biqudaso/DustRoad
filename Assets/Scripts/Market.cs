using UnityEngine;

public partial class RoadTrade
{
    int counterId, choice;
    public bool Shopping=>counterId!=0;
    string receipt="";
    float receiptUntil;
    bool mouseGuard;
    Font counterFont;
    GUIStyle shopText;
    struct Stock
    {
        public int key,cost;
        public string name,info,art;
        public Stock(int k,string n,int c,string i,string a=null){ key=k;name=n;cost=c;info=i;art=a; }
    }
    static readonly Stock[] weapons={
        new Stock(1,"通用弹药",20,"补充 80 发备弹。随身枪械与车载加特林共用备弹。"),
        new Stock(2,"求生刀",25,"近身挥砍，无需弹药。适合在废墟中安静地清理落单目标。"),
        new Stock(3,"手枪",60,"12 发弹匣  /  换弹 1.24 秒\n适合城镇巷道和中距离交火。","Wayfarer"),
        new Stock(4,"自动步枪",145,"24 发弹匣  /  换弹 1.64 秒\n适合远距离连射，注意备弹消耗。","Ranger"),
        new Stock(5,"泵动霰弹枪",120,"6 发容量  /  逐发装填 0.55 秒\n近距离散射，可同时击中多个目标。","Scatter")
    };
    static readonly Stock[] garage={
        new Stock(1,"随车备胎",25,"补充一个备胎。停车后空手靠近爆胎按 E 更换。"),
        new Stock(4,"车身钢刺",45,"加装防撞钢刺，提升撞击伤害。可与两种炮塔叠装。"),
        new Stock(5,"喷火器",75,"近程自动炮塔。消耗油箱中的燃油，可和加特林同时运作。","RoofFlame"),
        new Stock(6,"加特林",90,"自动转向射击，优先拦截远处敌人。消耗公共备弹。","RoofGun"),
        new Stock(7,"越野轮胎",35,"提高轮胎抓地力，改善湿滑路面的操控。需要 2 点善意。"),
        new Stock(8,"强化引擎",55,"提高车速上限。实际速度仍受载重和路况影响。需要 2 点善意。"),
        new Stock(9,"重载悬挂",85,"减轻货厢载重对加速的影响，提高弯道抗侧翻能力。"),
        new Stock(0,"扩容油箱",65,"燃油容量从 200 升增加至 260 升。燃油需自行补充。")
    };
    static readonly Stock[] salvage={ new Stock(1,"整批出售",0,"收购手中物品和 12 米内的货厢物资。背包中的物品会保留。") };
    Stock[] Shelf=>counterId==1?weapons:counterId==2?garage:salvage;
    int Counter()
    {
        if(game.driving||game.inside||game.HoldingNozzle||(!Carrying && game.Cond && game.Cond.DoorAtPlayer()!=0)||(!Carrying&&AtPassengerStop(game)))return 0;
        var p=game.person.position;
        return Near(p,arms,4)?1:Near(p,mods,4)?2:Near(p,new Vector3(-60,0,5),3.8f)?3:0;
    }
    public void OpenShop(int id)
    {
        if(id==0||Counter()!=id||counterId!=0)return;
        counterId=id;choice=id==1?2:id==2?1:0;receipt="";
        Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    public void CloseShop()
    {
        counterId=0;Time.timeScale=1;Cursor.lockState=CursorLockMode.Locked;mouseGuard=true;
    }
    public bool ShopInput()
    {
        if(mouseGuard){
            mouseGuard=Input.GetMouseButton(0)||Input.GetMouseButton(1);
            if(mouseGuard)return true;
        }
        if(counterId==0){
            if(Input.GetKeyDown(KeyCode.E))OpenShop(Counter());
            return counterId!=0;
        }
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.E)||Counter()!=counterId){CloseShop();return true;}
        var shelf=Shelf;
        for(int i=0;i<shelf.Length;i++)
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+shelf[i].key)))choice=i;
        float wheel=Input.mouseScrollDelta.y;
        if(wheel!=0)choice=(choice+(wheel>0?-1:1)+shelf.Length)%shelf.Length;
        if(Input.GetKeyDown(KeyCode.Return))Purchase(shelf[choice].key);
        return true;
    }
    int Quote(out int count)
    {
        int price=0;count=0;
        if(hand){price+=values[hand];count++;}
        if(Near(game.car.position,market,12))
            foreach(var item in trunk){price+=values[item];count++;}
        return price;
    }
    string Block(Stock s)
    {
        if(counterId==3)return Quote(out _)>0?null:Count>0?"请把车停在集市 12 米内":"暂无可售物资";
        var g=game;
        bool owned=counterId==1?s.key switch{2=>HasKnife,3=>HasGun,4=>g.hasRifle,5=>g.hasScatter,_=>false}
            :s.key switch{1=>!g.Cond.spareUsed,4=>g.spikes,5=>g.hasFlame,6=>g.hasRotary,7=>g.tires,8=>g.engine,9=>g.suspension,_=>g.tank};
        if(counterId==2 && s.key==1 && owned)return "已有随车备胎";
        if(owned)return counterId==1?"已拥有":"已安装";
        if(counterId==2&&(s.key==7||s.key==8)&&g.karma<2)return "需要善意 2";
        return g.cash<s.cost?"现金不足":null;
    }
    public void Purchase(int key)
    {
        if(counterId==0||Counter()!=counterId)return;
        int idx=System.Array.FindIndex(Shelf,x=>x.key==key);
        if(idx<0)return;
        choice=idx;
        Stock s=Shelf[idx];
        receiptUntil=Time.unscaledTime+2.4f;
        receipt=Block(s);
        if(receipt!=null)return;
        var g=game;
        if(counterId==3){ Sell(g);receipt=g.message; }
        else {
            g.cash-=s.cost;
            if(counterId==1){
                switch(key){
                    case 1:g.ammo+=80;break;
                    case 2:HasKnife=true;SelectSlot(2);break;
                    case 3:HasGun=true;SelectSlot(3);break;
                    case 4:g.hasRifle=true;SelectSlot(7);break;
                    case 5:g.hasScatter=true;SelectSlot(8);break;
                }
            }else{
                switch(key){
                    case 1:g.Cond.spareUsed=false;break;
                    case 4:g.spikes=true;break;
                    case 5:g.hasFlame=true;break;
                    case 6:g.hasRotary=true;break;
                    case 7:g.tires=true;break;
                    case 8:g.engine=true;break;
                    case 9:g.suspension=true;break;
                    case 0:g.tank=true;break;
                }
            }
            receipt=$"{(counterId==1?"购入":"安装")} {s.name}    −{s.cost} 元";
        }
        g.Sound.Play(Ambience.Sfx.Click,.65f,1.1f);
    }
    static readonly Color ink=new Color32(18,25,24,255), ivory=new Color32(241,238,220,255),
        muted=new Color32(165,181,168,255), ochre=new Color32(230,177,94,255), slate=new Color32(37,48,46,255);
    static void Fill(Rect rect,Color c)
    {
        var old=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
    }
    void Type(float x,float y,float w,float h,string str,Color c,int size=17,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
    {
        shopText.fontSize=size;shopText.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        shopText.normal.textColor=c;shopText.alignment=align;
        GUI.Label(new Rect(x,y,w,h),str,shopText);
    }
    Texture2D image;
    string lastArt;
    void Preview(Stock s)
    {
        Rect preview=new Rect(535,132,365,158);
        Fill(preview,ink);
        if(lastArt!=s.art){
            lastArt=s.art;
            image=s.art==null?null:Resources.Load<Texture2D>("Shop"+s.art);
        }
        if(image)GUI.DrawTexture(preview,image,ScaleMode.ScaleToFit);
        else if(counterId==3){
            for(int i=0;i<6;i++){
                int x=545+i%2*176,y=144+i/2*48;
                Type(x,y,112,36,GoodsNames[i],ivory,15);
                Type(x+112,y,52,36,prices[i]+" 元",ochre,14);
            }
        }else{
            Type(555,142,300,26,counterId==1?"随身物资   /   FIELD KIT":"车队工坊   /   GARAGE",muted,14);
            string stat=counterId==1?s.key==1?"+ 80 发":"近战":s.key switch{4=>"撞击强化",7=>"抓地强化",8=>"动力强化",9=>"载重强化",0=>"+ 60 L",_=>"自动防御"};
            Type(555,173,315,76,stat,ivory,36,true);
            for(int i=0;i<22;i++) Fill(new Rect(555+14*i,259,7,10),i<7?ochre:slate);
        }
    }
    public bool DrawShop()
    {
        if(counterId==0)return false;
        if(shopText==null){
            counterFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},24);
            shopText=new GUIStyle(GUI.skin.label){font=counterFont,padding=new RectOffset(),wordWrap=true};
        }
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.04f,.04f,.72f));
        float k=Mathf.Min(Screen.width/1000f,Screen.height/658f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-948*k)/2,(Screen.height-610*k)/2,0),Quaternion.identity,Vector3.one*k);
        Fill(new Rect(0,0,948,610),ink);
        Fill(new Rect(0,0,948,4),ochre);
        Type(32,15,340,24,"西 镇    /    WEST HAVEN",ochre,13,true);
        Type(30,38,400,45,counterId==1?"枪械店":counterId==2?"车辆改装店":"物资收购站",ivory,30,true);
        Type(405,36,270,40,$"善意  {game.karma}      备弹  {game.ammo}",muted,16,false,TextAnchor.MiddleRight);
        Type(685,36,135,40,$"{game.cash} 元",ochre,23,true,TextAnchor.MiddleRight);
        Rect exit=new Rect(841,30,79,45);
        Fill(exit,exit.Contains(Event.current.mousePosition)?ochre:slate);
        Type(841,30,79,45,"离开",exit.Contains(Event.current.mousePosition)?ink:ivory,17,false,TextAnchor.MiddleCenter);
        bool closing=GUI.Button(exit,GUIContent.none,GUIStyle.none);
        Fill(new Rect(30,94,888,1),slate);
        var shelf=Shelf;
        int quote=Quote(out int count);
        if(counterId==3){
            Type(34,118,410,42,"本次交货",ivory,21,true);
            Type(34,173,435,42,hand?"手中    "+hand.name:"手中    无",muted);
            Type(34,219,435,42,$"货厢    {Count} 件    /    "+(Near(game.car.position,market,12)?"可交货":"车辆距离过远"),muted);
            Type(34,295,435,42,$"合计    {count} 件      + {quote} 元",ochre,24,true);
        }else for(int i=0;i<shelf.Length;i++){
            Stock row=shelf[i];
            var r=new Rect(30,112+i*62,458,56);
            bool active=i==choice,hover=r.Contains(Event.current.mousePosition);
            Fill(r,active?ochre:hover?new Color(.23f,.29f,.26f):slate);
            Type(45,r.y,40,56,row.key.ToString(),active?ink:muted,15);
            Type(84,r.y,173,56,row.name,active?ink:ivory,18,true);
            Type(254,r.y,125,56,Block(row)??"",active?ink:muted,14,false,TextAnchor.MiddleRight);
            Type(381,r.y,90,56,row.cost+" 元",active?ink:ochre,17,true,TextAnchor.MiddleRight);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))choice=i;
        }
        Fill(new Rect(515,112,405,428),slate);
        Stock selected=shelf[choice];
        Preview(selected);
        Type(536,298,365,44,selected.name,ivory,22,true);
        Type(536,343,365,75,selected.info,muted,16,false,TextAnchor.UpperLeft);
        var block=Block(selected);
        Type(536,417,365,40,block??$"交易后余额    {game.cash+(counterId==3?quote:-selected.cost)} 元",block!=null?ochre:ivory);
        var submit=new Rect(535,464,365,54);
        Fill(submit,block!=null?ink:submit.Contains(Event.current.mousePosition)?ivory:ochre);
        string action=counterId==3?$"确认出售    +{quote} 元":(counterId==2?"购买并安装":"购买")+$"    {selected.cost} 元";
        Type(535,464,365,54,block==null?action:"暂不可交易",block==null?ink:muted,18,true,TextAnchor.MiddleCenter);
        if(block==null&&GUI.Button(submit,GUIContent.none,GUIStyle.none))Purchase(selected.key);
        Type(30,554,490,44,"鼠标选择    /    Enter 确认    /    Esc 返回",muted,15);
        if(Time.unscaledTime<receiptUntil)Type(490,554,430,44,receipt,ochre,17,true,TextAnchor.MiddleRight);
        GUI.matrix=old;
        if(closing)CloseShop();
        return true;
    }
    void OnDestroy(){if(counterFont)Destroy(counterFont);}
}
