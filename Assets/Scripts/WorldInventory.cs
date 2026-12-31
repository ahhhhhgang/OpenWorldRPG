using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    enum ItemCategory { All, Materials, Consumables, Weapons, Equipment, Accessories, Currency, Tools }
    enum ItemId { Wood, Stone, Herb, Fish, Gold, Sword, Spear, Hammer, Bow, IronSword, Armor, Charm, Copper, Iron, Potion, Axe, Pickaxe, Sickle, Rod, SlimeGel, WolfPelt, BoarMeat, Bone, GuardianShard, CrabShell, FrostCrystal, Venom, WoodShield, IronShield, LeatherHelmet, IronHelmet, IronArmor, LeatherLegs, IronLegs, LeatherGloves, IronGloves, LeatherBoots, IronBoots, BoneNecklace, CrystalNecklace, CopperRing, IronRing, GuardianCharm,
        DawnBand, ThornGuard, TideBoots, AmberCharm, FrostCrown, EmberGrips, AbyssMail }

    sealed class ItemDefinition
    {
        public readonly ItemId id;
        public readonly ItemCategory category;
        public readonly string name;

        public readonly Color color;
        public readonly string description;

        public ItemDefinition(ItemId id, ItemCategory category, string name, Color color, string description)
        {
            this.id=id; this.category=category; this.name=name;
            this.color=color; this.description=description;
        }
    }

    static readonly string[] CategoryNames = { "全部", "材料", "消耗品", "武器", "装备", "饰品", "货币", "工具" };
    static readonly ItemDefinition[] Items =
    {
        new ItemDefinition(ItemId.Wood,ItemCategory.Materials,"木材",new Color(.65f,.39f,.20f),"砍伐树木获得，可用于制作武器和饰品。"),
        new ItemDefinition(ItemId.Stone,ItemCategory.Materials,"矿石",new Color(.50f,.60f,.68f),"开采岩石获得，可用于制作武器和强化护甲。"),
        new ItemDefinition(ItemId.Herb,ItemCategory.Consumables,"药草",new Color(.36f,.69f,.29f),"采集草丛获得，可恢复生命，也可用于制作饰品。"),
        new ItemDefinition(ItemId.Fish,ItemCategory.Consumables,"鱼",new Color(.24f,.64f,.82f),"在水边捕捞获得，食用后恢复生命。"),
        new ItemDefinition(ItemId.Gold,ItemCategory.Currency,"金币",new Color(.88f,.67f,.25f),"击败怪物获得的货币，可用于后续交易。"),
        new ItemDefinition(ItemId.Sword,ItemCategory.Weapons,"短剑",new Color(.66f,.72f,.78f),"初始武器，攻守均衡。"),
        new ItemDefinition(ItemId.Spear,ItemCategory.Weapons,"长枪",new Color(.39f,.64f,.70f),"攻击距离较远，适合保持距离作战。"),
        new ItemDefinition(ItemId.Hammer,ItemCategory.Weapons,"战锤",new Color(.66f,.42f,.27f),"攻击速度较慢，单次伤害较高。"),
        new ItemDefinition(ItemId.Bow,ItemCategory.Weapons,"弓",new Color(.65f,.58f,.33f),"远程武器，可以攻击较远的敌人。"),
        new ItemDefinition(ItemId.IronSword,ItemCategory.Weapons,"铁剑",new Color(.71f,.78f,.84f),"用铁矿制作，攻击力高于初始武器。"),
        new ItemDefinition(ItemId.Armor,ItemCategory.Equipment,"护甲",new Color(.47f,.56f,.67f),"强化后减少受到的伤害，每级减少 2 点。"),
        new ItemDefinition(ItemId.Charm,ItemCategory.Accessories,"采集饰品",new Color(.62f,.44f,.73f),"强化后提高每次砍伐获得的木材数量。"),
        new ItemDefinition(ItemId.Copper,ItemCategory.Materials,"铜矿",new Color(.72f,.41f,.22f),"使用石质镐开采，可制作铜质工具。"),
        new ItemDefinition(ItemId.Iron,ItemCategory.Materials,"铁矿",new Color(.45f,.49f,.58f),"使用铜质镐开采，可制作铁质工具与铁剑。"),
        new ItemDefinition(ItemId.Potion,ItemCategory.Consumables,"治疗药剂",new Color(.65f,.29f,.39f),"使用后恢复 60 点生命，消耗一瓶。"),
        new ItemDefinition(ItemId.Axe,ItemCategory.Tools,"斧头",new Color(.63f,.43f,.27f),"用于砍伐树木，升级可提高速度与产量。"),
        new ItemDefinition(ItemId.Pickaxe,ItemCategory.Tools,"镐",new Color(.53f,.63f,.68f),"用于挖矿，石质可挖铜矿，铜质可挖铁矿。"),
        new ItemDefinition(ItemId.Sickle,ItemCategory.Tools,"镰刀",new Color(.46f,.66f,.37f),"用于采摘草丛，升级可提高速度与产量。"),
        new ItemDefinition(ItemId.Rod,ItemCategory.Tools,"鱼竿",new Color(.35f,.62f,.75f),"用于捕捞鱼群，升级可提高速度与产量。"),
        new ItemDefinition(ItemId.SlimeGel,ItemCategory.Materials,"凝胶",new Color(.48f,.78f,.28f),"史莱姆掉落的黏性材料。"),
        new ItemDefinition(ItemId.WolfPelt,ItemCategory.Materials,"狼皮",new Color(.56f,.58f,.65f),"击败野狼获得的兽皮。"),
        new ItemDefinition(ItemId.BoarMeat,ItemCategory.Consumables,"野猪肉",new Color(.75f,.38f,.30f),"食用后恢复25点生命。"),
        new ItemDefinition(ItemId.Bone,ItemCategory.Materials,"骨片",new Color(.91f,.85f,.69f),"骷髅掉落的骨质材料。"),
        new ItemDefinition(ItemId.GuardianShard,ItemCategory.Materials,"守卫碎片",new Color(.89f,.43f,.21f),"击败区域守卫获得的稀有材料。"),
        new ItemDefinition(ItemId.CrabShell,ItemCategory.Materials,"蟹壳",new Color(.88f,.35f,.22f),"海蟹掉落的坚硬外壳。"),
        new ItemDefinition(ItemId.FrostCrystal,ItemCategory.Materials,"冰晶",new Color(.58f,.87f,.98f),"雪狼掉落的冰元素材料。"),
        new ItemDefinition(ItemId.Venom,ItemCategory.Materials,"蝎毒",new Color(.56f,.35f,.68f),"沙蝎掉落的特殊材料。"),
        new ItemDefinition(ItemId.WoodShield,ItemCategory.Equipment,"木盾",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.IronShield,ItemCategory.Equipment,"铁盾",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.LeatherHelmet,ItemCategory.Equipment,"皮盔",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.IronHelmet,ItemCategory.Equipment,"铁盔",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.IronArmor,ItemCategory.Equipment,"铁胸甲",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.LeatherLegs,ItemCategory.Equipment,"皮护腿",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.IronLegs,ItemCategory.Equipment,"铁护腿",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.LeatherGloves,ItemCategory.Equipment,"皮手套",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.IronGloves,ItemCategory.Equipment,"铁手套",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.LeatherBoots,ItemCategory.Equipment,"皮靴",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.IronBoots,ItemCategory.Equipment,"铁靴",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.BoneNecklace,ItemCategory.Accessories,"骨项链",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.CrystalNecklace,ItemCategory.Accessories,"晶石项链",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.CopperRing,ItemCategory.Accessories,"铜戒指",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.IronRing,ItemCategory.Accessories,"铁戒指",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.GuardianCharm,ItemCategory.Accessories,"守卫饰品",new Color(.55f,.62f,.68f),"穿戴后提升角色属性。"),
        new ItemDefinition(ItemId.DawnBand,ItemCategory.Accessories,"晨露戒指",new Color(.87f,.51f,.16f),"草原宝箱专属装备。"),
        new ItemDefinition(ItemId.ThornGuard,ItemCategory.Equipment,"荆棘盾",new Color(.18f,.57f,.35f),"森林宝箱专属装备。"),
        new ItemDefinition(ItemId.TideBoots,ItemCategory.Equipment,"潮汐靴",new Color(.09f,.51f,.72f),"海岸宝箱专属装备。"),
        new ItemDefinition(ItemId.AmberCharm,ItemCategory.Accessories,"琥珀护符",new Color(.85f,.43f,.12f),"平原宝箱专属装备。"),
        new ItemDefinition(ItemId.FrostCrown,ItemCategory.Equipment,"霜冠",new Color(.25f,.62f,.86f),"雪地王冠宝箱专属装备。"),
        new ItemDefinition(ItemId.EmberGrips,ItemCategory.Equipment,"赤焰手套",new Color(.87f,.22f,.09f),"沙漠王冠宝箱专属装备。"),
        new ItemDefinition(ItemId.AbyssMail,ItemCategory.Equipment,"龙鳞甲",new Color(.37f,.29f,.71f),"海洋王冠宝箱专属装备。")
    };

    ItemCategory inventoryCategory;
    int inventoryPage;
    const int InventoryPageSize=12;
    ItemId? selectedItem;
    GUIStyle inventoryTitle, inventoryText, inventorySmall, inventoryCenter;
    static readonly Color PanelColor = new Color(.182f,.125f,.19f,.97f);
    static readonly Color CardColor = new Color(.35f,.245f,.265f,1);
    static readonly Color SelectedColor = new Color(.47f,.325f,.25f,1);
    static readonly Color AccentColor = new Color(.995f,.798f,.345f,1);
    static readonly Color TextColor = new Color(1,.961f,.845f,1);
    static readonly Color MutedColor = new Color(.87f,.75f,.66f,1);

    void OpenInventory()
    {
        panel="背包";
        inventoryCategory=ItemCategory.All;
        inventoryPage=0;
        selectedItem=null;
        CancelMovement();
    }

    void CloseInventory()
    {
        panel="";
        Save();
    }

    ItemDefinition FindItem(ItemId id)
    {
        foreach(var item in Items)if(item.id==id)return item;
        throw new System.ArgumentException("Unknown item "+id);
    }

    int ItemCount(ItemId item)
    {
        if(IsGear(item))return GearCount(item);
        switch(item)
        {
            case ItemId.Wood: return data.wood;
            case ItemId.Stone: return data.stone;
            case ItemId.Herb: return data.herbs;
            case ItemId.Fish: return data.fish;
            case ItemId.Gold: return data.gold;
            case ItemId.Copper:return data.copperOre;
            case ItemId.Iron:return data.ironOre;
            case ItemId.Potion:return data.potions;
            case ItemId.SlimeGel:return data.slimeGel;
            case ItemId.WolfPelt:return data.wolfPelt;
            case ItemId.BoarMeat:return data.boarMeat;
            case ItemId.Bone:return data.bone;
            case ItemId.GuardianShard:return data.guardianShard;
            case ItemId.CrabShell:return data.crabShell;
            case ItemId.FrostCrystal:return data.frostCrystal;
            case ItemId.Venom:return data.venom;
            case ItemId.Axe:case ItemId.Pickaxe:case ItemId.Sickle:case ItemId.Rod:return 1;


            default:
                int weaponIndex=(int)item-(int)ItemId.Sword;
                return weaponIndex>=0 && weaponIndex<weapons.Length && (weaponIndex==0 || data.weapon==weaponIndex || (data.unlockedWeapons & (1<<weaponIndex))!=0) ? 1:0;
        }
    }

    bool IsWeapon(ItemDefinition item) => item.category==ItemCategory.Weapons;
    int WeaponIndex(ItemDefinition item) => (int)item.id-(int)ItemId.Sword;

    bool MatchesCategory(ItemDefinition item)
    {
        if(inventoryCategory==ItemCategory.All) return ItemCount(item.id)>0;
        if(inventoryCategory==ItemCategory.Materials && item.id==ItemId.Herb) return true;
        return item.category==inventoryCategory;
    }

    string ItemStatus(ItemDefinition item)
    {
        int count=ItemCount(item.id);
        if(IsTool(item.id))return ToolTier(ItemTool(item.id))+" Lv"+ToolLevel(ItemTool(item.id));
        if(IsWeapon(item)) return data.weapon==WeaponIndex(item)?"已装备":count>0?"已拥有":"未制作";
        if(IsGear(item.id)) return count>0?"× "+count+" 穿戴"+EquippedGearCount(item.id):"未拥有";
        return "× "+count;
    }

    string ActionLabel(ItemDefinition item)
    {
        if(IsTool(item.id))return "升级工具";
        if(IsWeapon(item)) return data.weapon==WeaponIndex(item)?"已装备":ItemCount(item.id)>0?"装备武器":"制作并装备（"+CostText(ItemRecipe(item.id))+"）";
        if(IsGear(item.id))return "查看装备";
        if(item.id==ItemId.Herb) return "使用药草（2）";
        if(item.id==ItemId.Fish) return "食用鱼（1）";
        if(item.id==ItemId.Potion)return "使用治疗药剂（1）";
        if(item.id==ItemId.BoarMeat)return "食用野猪肉（1）";
        return "";
    }

    void ApplyItem(ItemDefinition item)
    {
        if(IsGear(item.id)){OpenEquipment(item.id);return;}
        if(IsTool(item.id)){OpenCrafting(item.id);return;}
        if(IsWeapon(item))
        {
            int index=WeaponIndex(item);
            if(data.weapon==index) {Tell("已装备 "+item.name);return;}
            if(ItemCount(item.id)==0)
            {
                if(!TrySpend(ItemRecipe(item.id)))return;

            }
            data.unlockedWeapons |= 1<<index;
            data.weapon=index;
            Tell("已装备 "+item.name);
        }
        else if(item.id==ItemId.Herb || item.id==ItemId.Fish || item.id==ItemId.Potion || item.id==ItemId.BoarMeat)
        {
            if(health>=MaxHealth()){Tell("生命值已满");return;}
            int cost=item.id==ItemId.Herb?2:1;
            if(ItemCount(item.id)<cost){Tell("物品数量不足");return;}
            if(item.id==ItemId.Herb){data.herbs-=cost;health=Mathf.Min(MaxHealth(),health+35);}
            else if(item.id==ItemId.Potion){data.potions--;health=Mathf.Min(MaxHealth(),health+60);}
            else if(item.id==ItemId.BoarMeat){data.boarMeat--;health=Mathf.Min(MaxHealth(),health+25);}
            else{data.fish-=cost;health=Mathf.Min(MaxHealth(),health+20);}
            Tell("恢复生命至 "+Mathf.CeilToInt(health));
        }
        else return;
        Save();
    }

    void PrepareInventoryStyles()
    {
        if(inventoryTitle!=null) return;
        inventoryTitle = new GUIStyle(GUI.skin.label){fontSize=34,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
        inventoryText = new GUIStyle(GUI.skin.label){fontSize=25,alignment=TextAnchor.MiddleLeft,wordWrap=true};
        inventorySmall = new GUIStyle(GUI.skin.label){fontSize=21,alignment=TextAnchor.MiddleLeft,wordWrap=true};
        inventoryCenter = new GUIStyle(GUI.skin.label){fontSize=24,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};

        foreach(var style in new[]{inventoryTitle,inventoryText,inventorySmall,inventoryCenter})
        {
            style.font=uiFont;
            style.normal.textColor=TextColor;
        }
    }

    void Fill(Rect rect, Color color)
    {
        Color previous=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=previous;
    }

    static readonly Color Brass=new Color(.97f,.77f,.39f);
    static readonly Color Trim=new Color(.65f,.445f,.31f);
    static void Rounded(Rect rect,Color color,float radius)
    {
        if(Event.current.type==EventType.Repaint)
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    static void Frame(Rect rect,Color color,Color edge)
    {
        Rounded(rect,edge,16);
        Rounded(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),color,14);
    }
    void PageHeader(string title,ItemId emblem)
    {
        Fill(new Rect(0,248,720,1032),new Color(.02f,.04f,.09f,.56f));
        Frame(new Rect(18,258,684,990),PanelColor,Trim);
        Rounded(new Rect(35,272,650,66),CardColor,14);
        DrawItemIcon(new Rect(50,276,56,56),emblem);
        GUI.Label(new Rect(120,272,258,66),title,inventoryTitle);
        Pill(new Rect(122,332,76,4),Brass);
    }
    void ItemTile(Rect card,ItemId id,bool active)
    {
        Frame(card,active?SelectedColor:CardColor,active?Brass:Trim);
        Pill(new Rect(card.x+8,card.y+card.height/2-32,64,64),new Color(.065f,.14f,.18f));
        DrawItemIcon(new Rect(card.x+10,card.y+card.height/2-30,60,60),id);
    }
    readonly List<ItemDefinition> visibleItems=new List<ItemDefinition>();
    bool InventoryButton(Rect rect,string label,bool active)
    {
        Rounded(rect,PanelColor,12);
        Rounded(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),active?new Color(.83f,.45f,.16f):Trim,10);
        Rounded(new Rect(rect.x+3,rect.y+3,rect.width-6,rect.height-9),active?AccentColor:CardColor,9);
        var previous=inventoryCenter.normal.textColor;
        inventoryCenter.normal.textColor=active?PanelColor:TextColor;
        GUI.Label(rect,label,inventoryCenter);
        inventoryCenter.normal.textColor=previous;
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }

    void DrawInventory()
    {
        PrepareInventoryStyles();
        PageHeader("背包",ItemId.Gold);
        if(InventoryButton(new Rect(380,280,155,52),"装备栏",false)){OpenEquipment();return;}
        if(InventoryButton(new Rect(546,280,130,52),"关闭",false)){CloseInventory();return;}
        inventorySmall.normal.textColor=MutedColor;
        GUI.Label(new Rect(50,340,630,36),"金币 "+data.gold+"    当前武器 "+EquippedWeaponName(),inventorySmall);
        inventorySmall.normal.textColor=TextColor;

        for(int i=0;i<CategoryNames.Length;i++)
        {
            Rect rect=new Rect(42+i*80,380,76,50);
            if(InventoryButton(rect,CategoryNames[i],(int)inventoryCategory==i))
            {
                inventoryCategory=(ItemCategory)i;
                inventoryPage=0;
                selectedItem=null;
            }
        }

        var visible=visibleItems;
        visible.Clear();
        int ownedTypes=0;
        foreach(var item in Items)
        {
            if(ItemCount(item.id)>0) ownedTypes++;
            if(MatchesCategory(item)) visible.Add(item);
        }
        int pageCount=Mathf.Max(1,Mathf.CeilToInt(visible.Count/(float)InventoryPageSize));
        inventoryPage=Mathf.Clamp(inventoryPage,0,pageCount-1);
        GUI.Label(new Rect(44,436,300,34),"物品种类 "+ownedTypes+" / "+Items.Length,inventorySmall);
        if(pageCount>1)
        {
            if(InventoryButton(new Rect(382,434,90,36),"上一页",inventoryPage>0)&&inventoryPage>0){inventoryPage--;selectedItem=null;}
            GUI.Label(new Rect(482,434,90,36),(inventoryPage+1)+"/"+pageCount,inventoryCenter);
            if(InventoryButton(new Rect(582,434,90,36),"下一页",inventoryPage<pageCount-1)&&inventoryPage<pageCount-1){inventoryPage++;selectedItem=null;}
        }
        int first=inventoryPage*InventoryPageSize;
        int last=Mathf.Min(first+InventoryPageSize,visible.Count);
        ItemDefinition selected=null;
        for(int i=first;i<last;i++)if(selectedItem==visible[i].id){selected=visible[i];break;}
        if(selected==null && first<last){selected=visible[first];selectedItem=selected.id;}
        for(int i=0;i<last-first;i++)
        {
            ItemDefinition item=visible[first+i];
            int column=i%3,row=i/3;
            Rect card=new Rect(42+column*214,478+row*91,205,83);
            bool active=selected!=null && selected.id==item.id;
            ItemTile(card,item.id,active);
            GUI.Label(new Rect(card.x+76,card.y+7,124,38),item.name,inventorySmall);
            inventorySmall.normal.textColor=ItemCount(item.id)>0?AccentColor:MutedColor;
            GUI.Label(new Rect(card.x+76,card.y+42,124,32),ItemStatus(item),inventorySmall);
            inventorySmall.normal.textColor=TextColor;
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){selectedItem=item.id;selected=item;}
        }

        Rect detail=new Rect(42,859,636,355);
        Frame(detail,CardColor,Trim);
        Pill(new Rect(55,871,94,94),PanelColor);
        Pill(new Rect(62,964,596,2),Trim);
        if(selected==null)
        {
            GUI.Label(new Rect(62,880,596,80),"此分类暂无物品",inventoryText);
            return;
        }
        DrawItemIcon(new Rect(58,876,86,86),selected.id);
        GUI.Label(new Rect(154,878,494,48),selected.name,inventoryTitle);
        inventorySmall.normal.textColor=AccentColor;
        GUI.Label(new Rect(154,928,494,36),ItemStatus(selected),inventorySmall);
        inventorySmall.normal.textColor=TextColor;
        var gear=FindGear(selected.id);
        string description=selected.description;
        if(gear!=null) description+="\n"+AttributesText(gear.stats);
        GUI.Label(new Rect(62,970,596,84),description,inventorySmall);
        string action=ActionLabel(selected);
        if(!string.IsNullOrEmpty(action) && InventoryButton(new Rect(62,1060,596,70),action,true)) ApplyItem(selected);
        inventorySmall.normal.textColor=MutedColor;
        GUI.Label(new Rect(62,1155,596,36),messageTime>0?message:"选择物品查看详情",inventorySmall);
        inventorySmall.normal.textColor=TextColor;
    }
}
