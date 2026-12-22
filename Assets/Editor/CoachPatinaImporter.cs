using UnityEditor;
using UnityEngine;

public sealed class CoachPatinaImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(assetPath!="Assets/Resources/CoachPatina.png")return;
        var tex=(TextureImporter)assetImporter;
        tex.textureType=TextureImporterType.Default;
        tex.sRGBTexture=false;
        tex.alphaSource=TextureImporterAlphaSource.FromInput;
        tex.alphaIsTransparency=false;
        tex.mipmapEnabled=true;
        tex.maxTextureSize=2048;
        tex.wrapMode=TextureWrapMode.Repeat;
        tex.filterMode=FilterMode.Trilinear;
        tex.anisoLevel=4;
        var cfg=tex.GetPlatformTextureSettings("Standalone");
        cfg.overridden=true;
        cfg.maxTextureSize=2048;
        cfg.format=TextureImporterFormat.BC7;
        tex.SetPlatformTextureSettings(cfg);
    }
}
