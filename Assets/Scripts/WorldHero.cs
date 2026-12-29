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
            if(target==null){Tell("攻击范围内没有敌人");return;}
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
        for(int i=0;i<SkillNames.Length;i++)
        {
            Rect button=SkillSlot(i+1);
            float remaining=Mathf.Max(0,skillReadyAt[i]-Time.time);
            SkillDisc(button,remaining/SkillCooldowns[i],SkillColors[i]);
            string label=SkillNames[i];
            if(remaining>0) label=Mathf.CeilToInt(remaining)+"秒";
            GUI.Label(button,label,inventoryCenter);
            if(GUI.Button(button,GUIContent.none,GUIStyle.none)) CastSkill(i);
        }
    }

    bool wideMap;
    Rect MapRect => wideMap ? new Rect(20,257,316,316) : new Rect(20,257,174,174);
    float MapRadius => underground ? 20 : wideMap ? 205 : 32;
    const int TerrainSize=160;
    Vector3 MapCenter => wideMap && !underground ? Vector3.zero : player.position;
    readonly Color32[] terrainPixels=new Color32[TerrainSize*TerrainSize];
    Texture2D mapTerrain;
    Vector3 terrainCenter;
    float terrainRadius;
    int terrainUnlocks;

    void OnDestroy()
    {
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
           PlanarDistance(terrainCenter,MapCenter)<step) return;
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
