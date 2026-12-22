using UnityEditor;
public class HavenImport:AssetPostprocessor
{
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/Haven/"))return;
        var tex=(TextureImporter)assetImporter;
        tex.sRGBTexture=assetPath.EndsWith("Base.jpg");
        tex.anisoLevel=4;
        tex.maxTextureSize=assetPath.EndsWith("04Base.jpg")||assetPath.EndsWith("sandy_gravel_02Base.jpg")?2048:1024;
        tex.mipmapEnabled=true;
        var cfg=tex.GetPlatformTextureSettings("Standalone");
        cfg.overridden=true;cfg.format=TextureImporterFormat.BC7;cfg.maxTextureSize=tex.maxTextureSize;
        tex.SetPlatformTextureSettings(cfg);
    }
}
