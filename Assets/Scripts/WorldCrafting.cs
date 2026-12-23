using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    enum ToolType { Axe, Pickaxe, Sickle, Rod }
    static readonly string[] ToolNames = {"斧头","镐","镰刀","鱼竿"};
    static readonly string[] ToolTiers = {"木质","石质","铜质","铁质"};

    struct RecipeCost
    {
        public int wood,stone,herbs,copper,iron;
        public RecipeCost(int wood=0,int stone=0,int herbs=0,int copper=0,int iron=0)
        {this.wood=wood;this.stone=stone;this.herbs=herbs;this.copper=copper;this.iron=iron;}
    }

    ToolType activeTool;
    ItemId craftingSelection=ItemId.Axe;
    Bounds workbenchBounds;
    static readonly Vector3 WorkbenchPosition = new Vector3(-4,0,-5);
    bool workbenchRequested;

    void NormalizeTools()
    {
        data.axeLevel=Mathf.Clamp(data.axeLevel,1,4);
        data.pickLevel=Mathf.Clamp(data.pickLevel,1,4);
        data.sickleLevel=Mathf.Clamp(data.sickleLevel,1,4);
        data.rodLevel=Mathf.Clamp(data.rodLevel,1,4);
        data.copperOre=Mathf.Max(0,data.copperOre);
        data.ironOre=Mathf.Max(0,data.ironOre);
        data.potions=Mathf.Max(0,data.potions);
    }

    int ToolLevel(ToolType tool)
    {
        switch(tool)
        {
            case ToolType.Axe:return Mathf.Clamp(data.axeLevel,1,4);
            case ToolType.Pickaxe:return Mathf.Clamp(data.pickLevel,1,4);
            case ToolType.Sickle:return Mathf.Clamp(data.sickleLevel,1,4);
            default:return Mathf.Clamp(data.rodLevel,1,4);
        }
    }

    void SetToolLevel(ToolType tool,int level)
    {
        switch(tool)
        {
            case ToolType.Axe:data.axeLevel=level;break;
            case ToolType.Pickaxe:data.pickLevel=level;break;
            case ToolType.Sickle:data.sickleLevel=level;break;
            case ToolType.Rod:data.rodLevel=level;break;
        }
    }

    string ToolTier(ToolType tool) => ToolTiers[ToolLevel(tool)-1];

    static ToolType ToolForResource(string resource)
    {
        if(resource=="木材")return ToolType.Axe;
        if(IsOre(resource))return ToolType.Pickaxe;
        return resource=="鱼"?ToolType.Rod:ToolType.Sickle;
    }

    static bool IsOre(string resource) => resource=="矿石"||resource=="铜矿"||resource=="铁矿";

    static int RequiredToolLevel(string resource)
    {
        return resource=="铜矿"?2:resource=="铁矿"?3:1;
    }

    bool CanGatherResource(string resource)
    {
        return ToolLevel(ToolForResource(resource))>=RequiredToolLevel(resource);
    }

    float ResourceGatherTime(string resource)
    {
        float baseTime=resource=="鱼"?2.8f:resource=="药草"?1.1f:IsOre(resource)&&resource!="矿石"?3.1f:2.4f;
        return baseTime/(1f+(ToolLevel(ToolForResource(resource))-1)*.4f);
    }

    int ResourceYield(string resource)
    {
        int extra=ToolLevel(ToolForResource(resource))-1;
        if(resource=="木材")return 2+TotalEquipmentStats().gather+extra;
        if(resource=="鱼"||resource=="铜矿"||resource=="铁矿")return 1+extra;
        return 2+extra;
    }

    static RecipeCost ToolUpgradeCost(int level)
    {
        switch(level)
        {
            case 1:return new RecipeCost(wood:4,stone:4);
            case 2:return new RecipeCost(wood:4,stone:2,copper:3);
            case 3:return new RecipeCost(wood:4,copper:2,iron:4);
            default:return new RecipeCost();
        }
    }

    bool CanAfford(RecipeCost cost)
    {
        return data.wood>=cost.wood&&data.stone>=cost.stone&&data.herbs>=cost.herbs&&data.copperOre>=cost.copper&&data.ironOre>=cost.iron;
    }

    bool TrySpend(RecipeCost cost)
    {
        if(!CanAfford(cost)){Tell("材料不足，需要 "+CostText(cost));return false;}
        data.wood-=cost.wood;data.stone-=cost.stone;data.herbs-=cost.herbs;
        data.copperOre-=cost.copper;data.ironOre-=cost.iron;
        return true;
    }

    static string CostText(RecipeCost cost)
    {
        var parts=new List<string>();
        if(cost.wood>0)parts.Add("木"+cost.wood);
        if(cost.stone>0)parts.Add("石"+cost.stone);
        if(cost.herbs>0)parts.Add("草"+cost.herbs);
        if(cost.copper>0)parts.Add("铜"+cost.copper);
        if(cost.iron>0)parts.Add("铁"+cost.iron);
        return string.Join("  ",parts);
    }

    bool TryUpgradeTool(ToolType tool)
    {
        int level=ToolLevel(tool);
        if(level>=4){Tell("工具已达最高等级");return false;}
        if(!TrySpend(ToolUpgradeCost(level)))return false;
        SetToolLevel(tool,level+1);
        Tell(ToolTier(tool)+ToolNames[(int)tool]+" 已制作");
        Save();
        return true;
    }

    bool CraftPotion()
    {
        if(!TrySpend(new RecipeCost(herbs:3)))return false;
        data.potions++;
        Tell("获得 治疗药剂 ×1");
        Save();
        return true;
    }

    static bool IsTool(ItemId id) => id==ItemId.Axe||id==ItemId.Pickaxe||id==ItemId.Sickle||id==ItemId.Rod;
    static ToolType ItemTool(ItemId id)
    {
        switch(id)
        {
            case ItemId.Axe:return ToolType.Axe;
            case ItemId.Pickaxe:return ToolType.Pickaxe;
            case ItemId.Sickle:return ToolType.Sickle;
            default:return ToolType.Rod;
        }
    }

    static readonly ItemId[] CraftableItems =
    {
        ItemId.Axe,ItemId.Pickaxe,ItemId.Sickle,ItemId.Rod,ItemId.Potion,
        ItemId.Spear,ItemId.Hammer,ItemId.Bow,ItemId.IronSword,ItemId.Armor,ItemId.Charm
    };

    RecipeCost ItemRecipe(ItemId id)
    {
        if(IsTool(id))return ToolUpgradeCost(ToolLevel(ItemTool(id)));
        switch(id)
        {
            case ItemId.Potion:return new RecipeCost(herbs:3);
            case ItemId.Armor:return new RecipeCost(stone:5);
            case ItemId.Charm:return new RecipeCost(wood:5,herbs:3);
            case ItemId.IronSword:return new RecipeCost(wood:2,iron:5);
            default:return new RecipeCost(wood:3,stone:3);
        }
    }

    void OpenCrafting(ItemId selection=ItemId.Axe)
    {
        CancelMovement();
        craftingSelection=selection;
        panel="制作";
    }

    void CraftSelected(ItemDefinition item)
    {
        if(IsTool(item.id)){TryUpgradeTool(ItemTool(item.id));return;}
        if(item.id==ItemId.Potion){CraftPotion();return;}
        if(IsGear(item.id)){CraftLegacyGear(item.id);return;}
        ApplyItem(item);
    }

    string CraftAction(ItemDefinition item)
    {
        if(IsTool(item.id))
        {
            int level=ToolLevel(ItemTool(item.id));
            return level>=4?"已达最高等级":"制作 "+ToolTiers[level]+item.name;
        }
        if(item.id==ItemId.Potion)return "制作治疗药剂";
        if(IsWeapon(item)&&ItemCount(item.id)>0)return "装备武器";
        return item.id==ItemId.Armor?"强化护甲":item.id==ItemId.Charm?"强化饰品":"制作并装备";
    }

    bool NeedsMaterials(ItemDefinition item)
    {
        if(IsTool(item.id))return ToolLevel(ItemTool(item.id))<4;
        return !IsWeapon(item)||ItemCount(item.id)==0;
    }

    static Rect ToolBarRect => new Rect(20,1035,680,90);

    void DrawToolBar()
    {
        PrepareInventoryStyles();
        for(int i=0;i<4;i++)
        {
            ToolType tool=(ToolType)i;
            Rect rect=new Rect(20+i*172,1035,164,90);
            bool active=tool==activeTool;
            Fill(rect,active?SelectedColor:PanelColor);
            GUI.Label(new Rect(rect.x,rect.y+4,rect.width,40),ToolNames[i],inventoryCenter);
            inventorySmall.normal.textColor=active?AccentColor:MutedColor;
            GUI.Label(new Rect(rect.x+12,rect.y+45,rect.width-24,36),ToolTier(tool)+" Lv"+ToolLevel(tool),inventorySmall);
            inventorySmall.normal.textColor=TextColor;
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))
            {
                activeTool=tool;
                OpenCrafting(CraftableItems[i]);
            }
        }
    }

    void DrawCrafting()
    {
        PrepareInventoryStyles();
        Fill(new Rect(0,248,720,1032),new Color(0,0,0,.35f));
        Fill(new Rect(20,264,680,980),PanelColor);
        GUI.Label(new Rect(42,274,410,60),"制作工作台",inventoryTitle);
        if(InventoryButton(new Rect(546,280,130,52),"关闭",false)){CloseInventory();return;}
        GUI.Label(new Rect(44,335,630,48),"木 "+data.wood+"  石 "+data.stone+"  铜 "+data.copperOre+"  铁 "+data.ironOre+"  草 "+data.herbs,inventorySmall);
        GUI.Label(new Rect(44,389,630,38),"选择配方，查看制作材料",inventorySmall);

        ItemDefinition selected=null;
        for(int i=0;i<CraftableItems.Length;i++)
        {
            var item=FindItem(CraftableItems[i]);
            if(item.id==craftingSelection)selected=item;
            int column=i%3,row=i/3;
            Rect card=new Rect(42+column*214,435+row*96,205,88);
            Fill(card,item.id==craftingSelection?SelectedColor:CardColor);
            Fill(new Rect(card.x+9,card.y+12,57,57),item.color);
            GUI.Label(new Rect(card.x+9,card.y+12,57,57),item.symbol,inventoryCenter);
            GUI.Label(new Rect(card.x+74,card.y+4,125,38),item.name,inventorySmall);
            inventorySmall.normal.textColor=NeedsMaterials(item)&&!CanAfford(ItemRecipe(item.id))?MutedColor:AccentColor;
            GUI.Label(new Rect(card.x+74,card.y+42,125,40),IsTool(item.id)?ToolTier(ItemTool(item.id)):ItemStatus(item),inventorySmall);
            inventorySmall.normal.textColor=TextColor;
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){craftingSelection=item.id;selected=item;}
        }
        if(selected==null)return;
        Fill(new Rect(42,837,636,377),CardColor);
        GUI.Label(new Rect(62,849,596,42),selected.name,inventoryTitle);
        GUI.Label(new Rect(62,895,596,68),selected.description,inventoryText);
        string cost=NeedsMaterials(selected)?CostText(ItemRecipe(selected.id)):"无需材料";
        inventorySmall.normal.textColor=NeedsMaterials(selected)&&!CanAfford(ItemRecipe(selected.id))?MutedColor:AccentColor;
        GUI.Label(new Rect(62,965,596,46),"配方  "+cost,inventorySmall);
        inventorySmall.normal.textColor=TextColor;
        bool ready=!NeedsMaterials(selected)||CanAfford(ItemRecipe(selected.id));
        if(InventoryButton(new Rect(62,1025,596,74),CraftAction(selected),ready))CraftSelected(selected);
        GUI.Label(new Rect(62,1128,596,62),messageTime>0?message:"制作完成后自动存入背包",inventorySmall);
    }

    void CreateWorkbench()
    {
        var root=new GameObject("Crafting workbench").transform;
        root.position=WorkbenchPosition;
        Shape("Table top",PrimitiveType.Cube,new Vector3(0,.8f,0),new Vector3(2.3f,.24f,1.45f),new Color(.66f,.40f,.2f),root);
        for(int x=-1;x<=1;x+=2)
        for(int z=-1;z<=1;z+=2)
            Shape("Table leg",PrimitiveType.Cube,new Vector3(.85f*x,.37f,.48f*z),new Vector3(.22f,.74f,.22f),new Color(.43f,.24f,.13f),root);
        Shape("Anvil",PrimitiveType.Cube,new Vector3(.48f,1.03f,0),new Vector3(.72f,.35f,.55f),new Color(.50f,.57f,.62f),root);
        Shape("Tools",PrimitiveType.Cube,new Vector3(-.48f,1.0f,.14f),new Vector3(.75f,.12f,.24f),new Color(.78f,.72f,.50f),root);
        workbenchBounds=new Bounds(WorkbenchPosition+Vector3.up*.6f,new Vector3(2.4f,1.4f,1.6f));
    }

    void ApproachWorkbench()
    {
        CancelMovement();
        if(PlanarDistance(player.position,WorkbenchPosition)<=GatherRange){OpenCrafting();return;}
        if(TryApproach(WorkbenchPosition,2.2f,out var path,out var point))
        {
            workbenchRequested=true;
            SetPath(path,point);
            Tell("前往工作台");
        }
        else Tell("无法到达工作台");
    }

    void DrawWorkbenchLabel()
    {
        if(underground||PlanarDistance(player.position,WorkbenchPosition)>15)return;
        var screen=worldCamera.WorldToScreenPoint(WorkbenchPosition+Vector3.up*1.65f);
        if(screen.z<=0)return;
        Vector2 ui=ToUI(new Vector2(screen.x,screen.y));
        if(ui.x<0||ui.x>720||ui.y<250||ui.y>1020)return;
        GUI.Box(new Rect(ui.x-65,ui.y-22,130,36),"工作台");
    }
}
