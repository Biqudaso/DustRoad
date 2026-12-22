using UnityEngine;

public partial class RoadTrade
{
    // 1–3 are equipment, 4–5 are pockets, 6 is a single heavy sling.
    // An equipped item belongs to hand only, never to two containers.
    readonly BoxCollider[] pockets=new BoxCollider[3];
    int heldSlot;
    public bool HasKnife {get;private set;}
    public bool HasGun {get;private set;}
    public int Selected => hand?4+heldSlot:game.weapon=="步枪"?7:game.weapon=="霰弹枪"?8:game.weapon=="枪"?3:game.weapon=="刀"?2:1;
    public float PackKg
    {
        get
        {
            float kg=HandKg;
            foreach(var item in pockets)if(item)kg+=Weight(item);
            return kg;
        }
    }
    public void RestoreEquipment(bool knife,bool gun)
    {
        HasKnife=knife || game.weapon=="刀";
        HasGun=gun || game.weapon=="枪";
    }
    public string LabelFor(int slot)
    {
        if(slot==1)return "徒手";
        if(slot==2)return HasKnife?"刀":"刀 · 未购";
        if(slot==3)return HasGun?"手枪":"手枪 · 未购";
        if(slot==7)return game.hasRifle?"步枪":"步枪 · 未购";
        if(slot==8)return game.hasScatter?"霰弹枪":"霰弹 · 未购";
        var obj=slot==Selected?hand:pockets[slot-4];
        return obj?obj.name:slot==6?"重物":"小件";
    }
    bool Available(int slot)
    {
        if((game.driving||game.inside)&&slot!=1&&slot!=3&&slot!=7&&slot!=8)return false;
        if(slot==1 || slot==Selected)return true;
        if(slot==2)return HasKnife;
        if(slot==3)return HasGun;
        if(slot==7)return game.hasRifle;
        if(slot==8)return game.hasScatter;
        return pockets[slot-4]!=null;
    }
    int SpaceFor(BoxCollider item)
    {
        bool heavy=Weight(item)>2;
        for(int i=heavy?2:0;i<(heavy?3:2);i++)
            if(!pockets[i] && (!hand || heldSlot!=i))return i;
        game.Notice(heavy?"重物带已占用，先装车或放下重物":"两个小件槽已满，先装车或放下物品");
        return -1;
    }
    void Stow()
    {
        if(!hand)return;
        pockets[heldSlot]=hand;
        hand.gameObject.SetActive(false);
        hand=null;
        HoldAngle=0;
    }
    public void SelectSlot(int slot)
    {
        if(slot<1 || slot>8 || slot==Selected || game.HoldingNozzle)return;
        if((game.driving||game.inside)&&slot!=1&&slot!=3&&slot!=7&&slot!=8)return;
        if(!Available(slot)){game.Notice(slot<=3||slot>=7?"前往枪械店购买武器":"这个槽位是空的");return;}
        Stow();
        if(slot>=7)game.weapon=slot==7?"步枪":"霰弹枪";
        else if(slot<=3)game.weapon=slot==3?"枪":slot==2?"刀":"";
        else
        {
            heldSlot=slot-4;
            hand=pockets[heldSlot];
            pockets[heldSlot]=null;
            hand.gameObject.SetActive(true);
        }
    }
    public bool InShop(Vector3 p)=>Near(p,arms,4)||Near(p,mods,4)||Near(p,new Vector3(-60,0,5),3.8f);
    public void ReadSlots()
    {
        if(game.HoldingNozzle)return;
        float wheel=Input.mouseScrollDelta.y;
        if(Input.GetKeyDown(KeyCode.Tab) || Mathf.Abs(wheel)>.01f)
        {
            int direction=wheel>0?-1:1;
            for(int i=1;i<=8;i++)
            {
                int slot=1+(Selected-1+direction*i+8)%8;
                if(Available(slot)){SelectSlot(slot);break;}
            }
        }
        if(counterId!=0)return;
        for(int slot=1;slot<=8;slot++)
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+slot)))SelectSlot(slot);
    }
}
