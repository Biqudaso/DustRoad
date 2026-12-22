using UnityEngine;

public class Atlas : MonoBehaviour
{
    public bool Open {get;private set;}
    public void Toggle() => Open=!Open;
    RoadGame game;
    Texture2D chart;
    GUIStyle label;
    Vector2? target;
    Color ink=new Color(.042f,.086f,.103f,.97f);
    Color amber=new Color(1,.75f,.3f);
    Color mint=new Color(.38f,.93f,.83f);

    static Vector2 Flat(Vector3 p)=>new Vector2(p.x,p.z);
    static Vector2 UV(Vector2 p)=>new Vector2((p.x+600)/2400,(p.y+900)/1800);
    static Vector2 ScreenPoint(Rect rect, Vector2 p)
    {
        var uv=UV(p);
        return new Vector2(rect.x+rect.width*uv.x,rect.yMax-rect.height*uv.y);
    }

    void Start()
    {
        game=GetComponent<RoadGame>();
        chart=new Texture2D(1200,900,TextureFormat.RGBA32,false);
        var pixels=new Color32[1200*900];
        for(int y=0;y<900;y++)
        for(int x=0;x<1200;x++)
        {
            Color32 color=new Color32(30,49,54,255);
            if(y>560 && x<660) color=new Color32(37,61,54,255);
            if(x>660 && y>540 || y<362 && x>700) color=new Color32(68,57,49,255);
            if(y<350 && x>420 && x<700) color=new Color32(30,58,65,255);
            if(Relief.Shore(x*2-600,y*2-900)<1) color=new Color32(44,126,163,255);
            if(x%100==0 || y%100==0) color=new Color32(69,84,85,255);
            pixels[y*1200+x]=color;
        }
        int id=0;
        foreach(var path in WorldPlan.Roads)
        {
            for(int i=1;i<path.Length;i++)
            {
                var a=UV(path[i-1])*new Vector2(1200,900);
                var b=UV(path[i])*new Vector2(1200,900);
                int n=Mathf.CeilToInt(Vector2.Distance(a,b)*2);
                for(int j=0;j<=n;j++)
                {
                    var p=Vector2Int.RoundToInt(Vector2.Lerp(a,b,(float)j/n));
                    for(int k=-2;k<=2;k++)
                    for(int l=-2;l<=2;l++)
                        pixels[(p.y+k)*1200+p.x+l]=id==0?amber:new Color(.69f,.79f,.72f);
                }
            }
            id++;
        }
        chart.SetPixels32(pixels);
        chart.Apply();
        label=new GUIStyle{font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei"},22),
            alignment=TextAnchor.MiddleCenter};
    }

