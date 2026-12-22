using System.Collections.Generic;
using UnityEngine;

public static class Canopy
{
    public static Material[] Foliage(string id,bool distant)
    {
        bool pine=id=="Tree",grass=id=="Tuft";
        var leaf=new Material(Resources.Load<Shader>("Dapple")){enableInstancing=true};
        leaf.mainTexture=Resources.Load<Texture2D>(grass?"Fescue":pine?"Cedar":"Hazel");
        // Alpha mipmaps average sparse needles away; keep the distant crown visible.
        float cutoff=pine?.28f:grass?.51f:.46f;
        leaf.SetFloat("_Cutoff",distant?cutoff*.54f:cutoff);
        leaf.SetTexture("_Bark",Resources.Load<Texture2D>("Spall"));
        return new[]{leaf};
    }

    public static Mesh Build(string id,bool distant)
    {
        bool pine=id=="Tree",oak=id=="Grove",bush=id=="Bramble",grass=id=="Tuft";
        var mesh=new Mesh{name=(distant?"Far ":"Near ")+id};
        var points=new List<Vector3>();
        var colors=new List<Color>();
        var normals=new List<Vector3>();
        var uv=new List<Vector2>();
        var wood=new List<int>();
        var leaves=new List<int>();
        var rng=new System.Random(16073+id.Length);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        Vector3 Dir(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        void Add(Vector3 p,Vector3 n,float brightness,float x,float y)
        {
            points.Add(p);colors.Add(new Color(brightness,brightness,brightness));
            normals.Add(n.normalized);uv.Add(new Vector2(x,y));
        }
        void Limb(Vector3 a,Vector3 b,float lo,float hi,int sides=5)
        {
            var frame=Quaternion.FromToRotation(Vector3.up,b-a);
            int start=points.Count;
            for(int j=0;j<sides;j++)
            {
                var n=frame*Dir(j*(Mathf.PI*2/sides));
                Add(a+n*lo,n,.75f,0,0);
                Add(b+n*hi,n,.95f,0,1);
                int ix=start+2*j,next=start+2*((j+1)%sides);
                wood.AddRange(new[]{ix,ix+1,next,next,ix+1,next+1});
            }
        }
        void Spray(Vector3 a,Vector3 b,Vector3 cross,float k)
        {
            int i=points.Count;
            var n=Vector3.up+(b-a).normalized*.46f;
            Add(a-cross,n-cross*.25f,k*.56f,0,0);
            Add(a+cross,n+cross*.25f,k*.56f,1,0);
            Add(b-cross,n-cross*.31f,k,0,1);
            Add(b+cross,n+cross*.31f,k,1,1);
            leaves.AddRange(new[]{i,i+2,i+1,i+1,i+2,i+3});
        }
        if(grass || bush)
        {
            for(int j=0;j<(distant?3:grass?4:9);j++)
            {
                Vector3 d=Dir(j*2.4f);
                var a=d*R(.05f,.51f)-Vector3.up*.06f;
                Spray(a,a+d*R(.09f,.43f)+Vector3.up*R(.28f,bush?1.08f:.66f),Vector3.Cross(d,Vector3.up)*R(.16f,.49f),R(.73f,1.16f));
            }
        }
        else
        {
            float height=pine?6.7f:oak?5.1f:4.4f;
            // Keep both LODs attached to exactly the same root, fork, and crown.
            Vector3 Axis(float y){
                float t=Mathf.Clamp01(y/height);
                return new Vector3(.068f*Mathf.Sin(t*5),y,-.046f*Mathf.Sin(t*4));
            }
            int sides=distant?5:14;
            int previous=-1;
            void Ring(float y,float radius){
                int start=points.Count;
                for(int j=0;j<sides;j++){
                    float a=j*2*Mathf.PI/sides;
                    var n=Dir(a);
                    float ridges=1+.052f*Mathf.Sin(a*5+y*.6f)+.029f*Mathf.Sin(a*3-y);
                    Add(Axis(y)+n*radius*ridges,n,.85f,0,0);
                    if(previous>=0){
                        int k=(j+1)%sides;
                        wood.AddRange(new[]{previous+j,start+j,previous+k,previous+k,start+j,start+k});
                    }
                }
                previous=start;
            }
            Ring(-.52f,.338f);
            Ring(.55f,.214f);
            Ring(height*.38f,.174f);
            Ring(height*.76f,.108f);
            Ring(height,.038f);
            for(int j=1;j<sides-1;j++)wood.AddRange(new[]{previous,previous+j+1,previous+j});
            if(!distant)for(int j=0;j<8;j++){
                var d=Dir(j*2.39996f);
                var mid=d*R(.23f,.37f)+Vector3.up*R(.06f,.23f);
                Limb(Axis(R(.4f,.83f)),mid,.104f,.086f,6);
                Limb(mid,d*R(.53f,.82f)-Vector3.up*.15f,.089f,.014f,6);
            }
            int count=distant?(pine?19:oak?13:6):pine?71:oak?33:11;
            for(int j=0;j<count;j++)
            {
                float t=j/(float)count;
                var d=Dir(j*2.39996f+R(-.28f,.28f));
                var a=Axis(height*(.29f+t*.67f));
                var b=a+d*(pine?(1-.81f*t)*R(1.37f,2.06f):R(.94f,2.05f)*(1-.49f*t))+Vector3.up*(pine?R(-.32f,.125f):R(.54f,1.8f));
                Vector3 side=Vector3.Cross(Vector3.up,d);
                if(distant && (pine||oak)){
                    if(pine){
                        var basePt=a-Vector3.up*.28f;
                        Spray(basePt,b+d*.34f+Vector3.up*.51f,(side+Vector3.up*.55f)*(1.21f-.8f*t),1.08f);
                        Spray(basePt,b+d*.31f+Vector3.up*.34f,(side*.31f+Vector3.up)*(.96f-.5f*t),.96f);
                    }else{
                        var tip=b+d*.57f+Vector3.up*1.19f;
                        Spray(a,tip,side*1.21f,1.08f);
                        Spray(a,tip,(d+Vector3.up*.23f)*1.05f,.92f);
                    }
                    continue;
                }
                Limb(a,b,pine?.043f:.078f,.012f,distant?3:5);
                if(!pine&&!oak){Limb(Vector3.Lerp(a,b,.63f),b+side*.53f+Vector3.up*.25f,.034f,.01f);continue;}
                if(pine)
                {
                    float w=(b-a).magnitude*.5f;
                    var tip=b+d*.17f+Vector3.up*.11f;
                    Spray(a,tip,side*w,1.05f);
                    Spray(a,tip,(side*.35f+Vector3.up)*w*.72f,R(.73f,1.13f));
                }
                else for(int q=-1;q<=1;q++)
                {
                    var end=b+d*.56f+side*q*.83f+Vector3.up*R(.52f,1.51f);
                    var mid=Vector3.Lerp(a,b,.63f);
                    Spray(mid,end,(side+Vector3.up*R(-.73f,.71f))*.67f,R(.7f,1.2f));
                    Spray(b,end,d*.57f,R(.7f,1.15f));
                }
            }
            if(pine)for(int k=0;k<4;k++)Spray(Vector3.up*5.67f,Vector3.up*7.1f,Dir(k*.79f)*.43f,1.12f);
        }
        // Bark and leaf cards share a draw, including camera and shadow passes.
        foreach(int index in wood){
            var c=colors[index];c.a=0;colors[index]=c;
        }
        wood.AddRange(leaves);
        mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetColors(colors);
        mesh.SetTriangles(wood,0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static void AgeBuildings()
    {
        var shader=Resources.Load<Shader>("Spalled");
        var map=Resources.Load<Texture2D>("Spall");
        int count=0;
        foreach(var m in Resources.FindObjectsOfTypeAll<Material>())
        {
            if(m.name.Length!=6||!uint.TryParse(m.name,System.Globalization.NumberStyles.HexNumber,null,out _)||
                m.IsKeywordEnabled("_EMISSION") || m.shader.name!="Standard")continue;
            Color c=m.color;
            if(c.maxColorComponent<.29f || c.b>c.r*1.12f || c.g>c.r*1.28f || c.r>c.g*1.83f || (m.HasProperty("_Glossiness") && m.GetFloat("_Glossiness")>.56f))continue;
            m.shader=shader;m.color=c;m.mainTexture=map;m.enableInstancing=true;count++;
        }
        Debug.Log($"Botany: weathered {count} surface materials");
    }
}
