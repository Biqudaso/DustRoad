using UnityEngine;
using Random = UnityEngine.Random;

public static partial class RoadScene
{
    static void Rod(Vector3 a, Vector3 b, float width, string color)
    {
        var rod=Box("Beam",(a+b)*.5f,new Vector3(width,width,(b-a).magnitude),color);
        rod.rotation=Quaternion.LookRotation(b-a);
    }

    static void Billboard(string text,Vector3 p,float angle,float scale,string tint)
    {
        var face=new GameObject(text).AddComponent<TextMesh>();
        face.transform.SetParent(scenery,false);
        face.transform.SetPositionAndRotation(p,Quaternion.Euler(0,angle,0));
        face.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        face.GetComponent<MeshRenderer>().sharedMaterial=Surface("Sign","Road/ShopSign");
        face.anchor=TextAnchor.MiddleCenter;
        face.fontStyle=FontStyle.Bold;
        face.fontSize=80;
        face.characterSize=scale;
        face.color=ColorOf(tint);
        face.text=text;
    }

    static void Fuel(int x)
    {
        var steel="394747";
        var red="ae4533";
        Box("Canopy",new Vector3(x,5.5f,-11),new Vector3(15,.6f,10),red);
        Box("Canopy trim",new Vector3(x,5.8f,-11),new Vector3(15.1f,.12f,10.2f),"fbad44");
        Billboard("F U E L",new Vector3(x,5.49f,-5.97f),180,.062f,"ceeeed");
        for(int i=-1;i<=1;i++)
        {
            float px=x+4.5f*i;
            Barrier("Pump",new Vector3(px,.94f,-10),new Vector3(1.2f,1.88f,.82f),red);
            Box("Meter",new Vector3(px,1.47f,-9.58f),new Vector3(.92f,.56f,.095f),steel);
            Box("Digits",new Vector3(px,1.55f,-9.51f),new Vector3(.61f,.2f,.08f),"ceeeed");
            Barrier("Canopy support",new Vector3(px,2.65f,-12),new Vector3(.41f,5.3f,.41f),steel);
        }
        LightAt("Pump lights",scenery,new Vector3(x,4.67f,-9),ColorOf("ffbe73"),10,2);
        Barrier("Price pole",new Vector3(x-8,3,-7),new Vector3(.25f,6,.25f),steel);
        Box("Fuel pylon",new Vector3(x-8,5.5f,-7),new Vector3(.38f,1.52f,4),red);
        foreach(int side in new[]{-1,1})
            Billboard("FUEL",new Vector3(x-8+.2f*side,5.54f,-7),-side*90,.137f,"ceeeed");
    }

    static void Hamlet(float x,float z,string paint)
    {
        int side=z>0?1:-1;
        Barrier("Abandoned house",new Vector3(x,1.84f,z),new Vector3(8,3.68f,7),paint);
        for(int i=-1;i<=1;i+=2)
        {
            Box("Pitched roof",new Vector3(x+2*i,4.21f,z),new Vector3(4.81f,.3f,7.9f),"433c39").rotation=Quaternion.Euler(0,0,-i*19);
            float wx=x+i*2.5f;
            Box("Window frame",new Vector3(wx,2,z-side*3.53f),new Vector3(1.9f,1.55f,.13f),"a59b79");
            Box("Shattered pane",new Vector3(wx,2,z-side*3.63f),new Vector3(1.72f,1.38f,.12f),"242b2e");
            Box("Planks",new Vector3(wx,2,z-side*3.73f),new Vector3(2.18f,.25f,.12f),"684b32").rotation=Quaternion.Euler(0,0,i*21);
        }
        Box("Gable",new Vector3(x,3.96f,z),new Vector3(4.48f,.86f,7),paint);
        Box("Ridge",new Vector3(x,4.52f,z),new Vector3(2.2f,.42f,7),paint);
        Box("Door",new Vector3(x,1.14f,z-side*3.53f),new Vector3(1.28f,2.28f,.21f),"443226");
        Box("Chimney",new Vector3(x+2,4.64f,z+2),new Vector3(1,2.8f,.9f),"70473b");
    }

