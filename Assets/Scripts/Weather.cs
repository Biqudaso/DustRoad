using UnityEngine;

public sealed class Weather : MonoBehaviour
{
    public static string Current { get; private set; } = "晴";
    public static float RainAmount { get; private set; }
    public static float Wetness { get; private set; }
    public static Color Haze { get; private set; }
    Color fogHaze;
    RoadGame game;
    Mesh streaks;
    Material rain;
    const int Count=330;
    readonly Vector3[] drops=new Vector3[Count*3];
    Color original;
    float density;
    RoadHazards hazards;

    void Start()
    {
        game=GetComponent<RoadGame>();
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades=4;
        QualitySettings.shadowDistance=126;
        QualitySettings.antiAliasing=4;
        QualitySettings.realtimeReflectionProbes=true;
        game.view.farClipPlane=2800;
        RenderSettings.fogStartDistance=330;
        RenderSettings.fogEndDistance=1950;
        hazards=new RoadHazards(game);
        original=RenderSettings.fogColor;
        fogHaze=original;
        Haze=original;
        streaks=new Mesh {name="Precipitation"};
        streaks.MarkDynamic();
        int[] indices=new int[Count*6];
        for(int i=0;i<Count;i++)
        {
            drops[i*3]=new Vector3(Random.Range(-10f,10f),Random.Range(-6f,7f),Random.Range(-10f,10f));
            for(int j=0;j<6;j++) indices[i*6+j]=i*3+(j<3?j:5-j);
        }
        streaks.vertices=drops;
        streaks.triangles=indices;
        rain=new Material(Shader.Find("Sprites/Default"));
    }

    void LateUpdate()
    {
        if(Time.deltaTime<=0) return;
        Vector3 cameraPos=game.view.transform.position;
        var stage=hazards.Step(Time.deltaTime);
        bool desert=stage==RoadHazards.Hazard.Sand;
        bool wind=stage==RoadHazards.Hazard.Gale;
        bool storm=stage==RoadHazards.Hazard.Thunder;
        Current=hazards.Label;
        float blend=1-Mathf.Exp(-Time.deltaTime*1.25f);
        density=Mathf.Lerp(density,storm || desert || wind?1:0,blend);
        RainAmount=storm?density:0;
        Wetness=Mathf.MoveTowards(Wetness,RainAmount>.2f?1:0,Time.deltaTime*(RainAmount>.2f?.24f:.032f));
        Shader.SetGlobalFloat("_Rain",RainAmount);
        Shader.SetGlobalFloat("_Wet",Wetness);
        RenderSettings.fogStartDistance=Mathf.Lerp(RenderSettings.fogStartDistance,desert?20:storm?120:330,blend);
        RenderSettings.fogEndDistance=Mathf.Lerp(RenderSettings.fogEndDistance,desert?125:storm?880:1950,blend);
        Color haze=desert ? new Color(.79f,.53f,.28f) : storm ? new Color(.36f,.433f,.48f) : original;
        fogHaze=Color.Lerp(fogHaze,haze,blend);
        Haze=fogHaze;
        RenderSettings.fogColor=fogHaze;
        // DayNight combines weather and solar elevation after this update.
        if(density<.015f) return;
        rain.color=desert?new Color(.88f,.7f,.42f,.7f*density):
            wind?new Color(.59f,.51f,.16f,.87f*density):new Color(.76f,.88f,.99f,.36f*density);
        Vector3 velocity=desert?new Vector3(17,-1,2):wind?new Vector3(10,-2+Mathf.Sin(Time.time*4)*3,4):new Vector3(2,-17,2);
        Vector3 tail=velocity*(desert?.015f:wind?.01f:.023f);
        Vector3 width=game.view.transform.right*(desert || wind?.085f:.029f);
        for(int i=0;i<drops.Length;i+=3)
        {
            Vector3 p=drops[i]+velocity*Time.deltaTime;
            p.x=Mathf.Repeat(p.x+10,20)-10;
            p.y=Mathf.Repeat(p.y+6,13)-6;
            p.z=Mathf.Repeat(p.z+10,20)-10;
            drops[i]=p;
            drops[i+1]=p+width;
            drops[i+2]=p+tail+Vector3.up*.023f;
        }
        streaks.vertices=drops;
        streaks.RecalculateBounds();
        Graphics.DrawMesh(streaks,cameraPos,Quaternion.identity,rain,0,game.view);
    }

    void OnDestroy()
    {
        hazards?.Dispose();
        Destroy(streaks);
        Destroy(rain);
    }
}







