using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    static readonly string[] VariantNames={"","精英·","宝藏·","夜影·","塔主·","入侵·","世界·"};
    static readonly string[] Ailments={"燃烧","冰冻","中毒","眩晕"};
    static readonly Color[] ElementColors={new Color(1,.34f,.08f),Color.cyan,Color.green,new Color(.83f,.5f,1)};
    readonly List<Enemy> trial=new List<Enemy>();

    int combo,streak,trialType;
    float chainTime,killTime,trialTime;
    int RollVariant()
    {
        int n=UnityEngine.Random.Range(0,100);
        return n<3?2:n<12?1:night&&n<55?3:0;
    }
    float PackRange(Enemy e,float range)
    {
        if(e.variant>=4)return 30;
        if(e.kind==EnemyKind.Wolf&&PlanarDistance(player.position,e.obj.transform.position)<15)
            foreach(var ally in enemies)
                if(ally.kind==e.kind&&EnemyAvailable(ally)&&PlanarDistance(player.position,ally.obj.transform.position)<range)return 15;
        return range;
    }
    bool EnemyBehavior(Enemy e,float dt,float distance)
    {
        if(e.variant==3&&!night){e.obj.SetActive(false);return true;}
        if(e.statusTime>0)
        {
            e.statusTime-=dt;
            if(e.ailment==1||e.ailment==3)return true;
            e.tick-=dt;
            if(e.tick<=0){
                e.tick=.55f;
                int damage=e.ailment==0?6:Mathf.CeilToInt(Mathf.Min(24,e.max*.035f));
                e.hp=Mathf.Max(0,e.hp-damage);
                AddDamageText(e.obj.transform.position,Ailments[e.ailment]+" "+damage,ElementColors[e.ailment]);
                if(e.hp<=0){DefeatEnemy(e);return true;}
            }
        }
        if(AttackHearth(e,dt,distance))return true;
        if(distance>18||e.boss||e.variant>=4)return false;
        Vector3 pos=e.obj.transform.position;
        var away=pos-player.position;away.y=0;
        if(e.charge>0){
            e.charge-=dt;
            Vector3 next=pos+e.chargeDir*dt*11;
            if(distance<1.5f){
                e.charge=0;
                if(roll<=0){health-=10;AddDamageText(player.position,"-10",Color.red);}
            }else if(SegmentClear(pos,next)&&CurrentRegion(next)==e.region)e.obj.transform.position=next;
            else e.charge=0;
            return true;
        }
        if(distance<3.4f&&IsShooter(e.kind)&&e.cooldown>.2f||
            distance<8&&(e.variant==2||e.kind==EnemyKind.Seedling&&e.hp<e.max*.3f)){
            var next=pos+away.normalized*dt*3;
            if(CurrentRegion(next)==e.region&&SegmentClear(pos,next)){e.obj.transform.position=next;return true;}
        }
        return false;
    }
    bool Impact(Enemy e,ref int damage,ref Color color)
    {

        combo=chainTime>0?combo+1:1;
        chainTime=2.2f;
        bool crit=combo%5==0;
        damage+=Mathf.Min(combo/5,12)+J.pet;
        if(crit){damage*=2;color=new Color(1,.45f,.12f);}
        freezeFrame=crit?.064f:.025f;shake=crit?.16f:.07f;
#if UNITY_ANDROID || UNITY_IOS
        if(crit&&J.vibrate)Handheld.Vibrate();
#endif
        Vector3 p=e.obj.transform.position;
        if(!e.boss){
            var v=p-player.position;v.y=0;
            var next=p+v.normalized*(crit?.7f:.15f);
            if(CurrentRegion(next)==e.region&&SegmentClear(p,next))e.obj.transform.position=next;
            if(e.kind==EnemyKind.Boar&&e.rush<=Time.time){e.chargeDir=-v.normalized;e.charge=.48f;e.rush=Time.time+4;}
        }
        int rarity=0;
        for(int i=1;i<GearSlotCount;i++)rarity=Math.Max(rarity,EquippedGear((GearSlot)i)?.quality??0);
        if(combo%3==0||crit||rarity>=4){
            e.ailment=J.element;
            e.statusTime=(J.element%2==0?2.4f:e.boss?.28f:.85f);
            AddDamageText(p+Vector3.up*2,Ailments[J.element],ElementColors[J.element]);
        }
        if(rarity==5&&combo%4==0){health=Mathf.Min(MaxHealth(),health+10);AddDamageText(player.position,"汲取 +10",Color.green);}
        if((e.boss||e.variant==4||e.variant==6)&&!e.furious&&e.hp-damage<=e.max*.5f){
            e.furious=true;AddDamageText(p+Vector3.up*3,"狂暴",Color.red);
        }
        return crit;
    }
    void RewardKill(Enemy e)
    {
        Calendar();
        J.kills++;J.daily++;J.weekly++;J.seen|=1<<(int)e.kind;
        streak=killTime>0?streak+1:1;killTime=6;
        data.gold+=Math.Min(10,streak-1)+(e.variant==2?75:e.variant==1?12:0);
        if(!Application.isPlaying)return;
        var corpse=Instantiate(e.obj);
        Vector3 p=corpse.transform.position;
        corpse.transform.Rotate(0,0,72);
        combatEffects.Add(new CombatEffect{obj=corpse,from=p,to=p-Vector3.up*.6f,duration=.48f,growth=-1});
    }
    void BattleHud()
    {
        if(chainTime>0||killTime>0)GUI.Label(new Rect(223,372,320,46),(chainTime>0?combo+" 连击 ":"")+(killTime>0?streak+" 连杀":""),inventoryCenter);
        if(trial.Count>0)GUI.Label(new Rect(211,421,320,46),(trialType==5?"篝火 "+hearthHp+"   ":"挑战剩余 ")+Mathf.CeilToInt(trialTime)+" 秒",inventoryCenter);
        foreach(var e in enemies)
        {
            if(!(e.boss||e.variant==4||e.variant==6)||!EnemyAvailable(e)||PlanarDistance(player.position,e.obj.transform.position)>17)continue;
            Pill(new Rect(206,268,338,54),PanelColor);
            Pill(new Rect(210,272,330*e.hp/e.max,46),e.furious?new Color(.8f,.15f,.11f):new Color(.59f,.24f,.46f));
            GUI.Label(new Rect(206,268,338,54),EnemyName(e)+(e.furious?" Ⅱ":" Ⅰ"),inventoryCenter);
            break;
        }
    }
    float nextEncounter=95, wildlifeTimer;
    void Encounters(float dt)
    {
        if(underground)return;
        nextEncounter-=dt;
        if(nextEncounter<=0&&trial.Count==0){
            nextEncounter=UnityEngine.Random.Range(90,165);
            if(player.position.magnitude<10&&J.buildings.Count>0){
                StartTrial(true);Tell("狼群入侵！守住营地的篝火");
            }else{
                int region=CurrentRegion(player.position);
                if(region<0)return;
                for(int i=0;i<20;i++){
                    Vector3 p=RandomSpawnPoint(region,i);
                    if(!SafeSpawn(p,region))continue;
                    SpawnAt(p,region,EnemyKind.Slime,false);
                    var treasure=enemies.Find(e=>e.obj.activeSelf&&e.obj.transform.position==p);
                    if(treasure!=null){treasure.variant=2;Tell("附近出现携带 75 金币的宝藏史莱姆");}
                    break;
                }
            }
        }
        wildlifeTimer-=dt;
        if(wildlifeTimer>0)return;
        wildlifeTimer=1.4f;
        foreach(var wolf in enemies){
            if(wolf.kind!=EnemyKind.Wolf||wolf.variant!=0||!EnemyAvailable(wolf))continue;
            Vector3 p=wolf.obj.transform.position;
            float d=PlanarDistance(player.position,p);
            if(d<8||d>21)continue;
            foreach(var prey in enemies){
                if((prey.kind!=EnemyKind.Boar&&prey.kind!=EnemyKind.Slime)||prey.variant!=0||!EnemyAvailable(prey))continue;
                if(PlanarDistance(p,prey.obj.transform.position)>2.4f||!SegmentClear(p,prey.obj.transform.position))continue;
                wolf.motion.attack=1;prey.motion.hit=1;
                prey.hp-=5;wolf.hp-=prey.kind==EnemyKind.Boar?6:2;
                if(prey.hp<=0)prey.obj.SetActive(false);
                if(wolf.hp<=0)wolf.obj.SetActive(false);
                break;
            }
        }
    }
    float hearthHp;
    bool AttackHearth(Enemy e,float dt,float distance)
    {
        if(e.variant!=5||distance<3)return false;
        var hearth=new Vector3(-5.9f,0,-4.9f);
        if(PlanarDistance(e.obj.transform.position,hearth)>1.8f){
            e.pathTimer-=dt;MoveEnemy(e,hearth,2.45f,dt);
        }else{
            e.cooldown-=dt;
            if(e.cooldown<=0){
                hearthHp-=5;e.cooldown=1.5f;e.motion.attack=1;
                AddDamageText(hearth,"-5",Color.red);
            }
        }
        return true;
    }
    void TrainPet()
    {
        if(J.pet==0){
            var e=NearestTarget(5);
            if(e==null||e.boss||e.variant>=4||e.hp>e.max*.5f){Tell("靠近半血以下的普通怪再捕捉");return;}
            e.obj.SetActive(false);J.pet=1;
        }else if(data.boarMeat>=2&&J.pet<15){J.pet++;data.boarMeat-=2;}
        else {Tell("培养需要 2 野猪肉，上限 15 级");return;}
        Tell("宠物助战 · 伤害 +"+J.pet);
    }
    void TrialMenu()
    {
        Note("累计击杀 "+J.kills+"  ·  连杀额外奖励金币\n限时挑战在营地附近开启，超时或阵亡失败");
        Claim(0,1,"每日",J.daily,8,30);
        Claim(1,2,"每周",J.weekly,50,150);
        Claim(2,4,"猎手",J.kills,100,300);
        if(Option(3,0,"挑战塔 · "+(J.floor+1)+" 层"))StartTrial(false);
        if(Option(3,1,"世界首领 · 90秒"))StartTrial(false,true);
        string names="";
        for(int i=0;i<MonsterStats.Length;i++)if((J.seen&(1<<i))!=0)names+=MonsterStats[i].name+"  ";
        GUI.Label(new Rect(50,790,614,300),"怪物图鉴\n"+names,inventorySmall);
    }
    void Claim(int row,int bit,string name,int count,int target,int gold)
    {
        bool done=(J.claims&bit)!=0;
        if(Option(row,0,name+" "+count+"/"+target,done)||Option(row,1,done?"已领取":"领取 "+gold+" 金")){
            if(!done&&count>=target){J.claims|=bit;data.gold+=gold;Celebrate(name+"达成");Tell(name+"奖励 +"+gold);Save();}
        }
    }
    void StartTrial(bool raid,bool world=false)
    {
        if(trial.Count>0||underground||player.position.magnitude>10){Tell("请在营地 10 米内开启单场挑战");return;}
        trialType=raid?5:world?6:4;
        trialTime=world?90:60;hearthHp=100;
        for(int i=0;i<48&&trial.Count<(raid?5:1);i++)
        {
            Vector3 p=player.position+Quaternion.Euler(0,i*137,0)*Vector3.forward*10;
            p.y=0;
            if(!SafeSpawn(p,0))continue;
            var kind=raid?EnemyKind.Wolf:world?EnemyKind.FrostWolf:EnemyKind.Boar;
            SpawnAt(p,0,kind,false);
            var e=enemies.Find(a=>a.obj.activeSelf&&a.kind==kind&&a.obj.transform.position==p);
            if(e==null)continue;
            e.variant=trialType;
            e.hp=e.max=Stats(e).health*(raid?1:world?18:2+J.floor*.8f);
            trial.Add(e);
        }
        if(trial.Count==0){Tell("附近没有合适的刷新点");return;}
        panel="";
    }
    void TickTrials(float dt)
    {
        chainTime-=dt;killTime-=dt;
        if(trial.Count==0)return;
        trialTime-=dt;
        bool fail=hearthHp<=0||trialTime<=0||health<=0||underground||player.position.magnitude>26;
        if(!fail&&trial.Exists(e=>e.hp>0))return;
        foreach(var e in trial)if(e.hp>0)e.obj.SetActive(false);
        trial.Clear();
        if(fail){Tell("挑战失败");return;}
        if(trialType==4)J.floor++;
        data.gold+=trialType==6?120:40;
        Tell("挑战成功 · 金币 +"+(trialType==6?120:40));Save();
    }
}
