using System.Collections.Generic;
using UnityEngine;

// The whole valley is built once. Only the rendering detail varies with distance.
public class StreamingValley : MonoBehaviour
{
    const int Cell=96;
    readonly Dictionary<string,GameObject> districts=new Dictionary<string,GameObject>();
    GameObject rock;
    RoadGame game;
    Material shale,sand;
    readonly List<Vector2> wrecks=new List<Vector2>();
    Stand tree,dead,grass,grove,bramble;
    Stand[] forest;
    public IReadOnlyList<Vector2> Wrecks=>wrecks;
    public int ActiveDistricts => districts.Count;

    void Start()
    {
        game=GetComponent<RoadGame>();
        tree=new Stand("Tree",230);
        grove=new Stand("Grove",180);
        dead=new Stand("Snag",320);
        grass=new Stand("Tuft",85);
        bramble=new Stand("Bramble",100);
        forest=new[]{tree,grove,dead,grass,bramble};
        rock=new GameObject("Outcrop",typeof(MeshFilter),typeof(MeshRenderer));
        rock.SetActive(false);
        rock.layer=8;
        var shader=Shader.Find("Road/Weathered");
        shale=new Material(shader){color=new Color(.27f,.27f,.235f)};
        sand=new Material(shader){color=new Color(.56f,.32f,.17f)};
        shale.SetFloat("_Road",-1);
        sand.SetFloat("_Road",-1);
        // Jagged, low-sided ridges with a smaller solid core at the base.
        var ridge=new Mesh();
        var points=new List<Vector3>();
        var triangles=new List<int>();
        for(int i=0;i<10;i++)
        {
            float a=i*Mathf.PI*.2f;
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            points.Add(dir*(i%2==0?1:.86f)-Vector3.up*.08f);
            points.Add(dir*(.59f+.23f*Mathf.Cos(i*5)) + Vector3.up*(.62f+.29f*Mathf.Sin(i*9)));
            int n=2*i,j=(n+2)%20;
            triangles.AddRange(new[]{n,n+1,j,j,n+1,j+1,n+1,20,j+1});
        }
        points.Add(new Vector3(-.21f,.93f,.26f));
        ridge.SetVertices(points);
        ridge.SetUVs(0,points.ConvertAll(p=>new Vector2(p.x,p.z)));
        ridge.SetTriangles(triangles,0);
        ridge.RecalculateNormals();
        ridge.RecalculateTangents();
        rock.GetComponent<MeshFilter>().sharedMesh=ridge;
        var shell=rock.AddComponent<MeshCollider>();
        shell.sharedMesh=ridge;

        foreach(var site in WorldPlan.Landmarks)
        {
            var district=Instantiate(Resources.Load<GameObject>("Districts/"+site.Key));
            district.transform.position=Vector3.up*Relief.Height(site.Value.x,site.Value.y);
            districts.Add(site.Key,district);
            foreach(var sign in district.GetComponentsInChildren<TextMesh>())
                sign.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=sign.font.material.mainTexture;
        }
        RefineSolids();
        ReplaceScenery();
        Roadside();
        Canopy.AgeBuildings();
        for(int i=-7;i<=19;i++)
        for(int j=-10;j<=9;j++) BuildCell(new Vector2Int(i,j));
        Debug.Log($"Valley resident: {ActiveDistricts} districts, {wrecks.Count} wrecks, {tree.Count+grove.Count+dead.Count} trees");
    }

