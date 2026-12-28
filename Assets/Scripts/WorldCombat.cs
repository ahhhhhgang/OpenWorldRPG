using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    enum EnemyKind { Slime, Wolf, Boar, Skeleton, Guardian, FrostWolf, Scorpion, Crab }
    sealed class EnemyStats
    {
        public readonly string name;
        public readonly float health, damage, speed, aggro, reach, interval;
        public readonly int gold, xp;
        public EnemyStats(string name,float health,float damage,float speed,float aggro,float reach,float interval,int gold,int xp)
        {
            this.name=name;this.health=health;this.damage=damage;this.speed=speed;this.aggro=aggro;
            this.reach=reach;this.interval=interval;this.gold=gold;this.xp=xp;
        }
    }

    sealed class SpawnRule
    {
        public readonly int initial, maximum;
        public readonly float interval;
        public readonly EnemyKind[] kinds;
        public SpawnRule(int initial,int maximum,float interval,params EnemyKind[] kinds)
        {this.initial=initial;this.maximum=maximum;this.interval=interval;this.kinds=kinds;}
    }

    static readonly EnemyStats[] MonsterStats =
    {
        new EnemyStats("史莱姆",20,4,1.7f,5.5f,1.5f,1.4f,3,6),
        new EnemyStats("野狼",32,7,3.0f,7.0f,1.7f,1.1f,5,10),
        new EnemyStats("野猪",46,9,2.1f,6.0f,1.8f,1.5f,7,12),
        new EnemyStats("骷髅",58,11,2.2f,7.5f,1.9f,1.3f,9,16),
        new EnemyStats("守卫",120,14,1.65f,8,2.2f,1.4f,30,50),
        new EnemyStats("雪狼",64,12,3.1f,8,1.8f,1.1f,12,19),
        new EnemyStats("沙蝎",59,13,2.4f,7,1.9f,1.2f,11,17),
        new EnemyStats("海蟹",52,10,2.0f,6,1.8f,1.4f,10,16)
    };

    static readonly SpawnRule[] SpawnRules =
    {
        new SpawnRule(10,18,6,EnemyKind.Slime,EnemyKind.Slime,EnemyKind.Wolf,EnemyKind.Boar),
        new SpawnRule(12,24,5,EnemyKind.Wolf,EnemyKind.Boar,EnemyKind.Skeleton),
        new SpawnRule(12,28,4,EnemyKind.Boar,EnemyKind.Skeleton,EnemyKind.Skeleton),
        new SpawnRule(5,8,8,EnemyKind.Slime,EnemyKind.Skeleton),
        new SpawnRule(10,20,6,EnemyKind.Slime,EnemyKind.Boar,EnemyKind.Wolf),
        new SpawnRule(10,22,5,EnemyKind.FrostWolf,EnemyKind.Skeleton),
        new SpawnRule(10,22,5,EnemyKind.Scorpion,EnemyKind.Skeleton),
        new SpawnRule(10,20,5,EnemyKind.Crab,EnemyKind.Crab)
    };

    readonly float[] spawnTimers=new float[RegionCount];
    readonly bool[] regionStarted=new bool[RegionCount];
    readonly System.Random spawnRandom=new System.Random(371);

    GUIStyle monsterLabel, damageLabel;

    sealed class CombatEffect
    {
        public GameObject obj;
        public Vector3 from,to;
        public float elapsed,duration,growth;
    }
    sealed class DamageText
    {
        public Vector3 position;
        public string text;
        public Color color;
        public float elapsed;
    }
    readonly List<CombatEffect> combatEffects=new List<CombatEffect>();
    readonly List<DamageText> damageTexts=new List<DamageText>();

    void NormalizeCombat()
    {
        if(data.combatVersion==0){data.autoAttack=true;data.combatVersion=1;}
    }

    int CurrentRegion(Vector3 p)
    {
        return underground?3:SurfaceRegion(p);
    }

    EnemyStats Stats(Enemy e)=>MonsterStats[(int)e.kind];
    string EnemyName(Enemy e)
    {
        if(!e.boss)return Stats(e).name;
        return RegionNames[e.region]+"守卫";
    }

    bool EnemyAvailable(Enemy e)
    {
        return e.obj!=null&&e.obj.activeSelf&&e.hp>0&&RegionOpen(e.region)&&(underground==(e.region==3));
    }

    void InitializeSurfaceEnemies()
    {
        foreach(int region in SurfaceRegions)regionStarted[region]=false;
        foreach(int region in SurfaceRegions)if(RegionOpen(region))StartRegionSpawns(region);
        if(!data.forest)SpawnGuardian(new Vector3(41,0,8),0);
        if(!data.coast)SpawnGuardian(new Vector3(105,0,10),1);
        if(!data.desert)SpawnGuardian(new Vector3(-125,0,8),4);
        if(!data.ocean)SpawnGuardian(new Vector3(0,0,126),2);
        SpawnAt(new Vector3(8,0,-5),0,EnemyKind.Slime,false);
        SpawnAt(new Vector3(-9,0,1),0,EnemyKind.Slime,false);
    }

    void StartRegionSpawns(int region)
    {
        regionStarted[region]=true;
        spawnTimers[region]=SpawnRules[region].interval;
        for(int i=0;i<SpawnRules[region].initial;i++)SpawnRegular(region);
    }

    int CountMonsters(int region)
    {
        int count=0;
        foreach(var enemy in enemies)if(enemy.region==region&&!enemy.boss&&enemy.obj.activeSelf&&enemy.hp>0)count++;
        return count;
    }

    Vector3 RandomSpawnPoint(int region,int attempt)
    {
        if(attempt<24&&CurrentRegion(player.position)==region)
        {
            float angle=(float)spawnRandom.NextDouble()*Mathf.PI*2;
            float distance=(region==3?3.8f:8)+(float)spawnRandom.NextDouble()*(region==3?5:9);
            return player.position+new Vector3(Mathf.Cos(angle)*distance,-player.position.y,Mathf.Sin(angle)*distance);
        }
        float half=region==3?11:RegionHalfSize-2;
        Vector3 center=RegionCenters[region];
        return center+new Vector3(((float)spawnRandom.NextDouble()*2-1)*half,0,((float)spawnRandom.NextDouble()*2-1)*half);
    }

    bool SafeSpawn(Vector3 p,int region)
    {
        if(CurrentRegion(p)!=region||!CanWalk(p))return false;
        if(PlanarDistance(p,player.position)<(region==3?3.5f:7))return false;
        if(region==0&&PlanarDistance(p,Vector3.zero)<7)return false;
        foreach(var enemy in enemies)
            if(enemy.region==region&&enemy.obj.activeSelf&&PlanarDistance(p,enemy.obj.transform.position)<2.2f)return false;
        return true;
    }

    void SpawnRegular(int region)
    {
        SpawnRule rule=SpawnRules[region];
        if(CountMonsters(region)>=rule.maximum)return;
        for(int attempt=0;attempt<60;attempt++)
        {
            Vector3 pos=RandomSpawnPoint(region,attempt);
            if(!SafeSpawn(pos,region))continue;
            SpawnAt(pos,region,rule.kinds[spawnRandom.Next(rule.kinds.Length)],false);
            return;
        }
    }

    void SpawnGuardian(Vector3 pos,int region)
    {
        SpawnAt(pos,region,EnemyKind.Guardian,true);
    }

    void SpawnAt(Vector3 pos,int region,EnemyKind kind,bool boss)
    {
        if(!boss&&!SafeSpawn(pos,region))return;
        Enemy enemy=null;
        if(!boss)
            foreach(var e in enemies)
                if(e.region==region&&!e.boss&&e.kind==kind&&!e.obj.activeSelf){enemy=e;break;}

        if(enemy==null)
        {
            enemy=new Enemy{kind=kind,region=region,boss=boss};
            enemy.obj=BuildMonster(kind);
            enemies.Add(enemy);
            if(region==3)cave.Add(enemy.obj);
        }
        pos.y=0;
        enemy.obj.transform.position=pos;
        enemy.home=pos;
        float multiplier=1+region*.22f;
        enemy.max=Stats(enemy).health*multiplier;
        enemy.hp=enemy.max;
        enemy.cooldown=.5f;
        enemy.pathTimer=0;
        enemy.route.Clear();
        enemy.routeIndex=0;
        enemy.obj.SetActive(true);
    }

    GameObject BuildMonster(EnemyKind kind)
    {
        var root=new GameObject("Monster "+kind).transform;
        Color dark=new Color(.16f,.14f,.12f);
        if(kind==EnemyKind.Slime)
        {
            Shape("Body",PrimitiveType.Sphere,new Vector3(0,.45f,0),new Vector3(1.2f,.9f,1.2f),new Color(.42f,.83f,.23f),root);
            Shape("Eye L",PrimitiveType.Sphere,new Vector3(-.25f,.6f,-.48f),Vector3.one*.14f,dark,root);
            Shape("Eye R",PrimitiveType.Sphere,new Vector3(.25f,.6f,-.48f),Vector3.one*.14f,dark,root);
        }
        else if(kind==EnemyKind.Wolf||kind==EnemyKind.Boar||kind==EnemyKind.FrostWolf)
        {
            Color color=kind==EnemyKind.FrostWolf?new Color(.79f,.91f,1):kind==EnemyKind.Wolf?new Color(.48f,.53f,.66f):new Color(.62f,.36f,.22f);
            Shape("Body",PrimitiveType.Sphere,new Vector3(0,.66f,0),new Vector3(.95f,.95f,1.65f),color,root);
            Shape("Head",PrimitiveType.Sphere,new Vector3(0,.85f,-.82f),new Vector3(.78f,.85f,.82f),color,root);
            Shape("Snout",PrimitiveType.Cube,new Vector3(0,.68f,-1.22f),new Vector3(.48f,.35f,.55f),dark,root);
            for(int x=-1;x<=1;x+=2)
            {
                Shape("Ear",PrimitiveType.Cube,new Vector3(.27f*x,1.24f,-.8f),new Vector3(.21f,.42f,.24f),color,root);
                for(int z=-1;z<=1;z+=2)
                    Shape("Leg",PrimitiveType.Cube,new Vector3(.30f*x,.25f,.49f*z),new Vector3(.25f,.5f,.26f),dark,root);
                if(kind==EnemyKind.Boar)
                    Shape("Tusk",PrimitiveType.Cube,new Vector3(.31f*x,.62f,-1.29f),new Vector3(.13f,.38f,.16f),new Color(.92f,.88f,.68f),root);
            }
        }
        else if(kind==EnemyKind.Crab||kind==EnemyKind.Scorpion)
        {
            Color shell=kind==EnemyKind.Crab?new Color(.88f,.32f,.18f):new Color(.51f,.34f,.22f);
            Shape("Shell",PrimitiveType.Sphere,new Vector3(0,.4f,0),new Vector3(1.25f,.7f,1.15f),shell,root);
            for(int x=-1;x<=1;x+=2)
            {
                Shape("Claw",PrimitiveType.Sphere,new Vector3(.8f*x,.45f,-.65f),new Vector3(.60f,.4f,.65f),shell,root);
                for(int z=-1;z<=1;z++)Shape("Leg",PrimitiveType.Cube,new Vector3(.65f*x,.2f,z*.34f),new Vector3(.78f,.12f,.16f),shell,root);
            }
            if(kind==EnemyKind.Scorpion)Shape("Stinger",PrimitiveType.Capsule,new Vector3(0,.8f,.8f),new Vector3(.24f,.65f,.24f),dark,root);
        }
        else if(kind==EnemyKind.Skeleton)
        {
            Color bone=new Color(.87f,.83f,.69f);
            Shape("Skull",PrimitiveType.Sphere,new Vector3(0,1.55f,0),Vector3.one*.67f,bone,root);
            Shape("Ribs",PrimitiveType.Cube,new Vector3(0,.94f,0),new Vector3(.55f,.61f,.36f),bone,root);
            for(int x=-1;x<=1;x+=2)
            {
                Shape("Eye",PrimitiveType.Sphere,new Vector3(.14f*x,1.60f,-.3f),Vector3.one*.14f,dark,root);
                Shape("Arm",PrimitiveType.Cube,new Vector3(.43f*x,.85f,0),new Vector3(.17f,.7f,.18f),bone,root);
                Shape("Leg",PrimitiveType.Cube,new Vector3(.18f*x,.37f,0),new Vector3(.19f,.72f,.2f),bone,root);
            }
        }
        else
        {
            Color rock=new Color(.64f,.23f,.18f);
            Shape("Torso",PrimitiveType.Cube,new Vector3(0,1.22f,0),new Vector3(1.9f,1.8f,1.35f),rock,root);
            Shape("Head",PrimitiveType.Sphere,new Vector3(0,2.48f,0),new Vector3(1.3f,1.2f,1.2f),new Color(.88f,.39f,.19f),root);
            for(int x=-1;x<=1;x+=2)
            {
                Shape("Fist",PrimitiveType.Sphere,new Vector3(1.3f*x,1.28f,0),Vector3.one*.95f,rock,root);
                Shape("Leg",PrimitiveType.Cube,new Vector3(.55f*x,.35f,0),new Vector3(.75f,.70f,.9f),dark,root);
            }
        }
        return root.gameObject;
    }

    void TickCombat(float dt)
    {

        for(int region=0;region<RegionCount;region++)
        {
            if(!RegionOpen(region)||(underground!=(region==3)))continue;
            if(!regionStarted[region])StartRegionSpawns(region);
            spawnTimers[region]-=dt;
            if(spawnTimers[region]<=0)
            {
                SpawnRegular(region);
                spawnTimers[region]=SpawnRules[region].interval;
            }
        }

        foreach(var e in enemies)
        {
            if(!EnemyAvailable(e))continue;
            var stats=Stats(e);
            Vector3 pos=e.obj.transform.position;
            float distance=PlanarDistance(player.position,pos);
            e.cooldown-=dt;
            e.pathTimer-=dt;
            bool chasing=distance<=stats.aggro&&PlanarDistance(player.position,e.home)<stats.aggro+9;
            Vector3 target=chasing?player.position:e.home;
            if(chasing&&distance<=stats.reach&&CanStrike(pos,player.position))
            {
                if(e.cooldown<=0)
                {
                    int damage=Mathf.Max(2,Mathf.RoundToInt(stats.damage*(1+e.region*.22f))-TotalDefense());
                    health-=damage;
                    e.cooldown=stats.interval;
                    AddDamageText(player.position,"-"+damage,new Color(1,.42f,.3f));
                    ShowHitEffect(player.position,new Color(1,.25f,.16f));
                }
                continue;
            }
            if(PlanarDistance(pos,target)>.3f&&PlanarDistance(player.position,pos)<25)
                MoveEnemy(e,target,stats.speed*dt);
        }
        if(data.autoAttack)Attack(false);
    }

    bool CanStrike(Vector3 from,Vector3 to)
    {
        return SegmentClear(from,to);
    }
    void MoveEnemy(Enemy e,Vector3 target,float step)
    {
        Vector3 pos=e.obj.transform.position;target.y=pos.y;
        Vector3 next=Vector3.MoveTowards(pos,target,step);
        if(SegmentClear(pos,next)&&CurrentRegion(next)==e.region)
        {
            e.obj.transform.position=next;
            e.route.Clear();e.routeIndex=0;
        }
        else
        {
            if(e.pathTimer<=0)
            {
                e.pathTimer=1.2f;
                e.route.Clear();e.routeIndex=0;
                if(TryPlanPath(new Vector3(pos.x,1,pos.z),new Vector3(target.x,1,target.z),out var route))e.route.AddRange(route);
            }
            if(e.routeIndex>=e.route.Count)return;
            Vector3 point=e.route[e.routeIndex];point.y=pos.y;
            next=Vector3.MoveTowards(pos,point,step);
            if(!SegmentClear(pos,next)||CurrentRegion(next)!=e.region){e.route.Clear();return;}
            e.obj.transform.position=next;
            if(PlanarDistance(next,point)<.05f)e.routeIndex++;
        }
        Vector3 direction=e.obj.transform.position-pos;
        if(direction.sqrMagnitude>.0001f)e.obj.transform.rotation=Quaternion.LookRotation(-direction);
    }

    void Attack(bool manual=true)
    {
        if(attackTimer>0||player==null||health<=0)return;
        int weapon=data.weapon;
        float range=weapon==3?8:weapon==1?4:2.7f;
        Enemy best=NearestTarget(range);
        if(best==null){if(manual)Tell("攻击范围内没有敌人");return;}
        attackTimer=weapon==2?1.05f:weapon==3?.75f:.55f;
        Vector3 direction=best.obj.transform.position-player.position;direction.y=0;
        if(direction.sqrMagnitude>.001f)player.rotation=Quaternion.LookRotation(direction);
        ShowWeaponEffect(weapon,player.position,best.obj.transform.position);
        DamageEnemy(best,TotalAttack(),new Color(1,.83f,.30f));
    }

    Enemy NearestTarget(float range)
    {
        Enemy best=null;
        float nearest=range;
        foreach(var e in enemies)
        {
            if(!EnemyAvailable(e))continue;
            float distance=PlanarDistance(player.position,e.obj.transform.position);
            if(distance<=nearest&&CanStrike(player.position,e.obj.transform.position))
            {best=e;nearest=distance;}
        }
        return best;
    }

    void DamageEnemy(Enemy enemy,int damage,Color color)
    {
        enemy.hp=Mathf.Max(0,enemy.hp-damage);
        AddDamageText(enemy.obj.transform.position+Vector3.up*1.1f,"-"+damage,color);
        if(enemy.hp<=0)DefeatEnemy(enemy);
    }

    void DefeatEnemy(Enemy enemy)
    {
        if(!enemy.obj.activeSelf)return;
        enemy.obj.SetActive(false);
        DropEnemyLoot(enemy);
        var stats=Stats(enemy);
        data.gold+=stats.gold+enemy.region*2;
        int experience=stats.xp+enemy.region*2;
        bool leveled=GainExperience(experience);
        if(enemy.boss&&enemy.region==0)
        {
            data.forest=true;RefreshRegionGates();
            Tell("森林区域已解锁");
        }
        else if(enemy.boss&&enemy.region==1)
        {
            data.coast=true;RefreshRegionGates();
            Tell("海岸与雪地已解锁");
        }
        else if(enemy.boss&&enemy.region==4){data.desert=true;RefreshRegionGates();Tell("沙漠区域已解锁");}
        else if(enemy.boss&&enemy.region==2){data.ocean=true;RefreshRegionGates();Tell("海洋区域已解锁");}
        else Tell("击败 "+EnemyName(enemy)+"  金币+"+(stats.gold+enemy.region*2));
        Tell(message+"  经验+"+experience+(leveled?"  升级至 "+CharacterLevel():""));
        Save();
    }

    void ShowWeaponEffect(int weapon,Vector3 from,Vector3 to)
    {
        Vector3 direction=to-from;direction.y=0;
        if(direction.sqrMagnitude<.001f)direction=Vector3.forward;
        direction.Normalize();
        var root=new GameObject("Weapon effect").transform;
        root.position=from;
        root.rotation=Quaternion.LookRotation(direction);
        Color color=weapon==4?new Color(.45f,.85f,1):new Color(1,.79f,.26f);
        var effect=new CombatEffect{obj=root.gameObject,from=from,to=from,duration=.30f};
        if(weapon==3)
        {
            Shape("Arrow",PrimitiveType.Cube,new Vector3(0,0,.2f),new Vector3(.13f,.13f,1.15f),color,root);
            Shape("Arrow tip",PrimitiveType.Sphere,new Vector3(0,0,.75f),Vector3.one*.25f,Color.white,root);
            effect.to=new Vector3(to.x,1,to.z);effect.duration=.23f;
        }
        else if(weapon==1)
        {
            Shape("Spear thrust",PrimitiveType.Cube,new Vector3(0,.05f,1.6f),new Vector3(.20f,.18f,3.2f),new Color(.54f,.87f,1),root);
            Shape("Spear tip",PrimitiveType.Sphere,new Vector3(0,.05f,3.2f),Vector3.one*.38f,Color.white,root);
        }
        else if(weapon==2)
        {
            effect.from=new Vector3(to.x,.24f,to.z);effect.to=effect.from;
            effect.growth=1.5f;effect.duration=.42f;
            for(int i=0;i<14;i++)
            {
                float a=i*Mathf.PI*2/14;
                Shape("Shockwave",PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*1.1f,0,Mathf.Sin(a)*1.1f),new Vector3(.32f,.18f,.32f),new Color(1,.52f,.18f),root);
            }
        }
        else
        {
            for(int i=0;i<7;i++)
            {
                float angle=(-65+i*21)*Mathf.Deg2Rad;
                var slash=Shape("Blade arc",PrimitiveType.Cube,new Vector3(Mathf.Sin(angle)*1.55f,.05f,Mathf.Cos(angle)*1.55f),new Vector3(.65f,.13f,.26f),color,root);
                slash.transform.localRotation=Quaternion.Euler(0,-angle*Mathf.Rad2Deg,0);
            }
            effect.growth=.25f;
        }
        root.position=effect.from;
        combatEffects.Add(effect);
        ShowHitEffect(to+Vector3.up*.7f,color);
    }

    void ShowHitEffect(Vector3 point,Color color)
    {
        var obj=Shape("Hit flash",PrimitiveType.Sphere,point,Vector3.one*.42f,color);
        combatEffects.Add(new CombatEffect{obj=obj,from=point,to=point,duration=.22f,growth=1.5f});
    }

    void AddDamageText(Vector3 position,string text,Color color)
    {
        if(damageTexts.Count>=48)damageTexts.RemoveAt(0);
        damageTexts.Add(new DamageText{position=position,text=text,color=color});
    }

    void UpdateCombatEffects(float dt)
    {
        for(int i=combatEffects.Count-1;i>=0;i--)
        {
            var effect=combatEffects[i];effect.elapsed+=dt;
            float progress=Mathf.Clamp01(effect.elapsed/effect.duration);
            if(progress>=1){Destroy(effect.obj);combatEffects.RemoveAt(i);continue;}
            effect.obj.transform.position=Vector3.Lerp(effect.from,effect.to,progress);
            effect.obj.transform.localScale=Vector3.one*(1+effect.growth*progress);
        }
        for(int i=damageTexts.Count-1;i>=0;i--)
        {
            damageTexts[i].elapsed+=dt;
            if(damageTexts[i].elapsed>=.9f)damageTexts.RemoveAt(i);
        }
    }

    void ClearCombatEffects()
    {
        foreach(var effect in combatEffects)if(effect.obj!=null)Destroy(effect.obj);
        combatEffects.Clear();damageTexts.Clear();
    }

    void DrawCombatHUD()
    {
        if(monsterLabel==null)
        {
            monsterLabel=new GUIStyle(GUI.skin.label){font=uiFont,fontSize=18,alignment=TextAnchor.MiddleCenter};
            damageLabel=new GUIStyle(monsterLabel){fontSize=28,fontStyle=FontStyle.Bold};
        }
        foreach(var e in enemies)
        {
            if(!EnemyAvailable(e)||PlanarDistance(player.position,e.obj.transform.position)>16)continue;
            Vector3 screen=worldCamera.WorldToScreenPoint(e.obj.transform.position+Vector3.up*(e.boss?3.1f:1.9f));
            Vector2 ui=ToUI(new Vector2(screen.x,screen.y));
            if(screen.z<=0||ui.x<0||ui.x>720||ui.y<300||ui.y>1035)continue;
            monsterLabel.normal.textColor=e.boss?new Color(1,.73f,.32f):Color.white;
            GUI.Label(new Rect(ui.x-90,ui.y-26,180,26),EnemyName(e),monsterLabel);
            Fill(new Rect(ui.x-48,ui.y,96,9),new Color(.12f,.12f,.12f,.88f));
            Fill(new Rect(ui.x-48,ui.y,96*Mathf.Clamp01(e.hp/e.max),9),new Color(.88f,.24f,.19f));
        }
        foreach(var hit in damageTexts)
        {
            var screen=worldCamera.WorldToScreenPoint(hit.position+Vector3.up*(1+hit.elapsed*2));
            Vector2 ui=ToUI(new Vector2(screen.x,screen.y));
            if(screen.z<=0||ui.y<300||ui.y>1035)continue;
            Color color=hit.color;color.a=1-hit.elapsed/.9f;
            damageLabel.normal.textColor=color;
            GUI.Label(new Rect(ui.x-65,ui.y-28,130,48),hit.text,damageLabel);
        }
    }

    void DrawCombatControls()
    {
        int region=Mathf.Max(0,CurrentRegion(player.position));
        SpawnRule rule=SpawnRules[region];
        GUI.Box(new Rect(20,248,680,45),"怪物 "+CountMonsters(region)+"/"+rule.maximum+"   "+rule.interval+"秒刷新");
        if(GUI.Button(new Rect(375,1160,198,88),data.autoAttack?"自动攻击 开":"自动攻击 关"))
        {data.autoAttack=!data.autoAttack;Save();}
        if(GUI.RepeatButton(new Rect(583,1160,117,88),"攻击"))Attack();
    }
}
