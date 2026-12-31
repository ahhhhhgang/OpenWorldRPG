using UnityEngine;

public partial class WorldGame
{
    static readonly string[] SkillNames = { "群攻", "强击", "治疗" };
    static readonly float[] SkillCooldowns = { 6, 4, 15 };
    static readonly Color[] SkillColors = {
        new Color(1,.66f,.22f), new Color(.36f,.8f,1), new Color(.38f,.94f,.62f)
    };
    readonly float[] skillReadyAt = new float[SkillNames.Length];
    void ReadSkillKeys()
    {
        if(Input.GetKeyDown(KeyCode.Alpha1)) CastSkill(0);
        if(Input.GetKeyDown(KeyCode.Alpha2)) CastSkill(1);
        if(Input.GetKeyDown(KeyCode.Alpha3)) CastSkill(2);
    }

    void CastSkill(int index)
    {
        if(health<=0 || panel!="" || Time.time<skillReadyAt[index]) return;
        Color color=SkillColors[index];
        if(index==2)
        {
            float maximum=MaxHealth();
            if(health>=maximum){Tell("生命值已满");return;}
            float restored=Mathf.Min(maximum-health,Mathf.Ceil(maximum*3/10));
            health+=restored;
            AddDamageText(player.position,"+"+restored,color);
            ShowHitEffect(player.position,color);
        }
        else
        {
            bool area=index==0;
            float range=area?5:9;
            Enemy target=NearestTarget(range);
            if(!area && target==null){Tell("攻击范围内没有敌人");return;}
            BeginStrike(target!=null?target.obj.transform.position:player.position+player.forward,area);
            int damage=TotalAttack()*(area?2:3);
            if(area)
            {
                foreach(var enemy in enemies)
                {
                    if(!EnemyAvailable(enemy)) continue;
                    Vector3 position=enemy.obj.transform.position;
                    if(PlanarDistance(player.position,position)>range || !CanStrike(player.position,position)) continue;
                    ShowHitEffect(position+Vector3.up,color);
                    DamageEnemy(enemy,damage,color);
                }
            }
            else
            {
                ShowWeaponEffect(3,player.position,target.obj.transform.position);
                ShowHitEffect(target.obj.transform.position+Vector3.up,color);
                DamageEnemy(target,damage,color);
            }
        }
        skillReadyAt[index]=Time.time+SkillCooldowns[index];
    }

    void DrawSkillBar()
    {
        for(int i=0;i<SkillCenters.Length;i++)
        {
            bool dodge=i==3;
            float remaining=dodge?rollReady:skillReadyAt[i]-Time.time;
            var c=SkillCenters[i];
            SkillDisc(c,remaining/(dodge?1.8f:SkillCooldowns[i]),dodge?AccentColor:SkillColors[i],i);
            string label=dodge?"翻滚":SkillNames[i];
            IconCaption(c,remaining>0?(dodge?remaining.ToString("0.0"):Mathf.CeilToInt(remaining)+"秒"):label);
            if(GUI.Button(SkillSlot(i),GUIContent.none,GUIStyle.none)){
                if(dodge)Dodge();else CastSkill(i);
            }
        }
    }

    bool defeated;
    int lostGold;
    void DefeatHero()
    {
        if(defeated)return;
        defeated=true;
        health=0;
        TickTrials(0);
        ClearCombatEffects();
        CancelMovement();
        roll=rollReady=shake=freezeFrame=rangerSwing=attackTimer=0;
        combo=streak=0;chainTime=killTime=0;
        panel="";
        tapFinger=-1;
        pinchDistance=0;
        lostGold=Mathf.Min(5,data.gold);
        data.gold-=lostGold;
        ranger.localRotation=Quaternion.Euler(0,0,78);
        Save();
    }