    // Open steel structures must not block access through the space between their legs.
    void RefineSolids()
    {
        int frames=0,trees=0;
        foreach(var box in FindObjectsByType<BoxCollider>()){
            if(box.gameObject.layer!=8)continue;
            if(box.name=="Pylon" || box.name=="Foundry"){
                var model=box.GetComponentInChildren<MeshFilter>();
                if(!model || model.transform==box.transform || !model.sharedMesh)continue;
                var shell=model.gameObject.AddComponent<MeshCollider>();
                shell.sharedMesh=model.sharedMesh;
                model.gameObject.layer=8;
                box.enabled=false;frames++;
            }else if(box.name=="Tree" || box.name=="Grove" || box.name=="Snag"){
                var trunk=box.gameObject.AddComponent<CapsuleCollider>();
                trunk.height=4;trunk.radius=.2f;trunk.center=Vector3.up*2;
                box.enabled=false;trees++;
            }
        }
        Debug.Log($"Road clearance: {frames} steel structures, {trees} fitted trunks");
    }
    // Existing placed trees keep their positions.
    readonly List<Vector3> houseSites=new List<Vector3>();
    readonly List<Vector3> nearbySites=new List<Vector3>();
    static bool UnderFloor(Vector3 point,List<Vector3> sites){
        foreach(var p in sites)if(Mathf.Abs(point.x-p.x)<4.18f&&Mathf.Abs(point.z-p.z)<3.67f)return true;
        return false;
    }
    void ReplaceScenery()
    {
        foreach(var t in FindObjectsByType<Transform>())if(t.name=="Enterable 旧民居"||t.name=="Abandoned house")houseSites.Add(t.position);
        Debug.Log("Vegetation exclusions "+houseSites.Count);
        int count=0;
        foreach(var root in FindObjectsByType<Transform>())
        {
            var field=root.name switch {"Tree"=>tree,"Grove"=>grove,"Snag"=>dead,"Tuft"=>grass,"Bramble"=>bramble,_=>null};
            if(field==null)continue;
            var old=root.GetComponentsInChildren<MeshRenderer>();
            if(old.Length==0)continue;
            foreach(var r in old)r.enabled=false;
            if((field==grass||field==bramble)&&UnderFloor(root.position,houseSites))continue;
            field.Add(root.position,Quaternion.Euler(0,root.eulerAngles.y,0),Mathf.Clamp(root.lossyScale.y,.57f,2.8f));
            count++;
        }
        Debug.Log("Botany: converted "+count+" old placements");
    }
    Vector2Int vergeCell=new Vector2Int(-500,-500);
    readonly List<(Vector2 a,Vector2 d,float factor)> roadsNearby=new List<(Vector2,Vector2,float)>();
    // Anchoring clusters on an absolute grid keeps individual plants still while the camera moves.
    void Understory(Vector3 center)
    {
        var cell=new Vector2Int(Mathf.FloorToInt(center.x/12),Mathf.FloorToInt(center.z/12));
        if(cell==vergeCell)return;
        vergeCell=cell;
        nearbySites.Clear();
        foreach(var p in houseSites)if(Mathf.Abs(p.x-center.x)<92&&Mathf.Abs(p.z-center.z)<92)nearbySites.Add(p);
        grass.Trim();bramble.Trim();
        roadsNearby.Clear();
        foreach(var route in WorldPlan.Roads)
        for(int i=1;i<route.Length;i++)
        {
            var a=route[i-1];var b=route[i];
            if(center.x<Mathf.Min(a.x,b.x)-77 || center.x>Mathf.Max(a.x,b.x)+77 ||
               center.z<Mathf.Min(a.y,b.y)-77 || center.z>Mathf.Max(a.y,b.y)+77)continue;
            roadsNearby.Add((a,b-a,1f/Mathf.Max(.001f,(b-a).sqrMagnitude)));
        }
        for(int x=cell.x*6-30;x<=cell.x*6+36;x++)
        for(int z=cell.y*6-30;z<=cell.y*6+36;z++)
        {
            uint seed=unchecked((uint)(x*73856093 ^ z*19349663 ^ 59787));
            float Next(){seed=unchecked(seed*1664525u+1013904223u);return (seed>>8)/16777216f;}
            float px=2*x+2*Next(),pz=2*z+2*Next();
            var v=new Vector2(px,pz);
            float patch=Mathf.PerlinNoise(px*.098f+112,pz*.098f+480);
            if(patch<.32f || Relief.Shore(px,pz)<1.02f)continue;
            float dist=500;
            foreach(var r in roadsNearby)
            {
                var d=v-r.a;
                dist=Mathf.Min(dist,(d-r.d*Mathf.Clamp01(Vector2.Dot(d,r.d)*r.factor)).sqrMagnitude);
            }
            if(dist<24)continue;
            var p=Relief.Ground(new Vector3(px,0,pz));
            bool dry=WorldPlan.IsSand(p)||px>1040;
            if(dry && Next()<.83f)continue;
            if(Mathf.Abs(pz)<60 && px>404 && px<504)continue;
            if(Physics.Raycast(p+Vector3.up*5,Vector3.down,5.1f,1<<8))continue;
            float scale=(.28f+Next()*.61f)*(dry?.64f:1)*(dist<37?.68f:1);
            if(patch>.56f && Next()<.21f && dist>47)
                bramble.Add(p,Quaternion.Euler(0,Next()*360,0),scale*1.42f);
            int n=patch>.55f?7:3;
            for(int k=0;k<n;k++)
            {
                var q=p+new Vector3(Next()*1.64f-.82f,0,Next()*1.64f-.82f);
                if(UnderFloor(q,nearbySites))continue;
                grass.Add(Relief.Ground(q),Quaternion.Euler(0,Next()*360,0),scale*(.61f+Next()*.76f));
            }
        }
    }

