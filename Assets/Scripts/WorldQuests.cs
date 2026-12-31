using UnityEngine;

public partial class WorldGame
{
    enum Goal { Chest, Wood, Pick, Forest, Coast, Kills, Desert, Ocean, Bosses, AllChests, Mine, Stag, Phoenix, Hydra, Inferno, Dragon }

    sealed class Quest
    {
        public readonly Goal goal;
        public readonly string title,hint;
        public readonly int target,gold,xp,potions;

        public Quest(Goal goal,string title,string hint,int target,int gold,int xp,int potions=0)
        {
            this.goal=goal;
            this.title=title;
            this.hint=hint;
            this.target=target;
            this.gold=gold;
            this.xp=xp;
            this.potions=potions;
        }
    }

    // Goal numbers are permanent save IDs. Display order determines the main story.
    const int StoryCount=13, ChaptersPerPage=3;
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

    bool sideQuests;

    int QuestProgress(Goal goal)
    {
        switch(goal)
        {
            case Goal.Chest:
            case Goal.AllChests:
                int opened=0;
                foreach(var site in Sites)
                    if((data.openedChests & (1<<site.id))!=0) opened++;
                return opened;
            case Goal.Wood:return data.questWood;
            case Goal.Pick:return data.pickLevel>=2?1:0;
            case Goal.Forest:return data.forest?1:0;
            case Goal.Coast:return data.coast?1:0;
            case Goal.Kills:return data.questKills;
            case Goal.Desert:return data.desert?1:0;
            case Goal.Ocean:return data.ocean?1:0;
            case Goal.Mine:return data.dungeonVictories&1;
            case Goal.Hydra:return (data.dungeonVictories>>1)&1;
            case Goal.Inferno:return (data.dungeonVictories>>2)&1;
            case Goal.Stag:return BossDefeated(5)?1:0;
            case Goal.Phoenix:return BossDefeated(6)?1:0;
            case Goal.Dragon:return BossDefeated(7)?1:0;
            case Goal.Bosses:
                int defeated=0;
                foreach(var den in Dens) if(BossDefeated(den.region)) defeated++;
                return defeated;
            default:return 0;
        }
    }

    bool Claimed(int index) => (data.claimedQuests & (1<<(int)Quests[index].goal))!=0;
    bool QuestUnlocked(int index) => index>=StoryCount || index<=CurrentChapter();
    bool Ready(int index) => !Claimed(index) && QuestUnlocked(index) &&
        QuestProgress(Quests[index].goal)>=Quests[index].target;

    int TrackedQuest()
    {
        int fallback=-1;
        for(int i=0;i<Quests.Length;i++)
        {
            if(Claimed(i) || !QuestUnlocked(i)) continue;
            if((int)Quests[i].goal==data.trackedGoal) return i;
            if(fallback<0) fallback=i;
        }
        return fallback;
    }

    void ClaimQuest(int index)
    {
        if(!Ready(index)) return;
        var quest=Quests[index];
        data.claimedQuests|=1<<(int)quest.goal;
        data.gold+=quest.gold;
        data.potions+=quest.potions;
        int xp=Awardable(quest.xp);
        bool leveled=GainExperience(xp);
        if(index<StoryCount){
            int next=CurrentChapter();
            chapterPage=Mathf.Min(next,StoryCount-1)/ChaptersPerPage;
            if(next<StoryCount)data.trackedGoal=(int)Quests[next].goal;
            else Celebrate("归航 · 主线完结");
        }
        Save();
        Tell("已领取 "+RewardText(quest,xp)+(leveled?"  升级！":""));
    }

    static string RewardText(Quest quest,int xp) => "金币+"+quest.gold+(xp>0?"  经验+"+xp:"  已满级")+
        (quest.potions>0?"  药剂+"+quest.potions:"");

    string Objective(int index)
    {
        Quest quest=Quests[index];
        return quest.title+"  "+Mathf.Min(quest.target,QuestProgress(quest.goal))+"/"+quest.target;
    }

    string TrackerLabel(int index)
    {
        var quest=Quests[index];
        if(Ready(index))return quest.title+"  ·  可领取奖励";
        if(index<StoryCount && trial.Count==0)
        {
            if(underground && (index<3 || (quest.goal==Goal.Mine && dungeon!=0)))return "走到蓝色出口，点「离开副本」";
            switch(quest.goal)
            {
                case Goal.Chest:return chestTarget!=null?"正在前往金箱，到达后自动开启":"点营地金箱，或点「前往」";
                case Goal.Wood:return "点树木采集木材  "+data.questWood+"/"+quest.target;
                case Goal.Pick:
                    var cost=ToolUpgradeCost(1);
                    if(data.wood<cost.wood)return "制作石质镐  ·  还需木材 ×"+(cost.wood-data.wood);
                    if(data.stone<cost.stone)return "点岩石采矿  ·  还需矿石 ×"+(cost.stone-data.stone);
                    return "材料齐了，点「制作」升级镐";
                case Goal.Mine:return underground?"按住攻击，翻滚躲避守卫":"点「前往」进入矿洞挑战守卫";
            }
        }
        return (index<StoryCount?"主线  ":"支线  ")+Objective(index);
    }

