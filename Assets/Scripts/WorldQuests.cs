using UnityEngine;

public partial class WorldGame
{
    enum Goal { Chest, Wood, Pick, Forest, Coast, Kills, Desert, Ocean, Bosses, AllChests }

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
    const int StoryCount=5;
    static readonly Quest[] Quests={
        new Quest(Goal.Chest,"开启首个宝箱","点击营地右侧的金色宝箱，角色会自动走近开启。",1,15,5),
        new Quest(Goal.Wood,"采集木材","点击树木采集。已用于制作的木材也计入进度。",6,20,10),
        new Quest(Goal.Pick,"制作石质镐","收集木材和矿石各4个，在制作中升级镐。",1,25,15,1),
        new Quest(Goal.Forest,"击败草原守卫","沿草原东侧寻找守卫，击败后解锁森林。",1,40,20,2),
        new Quest(Goal.Coast,"击败森林守卫","进入森林，击败守卫以解锁海岸和雪地。",1,60,30,2),
        new Quest(Goal.Kills,"击败野怪","击败任意区域的普通怪物。",10,35,15,1),
        new Quest(Goal.Desert,"击败平原守卫","前往草原西侧的平原，击败守卫解锁沙漠。",1,50,25,2),
        new Quest(Goal.Ocean,"击败海岸守卫","前往海岸，击败守卫解锁海洋。",1,70,30,2),
        new Quest(Goal.Bosses,"挑战三大首领","击败霜冠鹿王、赤焰不死鸟和深海龙君。",3,180,90,5),
        new Quest(Goal.AllChests,"寻找全部宝箱","每个地表区域有一个宝箱，三大首领各守护一个王冠宝箱。",10,200,100,5)
    };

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
            case Goal.Bosses:
                int defeated=0;
                foreach(var den in Dens) if(BossDefeated(den.region)) defeated++;
                return defeated;
            default:return 0;
        }
    }

    bool Claimed(int index) => (data.claimedQuests & (1<<(int)Quests[index].goal))!=0;
    bool QuestUnlocked(int index) => index==0 || index>=StoryCount || Claimed(index-1);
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
        bool leveled=GainExperience(quest.xp);
        Save();
        Tell("已领取 "+RewardText(quest)+(leveled?"  升级！":""));
    }

    static string RewardText(Quest quest) => "金币+"+quest.gold+"  经验+"+quest.xp+
        (quest.potions>0?"  药剂+"+quest.potions:"");

    string Objective(int index)
    {
        Quest quest=Quests[index];
        return quest.title+"  "+Mathf.Min(quest.target,QuestProgress(quest.goal))+"/"+quest.target;
    }

    void DrawQuestTracker()
    {
        int tracked=TrackedQuest();
        int ready=0;
        for(int i=0;i<Quests.Length;i++) if(Ready(i)) ready++;
        bool open=InventoryButton(new Rect(494,46,184,72),ready>0?"任务  "+ready+"可领":"任务",ready>0);
        if(messageTime<=0 && tracked>=0)
        {
            string label=(tracked<StoryCount?"主线  ":"支线  ")+Objective(tracked);
            if(Ready(tracked)) label+="  可领取";
            open|=InventoryButton(new Rect(20,188,680,56),label,Ready(tracked));
        }
        if(!open) return;
        CancelMovement();
        sideQuests=tracked>=StoryCount;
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
        int first=sideQuests?StoryCount:0;
        int end=sideQuests?Quests.Length:StoryCount;
        for(int i=first;i<end;i++)
        {
            Quest quest=Quests[i];
            float y=357+(i-first)*173;
            bool ready=Ready(i);
            Fill(new Rect(40,y,640,162),i==tracked?SelectedColor:CardColor);
            GUI.Label(new Rect(56,y+4,435,42),Objective(i),inventoryText);
            GUI.Label(new Rect(56,y+46,430,66),quest.hint,inventorySmall);
            DrawItemIcon(new Rect(56,y+110,36,36),ItemId.Gold);
            GUI.Label(new Rect(96,y+108,245,40),"+"+quest.gold+"   经验+"+quest.xp,inventorySmall);
            if(quest.potions>0)
            {
                DrawItemIcon(new Rect(344,y+110,36,36),ItemId.Potion);
                GUI.Label(new Rect(384,y+108,105,40),"+"+quest.potions,inventorySmall);
            }
            float progress=Mathf.Clamp01((float)QuestProgress(quest.goal)/quest.target);
            Fill(new Rect(40,y+157,640*progress,5),AccentColor);
            Rect button=new Rect(500,y+44,162,72);
            if(Claimed(i)) GUI.Label(button,"已领取",inventoryCenter);
            else if(!QuestUnlocked(i)) GUI.Label(button,"未解锁",inventoryCenter);
            else if(ready)
            {
                if(InventoryButton(button,"领取",true)) ClaimQuest(i);
            }
            else if(i==tracked) GUI.Label(button,"追踪中",inventoryCenter);
            else if(InventoryButton(button,"追踪",false))
            {
                data.trackedGoal=(int)quest.goal;
                CloseInventory();
                return;
            }
        }
    }
}
