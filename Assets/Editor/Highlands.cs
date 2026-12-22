using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static partial class RoadScene
{
    static void Ridge()
    {
        const int stride=341;
        var verts=new List<Vector3>();
        var tris=new List<int>();
        var uv=new List<Vector2>();
        for(int j=0;j<=45;j++)
        for(int i=0;i<stride;i++)
        {
            float x=-760+8*i, z=901+j*8;
            float f=Mathf.Clamp01(j/17f);
            float height=Relief.Height(x,900)-6+f*(48+164*Mathf.PerlinNoise(i*.075f,j*.045f)+
                56*Mathf.PerlinNoise(i*.18f,j*.14f)+Random.Range(-8f,8f));
            verts.Add(new Vector3(x,height,z));
            uv.Add(new Vector2(x,z));
            int k=verts.Count-1;
            if(i>0 && j>0) tris.AddRange(new[]{k-stride-1,k-1,k-stride,k-stride,k-1,k});
        }
        var m=new Mesh();
        m.SetVertices(verts);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateTangents();
        const string file="Assets/Highways/Summits.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(saved) EditorUtility.CopySerialized(m,saved);
        else AssetDatabase.CreateAsset(m,file);
        var obj=new GameObject("North ridge");
        obj.transform.SetParent(scenery);
        obj.AddComponent<MeshFilter>().sharedMesh=saved?saved:m;
        var stone=Surface("Granite","Road/Weathered");
        stone.color=ColorOf("525657");
        EditorUtility.SetDirty(stone);
        obj.AddComponent<MeshRenderer>().sharedMaterial=stone;
    }
    static void Highlands()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Highways")) AssetDatabase.CreateFolder("Assets","Highways");
        var earth=Surface("Alpine","Road/Weathered");
        earth.color=ColorOf("4e5538");
        for(int x=-700;x<1900;x+=200)
        for(int z=155;z<955;z+=200)
        {
            var mesh=new Mesh();
            var verts=new List<Vector3>();
            var triangles=new List<int>();
            const int row=51;
            for(int j=0;j<row;j++)
            for(int i=0;i<row;i++)
            {
                int u=x+i*4,v=z+j*4;
                verts.Add(new Vector3(u,Relief.Height(u,v)-.07f,v));
                if(i==0||j==0) continue;
                int k=j*row+i;
                triangles.AddRange(new[]{k-row-1,k-1,k-row,k-row,k-1,k});
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0,verts.ConvertAll(v=>new Vector2(v.x,v.z)));
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            string path=$"Assets/Highways/Land{x}_{z}.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved) EditorUtility.CopySerialized(mesh,saved);
            else AssetDatabase.CreateAsset(mesh,path);
            var tile=new GameObject("Alpine ground");
            tile.transform.SetParent(scenery);
            tile.layer=14;
            tile.AddComponent<MeshFilter>().sharedMesh=saved?saved:mesh;
            tile.AddComponent<MeshCollider>().sharedMesh=tile.GetComponent<MeshFilter>().sharedMesh;
            tile.AddComponent<MeshRenderer>().sharedMaterial=earth;
        }
        var lake=Box("Mirror Lake",new Vector3(455,32,450),new Vector3(200,.17f,158),"335f66");
        lake.GetComponent<MeshRenderer>().sharedMaterial=Surface("Lake","Road/Water");
        lake.gameObject.layer=17;
        lake.gameObject.AddComponent<LakeMirror>();
        Ridge();
        foreach(var path in WorldPlan.Roads)
        {
            float nextPost=0;
            for(int i=1;i<path.Length;i++)
            {
                var v=path[i]-path[i-1];
                float length=v.magnitude;
                for(;nextPost<length;nextPost+=14)
                {
                    var p=path[i-1]+v.normalized*nextPost;
                    if(p.y<296) continue;
                    var side=new Vector2(-v.y,v.x).normalized*5.7f;
                    foreach(int sign in new[]{-1,1})
                    {
                        var q=p+side*sign;
                        if(WorldPlan.Distance(q)<5.12f) continue;
                        var pos=Relief.Ground(new Vector3(q.x,0,q.y));
                        Box("Marker",pos+Vector3.up*.36f,new Vector3(.11f,.9f,.11f),"dfdfc8");
                        Box("Reflector",pos+Vector3.up*.73f,new Vector3(.116f,.13f,.116f),"fbad44");
                    }
                }
                nextPost-=length;
            }
        }
        LakeStation();
        ExpeditionSites();
    }
}

