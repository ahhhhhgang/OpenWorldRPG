using UnityEngine;

public partial class WorldGame
{
    int bookPage;
    ItemId pickup;
    float pickupAt=-10;
    Texture2D dial;
    GUIStyle iconText;
    void IconCaption(Vector2 c,string title)
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(iconText==null)iconText=new GUIStyle(inventoryCenter){fontSize=20};
        var tag=new Rect(c.x-35,c.y+29,70,31);
        Pill(tag,PanelColor);
        GUI.Label(tag,title,iconText);
    }
    void IconBase(Vector2 c,Color edge)
    {
        Pill(new Rect(c.x-44,c.y-42,88,88),PanelColor);
        Pill(new Rect(c.x-41,c.y-41,82,82),edge);
        Pill(new Rect(c.x-37,c.y-37,74,74),Color.Lerp(PanelColor,edge,.36f));
        Pill(new Rect(c.x-32,c.y-35,64,56),Color.Lerp(CardColor,edge,.49f));
        Pill(new Rect(c.x-25,c.y-29,13,7),new Color(1,1,1,.58f));
    }
    bool MenuIcon(int index,string title,Color tint)
    {
        var c=MenuCenters[index];
        if(Event.current.type==EventType.Repaint){
            IconBase(c,tint);
            if(index==0 || index==1){
                bool bag=index==0;
                Color shell=bag?new Color(.94f,.49f,.19f):new Color(.07f,.65f,.57f);
                if(bag){
                    Rounded(new Rect(c.x-13,c.y-33,26,17),Brass,7);
                    Rounded(new Rect(c.x-8,c.y-29,16,11),PanelColor,4);
                }
                else for(int side=-1;side<=1;side+=2)
                    Pill(new Rect(c.x+side*20-9,c.y-31,18,21),shell);
                Rounded(new Rect(c.x-28,c.y-25,56,50),shell,bag?13:24);
                Rounded(new Rect(c.x-23,c.y-14,46,34),bag?Brass:new Color(1,.84f,.65f),15);
                for(int side=-1;side<=1;side+=2){
                    Pill(new Rect(c.x+side*10-3,c.y-5,6,10),PanelColor);
                    Pill(new Rect(c.x+side*16-4,c.y+5,8,5),new Color(1,.46f,.38f));
                }
                Pill(new Rect(c.x-4,c.y+6,8,5),PanelColor);
                if(bag)Rounded(new Rect(c.x-6,c.y-20,12,9),TextColor,3);
            }
            else if(index==2)DrawItemIcon(new Rect(c.x-31,c.y-33,62,62),ItemId.Hammer);
            else {
                Pill(new Rect(c.x-28,c.y-30,56,56),Brass);
                Pill(new Rect(c.x-24,c.y-26,48,48),new Color(.9f,.98f,1));
                var matrix=GUI.matrix;
                GUIUtility.RotateAroundPivot(32,c);
                Rounded(new Rect(c.x-6,c.y-23,12,26),new Color(.93f,.24f,.19f),6);
                Rounded(new Rect(c.x-6,c.y,12,20),new Color(.10f,.46f,.68f),6);
                Pill(new Rect(c.x-6,c.y-6,12,12),PanelColor);
                GUI.matrix=matrix;
            }
            IconCaption(c,title);
            if(index==1&&AvailableAttributePoints()>0){
                Pill(new Rect(c.x+19,c.y-42,29,29),new Color(.94f,.29f,.21f));
                GUI.Label(new Rect(c.x+19,c.y-42,29,29),"+",iconText);
            }
        }
        return GUI.Button(IconRect(c),GUIContent.none,GUIStyle.none);
    }

    void SkillDisc(Vector2 c,float remaining,Color tint,int index)
    {
        if(Event.current.type!=EventType.Repaint)return;
        IconBase(c,tint);
        if(index==0){
            DrawItemIcon(new Rect(c.x-29,c.y-27,54,54),ItemId.Sword);
            var uv=IconUV(ItemId.Sword);
            GUI.DrawTextureWithTexCoords(new Rect(c.x-25,c.y-27,54,54),suppliesAtlas,
                new Rect(uv.xMax,uv.y,-uv.width,uv.height),true);
        }
        else if(index==2){
            Pill(new Rect(c.x-8,c.y-24,16,48),tint);
            Pill(new Rect(c.x-24,c.y-8,48,16),tint);
        }
        else DrawItemIcon(new Rect(c.x-28,c.y-28,56,56),index==1?ItemId.Bow:ItemId.IronBoots);
        if(remaining<=0)return;
        if(dial==null){
            // A vertical strip of 32 progressively filled radial masks.
            dial=new Texture2D(64,64*32,TextureFormat.RGBA32,false);
            var pixels=new Color32[64*64*32];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                Vector2 d=new Vector2(x-31.5f,y-31.5f);
                if(d.sqrMagnitude>961)continue;
                int start=(int)(Mathf.Repeat(Mathf.Atan2(d.x,d.y)/(2*Mathf.PI),1)*32);
                for(int i=start;i<32;i++)pixels[x+64*y+4096*i]=new Color32(0,0,0,144);
            }
            dial.SetPixels32(pixels);dial.Apply(false,true);
        }
        GUI.DrawTextureWithTexCoords(new Rect(c.x-35,c.y-35,70,70),dial,new Rect(0,Mathf.Clamp(Mathf.CeilToInt(remaining*32)-1,0,31)/32f,1,1/32f));
    }
    void ItemBook()
    {
        for(int i=0;i<8;i++){
            int index=bookPage*8+i;
            if(index>=Items.Length)break;
            var item=Items[index];
            float x=52+320*(i%2),y=886+55*(i/2);
            DrawItemIcon(new Rect(x,y,44,44),item.id);
            GUI.Label(new Rect(x+50,y,249,44),item.name+" × "+ItemCount(item.id),inventorySmall);
        }
    }
    void NavigateQuest()
    {
        int index=TrackedQuest();
        if(index<0||Ready(index)){Tell("请先在任务中追踪目标或领取奖励");return;}
        var goal=Quests[index].goal;
        int zone=goal==Goal.Mine?0:goal==Goal.Hydra?1:goal==Goal.Inferno?2:-1;
        if(trial.Count>0){Tell("请先结束营地挑战");return;}
        CancelMovement();
        if(underground&&zone!=dungeon){
            panel="";
            StartGroundMovement(new Vector3(CaveX,1,0));
            Tell("到蓝色出口点「离开副本」，再点前往");
            return;
        }
        if(zone>=0&&!underground){dungeon=zone;ToggleCave();}
        panel="";
        if(goal==Goal.Wood||goal==Goal.Pick){
            var cost=ToolUpgradeCost(1);
            if(goal==Goal.Pick&&CanAfford(cost)){ApproachWorkbench();return;}
            string type=goal==Goal.Wood||data.wood<cost.wood?"木材":"矿石";
            Node nearest=null;
            float min=float.MaxValue;
            foreach(var n in nodes){
                float d=PlanarDistance(player.position,n.position);
                if(n.type==type&&n.obj.activeSelf&&Allowed(n.position)&&d<min){nearest=n;min=d;}
            }
            if(nearest!=null){BeginGather(nearest);return;}
        }
        else if(goal==Goal.Chest||goal==Goal.AllChests){
            foreach(var c in chests){
                if(!ChestAvailable(c)||ChestLocked(c))continue;
                if(PlanarDistance(player.position,c.site.position)<=GatherRange){OpenChest(c);return;}
                if(!TryApproach(c.site.position,1.7f,out var path,out var point))continue;
                chestTarget=c;SetPath(path,point);return;
            }
        }else{
            int region=zone>=0?3:goal==Goal.Forest?0:goal==Goal.Coast?1:goal==Goal.Desert?4:
                goal==Goal.Ocean?2:goal==Goal.Stag?5:goal==Goal.Phoenix?6:goal==Goal.Dragon?7:-1;
            Enemy nearest=null;
            float min=float.MaxValue;
            foreach(var e in enemies){
                if(!EnemyAvailable(e))continue;
                if(goal==Goal.Kills?e.boss:goal==Goal.Bosses?e.special==null:!e.boss||e.region!=region)continue;
                float d=PlanarDistance(player.position,e.obj.transform.position);
                if(d<min){min=d;nearest=e;}
            }
            if(nearest!=null&&TryApproach(nearest.obj.transform.position,1.9f,out var route,out var end)){
                SetPath(route,end);
                Tell("前往 "+EnemyName(nearest));
                return;
            }
        }
        Tell("当前开放区域没有可达的目标");
    }
    string celebration;
    float celebratedAt=-10;
    void Celebrate(string text){celebration=text;celebratedAt=Time.time;}
    int runeStep;
    bool RunePuzzle()
    {
        if(underground||J.puzzle||PlanarDistance(player.position,new Vector3(-15,0,3.6f))>3)return false;
        int element=runeStep==0?1:runeStep==1?0:3;
        if(J.element!=element){runeStep=0;Tell("遗迹铭文：寒冬、烈日、惊雷。依次附魔后互动");return true;}
        if(++runeStep<3){Tell("符文 "+runeStep+"/3  ·  下一枚："+Elements[runeStep==1?0:3]);return true;}
        J.puzzle=true;data.gold+=100;data.frostCrystal+=3;
        ChestBurst(player.position);Celebrate("遗迹宝藏 · 冰晶 ×3  金币 +100");Save();
        return true;
    }
    void DrawNotifications()
    {
        if(panel!="")return;
        float age=Time.time-celebratedAt;
        if(age<2){
            float y=473-25*Mathf.Sin(Mathf.Min(age*4,1)*Mathf.PI);
            Pill(new Rect(123,y,474,66),PanelColor);
            GUI.Label(new Rect(123,y,474,66),celebration,inventoryCenter);
        }
        if(!underground&&!J.puzzle&&PlanarDistance(player.position,new Vector3(-15,0,3.6f))<3)
            GUI.Label(new Rect(180,565,360,50),"遗迹机关 · 触碰符文",inventoryCenter);
        float t=(Time.time-pickupAt)*1.4f;
        if(t>=0&&t<1){
            var point=Vector2.Lerp(new Vector2(360,735),new Vector2(76,1180),t);
            point.y-=140*Mathf.Sin(Mathf.PI*t);
            DrawItemIcon(new Rect(point.x-24,point.y-24,48,48),pickup);
        }
        if(!movingToTarget)return;
        var d=MapPoint(destination)-MapPoint(player.position);
        if(d.sqrMagnitude<.01f)return;
        var c=new Vector2(360,732)+d.normalized*118;
        var original=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg+90,c);
        for(int y=0;y<14;y++)Fill(new Rect(c.x-y,c.y+y,2*y+1,2),AccentColor);
        GUI.matrix=original;
    }
    void ChestBurst(Vector3 p)
    {
        for(int i=0;i<9;i++){
            var root=new GameObject("Reward");
            var end=p+new Vector3(Mathf.Sin(i*2.4f),1+i*.18f,Mathf.Cos(i*2.4f));
            Shape("Coin",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.32f,.065f,.32f),new Color(1,.75f,.1f),root.transform);
            root.transform.position=p;
            combatEffects.Add(new CombatEffect{obj=root,from=p,to=end,duration=.65f,growth=-.8f});
        }
    }
}
