using UnityEngine;

public static partial class RoadScene
{
    // Work in each building's local coordinates. The open entrance always faces -Z.
    static void ExpeditionSites()
    {
        const string iron="394649", ivory="dfdac2", gold="fbad44", rust="924b38", field="62684c", red="ad352b";
        Transform room=null;
        Transform P(string name,float x,float y,float z,float w,float h,float d,string color,bool solid=false)
            =>Piece(room,name,new Vector3(x,y,z),new Vector3(w,h,d),color,solid);
        void Sign(string name,string text,float x,float y,float z,float w,string shade)
        {
            P(name,x,y,z,w,1.07f,.2f,shade);
            InteriorSign(room,text,new Vector3(x,y,z-.13f),0,.063f,ivory);
        }
        void Porch(string trim)
        {
            P("Awning",0,2.79f,-5.64f,10.8f,.18f,3.53f,trim);
            P("Edge",0,2.7f,-7.36f,10.86f,.21f,.15f,ivory);
            foreach(int s in new[]{-1,1})
            {
                P("Column",s*5.12f,1.36f,-7,.21f,2.72f,.21f,iron,true);
                P("Strip lamp",s*2.72f,2.66f,-5.78f,1.8f,.09f,.21f,"fce6af");
            }
        }
        void Ivy(int n)
        {
            for(int i=0;i<n;i++)
            {
                var vine=Place("Ivy",0,0);
                vine.SetParent(room,false);
                vine.localPosition=new Vector3(-5.1f+i*.77f,3.84f,-4.26f);
                vine.localRotation=Quaternion.Euler(0,180,0);
            }
        }
        void Beacon(float x,float y,float z)
        {
            P("Hazard lantern",x,y,z,.23f,.35f,.23f,"fa4436");
            P("Hood",x,y+.2f,z,.3f,.06f,.3f,iron);
        }
        void Aerial(float x,float baseY,float z,float span)
        {
            P("Mast",x,baseY+span/2,z,.19f,span,.19f,iron);
            for(int i=0;i<4;i++)
                P("Dipole",x,baseY+span-.44f-i*.53f,z,1.6f+i*.51f,.074f,.074f,ivory);
            Beacon(x,baseY+span+.17f,z);
        }

        // High country hospital, with an evacuated ward wing and an illuminated trauma entrance.
        room=Enterable("废弃医院","TRIAGE",1,492,-90,12,8,3.6f,"aba492",iron,"ceeeed",1);
        Porch(red);
        Sign("Casualty","EMERGENCY",0,3.32f,-7.23f,5.16f,red);
        P("Lightbox",0,5.47f,-2.95f,2.86f,2.86f,.45f,ivory);
        P("Cross upright",0,5.47f,-3.19f,.74f,2.35f,.11f,red);
        P("Cross lateral",0,5.47f,-3.2f,2.35f,.74f,.11f,red);
        P("Inpatient wing",0,5.3f,8,16,10.6f,6,"988c6e",true);
        for(int floor=0;floor<3;floor++)
        {
            P("Cornice",0,3.45f+floor*3.45f,8,16.6f,.17f,6.56f,ivory);
            for(int i=-3;i<=3;i++)
            {
                float y=1.9f+floor*3.45f;
                P("Ward window",i*2.15f,y,4.95f,1.53f,1.61f,.09f,"253239");
                P("Transom",i*2.15f,y+.4f,4.87f,1.53f,.067f,.08f,ivory);
                if((i+floor)%3==0)
                    P("Barricade",i*2.15f,y,4.8f,1.98f,.24f,.07f,"674531").localRotation=Quaternion.Euler(0,0,i*12+13);
            }
        }
        for(int i=0;i<2;i++)
        {
            float x=-3.51f+i*1.63f;
            P("Gurney",x,.67f,.42f,.93f,.23f,2.14f,iron,true);
            P("Mattress",x,.85f,.42f,.89f,.16f,2.07f,i==0?"87a89b":"928272");
            P("Pillow",x,.98f,1.14f,.65f,.11f,.44f,ivory);
            foreach(int s in new[]{-1,1})P("Stand",x,.32f,.42f+s*.76f,.71f,.65f,.12f,iron);
        }
        Ivy(3);

        // Checkpoint has an open central lane, searchlight tower and stacks of sandbags.
        room=Enterable("军事哨所","SECURITY",367,-448,90,12,8,3.55f,field,iron,gold,3);
        Sign("Checkpoint","CHECKPOINT  14",0,4.27f,-4.08f,6.4f,iron);
        Aerial(2,3.93f,1.8f,6);
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=0;j<4;j++)
            for(int i=0;i<6;i++)
                P("Sandbag",side*(3.65f+i*.88f+j%2*.39f),.145f+j*.28f,-8.48f,.84f,.268f,.58f,
                    (i+j)%3==0?"8d8062":"756d51",j==0);
            P("Gate light",side*3.4f,1.24f,-8.47f,.16f,2.48f,.16f,iron,true);
            Beacon(side*3.4f,2.58f,-8.47f);
            BoxUnit(room,new Vector3(side*4,0,-5.23f),180,4,"军用备件箱",field,1.34f,.62f,.61f);
        }
        for(int i=-1;i<=1;i+=2)
        for(int k=-1;k<=1;k+=2)
            P("Watchtower leg",-9+i*1.47f,3,k*1.47f,.28f,6,.28f,iron,true);
        P("Watchtower deck",-9,6,0,4.37f,.27f,4.37f,iron);
        P("Guard booth",-9,6.79f,0,3.36f,1.45f,3.36f,field);
        P("Dark glazing",-9,8,0,3.28f,1.11f,3.28f,"273b40");
        P("Guard roof",-9,8.6f,0,4.16f,.22f,4.16f,iron);
        P("Floodlight",-9,8.54f,-2.17f,1.06f,.44f,.31f,"fce6af");
        AddLamp(room,"Guard lamp",new Vector3(-9,8.1f,-2.68f),"ffce8c",15,2.3f);

        // Atmospheric laboratory with a roof-mounted sensor array and pressure vessels.
        room=Enterable("山地实验室","LAB 03",830,527,-5,12,8,3.6f,"aba492","305264","ceeeed",3);
        Porch("37576a");
        Sign("Research","ALPINE  /  RESEARCH",0,3.33f,-7.24f,8.15f,"305264");
        Aerial(-4.36f,3.94f,1,9);
        MedCabinet(room,new Vector3(1.55f,1.15f,3.51f),180,.83f,.78f,"实验室药柜");
        for(int i=0;i<3;i++)
        {
            float x=7.82f+i*2.94f;
            var canister=Drum(room.TransformPoint(x,2.48f,0),1.28f,4.96f,ivory,true);
            canister.SetParent(room,true);
            foreach(float y in new[]{.21f,3.85f,4.58f})
                Drum(room.TransformPoint(x,y,0),1.32f,.23f,"37576a").SetParent(room,true);
            P("Vent",x,5.45f,0,.45f,1,.45f,iron);
        }
        P("Steam main",10.76f,5.98f,0,6.47f,.36f,.36f,iron);
        var dome=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name="Radome";
        Object.DestroyImmediate(dome.GetComponent<Collider>());
        dome.transform.SetParent(room,false);
        dome.transform.localPosition=new Vector3(2,5.01f,.2f);
        dome.transform.localScale=Vector3.one*5.17f;
        dome.GetComponent<Renderer>().sharedMaterial=Paint("c4cfcf");
        Drum(room.TransformPoint(2,4.57f,.2f),2.68f,1.35f,"305264").SetParent(room,true);

        // Highway grocer with a collapsed price sign, deep awning and outdoor coolers.
        room=Enterable("荒野超市","OPEN",1390,-301,-31,12,8,3.42f,"956347","405742",gold,0);
        Porch("486048");
        for(int i=-10;i<=10;i++)
            P("Striped valance",i*.51f,2.62f,-7.48f,.504f,.35f,.09f,i%2==0?"cb7633":ivory);
        Sign("Market","DUST  VALLEY  MART",0,3.41f,-7.26f,7.7f,"405742");
        P("Billboard post",7,2,-4,.4f,4,.42f,iron,true);
        P("Weathered panel",7,4.77f,-4,2.7f,2.23f,.29f,"c36437").localRotation=Quaternion.Euler(0,0,-12);
        InteriorSign(room,"24 / 7",new Vector3(7,4.8f,-4.18f),0,.077f,ivory);
        FridgeUnit(room,new Vector3(4.21f,0,-4.7f),180,1.83f,"饮料柜","c3683d");
        BoxUnit(room,new Vector3(-4.1f,0,-4.94f),167,5,"补货箱","926749",1.15f,.72f,.65f);
        Ivy(4);
    }
}