    void LateUpdate()
    {
        var eye=game.view.transform.position;
        Understory(eye);
        foreach(var stand in forest) stand.Draw(eye);
    }

    // Matrix data and full collision geometry stay resident for the entire drive.
    sealed class Stand
    {
        readonly List<Matrix4x4> placements=new List<Matrix4x4>();
        readonly Matrix4x4[] near=new Matrix4x4[500], far=new Matrix4x4[500];
        readonly Mesh mesh,proxy;
        readonly Material[] palette;
        readonly Material[] distant;
        readonly float radiusSquared;
        readonly bool small;
        int baseline=-1;
        public void Trim()
        {
            if(baseline<0)baseline=placements.Count;
            else placements.RemoveRange(baseline,placements.Count-baseline);
        }
        public int Count=>placements.Count;
        public void Add(Vector3 p,Quaternion rot,float scale)=>placements.Add(Matrix4x4.TRS(p,rot,Vector3.one*scale));

        public Stand(string name,float radius)
        {
            radiusSquared=radius*radius;
            small=radius<150;
            mesh=Canopy.Build(name,false);
            proxy=Canopy.Build(name,true);
            palette=Canopy.Foliage(name,false);
            distant=Canopy.Foliage(name,true);
        }

        public void Draw(Vector3 eye)
        {
            int n=0,f=0;
            foreach(var matrix in placements)
            {
                float d=(new Vector3(matrix.m03,matrix.m13,matrix.m23)-eye).sqrMagnitude;
                float stagger=.93f+.14f*Mathf.Repeat(matrix.m03*.371f+matrix.m23*.227f,1);
                if(d<radiusSquared*VisualSettings.Density*stagger)
                {
                    near[n++]=matrix;
                    if(n==near.Length){Near(n);n=0;}
                }
                else if(!small || d<350*350*VisualSettings.Density)
                {
                    far[f++]=matrix;
                    if(f==far.Length){Far(f);f=0;}
                }
            }
            if(n>0) Near(n);
            if(f>0) Far(f);
        }
        void Near(int count)
        {
            for(int i=0;i<mesh.subMeshCount && i<palette.Length;i++)
            {
                if(mesh.GetIndexCount(i)==0)continue;
                var rp=new RenderParams(palette[i]){shadowCastingMode=small?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On,receiveShadows=true};
                Graphics.RenderMeshInstanced(rp,mesh,i,near,count);
            }
        }
        void Far(int count)
        {
            for(int i=0;i<proxy.subMeshCount;i++){
                if(proxy.GetIndexCount(i)==0)continue;
                var rp=new RenderParams(distant[i]){shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off,receiveShadows=true};
                Graphics.RenderMeshInstanced(rp,proxy,i,far,count);
            }
        }
        public void Release(){
            Object.Destroy(proxy);Object.Destroy(mesh);
            foreach(var m in palette)Object.Destroy(m);
            foreach(var m in distant)Object.Destroy(m);
        }
    }

