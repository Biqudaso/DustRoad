using UnityEngine;
using System.Collections.Generic;

public static class WorldPlan
{
    public const float MinX=-600, MaxX=1800, MinZ=-900, MaxZ=900;
    public static readonly Dictionary<string,Vector2> Landmarks=new Dictionary<string,Vector2>{
        {"风电场",new Vector2(-325,390)},{"伐木营地",new Vector2(260,595)},
        {"红岩矿坑",new Vector2(945,535)},{"东港",new Vector2(1520,190)},
        {"废车场",new Vector2(1210,-490)},{"水处理厂",new Vector2(550,-610)},
        {"卫星站",new Vector2(-225,-445)}
    };
    public static readonly Dictionary<string,Vector2> Sites=new Dictionary<string,Vector2>(Landmarks){
        {"医院车库与屋顶病区",ValleySchool.Garage},{"南线隧道",new Vector2(652,-73)},{"山谷学校与校医室",ValleySchool.Site},{"废弃医院",new Vector2(1,492)},{"军事哨所",new Vector2(367,-448)},{"山地实验室",new Vector2(830,527)},{"荒野超市",new Vector2(1390,-301)},
        {"护林站",new Vector2(318,466)},{"镜湖",new Vector2(455,450)},{"雪松垭口",new Vector2(437,817)},{"西镇",new Vector2(-85,0)},{"矿村",new Vector2(170,0)},{"铁桥",new Vector2(465,0)},
        {"游乐场",new Vector2(980,0)},{"东村",new Vector2(1200,0)}
    };
    public static readonly Vector2[] Pumps={
        new Vector2(-90,-10),new Vector2(360,-10),new Vector2(830,-10),new Vector2(1240,-10),
        new Vector2(-280,354), new Vector2(301,559),new Vector2(986,499),new Vector2(1558,154),
        new Vector2(1250,-526),new Vector2(590,-646),new Vector2(-184,-481)
    };
    public static readonly List<Vector2[]> Roads=new List<Vector2[]>();
    static WorldPlan()
    {
        Line(-416,0,1630,0);
        // Outer freight loop, with straight approaches at the fuel courts.
        Line(-416,0,-505,156,-438,364,-390,364,-260,364,-135,453,22,433,160,569,195,569,325,569,431,680,642,633,754,490,880,509,1010,509,1188,653,1330,531,1408,323,1455,164,1585,164,1630,0);
        Line(-416,0,-482,-175,-364,-338,-290,-471,-160,-471,-27,-655,152,-706,343,-539,485,-636,615,-636,771,-752,983,-681,1145,-516,1275,-516,1522,-658,1650,-438,1554,-222,1630,0);
        Line(12,0,12,96,-83,211,-46,310,22,433);
        Line(12,0,12,-94,117,-202,72,-343,-160,-471);
        Line(233,0,233,107,321,235,261,331,160,405,160,569);
        Line(233,0,233,-135,345,-276,343,-539);
        Line(652,0,652,118,551,245,607,380,754,490);
        Line(652,0,652,-132,804,-263,723,-406,615,-636);
        Line(1110,0,1110,132,1236,300,1188,461,1010,509);
        Line(1110,0,1110,-132,1208,-225,1145,-516);
        Line(-438,364,-281,246,-83,211,87,271,321,235,442,344,551,245,774,308,946,181,1110,132,1295,208,1455,164);
        Line(-482,-175,-280,-226,-58,-155,117,-202,345,-276,506,-211,652,-132,933,-279,1208,-225,1381,-329,1554,-222);
        // Two independent approaches to the lake and a pass above the timber line.
        Line(442,344,399,365,361,403,345,458,365,504,403,540,462,548,512,531,554,489,567,444,546,403,503,372,442,344);
        Line(345,458,282,418,261,331);
        Line(567,444,607,380);
        Line(462,548,431,606,431,680);
        Line(431,680,384,706,314,706,283,736,318,762,430,762,464,789,439,817,362,828,339,858,471,865,570,804,642,633);
        Line(22,433,26,572,108,668,175,709,314,706);
        Line(607,380,693,393,734,366,774,308);
        Line(72,-343,216,-432,345,-276);
        Line(723,-406,879,-486,1020,-360,933,-279);
        foreach(var p in Landmarks.Values) Roads.Add(new[]{p-Vector2.up*26,p});
    }

    static void Line(params int[] coords)
    {
        var path=new List<Vector2>();
        for(int i=0;i<coords.Length;i+=2)
        {
            var p=new Vector2(coords[i],coords[i+1]);
            if(i==0 || i==coords.Length-2){path.Add(p);continue;}
            var a=new Vector2(coords[i-2],coords[i-1]);
            var b=new Vector2(coords[i+2],coords[i+3]);
            float radius=Mathf.Min(15,.4f*Mathf.Min(Vector2.Distance(a,p),Vector2.Distance(b,p)));
            var start=Vector2.MoveTowards(p,a,radius);
            var end=Vector2.MoveTowards(p,b,radius);
            for(int step=0;step<=6;step++)
            {
                float t=step/6f;
                path.Add(Vector2.Lerp(Vector2.Lerp(start,p,t),Vector2.Lerp(p,end,t),t));
            }
        }
        Roads.Add(path.ToArray());
    }

    // Flat rock shelves in the desert belt where burrowers cannot feel tire vibration.
    public static readonly Vector2[] Rocks={
        new Vector2(742,10), new Vector2(800,-11), new Vector2(868,10), new Vector2(702,-14)
    };
    public static bool OnRock(Vector3 p)
    {
        var q=new Vector2(p.x,p.z);
        foreach(var r in Rocks) if((q-r).sqrMagnitude<9.8f*9.8f) return true;
        return false;
    }
    public static bool IsSand(Vector3 p) =>
        (p.x>=640 && p.x<940 && Mathf.Abs(p.z)<225) || (p.z< -200 && p.x>=800 && p.x<965);

    // Distance to the closest drivable centerline, clamped outside the verge.
    public static float Distance(Vector2 p)
    {
        float d=10000;
        foreach(var route in Roads)
        for(int i=1;i<route.Length;i++)
        {
            var a=route[i-1]; var b=route[i];
            if(p.x<Mathf.Min(a.x,b.x)-100 || p.x>Mathf.Max(a.x,b.x)+100 ||
               p.y<Mathf.Min(a.y,b.y)-100 || p.y>Mathf.Max(a.y,b.y)+100) continue;
            var v=b-a;
            var delta=p-a;
            float t=Mathf.Clamp01(Vector2.Dot(delta,v)/v.sqrMagnitude);
            d=Mathf.Min(d,(delta-v*t).sqrMagnitude);
        }
        return Mathf.Sqrt(d);
    }

    public static bool IsSafe(Vector3 p) => p.x>=-155 && p.x< -38 && Mathf.Abs(p.z)<45;
    public static string Region(Vector3 p)
    {
        if(IsSafe(p)) return "西镇";
        var point=new Vector2(p.x,p.z);
        foreach(var site in Sites)
            if((point-site.Value).sqrMagnitude<75*75 && site.Key!="西镇") return site.Key;
        if(p.z>700 && p.x<700) return "盘山道";
        if(p.z>200) return p.x<700?"北部林海":"红岩高地";
        if(p.z< -200) return p.x<240?"南部荒原":p.x<800?"湿地":"南部沙丘";
        if(p.x<0) return "西郊";
        if(p.x>1350) return "港区";
        return p.x<230?"矿区":p.x<430?"森林":p.x<500?"铁桥":p.x<680?"沼泽":p.x<901?"沙漠":p.x<1110?"游乐场":"东郊";
    }
}







