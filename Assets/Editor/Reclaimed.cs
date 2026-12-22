using UnityEngine;

public static partial class RoadScene
{
    const string Plaster = "aba492";
    const string BrokenConcrete = "756e60";
    const string Soot = "30383a";
    const string Rebar = "6e4731";

    static void Reclaimed()
    {
        // Clear only the old random verge dressing from the new footprints.
        for (int i = scenery.childCount - 1; i >= 0; i--)
        {
            var prop = scenery.GetChild(i);
            if (prop.name != "Snag" && prop.name != "Shale" && prop.name != "Tree") continue;
            var p = prop.position;
            bool blocks = (p.x > 51 && p.x < 82 && p.z > 12 && p.z < 31)
                || (p.x > 93 && p.x < 122 && p.z < -11 && p.z > -27);
            bool transit = (p.x > 88 && p.x < 111 && p.z > 8 && p.z < 49)
                || (p.x > 57 && p.x < 73 && p.z < -9 && p.z > -16);
            if (blocks || transit) Object.DestroyImmediate(prop.gameObject);
        }
        var oldState = Random.state;
        Random.InitState(1934);
        Tenement(67,22,7);
        Tenement(108,-19,5);
        Flyover();
        StrandedCoach(65,-13,1);
        StrandedCoach(126,-10,-1);
        foreach (var x in new[]{ -68f,-60f,-51f,31f })
        {
            float roof = x==31 ? 4.2f : x==-51 ? 3.48f : 3.05f;
            float front = x==31 ? 7.1f : x==-51 ? 6.73f : 7.16f;
            Ivy(new Vector3(x-3.03f,roof,front),1.58f,1.04f);
            Ivy(new Vector3(x+2.81f,roof,front),1.16f,1.3f);
        }
        for(int i=0;i<112;i++)
        {
            float x=Random.Range(-74f,200f);
            float z=(i%2==0 ? 1 : -1)*Random.Range(7.05f,11.8f);
            if(WorldPlan.Distance(new Vector2(x,z)) < 7 || (z>0 && x< -42)) continue;
            var shrub=Place("Tuft",x,z);
            shrub.localScale=Vector3.one*Random.Range(.73f,2.12f);
            shrub.Rotate(0,Random.Range(0,360),0);
            var renderer=shrub.GetComponentInChildren<MeshRenderer>();
            var mats=renderer.sharedMaterials;
            for(int j=0;j<mats.Length;j++) mats[j]=Paint(j%2==0?"475938":"758045");
            renderer.sharedMaterials=mats;
        }
        Random.state=oldState;
    }

    static void Ivy(Vector3 start,float length,float width)
    {
        for(int i=0;i<3;i++)
        {
            var tip=start+Vector3.right*(i-1)*width*.28f;
            float size=length*Random.Range(.4f,1f);
            Rod(tip,tip+Vector3.down*size,.048f,"464c2d");
            for(int j=0;j<4;j++)
            {
                float t=j*.26f;
                Vector3 leaf=tip+new Vector3(Random.Range(-.11f,.11f),-size*t,Random.Range(-.075f,.075f));
                var span=new Vector3(width*(.65f-.51f*t),size*.31f,.35f);
                Box("Creeper",leaf,span,j%2==0?"3d552f":"6e793e").rotation=
                    Quaternion.Euler(Random.Range(-18,19),Random.Range(-25,26),Random.Range(-25,26));
            }
        }
    }

