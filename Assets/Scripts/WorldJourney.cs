using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    [Serializable] public class Journey
    {
        public long saved;
        public float clock, production;
        public int day, week, daily, weekly, kills, claims, seen, floor, pet, outfit, mount, element;
        public bool puzzle,riding, quiet, low, vibrate, marked;
        public Vector3 mark;
        public List<int> cells=new List<int>();
        public List<Building> buildings=new List<Building>();
        public int villagers, stock, filter;
    }
    [Serializable] public class Building {public int type; public Vector3 point;}
    Journey J=>data.journey??(data.journey=new Journey());
    readonly HashSet<int> visited=new HashSet<int>();
    static readonly string[] Filters={"关闭","木材","矿石","药草","鱼"};
    static readonly string[] Buildings={"木屋","铁匠铺","药剂铺","仓库","麦田","药圃","牧场","风车"};
    static readonly string[] Tabs={"营地","锻造","远行","挑战","装扮","设置"};
    static readonly string[] Elements={"烈焰","冰霜","毒素","雷电"};
    static readonly string[] Mounts={"步行","小马","巨狼","鹿","飞龙"};
    int tab, gearIndex;
    float roll,rollReady,shake,freezeFrame;
    Vector3 rollDir;
    readonly HashSet<int> land=new HashSet<int>();
    int Sector(Vector3 p)
    {
        // Keep the original 40-column save IDs. Outer tiles use a separate range.
        int x=Mathf.FloorToInt((p.x+228)/12),z=Mathf.FloorToInt((p.z+228)/12);
        return x>=0&&x<40&&z>=0&&z<40 ? x+40*z : 2000+(x+8)+64*(z+8);
    }
    bool Known(Vector3 p)=>underground||visited.Contains(Sector(p))||PlanarDistance(p,player.position)<9;
    void Discover()
    {
        if(underground)return;
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
        {
            var p=player.position+new Vector3(x*7,0,z*7);
            if(SurfaceRegion(p)<0||!Allowed(p))continue;
            int key=Sector(p);
            if(land.Contains(key)&&visited.Add(key)){J.cells.Add(key);terrainUnlocks=-1;}
        }
    }
    void DrawDiscoveries()
    {
        if(J.marked)MapMarker(J.mark,10,Color.cyan);
        if(J.filter==0)return;
        foreach(var n in nodes)
            if(n.type==Filters[J.filter]&&n.obj.activeSelf&&Known(n.position))MapMarker(n.position,6,Color.green);
    }
    void Calendar()
    {
        int day=(int)(DateTime.Today.Ticks/TimeSpan.TicksPerDay);
        if(J.day!=day){J.day=day;J.daily=0;J.claims&=~1;}
        if(J.week!=day/7){J.week=day/7;J.weekly=0;J.claims&=~2;}
    }
    void StartJourney()
    {
        Calendar();
        for(int x=-Extent;x<=Extent;x++)
        for(int z=-Extent;z<=Extent;z++)
        {
            Vector3 p=new Vector3(x,0,z);
            if(SurfaceRegion(p)>=0&&!InLake(p,.12f))land.Add(Sector(p));
        }
        visited.UnionWith(J.cells);
        visited.IntersectWith(land);
        Discover();
        foreach(var b in J.buildings)BuildModel(b);
        if(J.saved>0)
        {
            int before=J.stock;
            Produce(Mathf.Clamp((DateTime.UtcNow.Ticks-J.saved)/(float)TimeSpan.TicksPerSecond,0,28800));
            if(J.stock>before)Tell("离线生产 +"+(J.stock-before)+" 份物资");
        }
        ApplySettings();
        CreateSeason();
        Save();
    }
    void ApplySettings()
    {
        AudioListener.volume=J.quiet?0:1;
        Application.targetFrameRate=J.low?30:60;
    }
    int CountBuilding(int t)
    {
        int count=0;
        foreach(var building in J.buildings)if(building.type==t)count++;
        return count;
    }
    int Capacity()=>10+20*CountBuilding(3);
    void Produce(float seconds)
    {
        J.production+=seconds;
        if(J.production<60)return;
        int minutes=(int)(J.production/60);
        J.production%=60;
        int rate=J.villagers+CountBuilding(4)+CountBuilding(5)+CountBuilding(6);
        J.stock=Math.Min(Capacity(),J.stock+minutes*rate*(1+CountBuilding(7)));
    }
    void Build(int type)
    {
        Vector3 p=player.position+player.forward*3;
        p.y=0;
        if(underground||p.magnitude>35||NearTreasure(p)||p.magnitude<3||PlanarDistance(p,new Vector3(-10,0,-10))<3||!CanWalk(p)||J.buildings.Exists(b=>PlanarDistance(b.point,p)<4)
            ||nodes.Exists(n=>PlanarDistance(n.position,p)<2)||PlanarDistance(p,WorkbenchPosition)<3)
        {Tell("请面向营地 35 米内的空地");return;}
        if(data.wood<5||data.stone<3){Tell("需要 5 木材和 3 石料");return;}
        data.wood-=5;data.stone-=3;
        var building=new Building{point=p,type=type};
        J.buildings.Add(building);
        BuildModel(building);
        Tell("建成 "+Buildings[type]);
        Save();
    }
    void UpdateJourney(float dt)
    {
        if(dt>0)
        {
            J.clock+=dt;
            Produce(dt);
            Discover();
            if(Input.GetKeyDown(KeyCode.LeftShift))Dodge();
            roll-=dt;rollReady-=dt;shake-=dt;
            if(roll>0){
                Vector3 next=player.position+rollDir*14*dt;
                if(SegmentClear(player.position,next))player.position=next;
            }
            TickTrials(dt);
            Encounters(dt);
        }
        UpdateSeason();
    }
    void Dodge()
    {
        if(rollReady>0||panel!="")return;
        CancelMovement();
        roll=.27f;rollReady=1.8f;rollDir=player.forward;
    }
    static readonly Rect InteractionRect=new Rect(20,926,204,90);
    string NearbyAction()
    {
        if(trial.Count>0)return null;
        if(underground)return PlanarDistance(player.position,new Vector3(CaveX,0,0))<3?"离开副本":null;
        if(PlanarDistance(player.position,new Vector3(-10,0,-10))<3)return "进入矿洞";
        if(!J.puzzle&&PlanarDistance(player.position,new Vector3(-15,0,3.6f))<3)return "触碰符文";
        return null;
    }
    bool AdventureInput(Vector2 p)=>(InteractionRect.Contains(p)&&NearbyAction()!=null)||p.x>=552&&p.y>=254&&p.y<336;
    void JourneyHud()
    {
        Pill(new Rect(36,80,418,6),PanelColor);
        Pill(new Rect(36,80,418*Mathf.Clamp01(health/MaxHealth()),6),new Color(.4f,.91f,.62f));
        string action=NearbyAction();
        if(action!=null && InventoryButton(InteractionRect,action,true)){
            CancelMovement();
            if(underground || !RunePuzzle())ToggleCave();
        }
        if(InventoryButton(new Rect(556,258,144,72),"冒险",false)){CancelMovement();panel="冒险";Calendar();}
        var dodge=SkillSlot(3);
        Rounded(dodge,CardColor,12);
        SkillDisc(new Rect(dodge.x+5,dodge.y+3,80,80),rollReady/1.8f,AccentColor,3);
        GUI.Label(new Rect(dodge.x+86,dodge.y,76,86),rollReady>0?rollReady.ToString("0.0"):"翻滚",inventoryCenter);
        if(GUI.Button(dodge,GUIContent.none,GUIStyle.none))Dodge();
        if(weatherEnabled)GUI.Label(new Rect(548,333,164,46),(night?"夜 · ":"昼 · ")+Weather[weather],inventoryCenter);
        BattleHud();
    }
    bool Option(int row,int col,string label,bool selected=false)=>InventoryButton(new Rect(43+col*321,447+row*84,308,72),label,selected);
    void Note(string text)=>GUI.Label(new Rect(50,355,626,88),text,inventorySmall);
    void JourneyMenu()
    {
        Fill(new Rect(20,254,680,996),PanelColor);
        for(int i=0;i<Tabs.Length;i++)if(InventoryButton(new Rect(38+i*108,275,102,66),Tabs[i],tab==i))tab=i;
        if(InventoryButton(new Rect(44,1155,632,70),"返回世界",false)){panel="";Save();return;}
        switch(tab)
        {
            case 0:
                Note("面向空地建造 · 每栋 5 木 3 石   村民 "+J.villagers+"/"+CountBuilding(0)*2+"\n农牧与村民每分钟生产，风车增产，仓库扩容");
                for(int i=0;i<8;i++)if(Option(i/2,i%2,Buildings[i]+" × "+CountBuilding(i)))Build(i);
                if(Option(4,0,"招村民 · 20 金")){
                    if(data.gold>=20&&J.villagers<2*CountBuilding(0)){data.gold-=20;J.villagers++;}
                    else Tell("每栋木屋容纳两人，招募需 20 金币");
                }
                if(Option(4,1,"收取 "+J.stock+"/"+Capacity())&&J.stock>0){
                    int n=J.stock;J.stock=0;data.wood+=n;data.stone+=n;
                    if(CountBuilding(5)>0)data.herbs+=n;
                    if(CountBuilding(6)>0)data.boarMeat+=n;
                    if(CountBuilding(4)>0)data.gold+=n;
                    Tell("收取 "+n+" 份营地物资");
                }
                if(Option(5,0,"制药 · 2 药草")){
                    if(CountBuilding(2)>0&&data.herbs>=2){data.herbs-=2;data.potions++;Tell("药剂 +1");}else Tell("需要药剂铺和 2 药草");
                }
                if(Option(5,1,"营地防守"))StartTrial(true);
                break;
            case 1: ForgeMenu();break;
            case 2:
                Note("大陆探索 "+Mathf.Min(100,100*visited.Count/Mathf.Max(1,land.Count))+"%  ·  已发现 "+visited.Count+" 个地块\n记录一个野外坐标，可随时传送");
                if(Option(0,0,"返回营地"))Travel(Vector3.up);
                if(Option(0,1,"资源 · "+Filters[J.filter]))J.filter=(J.filter+1)%Filters.Length;
                if(Option(1,0,"记录当前位置")){
                    if(!underground){J.marked=true;J.mark=player.position;Tell("已记录传送点");}else Tell("矿洞中无法记录");
                }
                if(Option(1,1,J.marked?"传送到标记":"未标记")&&J.marked)Travel(J.mark);
                if(Option(2,0,"随机矿洞")&&!underground&&trial.Count==0){panel="";ToggleCave();}
                if(Option(3,0,"前往追踪任务"))NavigateQuest();
                if(Option(3,1,"物品图鉴"))bookPage=(bookPage+1)%((Items.Length+7)/8);
                for(int i=1;i<=2;i++)if(Option(4,i-1,DungeonNames[i])&&!underground&&trial.Count==0){
                    dungeon=i;panel="";ToggleCave();return;
                }
                ItemBook();
                if(Option(2,1,"前往标记")&&J.marked&&!underground){panel="";StartGroundMovement(J.mark);}
                break;
            case 3: TrialMenu();break;
            case 4:
                Note("时装不影响属性 · 坐骑移速 +2\n武器附魔可切换，连续命中触发异常");
                for(int i=0;i<4;i++)if(Option(i/2,i%2,Elements[i],J.element==i))J.element=i;
                for(int i=0;i<5;i++)if(Option(2+i/2,i%2,Mounts[i],J.mount==i)){J.mount=i;J.riding=i!=0;}
                if(Option(5,0,"更换披风 · "+J.outfit))J.outfit=(J.outfit+1)%4;
                if(Option(5,1,J.pet==0?"捕捉幼兽":"培养 Lv."+J.pet))TrainPet();
                break;
            case 5:
                Note("本地自动存档 · 低画质限制至 30 帧并减少天气粒子");
                if(Option(0,0,J.low?"画质 · 省电":"画质 · 标准"))J.low=!J.low;
                if(Option(0,1,J.quiet?"声音 · 关":"声音 · 开"))J.quiet=!J.quiet;
                if(Option(1,0,J.vibrate?"震动 · 开":"震动 · 关"))J.vibrate=!J.vibrate;
                ApplySettings();break;
        }
    }
    void Travel(Vector3 destinationPoint)
    {
        if(trial.Count>0){Tell("挑战中无法传送");return;}
        if(underground)ToggleCave();
        CancelMovement();ClearCombatEffects();
        player.position=destinationPoint;EnsureWalkablePosition();cameraInitialized=false;panel="";
        Save();
    }
}
