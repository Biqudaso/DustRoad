using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class ValleyLens : MonoBehaviour
{
    Material grade;
    void Awake()
    {
        var cam=GetComponent<Camera>();
        cam.depthTextureMode|=DepthTextureMode.Depth;
        cam.allowHDR=true;
        var shader=Resources.Load<Shader>("ValleyLens");
        if(shader && shader.isSupported)grade=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        else Debug.LogWarning("Valley lens unavailable");
    }
    void OnRenderImage(RenderTexture src,RenderTexture dst)
    {
        if(!grade){Graphics.Blit(src,dst);return;}
        grade.SetFloat("_Quality",VisualSettings.Level);
        var view=transform;
        Vector3 sun=Shader.GetGlobalVector("_SunDir");
        var cam=GetComponent<Camera>();
        var p=cam.WorldToViewportPoint(view.position+sun*500);
        grade.SetVector("_Sun",new Vector4(p.x,p.y,Mathf.Clamp01(Vector3.Dot(sun,view.forward)),cam.aspect));
        grade.SetTexture("_MainTex",src);
        Graphics.Blit(src,dst,grade,0);
    }
    void OnDestroy(){if(grade)Destroy(grade);}
}
