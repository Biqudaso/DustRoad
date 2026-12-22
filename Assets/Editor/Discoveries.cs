using UnityEngine;

public static partial class RoadScene
{
    const string MillSteel = "35464a";
    const string MillRust = "a55030";
    const string MillWhite = "b4b9ad";
    const string MillGold = "d69b39";

    static void Discoveries()
    {
        WindPark(Site(-325,390,"NORTHWIND"));
        TimberCamp(Site(260,595,"TIMBER CO."));
        RedRock(Site(945,535,"RED ROCK"));
        DryDock(Site(1520,190,"EAST PORT"));
        SalvageYard(Site(1210,-490,"SALVAGE"));
        Waterworks(Site(550,-610,"WATER WORKS"));
        ListeningStation(Site(-225,-445,"RELAY 07"));
    }

    // Each spur ends in an open loading apron with room for the truck to turn.
    static Vector3 Site(int x,int z,string title)
    {
        var origin = new Vector3(x,0,z);
        foreach(int side in new[]{-1,1})
        {
            Barrier("Entrance column",origin+new Vector3(side*7,3,-13),
                new Vector3(.52f,6,.52f),MillSteel);
            Box("Amber marker",origin+new Vector3(side*7,2,-13),
                new Vector3(.55f,.52f,.55f),"fbad44");
            Box("Landing stripe",origin+new Vector3(side*6,.008f,-7),
                new Vector3(.12f,.01f,10),"bbac86");
        }
        Box("Header",origin+new Vector3(0,5.42f,-13),new Vector3(14.6f,1.47f,.53f),MillSteel);
        Billboard(title,origin+new Vector3(0,5.42f,-13.29f),0,.143f,"fbad44");
        LightAt("Yard flood",scenery,origin+new Vector3(0,4.55f,-12.6f),
            ColorOf("ffd089"),15,2.25f);
        return origin;
    }

    static Transform Drum(Vector3 center,float radius,float length,string color,bool solid=false)
    {
        var drum=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        drum.name="Drum";
        drum.transform.SetParent(scenery,false);
        drum.transform.position=center;
        drum.transform.localScale=new Vector3(2*radius,length*.5f,2*radius);
        drum.GetComponent<Renderer>().sharedMaterial=Paint(color);
        Object.DestroyImmediate(drum.GetComponent<Collider>());
        if(solid)
        {
            // The stock capsule on a cylinder extends past the ends on short tanks.
            drum.layer=8;
            drum.AddComponent<BoxCollider>();
        }
        return drum.transform;
    }

    static void WindPark(Vector3 p)
    {
        Station("GRID",p.x-20,p.z+7,1,"ceeeed");
        for(int i=-1;i<=1;i++)
        {
            var basePos=p+new Vector3(31*i,0,i==0?42:21);
            var hub=basePos+new Vector3(0,29,-2.2f);
            Drum(basePos+Vector3.up*14.5f,.92f,29,MillWhite,true);
            Drum(basePos+Vector3.up*1.1f,1.38f,2.2f,MillGold,true);
            Box("Generator",hub+Vector3.forward*2,new Vector3(2.2f,2.3f,4.65f),MillWhite);
            Box("Aircraft light",hub+new Vector3(0,1.32f,2),Vector3.one*.35f,"fa4436");
            Drum(hub,1.4f,1.86f,MillRust).rotation=Quaternion.Euler(90,0,0);
            for(int j=0;j<3;j++)
            {
                var rot=Quaternion.Euler(0,0,120*j+20*i+8);
                var ray=rot*Vector3.up;
                Box("Blade spar",hub+ray*6.3f,new Vector3(1.44f,12.6f,.48f),MillWhite).rotation=rot;
                Box("Blade end",hub+ray*14.5f,new Vector3(.97f,3.8f,.34f),MillWhite).rotation=rot;
                Box("Painted tip",hub+ray*17,new Vector3(.95f,1.2f,.32f),MillRust).rotation=rot;
            }
        }
        var tower=Place("Pylon",p.x+23,p.z-6);
        Block(tower,new Vector3(5,10,5));
    }