    static void Citadel()
    {
        foreach(int side in new[]{-1,1})
        {
            Barrier("Palisade",new Vector3(-96,2.55f,side*45),new Vector3(116,5.1f,1.6f),"56584e");
            for(int x=-154;x<=-38;x+=4)
                Box("Parapet",new Vector3(x,5.68f,side*45),new Vector3(2,1.2f,1.65f),"484b44");
            for(int x=-154;x<=-38;x+=116)
            {
                Barrier("Blast wall",new Vector3(x,2.54f,side*25),new Vector3(1.8f,5.08f,40),"585c53");
                for(int k=6;k<45;k+=4)
                    Box("Reinforcement",new Vector3(x,2.85f,k*side),new Vector3(2.36f,5.7f,.64f),"373f41");
                Barrier("Watchtower",new Vector3(x,4,side*8),new Vector3(5,8,5),"454e4a");
                Box("Observation slit",new Vector3(x,7.67f,side*8),new Vector3(5.2f,1,5.2f),"212a30");
                Box("Watchtower roof",new Vector3(x,8.52f,side*8),new Vector3(5.7f,.68f,5.7f),"6c6054");
                Box("Locator",new Vector3(x,9,side*8),new Vector3(.65f,.3f,.65f),"fa4436");
                LightAt("Lookout",scenery,new Vector3(x,5,side*4),ColorOf("ffcf86"),11,2.1f);
            }
            for(int i=0;i<6;i++) Hamlet(-138+16*i,side*32,i%2==0?"756952":"565c58");
        }
        Box("Gate",new Vector3(-38,6.41f,0),new Vector3(2,1.6f,13),"283638");
        Billboard("WEST HOLD",new Vector3(-36.95f,6.45f,0),-90,.158f,"fbad44");
        Billboard("WILDERNESS",new Vector3(-39.05f,6.45f,0),90,.14f,"fbad44");
        Station("CLINIC",-112,14,.94f,"ceeeed");
        Station("RADIO",-130,14,.93f,"fbad44");
        Station("DEPOT",-94,14,.95f,"fbad44");
    }

    static void Crossing()
    {
        Box("River",new Vector3(465,-4.2f,0),new Vector3(75,.4f,310),"355460");
        for(int side=-1;side<=1;side+=2)
        {
            Rail(465,side*4.85f,72);
            Barrier("Bank",new Vector3(465,.75f,side*152),new Vector3(71,1.5f,1),"595f59");
            Barrier("Headwall",new Vector3(430,1,side*78),new Vector3(1,2,147),"595f59");
            Barrier("Headwall",new Vector3(500,1,side*78),new Vector3(1,2,147),"595f59");
            for(int i=0;i<=10;i++)
            {
                var a=new Vector3(430+i*7,0,side*4.98f);
                var b=a+Vector3.up*8;
                Box("Girder",a+Vector3.up*2,new Vector3(.56f,12,.52f),"8e4632");
                if(i==10) continue;
                Rod(b,b+Vector3.right*7,.44f,"8e4632");
                Rod(i%2==0?a:b,(i%2==0?b:a)+Vector3.right*7,.32f,"6a483f");
                if(side>0)
                {
                    Rod(b,b-Vector3.forward*10,.42f,"8e4632");
                    Rod(b,b-Vector3.forward*10+Vector3.right*7,.19f,"6a483f");
                }
                Box("Reflector",a+Vector3.up*1.15f,new Vector3(.65f,.21f,.64f),"fbad44");
            }
        }
    }

    static void Carnival()
    {
        var hub=new Vector3(989,17,27);
        Barrier("Wheel foundation",new Vector3(989,.81f,27),new Vector3(18,1.62f,9),"49424b");
        foreach(int sign in new[]{-1,1})
        {
            var p=hub+Vector3.forward*sign*2;
            Rod(p,new Vector3(982,0,27+sign*4),.58f,"9e382d");
            Rod(p,new Vector3(996,0,27+sign*4),.58f,"9e382d");
            for(int i=0;i<20;i++)
            {
                float t=i*Mathf.PI/10;
                var rim=p+new Vector3(Mathf.Cos(t),Mathf.Sin(t),0)*14;
                Rod(rim,p+new Vector3(Mathf.Cos(t+.314159f),Mathf.Sin(t+.314159f),0)*14,.25f,"a54335");
                Rod(p,rim,.13f,"aca58a");
                Rod(rim,rim-Vector3.forward*sign*2,.13f,"afa897");
                Box("Bulb",rim,Vector3.one*.44f,i%2==0?"fbad44":"ceeeed");
                if(sign<0) continue;
                var seat=rim-Vector3.forward*2-Vector3.up*1.3f;
                Box("Gondola",seat,new Vector3(2.7f,1.31f,2.1f),i%2==0?"9d3937":"317b79");
                Box("Glass",seat+Vector3.up,new Vector3(2.48f,.88f,2),"252630");
                Box("Hood",seat+Vector3.up*1.57f,new Vector3(2.84f,.26f,2.22f),"dfc185");
            }
        }
        for(int i=-1;i<=1;i+=2)
        {
            Barrier("Gate",new Vector3(947,3,6*i),new Vector3(1.5f,6,1.5f),"ae3b33");
            for(int j=0;j<6;j++)
                Box("Stripes",new Vector3(947,.3f+j,6*i),new Vector3(1.53f,.44f,1.53f),"e1bb80");
        }
        Box("Entrance",new Vector3(947,6.7f,0),new Vector3(1.6f,2,14),"753835");
        Billboard("LAST LAUGH",new Vector3(946.17f,6.7f,0),90,.189f,"fbad44");
        for(int i=0;i<6;i++)
        {
            float x=955+i*11;
            Barrier("Booth",new Vector3(x,1.23f,-12),new Vector3(6.4f,2.46f,4.3f),"375d5c");
            Box("Counter",new Vector3(x,1.63f,-9.8f),new Vector3(5.4f,1.36f,.14f),"26212b");
            for(int j=0;j<8;j++)
                Box("Awning",new Vector3(x-3.5f+j,2.73f,-11),new Vector3(1,.31f,6.7f),j%2==0?"ab4033":"ddc492").rotation=Quaternion.Euler(7,0,0);
            LightAt("Fair lights",scenery,new Vector3(x,2,-9),ColorOf(i%2==0?"ff7745":"59b9bd"),7,2.1f);
        }
    }

