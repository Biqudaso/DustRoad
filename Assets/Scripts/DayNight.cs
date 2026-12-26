using System.Collections.Generic;
using UnityEngine;

// Drives the 24h clock, sun/moon, ambient light, fog tint, sky shader globals,
// world lamps and the player's flashlight. Runs after Weather so it can
// re-tint whatever haze the weather system produced this frame.
[DefaultExecutionOrder(300)]
public sealed class DayNight : MonoBehaviour
{
    public const float DayLength = 960f;
    public static DayNight Instance { get; private set; }

    public bool HighBeam { get; private set; }
    public float hour = 17.1f;
    public float Night { get; private set; }
    public float Dusk { get; private set; }
    public float Day => 1 - Night;
    public bool IsNight => Night > .5f;
    public bool LightsOn => Night > .3f || Dusk > .45f;

    RoadGame game;
    Light sun, torch;
    Color sunDay, sunDusk, moonColor;
    Color daySky, dayEquator, dayGround;
    float baseIntensity, sunRange, nextScan, announced;
    readonly List<(Light lamp, float intensity, float range)> lamps = new List<(Light, float, float)>();
    readonly List<Light> headlamps = new List<Light>();
    float[] headBase;

    public bool Illuminates(Vector3 point)
    {
        foreach(var lamp in headlamps){
            if(!lamp || !lamp.isActiveAndEnabled || lamp.intensity<.05f)continue;
            Vector3 ray=point-lamp.transform.position;
            if(ray.sqrMagnitude>lamp.range*lamp.range)continue;
            if(Vector3.Dot(ray.normalized,lamp.transform.forward)>Mathf.Cos(.5f*lamp.spotAngle*Mathf.Deg2Rad))return true;
        }
        return false;
    }

    public string Clock => $"{(int)hour:00}:{(int)(Mathf.Repeat(hour, 1) * 60):00}";
    public string Phase
    {
        get
        {
            if (Night > .72f) return "深夜";
            if (Night > .45f) return "入夜";
            if (Dusk > .35f) return hour < 12 ? "拂晓" : "黄昏";
            return hour < 11 ? "上午" : hour < 15 ? "午后" : "傍晚";
        }
    }

    public void Setup(RoadGame g)
    {
        Instance = this;
        game = g;
        sun = RenderSettings.sun;
        baseIntensity = sun.intensity;
        sunDay = sun.color;
        sunDusk = new Color(1f, .56f, .3f);
        moonColor = new Color(.5f, .62f, .9f);
        daySky = RenderSettings.ambientSkyColor;
        dayEquator = RenderSettings.ambientEquatorColor;
        dayGround = RenderSettings.ambientGroundColor;
        var lampObject = new GameObject("Flashlight");
        lampObject.transform.SetParent(g.view.transform, false);
        lampObject.transform.localPosition = new Vector3(.18f, -.15f, .22f);
        torch = lampObject.AddComponent<Light>();
        torch.type = LightType.Spot;
        torch.spotAngle = 61;
        torch.renderMode=LightRenderMode.ForcePixel;
        torch.shadowNearPlane=.075f;
        torch.shadowBias=.025f;
        torch.shadowNormalBias=.13f;
        torch.innerSpotAngle = 12;
        torch.range = 34;
        torch.intensity = 6.8f;
        torch.color = new Color(1f, .94f, .82f);
        torch.shadows = LightShadows.Soft;
        torch.enabled = false;
        foreach (var light in g.car.GetComponentsInChildren<Light>(true))
            if (light.name.StartsWith("Headlamp")) headlamps.Add(light);
        headBase = new float[headlamps.Count];
        for (int i = 0; i < headlamps.Count; i++) headBase[i] = headlamps[i].intensity;
        Scan();
        Apply();
    }