    static void TimberCamp(Vector3 p)
    {
        Hamlet(p.x-22,p.z+3,"795540");
        Hamlet(p.x-35,p.z+10,"73553b");
        Station("MILL",p.x+8,p.z+30,1.6f,"fbad44");
        for(int i=0;i<3;i++)
        {
            Vector3 pile=p+new Vector3(i==0?-18:19,0,i==0?22:15*i-17);
            Barrier("Timber cradle",pile+Vector3.up*.42f,new Vector3(9.4f,.84f,4.2f),MillSteel);
            for(int layer=0;layer<3;layer++)
            for(int k=0;k<4-layer;k++)
            {
                var center=pile+new Vector3(.19f*(k%2),1.31f+.88f*layer,k-1.5f+layer*.5f);
                Drum(center,.49f,9.5f,"614234").rotation=Quaternion.Euler(0,0,90);
                Drum(center+Vector3.left*(i==0?-4.78f:4.78f),.424f,.08f,"c99b64").rotation=Quaternion.Euler(0,0,90);
            }
        }
        for(int i=-3;i<=3;i++)
        {
            var tree=Place("Tree",p.x+i*9,p.z+44+4*(i%2));
            tree.localScale=Vector3.one*(2.1f+.16f*i);
            Block(tree,new Vector3(.42f,4,.42f));
        }
    }

    static void RedRock(Vector3 p)
    {
        var shaft=p+Vector3.forward*27;
        foreach(int side in new[]{-1,1})
        {
            var foot=shaft+Vector3.right*side*5;
            Barrier("Headframe",foot+Vector3.up*10,new Vector3(1.12f,20,1.12f),MillRust);
            Barrier("Guy anchor",foot+new Vector3(0,1,10),new Vector3(2,2,2),MillSteel);
            Rod(foot+Vector3.forward*10,foot+Vector3.up*19,.83f,MillRust);
            Barrier("Shaft fence",shaft+new Vector3(5.5f*side,1,0),new Vector3(.34f,2,9),MillGold);
            Barrier("Shaft fence",shaft+new Vector3(0,1,4.5f*side),new Vector3(11,2,.34f),MillGold);
            Drum(shaft+new Vector3(2*side,22,0),2.66f,1.18f,MillSteel).rotation=Quaternion.Euler(90,0,0);
        }
        Box("Service deck",shaft+Vector3.up*19.55f,new Vector3(13,1.4f,4.6f),MillGold);
        Box("Lift pit",shaft+Vector3.up*.01f,new Vector3(10,.01f,8),"171a19");
        for(int j=0;j<7;j++)
        {
            float angle=j*Mathf.PI/6;
            Vector3 mound=shaft+new Vector3(33*Mathf.Cos(angle),0,21*Mathf.Sin(angle)-8);
            for(int level=0;level<3;level++)
            {
                var size=new Vector3(17-level*3,5,13-level*3);
                Barrier("Oxide bench",mound+Vector3.up*(1.7f+level*4.1f),size,
                    level==1?"a35435":"813f2e").rotation=Quaternion.Euler(0,-j*30,0);
            }
        }
        Wreck(p.x-21,p.z-4,61);
        Station("ORE",p.x+21,p.z-3,1,"fbad44");
    }

    static void Container(Vector3 p,string color)
    {
        Barrier("Freight container",p+Vector3.up*1.45f,new Vector3(10,2.9f,3),color);
        for(int i=-4;i<=4;i++)
            Box("Corrugation",p+new Vector3(i,1.46f,-1.52f),new Vector3(.136f,2.8f,.11f),color);
        foreach(int side in new[]{-1,1})
            Box("Rail",p+new Vector3(0,1.46f+side*1.41f,0),new Vector3(10.1f,.1f,3.18f),MillSteel);
    }

