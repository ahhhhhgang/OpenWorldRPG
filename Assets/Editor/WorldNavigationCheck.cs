using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WorldNavigationCheck
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Call(WorldGame game,string name,params object[] args)
    {
        return typeof(WorldGame).GetMethod(name,Flags).Invoke(game,args);
    }
    static object Get(WorldGame game,string name)
    {
        return typeof(WorldGame).GetField(name,Flags).GetValue(game);
    }
    static void Require(bool condition,string message)
    {
        if(!condition)throw new Exception(message);
    }
    public static void Run()
    {
        WorldVisualSetup.Prepare();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=new GameObject("Navigation check").AddComponent<WorldGame>();
        Call(game,"Start");
        var save=new WorldGame.SaveData();
        typeof(WorldGame).GetField("data",Flags).SetValue(game,save);
        var player=(Transform)Get(game,"player");
        Vector3 from=FindWalkable(game,new Vector3(-1,1,7));
        Vector3 to=FindWalkable(game,new Vector3(15,1,7));
        Require(!(bool)Call(game,"SegmentClear",from,to),"Expected lake to block direct movement.");
        object[] args={from,to,null};
        Require((bool)Call(game,"TryPlanPath",args),"A* route around first lake was not found.");
        var path=(List<Vector3>)args[2];
        Require(path.Count>1,"Expected more than one waypoint around the lake.");
        var previous=from;
        foreach(var point in path){Require((bool)Call(game,"SegmentClear",previous,point),"Path segment crosses an obstacle.");previous=point;}
        Require(Vector3.Distance(previous,to)<.05f,"Path did not end at the requested position.");
        Require(!(bool)Call(game,"Allowed",new Vector3(55,1,0)),"Locked forest was incorrectly accessible.");
        Require((bool)Call(game,"Allowed",new Vector3(-43,1,0)),"Expanded meadow unavailable.");

        player.position=new Vector3(0,1,0);
        var frontier=FindWalkable(game,new Vector3(-224,1,22));
        object[] west={player.position,frontier,null};
        Require((bool)Call(game,"TryPlanPath",west),"Western frontier is isolated.");
        Call(game,"ApproachWorkbench");
        Require((bool)Get(game,"movingToTarget"),"Workbench should be reachable from camp.");
        var stationPath=(List<Vector3>)Get(game,"waypoints");
        Require(stationPath.Count>0,"Workbench route missing.");
        player.position=stationPath[stationPath.Count-1];
        Call(game,"FinishPath");
        Require((string)Get(game,"panel")=="制作","Workbench arrival did not open crafting.");
        Call(game,"CloseInventory");
        player.position=new Vector3(0,1,0);
        object tree=null;
        foreach(var node in (IEnumerable)Get(game,"nodes"))
        {
            var type=node.GetType();
            if((string)type.GetField("type").GetValue(node)=="木材" &&
                Vector3.Distance((Vector3)type.GetField("position").GetValue(node),new Vector3(-3,0,5))<.05f){tree=node;break;}
        }
        Require(tree!=null,"Starting tree was not generated.");
        CheckToolPoses(game,player);
        player.position=new Vector3(0,1,0);
        Call(game,"BeginGather",tree);
        Require((bool)Get(game,"movingToTarget"),"Resource tap should start navigation.");
        Call(game,"Attack",true);
        Require(Get(game,"gatherTarget")==null&&!(bool)Get(game,"movingToTarget"),"Attack retained resource route.");
        Call(game,"BeginGather",tree);
        Require(Get(game,"gatherTarget")==null,"Resource accepted during combat.");
        typeof(WorldGame).GetField("combatUntil",Flags).SetValue(game,Time.time-1);
        Call(game,"BeginGather",tree);
        var gatherPath=(List<Vector3>)Get(game,"waypoints");
        Require(gatherPath.Count>0,"Gather path missing.");
        previous=player.position;
        foreach(var point in gatherPath){Require((bool)Call(game,"SegmentClear",previous,point),"Gather path crosses an obstacle.");previous=point;}
        player.position=previous;
        Call(game,"FinishPath");
        Require((bool)Get(game,"gathering"),"Arrival did not start gathering.");
        Call(game,"FocusCombat");
        Require(!(bool)Get(game,"gathering")&&Get(game,"gatherTarget")==null,"Combat failed to interrupt active gathering.");
        typeof(WorldGame).GetField("combatUntil",Flags).SetValue(game,Time.time-1);
        Call(game,"BeginGather",tree);
        float duration=(float)Get(game,"gatherDuration");
        Call(game,"TickGather",duration+.1f);
        Require(save.wood==2,"Gathering did not award expected wood.");
        Require(save.questWood==2,"Wood collection did not advance the quest.");
        Require(!((GameObject)tree.GetType().GetField("obj").GetValue(tree)).activeSelf,"Harvested node remained active.");
        Require(!(bool)Get(game,"gathering"),"Gather state did not complete.");
        tree.GetType().GetField("respawn").SetValue(tree,Time.time-1);
        player.position=Vector3.up;
        Call(game,"RespawnResources");
        Require(((GameObject)tree.GetType().GetField("obj").GetValue(tree)).activeSelf,"Depleted resource failed to respawn.");
        const BindingFlags ui=BindingFlags.Static|BindingFlags.NonPublic;
        var buttons=new List<Rect>();
        foreach(string name in new[]{"MenuCenters","SkillCenters"})
            foreach(var c in (Vector2[])typeof(WorldGame).GetField(name,ui).GetValue(null))
                buttons.Add((Rect)typeof(WorldGame).GetMethod("IconRect",ui).Invoke(null,new object[]{c}));
        buttons.Add((Rect)typeof(WorldGame).GetField("AttackButton",ui).GetValue(null));
        buttons.Add((Rect)typeof(WorldGame).GetField("InteractionRect",ui).GetValue(null));
        for(int i=0;i<buttons.Count;i++){
            Require(buttons[i].xMin>=0&&buttons[i].xMax<=720&&buttons[i].yMax<=1280,"Icon clipped");
            for(int j=0;j<i;j++)Require(!buttons[i].Overlaps(buttons[j]),"Overlapping icon hit areas "+i+" and "+j);
        }
        Debug.Log("FOCUS CHECK PASSED: interrupt gathering, prevent restart, resume and validate icon layout.");
        Debug.Log("NAVIGATION CHECK PASSED: lake route, blocked gate, expanded map, gather route and wood reward.");
    }

    static void CheckToolPoses(WorldGame game,Transform player)
    {
        int count=0;
        foreach(string resource in new[]{"木材","矿石","药草","鱼"})
        {
            foreach(var node in (IEnumerable)Get(game,"nodes"))
            {
                var type=node.GetType();
                if((string)type.GetField("type").GetValue(node)!=resource) continue;
                var pos=(Vector3)type.GetField("position").GetValue(node);
                if(!(bool)Call(game,"Allowed",pos)) continue;
                var prop=((GameObject)type.GetField("obj").GetValue(node)).transform;
                Vector3 original=prop.position;
                var rotation=prop.rotation;
                player.position=pos+new Vector3(0,1,1.8f);
                Call(game,"BeginGather",node);
                var grip=(Transform)Get(game,"workGrip");
                var sword=(MeshRenderer)Get(game,"swordRenderer");
                Require(grip.gameObject.activeSelf&&!sword.enabled&&(int)Get(game,"workingTool")==count,
                    "Wrong tool for "+resource);
                var start=grip.rotation;
                float time=(float)Get(game,"gatherDuration");
                Call(game,"TickGather",time*(count==2?.315f:count==3?.55f:.21f));
                Call(game,"PoseRanger",.016f);
                Require(Quaternion.Angle(start,grip.rotation)>15,"Missing swing for "+resource);
                if(count==3) Require(((Transform)Get(game,"floatBob")).gameObject.activeSelf,"Missing bobber");
                Call(game,"CancelMovement");
                Require(!grip.gameObject.activeSelf&&sword.enabled&&prop.position==original&&prop.rotation==rotation,
                    "Incomplete gather cleanup for "+resource);
                if(count==3) Require(!((Transform)Get(game,"fishingLine")).gameObject.activeSelf,"Line still visible");
                count++;
                break;
            }
        }
        Require(count==4,"Some tools not exercised.");
        Debug.Log("TOOL POSE CHECK PASSED: axe, pickaxe, sickle, rod, cancellation.");
    }

    static Vector3 FindWalkable(WorldGame game,Vector3 point)
    {
        if((bool)Call(game,"CanWalk",point))return point;
        for(int r=1;r<=3;r++)
        for(int i=0;i<12;i++)
        {
            float angle=i*Mathf.PI*2/12;
            var p=point+new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);
            if((bool)Call(game,"CanWalk",p))return p;
        }
        throw new Exception("No walkable test point near "+point);
    }
}

