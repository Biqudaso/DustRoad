using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public static partial class RoadScene
{
    static RoadGame game;
    static Transform scenery;
    static Dictionary<string,Material> palette = new Dictionary<string,Material>();

    static Color ColorOf(string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out Color c);
        return c;
    }

    static Material Paint(string hex)
    {
        if (palette.TryGetValue(hex,out var mat)) return mat;
        string path="Assets/Paint/"+hex+".mat";
        mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat=new Material(Shader.Find("Standard"));
            mat.color=ColorOf(hex);
            mat.SetFloat("_Glossiness",hex=="203644" || hex=="365661" ? .68f : .16f);
            if(hex=="fce6af" || hex=="fa4436" || hex=="fbad44" || hex=="ceeeed")
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", ColorOf(hex)*.87f);
            }
            mat.enableInstancing=true;
            AssetDatabase.CreateAsset(mat,path);
        }
        if(hex==Plaster || hex==BrokenConcrete || hex=="956347" || hex=="988c6e")
        {
            mat.shader=Shader.Find("Road/Weathered");
            mat.SetFloat("_Road",-1);
            EditorUtility.SetDirty(mat);
        }
        palette[hex]=mat;
        return mat;
    }

    static Material Coach(string hex)
    {
        if(hex=="6b93a2")
        {
            var pane=Surface("Windscreen","Road/Glass");
            return pane;
        }
        var mat=Surface("Truck_"+hex,"Road/Coachwork");
        mat.color=ColorOf(hex);
        bool paint=hex=="c4542e" || hex=="e67b3d" || hex=="e4cf9d" || hex=="8c3825" || hex=="de9d4e";
        bool metal=hex=="667178" || hex=="939993" || hex=="c0c4b8";
        bool rubber=hex=="22262c" || hex=="2d3035";
        bool lamp=hex=="fa4436" || hex=="fce6af" || hex=="ff9d2c";
        bool glass=hex=="203644" || hex=="365661" || hex=="52727b";
        mat.SetFloat("_Metallic",metal?.78f:paint?.36f:glass?.49f:.09f);
        mat.SetFloat("_Glossiness",glass?.95f:paint?.79f:metal?.72f:rubber?.19f:.36f);
        mat.SetFloat("_Coat",paint || glass ? 1 : 0);
        mat.SetFloat("_Light",lamp?.98f:0);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void PrepareModels()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Paint")) AssetDatabase.CreateFolder("Assets","Paint");
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Actors")) AssetDatabase.CreateFolder("Assets/Resources","Actors");
        foreach(string name in new[]{"Car","Garage","Person","Zombie","Crate","Tree","Pylon","Wreck","Foundry","Snag","Tuft","Grove","Bramble","Ivy","Nozzle","Filler","BadEngine","Circuit","Medkit","Battery","Jerrycan","Rations"})
        {
            var root = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("Models/"+name));
            model.transform.SetParent(root.transform,false);
            if (name!="Garage") model.transform.localRotation=Quaternion.Euler(0,180,0);
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                    materials[i]=name=="Car"?Coach(materials[i].name):Paint(materials[i].name);
                if(name=="Car") renderer.gameObject.layer=16;
                renderer.sharedMaterials=materials;
            }
            if(System.Array.IndexOf(RoadTrade.Models,name)>=0)
            {
                var renderers=model.GetComponentsInChildren<MeshRenderer>();
                var b=renderers[0].bounds;
                foreach(var r in renderers) b.Encapsulate(r.bounds);
                Contact(root.transform,b.size.x*1.25f,b.size.z*1.25f);
                root.layer=9;
                var hit=root.AddComponent<BoxCollider>();
                hit.center=b.center;
                hit.size=b.size;
            }
            if(name=="Crate")
            {
                Contact(root.transform,1.22f,.89f);
                root.layer=9;
                var box=root.AddComponent<BoxCollider>();
                box.size=new Vector3(.91f,.7f,.67f);
                box.center=Vector3.up*.35f;
            }
            if(name=="Car") Contact(root.transform,3.45f,8.75f);
            if(name=="Person" || name=="Zombie") Contact(root.transform,.66f,.55f);
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Actors/"+name+".prefab");
            Object.DestroyImmediate(root);
        }
    }

    static Transform Box(string name,Vector3 pos,Vector3 size,string color,Transform parent=null)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name=name;
        obj.transform.SetParent(parent ? parent : scenery,false);
        obj.transform.localPosition=pos;
        obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=Paint(color);
        return obj.transform;
    }

    static Transform Place(string name,float x,float z)
    {
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("Actors/"+name));
        obj.transform.position=new Vector3(x,0,z);
        obj.transform.SetParent(scenery);
        if(name=="Foundry") Block(obj.transform,new Vector3(41,14,18));
        if(name=="Pylon") Block(obj.transform,new Vector3(5.7f,8,5.7f));
        return obj.transform;
    }

    static void Block(Transform obj,Vector3 size)
    {
        obj.gameObject.layer=8;
        var collider=obj.gameObject.AddComponent<BoxCollider>();
        collider.size=size;
        collider.center=Vector3.up*size.y*.5f;
    }

    static void Vehicle()
    {
        var car=Place("Car",-60,-1.7f);
        car.rotation=Quaternion.Euler(0,90,0);
        game.car=car;
        var probe=car.gameObject.AddComponent<ReflectionProbe>();
        probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.EveryFrame;
        probe.timeSlicingMode=UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.size=new Vector3(15,10,18);
        probe.center=Vector3.up*2.3f;
        probe.resolution=256;
        probe.farClipPlane=80;
        probe.cullingMask=~((1<<16)|(1<<15));
        probe.shadowDistance=18;
        game.person=Place("Person",-60,-3.7f);
        game.person.gameObject.SetActive(false);
        HandGear();
        foreach(float side in new[]{-1f,1f})
        {
            var lamp=LightAt("Headlamp",car,new Vector3(side*.95f,1.08f,3.96f),ColorOf("ffdfa0"),15,2.9f);
            lamp.type=LightType.Spot;
            lamp.spotAngle=54;
            lamp.transform.localRotation=Quaternion.Euler(9,side*5,0);
        }
        game.spikeKit=new GameObject("Ram kit");
        game.spikeKit.transform.SetParent(car,false);
        for(int i=-3;i<=3;i++)
            Box("Teeth",new Vector3(i*.36f,.75f,4f),new Vector3(.13f,.14f,.72f),"9caaa7",game.spikeKit.transform).localRotation=Quaternion.Euler(-14,0,0);
        game.gunKit=new GameObject("Turret");
        game.gunKit.transform.SetParent(car,false);
        Box("Mount",new Vector3(0,0.21f,0),new Vector3(.8f,.42f,.85f),"2c3738",game.gunKit.transform);
        for(int i=-1;i<=1;i++)
            Box("Barrel",new Vector3(i*.14f,.325f,.91f),new Vector3(.11f,.12f,1.7f),"485455",game.gunKit.transform);
        game.flameKit=new GameObject("Flame kit");
        game.flameKit.transform.SetParent(car,false);
        Box("Tank",new Vector3(0,.22f,0),new Vector3(.76f,.44f,1.25f),"ae432b",game.flameKit.transform);
        Box("Nozzle",new Vector3(0,.27f,.94f),new Vector3(.27f,.27f,.98f),"40454b",game.flameKit.transform);
        game.flameKit.transform.localPosition=game.gunKit.transform.localPosition=Vector3.up*3.32f;
        foreach(var kit in new[]{game.gunKit,game.spikeKit,game.flameKit}) kit.SetActive(false);
    }

    public static void Create()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Random.InitState(81);
        PrepareModels();
        var root=new GameObject("Road systems");
        game=root.AddComponent<RoadGame>();
        root.AddComponent<DriveSim>();
        root.AddComponent<RoadTrade>();
        root.AddComponent<RoadHud>();
        root.AddComponent<Atlas>();
        root.AddComponent<StreamingValley>();
        scenery=new GameObject("Valley").transform;
        Vehicle();
        Landscape();
        var light=new GameObject("Late sun").AddComponent<Light>();
        light.type=LightType.Directional;
        light.transform.rotation=Quaternion.Euler(26,64,0);
        light.color=ColorOf("ffdfa9");
        light.intensity=1.12f;
        light.shadowNormalBias=.25f;
        light.shadowBias=.022f;
        light.shadowStrength=.89f;
        light.shadows=LightShadows.Soft;
        RenderSettings.sun=light;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=ColorOf("95a4af");
        RenderSettings.ambientEquatorColor=ColorOf("727f83");
        RenderSettings.ambientGroundColor=ColorOf("403e3a");
        RenderSettings.skybox=Surface("Sky","Road/Overcast");
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=16;
        RenderSettings.fogEndDistance=98;
        RenderSettings.fogColor=ColorOf("98a5a2");
        var cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.nearClipPlane=.08f;
        cam.fieldOfView=55;
        cam.clearFlags=CameraClearFlags.Skybox;
        cam.backgroundColor=ColorOf("98a5a2");
        cam.transform.SetPositionAndRotation(new Vector3(-68,3.7f,-1.7f),Quaternion.Euler(15,90,0));
        game.view=cam;
        EditorSceneManager.SaveScene(scene,RoadBuild.Scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(RoadBuild.Scene,true)};
        AssetDatabase.SaveAssets();
    }
}