    void Roadside()
    {
        var wreck=Resources.Load<GameObject>("Actors/Wreck");
        var rng=new System.Random(381);
        foreach(var road in WorldPlan.Roads)
        {
            float d=55;
            for(int k=1;k<road.Length;k++)
            {
                var delta=road[k]-road[k-1];
                var side=new Vector2(-delta.y,delta.x).normalized;
                for(;d<delta.magnitude;d+=rng.Next(104,232))
                {
                    var p=road[k-1]+delta.normalized*d+side*(rng.Next(2)==1?9:-9);
                    if(Reserved(p) || WorldPlan.Distance(p)<8 || Relief.Shore(p.x,p.y)<1.04f) continue;
                    var pos=Relief.Ground(new Vector3(p.x,0,p.y));
                    var rot=Quaternion.FromToRotation(Vector3.up,Relief.Normal(pos))*Quaternion.LookRotation(new Vector3(delta.x,0,delta.y));
                    var obj=Instantiate(wreck,pos,rot*Quaternion.Euler(0,rng.Next(-40,40)+180*rng.Next(2),0));
                    obj.layer=8;
                    var body=obj.AddComponent<BoxCollider>();
                    body.size=new Vector3(1.92f,1.22f,4.25f);body.center=Vector3.up*.61f;
                    var salvage=obj.AddComponent<LootContainer>();
                    salvage.kind=8;
                    salvage.label="残车发动机舱";
                    wrecks.Add(p);
                }
                d-=delta.magnitude;
            }
        }
    }

    static bool Reserved(Vector2 p)
    {
        if(p.x>302 && p.x<340 && p.y>454 && p.y<481) return true;
        if(p.x>-165 && p.x<1365 && Mathf.Abs(p.y)<61) return true;
        if(p.x>425 && p.x<505 && Mathf.Abs(p.y)<160) return true;
        foreach(var q in WorldPlan.Sites.Values) if(Mathf.Abs(p.x-q.x)<31 && Mathf.Abs(p.y-q.y)<31) return true;
        foreach(var site in WorldPlan.Landmarks.Values)
            if(Mathf.Max(Mathf.Abs(p.x-site.x),Mathf.Abs(p.y-site.y))<71) return true;
        return false;
    }

    void BuildCell(Vector2Int index)
    {
        var group=new GameObject("Verge "+index);

        group.layer=8;
        var rng=new System.Random(unchecked(index.x*73856093 ^ index.y*19349663 ^ 573));
        float Next()=> (float)rng.NextDouble();
        for(int i=0;i<108;i++)
        {
            var p=new Vector2(index.x+Next(),index.y+Next())*Cell;
            if(Reserved(p)||Relief.Shore(p.x,p.y)<1.14f) continue;
            float clear=WorldPlan.Distance(p);
            if(clear<6.45f) continue;
            float room=1000;
            if(clear<34) foreach(var wreck in wrecks) room=Mathf.Min(room,(p-wreck).sqrMagnitude);
            if(room<9) continue;
            bool arid=p.x>730 || p.y< -250 && p.x<200;
            bool border=p.x<WorldPlan.MinX || p.x>WorldPlan.MaxX || Mathf.Abs(p.y)>900;
            var point=new Vector3(p.x,Relief.Height(p.x,p.y)-.025f,p.y);
            if(i<3 || border)
            {
                float radius=Mathf.Min(Mathf.Min(clear-5,Mathf.Sqrt(room)-3),border?23:3+Next()*14);
                if(radius<3 || (border && i>=16)) continue;
                var cliff=Instantiate(rock,point,Quaternion.Euler(0,Next()*360,0),group.transform);
                cliff.transform.localScale=new Vector3(radius,radius*(border?1.25f:.19f+Next()*.54f),radius*.78f);
                cliff.GetComponent<Renderer>().sharedMaterial=arid?sand:shale;
                cliff.SetActive(true);
                continue;
            }
            bool bush=i>=46 || (arid && Next()<.75f);
            var prefab=bush?(!arid && Next()<.35f?bramble:grass):arid || Next()<.19f ? dead : Next()<.32f?grove:tree;
            float size=.76f+Next()*(prefab==grove?.5f:bush?1.5f:2.25f);
            prefab.Add(point,Quaternion.Euler(0,Next()*360,0),size);
            if(bush) continue;
            var trunk=group.AddComponent<CapsuleCollider>();
            trunk.radius=.20f*size;
            trunk.center=point+Vector3.up*(2*size);
            trunk.height=4*size;
        }
    }

    void OnDestroy()
    {
        if(forest!=null) foreach(var stand in forest) stand.Release();
        if(rock) Destroy(rock.GetComponent<MeshFilter>().sharedMesh);
        Destroy(shale);
        Destroy(sand);
    }
}