    void Scan()
    {
        nextScan = Time.time + 3f;
        foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light == torch || light == sun) continue;
            if (light.transform.IsChildOf(game.car)) continue;
            string n = light.name;
            if (n.StartsWith("Lightning") || n == "Flashlight" || n == "Flash bounce") continue;
            if (light.transform.parent && light.transform.parent.name == "Regional hazards") continue;
            bool known = false;
            foreach (var entry in lamps) if (entry.lamp == light) { known = true; break; }
            if (!known && light.type == LightType.Point)
                lamps.Add((light, light.intensity, light.range));
        }
    }

    public void AddHours(float hours) => hour = Mathf.Repeat(hour + hours, 24f);

    void LateUpdate()
    {
        if (Time.timeScale <= 0) return;
        if(game.driving && Input.GetKeyDown(KeyCode.L))
        {
            HighBeam=!HighBeam;
            game.Notice(HighBeam?"远光灯开启":"自动车灯");
        }
        if (Time.time >= nextScan) Scan();
        hour = Mathf.Repeat(hour + Time.deltaTime / DayLength * 24f, 24f);
        Apply();
    }

    void Apply()
    {
        float ang = (hour - 6f) / 24f * 360f * Mathf.Deg2Rad;
        float elev = Mathf.Sin(ang);
        bool sunUp = elev >= 0;
        float elDeg = Mathf.Asin(Mathf.Abs(elev)) * Mathf.Rad2Deg;
        float az = (hour - 6f) * 15f + (sunUp ? 0f : 180f);
        float dayCurve = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.12f, .16f, elev));
        Night = 1f - dayCurve;
        Dusk = Mathf.Clamp01(1f - Mathf.Abs(elev) * 4.2f) * Mathf.Clamp01((elev + .2f) * 5f);
        sun.transform.rotation = Quaternion.Euler(Mathf.Max(7f, elDeg), az, 0f);
        Vector3 toSun = -(sun.transform.forward);
        Shader.SetGlobalVector("_SunDir", sunUp?toSun:-toSun);
        Shader.SetGlobalFloat("_Night", Night);
        Shader.SetGlobalFloat("_Dusk", Dusk);
        Shader.SetGlobalFloat("_Storm", Weather.RainAmount);

        // Apply storm dimming once per frame.
        float weatherDim = Mathf.Lerp(1,.52f,Weather.RainAmount);
        float nightIntensity = Mathf.Lerp(.26f, .19f, Mathf.InverseLerp(.5f, 1f, Night));
        sun.intensity = weatherDim * Mathf.Lerp(nightIntensity, baseIntensity, dayCurve);
        sun.color = Color.Lerp(Color.Lerp(moonColor, sunDay, dayCurve), sunDusk, Dusk * .8f);
        sun.shadowStrength = Mathf.Lerp(.45f, .89f, dayCurve);

        Color nightSky = new Color(.17f, .215f, .31f), nightEq = new Color(.078f, .093f, .135f), nightGround = new Color(.02f, .024f, .034f);
        RenderSettings.ambientSkyColor = Color.Lerp(nightSky, Color.Lerp(daySky, new Color(.78f, .5f, .38f), Dusk * .5f), dayCurve);
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEq, Color.Lerp(dayEquator*1.24f, new Color(.56f, .4f, .34f), Dusk * .45f), dayCurve);
        RenderSettings.ambientGroundColor = Color.Lerp(nightGround, dayGround*1.16f, dayCurve);

        Color haze = Weather.Haze;
        RenderSettings.fogColor = haze * Color.Lerp(new Color(.3f, .36f, .5f), new Color(1f, .9f, .82f), dayCurve)
            * Color.Lerp(Color.white, new Color(1f, .8f, .66f), Dusk * .6f);

        float lamp = Mathf.Clamp01(Night * 1.5f + Dusk * .75f);
        bool indoors = game.Scav != null && game.Scav.Indoors;
        foreach (var entry in lamps)
        {
            if (!entry.lamp) continue;
            bool on = lamp > .08f || indoors;
            if (entry.lamp.enabled != on) entry.lamp.enabled = on;
            if (on) entry.lamp.intensity = entry.intensity * (lamp > .08f ? .35f + .8f * lamp : .95f);
        }
        bool headOn = HighBeam || (game.driving || game.engine || Night > .55f) && (Night > .18f || Weather.RainAmount > .25f);
        if(game.Cond)game.Cond.SetBeams(headOn,HighBeam);
        for (int i = 0; i < headlamps.Count; i++)
        {
            var lampLight = headlamps[i];
            if (lampLight.enabled != headOn) lampLight.enabled = headOn;
            if (headOn)
            {
                float side=Mathf.Sign(lampLight.transform.localPosition.x);
                lampLight.transform.localPosition=new Vector3(side*.936f,1.46f,3.903f);
                lampLight.renderMode=LightRenderMode.ForcePixel;
                lampLight.shadows=i==0 || VisualSettings.Level>0?LightShadows.Soft:LightShadows.None;
                lampLight.shadowNearPlane=.1f;
                lampLight.intensity = headBase[i] * (game.Cond ? game.Cond.HeadlightFactor(side) : 1f) * (HighBeam?2.35f:Mathf.Lerp(1f, 2.3f, Night));
                lampLight.range = HighBeam?78:Mathf.Lerp(18f, 36f, Night);
                lampLight.spotAngle=HighBeam?38:54;
                lampLight.transform.localRotation=Quaternion.Euler(HighBeam?2.9f:7.5f,side*(HighBeam?1:4),0);
            }
        }
        bool torchOn = game.flashlight && !game.driving && !game.paused && game.hp > 0;
        if (torch.enabled != torchOn) torch.enabled = torchOn;
        if(torchOn)
        {
            var cam=game.view.transform;
            bool eye=game.firstPerson || game.inside;
            var from=eye?cam.position:game.person.position+Vector3.up*(game.crouching?1.03f:1.52f);
            int mask=(1<<8)|(1<<14)|(game.inside?0:1<<11);
            var target=cam.position+cam.forward*19;
            if(Physics.Raycast(cam.position,cam.forward,out var aim,34,mask|(1<<13)))target=aim.point;
            if(Vector3.Dot(target-from,cam.forward)<.1f)target=from+cam.forward*4;
            var offset=cam.right*(eye?.135f:.28f)-cam.up*.13f+cam.forward*.26f;
            if(Physics.SphereCast(from,.055f,offset.normalized,out var hit,offset.magnitude,mask))
                offset=offset.normalized*Mathf.Max(0,hit.distance-.045f);
            torch.transform.SetPositionAndRotation(from+offset,Quaternion.LookRotation(target-from-offset,cam.up));
            float range=(target-from).magnitude;
            if(Physics.SphereCast(from,.18f,torch.transform.forward,out var nearWall,6,mask))range=Mathf.Min(range,nearWall.distance);
            float power=game.inside?1.45f:Mathf.Lerp(1.55f,5.9f,Night);
            torch.intensity=power*Mathf.SmoothStep(.105f,1,Mathf.InverseLerp(.75f,6,range));
        }

        if (game.hp > 0)
        {
            if (Night > .5f && announced < 1f) { announced = 1f; game.Notice("夜幕降临 · 夜行者开始活动，尽快寻找庇护所"); }
            else if (Night < .25f && announced > 0f) announced = 0f;
        }
    }
}



