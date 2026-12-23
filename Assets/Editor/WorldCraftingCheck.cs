using System;
using System.Reflection;
using UnityEngine;

public static class WorldCraftingCheck
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Call(WorldGame game,string method,params object[] args)
    {
        return typeof(WorldGame).GetMethod(method,Flags).Invoke(game,args);
    }
    static void Require(bool condition,string message)
    {
        if(!condition)throw new Exception(message);
    }
    public static void Run()
    {
        var obj=new GameObject("Crafting check");
        var game=obj.AddComponent<WorldGame>();
        var save=JsonUtility.FromJson<WorldGame.SaveData>("{\"wood\":3,\"stone\":4,\"herbs\":3,\"weapon\":0}");
        typeof(WorldGame).GetField("data",Flags).SetValue(game,save);
        Call(game,"NormalizeTools");
        Require(save.axeLevel==1&&save.pickLevel==1&&save.rodLevel==1&&save.sickleLevel==1,"Legacy save must receive starting tools.");
        Type tool=typeof(WorldGame).GetNestedType("ToolType",BindingFlags.NonPublic);
        object pick=Enum.Parse(tool,"Pickaxe");
        float before=(float)Call(game,"ResourceGatherTime","矿石");
        Require(!(bool)Call(game,"CanGatherResource","铜矿"),"Wood pick must not mine copper.");
        Require(!(bool)Call(game,"TryUpgradeTool",pick),"Insufficient recipe should fail.");
        Require(save.wood==3&&save.stone==4&&save.pickLevel==1,"Failed crafting spent resources.");
        save.wood=4;
        Require((bool)Call(game,"TryUpgradeTool",pick),"Stone pick recipe failed.");
        Require(save.wood==0&&save.stone==0&&save.pickLevel==2,"Stone pick cost incorrect.");
        Require((bool)Call(game,"CanGatherResource","铜矿"),"Stone pick must unlock copper.");
        Require(!(bool)Call(game,"CanGatherResource","铁矿"),"Stone pick must not mine iron.");
        Require((float)Call(game,"ResourceGatherTime","矿石")<before,"Upgrade must accelerate mining.");
        Require((int)Call(game,"ResourceYield","矿石")==3,"Upgrade must increase ore yield.");
        save.wood=4;save.stone=2;save.copperOre=3;
        Require((bool)Call(game,"TryUpgradeTool",pick),"Copper pick recipe failed.");
        Require(save.pickLevel==3&&save.copperOre==0&&(bool)Call(game,"CanGatherResource","铁矿"),"Copper pick progression failed.");
        save.wood=4;save.copperOre=2;save.ironOre=4;
        Require((bool)Call(game,"TryUpgradeTool",pick)&&save.pickLevel==4,"Iron pick recipe failed.");
        Require(!(bool)Call(game,"TryUpgradeTool",pick),"Maximum tool level should reject upgrade.");

        Require((bool)Call(game,"CraftPotion")&&save.potions==1&&save.herbs==0,"Potion recipe failed.");
        Type itemType=typeof(WorldGame).GetNestedType("ItemId",BindingFlags.NonPublic);
        var potion=Call(game,"FindItem",Enum.Parse(itemType,"Potion"));
        typeof(WorldGame).GetField("health",Flags).SetValue(game,30f);
        Call(game,"ApplyItem",potion);
        Require(save.potions==0&&(float)typeof(WorldGame).GetField("health",Flags).GetValue(game)==90f,"Potion usage failed.");
        save.wood=2;save.ironOre=5;
        var sword=Call(game,"FindItem",Enum.Parse(itemType,"IronSword"));
        Call(game,"ApplyItem",sword);
        Require(save.weapon==4&&save.wood==0&&save.ironOre==0,"Iron sword crafting and equip failed.");
        Call(game,"ApplyItem",sword);
        Require(save.weapon==4&&save.ironOre==0,"Equipping owned weapon spent materials.");
        UnityEngine.Object.DestroyImmediate(obj);
        Debug.Log("CRAFTING CHECK PASSED: legacy save, four tool tiers, ore gates, cost, yield, potion and iron sword.");
        WorldNavigationCheck.Run();
    }
}
