using UnityEngine;
public sealed class VisualSettings : MonoBehaviour
{
    public static int Level {get;private set;}=1;
    public static float Density=>Level==0?.53f:Level==1?1:1.38f;
    public static string Label=>Level==0?"流畅":Level==1?"高":"极高";
    RoadGame g;
    void Start()
    {
        g=GetComponent<RoadGame>();
        g.view.gameObject.AddComponent<ValleyLens>();
        Apply(Mathf.Clamp(PlayerPrefs.GetInt("landscape",1),0,2));
        foreach(var suffix in new[]{"Base","Normal","ARM"}){
            Shader.SetGlobalTexture("_Forest"+suffix,Resources.Load<Texture2D>("Haven/forest_ground_04"+suffix));
            Shader.SetGlobalTexture("_Scree"+suffix,Resources.Load<Texture2D>("Haven/sandy_gravel_02"+suffix));
        }
        foreach(var pair in new[]{("Tar","asphalt_02"),("Lime","rough_plaster_03")}){
            foreach(string kind in new[]{"Diffuse","Normal","Rough"}){
                string file=pair.Item2+"_"+(kind=="Normal"?"nor_gl":kind);
                Shader.SetGlobalTexture("_"+pair.Item1+kind,Resources.Load<Texture2D>(file));
            }
        }
        Shader.SetGlobalTexture("_ReliefMap",Resources.Load<Texture2D>("Aggregate"));
    }
    public void Apply(int quality)
    {
        Level=quality;
        QualitySettings.shadowResolution=Level==0?ShadowResolution.Medium:Level==1?ShadowResolution.High:ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance=Level==0?78:Level==1?135:200;
        QualitySettings.shadowCascades=Level==0?2:4;
        QualitySettings.antiAliasing=Level==0?0:Level==1?2:4;
        QualitySettings.globalTextureMipmapLimit=Level==0?1:0;
        QualitySettings.anisotropicFiltering=Level==0?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;
        var probe=GetComponent<RoadGame>().car.GetComponent<ReflectionProbe>();
        if(probe)probe.resolution=Level==0?64:Level==1?128:256;
    }
    void Update()
    {
        if(!Input.GetKeyDown(KeyCode.F6))return;
        Apply((Level+1)%3);
        PlayerPrefs.SetInt("landscape",Level);
        PlayerPrefs.Save();
        g.Notice("画质 · "+Label);
    }
}
