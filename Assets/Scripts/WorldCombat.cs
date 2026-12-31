using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    enum EnemyKind { Slime, Wolf, Boar, Skeleton, Guardian, FrostWolf, Scorpion, Crab, Sprout, Moth, Armadillo, Ray, Stag, Phoenix, Leviathan, Seedling, IceWisp, Thorn, Frog, Crocodile, Ghost, Hydra, Ember, Magma, Inferno }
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
        new EnemyStats("海蟹",52,10,2.0f,6,1.8f,1.4f,10,16),
        new EnemyStats("蘑菇精",28,5,1.9f,6,1.5f,1.3f,4,8),
        new EnemyStats("月翼蛾",38,8,3.4f,8,2.2f,1.5f,7,12),
        new EnemyStats("岩甲兽",78,12,1.5f,6,1.8f,1.6f,11,18),
        new EnemyStats("星斑鳐",49,10,3.6f,8,2.1f,1.2f,10,16),
        new EnemyStats("霜冠鹿王",165,12,2.6f,11,2.3f,1.6f,80,85),
        new EnemyStats("赤焰不死鸟",175,14,2.3f,11,2.4f,1.8f,95,95),
        new EnemyStats("深海龙君",195,13,2.1f,11,2.4f,1.6f,110,105),
        new EnemyStats("弹荚花",23,5,1.65f,8,6,2.5f,5,9),
        new EnemyStats("冰晶灵",42,9,2,9,7,2.4f,11,18),
        new EnemyStats("毒刺仙掌",48,10,1.75f,9,6.5f,2.2f,12,19),
        new EnemyStats("毒蛙",35,8,2.8f,6,1.6f,1.3f,8,14),
        new EnemyStats("鳄鱼",62,11,2.5f,7,2,1.5f,11,18),
        new EnemyStats("幽灵",40,8,3,7,1.9f,1.4f,10,16),
        new EnemyStats("九头蛇",220,14,1.8f,10,2.7f,1.4f,88,99),
        new EnemyStats("火元素",45,10,3,6,1.7f,1.2f,11,17),
        new EnemyStats("熔岩兽",72,13,2.1f,7,2,1.4f,14,20),
        new EnemyStats("炎魔领主",250,16,2,10,2.8f,1.3f,99,110)
    };

    static readonly SpawnRule[] SpawnRules =
    {
        new SpawnRule(10,18,6,EnemyKind.Sprout,EnemyKind.Slime,EnemyKind.Wolf,EnemyKind.Boar,EnemyKind.Seedling),
        new SpawnRule(12,24,5,EnemyKind.Seedling,EnemyKind.Moth,EnemyKind.Sprout,EnemyKind.Wolf,EnemyKind.Boar,EnemyKind.Skeleton),
        new SpawnRule(12,28,4,EnemyKind.Boar,EnemyKind.IceWisp,EnemyKind.Skeleton,EnemyKind.Ray),
        new SpawnRule(5,8,8,EnemyKind.Thorn,EnemyKind.Armadillo,EnemyKind.Slime,EnemyKind.Skeleton),
        new SpawnRule(10,20,6,EnemyKind.Seedling,EnemyKind.Sprout,EnemyKind.Slime,EnemyKind.Boar,EnemyKind.Wolf),
        new SpawnRule(10,22,5,EnemyKind.IceWisp,EnemyKind.Moth,EnemyKind.FrostWolf,EnemyKind.Skeleton),
        new SpawnRule(10,22,5,EnemyKind.Thorn,EnemyKind.Armadillo,EnemyKind.Scorpion,EnemyKind.Skeleton),
        new SpawnRule(10,20,5,EnemyKind.Crab,EnemyKind.Ray)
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
        if(e.kind!=EnemyKind.Guardian)return VariantNames[e.variant]+Stats(e).name;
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
        foreach(var den in Dens)
            if(!BossDefeated(den.region)) SpawnAt(den.position,den.region,den.kind,true);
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
        float half=region==3?11:region==0?RegionHalfSize-2:150;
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
            var kind=rule.kinds[spawnRandom.Next(rule.kinds.Length)];
            if(region==3&&dungeon>0)kind=dungeon==1?(EnemyKind)((int)EnemyKind.Frog+spawnRandom.Next(3)):(spawnRandom.Next(2)==0?EnemyKind.Ember:EnemyKind.Magma);
            if(region==0 && CountMonsters(region)==1) kind=EnemyKind.Seedling;
            SpawnAt(pos,region,kind,false);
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
                if(e.region==region&&!e.boss&&e.kind==kind&&!e.obj.activeSelf&&!trial.Contains(e)){enemy=e;break;}

        if(enemy==null)
        {
            enemy=new Enemy{kind=kind,region=region,boss=boss};
            enemy.obj=BuildMonster(kind);
            enemy.motion.renderer=enemy.obj.GetComponent<MeshRenderer>();
            if(boss && region==3&&dungeon>0)enemy.special=new BossAttack{den=new Den(3,kind,CaveX+8,7,3.5f,1.45f,dungeon==1?0x84e32d:0xff541f)};
            else if(boss && kind!=EnemyKind.Guardian) enemy.special=new BossAttack{den=Array.Find(Dens,d=>d.kind==kind)};
            enemies.Add(enemy);
            if(region==3)cave.Add(enemy.obj);
        }
        pos.y=0;
        enemy.obj.transform.position=pos;
        enemy.home=pos;
        float multiplier=1+region*.22f;
        enemy.max=Stats(enemy).health*multiplier;
        enemy.variant=boss||!Application.isPlaying?0:RollVariant();
        enemy.furious=false;
        enemy.charge=enemy.rush=enemy.statusTime=0;
        if(enemy.variant==1)enemy.max*=1.7f;
        enemy.hp=enemy.max;
        enemy.cooldown=.5f;
        enemy.pathTimer=0;
        enemy.route.Clear();
        enemy.routeIndex=0;
        ResetMotion(enemy,pos);
        enemy.obj.SetActive(true);
    }

    float combatUntil;
    bool InCombat=>Time.time<combatUntil;
    void FocusCombat()
    {
        combatUntil=Time.time+2.2f;
        if(gatherTarget!=null)CancelMovement();
    }

    void TickCombat(float dt)
    {
        TickShots(dt);
        if(health<=0)return;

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
            if(distance>30 && !e.boss && e.variant==0 && e.statusTime<=0){
                e.cooldown-=dt;
                e.pathTimer-=dt;
                continue;
            }
            if(EnemyBehavior(e,dt,distance))continue;
            e.cooldown-=dt*(e.furious?1.65f:1);
            e.pathTimer-=dt;
            e.motion.aiming=false;
            bool chasing=distance<=PackRange(e,stats.aggro)&&PlanarDistance(player.position,e.home)<stats.aggro+9;
            if(chasing)
            {
                if(InCombat)combatUntil=Mathf.Max(combatUntil,Time.time+.5f);
                e.motion.patrolling=false;
                if(distance<=stats.reach || (e.special!=null && e.special.remaining>0))
                    FaceEnemyTarget(e,player.position-pos,dt);
            }
            else if(!e.boss)
            {
                if(distance<23) Patrol(e,dt);
                continue;
            }
            if(e.special!=null && TickBossAttack(e,dt,chasing,distance)) continue;
            Vector3 target=chasing?player.position:e.home;
            if(chasing&&distance<=stats.reach&&CanStrike(pos,player.position))
            {
                FocusCombat();
                e.motion.aiming=true;
                if(e.cooldown<=0)
                {
                    int damage=Mathf.Max(2,Mathf.RoundToInt(stats.damage*(1+e.region*.22f))-TotalDefense());
                    if(e.variant==3)damage+=4;
                    if(e.variant==6)damage+=9;
                    if(e.variant==4)damage+=J.floor/2;
                    e.motion.attack=1;
                    e.cooldown=stats.interval;
                    if(IsShooter(e.kind))
                    {
                        FireShot(e.kind,pos,player.position,damage);
                        continue;
                    }
                    if(roll>0)continue;
                    health-=damage;
                    AddDamageText(player.position,"-"+damage,new Color(1,.42f,.3f));
                    ShowHitEffect(player.position,new Color(1,.25f,.16f));
                }
                continue;
            }
            if(PlanarDistance(pos,target)>.3f&&PlanarDistance(player.position,pos)<25)
                MoveEnemy(e,target,stats.speed*(e.furious?1.45f:1),dt);
        }
        if(data.autoAttack&&roll<=0&&rangerSwing<=0)Attack(false);
        foreach(var enemy in enemies)
            if(EnemyAvailable(enemy) && PlanarDistance(enemy.obj.transform.position,player.position)<24)
                PoseMonster(enemy,dt);
    }

    bool CanStrike(Vector3 from,Vector3 to)
    {
        return SegmentClear(from,to);
    }
    void MoveEnemy(Enemy e,Vector3 target,float speed,float dt)
    {
        float step=speed*dt;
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
        FaceEnemyTarget(e,direction,dt);
    }

    void Attack(bool manual=true)
    {
        if(roll>0||attackTimer>0||player==null||health<=0)return;
        int weapon=data.weapon;
        float range=weapon==3?8:weapon==1?4:2.7f;
        Enemy best=NearestTarget(range);
        if(best==null&&!manual)return;
        attackTimer=weapon==2?1.05f:weapon==3?.75f:.55f;
        Vector3 point=best!=null?best.obj.transform.position:player.position+player.forward*range-Vector3.up;
        BeginStrike(point,false);
        ShowWeaponEffect(weapon,player.position,point);
        if(best!=null)DamageEnemy(best,TotalAttack(),new Color(1,.83f,.30f));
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
        bool critical=Impact(enemy,ref damage,ref color);
        enemy.motion.hit=1;
        enemy.hp=Mathf.Max(0,enemy.hp-damage);
        AddDamageText(enemy.obj.transform.position+Vector3.up*1.1f,(critical?"暴击 ":"-")+damage,color);
        if(enemy.hp<=0)DefeatEnemy(enemy);
    }

    void DefeatEnemy(Enemy enemy)
    {
        if(!enemy.obj.activeSelf)return;
        RewardKill(enemy);
        enemy.obj.SetActive(false);
        if(!enemy.boss) data.questKills++;
        if(enemy.special!=null)
        {
            ClearWarning(enemy.special);
            if(enemy.region!=3)data.defeatedBosses|=1<<enemy.region;
            RefreshChests();
        }
        DropEnemyLoot(enemy);
        var stats=Stats(enemy);
        data.gold+=stats.gold+enemy.region*2;
        if(enemy.boss&&enemy.region==3)data.dungeonVictories|=1<<dungeon;
        int experience=Awardable(stats.xp+enemy.region*2);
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
        else if(enemy.boss&&enemy.region==3)Tell("秘境已通关，返回蓝色入口离开");
        else if(enemy.special!=null) Tell("击败 "+EnemyName(enemy)+"，王冠宝箱已解锁");
        else Tell("击败 "+EnemyName(enemy)+"  金币+"+(stats.gold+enemy.region*2));
        Tell(message+(experience>0?"  经验+"+experience:"  已满级")+(leveled?"  升级至 "+CharacterLevel():""));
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
        Color color=ElementColors[J.element];
        var effect=new CombatEffect{obj=root.gameObject,from=from,to=from,duration=.30f};
        if(weapon==3)
        {
            Shape("Arrow",PrimitiveType.Cube,new Vector3(0,0,.2f),new Vector3(.13f,.13f,1.15f),color,root);
            Shape("Arrow tip",PrimitiveType.Sphere,new Vector3(0,0,.75f),Vector3.one*.25f,Color.white,root);
            effect.to=new Vector3(to.x,1,to.z);effect.duration=.23f;
        }
        else if(weapon==1)
        {
            Shape("Spear thrust",PrimitiveType.Cube,new Vector3(0,.05f,1.6f),new Vector3(.20f,.18f,3.2f),color,root);
            Shape("Spear tip",PrimitiveType.Sphere,new Vector3(0,.05f,3.2f),Vector3.one*.38f,Color.white,root);
        }
        else if(weapon==2)
        {
            effect.from=new Vector3(to.x,.24f,to.z);effect.to=effect.from;
            effect.growth=1.5f;effect.duration=.42f;
            for(int i=0;i<14;i++)
            {
                float a=i*Mathf.PI*2/14;
                Shape("Shockwave",PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*1.1f,0,Mathf.Sin(a)*1.1f),new Vector3(.32f,.18f,.32f),color,root);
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
        foreach(var shot in shots) shot.obj.SetActive(false);
        foreach(var enemy in enemies)
            if(enemy.special!=null) ClearWarning(enemy.special);
        foreach(var effect in combatEffects)
            if(effect.obj!=null){
                if(Application.isPlaying)Destroy(effect.obj);
                else DestroyImmediate(effect.obj);
            }
        combatEffects.Clear();damageTexts.Clear();
    }

    static void Pill(Rect rect,Color tint)
    {
        if(rect.width<=0) return;
        GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,tint,0,
            Mathf.Min(rect.height,rect.width)*.5f);
    }

    void DrawEnemyHealth(Enemy enemy,Vector2 anchor)
    {
        bool boss=enemy.boss;
        float width=boss?128:76;
        float height=boss?14:10;
        float left=anchor.x-width*.5f,top=anchor.y-height-7;
        float ratio=Mathf.Clamp01(enemy.hp/enemy.max);
        Color ink=new Color(.19f,.125f,.245f,.91f);
        Color rim=boss?new Color(1,.807f,.343f):new Color(1,.955f,.881f);
        Color coral=boss?new Color(.79f,.31f,.86f):new Color(1,.36f,.46f);
        Pill(new Rect(left-1,top, width+2,height+2),ink);
        Pill(new Rect(left,top,width,height),rim);
        Pill(new Rect(left+1.5f,top+1.5f,width-3,height-3),new Color(.305f,.216f,.345f));
        float fill=(width-4)*ratio;
        Pill(new Rect(left+2,top+2,fill,height-4),coral);
        Pill(new Rect(left+4,top+2.5f,fill-4,2),new Color(1,1,1,.4f));
        if(boss)
            for(int i=1;i<4;i++) Fill(new Rect(left+width*i/4,top+2,1.5f,height-4),ink);
        var title=new Rect(anchor.x-84,top-25,168,25);
        monsterLabel.normal.textColor=ink;
        string name=EnemyName(enemy);
        GUI.Label(title,name,monsterLabel);
        title.y-=1.7f;
        monsterLabel.normal.textColor=boss?rim:Color.white;
        GUI.Label(title,name,monsterLabel);
    }

    void DrawCombatHUD()
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(monsterLabel==null)
        {
            monsterLabel=new GUIStyle(GUI.skin.label){font=uiFont,fontSize=17,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            damageLabel=new GUIStyle(monsterLabel){fontSize=28,fontStyle=FontStyle.Bold};
        }
        foreach(var e in enemies)
        {
            if(!EnemyAvailable(e)) continue;
            float distance=PlanarDistance(player.position,e.obj.transform.position);
            if(distance>Mathf.Max(16,16/data.zoom)) continue;
            if(!e.boss && e.hp>=e.max && distance>Stats(e).aggro) continue;
            float head=e.special!=null?4.95f:e.boss?4.5f:e.kind==EnemyKind.Slime?1.95f:2.97f;
            Vector3 screen=worldCamera.WorldToScreenPoint(e.obj.transform.position+Vector3.up*ModelScale*head);
            Vector2 ui=ToUI(new Vector2(screen.x,screen.y));
            if(screen.z<=0||ui.x<0||ui.x>720||ui.y<300||ui.y>ControlsTop-20)continue;
            DrawEnemyHealth(e,ui);
        }
        foreach(var hit in damageTexts)
        {
            var screen=worldCamera.WorldToScreenPoint(hit.position+Vector3.up*(1+hit.elapsed*2));
            Vector2 ui=ToUI(new Vector2(screen.x,screen.y));
            if(screen.z<=0||ui.y<300||ui.y>ControlsTop-20)continue;
            Color color=hit.color;color.a=1-hit.elapsed/.9f;
            damageLabel.fontSize=hit.text.StartsWith("暴击")?36+(int)(14*Mathf.Sin(Mathf.Min(1,hit.elapsed*4)*Mathf.PI)):28;
            damageLabel.normal.textColor=color;
            GUI.Label(new Rect(ui.x-65,ui.y-28,130,48),hit.text,damageLabel);
        }
    }

    void DrawCombatControls()
    {
        var attack=AttackButton;
        var c=attack.center;
        Pill(new Rect(c.x-72,c.y-72,144,144),PanelColor);
        Pill(new Rect(c.x-67,c.y-68,134,134),Brass);
        Pill(new Rect(c.x-62,c.y-63,124,124),new Color(.79f,.27f,.18f));
        Pill(new Rect(c.x-56,c.y-59,112,108),new Color(.98f,.49f,.24f));
        DrawItemIcon(new Rect(c.x-48,c.y-55,96,96),ItemId.Sword);
        IconCaption(c+Vector2.up*12,"攻击");
        if(GUI.RepeatButton(attack,GUIContent.none,GUIStyle.none))Attack();
    }
}
