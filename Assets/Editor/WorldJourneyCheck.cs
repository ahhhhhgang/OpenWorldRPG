using System;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class WorldJourneyCheck
{
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    static void CheckOpening()
    {
        Require(Resources.Load<Texture2D>("CampOpening")!=null,"Missing opening artwork");
        var game=new GameObject("Opening check").AddComponent<WorldGame>();
        object Call(string name,params object[] args)=>typeof(WorldGame).GetMethod(name,Flags).Invoke(game,args);
        object Field(string name)=>typeof(WorldGame).GetField(name,Flags).GetValue(game);
        Call("RequestNewAdventure");
        Require((bool)Field("enterRequested")&&!(bool)Field("confirmNew"),"First launch required overwrite");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
        game=new GameObject("Unreadable save check").AddComponent<WorldGame>();
        Call("ReadOpeningSave","{");
        Call("RequestContinue");
        Call("RequestNewAdventure");
        Require((bool)Field("confirmNew")&&!(bool)Field("enterRequested"),"Unreadable save silently replaced");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
        game=new GameObject("New adventure check").AddComponent<WorldGame>();
        var old=new WorldGame.SaveData{xp=225,gold=70,x=13,z=7,forest=true,claimedQuests=1,openedChests=1};
        old.journey.stock=8;
        Call("ReadOpeningSave",JsonUtility.ToJson(old));
        Call("RequestNewAdventure");
        Require((bool)Field("confirmNew")&&!(bool)Field("enterRequested"),"Overwrite without confirmation");
        Call("RequestNewAdventure");
        Require((bool)Field("enterRequested"),"Confirmed new game blocked");
        Call("Start");
        var save=(WorldGame.SaveData)Field("data");
        Require(save.xp==0&&save.gold==0&&!save.forest&&save.journey.stock==0&&save.claimedQuests==0&&save.openedChests==0,"Leaked save progress");
        Require(((Transform)Field("player")).position==Vector3.up && (int)Call("CharacterLevel")==1,"New hero spawn");
        Require(((string)Call("TrackerLabel",0)).Contains("金箱"),"Missing first objective");
        Call("NavigateQuest");
        var player=(Transform)Field("player");
        player.position=(Vector3)Field("destination");
        Call("FinishPath");
        Require((bool)Call("Ready",0),"First chest navigation");
        Call("ClaimQuest",0);
        Require((int)Call("TrackedQuest")==1&&((string)Call("TrackerLabel",1)).Contains("0/6"),"Wood objective");
        save.questWood=save.wood=6;
        Call("ClaimQuest",1);
        Require(((string)Call("TrackerLabel",2)).Contains("矿石"),"Mining hint");
        save.stone=4;
        Call("NavigateQuest");
        player.position=(Vector3)Field("destination");
        Call("FinishPath");
        Require((string)Field("panel")=="制作"&&Field("craftingSelection").ToString()=="Pickaxe","Pickaxe recipe selection");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        game=new GameObject("Continue check").AddComponent<WorldGame>();
        Call("ReadOpeningSave",JsonUtility.ToJson(old));
        Call("RequestContinue");
        save=(WorldGame.SaveData)Field("data");
        Require((bool)Field("enterRequested")&&save.gold==70&&save.x==13&&save.journey.stock==8,"Continue lost progress");
        Debug.Log("OPENING CHECK PASSED: confirmation, new hero, guidance, workbench and continue.");
    }
    public static void Run()
    {
        WorldCharacterCheck.Run();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        CheckOpening();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=new GameObject("Journey check").AddComponent<WorldGame>();
        object Call(string name,params object[] args)=>typeof(WorldGame).GetMethod(name,Flags).Invoke(game,args);
        object Field(string name)=>typeof(WorldGame).GetField(name,Flags).GetValue(game);
        Call("Start");
        var save=(WorldGame.SaveData)Field("data");
        var j=save.journey;
        Require(j.cells.Count>0,"Start area not discovered");
        var player=(Transform)Field("player");
        Require((int)Call("Sector",Vector3.zero)==779,"Existing discovery ID changed");
        Require((int)Call("Sector",new Vector3(-240,0,0))!=(int)Call("Sector",new Vector3(240,0,-12)),"Frontier ID collision");
        Call("OpenCharacter");
        var portrait=(RenderTexture)Field("portrait");
        Require(portrait!=null&&portrait.IsCreated(),"Hero portrait missing");
        var oldTarget=RenderTexture.active;
        RenderTexture.active=portrait;
        var image=new Texture2D(portrait.width,portrait.height,TextureFormat.RGBA32,false);
        image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);
        image.Apply();
        System.IO.Directory.CreateDirectory("Builds");
        System.IO.File.WriteAllBytes("Builds/hero-portrait.png",image.EncodeToPNG());
        Require(image.GetPixel(image.width/2,image.height/2).a>.5f,"Empty character render");
        RenderTexture.active=oldTarget;
        UnityEngine.Object.DestroyImmediate(image);
        Call("CloseInventory");
        Call("Attack",true);
        Call("PoseRanger",.12f);
        Require(Quaternion.Angle(((MeshRenderer)Field("swordRenderer")).transform.localRotation,Quaternion.identity)>35,"Missing manual swing");
        Call("CastSkill",0);
        Call("PoseRanger",.24f);
        Require(Quaternion.Angle(((Transform)Field("ranger")).localRotation,Quaternion.identity)>90,"Missing spin");
        Call("PoseRanger",.6f);
        Require(((Transform)Field("ranger")).localRotation==Quaternion.identity,"Stuck in spin");
        j.stock=0;j.production=0;j.villagers=1;j.buildings.Clear();
        Call("Produce",120f);
        Require(j.stock==2,"Production rate");
        j.buildings.Add(new WorldGame.Building{type=3});
        Call("Produce",7200f);
        Require(j.stock==30,"Storage cap");
        j.clock=120;
        Call("UpdateSeason");
        Require((bool)Field("night"),"Night cycle");
        Require(!(bool)Field("weatherEnabled")&&(int)Field("weather")==0,"Weather during tutorial");
        player.position=new Vector3(40,1,8);
        Call("UpdateSeason");
        Require((bool)Field("weatherEnabled")&&(int)Field("weather")==1,"Boss weather missing");
        player.position=Vector3.up;
        save.claimedQuests=1<<11;
        Call("UpdateSeason");
        Require((bool)Field("weatherEnabled"),"Missing late weather");
        save.claimedQuests=0;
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
        save.gold=8;
        Call("ToggleCave");
        Require((string)Call("NearbyAction")=="离开副本","Missing exit interaction");
        Call("DefeatHero");
        Call("DefeatHero");
        Require((bool)Field("defeated")&&(float)Field("health")==0&&save.gold==3,"Death state or double penalty");
        Call("ReviveHero");
        Require(!(bool)Field("defeated")&&!(bool)Field("underground")&&player.position==Vector3.up&&(float)Field("health")==100,"Revive failed");
        Debug.Log("HERO CHECK PASSED: portrait, attack, spin, weather, interaction, defeat and revive.");
        Debug.Log("JOURNEY CHECK PASSED: dungeons, discovery, production, warehouse, night, dodge, boss phase, combo, save.");
        WorldRenderCheck.Capture();
    }
}
