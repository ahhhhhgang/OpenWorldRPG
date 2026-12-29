using System;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class WorldJourneyCheck
{
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    public static void Run()
    {
        WorldCharacterCheck.Run();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=new GameObject("Journey check").AddComponent<WorldGame>();
        object Call(string name,params object[] args)=>typeof(WorldGame).GetMethod(name,Flags).Invoke(game,args);
        object Field(string name)=>typeof(WorldGame).GetField(name,Flags).GetValue(game);
        Call("Start");
        var save=(WorldGame.SaveData)Field("data");
        var j=save.journey;
        Require(j.cells.Count>0,"Start area not discovered");
        j.stock=0;j.production=0;j.villagers=1;j.buildings.Clear();
        Call("Produce",120f);
        Require(j.stock==2,"Production rate");
        j.buildings.Add(new WorldGame.Building{type=3});
        Call("Produce",7200f);
        Require(j.stock==30,"Storage cap");
        j.clock=120;
        Call("UpdateSeason");
        Require((bool)Field("night"),"Night cycle");
        Call("Dodge");
        Require((float)Field("roll")>0,"Roll unavailable");
        var enemyType=typeof(WorldGame).GetNestedType("Enemy",BindingFlags.NonPublic);
        var enemy=Activator.CreateInstance(enemyType);
        enemyType.GetField("obj").SetValue(enemy,new GameObject("Test boss"));
        enemyType.GetField("boss").SetValue(enemy,true);
        enemyType.GetField("hp").SetValue(enemy,51f);
        enemyType.GetField("max").SetValue(enemy,100f);
        for(int i=0;i<5;i++)Call("Impact",enemy,5,Color.white);
        Require((bool)enemyType.GetField("furious").GetValue(enemy),"Missing phase two");
        Require((int)Field("combo")==5,"Combo");
        var copy=JsonUtility.FromJson<WorldGame.SaveData>(JsonUtility.ToJson(save));
        Require(copy.journey.stock==30&&copy.journey.cells.Count>0&&copy.journey.buildings[0].type==3,"Save round trip");
        foreach(int zone in new[]{1,2}){
            typeof(WorldGame).GetField("dungeon",Flags).SetValue(game,zone);
            Call("ToggleCave");
            bool spawned=false;
            foreach(var mob in (System.Collections.IEnumerable)Field("enemies")){
                string kind=enemyType.GetField("kind").GetValue(mob).ToString();
                if(kind==(zone==1?"Hydra":"Inferno")&&enemyType.GetField("special").GetValue(mob)!=null)spawned=true;
            }
            Require(spawned,"Missing dungeon boss");
            Call("ToggleCave");
            Require(!(bool)Field("underground")&&((System.Collections.IList)Field("cave")).Count==0,"Dungeon cleanup");
        }
        Debug.Log("JOURNEY CHECK PASSED: dungeons, discovery, production, warehouse, night, dodge, boss phase, combo, save.");
        WorldRenderCheck.Capture();
    }
}
