using UnityEditor;
public class FacadeImport:AssetPostprocessor{
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/")||!(assetPath.EndsWith("_Diffuse.jpg")||assetPath.EndsWith("_nor_gl.jpg")||assetPath.EndsWith("_Rough.jpg")))return;
        var tex=(TextureImporter)assetImporter;
        tex.sRGBTexture=assetPath.EndsWith("_Diffuse.jpg");
        tex.anisoLevel=6;
        tex.maxTextureSize=assetPath.EndsWith("_Rough.jpg")?1024:2048;
        tex.mipmapEnabled=true;
        tex.textureCompression=TextureImporterCompression.CompressedHQ;
    }
}
