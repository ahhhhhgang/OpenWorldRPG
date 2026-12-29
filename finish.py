exec(open('../../story.py',encoding='utf-8-sig').read().split("s=load('Game')")[0])
s=load('Guide').replace('        if(underground){Tell("请先离开矿洞");return;}','''        int zone=goal==Goal.Mine?0:goal==Goal.Hydra?1:goal==Goal.Inferno?2:-1;
        if(trial.Count>0){Tell("请先结束营地挑战");return;}
        CancelMovement();
        if(underground&&zone!=dungeon){
            panel="";
            StartGroundMovement(new Vector3(CaveX,1,0));
            Tell("已指向蓝色出口，互动离开后再点前往");
            return;
        }
        if(zone>=0&&!underground){dungeon=zone;ToggleCave();}''').replace('int region=goal==Goal.Forest?0:goal==Goal.Coast?1:goal==Goal.Desert?4:goal==Goal.Ocean?2:-1;', '''int region=zone>=0?3:goal==Goal.Forest?0:goal==Goal.Coast?1:goal==Goal.Desert?4:
                goal==Goal.Ocean?2:goal==Goal.Stag?5:goal==Goal.Phoenix?6:goal==Goal.Dragon?7:-1;''').replace('if(nearest!=null){StartGroundMovement(nearest.obj.transform.position+Vector3.up);return;}','''if(nearest!=null&&TryApproach(nearest.obj.transform.position,1.9f,out var route,out var end)){
                SetPath(route,end);
                Tell("前往 "+EnemyName(nearest));
                return;
            }''')
save(s)
s=load('../Editor/WorldCharacterCheck.cs').replace('xp=29','xp=59,levelVersion=1').replace('"GainExperience",60','"GainExperience",165').replace('        UnityEngine.Object.DestroyImmediate(game.gameObject);','''        var migrated=(WorldGame.SaveData)field.GetValue(game);
        Call(game,"NormalizeCharacter");
        Require(migrated.xp==225,"Migration must run once");
        Call(game,"GainExperience",int.MaxValue);
        Require((int)Call(game,"CharacterLevel")==30&&migrated.xp==7830,"Cap or overflow");
        Require(!(bool)Call(game,"GainExperience",100)&&migrated.xp==7830&&(int)Call(game,"AvailableAttributePoints")==87,"Reward after cap");
        UnityEngine.Object.DestroyImmediate(game.gameObject);''')
save(s)
s=load('../Editor/WorldExplorationCheck.cs').replace('Call(game,"TrackedQuest")==5','Call(game,"TrackedQuest")==13').replace('Call(game,"ClaimQuest",5)','Call(game,"ClaimQuest",13)').replace('for(int i=0;i<10;i++)\n        {\n            if(i==5) continue;', '''save.forest=true;
        save.dungeonVictories=7;
        for(int i=0;i<16;i++)
        {
            if(i==13) continue;''')
save(s)
s=load('../../README.md').replace('每累计 30 点经验升一级','等级上限 30 级。第一级升至第二级需要 60 点经验，之后每级多需 15 点，累计 7830 点满级。旧进度按原等级和经验比例换算，超过上限按满级处理。升级时'.replace('升级时','每次升级')).replace('## 单人冒险','''## 雾海归灯

主线共 13 章。打开任务簿查看守灯人阿岚的故事，点「前往」自动寻路。击败目标后领取章节奖励，继续下一章。副本入口可从任务直接进入，出副本时跟随指引走到蓝色出口并互动。

首领顺序为矿洞守卫、草原守卫、森林守卫、霜冠鹿王、平原守卫、赤焰不死鸟、九头蛇、炎魔领主、海岸守卫、深海龙君。旧存档保留已领取的任务和地表首领进度，原先未记录的副本首领需要重新挑战。

## 单人冒险''')
save(s)