    static void DryDock(Vector3 p)
    {
        var basin=p+Vector3.forward*39;
        Box("Dock water",basin+Vector3.up*.014f,new Vector3(81,.025f,31),"345467");
        foreach(int side in new[]{-1,1})
        {
            Barrier("Quay edge",basin+new Vector3(0,.47f,16*side),new Vector3(82,.94f,1.22f),MillSteel);
            Barrier("Sea wall",basin+new Vector3(41*side,.47f,0),new Vector3(1,.94f,33),MillSteel);
            var pier=p+new Vector3(19*side,0,18);
            Barrier("Gantry leg",pier+Vector3.up*8,new Vector3(1.5f,16,1.5f),MillGold);
            Rod(pier+Vector3.up*15,pier+new Vector3(0,1,-8),.78f,MillGold);
            Barrier("Gantry foot",pier+new Vector3(0,1,-8),new Vector3(2,2,2),MillSteel);
            Rod(pier+Vector3.up*16,pier+new Vector3(-side*9,12,0),.51f,MillGold);
            Container(p+new Vector3(23*side,0,-6),MillRust);
            Container(p+new Vector3(24*side,2.9f,-6),"3a5860");
        }
        Box("Crane bridge",p+new Vector3(0,16,18),new Vector3(45,1.66f,2.38f),MillGold);
        Box("Trolley",p+new Vector3(-5,14.55f,18),new Vector3(5,1.53f,3.85f),MillSteel);
        foreach(int x in new[]{-7,-3})
            Rod(p+new Vector3(x,14,18),p+new Vector3(x,9,18),.09f,MillSteel);
        Container(p+new Vector3(-5,6.15f,18),"a0362b");
        Box("Hull",basin,new Vector3(31,4,10),"28313a");
        Box("Bridge",basin+new Vector3(-8,4,0),new Vector3(9,5,9),MillWhite);
        Box("Pilot windows",basin+new Vector3(-8,5,0),new Vector3(9.1f,1.4f,9.1f),"294854");
    }

    static void SalvageYard(Vector3 p)
    {
        Station("AUTO",p.x,p.z+25,1.45f,"fbad44");
        for(int i=0;i<6;i++)
        foreach(int side in new[]{-1,1})
        {
            Wreck(p.x+side*19,p.z-8+i*6,55+i*8);
            Wreck(p.x+side*29,p.z-10+i*6,110+i*7);
        }
        Container(p+new Vector3(16,0,31),"5f7871");
        Container(p+new Vector3(-16,0,31),MillRust);
    }

    static void Waterworks(Vector3 p)
    {
        Station("INTAKE",p.x,p.z+31,1.3f,"ceeeed");
        foreach(int side in new[]{-1,1})
        for(int i=0;i<3;i++)
        {
            var tank=p+new Vector3(side*23,0,i*16);
            Drum(tank+Vector3.up*6,5,12,"627d7b",true);
            foreach(int y in new[]{1,6,11}) Drum(tank+Vector3.up*y,5.1f,.45f,MillWhite);
            Drum(tank+Vector3.up*12,2,.79f,MillSteel);
            if(i<2) Rod(tank+Vector3.up*9,tank+new Vector3(0,9,16),.82f,MillRust);
        }
    }

    static void ListeningStation(Vector3 p)
    {
        Station("RELAY",p.x-22,p.z,1.3f,"ceeeed");
        var mast=Place("Pylon",p.x+22,p.z+6);
        Block(mast,new Vector3(5,10,5));
        var tower=p+Vector3.forward*28;
        Drum(tower+Vector3.up*6,3,12,MillWhite,true);
        var hub=tower+Vector3.up*13;
        var tilt=Quaternion.Euler(-52,0,0);
        var focus=hub+tilt*Vector3.up*10;
        for(int i=0;i<24;i++)
        {
            float a=i*Mathf.PI/12;
            var rim=hub+tilt*new Vector3(11*Mathf.Cos(a),4,11*Mathf.Sin(a));
            var next=hub+tilt*new Vector3(11*Mathf.Cos(a+Mathf.PI/12),4,11*Mathf.Sin(a+Mathf.PI/12));
            Rod(hub,rim,.53f,MillWhite);
            Rod(rim,next,.66f,MillWhite);
            if(i%6==0) Rod(rim,focus,.21f,MillRust);
        }
        Box("Receiver",focus,Vector3.one*1.6f,"fa4436");
    }
}

