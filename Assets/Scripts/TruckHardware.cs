using UnityEngine;
using System.Collections.Generic;

// One mesh per bolt-on kit, one shared mesh for all four beadlocks.
internal sealed class TruckHardware
{
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly List<Vector3> v=new List<Vector3>();
    readonly List<int>[] faces={new List<int>(),new List<int>(),new List<int>(),new List<int>()};
    readonly Material[] finish=new Material[4];
    readonly Transform frame,engine,tank,lift;
    readonly Transform[] rims=new Transform[4];
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;

    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int material)
    {
        int j=v.Count;
        v.Add(a);v.Add(b);v.Add(c);v.Add(d);
        var f=faces[material];
        f.Add(j);f.Add(j+1);f.Add(j+2);f.Add(j);f.Add(j+2);f.Add(j+3);
    }
    void Tube(Vector3 a,Vector3 b,float radius,int mat,int steps=18,float inner=0)
    {
        var axis=(b-a).normalized;
        var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Z:Y).normalized;
        var y=Vector3.Cross(axis,x);
        Vector3 u=x;
        for(int i=1;i<=steps;i++)
        {
            float t=i*2*Mathf.PI/steps;
            Vector3 w=x*Mathf.Cos(t)+y*Mathf.Sin(t);
            Face(a+u*radius,a+w*radius,b+w*radius,b+u*radius,mat);
            Face(a+w*radius,a+u*radius,a+u*inner,a+w*inner,mat);
            Face(b+u*radius,b+w*radius,b+w*inner,b+u*inner,mat);
            if(inner>0)Face(a+w*inner,a+u*inner,b+u*inner,b+w*inner,0);
            u=w;
        }
    }
    void Block(Vector3 c,Vector3 size,int m,float angle=0)
    {
        var q=Quaternion.AngleAxis(angle,X);
        var x=X*size.x*.5f;var y=q*Y*size.y*.5f;var z=q*Z*size.z*.5f;
        for(int n=0;n<3;n++)
        {
            Face(c+x-y-z,c+x+y-z,c+x+y+z,c+x-y+z,m);
            Face(c-x+y-z,c-x-y-z,c-x-y+z,c-x+y+z,m);
            var tmp=x;x=y;y=z;z=tmp;
        }
    }
    Transform Build(string name,Mesh shared=null)
    {
        if(!shared)
        {
            shared=new Mesh{name=name};
            shared.SetVertices(v);v.Clear();
            shared.subMeshCount=4;
            for(int i=0;i<4;i++){shared.SetTriangles(faces[i],i);faces[i].Clear();}
            shared.RecalculateNormals();shared.RecalculateBounds();
            meshes.Add(shared);
        }
        var obj=new GameObject(name);
        obj.transform.SetParent(frame,false);
        obj.AddComponent<MeshFilter>().sharedMesh=shared;
        obj.AddComponent<MeshRenderer>().sharedMaterials=finish;
        return obj.transform;
    }
    public TruckHardware(Transform root)
    {
        frame=root;
        var colors=new[]{"242a2c","918e81","c17c31","59614e"};
        for(int i=0;i<4;i++)
        {
            var m=finish[i]=new Material(Shader.Find("Road/Coachwork"));
            ColorUtility.TryParseHtmlString("#"+colors[i],out var color);m.color=color;
            m.SetFloat("_Metallic",i==1?.85f:.25f);m.SetFloat("_Glossiness",i==1?.52f:.32f);
            m.SetFloat("_Coat",i>1?.7f:0);
        }
        foreach(int s in new[]{-1,1})
        {
            var p=new Vector3(s*1.414f,0,.906f);
            Tube(p+Y*.76f,p+Y*3.58f,.085f,0,24,.071f);
            Tube(p+Y*3.55f,p+Y*3.82f-Z*.13f,.089f,1,22,.079f);
            Tube(p+Y*1.39f,p+Y*2.85f,.114f,1);
            for(int n=0;n<15;n++)
                Tube(p+Y*(1.43f+n*.095f),p+Y*(1.451f+n*.095f),.116f,0,16);
            foreach(float h in new[]{1.25f,2.98f})
            {
                Block(p+Y*h-X*s*.081f,new Vector3(.199f,.12f,.25f),0);
                Tube(p+Y*h,p+Y*(h+.064f),.108f,2);
            }
        }
        engine=Build("Turbo · twin stacks");
        // Auxiliary cylinder on the driver's side, clear of the ladder and sliding door.
        var basePt=new Vector3(-1.523f,1.75f,-2.3f);
        Tube(basePt-Z*.73f,basePt+Z*.73f,.157f,3,32);
        foreach(int s in new[]{-1,1})
        {
            var p=basePt+Z*(s*.542f);
            Tube(p-Z*.039f,p+Z*.039f,.165f,0,28);
            Block(p-Y*.163f+X*.064f,new Vector3(.362f,.046f,.085f),1);
            Tube(basePt+Z*s*.71f,basePt+Z*s*.748f,.161f,1,32);
            Tube(basePt+Z*s*.748f,basePt+Z*s*.767f,.094f,0);
        }
        Tube(basePt+Y*.134f,basePt+Y*.206f,.054f,0);
        Tube(basePt+Y*.2f,basePt+Y*.238f,.061f,2,10);
        tank=Build("Auxiliary diesel · 60L");
        foreach(int s in new[]{-1,1})foreach(int axle in new[]{-1,1})
        {
            var p=new Vector3(s*1.333f,.52f,axle*2.47f);
            Vector3 At(float t)=>p+new Vector3(0,Mathf.Cos(t),Mathf.Sin(t))*.643f;
            for(int i=0;i<22;i++)
            {
                var a=At(i*Mathf.PI/22);var b=At((i+1)*Mathf.PI/22);
                Tube(a,b,.047f,0,8);
                if(i%3==1)Tube(a+X*s*.03f,a+X*s*.058f,.027f,1,6);
            }
            var j=p+Z*.69f;
            Tube(j-Y*.13f,j+Y*.33f,.049f,1);
            Tube(j-Y*.09f,j+Y*.19f,.069f,2);
            for(int i=0;i<6;i++)Tube(j+Y*(i*.057f-.093f),j+Y*(i*.057f-.069f),.074f,0);
        }
        lift=Build("Long travel · fenders and dampers");
        Tube(X*.209f,X*.235f,.306f,2,48,.258f);
        Tube(X*.222f,X*.257f,.126f,1,20,.082f);
        for(int i=0;i<24;i++)
        {
            var p=Quaternion.AngleAxis(i*15,X)*Y;
            Tube(X*.235f+p*.284f,X*.249f+p*.284f,.014f,0,6);
            Block(X*.169f+p*.425f,new Vector3(.113f,.1f,.061f),0,i*15);
        }
        rims[0]=Build("Terrain · beadlock");
        for(int i=1;i<4;i++)rims[i]=Build("Terrain · beadlock",meshes[3]);
        // Axles move independently of the sprung body. Do not apply body roll twice.
        foreach(var rim in rims)rim.SetParent(root.parent,false);
        CoachFinish.Bind(root.parent);
    }
    static void Show(Transform t,bool enabled)
    {
        if(t.gameObject.activeSelf!=enabled)t.gameObject.SetActive(enabled);
    }
    public void Sync(RoadGame g)
    {
        Show(engine,g.engine);Show(tank,g.tank);Show(lift,g.suspension);
        foreach(var t in rims)Show(t,g.tires);
    }
    public void Align(int i,float side,Vector3 point,Quaternion axle,bool burst)
    {
        if(!rims[i].gameObject.activeSelf)return;
        rims[i].SetPositionAndRotation(point,axle*Quaternion.Euler(0,side<0?180:0,burst?11:0));
    }
    public void Dispose()
    {
        foreach(var m in meshes)Object.Destroy(m);
        foreach(var m in finish)Object.Destroy(m);
    }
}
