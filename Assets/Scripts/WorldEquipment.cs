using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    [Serializable]
    public sealed class EquipmentItem
    {
        public int id,item,upgrade,quality,power,guard,life,gem,forge;
    }

    enum GearSlot { MainHand,Offhand,Head,Chest,Legs,Hands,Feet,Neck,Ring1,Ring2,Charm1,Charm2 }
    const int GearSlotCount=12;
    static readonly string[] SlotNames={"主手","副手","头盔","胸甲","护腿","手套","鞋子","项链","戒指一","戒指二","饰品一","饰品二"};

    struct EquipmentStats
    {
        public int attack,defense,health,gather;
        public float speed;
    }

    sealed class GearSpec
    {
        public readonly ItemId item;
        public readonly GearSlot slot;
        public readonly bool advanced,treasureOnly;
        public readonly EquipmentStats stats;
        public readonly RecipeCost cost;
        public GearSpec(ItemId item,GearSlot slot,bool advanced,RecipeCost cost,int attack=0,int defense=0,int health=0,float speed=0,int gather=0,bool treasureOnly=false)
        {
            this.item=item;this.slot=slot;this.advanced=advanced;this.treasureOnly=treasureOnly;this.cost=cost;
            stats=new EquipmentStats{attack=attack,defense=defense,health=health,speed=speed,gather=gather};
        }
    }

    static readonly GearSpec[] GearCatalog =
    {
        new GearSpec(ItemId.WoodShield,GearSlot.Offhand,false,new RecipeCost(wood:5,stone:2),defense:2),
        new GearSpec(ItemId.IronShield,GearSlot.Offhand,true,new RecipeCost(wood:3,iron:5),defense:5),
        new GearSpec(ItemId.LeatherHelmet,GearSlot.Head,false,new RecipeCost(wood:3,stone:2),defense:1,health:5),
        new GearSpec(ItemId.IronHelmet,GearSlot.Head,true,new RecipeCost(iron:4,copper:2),defense:3,health:10),
        new GearSpec(ItemId.Armor,GearSlot.Chest,false,new RecipeCost(stone:5),defense:2),
        new GearSpec(ItemId.IronArmor,GearSlot.Chest,true,new RecipeCost(iron:6,copper:3),defense:6,health:10),
        new GearSpec(ItemId.LeatherLegs,GearSlot.Legs,false,new RecipeCost(wood:3,stone:3),defense:1),
        new GearSpec(ItemId.IronLegs,GearSlot.Legs,true,new RecipeCost(iron:5),defense:3),
        new GearSpec(ItemId.LeatherGloves,GearSlot.Hands,false,new RecipeCost(wood:3,herbs:2),attack:1),
        new GearSpec(ItemId.IronGloves,GearSlot.Hands,true,new RecipeCost(iron:3,copper:2),attack:3,defense:1),
        new GearSpec(ItemId.LeatherBoots,GearSlot.Feet,false,new RecipeCost(wood:3,herbs:2),speed:.35f),
        new GearSpec(ItemId.IronBoots,GearSlot.Feet,true,new RecipeCost(iron:4,copper:2),defense:1,speed:.65f),
        new GearSpec(ItemId.BoneNecklace,GearSlot.Neck,false,new RecipeCost(wood:2,stone:3),health:10),
        new GearSpec(ItemId.CrystalNecklace,GearSlot.Neck,true,new RecipeCost(copper:4,iron:2),health:20),
        new GearSpec(ItemId.CopperRing,GearSlot.Ring1,false,new RecipeCost(copper:3,stone:2),attack:2),
        new GearSpec(ItemId.IronRing,GearSlot.Ring1,true,new RecipeCost(iron:4),attack:4),
        new GearSpec(ItemId.Charm,GearSlot.Charm1,false,new RecipeCost(wood:5,herbs:3),gather:1),
        new GearSpec(ItemId.GuardianCharm,GearSlot.Charm1,true,new RecipeCost(copper:3,iron:3),attack:3,defense:2,gather:1),
        new GearSpec(ItemId.DawnBand,GearSlot.Ring1,true,default,attack:3,health:8,treasureOnly:true),
        new GearSpec(ItemId.ThornGuard,GearSlot.Offhand,true,default,attack:3,defense:5,treasureOnly:true),
        new GearSpec(ItemId.TideBoots,GearSlot.Feet,true,default,speed:.9f,defense:2,treasureOnly:true),
        new GearSpec(ItemId.AmberCharm,GearSlot.Charm1,true,default,gather:2,health:12,treasureOnly:true),
        new GearSpec(ItemId.FrostCrown,GearSlot.Head,true,default,defense:6,health:35,treasureOnly:true),
        new GearSpec(ItemId.EmberGrips,GearSlot.Hands,true,default,attack:10,speed:.35f,treasureOnly:true),
        new GearSpec(ItemId.AbyssMail,GearSlot.Chest,true,default,attack:6,defense:9,health:30,treasureOnly:true)
    };

    GearSlot equipmentSelection;
    int equipmentPage;
    int selectedWeaponIndex;

    GearSpec FindGear(ItemId item)
    {
        foreach(var spec in GearCatalog)if(spec.item==item)return spec;
        return null;
    }

    bool IsGear(ItemId item)=>FindGear(item)!=null;

    bool FitsSlot(GearSpec spec,GearSlot slot)
    {
        if(spec==null||slot==GearSlot.MainHand)return false;
        return spec.slot==slot || (spec.slot==GearSlot.Ring1&&slot==GearSlot.Ring2) ||
            (spec.slot==GearSlot.Charm1&&slot==GearSlot.Charm2);
    }

    void EnsureEquipmentStorage()
    {
        if(data.gear==null)data.gear=new List<EquipmentItem>();
        if(data.gearSlots==null)data.gearSlots=new int[GearSlotCount];
        else if(data.gearSlots.Length!=GearSlotCount)Array.Resize(ref data.gearSlots,GearSlotCount);
        if(data.nextGearId<1)data.nextGearId=1;
    }

    void NormalizeEquipment()
    {
        EnsureEquipmentStorage();
        if(data.equipmentVersion==0)
        {
            data.weapon=Mathf.Clamp(data.weapon,0,weapons.Length-1);
            data.unlockedWeapons|=1<<data.weapon;
            if(data.armor>0)
            {
                var item=CreateGear(ItemId.Armor);
                item.upgrade=data.armor-1;data.gearSlots[(int)GearSlot.Chest]=item.id;
            }
            if(data.accessory>0)
            {
                var item=CreateGear(ItemId.Charm);
                item.upgrade=data.accessory-1;data.gearSlots[(int)GearSlot.Charm1]=item.id;
            }
            data.equipmentVersion=1;
        }
        data.unlockedWeapons|=1;
        if(data.weapon< -1||data.weapon>=weapons.Length)data.weapon=-1;
        if(data.weapon>=0)data.unlockedWeapons|=1<<data.weapon;
        var ids=new HashSet<int>();
        foreach(var item in data.gear)if(item!=null&&item.id>=data.nextGearId)data.nextGearId=item.id+1;
        for(int i=1;i<GearSlotCount;i++)
        {
            var item=GearById(data.gearSlots[i]);
            if(item==null||!FitsSlot(FindGear((ItemId)item.item),(GearSlot)i)||!ids.Add(item.id))data.gearSlots[i]=0;
        }
    }

    EquipmentItem CreateGear(ItemId item)
    {
        if(!IsGear(item))throw new ArgumentException("Unknown equipment "+item);
        EnsureEquipmentStorage();
        var gear=new EquipmentItem{id=data.nextGearId++,item=(int)item};
        if(Application.isPlaying)RollGear(gear);
        data.gear.Add(gear);
        return gear;
    }

    EquipmentItem GearById(int id)
    {
        if(id<=0||data.gear==null)return null;
        foreach(var item in data.gear)if(item!=null&&item.id==id)return item;
        return null;
    }

    EquipmentItem EquippedGear(GearSlot slot)
    {
        return data.gearSlots!=null&&(int)slot<data.gearSlots.Length?GearById(data.gearSlots[(int)slot]):null;
    }

    int GearCount(ItemId id)
    {
        int count=0;
        if(data.gear!=null)foreach(var item in data.gear)if(item!=null&&item.item==(int)id)count++;
        return count;
    }

    int EquippedGearCount(ItemId id)
    {
        int count=0;
        if(data.gearSlots!=null)for(int i=1;i<Math.Min(GearSlotCount,data.gearSlots.Length);i++)
        {
            var gear=GearById(data.gearSlots[i]);
            if(gear!=null&&gear.item==(int)id)count++;
        }
        return count;
    }

    GearSlot DefaultSlot(GearSpec spec)
    {
        if(spec.slot==GearSlot.Ring1 && EquippedGear(GearSlot.Ring1)!=null && EquippedGear(GearSlot.Ring2)==null)return GearSlot.Ring2;
        if(spec.slot==GearSlot.Charm1 && EquippedGear(GearSlot.Charm1)!=null && EquippedGear(GearSlot.Charm2)==null)return GearSlot.Charm2;
        return spec.slot;
    }

    bool WearGear(int id,GearSlot slot)
    {
        EnsureEquipmentStorage();
        var item=GearById(id);
        if(item==null||!FitsSlot(FindGear((ItemId)item.item),slot))return false;
        for(int i=1;i<GearSlotCount;i++)if(data.gearSlots[i]==id)data.gearSlots[i]=0;
        data.gearSlots[(int)slot]=id;
        health=Mathf.Min(health,MaxHealth());
        RefreshRelics();
        Tell("已穿戴 "+FindItem((ItemId)item.item).name);
        Save();
        return true;
    }

    void UnequipSlot(GearSlot slot)
    {
        EnsureEquipmentStorage();
        if(slot==GearSlot.MainHand)
        {
            if(data.weapon>=0)data.unlockedWeapons|=1<<data.weapon;
            data.weapon=-1;
        }
        else data.gearSlots[(int)slot]=0;
        health=Mathf.Min(health,MaxHealth());
        RefreshRelics();
        Tell("已卸下 "+SlotNames[(int)slot]);
        Save();
    }

    bool CraftGear(ItemId item,GearSlot slot)
    {
        GearSpec spec=FindGear(item);
        if(!FitsSlot(spec,slot)||spec.treasureOnly||!TrySpend(spec.cost))return false;
        var gear=CreateGear(item);
        WearGear(gear.id,slot);
        return true;
    }

    void CraftLegacyGear(ItemId item)
    {
        GearSpec spec=FindGear(item);
        EquipmentItem gear=EquippedGear(spec.slot);
        if(gear==null||gear.item!=(int)item)
        {
            gear=null;
            if(data.gear!=null)foreach(var candidate in data.gear)
                if(candidate!=null&&candidate.item==(int)item){gear=candidate;break;}
        }
        if(gear==null){CraftGear(item,DefaultSlot(spec));return;}
        if(!TrySpend(spec.cost))return;
        gear.upgrade++;
        Tell(FindItem(item).name+" 强化 +"+gear.upgrade);
        Save();
    }

    EquipmentStats GearAttributes(EquipmentItem item)
    {
        GearSpec spec=FindGear((ItemId)item.item);
        if(spec==null)return new EquipmentStats();
        var stats=spec.stats;
        if(spec.item==ItemId.Armor)stats.defense+=item.upgrade*2;
        if(spec.item==ItemId.Charm)stats.gather+=item.upgrade;
        stats.attack+=item.power+item.gem+item.forge;
        stats.health+=item.life;
        stats.defense+=item.guard;
        return stats;
    }

    EquipmentStats TotalEquipmentStats()
    {
        var total=new EquipmentStats();
        int advanced=0;
        for(int i=1;i<GearSlotCount;i++)
        {
            var item=EquippedGear((GearSlot)i);
            if(item==null)continue;
            if(FindGear((ItemId)item.item).advanced)advanced++;
            var stats=GearAttributes(item);
            total.attack+=stats.attack;total.defense+=stats.defense;total.health+=stats.health;
            total.speed+=stats.speed;total.gather+=stats.gather;
        }
        if(advanced>=3)total.attack+=5;
        if(advanced>=5)total.defense+=4;
        return total;
    }

    int MaxHealth()=>CharacterHealth()+TotalEquipmentStats().health;
    float MoveSpeed()=> (J.riding?2:0)+CharacterSpeed()+TotalEquipmentStats().speed;
    int WeaponDamage()=>data.weapon==4?35:data.weapon==2?24:data.weapon==1?16:data.weapon==3?13:data.weapon==0?12:4;
    string EquippedWeaponName()=>data.weapon>=0&&data.weapon<weapons.Length?weapons[data.weapon]:"空手";

    string AttributesText(EquipmentStats stats)
    {
        var parts=new List<string>();
        if(stats.attack>0)parts.Add("攻+"+stats.attack);
        if(stats.defense>0)parts.Add("防+"+stats.defense);
        if(stats.health>0)parts.Add("生+"+stats.health);
        if(stats.speed>0)parts.Add("速+"+stats.speed.ToString("0.##"));
        if(stats.gather>0)parts.Add("采+"+stats.gather);
        return string.Join("  ",parts);
    }

    void OpenEquipment(ItemId item=ItemId.Sword)
    {
        CancelMovement();
        panel="装备";
        GearSpec spec=FindGear(item);
        equipmentSelection=spec==null?GearSlot.MainHand:DefaultSlot(spec);
        selectedWeaponIndex=FindItem(item).category==ItemCategory.Weapons?((int)item-(int)ItemId.Sword):Mathf.Max(0,data.weapon);
        equipmentPage=0;
    }

    string SlotItemName(GearSlot slot)
    {
        if(slot==GearSlot.MainHand)return EquippedWeaponName();
        var item=EquippedGear(slot);
        return item==null?"未穿戴":FindItem((ItemId)item.item).name+(item.upgrade>0?" +"+item.upgrade:"");
    }

    void DrawEquipment()
    {
        PrepareInventoryStyles();
        Fill(new Rect(0,248,720,1032),new Color(0,0,0,.35f));
        Fill(new Rect(20,264,680,980),PanelColor);
        GUI.Label(new Rect(42,274,310,60),"角色装备",inventoryTitle);
        if(InventoryButton(new Rect(416,280,125,52),"背包",false)){OpenInventory();return;}
        if(InventoryButton(new Rect(550,280,126,52),"关闭",false)){CloseInventory();return;}
        var total=TotalEquipmentStats();
        GUI.Label(new Rect(44,335,635,60),"攻击 "+TotalAttack()+"   防御 "+TotalDefense()+"   生命 "+MaxHealth()+"\n移动 "+MoveSpeed().ToString("0.##")+"   木材产量 +"+total.gather,inventorySmall);
        for(int i=0;i<GearSlotCount;i++)
        {
            var slot=(GearSlot)i;
            Rect card=new Rect(42+(i%3)*214,405+(i/3)*80,205,72);
            bool active=slot==equipmentSelection;
            Fill(card,active?SelectedColor:CardColor);
            if(active)Fill(new Rect(card.x,card.y,4,card.height),AccentColor);
            var equipped=EquippedGear(slot);
            if(equipped!=null) DrawItemIcon(new Rect(card.x+7,card.y+9,54,54),(ItemId)equipped.item);
            else if(slot==GearSlot.MainHand && data.weapon>=0)
                DrawItemIcon(new Rect(card.x+7,card.y+9,54,54),(ItemId)((int)ItemId.Sword+data.weapon));
            GUI.Label(new Rect(card.x+64,card.y+2,139,30),SlotNames[i],inventorySmall);
            inventorySmall.normal.textColor=SlotItemName(slot)=="未穿戴"?MutedColor:AccentColor;
            GUI.Label(new Rect(card.x+64,card.y+32,139,38),SlotItemName(slot),inventorySmall);
            inventorySmall.normal.textColor=TextColor;
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){equipmentSelection=slot;equipmentPage=0;}
        }
        Fill(new Rect(42,735,636,480),CardColor);
        GUI.Label(new Rect(58,741,390,45),SlotNames[(int)equipmentSelection]+"装备",inventoryTitle);
        if(InventoryButton(new Rect(505,743,155,46),"卸下",false))UnequipSlot(equipmentSelection);
        if(equipmentSelection==GearSlot.MainHand)DrawMainHandChoices();
        else DrawGearChoices();
    }

    void DrawMainHandChoices()
    {
        for(int i=0;i<weapons.Length;i++)
        {
            var item=FindItem((ItemId)((int)ItemId.Sword+i));
            Rect rect=new Rect(58+(i%2)*307,799+(i/2)*63,297,55);
            DrawItemIcon(new Rect(rect.x,rect.y+2,51,51),item.id);
            rect.xMin+=55;
            if(InventoryButton(rect,item.name+" "+ItemStatus(item),selectedWeaponIndex==i))selectedWeaponIndex=i;
        }
        var selected=FindItem((ItemId)((int)ItemId.Sword+selectedWeaponIndex));
        GUI.Label(new Rect(58,1000,594,58),selected.description,inventorySmall);
        if(InventoryButton(new Rect(58,1064,594,65),ActionLabel(selected),true))ApplyItem(selected);
        GUI.Label(new Rect(58,1145,594,48),messageTime>0?message:"选择武器进行穿戴",inventorySmall);
    }

    void DrawGearChoices()
    {
        var candidates=new List<EquipmentItem>();
        if(data.gear!=null)foreach(var item in data.gear)
            if(item!=null&&FitsSlot(FindGear((ItemId)item.item),equipmentSelection))candidates.Add(item);
        candidates.Sort((a,b)=>a.id.CompareTo(b.id));
        int pages=Mathf.Max(1,Mathf.CeilToInt(candidates.Count/3f));
        equipmentPage=Mathf.Clamp(equipmentPage,0,pages-1);
        for(int i=0;i<3;i++)
        {
            int index=equipmentPage*3+i;
            if(index>=candidates.Count)break;
            var item=candidates[index];
            bool worn=EquippedGear(equipmentSelection)==item;
            Rect row=new Rect(58,800+i*58,594,52);
            Fill(row,worn?SelectedColor:PanelColor);
            Fill(new Rect(row.x,row.y,5,row.height),QualityColors[item.quality]);
            DrawItemIcon(new Rect(row.x+4,row.y+3,46,46),(ItemId)item.item);
            GUI.Label(new Rect(row.x+54,row.y,364,52),FindItem((ItemId)item.item).name+(item.upgrade>0?" +"+item.upgrade:"")+"  "+AttributesText(GearAttributes(item)),inventorySmall);
            if(InventoryButton(new Rect(row.x+423,row.y+3,167,46),worn?"已穿戴":"穿戴",worn))WearGear(item.id,equipmentSelection);
        }
        if(candidates.Count==0)GUI.Label(new Rect(58,805,594,65),"背包暂无此部位装备",inventoryText);
        if(pages>1)
        {
            if(InventoryButton(new Rect(58,978,120,40),"上一页",false)&&equipmentPage>0)equipmentPage--;
            GUI.Label(new Rect(260,978,200,40),(equipmentPage+1)+"/"+pages,inventoryCenter);
            if(InventoryButton(new Rect(532,978,120,40),"下一页",false)&&equipmentPage<pages-1)equipmentPage++;
        }
        int column=0;
        foreach(var spec in GearCatalog)
        {
            if(spec.treasureOnly||!FitsSlot(spec,equipmentSelection))continue;
            Rect rect=new Rect(58+column*303,1030,294,92);
            Fill(rect,CanAfford(spec.cost)?SelectedColor:PanelColor);
            DrawItemIcon(new Rect(rect.x+10,rect.y+3,40,40),spec.item);
            GUI.Label(new Rect(rect.x+53,rect.y+2,238,40),"制作 "+FindItem(spec.item).name,inventoryCenter);
            DrawIngredients(rect.x+12,rect.y+50,spec.cost);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))CraftGear(spec.item,equipmentSelection);
            column++;
        }
        GUI.Label(new Rect(58,1140,594,55),messageTime>0?message:"制作后穿戴，旧装备保留在背包",inventorySmall);
    }

    ItemId RollEquipmentDrop(int region,bool boss)
    {
        bool advanced=region!=0&&region!=4&&(boss||lootRandom.NextDouble()<.35);
        var candidates=new List<ItemId>();
        foreach(var spec in GearCatalog)if(!spec.treasureOnly&&spec.advanced==advanced)candidates.Add(spec.item);
        return candidates[lootRandom.Next(candidates.Count)];
    }
}
