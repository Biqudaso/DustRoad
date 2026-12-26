using UnityEngine;
using System.Collections.Generic;

// The blade crosses the reticle midway through the cutting arc (.145 seconds).
internal readonly struct BladeStroke
{
    public readonly float wind, hit, follow;
    public float Weight => wind+follow;
    public BladeStroke(float age)
    {
        float drawn=Mathf.SmoothStep(0,1,age/.068f);
        float arc=Mathf.SmoothStep(0,1,(age-.068f)/.154f);
        float release=Mathf.SmoothStep(0,1,(age-.232f)/.198f);
        wind=drawn*(1-arc);
        hit=4*arc*(1-arc);
        follow=arc*(1-release);
    }
}

[DefaultExecutionOrder(90)]
public class DriverView : MonoBehaviour
{
    RoadGame game;
    DriveSim sim;
    readonly Transform[] fists = new Transform[2], index = new Transform[2], sleeves = new Transform[2];
    public Transform RightHand => fists[1];
    Transform pistol, blade, wheel, spare, cartridge;
    Transform eyeTip,worldTip,eyeSlide,worldSlide;
    public Transform Muzzle => game.firstPerson||game.inside?eyeTip:worldTip;
    RoadMotion stride;
    readonly List<Renderer> seatedBody=new List<Renderer>();
    void BuildLap(Transform player){
        stride=player.GetComponent<RoadMotion>();
        bool Included(Transform joint){
            if(!joint)return false;
            var id=joint.name;
            return id=="Pelvis"||id=="Spine"||id.EndsWith("Thigh")||id.EndsWith("Calf")||id.EndsWith("Boot");
        }
        foreach(var source in player.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            var mesh=source.sharedMesh;
            if(!mesh||!mesh.isReadable)continue;
            var weights=mesh.boneWeights;
            var bones=source.bones;
            if(weights.Length!=mesh.vertexCount||bones.Length==0)continue;
            var copy=Instantiate(mesh);meshes.Add(copy);
            var bind=mesh.bindposes;
            var points=mesh.vertices;
            var keep=new bool[points.Length];
            for(int k=0;k<points.Length;k++){
                int index=weights[k].boneIndex0;
                var bone=bones[index];
                if(!Included(bone))continue;
                var rest=player.InverseTransformPoint(bone.TransformPoint(bind[index].MultiplyPoint3x4(points[k])));
                keep[k]=rest.y<1.24f;
            }
            bool Keep(int vertex)=>keep[vertex];
            for(int j=0;j<copy.subMeshCount;j++){
                var indices=mesh.GetTriangles(j);
                var use=new List<int>();
                for(int k=0;k<indices.Length;k+=3)
                    if(Keep(indices[k])&&Keep(indices[k+1])&&Keep(indices[k+2]))
                        {use.Add(indices[k]);use.Add(indices[k+1]);use.Add(indices[k+2]);}
                copy.SetTriangles(use,j,false);
            }
            var lap=Pivot("Seated body",source.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
            lap.sharedMesh=copy;lap.bones=bones;lap.rootBone=source.rootBone;
            lap.sharedMaterials=source.sharedMaterials;lap.localBounds=source.localBounds;
            lap.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            lap.enabled=false;seatedBody.Add(lap);
        }

        Debug.Log("Driver body renderers "+seatedBody.Count);
    }
    readonly Transform[] eyeModels=new Transform[3],worldModels=new Transform[3];
    bool SupportHand=>game.Armed&&(game.rounds.Reloading||game.weapon!="枪"&&game.rounds.aim>.25f);
    int selected=-1;
    int Index=>game.weapon=="步枪"?1:game.weapon=="霰弹枪"?2:0;
    float Pump=>Mathf.Clamp01(1-Mathf.Abs(Time.time-fired-.37f)/.16f);
    float fired=-10;
    bool eject;
    public float Kick=>Mathf.Clamp01((Time.time-fired)/.033f)*Mathf.Exp(-Mathf.Max(0,Time.time-fired-.036f)*15);
    public void Fire(Vector3 aim)
    {
        fired=Time.time;
        eject=true;
    }
    readonly List<Material> fabrics=new List<Material>();
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly List<CombineInstance> pieces=new List<CombineInstance>();
    Mesh round,bar,disc;
    Mesh Primitive(PrimitiveType shape)
    {
        var obj=GameObject.CreatePrimitive(shape);
        obj.SetActive(false);
        var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
        Destroy(obj);
        return mesh;
    }
    void Part(Mesh source,Vector3 at,Vector3 size,Quaternion rot=default)
    {
        if(rot.w==0 && rot.x==0 && rot.y==0 && rot.z==0) rot=Quaternion.identity;
        pieces.Add(new CombineInstance{mesh=source,transform=Matrix4x4.TRS(at,rot,size)});
    }
    void Seam(Vector3 a,Vector3 b,float r)
    {
        Part(round,(a+b)*.5f,new Vector3(r,r,(a-b).magnitude+r*.83f),Quaternion.LookRotation(b-a));
    }
    void Batch(Transform parent,string name,int color)
    {
        var mesh=new Mesh{name=name};
        mesh.CombineMeshes(pieces.ToArray());
        meshes.Add(mesh);
        pieces.Clear();
        var obj=new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=fabrics[color];
    }
    Transform Pivot(string label,Transform root)
    {
        var t=new GameObject(label).transform;
        t.SetParent(root,false);
        return t;
    }
    void MakeGlove(int i)
    {
        var h=fists[i]=Pivot("Work glove",game.view.transform);
        float s=i*2-1;
        var trigger=index[i]=Pivot("Index",h);
        trigger.localPosition=new Vector3(s*.034f,.041f,.023f);
        Seam(Vector3.zero,new Vector3(-s*.021f,0,.034f),.027f);
        Seam(new Vector3(-s*.022f,0,.034f),new Vector3(-s*.055f,0,.037f),.025f);
        Seam(new Vector3(-s*.055f,0,.037f),new Vector3(-s*.071f,0,.019f),.022f);
        Batch(trigger,"Trigger finger",0);
        Part(round,new Vector3(s*.027f,0,-.017f),new Vector3(.067f,.123f,.143f));
        Part(round,new Vector3(0,0,-.065f),new Vector3(.092f,.105f,.097f));
        for(int j=1;j<4;j++)
        {
            float y=.041f-.027f*j;
            float z=.031f-.004f*j;
            float r=.031f-j*.0016f;
            Seam(new Vector3(s*.036f,y,z),new Vector3(s*.012f,y,z+.036f),r);
            Seam(new Vector3(s*.012f,y,z+.036f),new Vector3(-s*.022f,y,z+.034f),r*.97f);
            Seam(new Vector3(-s*.022f,y,z+.034f),new Vector3(-s*.038f,y,z+.01f),r*.89f);
        }
        Seam(new Vector3(-s*.015f,.021f,-.067f),new Vector3(-s*.052f,.056f,-.016f),.044f);
        Seam(new Vector3(-s*.052f,.056f,-.016f),new Vector3(-s*.064f,.028f,.025f),.032f);
        Batch(h,"Waxed hide",0);
        for(int j=0;j<4;j++)
        {
            float y=.041f-.027f*j;
            Seam(new Vector3(s*.045f,y,-.005f),new Vector3(s*.044f,y,.033f-.004f*j),.023f);
        }
        var cuff=Quaternion.Euler(90,0,0);
        Part(disc,new Vector3(0,0,-.084f),new Vector3(.113f,.019f,.113f),cuff);
        Part(bar,new Vector3(0,.056f,-.084f),new Vector3(.055f,.016f,.029f));
        Batch(h,"Knuckle pads",1);
        for(int j=-4;j<=4;j++) Part(bar,new Vector3(j*.005f,.065f,-.083f),new Vector3(.003f,.002f,.018f));
        Part(disc,new Vector3(0,0,-.106f),new Vector3(.119f,.003f,.119f),cuff);
        Batch(h,"Safety thread",3);
        var sleeve=sleeves[i]=Pivot("Sleeve",h);
        sleeve.localPosition=Vector3.back*.11f;
        Part(disc,new Vector3(0,0,-.18f),new Vector3(.125f,.18f,.125f),cuff);
        for(int j=0;j<6;j++)
        {
            float d=.135f+j*.004f;
            Part(round,new Vector3(0,0,-.027f-j*.049f),new Vector3(d,d,.086f),Quaternion.Euler(7*j%16-8,5*j%16-8,0));
        }
        Batch(sleeve,"Canvas folds",2);
        Part(disc,new Vector3(0,0,-.079f),new Vector3(.146f,.009f,.146f),cuff);
        Batch(sleeve,"Reflective braid",3);
    }

    public void Setup(RoadGame g,DriveSim drive)
    {
        game=g;
        sim=drive;
        round=Primitive(PrimitiveType.Sphere);
        bar=Primitive(PrimitiveType.Cube);
        disc=Primitive(PrimitiveType.Cylinder);
        foreach(var color in new[]{new Color(.26f,.18f,.13f),new Color(.105f,.11f,.109f),new Color(.31f,.214f,.123f),new Color(.54f,.407f,.229f)})
        {
            var fabric=new Material(Resources.Load<Shader>("Workwear")){color=color,mainTexture=Resources.Load<Texture2D>("Mottled")};
            fabric.SetFloat("_Glossiness",.21f);
            fabrics.Add(fabric);
        }
        foreach(var part in g.car.GetComponentsInChildren<Transform>(true))
            if(part.name=="Steering") wheel=part;
        foreach(var part in g.person.GetComponentsInChildren<Renderer>(true))
            part.gameObject.layer=15;
        BuildLap(g.person);
        for(int i=0;i<2;i++) MakeGlove(i);
        foreach(var old in g.gun.GetComponentsInChildren<MeshRenderer>(true))old.enabled=false;
        var model=Instantiate(Resources.Load<GameObject>("Wayfarer"),g.gun,false).transform;
        worldTip=Pivot("Muzzle",g.gun);
        worldTip.localPosition=new Vector3(0,.078f,.176f);
        worldModels[0]=model;
        worldModels[1]=Instantiate(Resources.Load<GameObject>("Ranger"),g.gun,false).transform;
        worldModels[2]=Instantiate(Resources.Load<GameObject>("Scatter"),g.gun,false).transform;
        pistol=Instantiate(g.gun,fists[1],false);
        eyeTip=pistol.Find("Muzzle");
        for(int j=0;j<3;j++)eyeModels[j]=pistol.Find(worldModels[j].name);
        BuildKnife(g.knife);
        blade=Instantiate(g.knife,fists[1],false);
        // Camera-only glove and weapon meshes overlap the lamp at close range.
        // Let the full body cast world shadows, never the first-person duplicates.
        foreach(var fist in fists)
        foreach(var part in fist.GetComponentsInChildren<Renderer>(true))
        {
            part.gameObject.layer=0;
            part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        pistol.localPosition=new Vector3(-.012f,0,.004f);
        pistol.localRotation=Quaternion.identity;
        blade.localPosition=new Vector3(-.012f,.014f,.008f);
        var brass=new Material(Shader.Find("Standard")){color=new Color(.79f,.49f,.19f)};
        brass.SetFloat("_Metallic",.74f);
        brass.SetFloat("_Glossiness",.56f);
        fabrics.Add(brass);
        blade.localRotation=Quaternion.Euler(-64,0,0);
        spare=Pivot("Spare",fists[0]);
        Part(bar,Vector3.zero,new Vector3(.031f,.155f,.058f));
        Part(bar,Vector3.down*.078f,new Vector3(.035f,.009f,.063f));
        for(int k=-1;k<=1;k++)Part(bar,new Vector3(0,0,k*.015f),new Vector3(.035f,.132f,.004f));
        Batch(spare,"Stamped steel",1);
        Part(disc,new Vector3(0,.081f,0),new Vector3(.012f,.022f,.012f),Quaternion.Euler(90,0,0));
        Batch(spare,"Follower",4);
        cartridge=Pivot("Shell",fists[0]);
        Part(disc,Vector3.zero,new Vector3(.024f,.034f,.024f));
        Batch(cartridge,"Hull",2);
        Part(disc,Vector3.down*.03f,new Vector3(.026f,.007f,.026f));
        Batch(cartridge,"Base",4);
        foreach(var obj in new[]{spare,cartridge}){
            obj.gameObject.SetActive(false);
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    void BuildKnife(Transform root)
    {
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
        var verts=new List<Vector3>();
        var faces=new List<int>();
        void Tri(Vector3 a,Vector3 b,Vector3 c)
        {
            int n=verts.Count;
            verts.Add(a);verts.Add(b);verts.Add(c);
            faces.Add(n);faces.Add(n+1);faces.Add(n+2);
        }
        Vector3[] Slice(float z,float spine,float ridge,float edgeY,float w)=>new[]{
            new Vector3(-w,spine,z),new Vector3(w,spine,z),new Vector3(w,ridge,z),
            new Vector3(0,edgeY,z),new Vector3(-w,ridge,z)};
        var rows=new[]{Slice(.061f,.022f,-.003f,-.018f,.004f),Slice(.096f,.022f,-.005f,-.024f,.004f),
            Slice(.209f,.02f,-.005f,-.023f,.0035f),Slice(.248f,.013f,-.001f,-.014f,.0028f),
            Slice(.278f,.012f,.008f,.003f,.0018f)};
        for(int k=0;k<5;k++)
        {
            int j=(k+1)%5;
            for(int i=1;i<rows.Length;i++){
                var a=rows[i-1];var b=rows[i];
                Tri(a[k],b[k],b[j]);Tri(a[k],b[j],a[j]);
            }
            Tri(rows[4][k],new Vector3(0,.014f,.29f),rows[4][j]);
        }
        var edge=new Mesh{name="Field knife"};
        edge.SetVertices(verts);edge.SetTriangles(faces,0);edge.RecalculateNormals();
        meshes.Add(edge);
        var point=Pivot("Drop point",root);
        point.gameObject.AddComponent<MeshFilter>().sharedMesh=edge;
        point.gameObject.AddComponent<MeshRenderer>().sharedMaterial=root.Find("Blade").GetComponent<MeshRenderer>().sharedMaterial;
        var along=Quaternion.Euler(90,0,0);
        Part(disc,new Vector3(0,0,-.006f),new Vector3(.032f,.068f,.041f),along);
        for(int i=0;i<10;i++)Part(disc,new Vector3(0,0,-.061f+.012f*i),new Vector3(.035f,.0047f,.044f),along);
        Batch(root,"Grip wrap",0);
        Part(disc,new Vector3(0,0,.061f),new Vector3(.043f,.006f,.093f),along);
        Part(disc,new Vector3(0,0,-.074f),new Vector3(.039f,.006f,.05f),along);
        Batch(root,"Crossguard",1);
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))r.gameObject.layer=15;
    }
    public static Vector3 Rim(float side,float steering)
    {
        return Quaternion.AngleAxis(Mathf.Clamp(steering*105,-66,66),new Vector3(0,.45f,-.89f))*new Vector3(.19f*side,0,0);
    }
    void LateUpdate()
    {
        if(game && eject && Time.time-fired>=(selected==2?.31f:.018f))
        {
            eject=false;
            var socket=Muzzle;
            var shell=new GameObject("Falling brass");
            shell.transform.SetPositionAndRotation(socket.position-socket.forward*(selected==0?.107f:selected==1?.451f:.589f)+socket.right*.029f,socket.rotation);
            shell.transform.localScale=new Vector3(.012f,.012f,.012f);
            shell.AddComponent<MeshFilter>().sharedMesh=disc;
            shell.AddComponent<MeshRenderer>().sharedMaterial=fabrics[4];
            var rb=shell.AddComponent<Rigidbody>();
            rb.linearVelocity=socket.right*Random.Range(1.2f,1.8f)+socket.up*Random.Range(1.3f,1.7f)-socket.forward*.47f;
            rb.maxAngularVelocity=40;
            rb.angularVelocity=socket.forward*25+socket.right*16;
            Destroy(shell,.89f);
        }
        if(!game || !game.driving || !game.firstPerson) return;
        var frame=game.car.GetComponent<VehicleMotion>().BodyFrame;
        if(!frame)frame=game.car;
        var pivot=wheel?wheel.position:frame.TransformPoint(-.58f,1.941f,2.98f);
        for(int i=0;i<2;i++)
        {
            float side=i*2-1;
            var roll=Quaternion.AngleAxis(Mathf.Clamp(sim.Steering*105,-66,66),new Vector3(0,.45f,-.89f));
            if(game.Armed && (i==1||SupportHand))continue;
            var h=fists[i];
            h.SetPositionAndRotation(pivot+frame.rotation*Rim(side,sim.Steering),frame.rotation*roll*Quaternion.Euler(26,0,0));
            var elbow=frame.TransformPoint(-.58f+side*.296f,1.742f,2.032f);
            var sleeve=sleeves[i];
            sleeve.rotation=Quaternion.LookRotation(sleeve.position-elbow,frame.up);
            sleeve.localScale=new Vector3(1,1,Vector3.Distance(sleeve.position,elbow)/.36f);
        }
    }
    float inspectBegan=-10f, dressingBegan=-10f;
    public void ShowDressing(){dressingBegan=Time.time;}
    public void Show(bool eye)
    {
        game.view.cullingMask=eye ? ~(1<<15) : -1;
        float age=Time.time-sim.LastAttackTime;
        foreach(var r in seatedBody)r.enabled=eye;
        bool shoot=eye && !game.Carrying && !game.HoldingNozzle && game.Armed;
        if(!shoot || game.paused || game.rounds.Reloading || game.rounds.aim>.01f || Input.GetMouseButton(0))inspectBegan=-10f;
        else if(Input.GetKeyDown(KeyCode.I))inspectBegan=Time.time;
        float inspect=Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Clamp01((Time.time-inspectBegan)/1.45f)),2);
        float dressingAge=Time.time-dressingBegan;
        bool binding=eye && !game.driving && !game.Carrying && !game.HoldingNozzle && dressingAge<1.15f;
        if(Input.GetMouseButton(0) || Input.GetMouseButton(1) || game.rounds.Reloading){binding=false;dressingBegan=-10f;}
        if(binding)shoot=false;
        float reach=eye && !game.driving && !game.HoldingNozzle ? stride.ReachWeight : 0f;
        bool plant=eye && sim.Vaulting;
        if(plant || reach>.01f)shoot=false;
        float gait=game.driving||game.inside||sim.Airborne||sim.Vaulting?0:stride.Gait;
        float phase=stride.Stride;
        float bounce=Mathf.Cos(phase*2)*gait;
        int current=Index;
        bool feeding=eye && shoot && game.rounds.Progress>.39f && game.rounds.Progress<.74f;
        spare.gameObject.SetActive(feeding && current!=2);
        cartridge.gameObject.SetActive(feeding && current==2);
        if(selected!=current)
        {
            selected=current;fired=-10;eject=false;
            for(int j=0;j<3;j++){
                worldModels[j].gameObject.SetActive(j==selected);
                eyeModels[j].gameObject.SetActive(j==selected);
            }
            eyeSlide=eyeModels[selected].Find("Slide");worldSlide=worldModels[selected].Find("Slide");
            eyeTip.localPosition=worldTip.localPosition=selected==0?new Vector3(0,.078f,.176f):
                new Vector3(0,.088f,selected==1?.512f:.676f);
        }
        float dt=Time.time-fired;
        float cycle=Mathf.Clamp01(dt/.032f)*Mathf.Clamp01(1-(dt-.032f)/.058f);
        float travel=selected==2?Pump*.087f:cycle*(selected==0?.039f:.022f);
        if(worldSlide)worldSlide.localPosition=Vector3.back*travel;
        if(eyeSlide)eyeSlide.localPosition=Vector3.back*travel;
        var stroke=new BladeStroke(age);
        bool cut=!game.driving && !game.inside && !game.Carrying && !game.HoldingNozzle && game.weapon=="刀";
        bool still=sim.Airborne && !shoot && !cut;
        float swing=Mathf.Sin(Mathf.Clamp01(age/.32f)*Mathf.PI);
        for(int i=0;i<2;i++)
        {
            var hand=fists[i];
            hand.gameObject.SetActive(eye && (!game.inside || shoot) && !game.Carrying);
            float side=i==0?-1:1;
            index[i].localRotation=Quaternion.Euler(0,i==1 && shoot?19-19*swing:0,0);
            if(plant || (i==1 && reach>.01f)){
                hand.gameObject.SetActive(true);
                Vector3 goal=game.view.transform.InverseTransformPoint(stride.ReachPoint);
                Vector3 target=plant?new Vector3(side*.27f,-.28f,.49f):new Vector3(Mathf.Clamp(goal.x,-.08f,.38f),Mathf.Clamp(goal.y,-.36f,.1f),Mathf.Clamp(goal.z,.36f,.64f));
                float k=plant?Mathf.Sin(Mathf.PI*sim.VaultProgress):reach;
                hand.localPosition=Vector3.Lerp(new Vector3(side*.21f,-.18f,.34f),target,k);
                hand.localRotation=Quaternion.Euler(-22f-44f*k,-side*9,side*14*k);
                sleeves[i].localRotation=Quaternion.identity;
                sleeves[i].localScale=Vector3.one;
                continue;
            }
            if(binding){
                hand.gameObject.SetActive(true);
                float wrapWeight=Mathf.SmoothStep(0,1,Mathf.Min(dressingAge*5,(1.15f-dressingAge)*5));
                Vector3 wrist=new Vector3(-.055f,-.17f,.38f);
                float wrap=dressingAge*Mathf.PI*5;
                Vector3 target=i==0?wrist:wrist+new Vector3(.036f*Mathf.Cos(wrap),.042f*Mathf.Sin(wrap),-.056f);
                hand.localPosition=Vector3.Lerp(new Vector3(side*.21f,-.20f,.34f),target,wrapWeight);
                hand.localRotation=Quaternion.Euler(-18,side*-36*wrapWeight,(i==0?56:-25)*wrapWeight);
                sleeves[i].localScale=Vector3.one;
                sleeves[i].localRotation=Quaternion.Euler(-23,side*12,0);
                continue;
            }
            if(game.driving && (!shoot || i==0&&!SupportHand))continue;
            sleeves[i].localRotation=Quaternion.identity;
            sleeves[i].localScale=Vector3.one;
            if(shoot)
            {
                float impulse=Kick*(selected==1?.41f:selected==2?1.37f:1);
                float reload=Mathf.Sin(game.rounds.Progress*Mathf.PI);
                float zoom=game.rounds.aim;
                float settle=dt<.32f?Mathf.Sin((dt-.12f)*24)*Mathf.Exp(-dt*9):0;
                var pose=Quaternion.Euler(-2*(1-zoom)-impulse*11+settle*2+reload*19,-6*(1-zoom)+reload*24,-4*(1-zoom)-impulse*3-reload*42);
                pose*=Quaternion.Euler(-12*inspect,-39*inspect,-31*inspect);
                float aimY=selected==0?-.105f:selected==1?-.153f:-.129f;
                var anchor=Vector3.Lerp(new Vector3(.141f,selected==0?-.166f:-.195f,.413f),new Vector3(.012f,aimY,.383f),zoom);
                anchor+=new Vector3(.042f*reload,.0015f*Mathf.Sin(Time.time*2.7f)+impulse*.027f-.078f*reload,-impulse*.04f);
                anchor+=new Vector3(.025f*Mathf.Sin(phase)*gait,.021f*bounce,-.035f*gait)*(1-zoom)*(1-reload);
                anchor+=new Vector3(-.055f,.075f,-.03f)*inspect;
                if(game.driving)anchor+=new Vector3(.068f,-.011f,-.097f)*(1-zoom);
                var grip=selected==0?new Vector3(-.086f,-.018f,.023f):new Vector3(-.05f,-.014f,selected==1?.291f:.336f-Pump*.087f);
                if(i==0){
                    var well=new Vector3(-.062f,selected==0?-.09f:-.061f,selected==0?.01f:selected==1?.14f:.19f);
                    var drop=Mathf.SmoothStep(0,1,Mathf.Clamp01(1-Mathf.Abs(game.rounds.Progress-.41f)*4.9f));
                    grip=Vector3.Lerp(grip,well+new Vector3(-.13f,-.17f,-.04f)*drop,Mathf.Clamp01(reload*1.55f));
                }
                hand.localPosition=anchor+(i==0?pose*grip:Vector3.zero);
                hand.localRotation=i==0?pose*Quaternion.Euler(14,selected==0?41:67,selected==0?12:69):pose;
                if(i==0 && feeding){
                    var item=selected==2?cartridge:spare;
                    item.localScale=Vector3.one*(selected==0?.76f:1);
                    item.localRotation=Quaternion.Inverse(hand.localRotation)*pose*Quaternion.Euler(selected==2?67:-6,0,0);
                    item.localPosition=new Vector3(.022f,.014f,.032f);
                }
                index[i].localRotation=Quaternion.Euler(0,i==1?15-15*impulse:0,0);
                if(i==0 && selected>0){
                    var sleeve=sleeves[i];
                    sleeve.rotation=Quaternion.LookRotation(sleeve.position-game.view.transform.TransformPoint(-.235f,-.31f,.09f),game.view.transform.up);
                    sleeve.localScale=new Vector3(.89f,.89f,1.95f);
                }
                else sleeves[i].localRotation=Quaternion.Euler(-28,i==0?-12:-13,0);
                continue;
            }
            if(cut)
            {
                float wind=stroke.wind,hit=stroke.hit,follow=stroke.follow;
                if(i==1)
                {
                    hand.localPosition=new Vector3(.215f+.107f*wind-.447f*follow,
                        -.192f+.206f*wind-.012f*follow,.364f-.053f*wind+.236f*hit+.052f*follow);
                    hand.localRotation=Quaternion.Euler(10-26*wind+43*follow+13*hit,-18+56*wind-32*follow,
                        14-38*wind+52*follow+24*hit);
                }
                else
                {
                    hand.localPosition=new Vector3(-.197f-.093f*follow,-.193f+.04f*wind-.105f*follow,.351f-.074f*stroke.Weight);
                    hand.localRotation=Quaternion.Euler(-17,21,28*stroke.Weight);
                }
                var sleeve=sleeves[i];
                hand.localPosition+=new Vector3(.018f*Mathf.Sin(phase)*gait,.022f*bounce,.046f*side*Mathf.Sin(phase)*gait)*(1-stroke.Weight);
                var elbow=game.view.transform.TransformPoint(side*.235f,-.32f,.063f);
                sleeve.rotation=Quaternion.LookRotation(sleeve.position-elbow,game.view.transform.up);
                sleeve.localScale=new Vector3(1,1,Mathf.Max(.85f,Vector3.Distance(sleeve.position,elbow)/.29f));
                continue;
            }
            float thrust=i==1 ? swing : 0;
            float pace=side*Mathf.Sin(phase)*gait*(1-thrust);
            hand.localPosition=new Vector3(side*.21f-thrust*.12f,
                -.196f+thrust*.105f+(still?0:.005f*Mathf.Sin(Time.time*3)),.345f+thrust*.24f);
            hand.localPosition+=new Vector3(-side*.032f*gait,.042f*pace+.018f*bounce,.094f*pace);
            hand.localRotation=Quaternion.Euler(-19-17*pace,-side*11-thrust*16,side*8*gait);
        }
        pistol.gameObject.SetActive(shoot);
        blade.gameObject.SetActive(cut && !binding && !plant && reach<=.01f);
    }
    void OnDestroy()
    {
        foreach(var m in meshes) Destroy(m);
        foreach(var f in fabrics) Destroy(f);
    }
}

