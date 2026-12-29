using System;
using System.Reflection;
using UnityEngine;

public static class WorldCharacterCheck
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Call(WorldGame game,string method,params object[] args)=>typeof(WorldGame).GetMethod(method,Flags).Invoke(game,args);
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static object Attribute(string name)=>Enum.Parse(typeof(WorldGame).GetNestedType("CharacterAttribute",BindingFlags.NonPublic),name);
    public static void Run()
    {
        var game=new GameObject("Character check").AddComponent<WorldGame>();
        var field=typeof(WorldGame).GetField("data",Flags);
        var save=new WorldGame.SaveData{xp=59,levelVersion=1};
        field.SetValue(game,save);
        Call(game,"NormalizeCharacter");
        Require((int)Call(game,"CharacterLevel")==1&&(int)Call(game,"AvailableAttributePoints")==0,"Initial level or points failed.");
        Require(!(bool)Call(game,"AllocateAttribute",Attribute("Strength")),"Spent unavailable points.");
        Require((bool)Call(game,"GainExperience",1),"Level boundary failed.");
        Require((int)Call(game,"CharacterLevel")==2&&(int)Call(game,"AvailableAttributePoints")==3,"Level reward failed.");
        Require((int)Call(game,"MaxHealth")==105,"Level health failed.");
        Require((bool)Call(game,"AllocateAttribute",Attribute("Strength"))&&(int)Call(game,"TotalAttack")==15,"Strength failed.");
        Require((bool)Call(game,"AllocateAttribute",Attribute("Vitality"))&&(int)Call(game,"MaxHealth")==115,"Vitality failed.");
        Require((bool)Call(game,"AllocateAttribute",Attribute("Endurance"))&&(int)Call(game,"TotalDefense")==1,"Endurance failed.");
        Require(!(bool)Call(game,"AllocateAttribute",Attribute("Agility")),"Overspent points.");
        Require((bool)Call(game,"GainExperience",165)&&(int)Call(game,"CharacterLevel")==4&&(int)Call(game,"AvailableAttributePoints")==6,"Multiple level reward failed.");
        Require((bool)Call(game,"AllocateAttribute",Attribute("Agility"))&&(float)Call(game,"MoveSpeed")>5f,"Agility failed.");
        field.SetValue(game,JsonUtility.FromJson<WorldGame.SaveData>(JsonUtility.ToJson(save)));
        Call(game,"NormalizeCharacter");
        Require((int)Call(game,"AvailableAttributePoints")==5&&(int)Call(game,"TotalDefense")==1,"Save round trip failed.");
        field.SetValue(game,JsonUtility.FromJson<WorldGame.SaveData>("{\"xp\":90}"));
        Call(game,"NormalizeCharacter");
        Require((int)Call(game,"CharacterLevel")==4&&(int)Call(game,"AvailableAttributePoints")==9,"Legacy experience migration failed.");
        var migrated=(WorldGame.SaveData)field.GetValue(game);
        Call(game,"NormalizeCharacter");
        Require(migrated.xp==225,"Migration must run once");
        Call(game,"GainExperience",int.MaxValue);
        Require((int)Call(game,"CharacterLevel")==30&&migrated.xp==7830,"Cap or overflow");
        Require(!(bool)Call(game,"GainExperience",100)&&migrated.xp==7830&&(int)Call(game,"AvailableAttributePoints")==87,"Reward after cap");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
        Debug.Log("CHARACTER CHECK PASSED: level boundary, multiple levels, attributes, health, save and legacy experience.");
        WorldEquipmentCheck.Run();
    }
}