    static void Tenement(float x,float z,int floors)
    {
        int side=z>0 ? -1 : 1;
        Vector3 At(float u,float y,float d)=>new Vector3(x+u,y,z+side*d);
        string facade=side<0 ? "956347" : "988c6e";
        for(int column=0;column<6;column++)
        {
            float u=column*4-10;
            int height=floors-(column>=4 ? column-2 : 0);
            Barrier("Shell",At(u,height*1.65f,-1),new Vector3(3.98f,height*3.3f,8),facade);
            for(int level=0;level<height;level++)
            {
                float y=level*3.3f;
                bool open=(column>=4 && level>height-3) || (column==3 && level==height-1);
                Box("Slab",At(u,y+3.2f,0),new Vector3(4,.23f,11),BrokenConcrete);
                Box("Lintel",At(u,y+2.89f,5.07f),new Vector3(4,.46f,.32f),Plaster);
                Box("Column",At(u-1.85f,y+1.5f,5),new Vector3(.32f,3,.35f),Plaster);
                Box("Interior",At(u,y+1.35f,3.04f),new Vector3(3.52f,2.68f,.1f),Soot);
                if(open)
                {
                    Rod(At(u+1.6f,y,5),At(u-1.12f,y+1.49f,5.14f),.18f,Rebar);
                    Box("Broken panel",At(u,y+.45f,4.11f),new Vector3(2.6f,.25f,2.25f),facade).rotation=Quaternion.Euler(12,7,-18);
                    continue;
                }
                Box("Spandrel",At(u,y+.43f,5),new Vector3(4,.84f,.48f),facade);
                Box("Sill",At(u,y+.87f,5.15f),new Vector3(4,.12f,.62f),Plaster);
                Box("Mullion",At(u+.1f,y+1.73f,5),new Vector3(.11f,1.77f,.17f),Soot);
                if(Random.value>.25f)
                    Box("Window",At(u-.86f,y+1.73f,4.97f),new Vector3(1.75f,1.76f,.075f),Random.value>.5f?"4b6061":"263033");
                if((column+level)%4==0)
                {
                    Box("Balcony",At(u,y+.16f,5.62f),new Vector3(3.7f,.18f,1.38f),BrokenConcrete);
                    Box("Iron rail",At(u,y+1.12f,6.3f),new Vector3(3.7f,.08f,.08f),Rebar);
                    for(int k=-1;k<=1;k++) Rod(At(u+1.76f*k,y+.14f,6.3f),At(u+1.76f*k,y+1.13f,6.3f),.062f,Rebar);
                    Ivy(At(u-.71f,y+.31f,6.35f),2.6f,1.45f);
                }
            }
            if(column%2==0) Ivy(At(u-1,height*3.3f,5.55f),6.25f,2.95f);
            if(column>=4)
            {
                for(int k=0;k<4;k++)
                    Rod(At(u+k*.29f,height*3.3f,5),At(u+k*.29f+.32f,height*3.3f+Random.Range(.6f,1.9f),5.15f),.048f,Rebar);
            }
            if(column%2==1)
            {
                var pine=Place("Tree",x+u,z);
                pine.position+=Vector3.up*(height*3.3f-.26f);
                pine.localScale=Vector3.one*.76f;
            }
        }
        // Street-facing gable visible before the driver reaches the block.
        for(int i=0;i<floors;i++)
        {
            Box("Stairwell",At(-12.04f,i*3.3f+1.64f,.5f),new Vector3(.18f,2.1f,2.3f),Soot);
            Box("Landing",At(-12.16f,i*3.3f+.64f,.5f),new Vector3(.63f,.2f,3.05f),BrokenConcrete);
        }
        Box("Faded neon",At(-12.24f,floors*1.57f,3.45f),new Vector3(.75f,11,2.1f),"793928");
        string sign=side<0 ? "HOTEL":"PLAZA";
        for(int i=0;i<sign.Length;i++)
            Billboard(sign[i].ToString(),At(-12.64f,floors*1.57f+3.8f-i*1.9f,3.45f),90,.205f,"d8b782");
        for(int i=0;i<18;i++)
        {
            var pos=At(Random.Range(4,13),.13f,Random.Range(5.6f,9.3f));
            Barrier("Rubble",pos,new Vector3(Random.Range(.53f,2.33f),.51f,1.08f),i%2==0?BrokenConcrete:Plaster).rotation=Random.rotation;
        }
    }

    static void Flyover()
    {
        for(int i=0;i<3;i++)
        {
            float y=9+i*1.13f;
            float z=15+i*12;
            Barrier("Pylon",new Vector3(101,y*.46f,z),new Vector3(2,y*.92f,2.55f),BrokenConcrete);
            Box("Cap beam",new Vector3(101,y-.86f,z),new Vector3(10,1.21f,2.98f),Plaster);
            Box("Concrete span",new Vector3(101,y,z),new Vector3(11.24f,.94f,12.11f),BrokenConcrete).rotation=Quaternion.Euler(-5.4f,0,0);
            foreach(int s in new[]{-1,1})
            {
                Box("Barrier",new Vector3(101+s*5.43f,y+.66f,z),new Vector3(.43f,1.1f,12.11f),Plaster).rotation=Quaternion.Euler(-5.4f,0,0);
                Ivy(new Vector3(101+s*5.67f,y+1,z),5,2);
            }
        }
        for(int i=-5;i<=5;i++)
            Rod(new Vector3(101+i,8.5f,9.18f),new Vector3(101+i,Random.Range(6.2f,8.3f),7.09f),.096f,Rebar);
        var car=Place("Wreck",100,11.37f);
        car.position+=Vector3.up*9.19f;
        car.rotation=Quaternion.Euler(5,198,5);
    }

    static void StrandedCoach(float x,float z,int side)
    {
        var root=new GameObject("Stranded shuttle").transform;
        root.SetParent(scenery,false);
        root.position=new Vector3(x,.06f,z);
        root.rotation=Quaternion.Euler(3,side*5,-2);
        Block(root,new Vector3(10.28f,3,2.55f));
        void Panel(string name,float y,Vector3 size,string color)
        {
            Box(name,new Vector3(0,y,0),size,color,root);
        }
        Panel("Body",1.05f,new Vector3(10.41f,1.45f,2.6f),"936236");
        Panel("Stripe",1.49f,new Vector3(10.43f,.22f,2.63f),"bdad89");
        Panel("Interior",2.25f,new Vector3(10.24f,1.1f,2.42f),"283133");
        Panel("Roof",2.96f,new Vector3(10.52f,.32f,2.72f),Plaster);
        for(int i=-5;i<=5;i++)
            Box("Pillar",new Vector3(i,2.28f,0),new Vector3(.105f,1.16f,2.57f),BrokenConcrete,root);
        for(int k=-1;k<=1;k+=2)
        {
            Box("Bumper",new Vector3(k*5.24f,.63f,0),new Vector3(.22f,.24f,2.68f),Rebar,root);
            for(int j=-1;j<=1;j+=2)
            {
                var wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(wheel.GetComponent<Collider>());
                wheel.transform.SetParent(root,false);
                wheel.transform.localPosition=new Vector3(3.26f*j,.49f,k*1.3f);
                wheel.transform.localScale=new Vector3(1.16f,.18f,1.16f);
                wheel.transform.localRotation=Quaternion.Euler(90,0,0);
                wheel.GetComponent<MeshRenderer>().sharedMaterial=Paint("252426");
            }
        }
        Ivy(new Vector3(x+2,3.16f,z+1.36f),2.37f,2.24f);
    }
}

