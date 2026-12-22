using UnityEngine;

// Freeze each fitting's bind coordinates once so a door, wheel or swaying chassis
// carries its dirt rather than sampling through a world-space volume as it moves.
public static class CoachFinish
{
    public static void Bind(Transform truck)
    {
        var map = Resources.Load<Texture2D>("CoachPatina");
        if (!map) { Debug.LogError("Missing CoachPatina texture"); return; }
        Shader.SetGlobalTexture("_CoachPatina",map);
        var block=new MaterialPropertyBlock();
        var finish=Shader.Find("Road/Coachwork");
        int bound=0;
        foreach(var r in truck.GetComponentsInChildren<MeshRenderer>(true))
        {
            bool coated=false;
            foreach(var m in r.sharedMaterials) if (m && m.shader==finish) { coated=true; break; }
            if(!coated)continue;
            var frame=truck.worldToLocalMatrix*r.localToWorldMatrix;
            r.GetPropertyBlock(block);
            block.SetMatrix("_BindTruck",frame);
            block.SetMatrix("_BindNormal",frame.inverse.transpose);
            r.SetPropertyBlock(block);
            bound++;
        }
        Debug.Log($"Coach finish {map.width}x{map.height} {map.format} linear={!map.isDataSRGB}, {bound} coated meshes");
    }
}
