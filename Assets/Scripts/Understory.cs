using UnityEngine;
using System.Collections.Generic;

// Seeded habitat patches. Camera movement only changes the visible sample window.
// All plants use the same GPU-instanced material, with bend weights in UV.y.
public sealed class Understory : MonoBehaviour
{
    RoadGame game;
    Material foliage;
    enum Kind { Bracken, Oxeye, Poppy, Bulrush, Yucca, Oats, Raven, Admiral }
    sealed class Species
    {
        public Mesh mesh;
        public readonly Matrix4x4[] instances=new Matrix4x4[500];
        public int count;
        public void Place(Vector3 p,Quaternion orientation,float scale)
        {
            if(count<instances.Length)instances[count++]=Matrix4x4.TRS(p,orientation,Vector3.one*scale);
        }
    }
    readonly Species[] species=new Species[8];
    static readonly Vector3 U=Vector3.up;
    static Vector3 Dir(float a)=>new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
    static Color Tint(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    public static void Install(RoadGame g)
    {
        if(!g || g.GetComponent<Understory>() || !SystemInfo.supportsInstancing)return;
        var shader=Resources.Load<Shader>("Understory");
        if(!shader || !shader.isSupported)return;
        var cover=g.gameObject.AddComponent<Understory>();
        cover.game=g;
        cover.foliage=new Material(shader){enableInstancing=true,mainTexture=Resources.Load<Texture2D>("Mottled")};
        for(int i=0;i<cover.species.Length;i++)
            cover.species[i]=new Species{mesh=Model((Kind)i)};
    }

    static Mesh Model(Kind kind)
    {
        var verts=new List<Vector3>();
        var cols=new List<Color32>();
        var uv=new List<Vector2>();
        var norms=new List<Vector3>();
        var faces=new List<int>();
        var rng=new System.Random(71+(int)kind);
        float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
        bool flyer=kind==Kind.Raven || kind==Kind.Admiral;
        void Vertex(Vector3 p,Color c,Vector3 normal)
        {
            verts.Add(p);cols.Add(c);norms.Add(normal);
            uv.Add(flyer?new Vector2(.001f+Mathf.Abs(p.x)*.77f,0):new Vector2(0,Mathf.Max(0,p.y)));
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Color color,float ao=.7f)
        {
            int first=verts.Count;
            var n=Vector3.Cross(b-a,c-a).normalized;
            if(n.y<0)n=-n;
            n=(n+U*.67f).normalized;
            Vertex(a,color*ao,n);Vertex(b,color,n);Vertex(c,color,n);
            faces.Add(first);faces.Add(first+1);faces.Add(first+2);
        }
        void Rod(Vector3 a,Vector3 b,float radius,Color color)
        {
            for(int j=0;j<3;j++){
                var p=Dir(j*2.094395f)*radius;
                var q=Dir((j+1)*2.094395f)*radius;
                Face(a+p,b+p,b+q,color);
                Face(a+p,b+q,a+q,color);
            }
        }
        void Blade(Vector3 a,Vector3 b,float width,float bow,Color color)
        {
            Vector3 lateral=Vector3.Cross(U,b-a).normalized*width;
            Vector3 mid=Vector3.Lerp(a,b,.48f)+U*bow;
            var ridge=mid+U*(width*.31f);
            Face(a,mid-lateral,ridge,color,.37f);
            Face(a,ridge,mid+lateral,color*.77f,.35f);
            Face(ridge,mid-lateral,b,color*1.19f);
            Face(ridge,b,mid+lateral,color);
        }
        if(flyer)
        {
            bool moth=kind==Kind.Admiral;
            Color ink=Tint(moth?0x40291f:0x202328);
            var nose=Vector3.forward*.32f;
            var tail=Vector3.back*.42f;
            for(int sign=-1;sign<=1;sign+=2)
            {
                Vector3 Wing(float x,float z)=>new Vector3(x*sign,.04f,z);
                var shoulder=Wing(.09f,.14f);
                var elbow=Wing(.42f,.22f);
                Face(nose,shoulder,tail,ink);
                Face(nose,shoulder,U*.13f,ink);
                Face(tail,shoulder,U*.13f,ink);
                Face(shoulder,elbow,Wing(.14f,-.17f),ink);
                Face(Wing(.14f,-.17f),elbow,Wing(.49f,-.1f),ink);
                Face(Wing(0,-.19f),Wing(.13f,-.43f),tail,ink);
                Face(Wing(.14f,-.17f),tail,shoulder,ink);
                for(int k=0;k<7;k++){
                    var root=Vector3.Lerp(elbow,Wing(.48f,-.1f),k/7f);
                    var tip=Wing(.76f-k*k*.0058f,.22f-k*.077f);
                    Face(root,tip,root+Vector3.back*.127f,moth && k<5?Tint(0xd56924):ink*R(.81f,1.29f));
                }
                if(moth)Face(Wing(.1f,.24f),Wing(.65f,.4f),Wing(.45f,.09f),Tint(0xe29942));
            }
        }
        else if(kind==Kind.Bracken){
            for(int j=0;j<7;j++){
                var d=Dir(j*2.4f);
                float h=R(.32f,.72f),length=R(.31f,.66f);
                Vector3 Point(float t)=>d*t*length+U*(h*t*(2.73f-1.98f*t)-.04f);
                for(int k=0;k<10;k++){
                    float t=k*.1f;
                    var p=Point(t);
                    var next=Point(t+.1f);
                    Face(p,next,p+Vector3.Cross(d,U)*.012f,Tint(0x84883e));
                    if(k<2)continue;
                    float width=.125f*(1-t*t);
                    for(int s=-1;s<=1;s+=2){
                        var tip=p+(Vector3.Cross(U,d)*s+d*.63f)*width+U*.023f;
                        Face(p,next,tip,Tint(0x596e30)*R(.7f,1.35f));
                    }
                }
            }
        }
        else {
            bool reed=kind==Kind.Bulrush,desert=kind==Kind.Yucca,grass=kind==Kind.Oats;
            for(int j=0;j<(desert?25:reed?15:12);j++){
                var d=Dir(j*2.4f);
                var origin=d*(desert?.016f:R(.02f,.26f))-U*.033f;
                var tip=origin+d*R(.13f,.47f)+U*(desert?.13f+j*.019f:reed?R(.34f,1.32f):R(.12f,.44f));
                Blade(origin,tip,desert?.045f:grass?.011f:.024f,desert?.031f:.113f,
                    Tint(desert?0x80845d:grass?0xa09254:reed?0x637038:0x6e7b33)*R(.73f,1.25f));
            }
            for(int j=0;j<(desert?1:grass?7:5);j++){
                var d=Dir(2.4f*j+R(0,.72f));
                var root=d*(desert?0:R(.05f,.31f))-U*.03f;
                float height=reed?R(1.1f,1.65f):desert?.86f:R(.42f,.81f);
                var head=root+U*height+d*R(.03f,.19f);
                Rod(root,head,reed?.011f:.005f,Tint(grass?0xb09c58:0x838448));
                if(reed){
                    Rod(head,head+U*.19f,.026f,Tint(0x69402a));
                    Rod(head+U*.19f,head+U*.25f,.006f,Tint(0xb59965));
                }else if(grass || desert){
                    for(int i=0;i<9;i++){
                        var seed=head+U*(i*.019f);
                        Blade(seed,seed+Dir(i*2.4f)*(.057f-i*.005f)+U*.079f,desert?.024f:.011f,.002f,Tint(desert?0xd5b98a:0xd0ae6e));
                    }
                }else{
                    for(int i=1;i<4;i++){
                        var growth=Vector3.Lerp(root,head,i*.18f);
                        Blade(growth,growth+Dir(i*2.4f+j)*.15f+U*.063f,.02f,.04f,Tint(0x627132));
                    }
                    bool red=kind==Kind.Poppy;
                    int petals=red?6:10;
                    for(int i=0;i<petals;i++){
                        var v=Dir(i*6.283185f/petals);
                        var side=Vector3.Cross(v,U)*(red?.031f:.013f);
                        var lip=head+v*R(.039f,.058f)+U*(R(-.014f,.01f)+(red?.027f:0));
                        Face(head,lip+side,lip-side,Tint(red?0xd44d29:0xebe2c8)*R(.83f,1.08f));
                        Face(head+U*.013f,head+v*.019f,head+Dir((i+1)*6.283185f/petals)*.019f,Tint(red?0x2d211c:0xe9ab35));
                    }
                }
            }
        }
        var mesh=new Mesh{name="Habitat "+kind};
        mesh.SetVertices(verts);mesh.SetColors(cols);mesh.SetNormals(norms);mesh.SetUVs(0,uv);
        mesh.SetTriangles(faces,0);
        var bounds=mesh.bounds;bounds.Expand(flyer?1.5f:.42f);mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }

    Vector2Int cell=new Vector2Int(-999,-999);
    readonly List<(Vector2 a,Vector2 v,float inv)> segments=new List<(Vector2,Vector2,float)>();
    readonly List<Vector3> nectar=new List<Vector3>();
    float density;
    void Scatter(Vector3 eye)
    {
        var grid=new Vector2Int(Mathf.FloorToInt(eye.x/10),Mathf.FloorToInt(eye.z/10));
        if(cell==grid && density==VisualSettings.Density)return;
        cell=grid;density=VisualSettings.Density;
        foreach(var group in species)group.count=0;
        nectar.Clear();segments.Clear();
        foreach(var route in WorldPlan.Roads)
        for(int i=1;i<route.Length;i++){
            Vector2 a=route[i-1],b=route[i];
            if(eye.x<Mathf.Min(a.x,b.x)-82 || eye.x>Mathf.Max(a.x,b.x)+82 ||
               eye.z<Mathf.Min(a.y,b.y)-82 || eye.z>Mathf.Max(a.y,b.y)+82)continue;
            segments.Add((a,b-a,1/Mathf.Max(.001f,(b-a).sqrMagnitude)));
        }
        for(int x=grid.x*4-24;x<=grid.x*4+27;x++)
        for(int z=grid.y*4-24;z<=grid.y*4+27;z++){
            uint seed=unchecked((uint)(x*1103515245 ^ z*879563 ^ 427891));
            float Next(){seed=unchecked(seed*1664525u+1013904223u);return (seed>>8)/16777216f;}
            var v=new Vector2((x+Next())*2.5f,(z+Next())*2.5f);
            if((v-new Vector2(grid.x*10+5,grid.y*10+5)).sqrMagnitude>64*64)continue;
            if(v.x>404 && v.x<504 && Mathf.Abs(v.y)<60)continue;
            var p=Relief.Ground(new Vector3(v.x,0,v.y));
            float shore=Relief.Shore(p.x,p.z);
            if(shore<.966f || WorldPlan.OnRock(p))continue;
            float patch=Mathf.PerlinNoise(261+p.x*.081f,105+p.z*.081f);
            bool shoreBand=shore<1.065f;
            bool wet=shoreBand || (p.z< -200 && p.x>240 && p.x<800) ||
                        (Mathf.Abs(p.z)<180 && p.x>500 && p.x<640);
            bool sand=WorldPlan.IsSand(p) || (p.z< -200 && p.x>800);
            bool woods=p.z>200 && p.x<700 || p.x>230 && p.x<430 && p.z> -200;
            if(!shoreBand && (patch<.46f || Next()>(sand?.17f:wet?.45f:.32f)*density))continue;
            float dist=10000;
            foreach(var segment in segments){
                var d=v-segment.a;
                dist=Mathf.Min(dist,(d-segment.v*Mathf.Clamp01(Vector2.Dot(d,segment.v)*segment.inv)).sqrMagnitude);
            }
            if(dist<31 || Physics.CheckSphere(p+U*.44f,.56f,1<<8,QueryTriggerInteraction.Ignore))continue;
            if(p.z>155 && Relief.Normal(p).y<.83f)continue;
            float band=Mathf.PerlinNoise(434+p.x*.039f,278+p.z*.039f);
            Kind kind=sand?(band<.53f?Kind.Oats:Kind.Yucca):wet?Kind.Bulrush:
                woods && band>.42f?Kind.Bracken:band<.43f?Kind.Oats:band>.58f?Kind.Poppy:Kind.Oxeye;
            float scale=(.65f+Next()*.65f)*(dist<50?.81f:1);
            species[(int)kind].Place(p,Quaternion.Euler(0,Next()*360,0),scale);
            if(kind==Kind.Oxeye || kind==Kind.Poppy)nectar.Add(p+U*scale*.72f);
        }
    }
    static readonly Vector2[] roosts={
        new Vector2(-86,19),new Vector2(165,-22),new Vector2(472,425),new Vector2(554,18),
        new Vector2(1198,22),new Vector2(560,-585),new Vector2(-325,390),new Vector2(274,580),
        new Vector2(935,525),new Vector2(1510,204),new Vector2(-231,-438),new Vector2(1210,-490)
    };
    void Wildlife(Vector3 eye)
    {
        float t=Time.time;
        var flock=species[(int)Kind.Raven];
        var insects=species[(int)Kind.Admiral];
        flock.count=insects.count=0;
        if(game.Sky && game.Sky.IsNight)return;
        foreach(var home in roosts){
            if((new Vector2(eye.x,eye.z)-home).sqrMagnitude>240*240)continue;
            for(int i=0;i<8;i++){
                float a=t*.28f+home.x*.37f-i*.12f+Mathf.Sin(i*3.81f+t*.19f)*.22f;
                var d=Dir(a);
                var p=new Vector3(home.x,0,home.y)+d*(32+Mathf.Sin(i*1.36f)*9);
                p.y=Relief.Height(home.x,home.y)+29+i*.91f+Mathf.Sin(t*.93f+i)*1.4f;
                flock.Place(p,Quaternion.Euler(0,90+a*Mathf.Rad2Deg,-14+Mathf.Cos(t+i)*7),.92f);
            }
        }
        if(Weather.RainAmount>.18f)return;
        foreach(var flower in nectar){
            if((flower-eye).sqrMagnitude>17*17 || Mathf.Sin(flower.z*71+flower.x*45)<.67f)continue;
            float phase=t*1.8f+flower.x;
            var p=flower+Dir(phase)*(.31f+.25f*Mathf.Sin(phase*.62f))+U*(.16f+.09f*Mathf.Cos(t*4+flower.z));
            insects.Place(p,Quaternion.Euler(23,90+phase*Mathf.Rad2Deg,-15),.069f);
        }
    }
    void LateUpdate()
    {
        if(!game || !game.view)return;
        var eye=game.view.transform.position;
        Scatter(eye);
        Wildlife(eye);
        var rp=new RenderParams(foliage){shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off,receiveShadows=true};
        foreach(var group in species)
            if(group.count>0)Graphics.RenderMeshInstanced(rp,group.mesh,0,group.instances,group.count);
    }
    void OnDestroy()
    {
        foreach(var group in species)if(group!=null)Destroy(group.mesh);
        if(foliage)Destroy(foliage);
    }
}
