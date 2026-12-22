using UnityEngine;
[System.Serializable]
public sealed class Loadout
{
    public int handgun=-1,rifle=-1,scatter=-1;
    public float bleeding;
    public int dressings=2;
    [System.NonSerialized] public float aim;
    string loading;
    float began,length,lastDry;
    bool clicked;
    public bool Reloading=>loading!=null;
    public float Progress=>Reloading?Mathf.Clamp01((Time.time-began)/length):0;
    public int Capacity(string item)=>item=="步枪"?24:item=="霰弹枪"?6:12;
    ref int Chamber(string item)
    {
        if(item=="步枪")return ref rifle;
        if(item=="霰弹枪")return ref scatter;
        return ref handgun;
    }
    public int Count(string item)=>Mathf.Max(0,Chamber(item));
    void Fill(RoadGame g)
    {
        ref int n=ref Chamber(g.weapon);
        n=Mathf.Max(n,0);
        int k=Mathf.Min(Capacity(g.weapon)-n,g.ammo);
        n+=k;g.ammo-=k;
    }
    public void Begin(RoadGame g)
    {
        if(!g.Armed || Reloading || g.Carrying || g.HoldingNozzle)return;
        if(Count(g.weapon)>=Capacity(g.weapon))return;
        if(g.ammo<=0){
            if(Time.time>lastDry){g.Notice("没有备用弹药");lastDry=Time.time+1.4f;}
            return;
        }
        began=Time.time;clicked=false;loading=g.weapon;
        length=loading=="步枪"?1.64f:loading=="枪"?1.24f:.55f;
        g.Sound.Play(Ambience.Sfx.Click,.45f,.72f);
    }
    public void Tick(RoadGame g,bool focus,bool manual)
    {
        bool free=g.Armed && !g.Carrying && !g.HoldingNozzle;
        if(!free || loading!=g.weapon)loading=null;
        if(free){
            if(Chamber(g.weapon)<0)Fill(g);
            if(manual)Begin(g);
            if(Reloading){
                if(!clicked && Progress>.61f){clicked=true;g.Sound.Play(Ambience.Sfx.Click,.47f,.91f);}
                if(Progress>=1){
                    if(loading=="霰弹枪"){
                        if(g.ammo>0 && scatter<6){scatter++;g.ammo--;}
                        if(scatter<6 && g.ammo>0){began=Time.time;clicked=false;}
                        else loading=null;
                    }else{Fill(g);loading=null;}
                    g.Sound.Play(Ambience.Sfx.Click,.58f,1.2f);
                }
            }
        }
        aim=Mathf.MoveTowards(aim,free && focus && !Reloading?1:0,Time.deltaTime*6.3f);
    }
    public bool Spend(RoadGame g)
    {
        if(loading=="霰弹枪" && scatter>0)loading=null;
        if(Reloading)return false;
        ref int n=ref Chamber(g.weapon);
        if(n<0)Fill(g);
        if(n==0){Begin(g);return false;}
        n--;
        return true;
    }
}
