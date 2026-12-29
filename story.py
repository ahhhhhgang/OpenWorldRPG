from pathlib import Path
def load(name):
 global p,raw
 p=Path(name if '/' in name else 'World'+name+'.cs')
 raw=p.read_bytes()
 return raw.decode('utf8').replace('\r\n','\n')
def save(s):
 if b'\r\n' in raw:s=s.replace('\n','\r\n')
 p.write_bytes(s.encode())
s=load('Game').replace('public int combatVersion;', 'public int combatVersion,levelVersion,dungeonVictories;')
save(s)
s=load('Character').replace('const int ExperiencePerLevel=30;', '''const int LevelCap=30;
    static int LevelCost(int level)=>60+15*(level-1);
    static int LevelStart(int level)=>(level-1)*(120+15*(level-2))/2;
    static readonly int MaxXp=LevelStart(LevelCap);
    int Awardable(int amount)=>Mathf.Clamp(amount,0,MaxXp-data.xp);''').replace('int CharacterLevel()=>1+Mathf.Max(0,data.xp)/ExperiencePerLevel;', '''int CharacterLevel()
    {
        int low=1,high=LevelCap;
        while(low<high){
            int mid=(low+high+1)/2;
            if(LevelStart(mid)<=data.xp)low=mid;else high=mid-1;
        }
        return low;
    }''').replace('data.xp=Mathf.Max(0,data.xp);','''if(data.levelVersion==0){
            int old=Mathf.Max(0,data.xp);
            int level=Mathf.Min(LevelCap,old/30+1);
            data.xp=LevelStart(level)+old%30*LevelCost(level)/30;
            data.levelVersion=1;
        }
        data.xp=Mathf.Clamp(data.xp,0,MaxXp);''').replace('data.xp=(int)System.Math.Min(int.MaxValue,(long)data.xp+amount);','data.xp+=Awardable(amount);').replace('等级 "+CharacterLevel()+"    累计经验','等级 "+CharacterLevel()+" / "+LevelCap+"    累计经验').replace('int progress=data.xp%ExperiencePerLevel;', '''int level=CharacterLevel(),cost=LevelCost(level);
        int progress=level==LevelCap?cost:data.xp-LevelStart(level);''').replace('(float)ExperiencePerLevel','(float)cost').replace('"升级经验 "+progress+" / "+ExperiencePerLevel+"    每级获得 3 点"','level==LevelCap?"已达等级上限 · 仍可强化装备":"升级经验 "+progress+" / "+cost+"    每级获得 3 点"')
save(s)
s=load('Combat').replace('int experience=stats.xp+enemy.region*2;', '''if(enemy.boss&&enemy.region==3)data.dungeonVictories|=1<<dungeon;
        int experience=Awardable(stats.xp+enemy.region*2);''').replace('Tell(message+"  经验+"+experience+', 'Tell(message+(experience>0?"  经验+"+experience:"  已满级")+')
save(s)
s=load('Quests').replace('Bosses, AllChests }','Bosses, AllChests, Mine, Stag, Phoenix, Hydra, Inferno, Dragon }')
a=s.index('    const int StoryCount')
b=s.index('    bool sideQuests;')
s=s[:a]+'''    const int StoryCount=13, ChaptersPerPage=3;
    int chapterPage;
    static readonly Quest[] Quests={
        new Quest(Goal.Chest,"失踪的守灯人","守灯人阿岚一夜未归。去营地右侧打开金箱，找她的信。",1,15,5),
        new Quest(Goal.Wood,"雨中的信","“别让引航灯熄灭。”墨迹被雨水冲散了。采六份木材，先把火生起来。",6,20,10),
        new Quest(Goal.Pick,"藏在灰里的地图","火光烤出信上的暗纹。集齐木材、矿石各四份，制作石质镐，打开地底的路。",1,25,15,1),
        new Quest(Goal.Mine,"矿洞守卫","矿壁传来三声轻敲，是阿岚的暗号。击败矿洞守卫，取回她留下的灯芯。",1,35,25,2),
        new Quest(Goal.Forest,"草原守卫","灯芯指向东边。草原守卫身上的黑藤正在收紧，斩断它，打开森林通道。",1,40,20,2),
        new Quest(Goal.Coast,"森林守卫","树梢挂着一截红围巾。解救森林守卫，让它告诉你阿岚去了哪片雪原。",1,60,30,2),
        new Quest(Goal.Stag,"霜冠鹿王","“她带走了灯里的火，想救一艘船。”躲开鹿王的冰环，取回第一枚灯镜。",1,80,45,2),
        new Quest(Goal.Desert,"平原守卫","灯镜照出向西的脚印。平原守卫堵住商道，击败它，跟随驼铃进入沙漠。",1,50,25,2),
        new Quest(Goal.Phoenix,"赤焰不死鸟","沙海里埋着一座旧灯塔。不死鸟衔着第二枚灯镜，在塔顶盘旋。",1,90,55,2),
        new Quest(Goal.Hydra,"九头蛇","两枚灯镜映出一艘搁浅的船。潜入沼泽，击败缠住船锚的九头蛇。",1,100,60,3),
        new Quest(Goal.Inferno,"炎魔领主","船舱里只有一盏冷灯。前往熔火山口，从炎魔领主手中夺回灯火。",1,110,70,3),
        new Quest(Goal.Ocean,"海岸守卫","灯火亮起，海上传来回应。海岸守卫仍困在浓雾中，帮它打开航道。",1,70,30,2),
        new Quest(Goal.Dragon,"深海龙君","阿岚在浪尖举着最后一枚灯镜。躲开龙君的潮汐，替她争取点灯的时间。",1,180,100,5),
        new Quest(Goal.Kills,"击败野怪","击败任意区域的普通怪物。",10,35,15,1),
        new Quest(Goal.Bosses,"三冠纪念章","击败鹿王、不死鸟和深海龙君。",3,180,90,5),
        new Quest(Goal.AllChests,"寻找全部宝箱","每个地表区域有一个宝箱，三大首领各守护一个王冠宝箱。",10,200,100,5)
    };

    int CurrentChapter()
    {
        for(int i=0;i<StoryCount;i++)if(!Claimed(i))return i;
        return StoryCount;
    }

'''+s[b:]
s=s.replace('            case Goal.Bosses:', '''            case Goal.Mine:return data.dungeonVictories&1;
            case Goal.Hydra:return (data.dungeonVictories>>1)&1;
            case Goal.Inferno:return (data.dungeonVictories>>2)&1;
            case Goal.Stag:return BossDefeated(5)?1:0;
            case Goal.Phoenix:return BossDefeated(6)?1:0;
            case Goal.Dragon:return BossDefeated(7)?1:0;
            case Goal.Bosses:''').replace('index==0 || index>=StoryCount || Claimed(index-1)','index>=StoryCount || index<=CurrentChapter()')
