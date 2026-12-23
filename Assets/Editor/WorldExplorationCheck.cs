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
        Debug.Log("EXPLORATION CHECK PASSED: four biomes, locked/unlocked travel, boat, monster drops, pickup and meat.");
        WorldCombatCheck.Run();
    }
}
