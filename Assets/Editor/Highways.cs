using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static partial class RoadScene
{
    static void Highways()
    {
        var asphalt=Surface("Asphalt","Road/Weathered");
        asphalt.color=ColorOf("33373a");
        asphalt.SetFloat("_Road",1);
        EditorUtility.SetDirty(asphalt);
        Highlands();
        int id=0;
        foreach(var polyline in WorldPlan.Roads)
        {
            var knots=new List<Vector2>{polyline[0]};
            for(int i=1;i<polyline.Length;i++)
            {
                int spans=Mathf.CeilToInt(Vector2.Distance(polyline[i-1],polyline[i])/2.5f);
                for(int j=1;j<=spans;j++) knots.Add(Vector2.Lerp(polyline[i-1],polyline[i],(float)j/spans));
            }
            var path=knots.ToArray();
            var mesh=new Mesh();
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var faces=new List<int>();
            float mileage=0;
            for(int i=0;i<path.Length;i++)
            {
                Vector2 before=(path[i]-path[Mathf.Max(i-1,0)]).normalized;
                Vector2 after=(path[Mathf.Min(i+1,path.Length-1)]-path[i]).normalized;
                Vector2 heading=(before+after).normalized;
                Vector2 lateral=new Vector2(-heading.y,heading.x)*5.25f;
                if(i>0) mileage+=Vector2.Distance(path[i],path[i-1]);
                for(int side=-1;side<=1;side+=2)
                {
                    Vector2 p=path[i]+side*lateral;
                    vertices.Add(new Vector3(p.x,Relief.Height(p.x,p.y)+.001f*id,p.y));
                    uv.Add(new Vector2(mileage,side*5.25f));
                }
                if(i==0) continue;
                int n=2*i;
                faces.AddRange(new[]{n-2,n-1,n,n,n-1,n+1});
            }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            string asset="Assets/Highways/Route"+id+".asset";
            if(!AssetDatabase.IsValidFolder("Assets/Highways")) AssetDatabase.CreateFolder("Assets","Highways");
            var original=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if(original) EditorUtility.CopySerialized(mesh,original);
            else AssetDatabase.CreateAsset(mesh,asset);
            var road=new GameObject("Road "+id++);
            road.transform.SetParent(scenery);
            road.AddComponent<MeshFilter>().sharedMesh=original ? original : mesh;
            road.AddComponent<MeshRenderer>().sharedMaterial=asphalt;
            road.layer=14;
            road.AddComponent<MeshCollider>().sharedMesh=road.GetComponent<MeshFilter>().sharedMesh;
        }
        foreach(float x in new[]{12,233,652,1110})
        {
            foreach(int side in new[]{-1,1})
            {
                var pos=new Vector3(x+side*9,0,side*7);
                Barrier("Junction post",pos+Vector3.up*1.7f,new Vector3(.15f,3.4f,.15f),"485054");
                Box("Road sign",pos+Vector3.up*3,new Vector3(.16f,1.55f,6),"244e45");
                string north=x<100?"WIND FARM":x<400?"LOG CAMP":x<900?"QUARRY":"DOCKS";
                string south=x<100?"RELAY":x<400?"WETLANDS":x<900?"WATERWORKS":"SCRAP YARD";
                Billboard((side>0?"<  ":"")+north+(side<0?"  >":""),
                    pos+new Vector3(-side*.092f,3.35f,0),side*90,.057f,"ceeeed");
                Billboard((side<0?"<  ":"")+south+(side>0?"  >":""),
                    pos+new Vector3(-side*.092f,2.68f,0),side*90,.057f,"fbad44");
            }
        }
    }

    // Each remote destination and its fuel court can be loaded independently.
    static void Districts()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Districts"))
            AssetDatabase.CreateFolder("Assets/Resources","Districts");
        var main=scenery;
        var source=new GameObject("District staging").transform;
        scenery=source;
        Discoveries();
        foreach(var pump in WorldPlan.Pumps)
        {
            if(pump.y==-10) continue;
            int first=source.childCount;
            Fuel((int)pump.x);
            for(int i=first;i<source.childCount;i++)
                source.GetChild(i).position+=Vector3.forward*(pump.y+10);
        }
        var roots=new Dictionary<string,Transform>();
        foreach(var site in WorldPlan.Landmarks) roots.Add(site.Key,new GameObject(site.Key).transform);
        while(source.childCount>0)
        {
            var part=source.GetChild(0);
            float best=float.MaxValue;
            Transform parent=null;
            foreach(var site in WorldPlan.Landmarks)
            {
                var distance=(new Vector2(part.position.x,part.position.z)-site.Value).sqrMagnitude;
                if(distance>=best) continue;
                best=distance;
                parent=roots[site.Key];
            }
            part.SetParent(parent,true);
        }
        foreach(var group in roots)
        {
            PrefabUtility.SaveAsPrefabAsset(group.Value.gameObject,"Assets/Resources/Districts/"+group.Key+".prefab");
            Object.DestroyImmediate(group.Value.gameObject);
        }
        Object.DestroyImmediate(source.gameObject);
        scenery=main;
    }
}

