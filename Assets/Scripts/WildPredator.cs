using UnityEngine;
using System.Collections.Generic;

public sealed class WildPredator : MonoBehaviour
{
    readonly List<Transform> legs=new List<Transform>();
    static readonly Dictionary<string, Material> palette=new Dictionary<string, Material>();
    Transform head,model;
    bool bear;
    Combat.Enemy actor;
    int rushFrame;
    float leap;
    Quaternion headRest;
    float phase;
    Vector3 previous;

    public void Setup(Combat.Enemy enemy)
    {
        actor=enemy;
        bear=actor.breed==Combat.Breed.Behemoth || actor.breed==Combat.Breed.Bear;
        model=Instantiate(Resources.Load<GameObject>(bear?"Models/MangeBear":"Models/Sickle"),transform,false).transform;
        model.localRotation=Quaternion.Euler(0,180,0);
        foreach(var node in model.GetComponentsInChildren<Transform>())
        {
            if(node.name.StartsWith("Bite")) head=node;
            if(node.name.StartsWith("Stride")) legs.Add(node);
        }
        foreach(var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                string key=mats[i].name;
                if(!palette.TryGetValue(key,out var mat))
                {
                    mat=new Material(Shader.Find("Standard"));
                    if(ColorUtility.TryParseHtmlString("#"+key,out var c)) mat.color=c;
                    mat.SetFloat("_Glossiness",bear?.13f:.44f);
                    if(key=="ff4714"){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",Color.red*2.1f);}
                    palette[key]=mat;
                }
                mats[i]=mat;
            }
            renderer.sharedMaterials=mats;
        }
        if(head)headRest=head.localRotation;
        previous=transform.position;
    }

    public void Pose(float elapsed,float rush)
    {
        leap=rush;
        rushFrame=Time.frameCount;
    }

    void LateUpdate()
    {
        if(actor==null || actor.died>=0 || actor.submerged || Time.deltaTime<=0)return;
        float rush=rushFrame==Time.frameCount?leap:0;
        float moved=Vector3.Distance(previous,transform.position);
        previous=transform.position;
        phase+=moved*(bear?2.9f:5.7f);
        actor.AttackPose(out float coil,out float bite);
        float recoil=Mathf.Clamp01(1-(Time.time-actor.stagger)/.35f);
        float swipe=bear && actor.rushEnd<Time.time?actor.swingSide:0;
        float breach=actor.breed==Combat.Breed.Burrower?Mathf.Clamp01((actor.stunUntil-Time.time-1.32f)/.68f):0;
        float gait=Mathf.Min(1,moved/Mathf.Max(.001f,Time.deltaTime)/2);
        model.localPosition=Vector3.up*(Mathf.Abs(Mathf.Sin(phase))*.062f*gait+(bear?0:rush*.52f)
            +coil*(bear?.092f:-.065f)+bite*(bear?.035f:.23f)+.46f*breach)
            +Vector3.forward*(-coil*.12f+bite*(bear?.28f:.32f)-.08f*recoil);
        model.localRotation=Quaternion.Euler(coil*(bear?-12:9)+bite*(bear?8:-13)-recoil*10,
            180+swipe*(coil*14-bite*20),swipe*(coil*6-bite*7));
        if(head) head.localRotation=Quaternion.Euler(5*Mathf.Sin(Time.time*4)+coil*21-bite*31+recoil*14,
            swipe*(bite*12-coil*14),recoil*11)*headRest;
        for(int i=0;i<legs.Count;i++)
        {
            float a=phase+(bear?(i==0||i==3?0:Mathf.PI):i*Mathf.PI);
            float side=legs[i].localPosition.x>=0?1:-1;
            bool front=legs[i].localPosition.z<0;
            float reach=front?(bear?(side==swipe?1:.23f):1):-.23f;
            legs[i].localRotation=Quaternion.Euler(Mathf.Sin(a)*32*gait+reach*(coil*33+bite*57),
                reach*side*(coil*18-bite*21),side*(Mathf.Max(0,Mathf.Cos(a))*gait*16+reach*coil*22));
        }
    }
}
