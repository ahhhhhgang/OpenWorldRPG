using System;
using System.Collections;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WorldCombatCheck
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Call(WorldGame game,string method,params object[] args)
    {
        return typeof(WorldGame).GetMethod(method,Flags).Invoke(game,args);
    }
    static object Get(WorldGame game,string field)
    {
        return typeof(WorldGame).GetField(field,Flags).GetValue(game);
    }
    static void Set(WorldGame game,string field,object value)
    {
        typeof(WorldGame).GetField(field,Flags).SetValue(game,value);
    }
    static void Require(bool condition,string message)
    {
        if(!condition)throw new Exception(message);
    }

    public static void Run()
    {
        WorldVisualSetup.Prepare();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=new GameObject("Combat check").AddComponent<WorldGame>();
        Call(game,"Start");
        var save=JsonUtility.FromJson<WorldGame.SaveData>("{\"wood\":2,\"weapon\":0}");
        Set(game,"data",save);
        Call(game,"NormalizeCombat");
        Require(save.autoAttack&&save.combatVersion==1,"Old save should enable auto combat.");
        save.autoAttack=false;
        Call(game,"NormalizeCombat");
        Require(!save.autoAttack,"Saved auto-combat preference was reset.");
        save.autoAttack=true;

        var player=(Transform)Get(game,"player");
        player.position=new Vector3(0,1,0);
        Require((bool)Call(game,"OnRoad",new Vector3(48,0,0)) &&
                (bool)Call(game,"OnRoad",new Vector3(-10,0,-10)) &&
                !(bool)Call(game,"OnRoad",new Vector3(7,0,7)),"Road junction or lake exclusion failed.");
        object target=null,guardian=null,shooter=null;
        foreach(var e in (IEnumerable)Get(game,"enemies"))
        {
            Type type=e.GetType();
            bool boss=(bool)type.GetField("boss").GetValue(e);
            int region=(int)type.GetField("region").GetValue(e);
            if(boss&&region==0)guardian=e;
            if(!boss&&region==0)
            {
                if(type.GetField("kind").GetValue(e).ToString()=="Seedling") shooter=e;
                else if(target==null) target=e;
            }
            if(!boss)((GameObject)type.GetField("obj").GetValue(e)).SetActive(false);
        }
        Require(shooter!=null,"No ranged monster spawned.");
        var kind=shooter.GetType().GetField("kind").GetValue(shooter);
        float shotHealth=(float)Get(game,"health");
        Call(game,"FireShot",kind,new Vector3(0,0,2),player.position,5);
        Call(game,"TickShots",.1f);
        Require((float)Get(game,"health")==shotHealth,"Shot hit before arrival.");
        player.position=Vector3.right*2;
        Call(game,"TickShots",1.6f);
        Require((float)Get(game,"health")==shotHealth,"Shot followed a sidestep.");
        player.position=Vector3.up;
        Call(game,"FireShot",kind,new Vector3(0,0,2),player.position,5);
        Call(game,"TickShots",.7f);
        Call(game,"TickShots",.2f);
        Require((float)Get(game,"health")==shotHealth-5,"Shot must hit exactly once.");
        Set(game,"health",shotHealth);
        Require(target!=null,"Meadow monster was not spawned.");
        var enemyType=target.GetType();
        var obj=(GameObject)enemyType.GetField("obj").GetValue(target);
        obj.SetActive(true);
        CheckMotion(game,target,obj);
        obj.transform.position=new Vector3(0,0,2);
        enemyType.GetField("home").SetValue(target,obj.transform.position);
        Call(game,"ResetMotion",target,obj.transform.position);
        enemyType.GetField("hp").SetValue(target,100f);
        enemyType.GetField("max").SetValue(target,100f);
        foreach(var i in new[]{0,1,2,3})((float[])Get(game,"spawnTimers"))[i]=99;
        Set(game,"attackTimer",0f);
        Call(game,"TickCombat",.05f);
        Require((float)enemyType.GetField("hp").GetValue(target)<100,"Auto attack did not damage a monster in range.");
        var pose=new MaterialPropertyBlock();
        obj.GetComponent<MeshRenderer>().GetPropertyBlock(pose);
        Require(pose.GetVector("_LimbPose").w>0,"Hit reaction was not rendered.");
        Require(((ICollection)Get(game,"combatEffects")).Count>0,"Attack visual effects missing.");
        Require(((ICollection)Get(game,"damageTexts")).Count>0,"Damage number missing.");

        save.autoAttack=false;
        float hp=(float)enemyType.GetField("hp").GetValue(target);
        Set(game,"attackTimer",0f);
        Call(game,"TickCombat",.01f);
        Require((float)enemyType.GetField("hp").GetValue(target)==hp,"Auto attack did not respect disabled toggle.");
        Vector2 center=(Vector2)Call(game,"MapPoint",player.position);
        Vector2 ahead=(Vector2)Call(game,"MapPoint",player.position+new Vector3(2,0,2));
        Require(ahead.y<center.y&&ahead.x==center.x,"Map heading differs from camera.");
        Call(game,"UpdateMapTerrain");
        Require(Get(game,"mapTerrain") is Texture2D,"Missing minimap terrain.");
        Set(game,"wideMap",true);
        Call(game,"UpdateMapTerrain");
        Require((float)Get(game,"terrainRadius")==115f,"Map zoom failed.");
        int attack=(int)Call(game,"TotalAttack");
        Call(game,"CastSkill",0);
        Call(game,"CastSkill",0);
        Require((float)enemyType.GetField("hp").GetValue(target)==hp-2*attack,"Area damage or cooldown failed.");
        Call(game,"CastSkill",1);
        Require((float)enemyType.GetField("hp").GetValue(target)==hp-5*attack,"Strong shot failed.");
        Set(game,"health",90f);
        Call(game,"CastSkill",2);
        Require((float)Get(game,"health")==100f,"Healing cap failed.");
        enemyType.GetField("hp").SetValue(target,1f);
        Set(game,"attackTimer",0f);
        Call(game,"Attack",true);
        Require(!obj.activeSelf&&save.gold>0&&save.xp>0,"Enemy death/reward failed.");
        int gold=save.gold;
        Call(game,"DefeatEnemy",target);
        Require(save.gold==gold,"Enemy reward was granted twice.");

        int before=(int)Call(game,"CountMonsters",0);
        ((float[])Get(game,"spawnTimers"))[0]=0;
        Call(game,"TickCombat",.1f);
        Require((int)Call(game,"CountMonsters",0)>before,"Spawn timer did not create a monster.");
        for(int i=0;i<30;i++)Call(game,"SpawnRegular",0);
        Require((int)Call(game,"CountMonsters",0)==18,"Regional spawn cap was not enforced.");
        for(int weapon=0;weapon<5;weapon++)Call(game,"ShowWeaponEffect",weapon,player.position,new Vector3(0,0,2));
        Require(((ICollection)Get(game,"combatEffects")).Count>=10,"Weapon effects were not generated for all weapons.");

        if(guardian==null)throw new Exception("Grassland guardian was not present in the test world.");
        Call(game,"DefeatEnemy",guardian);
        Require(save.forest,"Guardian defeat did not unlock forest.");
        Debug.Log("COMBAT CHECK PASSED: auto/manual attacks, toggle, damage effects, rewards, spawn timer/cap and guardian.");
        WorldCraftingCheck.Run();
    }

    static void CheckMotion(WorldGame game,object enemy,GameObject obj)
    {
        Vector3 home=obj.transform.position;
        bool moved=false;
        for(int tick=0;tick<320;tick++)
        {
            Vector3 before=obj.transform.position;
            Call(game,"Patrol",enemy,.05f);
            Vector3 after=obj.transform.position;
            if(before!=after) moved=true;
            Require((bool)Call(game,"SegmentClear",before,after),"Patrol crossed an obstacle.");
            Require(Vector3.Distance(home,after)<3.6f,"Patrol left the home area.");
            Call(game,"PoseMonster",enemy,.05f);
            Require(obj.transform.position==after,"Animation changed the hit position.");
        }
        Require(moved,"Monster never left its idle pose.");
        var weights=new System.Collections.Generic.List<Vector4>();
        var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
        mesh.GetUVs(0,weights);
        Require(weights.Count==mesh.vertexCount && weights[0].x==0 && weights[weights.Count-1].x==1,
            "Body and shadow need distinct motion weights.");
    }
}
