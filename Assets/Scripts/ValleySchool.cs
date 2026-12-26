using UnityEngine;
using System.Collections.Generic;

public static class ValleySchool
{
    public static readonly Vector2 Site = new Vector2(505, -240);
    public static readonly Vector2 Garage = new Vector2(-22, 504);
    public static bool GarageFloor(Vector3 p,out Vector3 floor)
    {
        floor=Relief.Ground(p);
        float x=p.x-Garage.x, z=p.z-Garage.y;
        if(x < -12 || x > 12 || z < -9 || z > 9)return false;
        if(x>=8 && z<=7)floor.y+=3.6f*Mathf.Clamp01((z+9)/16);
        else if(p.y-floor.y>2.85f)floor.y+=3.6f;
        return true;
    }

    public static void Build(PatrolDetail art)
    {
        Transform root = new GameObject("Valley School and evacuation clinic").transform;
        root.position = Relief.Ground(new Vector3(Site.x, 0, Site.y));
        var cache = new Dictionary<string, Material>();
        void Block(string name, Vector3 pos, Vector3 size, string tint, bool solid = true, bool wood = false)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(root, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = size;
            if (solid) obj.layer = 8;
            else obj.GetComponent<Collider>().enabled = false;
            if (!cache.TryGetValue(tint, out var mat))
            {
                mat = new Material(Resources.Load<Shader>("Masonry"));
                ColorUtility.TryParseHtmlString("#" + tint, out var color);
                mat.color = color;
                mat.enableInstancing = true;
                mat.mainTexture = Resources.Load<Texture2D>(wood ? "weathered_brown_planks_Diffuse" : "rough_plaster_03_Diffuse");
                mat.SetFloat("_Scale", wood ? 1.4f : 3.4f);
                cache[tint] = mat;
            }
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        const string plaster = "9e947d", trim = "425757", woodTone = "78634b";
        Block("Terrazzo floor", new Vector3(0,.025f,0), new Vector3(24,.05f,11), "878279", false);
        Block("South wall",new Vector3(0,1.8f,-5.5f),new Vector3(24,3.6f,.3f),plaster);
        foreach(int side in new[]{-1,1})
        {
            Block("Gable wall",new Vector3(12*side,1.8f,0),new Vector3(.3f,3.6f,11),plaster);
            Block("Window sill",new Vector3(7*side,.49f,5.5f),new Vector3(10,.98f,.3f),plaster);
            Block("Window header",new Vector3(7*side,3.15f,5.5f),new Vector3(10,.9f,.3f),plaster);
            for(int j=0;j<5;j++)Block("Weathered mullion",new Vector3((2.2f+j*2.4f)*side,1.84f,5.5f),new Vector3(.12f,1.8f,.23f),trim);
        }
        Block("Intact roof",new Vector3(-5,3.7f,0),new Vector3(14,.26f,11.6f),"56554e");
        Block("Clinic roof",new Vector3(8,3.7f,-2.5f),new Vector3(8,.26f,6.4f),"56554e");
        for(int k=0;k<4;k++)Block("Exposed rafters",new Vector3(3+k*2.6f,3.45f,0),new Vector3(.16f,.24f,11.4f),woodTone,false,true);
        Block("Classroom chalkboard",new Vector3(-6,1.7f,-5.27f),new Vector3(6.4f,1.3f,.12f),"344a42");
        Block("Chalk rail",new Vector3(-6,1.02f,-5.17f),new Vector3(6.55f,.08f,.23f),woodTone,false,true);
        for(int row=0;row<3;row++)for(int col=0;col<3;col++)
        {
            float x=-9+col*3.1f,z=-2.2f+row*2.7f;
            Block("School desktop",new Vector3(x,.78f,z),new Vector3(1.52f,.12f,.72f),woodTone,true,true);
            foreach(int side in new[]{-1,1})Block("Desk side",new Vector3(x+side*.62f,.37f,z),new Vector3(.10f,.74f,.59f),trim);
            Block("Bench",new Vector3(x,.39f,z+.77f),new Vector3(1.3f,.18f,.37f),woodTone,true,true);
        }
        Block("Triage partition",new Vector3(2,1.55f,-2),new Vector3(.22f,3.1f,6.8f),plaster);
        for(int i=0;i<3;i++)art.RoomBed(root,new Vector3(4.4f+i*2.5f,0,-2.8f));
        art.RoomFurniture(root,new Vector3(10.8f,0,1.4f),1,3);
        var cabinet=root.GetComponentInChildren<LootContainer>();
        if(cabinet)cabinet.label="校医室药柜";
        Block("Clinic placard",new Vector3(4,2.5f,5.73f),new Vector3(1.4f,1.4f,.09f),"c5bcab",false);
        Block("Cross vertical",new Vector3(4,2.5f,5.8f),new Vector3(.32f,1.06f,.06f),"994d40",false);
        Block("Cross horizontal",new Vector3(4,2.5f,5.81f),new Vector3(1.06f,.32f,.06f),"994d40",false);
        root = new GameObject("Hospital ambulance garage and roof triage").transform;
        root.position = Relief.Ground(new Vector3(Garage.x,0,Garage.y));
        Block("Roof deck",new Vector3(-2,3.44f,0),new Vector3(20,.24f,18),"77766c");
        Block("Ramp head",new Vector3(10,3.44f,8),new Vector3(4,.24f,2),"77766c");
        for(int k=0;k<40;k++)
        {
            float h=3.6f*(k+.5f)/40;
            Block("Ramp surface",new Vector3(10,h*.5f,-9+(k+.5f)*.4f),new Vector3(4,h,.4f),"77766c",false);
        }
        Block("West retaining wall",new Vector3(-12,1.75f,0),new Vector3(.25f,3.5f,18),plaster);
        Block("North retaining wall",new Vector3(0,1.75f,9),new Vector3(24,3.5f,.25f),plaster);
        foreach(float x in new[]{-11.7f,-3.8f,4.3f,7.85f})foreach(float z in new[]{-8.7f,.1f,8.7f})
            Block("Concrete column",new Vector3(x,1.72f,z),new Vector3(.44f,3.44f,.48f),"8c8679");
        foreach(float z in new[]{-8.93f,8.93f})
            Block("Roof parapet",new Vector3(-2,4.02f,z),new Vector3(20,.84f,.2f),plaster);
        Block("West parapet",new Vector3(-11.94f,4.02f,0),new Vector3(.18f,.84f,18),plaster);
        for(int i=0;i<4;i++){
            Block("Bay stripe",new Vector3(-10+i*3.5f,.015f,-3),new Vector3(.12f,.03f,7),"d4c394",false);
            art.RoomBed(root,new Vector3(-8+i*3.4f,3.6f,4.7f));
        }
        art.RoomFurniture(root,new Vector3(-6,3.6f,7.5f),1,3);
        art.RoomFurniture(root,new Vector3(-9,0,7.4f),1,4);
        root=new GameObject("Sheltered highway cutting").transform;
        root.position=new Vector3(652,0,-73);
        foreach(int sign in new[]{-1,1}){
            Block("Retaining masonry",new Vector3(sign*8.7f,3.4f,0),new Vector3(1.2f,6.8f,52),"8b8580");
            for(int k=0;k<9;k++){
                float z=-25+k*6.25f;
                Block("Arch pier",new Vector3(sign*8,3.3f,z),new Vector3(.84f,6.6f,1),"686965");
                Block("Portal reflector",new Vector3(sign*7.55f,1.22f,z),new Vector3(.1f,.3f,.62f),"d4b37a",false);
            }
        }
        for(int k=0;k<9;k++)
            Block("Vault segment",new Vector3(0,7.02f,-24+k*6),new Vector3(18.55f,.68f,5.81f),"696965");    }
}