    void DrawQuestTracker()
    {
        int tracked=TrackedQuest();
        int ready=0;
        for(int i=0;i<Quests.Length;i++) if(Ready(i)) ready++;
        bool open=InventoryButton(new Rect(494,46,184,72),ready>0?"任务  "+ready+"可领":"任务",ready>0);
        if(messageTime<=0 && tracked>=0)
        {
            open|=InventoryButton(new Rect(20,188,530,56),TrackerLabel(tracked),Ready(tracked));
            if(InventoryButton(new Rect(558,188,142,56),Ready(tracked)?"领奖":"前往",true)){
                if(Ready(tracked)){ClaimQuest(tracked);return;}
                else {CancelMovement();NavigateQuest();return;}
            }
        }
        if(!open) return;
        CancelMovement();
        sideQuests=tracked>=StoryCount;
        chapterPage=Mathf.Min(CurrentChapter(),StoryCount-1)/ChaptersPerPage;
        panel="任务";
    }

    void DrawJournal()
    {
        PrepareInventoryStyles();
        Fill(new Rect(20,254,680,996),PanelColor);
        bool storyReady=false,sideReady=false;
        for(int i=0;i<Quests.Length;i++)
        {
            if(i<StoryCount) storyReady|=Ready(i);
            else sideReady|=Ready(i);
        }
        if(InventoryButton(new Rect(40,275,230,66),storyReady?"主线 · 可领":"主线",!sideQuests)) sideQuests=false;
        if(InventoryButton(new Rect(280,275,230,66),sideReady?"支线 · 可领":"支线",sideQuests)) sideQuests=true;
        if(InventoryButton(new Rect(530,275,150,66),"关闭",false)){CloseInventory();return;}
        int tracked=TrackedQuest();
        int last=(StoryCount-1)/ChaptersPerPage;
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
            GUI.Label(new Rect(62,716,596,290),"尾声 · 回家的灯\n\n三枚灯镜合拢，海雾散开。阿岚跳下最后一艘渔船，把红围巾系回你的肩头。\n“那晚我在海上，只看得见你守住的那一点火。”\n从此，每当夜幕降临，海岸和营地的灯总会一同亮起。",inventoryText);
        for(int i=first;i<end;i++)
        {
            Quest quest=Quests[i];
            float y=450+(i-first)*220;
            bool ready=Ready(i);
            Fill(new Rect(40,y,640,208),i==tracked?SelectedColor:CardColor);
            GUI.Label(new Rect(56,y+4,435,42),(sideQuests?"":(i+1)+" · ")+Objective(i),inventoryText);
            GUI.Label(new Rect(56,y+46,425,103),QuestUnlocked(i)||Claimed(i)?quest.hint:"完成前一章后揭晓",inventorySmall);
            DrawItemIcon(new Rect(56,y+152,36,36),ItemId.Gold);
            GUI.Label(new Rect(96,y+150,245,40),"+"+quest.gold+(data.xp>=MaxXp?"   已满级":"   经验+"+Awardable(quest.xp)),inventorySmall);
            if(quest.potions>0)
            {
                DrawItemIcon(new Rect(344,y+152,36,36),ItemId.Potion);
                GUI.Label(new Rect(384,y+150,105,40),"+"+quest.potions,inventorySmall);
            }
            float progress=Mathf.Clamp01((float)QuestProgress(quest.goal)/quest.target);
            Fill(new Rect(40,y+203,640*progress,5),AccentColor);
            Rect button=new Rect(500,y+44,162,72);
            if(Claimed(i)) GUI.Label(button,"已领取",inventoryCenter);
            else if(!QuestUnlocked(i)) GUI.Label(button,"未解锁",inventoryCenter);
            else if(ready)
            {
                if(InventoryButton(button,"领取",true)){ClaimQuest(i);return;}
            }
            else if(InventoryButton(button,i==tracked?"前往":"追踪前往",i==tracked))
            {
                data.trackedGoal=(int)quest.goal;
                CloseInventory();
                NavigateQuest();
                return;
            }
        }
    }
}
