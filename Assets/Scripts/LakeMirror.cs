using UnityEngine;

public sealed class LakeMirror : MonoBehaviour
{
    Camera mirror;
    RenderTexture buffer;
    int rendered=-1;
    void OnWillRenderObject()
    {
        var source=Camera.current;
        if(!source || source==mirror || source.cameraType!=CameraType.Game ||
           rendered==Time.frameCount || Vector3.Distance(transform.position,source.transform.position)>335) return;
        rendered=Time.frameCount;
        int size=VisualSettings.Level==0?384:VisualSettings.Level==1?768:1280;
        if(buffer && buffer.width!=size){mirror.targetTexture=null;Destroy(buffer);buffer=null;}
        if(!buffer)
        {
            if(!mirror)mirror=new GameObject("Lake reflection").AddComponent<Camera>();
            buffer=new RenderTexture(size,size*9/16,24);
            var props=new MaterialPropertyBlock();
            props.SetTexture("_LakeReflection",buffer);
            GetComponent<Renderer>().SetPropertyBlock(props);
        }
        mirror.CopyFrom(source);
        mirror.enabled=false;
        mirror.allowMSAA=false;
        mirror.cullingMask&=~(1<<gameObject.layer);
        mirror.targetTexture=buffer;
        float level=transform.position.y+transform.lossyScale.y*.5f;
        var flip=Matrix4x4.identity;
        flip.m11=-1; flip.m13=level*2;
        mirror.transform.position=flip.MultiplyPoint(source.transform.position);
        mirror.transform.rotation=source.transform.rotation;
        var view=source.worldToCameraMatrix*flip;
        mirror.worldToCameraMatrix=view;
        var n=view.MultiplyVector(Vector3.up);
        var p=view.MultiplyPoint(Vector3.up*(level+.02f));
        mirror.projectionMatrix=source.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,p)));
        bool saved=GL.invertCulling;
        try {GL.invertCulling=!saved;mirror.Render();}
        finally {GL.invertCulling=saved;}
    }
    void OnDestroy()
    {
        if(mirror) Destroy(mirror.gameObject);
        if(buffer) Destroy(buffer);
    }
}