    static void Outlands()
    {
        Citadel();
        Crossing();
        Carnival();
        foreach(int x in new[]{-90,360,830,1240}) Fuel(x);
        foreach(int x in new[]{170,1200})
        {
            for(int i=-2;i<=2;i++)
            {
                // The three central houses of the north row are replaced by enterable buildings.
                if(Mathf.Abs(i)==2) Hamlet(x+i*13,17,"80725f");
                if(i!=0) Hamlet(x+i*13,-20,"746151");
                Hamlet(x+i*13,38,"59584b");
            }
            EnterableRow(x);
            Wreck(x+7,-9,46);
            Station("SALVAGE",x-35,14,.95f,"fbad44");
        }
        foreach(int side in new[]{1,-1})
        {
            for(int x=115;x<1360;x+=3)
            {
                if(x>=423 && x<=507) continue;
                int z=side*Random.Range(29,61);
                if(x>680 && x<900)
                {
                    var mesa=Box("Sandstone",new Vector3(x,1,side*Random.Range(57,83)),new Vector3(24,Random.Range(9,32),23),"aa6d44");
                    mesa.rotation=Quaternion.Euler(10,x,9);
                    if(x%2==0)
                    {
                        float cactusZ=side*Random.Range(14,44);
                        Barrier("Saguaro",new Vector3(x,1.66f,cactusZ),new Vector3(.45f,3.32f,.41f),"43583b");
                        Rod(new Vector3(x,1,cactusZ),new Vector3(x+.72f,1.3f,cactusZ),.31f,"43583b");
                        Rod(new Vector3(x+.72f,1.3f,cactusZ),new Vector3(x+.72f,2.45f,cactusZ),.31f,"43583b");
                    }
                    continue;
                }
                bool marsh=x>506 && x<680;
                if(marsh && x%4==0)
                    Box("Shallows",new Vector3(x,-.071f,side*Random.Range(16,38)),new Vector3(13,.111f,20),"3f5650");
                if(x>215 && x<420)
                {
                    for(int j=0;j<3;j++)
                    {
                        if(side<0 && Mathf.Abs(x-360)<10) continue;
                        var pine=Place("Tree",x+Random.Range(-1f,1f),side*Random.Range(11f,38f));
                        pine.localScale=Vector3.one*Random.Range(1.32f,3f);
                        Block(pine,new Vector3(.38f,4,.38f));
                    }
                }
                else if(marsh) z=side*Random.Range(12,47);
                else z=side*Random.Range(44,61);
                var tree=Place(marsh?"Snag":"Tree",x,z);
                tree.localScale=Vector3.one*Random.Range(1.25f,2.9f);
                tree.Rotate(0,x*37,0);
                if(Mathf.Abs(z)<51) Block(tree,new Vector3(.41f,4,.41f));
                if(x%2==1)
                {
                    var tuft=Place("Tuft",x,side*Random.Range(5.6f,13f));
                    tuft.localScale=Vector3.one*Random.Range(1f,2f);
                }
            }
            for(int x=115;x<1340;x+=18)
            {
                if(x>420 && x<509) continue;
                var bump=Box("Ruts",new Vector3(x,-.061f,side*Random.Range(6f,9f)),new Vector3(1.65f,.24f,2.66f),x>680&&x<900?"bf8948":"645b50");
                bump.gameObject.layer=14;
                bump.gameObject.AddComponent<BoxCollider>();
            }
        }

        Place("Foundry",1340,72);
        Place("Foundry",1310,-74);
    }
}




