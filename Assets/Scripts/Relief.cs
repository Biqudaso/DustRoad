using UnityEngine;

// Common ground datum for road ribbons, tires, pedestrians and streamed scenery.
public static class Relief
{
    public static Vector2 Lake = new Vector2(455,450);
    public static float Shore(float x,float z)
    {
        float a=(x-Lake.x)/93, b=(z-Lake.y)/71;
        return Mathf.Sqrt(a*a+b*b)+.025f*Mathf.Sin(.18f*x)+.04f*Mathf.Sin(.13f*z);
    }

    static float Ramp(float t,float lo,float hi)
    {
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,t));
    }

    static float Knoll(float x,float z,float cx,float cz,float w,float h,float peak)
    {
        float a=(x-cx)/w,b=(z-cz)/h;
        float t=Mathf.Max(0,1-a*a-b*b);
        if(t<=0) return 0;
        return peak*t*t*(.58f+.72f*Mathf.PerlinNoise(x*.035f,z*.04f));
    }
    public static float Height(float x,float z)
    {
        if(z<=155) return 0;
        float west=1-Ramp(x,1100,1430);
        float main=36*Ramp(z,155,375)*west;
        float rim=1-Ramp(Mathf.Abs(x-414),170,520);
        main+=rim*(51*Ramp(z,655,889)+7*Ramp(z,560,670));
        main+=Knoll(x,z,622,500,44,83,51)+Knoll(x,z,665,523,40,61,39)
             +Knoll(x,z,535,594,52,35,23)+Knoll(x,z,193,481,25,70,29);
        // Site pads are level so that shelving, loot and pumps align with their foundations.
        foreach(var site in WorldPlan.Landmarks.Values)
        {
            if(site.y<155) continue;
            float d=Mathf.Max(Mathf.Abs(x-site.x),Mathf.Abs(z-site.y));
            if(d<145) main=Mathf.Lerp(site.x>1300?0:36,main,Ramp(d,70,145));
        }
        if(Mathf.Abs(x-455)<115 && Mathf.Abs(z-450)<90)
            main-=11*(1-Ramp(Shore(x,z),.81f,1.02f));
        return main;
    }
    public static Vector3 Ground(Vector3 p)
    {
        p.y=Height(p.x,p.z);
        return p;
    }
    public static bool Water(Vector3 p)=>p.z>360 && p.z<540 && Shore(p.x,p.z)<.964f;
    public static Vector3 Normal(Vector3 p)
    {
        return new Vector3(Height(p.x-1,p.z)-Height(p.x+1,p.z),2,
                           Height(p.x,p.z-1)-Height(p.x,p.z+1)).normalized;
    }
}
