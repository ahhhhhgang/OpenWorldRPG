using System;
using System.Collections;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WorldExplorationCheck
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Call(WorldGame game,string method,params object[] args)=>typeof(WorldGame).GetMethod(method,Flags).Invoke(game,args);
    static object Get(WorldGame game,string field)=>typeof(WorldGame).GetField(field,Flags).GetValue(game);
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static void Run()
    {
        WorldVisualSetup.Prepare();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=new GameObject("Exploration check").AddComponent<WorldGame>();
        Call(game,"Start");
        var save=new WorldGame.SaveData();
        typeof(WorldGame).GetField("data",Flags).SetValue(game,save);
        Call(game,"RefreshRegionGates");
        int area=0;
        for(int x=-288;x<=288;x+=2)
        for(int z=-288;z<=288;z+=2)
            if((int)Call(game,"SurfaceRegion",new Vector3(x,0,z))>=0) area+=4;
        Debug.Log("SURFACE AREA ESTIMATE "+area);
        Require(area>185000,"Continent did not expand.");
        Require((int)Call(game,"SurfaceRegion",new Vector3(-161,0,14))==4,"Western trail missing.");
        Require((int)Call(game,"SurfaceRegion",new Vector3(220,0,220))<0,"Coastline missing.");
        Require((int)Call(game,"SurfaceRegion",new Vector3(48,0,18))!=
                (int)Call(game,"SurfaceRegion",new Vector3(48,0,-18)),"Straight forest boundary.");
        var player=(Transform)Get(game,"player");
        player.position=new Vector3(0,1,0);
        Require((int)Call(game,"SurfaceRegion",new Vector3(-96,1,0))==4,"Plain region missing.");
        Require((int)Call(game,"SurfaceRegion",new Vector3(96,1,96))==5,"Snow region missing.");
        Require((int)Call(game,"SurfaceRegion",new Vector3(0,1,-96))==6,"Desert region missing.");
        Require((int)Call(game,"SurfaceRegion",new Vector3(-96,1,96))==7,"Ocean region missing.");
        Require((bool)Call(game,"Allowed",new Vector3(-96,1,0)),"Plain must be accessible.");
        Require(!(bool)Call(game,"Allowed",new Vector3(96,1,96)),"Snow gate should be closed.");
        Require(!(bool)Call(game,"Allowed",new Vector3(0,1,-96)),"Desert gate should be closed.");
        Require(!(bool)Call(game,"Allowed",new Vector3(-96,1,96)),"Ocean gate should be closed.");
        save.coast=true;save.desert=true;save.ocean=true;
        Require((bool)Call(game,"Allowed",new Vector3(96,1,96))&&(bool)Call(game,"Allowed",new Vector3(0,1,-96))&&(bool)Call(game,"Allowed",new Vector3(-96,1,96)),"Unlocked map cannot be entered.");
        player.position=new Vector3(-96,1,96);
        Call(game,"UpdateRegionTravel");
        Require(((GameObject)Get(game,"boat")).activeSelf,"Boat should appear at sea.");
        player.position=new Vector3(0,1,0);
        Call(game,"UpdateRegionTravel");
        Require(!((GameObject)Get(game,"boat")).activeSelf,"Boat should disappear on land.");
        Type itemType=typeof(WorldGame).GetNestedType("ItemId",BindingFlags.NonPublic);
        object gel=Enum.Parse(itemType,"SlimeGel");
        Call(game,"AddGroundLoot",gel,2,new Vector3(0,0,1),0);
        Call(game,"UpdateLoot");
        Require(save.slimeGel==2,"Nearby loot was not picked up.");
        Call(game,"UpdateLoot");
        Require(save.slimeGel==2,"Loot was picked up twice.");
        object meat=Enum.Parse(itemType,"BoarMeat");
        Call(game,"AddLootToInventory",meat,1);
        typeof(WorldGame).GetField("health",Flags).SetValue(game,50f);
        Call(game,"ApplyItem",Call(game,"FindItem",meat));
        Require(save.boarMeat==0&&(float)Get(game,"health")==75f,"Meat consumption failed.");
        object enemy=null;
        foreach(var e in (IEnumerable)Get(game,"enemies"))
        {
            var type=e.GetType();
            if(!(bool)type.GetField("boss").GetValue(e)&&(int)type.GetField("region").GetValue(e)==0){enemy=e;break;}
        }
        Require(enemy!=null,"No meadow monster for loot test.");
        var obj=(GameObject)enemy.GetType().GetField("obj").GetValue(enemy);
        obj.transform.position=new Vector3(0,0,2);
        Call(game,"DefeatEnemy",enemy);
        int count=((ICollection)Get(game,"groundLoot")).Count;
        Require(count>=1,"Defeated monster did not drop loot.");
        Call(game,"DefeatEnemy",enemy);
        Require(((ICollection)Get(game,"groundLoot")).Count==count,"Duplicate death created duplicate loot.");
        Call(game,"UpdateLoot");
        Require(((ICollection)Get(game,"groundLoot")).Count<count,"Monster loot could not be collected.");
        CheckTreasures(game,save,player);
        CheckQuests(game);
        Debug.Log("EXPLORATION CHECK PASSED: four biomes, locked/unlocked travel, boat, monster drops, pickup and meat.");
        WorldCombatCheck.Run();
    }

    static object Field(object obj,string name)=>obj.GetType().GetField(name).GetValue(obj);

    static void CheckQuests(WorldGame game)
    {
        var field=typeof(WorldGame).GetField("data",Flags);
        var save=(WorldGame.SaveData)field.GetValue(game);
        Require(save.questKills==1,"Duplicate kills or bosses counted as regular monsters.");
        save.questWood=6;
        save.pickLevel=2;
        save.questKills=10;
        save.trackedGoal=5;
        int gold=save.gold;
        int xp=save.xp;
        int potions=save.potions;
        Call(game,"ClaimQuest",1);
        Require(save.gold==gold,"Locked quest paid out.");
        Require((int)Call(game,"TrackedQuest")==13,"Side quest tracking failed.");
        Call(game,"ClaimQuest",13);
        Require(save.gold==gold+35 && save.xp==xp+15 && save.potions==potions+1,"Side reward failed.");
        save=JsonUtility.FromJson<WorldGame.SaveData>(JsonUtility.ToJson(save));
        field.SetValue(game,save);
        Call(game,"ClaimQuest",13);
        Require(save.gold==gold+35 && (int)Call(game,"TrackedQuest")==0,"Duplicate claim after reload.");
        save.forest=true;
        save.dungeonVictories=7;
        for(int i=0;i<16;i++)
        {
            if(i==13) continue;
            Require((bool)Call(game,"Ready",i),"Missing progress for quest "+i);
            Call(game,"ClaimQuest",i);
        }
        Require((int)Call(game,"TrackedQuest")==-1,"Completed quests still tracked.");
        Debug.Log("QUEST CHECK PASSED: story gates, parallel goals, reward persistence and tracking.");
    }

    static void CheckTreasures(WorldGame game,WorldGame.SaveData save,Transform player)
    {
        var chests=(IList)Get(game,"chests");
        Require(chests.Count==10,"Missing treasure sites.");
        var first=chests[0];
        var pos=(Vector3)Field(Field(first,"site"),"position");
        Require((bool)Call(game,"TrySelectChest",new Ray(pos+Vector3.up*5,Vector3.down),pos),"Chest tap missed.");
        Require(Get(game,"chestTarget")==first,"Chest did not start navigation.");
        Call(game,"CancelMovement");
        Require(Get(game,"chestTarget")==null,"Chest target was not cancelled.");
        save.forest=true;
        foreach(var chest in chests)
        {
            var site=Field(chest,"site");
            pos=(Vector3)Field(site,"position");
            player.position=pos+Vector3.up;
            Require((bool)Call(game,"CanWalk",pos),"Blocked chest at "+pos);
            if(Field(site,"den")!=null)
            {
                int region=(int)Field(site,"region");
                int before=save.gold;
                Call(game,"OpenChest",chest);
                Require(save.gold==before && (bool)Call(game,"ChestLocked",chest),"Boss lock bypassed.");
                object boss=null;
                foreach(var enemy in (IEnumerable)Get(game,"enemies"))
                    if((int)Field(enemy,"region")==region && Field(enemy,"special")!=null) boss=enemy;
                Require(boss!=null,"Missing boss in region "+region);
                var home=(Vector3)Field(boss,"home");
                player.position=home+new Vector3(1,1,0);
                Require((bool)Call(game,"TickBossAttack",boss,6f,true,1f),"Boss missed windup.");
                float hp=(float)Get(game,"health");
                player.position+=Vector3.right*6;
                Call(game,"TickBossAttack",boss,2f,true,7f);
                Require((float)Get(game,"health")==hp,"Dodging failed.");
                player.position=home+new Vector3(1,1,0);
                Call(game,"TickBossAttack",boss,6f,true,1f);
                Call(game,"TickBossAttack",boss,2f,true,1f);
                Require((float)Get(game,"health")<hp,"Boss strike did no damage.");
                Call(game,"DefeatEnemy",boss);
                Require(!(bool)Call(game,"ChestLocked",chest),"Boss chest still locked.");
                player.position=pos+Vector3.up;
            }
            int gold=save.gold;
            object reward=Field(site,"reward");
            int count=(int)Call(game,"ItemCount",reward);
            Call(game,"Interact");
            Require(save.gold>gold && (int)Call(game,"ItemCount",reward)>count,"Missing chest reward.");
            int paid=save.gold;
            Call(game,"OpenChest",chest);
            Require(save.gold==paid,"Chest rewarded twice.");
            if((bool)Call(game,"IsGear",reward))
            {
                var slot=Field(Call(game,"FindGear",reward),"slot");
                Require(!(bool)Call(game,"CraftGear",reward,slot),"Exclusive gear was craftable.");
                Require((bool)Call(game,"WearGear",save.gear[save.gear.Count-1].id,slot),"Cannot wear reward.");
            }
        }
        var restored=JsonUtility.FromJson<WorldGame.SaveData>(JsonUtility.ToJson(save));
        typeof(WorldGame).GetField("data",Flags).SetValue(game,restored);
        Call(game,"NormalizeEquipment");
        Call(game,"RefreshChests");
        foreach(var chest in chests)
            Require(!(bool)Call(game,"ChestAvailable",chest) && !(bool)Call(game,"ChestLocked",chest),"Lost treasure state.");
        Debug.Log("TREASURE CHECK PASSED: navigation, ten chests, boss windups, rewards, equipment and save.");
    }
}