    void ReviveHero()
    {
        if(!defeated)return;
        if(underground)ToggleCave();
        player.position=lastRangerPosition=Vector3.up;
        ranger.localRotation=Quaternion.identity;
        cameraInitialized=false;
        health=MaxHealth();
        defeated=false;
        combatUntil=0;
        UpdateRegionTravel();
        UpdateSeason();
        UpdateCamera();
        Tell("已在营地复苏，生命恢复");
        Save();
    }

    void DrawDefeat()
    {
        Fill(new Rect(0,0,720,1280),new Color(.085f,.035f,.105f,.72f));
        Frame(new Rect(72,312,576,404),PanelColor,new Color(.90f,.52f,.37f));
        DrawItemIcon(new Rect(311,336,98,98),ItemId.Bone);
        GUI.Label(new Rect(84,436,552,66),"你倒下了",openingTitle??inventoryCenter);
        GUI.Label(new Rect(84,517,552,50),"遗失金币 ×"+lostGold+"    背包与任务进度已保留",inventoryCenter);
        if(InventoryButton(new Rect(141,597,438,82),"返回营地 · 恢复全部生命",true))ReviveHero();
    }

    void DrawHeroHealth()
    {
        if(Event.current.type!=EventType.Repaint)return;
        var p=worldCamera.WorldToScreenPoint(ranger.position+Vector3.up*(ModelScale*3.94f));
        var at=ToUI(new Vector2(p.x,p.y));
        float x=at.x-63,y=at.y-16;
        Pill(new Rect(x-2,y-2,130,19),new Color(.09f,.09f,.18f));
        Pill(new Rect(x,y,126,15),TextColor);
        Pill(new Rect(x+2,y+2,122,11),PanelColor);
        Pill(new Rect(x+2,y+2,122*Mathf.Clamp01(health/MaxHealth()),11),new Color(.24f,.90f,.55f));
    }

    bool wideMap;
    Rect MapRect => wideMap ? new Rect(20,257,316,316) : new Rect(20,257,174,174);
    float MapRadius => underground ? 20 : wideMap ? 272 : 32;
    const int TerrainSize=112;
    Vector3 MapCenter => wideMap && !underground ? Vector3.zero : player.position;
    readonly Color32[] terrainPixels=new Color32[TerrainSize*TerrainSize];
    Texture2D mapTerrain;
    Vector3 terrainCenter;
    float terrainRadius;
    int terrainUnlocks;

