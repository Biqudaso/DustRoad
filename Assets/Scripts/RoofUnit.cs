using UnityEngine;

public sealed class RoofUnit
{
    public readonly Transform muzzle,body,root;
    readonly Transform rotor;
    readonly Quaternion bind;
    readonly Vector3 bore;
    readonly bool flame;
    float spin;
    public float next;
    public Vector3 Direction=>(muzzle.position-body.position).normalized;
    public RoofUnit(GameObject kit,bool fire)
    {
        flame=fire;root=kit.transform;
        foreach(Transform part in root)part.gameObject.SetActive(false);
        root.localPosition=fire?new Vector3(.16f,3.05f,1.89f):new Vector3(-.14f,3.45f,-.64f);
        var model=Object.Instantiate(Resources.Load<GameObject>(fire?"RoofFlame":"RoofGun"),root,false);
        foreach(var t in model.GetComponentsInChildren<Transform>(true))
        {
            if(t.name=="Body")body=t;
            if(t.name=="Muzzle")muzzle=t;
            if(t.name=="Rotor")rotor=t;
        }
        if(!body || !muzzle){Debug.LogError("Missing roof attachment "+model.name);return;}
        bind=body.localRotation;
        bore=body.parent.InverseTransformDirection(Direction);
        Debug.Log("Roof "+model.name+" axis "+bore+" pivot "+root.InverseTransformPoint(body.position)+" tip "+root.InverseTransformPoint(muzzle.position));
        body.localRotation=Quaternion.FromToRotation(bore,fire?Vector3.forward:Vector3.back)*bind;
    }

    public bool Track(Vector3? point,float dt)
    {
        if(!body || !muzzle)return false;
        Vector3 aim=point.HasValue?body.parent.InverseTransformDirection((point.Value-body.position).normalized):flame?Vector3.forward:Vector3.back;
        float yaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg;
        float pitch=Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(aim.y,-1,1))*Mathf.Rad2Deg,-35,52);
        Quaternion wanted=Quaternion.Euler(pitch,yaw,0)*Quaternion.FromToRotation(bore,Vector3.forward)*bind;
        body.localRotation=Quaternion.RotateTowards(body.localRotation,wanted,(point.HasValue?198:62)*dt);
        if(rotor && !flame){
            spin=Mathf.MoveTowards(spin,point.HasValue?1020:0,dt*3200);
            rotor.RotateAround(body.position,Direction,spin*dt);
        }
        return point.HasValue && Vector3.Dot(Direction,(point.Value-body.position).normalized)>.997f;
    }
    public static void Ram(GameObject kit)
    {
        foreach(Transform t in kit.transform)t.gameObject.SetActive(false);
        var vertices=new System.Collections.Generic.List<Vector3>();
        var faces=new System.Collections.Generic.List<int>();
        for(int i=-4;i<=4;i++)
        {
            float x=i*.285f;
            Vector3 p=new Vector3(x,.69f,3.89f);
            int n=vertices.Count;
            for(int j=0;j<4;j++){
                float a=j*Mathf.PI*.5f;
                vertices.Add(p+new Vector3(.115f*Mathf.Cos(a),.121f*Mathf.Sin(a),0));
                faces.AddRange(new[]{n+j,n+(j+1)%4,n+4,n+(j+1)%4,n+j,n+5});
            }
            vertices.Add(p+new Vector3(.018f*i,.082f,.54f+.045f*Mathf.Abs(i)));
            vertices.Add(p-Vector3.forward*.09f);
        }
        var mesh=new Mesh{name="Ram teeth"};
        mesh.SetVertices(vertices);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
        kit.AddComponent<MeshFilter>().mesh=mesh;
        var mat=new Material(Shader.Find("Road/Coachwork")){color=new Color(.41f,.37f,.3f)};
        mat.SetFloat("_Metallic",.86f);mat.SetFloat("_Glossiness",.51f);
        kit.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
}