    public string Bearings()
    {
        float heading=game.Heading.eulerAngles.y;
        string cardinal=new[]{"北","东北","东","东南","南","西南","西","西北"}[Mathf.RoundToInt(heading/45)%8];
        if(!target.HasValue) return $"朝向 {cardinal}    M 全境地图 · 设置目的地";
        Vector2 d=target.Value-Flat(game.Actor.position);
        var angle=Mathf.DeltaAngle(heading,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg);
        string turn=Mathf.Abs(angle)<10?"正前方":angle<0?$"左 {Mathf.Abs(angle):0}°":$"右 {angle:0}°";
        return d.magnitude<14?"已到达标记点    M 地图":$"朝向 {cardinal}     标记点 {d.magnitude:0} m   {turn}    M 地图";
    }
    void Box(Rect r,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void Mark(Vector2 p,float size,Color c)
    {
        Box(new Rect(p.x-size/2,p.y-size/2,size,size),c);
    }
    void Text(Vector2 p,string s,int size,Color c)
    {
        label.fontSize=size;
        label.normal.textColor=c;
        GUI.Label(new Rect(p.x-170,p.y-15,340,30),s,label);
    }

    void OnGUI()
    {
        if(!Open || !chart) return;
        GUI.depth=-100;
        float scale=Mathf.Min(Screen.width/1200f,Screen.height/800f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale, h=Screen.height/scale;
        Box(new Rect(0,0,w,h),ink);
        var rect=new Rect(w/2-585,h/2-333,888,666);
        GUI.DrawTexture(rect,chart);
        Vector2 cursor=Event.current.mousePosition;
        if(Event.current.type==EventType.MouseDown && rect.Contains(cursor))
        {
            if(Event.current.button==0)
                target=new Vector2((cursor.x-rect.x)/rect.width*2400-600,(rect.yMax-cursor.y)/rect.height*1800-900);
            else target=null;
            Event.current.Use();
        }
        foreach(var site in WorldPlan.Sites)
        {
            var p=ScreenPoint(rect,site.Value);
            Mark(p,13,ink);
            Mark(p,9,amber);
            float width=site.Key.Length*17+12;
            Box(new Rect(p.x-width/2,p.y-32,width,23),ink);
            Text(p-Vector2.up*21,site.Key,16,Color.white);
        }
        var danger=new Color(1,.38f,.3f);
        foreach(var lair in Combat.Lairs)
        {
            var pin=ScreenPoint(rect,lair.point);
            Mark(pin,11,danger);
            if(Vector2.Distance(cursor,pin)<26)
            {
                Box(new Rect(pin.x-54,pin.y+8,108,25),ink);
                Text(pin+Vector2.up*21,lair.name,16,danger);
            }
        }
        var scav=GetComponent<Scavenging>();
        if(scav!=null) foreach(var c in scav.Containers) if(!c.searched) Mark(ScreenPoint(rect,Flat(c.transform.position)),4,mint);
        for(int i=0;i<WorldPlan.Pumps.Length;i++) Mark(ScreenPoint(rect,WorldPlan.Pumps[i]),8,Refueling.Staffed(i)?new Color(1,.58f,.23f):mint);
        var trip=game.GetComponent<Journey>();
        if(trip && trip.RescueActive){var sos=ScreenPoint(rect,Flat(trip.RescuePoint));Mark(sos,12,Color.cyan);Text(sos+Vector2.up*16,trip.RescueLabel,16,Color.cyan);}
        if(trip && trip.Active){var drop=ScreenPoint(rect,Flat(trip.Target));Mark(drop,12,new Color(1,.45f,.14f));Text(drop+Vector2.up*16,"空投",16,amber);}
        if(target.HasValue)
        {
            var goal=ScreenPoint(rect,target.Value);
            Mark(goal,15,Color.red);
            Mark(goal,6,Color.white);
        }
        Mark(ScreenPoint(rect,Flat(game.car.position)),12,new Color(.33f,.59f,1));
        var here=ScreenPoint(rect,Flat(game.Actor.position));
        GUIUtility.RotateAroundPivot(game.Heading.eulerAngles.y,here);
        Text(here,"▲",24,Color.white);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        Vector2 col=new Vector2(w/2+445,h/2);
        Text(col-Vector2.up*280,"远征路线",31,amber);
        Text(col-Vector2.up*232,"北 ↑     每格 200 米",17,Color.white);
        Text(col-Vector2.up*150,"▲ 当前位置    ■ 地标",18,Color.white);
        Text(col-Vector2.up*110,"■  无人油站 · 免费",17,mint);
        Text(col-Vector2.up*76,"■  值守油站 · 收费",17,new Color(1,.58f,.23f));
        Text(col-Vector2.up*40,"■  货车",18,new Color(.42f,.69f,1));
        Text(col+Vector2.up*45,WorldPlan.Region(game.Actor.position),22,amber);
        Text(col+Vector2.up*84,target.HasValue?$"距目标 {Vector2.Distance(target.Value,Flat(game.Actor.position)):0} 米":"尚未标记目的地",18,Color.white);
        Text(col+Vector2.up*133,"红点 · 异兽栖地（悬停查看）",16,danger);
        Text(col+Vector2.up*191,"左键标记  /  右键清除",17,mint);
        Text(col+Vector2.up*259,"M 或 Esc 返回",18,Color.white);
    }

    void OnDestroy()
    {
        if(chart) Destroy(chart);
    }
}