    void OnDestroy()
    {
        if(portrait!=null){portrait.Release();if(Application.isPlaying)Destroy(portrait);else DestroyImmediate(portrait);}
        if(noise!=null){if(Application.isPlaying)Destroy(noise);else DestroyImmediate(noise);}
        if(dial!=null){if(Application.isPlaying)Destroy(dial);else DestroyImmediate(dial);}
        foreach(var mat in new[]{actorMaterial,groundMaterial})
            if(mat!=null){if(Application.isPlaying) Destroy(mat); else DestroyImmediate(mat);}
        foreach(var mat in paintMaterials.Values)
            if(Application.isPlaying) Destroy(mat); else DestroyImmediate(mat);
        foreach(var mesh in modelMeshes.Values)
            if(Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        if(mapTerrain!=null && Application.isPlaying) Destroy(mapTerrain);
    }

    Color TerrainColor(Vector3 position)
    {
        if(underground) return Allowed(position)?RegionColors[3]:PanelColor;
        int region=SurfaceRegion(position);
        if(region<0) return PanelColor;
        if(!RegionOpen(region)) return new Color(.21f,.23f,.28f);
        if(region==0 && InLake(position)) return RegionColors[7];
        if(OnRoad(position)) return new Color(.94f,.77f,.48f);
        Color baseColor=groundColors[Cell(Mathf.RoundToInt(position.x),Mathf.RoundToInt(position.z))];
        baseColor.a=1;
        return Color.Lerp(baseColor,PanelColor,.35f);
    }

    void UpdateMapTerrain()
    {
        int unlocks=(data.forest?1:0)|(data.coast?2:0)|(data.desert?4:0)|(data.ocean?8:0);
        float step=2*MapRadius/TerrainSize;
        if(mapTerrain!=null && terrainRadius==MapRadius && terrainUnlocks==unlocks &&
           PlanarDistance(terrainCenter,MapCenter)<Mathf.Max(step,1.25f)) return;
        if(mapTerrain==null)
            mapTerrain=new Texture2D(TerrainSize,TerrainSize,TextureFormat.RGBA32,false);
        terrainCenter=MapCenter;
        terrainRadius=MapRadius;
        terrainUnlocks=unlocks;
        // Texture rows run bottom to top. Undo the camera heading for sampling.
        float unit=step/Mathf.Sqrt(2);
        for(int y=0;y<TerrainSize;y++)
        for(int x=0;x<TerrainSize;x++)
        {
            Vector3 offset=new Vector3(x+y+1-TerrainSize,0,y-x)*unit;
            terrainPixels[y*TerrainSize+x]=Known(terrainCenter+offset)?TerrainColor(terrainCenter+offset):new Color(.09f,.12f,.21f);
        }
        mapTerrain.SetPixels32(terrainPixels);
        mapTerrain.Apply(false);
    }

    // Match the camera's 45-degree heading, keeping the player at the centre.
    Vector2 MapPoint(Vector3 world)
    {
        Vector3 delta=world-MapCenter;
        float scale=MapRect.width/(2*MapRadius*Mathf.Sqrt(2));
        return MapRect.center+new Vector2(delta.x-delta.z,-delta.x-delta.z)*scale;
    }

    void MapMarker(Vector3 position,float size,Color color)
    {
        if(!Known(position))return;
        Vector2 point=MapPoint(position);
        Rect map=MapRect;
        float margin=size/2+2;
        if(Mathf.Abs(point.x-map.center.x)>map.width/2-margin ||
           Mathf.Abs(point.y-map.center.y)>map.height/2-margin) return;
        Fill(new Rect(point.x-margin,point.y-margin,size+4,size+4),PanelColor);
        Fill(new Rect(point.x-size/2,point.y-size/2,size,size),color);
    }

    void DrawMinimap()
    {
        Rect map=MapRect;
        if(GUI.Button(map,GUIContent.none,GUIStyle.none)) wideMap=!wideMap;
        if(Event.current.type!=EventType.Repaint) return;
        Fill(map,AccentColor);
        UpdateMapTerrain();
        GUI.DrawTexture(new Rect(map.x+2,map.y+2,map.width-4,map.height-4),mapTerrain);
        Color grid=new Color(1,1,1,.15f);
        for(int i=1;i<4;i++)
        {
            Fill(new Rect(map.x+i*map.width/4,map.y,1,map.height),grid);
            Fill(new Rect(map.x,map.y+i*map.height/4,map.width,1),grid);
        }
        if(underground) MapMarker(new Vector3(CaveX,0,0),11,Color.cyan);
        else
        {
            foreach(var chest in chests)
                if(ChestAvailable(chest))
                    MapMarker(chest.site.position,9,ChestLocked(chest)?new Color(1,.34f,.13f):new Color(1,.78f,.12f));
            DrawDiscoveries();
            MapMarker(WorkbenchPosition,8,Color.green);
            MapMarker(new Vector3(-10,0,-10),10,Color.cyan);
        }
        foreach(var enemy in enemies)
            if(EnemyAvailable(enemy))
                MapMarker(enemy.obj.transform.position,enemy.boss?10:5,enemy.boss?Color.magenta:IsShooter(enemy.kind)?new Color(1,.52f,.08f):Color.red);
        foreach(var loot in groundLoot)
            if(LootAvailable(loot)) MapMarker(loot.position,5,Color.yellow);
        if(destinationMarker.activeSelf) MapMarker(destinationMarker.transform.position,7,AccentColor);
        MapMarker(player.position,10,Color.white);
        GUI.Label(new Rect(map.xMax-34,map.y+2,32,32),wideMap?"-":"+",inventoryCenter);
    }
}
