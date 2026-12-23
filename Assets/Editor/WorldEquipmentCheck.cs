using System;
using System.Reflection;
using UnityEngine;

public static class WorldEquipmentCheck
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Call(WorldGame game,string method,params object[] args)=>typeof(WorldGame).GetMethod(method,Flags).Invoke(game,args);
    static object Value(string type,string name)=>Enum.Parse(typeof(WorldGame).GetNestedType(type,BindingFlags.NonPublic),name);
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static int Stat(WorldGame game,string name)
    {
        var stats=Call(game,"TotalEquipmentStats");
        return (int)stats.GetType().GetField(name).GetValue(stats);
    }
    public static void Run()
    {
        var game=new GameObject("Equipment check").AddComponent<WorldGame>();
        var field=typeof(WorldGame).GetField("data",Flags);
        var save=new WorldGame.SaveData{armor=3,accessory=2};
        field.SetValue(game,save);
        Call(game,"NormalizeEquipment");
        Require(Stat(game,"defense")==6&&Stat(game,"gather")==2,"Legacy equipment migration failed.");
        var ring=Value("ItemId","CopperRing");
        var first=(WorldGame.EquipmentItem)Call(game,"CreateGear",ring);
        var second=(WorldGame.EquipmentItem)Call(game,"CreateGear",ring);
        var slot1=Value("GearSlot","Ring1");
        var slot2=Value("GearSlot","Ring2");
        Require((bool)Call(game,"WearGear",first.id,slot1),"First ring failed.");
        Require((bool)Call(game,"WearGear",second.id,slot2),"Second ring failed.");
        Require(Stat(game,"attack")==4,"Ring bonuses must stack.");
        Call(game,"WearGear",first.id,slot2);
        Require(Stat(game,"attack")==2&&(int)Call(game,"ItemCount",ring)==2,"Duplicate slot or lost equipment.");
        Require(!(bool)Call(game,"WearGear",first.id,Value("GearSlot","Head")),"Invalid slot accepted.");
        Call(game,"UnequipSlot",slot2);
        Require(Stat(game,"attack")==0,"Unequip did not remove bonus.");
        save.wood=0;save.stone=0;
        var shield=Value("ItemId","WoodShield");
        var offhand=Value("GearSlot","Offhand");
        Require(!(bool)Call(game,"CraftGear",shield,offhand),"Craft accepted missing resources.");
        save.wood=5;save.stone=2;
        Require((bool)Call(game,"CraftGear",shield,offhand)&&save.wood==0&&save.stone==0,"Craft cost failed.");
        Require(Stat(game,"defense")==8,"Shield bonus failed.");
        Call(game,"AddLootToInventory",ring,1);
        Require((int)Call(game,"ItemCount",ring)==3,"Loot inventory failed.");
        Call(game,"UnequipSlot",Value("GearSlot","MainHand"));
        Require(save.weapon==-1,"Weapon unequip failed.");
        Call(game,"ApplyItem",Call(game,"FindItem",Value("ItemId","Sword")));
        Require(save.weapon==0,"Weapon re-equip failed.");
        field.SetValue(game,JsonUtility.FromJson<WorldGame.SaveData>(JsonUtility.ToJson(save)));
        Call(game,"NormalizeEquipment");
        Require(Stat(game,"defense")==8&&(int)Call(game,"ItemCount",ring)==3,"Equipment save round trip failed.");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
        Debug.Log("EQUIPMENT CHECK PASSED: migration, dual rings, slot validation, crafting, loot, weapons, save.");
        WorldExplorationCheck.Run();
    }
}
