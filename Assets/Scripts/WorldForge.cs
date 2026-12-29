using UnityEngine;

public partial class WorldGame
{
    static readonly string[] Qualities={"普通","优秀","稀有","史诗","传说","神话"};
    static readonly Color[] QualityColors={Color.white,Color.green,new Color(.25f,.65f,1),new Color(.8f,.4f,1),new Color(1,.6f,.12f),Color.red};
    void RollGear(EquipmentItem item)
    {
        int n=Random.Range(0,1000);
        int q=item.quality=n<10?5:n<50?4:n<150?3:n<350?2:n<650?1:0;
        int start=Random.Range(0,3);
        for(int i=0;i<Mathf.Min(q,3);i++)
        {
            int value=Random.Range(1,q+1);
            switch((start+i)%3){
                case 0:item.power=value;break;
                case 1:item.guard=value;break;
                case 2:item.life=value*5;break;
            }
        }
    }
    int Score(EquipmentItem g)
    {
        if(g==null)return 0;
        var a=GearAttributes(g);
        return a.attack*5+a.defense*4+a.health+a.gather*6+(int)(a.speed*20)+g.quality;
    }
    void BestGear()
    {
        var slots=new int[GearSlotCount];
        for(int i=1;i<slots.Length;i++){
            EquipmentItem best=null;
            foreach(var g in data.gear)
                if(FitsSlot(FindGear((ItemId)g.item),(GearSlot)i)&&System.Array.IndexOf(slots,g.id)<0&&
                    (best==null||Score(g)>Score(best)))best=g;
            if(best!=null)slots[i]=best.id;
        }
        data.gearSlots=slots;health=Mathf.Min(health,MaxHealth());RefreshRelics();Save();
    }
    void ForgeMenu()
    {
        if(data.gear.Count==0){Note("暂无装备，可在制作中打造或击败怪物获取");return;}
        gearIndex=Mathf.Clamp(gearIndex,0,data.gear.Count-1);
        var g=data.gear[gearIndex];
        var id=(ItemId)g.item;
        bool worn=System.Array.IndexOf(data.gearSlots,g.id)>=0;
        int current=Score(EquippedGear(DefaultSlot(FindGear(id))));
        Fill(new Rect(39,358,6,72),QualityColors[g.quality]);
        Note(Qualities[g.quality]+" · "+FindItem(id).name+"  "+(gearIndex+1)+"/"+data.gear.Count+"  "+(worn?"已穿戴":"")+"\n战力 "+Score(g)+"  同槽 "+current+"  "+AttributesText(GearAttributes(g)));
        if(Option(0,0,"上一件"))gearIndex=(gearIndex+data.gear.Count-1)%data.gear.Count;
        if(Option(0,1,"下一件"))gearIndex=(gearIndex+1)%data.gear.Count;
        if(Option(1,0,"强化 +"+g.forge+" · 10 金")){
            if(CountBuilding(1)>0&&data.gold>=10&&g.forge<10){g.forge++;data.gold-=10;}
            else Tell("需要铁匠铺与 10 金币，最高 +10");
        }
        if(Option(1,1,g.gem>0?"冰晶已镶嵌":"镶嵌冰晶")){
            if(g.gem==0&&data.frostCrystal>0){data.frostCrystal--;g.gem=3;}else Tell("每件可镶嵌一颗冰晶");
        }
        if(Option(2,0,"一键穿戴"))BestGear();
        if(Option(2,1,"分解 · 返还石料")){
            if(worn)Tell("请先卸下装备");
            else if(confirmGear==g.id){data.stone+=2+g.quality;data.gear.Remove(g);confirmGear=0;Save();}
            else {confirmGear=g.id;Tell("再次点击确认分解，强化和冰晶会消失");}
        }
        GUI.Label(new Rect(50,737,612,300),"强化每级攻击 +1  ·  镶嵌攻击 +3\n进阶套装  3 件攻击 +5  /  5 件防御 +4\n传说以上必定附魔，神话每四连击恢复 10 生命",inventorySmall);
    }
    int confirmGear;
}
