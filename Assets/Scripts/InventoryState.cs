using UnityEngine;
using System.Collections.Generic;
public partial class RoadTrade
{
    bool restored;
    [System.Serializable] public struct Entry
    {
        public int type,location,slot;
        public Vector3 pos;
        public Quaternion rotation;
    }
    void ActivateBeacon()
    {
        BeaconOnline=true;
        var tower=GameObject.Find("Enterable 镜湖护林站");
        if(!tower)return;
        var beacon=tower.transform.Find("Beacon");
        beacon.gameObject.SetActive(true);
        var signal=beacon.gameObject.AddComponent<Light>();
        signal.color=new Color(1,.12f,.04f);
        signal.range=7;
        signal.intensity=3;
    }
    void RackItem(BoxCollider item,int slot)
    {
        item.transform.SetParent(game.car.GetComponent<VehicleMotion>().BodyFrame,false);
        item.transform.localPosition=new Vector3(slot%2==0?-1:1,slot>=6?2.02f:1.04f,-3.09f+(slot%6/2)*.81f);
        item.transform.localRotation=Quaternion.Euler(0,90,0);
        item.transform.localScale=Vector3.one*.81f;
    }
    public bool ConsumeCargo(int type)
    {
        if(type<0 || type>=Models.Length)return false;
        var items=trunk.ToArray();
        int k=System.Array.FindIndex(items,b=>b.name==GoodsNames[type]);
        if(k<0)return false;
        trunk.Clear();
        for(int i=items.Length-1;i>=0;i--)
        {
            if(i==k){values.Remove(items[i]);Destroy(items[i].gameObject);continue;}
            RackItem(items[i],Count);
            trunk.Push(items[i]);
        }
        return true;
    }
    public List<Entry> CaptureItems()
    {
        var result=new List<Entry>();
        void Add(BoxCollider item,int location)
        {
            result.Add(new Entry{type=System.Array.IndexOf(GoodsNames,item.name),location=location,slot=location==2?heldSlot:0,
                pos=item.transform.position,rotation=item.transform.rotation});
        }
        foreach(var item in goods) if(item)Add(item,0);
        var rack=trunk.ToArray();
        for(int i=rack.Length-1;i>=0;i--)Add(rack[i],1);
        for(int i=0;i<3;i++)if(pockets[i])Add(pockets[i],3+i);
        if(hand) Add(hand,2);
        return result;
    }
    public void RestoreItems(List<Entry> items,bool beacon)
    {
        restored=true;
        foreach(var item in values.Keys)if(item){item.gameObject.SetActive(false);Destroy(item.gameObject);}
        System.Array.Clear(pockets,0,3);
        goods.Clear();values.Clear();trunk.Clear();hand=null;
        foreach(var e in items)
        {
            var obj=game.Model(Models[e.type],e.pos);
            obj.name=GoodsNames[e.type];
            obj.transform.rotation=e.rotation;
            var item=obj.GetComponent<BoxCollider>();
            values[item]=prices[e.type];
            if(e.location==0){goods.Add(item);continue;}
            item.enabled=false;
            item.transform.Find("Contact shadow").gameObject.SetActive(false);
            if(e.location==2){heldSlot=Weight(item)>2?2:Mathf.Clamp(e.slot,0,1);hand=item;}
            else if(e.location>=3 && e.location<=5){pockets[e.location-3]=item;obj.SetActive(false);}
            else {RackItem(item,Count);trunk.Push(item);}
        }
        if(beacon)ActivateBeacon();
        rider.SetActive(game.passenger=="waiting");
    }
}