s=s.replace('bool leveled=GainExperience(quest.xp);','''int xp=Awardable(quest.xp);
        bool leveled=GainExperience(xp);
        if(index<StoryCount){
            int next=CurrentChapter();
            chapterPage=Mathf.Min(next,StoryCount-1)/ChaptersPerPage;
            if(next<StoryCount)data.trackedGoal=(int)Quests[next].goal;
            else Celebrate("归航 · 主线完结");
        }''').replace('RewardText(quest)','RewardText(quest,xp)').replace('RewardText(Quest quest) => "金币+"+quest.gold+"  经验+"+quest.xp+', 'RewardText(Quest quest,int xp) => "金币+"+quest.gold+(xp>0?"  经验+"+xp:"  已满级")+')
s=s.replace('open|=InventoryButton(new Rect(20,188,680,56),label,Ready(tracked));','''open|=InventoryButton(new Rect(20,188,530,56),label,Ready(tracked));
            if(InventoryButton(new Rect(558,188,142,56),Ready(tracked)?"领奖":"前往",true)){
                if(Ready(tracked))open=true;
                else {CancelMovement();NavigateQuest();return;}
            }''').replace('sideQuests=tracked>=StoryCount;', 'sideQuests=tracked>=StoryCount;\n        chapterPage=Mathf.Min(CurrentChapter(),StoryCount-1)/ChaptersPerPage;')
s=s.replace('        int first=sideQuests?StoryCount:0;\n        int end=sideQuests?Quests.Length:StoryCount;', '''        int last=(StoryCount-1)/ChaptersPerPage;
        if(!sideQuests){
            if(InventoryButton(new Rect(40,365,145,60),"上一页",false))chapterPage=Mathf.Max(0,chapterPage-1);
            if(InventoryButton(new Rect(535,365,145,60),"下一页",false))chapterPage=Mathf.Min(last,chapterPage+1);
            GUI.Label(new Rect(188,365,344,60),"雾海归灯   "+(chapterPage+1)+" / "+(last+1),inventoryCenter);
            if(InventoryButton(new Rect(40,1138,640,76),CurrentChapter()==StoryCount?"回看终章":"回到当前章节",false))
                chapterPage=Mathf.Min(CurrentChapter(),StoryCount-1)/ChaptersPerPage;
        }
        int first=sideQuests?StoryCount:chapterPage*ChaptersPerPage;
        int end=sideQuests?Quests.Length:Mathf.Min(StoryCount,first+ChaptersPerPage);
        if(!sideQuests&&chapterPage==last&&CurrentChapter()==StoryCount)
            GUI.Label(new Rect(62,716,596,290),"尾声 · 回家的灯\\n\\n三枚灯镜合拢，海雾散开。阿岚跳下最后一艘渔船，把红围巾系回你的肩头。\\n“那晚我在海上，只看得见你守住的那一点火。”\\n从此，每当夜幕降临，海岸和营地的灯总会一同亮起。",inventoryText);''')
s=s.replace('357+(i-first)*173','450+(i-first)*220').replace('640,162','640,208').replace('Objective(i),inventoryText','(sideQuests?"":(i+1)+" · ")+Objective(i),inventoryText').replace('430,66),quest.hint','425,103),QuestUnlocked(i)||Claimed(i)?quest.hint:"完成前一章后揭晓"').replace('y+110','y+152').replace('y+108','y+150').replace('y+157','y+203').replace('"+"+quest.gold+"   经验+"+quest.xp','"+"+quest.gold+(data.xp>=MaxXp?"   已满级":"   经验+"+Awardable(quest.xp))').replace('if(InventoryButton(button,"领取",true)) ClaimQuest(i);','if(InventoryButton(button,"领取",true)){ClaimQuest(i);return;}').replace('else if(i==tracked) GUI.Label(button,"追踪中",inventoryCenter);\n            else if(InventoryButton(button,"追踪",false))','else if(InventoryButton(button,i==tracked?"前往":"追踪前往",i==tracked))').replace('                CloseInventory();','                CloseInventory();\n                NavigateQuest();')
save(s)

