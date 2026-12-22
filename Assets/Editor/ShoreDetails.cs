using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Random=UnityEngine.Random;

public static partial class RoadScene
{
    // Cluster small details in local meshes so individual blades and pebbles need no GameObjects.
    sealed class VergeMesh
    {
        readonly List<Vector3> points=new List<Vector3>();
        readonly Dictionary<string,List<int>> faces=new Dictionary<string,List<int>>();
        public void Triangle(Vector3 a,Vector3 b,Vector3 c,string color,bool two=false)
        {
            if(!faces.TryGetValue(color,out var f)) faces[color]=f=new List<int>();
            int n=points.Count;
            points.Add(a);points.Add(b);points.Add(c);
            f.Add(n);f.Add(n+1);f.Add(n+2);
            if(two) Triangle(c,b,a,color);
        }
        public void Rock(Vector3 p,float size,string color)
        {
            Vector3 cap=p+new Vector3(.15f,Random.Range(.38f,1.08f),.12f)*size;
            Vector3 Last(float a)=>p+new Vector3(Mathf.Cos(a),-.21f,Mathf.Sin(a)*.67f)*size;
            Vector3 b=Last(0);
            for(int j=1;j<=7;j++)
            {
                var a=Last(j*(2*Mathf.PI/7));
                var c=Vector3.Lerp(a,cap,.63f)+(a-p)*.32f;
                var d=Vector3.Lerp(b,cap,.63f)+(b-p)*.32f;
                Triangle(a,b,c,color);
                Triangle(b,d,c,color);
                Triangle(c,d,cap,color);
                b=a;
            }
        }
        public void Spray(Vector3 p,float size,bool rush)
        {
            for(int j=0;j<9;j++)
            {
                float a=Random.value*6.28f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-dir.z,0,dir.x)*size*(rush?.023f:.067f);
                var baseP=p+dir*(Random.value*.15f*size)-Vector3.up*.075f;
                float len=size*Random.Range(.51f,1.21f);
                var mid=baseP+(dir*.26f+Vector3.up*.63f)*len;
                var tip=baseP+(rush?dir*.4f+Vector3.up*1.28f:dir*.88f+Vector3.up*.55f)*len;
                string tint=j%3==0?"889354":rush?"937d43":"465b32";
                Triangle(baseP,mid-side,mid+side,tint,true);
                Triangle(mid-side,tip,mid+side,tint,true);
                if(rush && j%4==0)
                    Triangle(tip-side,tip+side,tip+Vector3.up*.19f,"693f27",true);
            }
        }
        public void Bake(string name)
        {
            if(points.Count==0) return;
            var mesh=new Mesh{name=name};
            if(points.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.subMeshCount=faces.Count;
            var paints=new List<Material>();
            foreach(var part in faces)
            {
                mesh.SetTriangles(part.Value,paints.Count,false);
                paints.Add(Paint(part.Key));
            }
            mesh.RecalculateBounds();mesh.RecalculateNormals();
            string path="Assets/Highways/"+name+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved)EditorUtility.CopySerialized(mesh,saved);
            else AssetDatabase.CreateAsset(mesh,path);
            var obj=new GameObject(name);
            obj.transform.SetParent(scenery,false);
            obj.AddComponent<MeshFilter>().sharedMesh=saved?saved:mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterials=paints.ToArray();
        }
    }

    // Match the triangle split of Highlands rather than the continuous height on steep banks.
    static Vector3 BankPoint(float x,float z)
    {
        float a=Mathf.Floor(x/4)*4,b=155+Mathf.Floor((z-155)/4)*4;
        float u=(x-a)/4,v=(z-b)/4;
        float right=Relief.Height(a+4,b),top=Relief.Height(a,b+4);
        float y=u+v<1?Relief.Height(a,b)*(1-u-v)+right*u+top*v:
            Relief.Height(a+4,b+4)*(u+v-1)+right*(1-v)+top*(1-u);
        return new Vector3(x,y-.07f,z);
    }

    static void ShoreDetails()
    {
        var state=Random.state;
        Random.InitState(17298);
        for(int sector=0;sector<8;sector++)
        {
            var mesh=new VergeMesh();
            for(int i=0;i<21;i++)
            {
                float angle=(sector+Random.value)*Mathf.PI*.25f;
                var dir=new Vector2(93*Mathf.Cos(angle),71*Mathf.Sin(angle));
                float a=.74f,b=1.12f;
                for(int step=0;step<9;step++)
                {
                    float m=(a+b)*.5f;
                    var q=Relief.Lake+dir*m;
                    if(BankPoint(q.x,q.y).y<32.1f)a=m;else b=m;
                }
                var centre=Relief.Lake+dir*b;
                for(int j=0;j<13;j++)
                {
                    var q=centre+Random.insideUnitCircle*2.45f;
                    var p=BankPoint(q.x,q.y);
                    if(p.y<31.37f || WorldPlan.Distance(q)<6)continue;
                    if(j<5)mesh.Rock(p,Random.Range(.16f,.89f),j%2==0?"666554":"494f46");
                    else mesh.Spray(p,Random.Range(.36f,1.09f),p.y<32.72f);
                }
                var shoulder=Relief.Lake+dir*Random.Range(1.01f,1.16f);
                for(int n=0;n<10;n++)
                {
                    var q=shoulder+Random.insideUnitCircle*3.2f;
                    if(WorldPlan.Distance(q)<5.8f)continue;
                    mesh.Spray(BankPoint(q.x,q.y),Random.Range(.2f,.81f),false);
                }
            }
            mesh.Bake("Lakeshore"+sector);
        }

        // A swamped fishing skiff and the remnants of a mooring, below the road.
        var skiff=new GameObject("Flooded skiff").transform;
        skiff.SetParent(scenery,false);
        skiff.position=new Vector3(377,32.06f,453);
        skiff.rotation=Quaternion.Euler(6,29,14);
        Piece(skiff,"Keel",Vector3.zero,new Vector3(1.45f,.17f,4),"403128");
        foreach(int s in new[]{-1,1})
        {
            Piece(skiff,"Hull",new Vector3(s*.78f,.29f,-.34f),new Vector3(.09f,.78f,3.46f),"34565d").localRotation=Quaternion.Euler(0,0,-14*s);
            Piece(skiff,"Bow",new Vector3(s*.44f,.36f,2),new Vector3(.1f,.87f,1.67f),"486974").localRotation=Quaternion.Euler(0,-32*s,-12*s);
            Piece(skiff,"Gunwale",new Vector3(s*.87f,.7f,-.34f),new Vector3(.12f,.1f,3.5f),"b88f59");
            Piece(skiff,"Bench",new Vector3(0,.53f,.92f*s),new Vector3(1.65f,.09f,.45f),"886248");
        }
        Piece(skiff,"Transom",new Vector3(0,.31f,-2.04f),new Vector3(1.62f,.78f,.12f),"34565d");
        for(int i=0;i<5;i++)
        {
            var foot=new Vector3(369+i*2,31,448+i%2*2);
            Drum(foot,.18f,Random.Range(4.1f,6.2f),"554335").rotation=Quaternion.Euler(3*i,0,-8);
        }

        for(int k=0;k<6;k++)
        {
            var batch=new VergeMesh();
            bool town=k<2;
            for(int i=0;i<42;i++)
            {
                int side=i%2==0?1:-1;
                float x=(town?22+(k*84):244+(k-2)*44)+Random.value*(town?84:44);
                float z=side*Random.Range(6.6f,town?8.3f:19f);
                if(WorldPlan.Distance(new Vector2(x,z))<6.6f)continue;
                if(town && x<38 && side>0)continue;
                var origin=new Vector3(x,0,z);
                for(int j=0;j<13;j++)
                {
                    var delta=Random.insideUnitCircle*1.92f;
                    var p=origin+new Vector3(delta.x,0,delta.y);
                    if(WorldPlan.Distance(new Vector2(p.x,p.z))<5.52f)continue;
                    if(j<4)batch.Rock(p,Random.Range(.07f,.32f),town?"827466":"595646");
                    else batch.Spray(p,Random.Range(.18f,town?.47f:.81f),false);
                }
                if(!town && i%7==0 && Mathf.Abs(z)>11)
                {
                    var log=Drum(origin+Vector3.up*.2f,.23f,4,"553f2f",true);
                    log.rotation=Quaternion.Euler(0,Random.Range(-25,25),90);
                    Rod(origin,origin+new Vector3(.53f,.82f,.34f),.12f,"553f2f");
                }
            }
            batch.Bake("RoadsideBanks"+k);
        }
        foreach(int x in new[]{54,80,107,133,158})
        {
            int side=x%2==0?1:-1;
            var p=new Vector3(x,0,side*7.53f);
            if(WorldPlan.Distance(new Vector2(p.x,p.z))<7)continue;
            var pole=Barrier("Damaged post",p+Vector3.up*1.1f,new Vector3(.09f,2.24f,.09f),"65675b");
            pole.rotation=Quaternion.Euler(-side*12,0,x%13);
            var sign=p+pole.up*2.14f;
            Box("Faded warning",sign,new Vector3(.062f,.72f,.72f),"bb702e").rotation=Quaternion.Euler(45,-11,x%13);
            foreach(int j in new[]{-1,1}) Billboard("!",sign+Vector3.right*.058f*j,-90*j,.075f,"282824");
        }
        Random.state=state;
    }
}
