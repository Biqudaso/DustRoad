using UnityEngine;

public static partial class RoadScene
{
    static void LakeStation()
    {
        var root=new GameObject("Enterable 镜湖护林站").transform;
        root.SetParent(scenery,false);
        root.position=Relief.Ground(new Vector3(318,0,466));
        root.localRotation=Quaternion.Euler(0,-90,0);
        const string wood="73523c", trim="403932", pine="365648", cream="ddcea2", rust="924831";
        Transform P(string name,float x,float y,float z,float w,float h,float d,string color,bool solid=false)
            =>Piece(root,name,new Vector3(x,y,z),new Vector3(w,h,d),color,solid);
        void Beam(Vector3 a,Vector3 b,float width,string color)
        {
            var bar=Piece(root,"Brace",(a+b)*.5f,new Vector3(width,width,(a-b).magnitude),color);
            bar.localRotation=Quaternion.LookRotation(b-a);
        }
        P("Foundation",0,-.12f,-1.15f,11.2f,.26f,10.5f,trim);
        for(int i=0;i<44;i++)
            P("Floor plank",i*.25f-5.375f,.025f,-1.15f,.244f,.025f,10.45f,i%3==0?"665443":"715f4d");
        P("Wall",0,1.6f,3.9f,11,3.2f,.2f,wood,true);
        P("Roof",0,3.25f,0,11,.12f,8,trim,true);
        P("Header",0,2.83f,-3.9f,2,.74f,.2f,pine,true);
        foreach(int s in new[]{-1,1})
        {
            P("Gable wall",5.4f*s,1.6f,0,.2f,3.2f,8,wood,true);
            P("Window plinth",3.25f*s,.55f,-3.9f,4.5f,1.1f,.2f,wood,true);
            P("Fascia",3.25f*s,2.83f,-3.9f,4.5f,.74f,.2f,pine,true);
            foreach(float x in new[]{1.49f,5.01f})
                P("Wall pier",s*x,1.78f,-3.9f,.98f,1.36f,.2f,wood,true);
            P("Sill",s*3.25f,1.12f,-3.95f,2.8f,.09f,.38f,cream);
            P("Mullion",s*3.25f,1.78f,-3.91f,.08f,1.3f,.19f,cream,true);
            P("Board",s*3.25f,1.68f,-4.06f,3.12f,.22f,.075f,trim).localRotation=Quaternion.Euler(0,0,14*s);
            for(int i=0;i<16;i++)
            {
                P("Clapboard",s*5.515f,.1f+i*.2f,0,.05f,.189f,8,i%3==0?"76563f":"886548");
                if(i<5)P("Panel",s*3.25f,.1f+i*.2f,-4.03f,4.49f,.18f,.06f,pine);
            }
            for(int i=0;i<10;i++)P("Gable",5.38f*s,3.35f+.179f*i,0,.19f,.18f,8-.74f*i,wood);
            P("Tin roof",0,4.12f,s*2.25f,12.3f,.16f,5.0f,rust).localRotation=Quaternion.Euler(s*24,0,0);
            for(int i=-12;i<=12;i++)
                P("Standing seam",i*.5f,4.23f,s*2.25f,.045f,.08f,5.0f,trim).localRotation=Quaternion.Euler(s*24,0,0);
            P("Veranda post",s*5.14f,1.38f,-6,.2f,2.76f,.2f,trim,true);
            Beam(new Vector3(5.14f*s,1.82f,-6),new Vector3(4.23f*s,2.69f,-6),.13f,wood);
            P("Rail",s*5.14f,.9f,-5,.12f,.12f,2,cream,true);
            P("Door frame",s*1.0f,1.23f,-4.03f,.17f,2.46f,.23f,cream);
        }
        P("Ridge",0,5.22f,0,12.4f,.21f,.28f,trim);
        P("Canopy",0,2.92f,-5.21f,11.6f,.13f,2.65f,pine).localRotation=Quaternion.Euler(-10,0,0);
        P("Porch beam",0,2.61f,-6,10.6f,.2f,.16f,trim);
        P("Station sign",0,3.06f,-6.29f,6.9f,.77f,.14f,pine);
        InteriorSign(root,"MIRROR LAKE   /   RANGER  07",new Vector3(0,3.06f,-6.38f),0,.046f,cream);
        P("Lamp",0,2.44f,-5.38f,.75f,.1f,.2f,"fce6af");
        AddLamp(root,"Porch lamp",new Vector3(0,2.35f,-5.38f),"ffaf63",6,2.2f);
        AddLamp(root,"Interior lamp",new Vector3(0,2.68f,0),"ffcc8a",9,1.8f);
        MedCabinet(root,new Vector3(-2,1,3.62f),180,.88f,.7f,"护林员急救柜");
        DrawerUnit(root,new Vector3(0,0,3.46f),180,2.1f,"巡山记录柜");
        LockerUnit(root,new Vector3(4.95f,0,1),-90,"值班衣柜");
        BoxUnit(root,new Vector3(-3.7f,0,-5),180,4,"抢修工具箱",rust,1,.54f,.58f);
        BoxUnit(root,new Vector3(2.7f,0,3.23f),165,5,"护林站储备",wood,1.15f,.6f,.71f);
        FridgeUnit(root,new Vector3(-4.83f,0,2.33f),90,1.66f,"应急冷柜");
        P("Radio",.3f,1.1f,3.43f,.67f,.44f,.42f,trim);
        P("Dial",.3f,1.16f,3.21f,.52f,.09f,.03f,"fbad44");
        Beam(new Vector3(.5f,1.3f,3.45f),new Vector3(.62f,2.11f,3.45f),.018f,trim);
        P("Map board",.2f,2.16f,3.75f,2.32f,1.18f,.08f,"b29b71");
        for(int i=0;i<6;i++)P("Route",-.7f+i*.34f,2.12f+.17f*Mathf.Sin(i),3.69f,.41f,.035f,.03f,rust).localRotation=Quaternion.Euler(0,0,25*Mathf.Cos(i));
        P("Chimney",-3.7f,5,1,.71f,3.22f,.64f,"69564c");
        P("Cap",-3.7f,6.64f,1,.86f,.14f,.79f,trim);
        P("Mast",6.8f,5,1,.16f,10,.16f,trim,true);
        for(int i=0;i<5;i++)P("Aerial",6.8f,9.9f-i*.41f,1,.96f+i*.25f,.06f,.06f,cream);
        P("Beacon",6.8f,10.12f,1,.18f,.24f,.18f,"fa4436").gameObject.SetActive(false);
        foreach(var point in new[]{new Vector3(-8,0,1),new Vector3(8,0,-3),new Vector3(-7,0,7),new Vector3(4,0,8)})
        {
            var tree=Place("Grove",0,0);
            tree.SetParent(root,false);tree.localPosition=point;
            tree.localRotation=Quaternion.Euler(0,point.x*32,0);
            Block(tree,new Vector3(.43f,4,.43f));
        }
        for(int i=0;i<16;i++)
        {
            var vine=Place(i<3?"Ivy":"Bramble",0,0);
            vine.SetParent(root,false);
            vine.localPosition=i<3?new Vector3(-5.12f+i*.52f,2.75f,-6.44f):
                new Vector3((i%2==0?-1:1)*(3+i*.34f),0,-7+Mathf.Sin(i));
            vine.localRotation=Quaternion.Euler(0,i<3?180:i*73,0);
        }
    }
}

