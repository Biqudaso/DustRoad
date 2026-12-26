using UnityEngine;
using System.Collections.Generic;

// Reuse the imported UVs and one material per asset. Colliders stay live across LOD changes.
public class Haven:MonoBehaviour
{
    readonly Dictionary<string,Material> mats=new Dictionary<string,Material>();
    readonly Dictionary<string,GameObject> assets=new Dictionary<string,GameObject>();
    readonly System.Random rng=new System.Random(3079);
    float R(float low,float high)=>Mathf.Lerp(low,high,(float)rng.NextDouble());
    void Place(string id,float x,float z,float yaw,float scale=1,float lift=0,bool block=true)
    {
        string key="Haven/"+id;
        if(!assets.TryGetValue(id,out var root)){
            root=Resources.Load<GameObject>(key);
            if(!root){Debug.LogWarning("Missing "+key);return;}
            assets[id]=root;
            var m=new Material(Resources.Load<Shader>("ReclaimedProp")){enableInstancing=true};
            m.mainTexture=Resources.Load<Texture2D>(key+"Base");
            m.SetTexture("_ARM",Resources.Load<Texture2D>(key+"ARM"));
            m.SetTexture("_Normal",Resources.Load<Texture2D>(key+"Normal"));
            if(id=="fern_02"){
                m.EnableKeyword("FROND");
                m.SetTexture("_Mask",Resources.Load<Texture2D>(key+"Mask"));
                m.SetInt("_Cull",0);
            }
            mats[id]=m;
        }
        Vector3 p=Relief.Ground(new Vector3(x,0,z));
        var pivot=new GameObject(id+" site").transform;
        pivot.SetParent(transform,false);
        pivot.position=p+Vector3.up*lift;
        var part=Instantiate(root,pivot,false);
        var r=part.GetComponentInChildren<MeshRenderer>();
        r.sharedMaterial=mats[id];
        var b=r.bounds;
        if(block){
            pivot.gameObject.layer=8;
            var col=pivot.gameObject.AddComponent<BoxCollider>();
            col.size=Vector3.Scale(b.size,new Vector3(.88f,.97f,.85f));
            col.center=b.center-pivot.position;
        }
        pivot.rotation=Quaternion.FromToRotation(Vector3.up,Relief.Normal(p))*Quaternion.Euler(0,yaw,0);
        pivot.localScale=Vector3.one*scale;
        var group=pivot.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.014f,new Renderer[]{r})});group.RecalculateBounds();
    }
    void Workshop(float x,float z){
        Place("wooden_crate_02",x,z,87);
        Place("metal_toolbox",x+.12f,z,12,1,.46f,false);
        Place("old_tyre",x-.96f,z,33,1.17f);
        Place("old_tyre",x-1.23f,z+.1f,21,1.12f);
        Place("barrel_03",x+1.02f,z+.19f,54);
    }
    void Waste(float x,float z){
        Place("metal_trash_can",x,z,14);
        Place("trashbag",x-.68f,z-.16f,-35,.89f);
        Place("trashbag",x+.42f,z-.27f,132,.77f);
    }
    void Start(){
        Vector2 school = ValleySchool.Site;
        for (int i = 0; i < 7; i++)
            Place("fern_02", school.x + 6.1f + i * .68f, school.y + 4.5f - (i % 3) * .81f,
                  i * 71, .8f + (i % 3) * .22f, 0, false);
        Place("dead_tree_trunk", school.x + 14.8f, school.y + 4.4f, 26, .9f);
        Waste(school.x - 9.7f, school.y + 6.4f);
        foreach(var t in FindObjectsByType<Transform>()){
            if(t.name!="Enterable 旧民居"||WorldPlan.IsSand(t.position))continue;
            for(int j=0;j<7;j++){
                var q=t.TransformPoint((j%2==0?1:-1)*(1.47f+j*.397f),0,-3.86f-.19f*Mathf.Cos(j*11+t.position.x));
                Place("fern_02",q.x,q.z,j*137,.72f+.29f*Mathf.Sin(q.x*4),-.041f,false);
            }
        }
        Workshop(-49.36f,6.03f);Workshop(32.4f,6.18f);
        Waste(-62.51f,6.5f);Waste(63,14.1f);Waste(103,-11.42f);
        Place("wooden_crate_02",-66,6.42f,88);
        Place("wooden_crate_02",-66.19f,6.46f,95,.82f,.46f);
        Place("barrel_03",-65.02f,6.41f,19);
        Place("barrel_03",-70.79f,6.44f,72);
        foreach(int x in new[]{-74,-46,55,79,103,118,279,296,563,733,947})
        {
            int side=x%2==0?1:-1;
            var p=Relief.Ground(new Vector3(x,0,side*6.34f));
            if(Relief.Water(p)||WorldPlan.Distance(new Vector2(p.x,p.z))<5.8f || Physics.CheckSphere(p+Vector3.up*.6f,1,1<<8))continue;
            Place("concrete_road_barrier",x,p.z,R(-14,14));
            Place("trashbag",x+1.1f,p.z+side*.2f,76,.77f);
        }
        // Scatter along actual road polylines, including off-axis branches.
        for(int n=0;n<42;n++){
            float x=R(278,315),z=R(7,20);
            Vector3 p=Relief.Ground(new Vector3(x,0,z));
            if(WorldPlan.Distance(new Vector2(x,z))>6 && !Physics.CheckSphere(p+Vector3.up*.31f,.38f,1<<8))Place("fern_02",x,z,R(0,360),R(.8f,1.6f),-.026f,false);
        }
        int count=0;
        foreach(var road in WorldPlan.Roads){
            for(int i=1;i<road.Length;i++){
                Vector2 a=road[i-1],d=road[i]-a;
                float length=d.magnitude;
                if(length<.1f)continue;
                d/=length;
                for(float at=R(0,31);at<length;at+=R(21,46)){
                    var q=a+d*at+new Vector2(d.y,-d.x)*R(7.6f,17f)*(rng.Next(2)==0?1:-1);
                    if(q.x<95 && q.x> -100 && Mathf.Abs(q.y)<50 || q.x>404 && q.x<504 && Mathf.Abs(q.y)<65)continue;
                    var p=Relief.Ground(new Vector3(q.x,0,q.y));
                    if(Relief.Water(p)||Relief.Normal(p).y<.91f||WorldPlan.Distance(q)<7 || Physics.CheckSphere(p+Vector3.up*.52f,1.55f,1<<8))continue;
                    float angle=R(0,360);
                    bool woods=!WorldPlan.IsSand(p) && (p.x<610||p.z>185);
                    if(woods && rng.Next(3)!=0){
                        Place("fern_02",p.x+.72f,p.z-.36f,angle,R(.72f,1.68f),-.024f,false);
                        if(rng.Next(2)==0)Place("tree_stump_02",p.x,p.z,angle,R(.63f,1.28f),-.07f);
                        else Place("dead_tree_trunk",p.x,p.z,angle,R(.77f,1.18f),-.044f);
                    }else Place("rock_07",p.x,p.z,angle,R(1.62f,4.11f),-.087f);
                    count++;
                }
            }
        }
        Debug.Log("Haven assets "+assets.Count+" verge groups "+count);
    }
    void OnDestroy(){foreach(var m in mats.Values)Destroy(m);}
}

