using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame : MonoBehaviour
{
    [Serializable] public class SaveData
    {
        public int wood, stone, fish, herbs, gold, xp, weapon, armor, accessory;
        public bool forest, coast, desert, ocean; public int unlockedWeapons = 1;
        public int axeLevel=1,pickLevel=1,sickleLevel=1,rodLevel=1;
        public int copperOre,ironOre,potions;
        public bool autoAttack;
        public int combatVersion,levelVersion,dungeonVictories;
        public int strength,vitality,endurance,agility;
        public List<EquipmentItem> gear=new List<EquipmentItem>();
        public int[] gearSlots=new int[12];
        public int equipmentVersion,nextGearId=1;
        public int slimeGel,wolfPelt,boarMeat,bone,guardianShard,crabShell,frostCrystal,venom;
        public int openedChests,defeatedBosses;
        public int claimedQuests,trackedGoal,questWood,questKills;
        public float zoom=1f;
        public float x, z;
        public Journey journey=new Journey();
    }
    class Node
    {
        public GameObject obj;
        public string type;
        public int hp, max;
        public Vector3 position;
        public float respawn;
        public float obstacleRadius;
        public Bounds hitBounds;
    }
    class Enemy
    {
        public GameObject obj;
        public Vector3 home;
        public float hp, max, cooldown;
        public int region;
        public bool boss, furious;
        public int variant, ailment;
        public float statusTime, tick, charge, rush;
        public Vector3 chargeDir;
        public EnemyKind kind;
        public BossAttack special;
        public readonly MonsterMotion motion=new MonsterMotion();
        public float pathTimer;
        public readonly List<Vector3> route=new List<Vector3>();
        public int routeIndex;
    }
    readonly List<Node> nodes = new List<Node>();
    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<GameObject> cave = new List<GameObject>();
    SaveData data = new SaveData();
    const float ModelScale=.68f;
    const float BaseViewSize=10.5f;
    Transform player, ranger, cameraRig;
    Vector3 cameraFocus;
    int tapFinger=-1;
    Vector2 tapStart;
    float pinchDistance;
    Camera worldCamera;
    Font uiFont;
    WorldVisualAssets visuals;
    MaterialPropertyBlock colorBlock;
    static readonly Vector2 LakeCenter = new Vector2(7,7);
    static readonly Vector2 LakeRadius = new Vector2(5.3f,3.8f);
    static readonly Vector2 SecondLakeCenter = new Vector2(-25,25);
    static readonly Vector2 SecondLakeRadius = new Vector2(7.5f,5.2f);
    const float RegionHalfSize = 48;
    const float CaveX = 350;
    float health = 100, attackTimer, messageTime, autosave;
    string message = "", panel = "";
    Vector3 destination;
    bool movingToTarget;

    bool cameraInitialized;
    GameObject destinationMarker;
    int caveSeed;
    bool underground;
    Vector3 surfacePosition;
    readonly string[] weapons = { "短剑", "长枪", "战锤", "弓", "铁剑" };


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame()
    {
        if (FindObjectOfType<WorldGame>() == null)
            new GameObject("Open World RPG").AddComponent<WorldGame>();
    }
    void Start()
    {
        LoadItemArt();
        uiFont=Resources.Load<Font>("NotoSansSC");
        if(uiFont==null) Debug.LogError("Embedded Chinese font was not loaded.");
        Screen.orientation = ScreenOrientation.Portrait;
        var cam = Camera.main;
        if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); }
        worldCamera = cam; cameraRig = cam.transform; cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.36f,.60f,.68f);
        if(!Application.isPlaying){EnterWorld();return;}
        openingArt=Resources.Load<Texture2D>("CampOpening");
        if(PlayerPrefs.HasKey(SaveKey))ReadOpeningSave(PlayerPrefs.GetString(SaveKey));
    }

    void EnterWorld()
    {
        openingArt=null;
        previousSave=null;
        NormalizeTools();
        NormalizeCombat();
        NormalizeEquipment();
        NormalizeCharacter();
        data.questWood=Mathf.Max(data.questWood,data.wood);
        health=MaxHealth();
        colorBlock=new MaterialPropertyBlock();
        visuals=Resources.Load<WorldVisualAssets>("WorldVisualAssets");
        if(visuals==null || visuals.material==null) throw new InvalidOperationException("Missing world visual assets");
        PrepareArt();
        Application.targetFrameRate = 60;
        RenderSettings.ambientLight = new Color(.55f,.62f,.68f);
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.3f;
        light.transform.rotation = Quaternion.Euler(50,-35,0);
        data.zoom=data.zoom>0?Mathf.Clamp(data.zoom,.5f,2f):1f;
        CreateAdventurer(new Vector3(data.x,1,data.z));
        destinationMarker = Shape("Destination", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.65f,.025f,.65f), new Color(.96f,.85f,.40f));
        destinationMarker.SetActive(false);
        GenerateWorld();
        EnsureWalkablePosition();
        StartJourney();
        UpdateCamera();
    }
    void CreateAdventurer(Vector3 position)
    {
        player = new GameObject("Ember ranger").transform;
        if(!Allowed(position)) position = new Vector3(0,1,0);
        player.position = position;
        ranger=new GameObject("Ranger").transform;
        ranger.SetParent(player,false);
        ranger.localPosition=Vector3.down;
        ranger.localScale=Vector3.one*ModelScale;
        player.rotation=Quaternion.Euler(0,215,0);
        Model(ranger,"Ranger",Ranger);
        rangerRenderer=ranger.GetComponent<MeshRenderer>();
        var arm=new GameObject("Sword arm").transform;
        arm.SetParent(ranger,false);
        Model(arm,"Sword arm",SwordArm);
        swordRenderer=arm.GetComponent<MeshRenderer>();
        var freeArm=new GameObject("Free arm").transform;
        freeArm.SetParent(ranger,false);
        Model(freeArm,"Free arm",FreeArm);
        freeRenderer=freeArm.GetComponent<MeshRenderer>();
        lastRangerPosition=position;
        RefreshRelics();
    }
    static Rect HudRect => new Rect(20,32,680,148);
    const float ControlsTop=1040;
    // Centres follow the two thumb arcs. The very same hit boxes shield the world.
    static readonly Vector2[] MenuCenters={
        new Vector2(72,1040),new Vector2(132,1152),new Vector2(252,1182),new Vector2(68,914)
    };
    static readonly Vector2[] SkillCenters={
        new Vector2(550,984),new Vector2(650,942),new Vector2(416,1190),new Vector2(447,1078)
    };
    static Rect IconRect(Vector2 c)=>new Rect(c.x-48,c.y-44,96,106);
    static Rect SkillSlot(int index)=>IconRect(SkillCenters[index]);
    static readonly Rect AttackButton=new Rect(546,1074,150,158);
    static bool OverControls(Vector2 p)
    {
        if(AttackButton.Contains(p))return true;
        foreach(var c in MenuCenters)if(IconRect(c).Contains(p))return true;
        foreach(var c in SkillCenters)if(IconRect(c).Contains(p))return true;
        return false;
    }

    void DrawControls()
    {
        DrawSkillBar();
        if(MenuIcon(0,"背包",Brass))OpenInventory();
        if(MenuIcon(1,"角色",new Color(.52f,.91f,.82f)))OpenCharacter();
        if(MenuIcon(2,"制作",new Color(.96f,.63f,.37f)))OpenCrafting();
        if(MenuIcon(3,"冒险",new Color(.57f,.83f,1))){CancelMovement();panel="冒险";Calendar();}
        DrawCombatControls();
    }

    Vector2 ToUI(Vector2 screen)
    {
        return new Vector2(screen.x*720f/Screen.width,(Screen.height-screen.y)*1280f/Screen.height);
    }
    bool OverWorld(Vector2 screen)
    {
        Vector2 ui=ToUI(screen);
        return ui.y>=248 && !MapRect.Contains(ui) && !OverControls(ui) && !AdventureInput(ui);
    }

    void ZoomBy(float ratio)
    {
        data.zoom=Mathf.Clamp(data.zoom*ratio,.5f,2f);
    }

    void ReadWorldPointer()
    {
        if(panel!="")
        {
            tapFinger=-1;
            pinchDistance=0;
            return;
        }
        if(Input.touchCount>=2)
        {
            tapFinger=-1;
            var first=Input.GetTouch(0);
            var second=Input.GetTouch(1);
            float span=Vector2.Distance(first.position,second.position);
            if(first.phase==TouchPhase.Began || second.phase==TouchPhase.Began)
                pinchDistance=OverWorld(first.position) && OverWorld(second.position)?span:0;
            if(pinchDistance>1 && span>1)
            {
                ZoomBy(span/pinchDistance);
                pinchDistance=span;
            }
            return;
        }
        pinchDistance=0;
        if(Input.touchCount==1)
        {
            // Wait for release so the first finger of a pinch never starts a route.
            var touch=Input.GetTouch(0);
            if(touch.phase==TouchPhase.Began)
            {
                tapFinger=OverWorld(touch.position)?touch.fingerId:-1;
                tapStart=touch.position;
            }
            if(Vector2.Distance(touch.position,tapStart)>Screen.width*.055f) tapFinger=-1;
            if(touch.phase==TouchPhase.Ended && touch.fingerId==tapFinger)
                SelectDestination(touch.position);
            return;
        }
        tapFinger=-1;
        if(Input.GetMouseButtonDown(0)) SelectDestination(Input.mousePosition);
        float wheel=Input.mouseScrollDelta.y;
        if(wheel!=0 && OverWorld(Input.mousePosition)) ZoomBy(Mathf.Pow(2,wheel/6f));
    }

    void SelectDestination(Vector2 screen)
    {
        if(!OverWorld(screen)) return;
        Ray ray=worldCamera.ScreenPointToRay(screen);
        if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance)) return;
        Vector3 point=ray.GetPoint(distance);
        point.y=1;
        if(!underground&&workbenchBounds.IntersectRay(ray)){ApproachWorkbench();return;}
        if(TrySelectChest(ray,point) || TrySelectLoot(ray,point))return;
        Node resource=PickResource(ray,point);
        if(resource!=null){if(!InCombat)BeginGather(resource);return;}
        if(InCombat && !CanWalk(point))return;
        if(!Allowed(point)){CancelMovement();Tell("该区域暂时无法进入");return;}
        StartGroundMovement(point);
    }
    void CancelMovement()
    {
        movingToTarget=false;
        waypoints.Clear();
        waypointIndex=0;
        if(gathering) EndToolPose();
        gatherTarget=null;
        workbenchRequested=false;
        chestTarget=null;
        gathering=false;
        gatherElapsed=0;
        if(destinationMarker!=null)destinationMarker.SetActive(false);
    }
    void MoveAdventurer(float dt)
    {
#if UNITY_WEIXINMINIGAME
        Vector2 keyboard=Vector2.zero;
#else
        Vector2 keyboard=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
#endif
        if(keyboard.sqrMagnitude>.01f)
        {
            CancelMovement();
            Vector3 direction=Quaternion.Euler(0,45,0)*new Vector3(keyboard.x,0,keyboard.y);
            Vector3 next=player.position+Vector3.ClampMagnitude(direction,1)*MoveSpeed()*dt;
            if(SegmentClear(player.position,next))player.position=next;
            player.rotation=Quaternion.LookRotation(direction);
            return;
        }
        if(!movingToTarget){TickGather(dt);return;}
        if(waypointIndex>=waypoints.Count){FinishPath();return;}
        Vector3 waypoint=waypoints[waypointIndex];
        Vector3 move=waypoint-player.position;move.y=0;
        if(move.sqrMagnitude<.0025f)
        {
            player.position=waypoint;
            waypointIndex++;
            if(waypointIndex>=waypoints.Count)FinishPath();
            return;
        }
        Vector3 nextPosition=Vector3.MoveTowards(player.position,waypoint,MoveSpeed()*dt);
        if(!SegmentClear(player.position,nextPosition))
        {
            if(TryPlanPath(player.position,destination,out var replacement))SetPath(replacement,destination);
            else{CancelMovement();Tell("前方无法通过");}
            return;
        }
        player.position=nextPosition;
        player.rotation=Quaternion.LookRotation(move);
    }
    void FinishPath()
    {
        movingToTarget=false;
        waypoints.Clear();
        waypointIndex=0;
        destinationMarker.SetActive(false);
        if(chestTarget!=null)
        {
            var chest=chestTarget;
            chestTarget=null;
            OpenChest(chest);
            return;
        }
        if(workbenchRequested){workbenchRequested=false;if(PlanarDistance(player.position,WorkbenchPosition)<=GatherRange)OpenCrafting();return;}
        if(gatherTarget!=null && WithinGatherRange(gatherTarget))StartGatherTimer();
        else gatherTarget=null;
    }
    GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Transform parent = null,float surface=0)
    {
        var g = new GameObject(name);
        if(parent != null) { g.transform.SetParent(parent,false); g.transform.localPosition=position; }
        else g.transform.position=position;
        g.transform.localScale=scale;
        g.AddComponent<MeshFilter>().sharedMesh=visuals.GetMesh(type);
        var renderer=g.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=visuals.material;
        colorBlock.Clear();
        colorBlock.SetFloat("_Surface",surface);
        colorBlock.SetColor("_Color", color);
        renderer.SetPropertyBlock(colorBlock);
        return g;
    }
    static bool InLake(Vector3 p,float padding=0)
    {
        return InEllipse(p,LakeCenter,LakeRadius,padding) || InEllipse(p,SecondLakeCenter,SecondLakeRadius,padding);
    }
    static bool InEllipse(Vector3 p,Vector2 center,Vector2 radius,float padding)
    {
        float x=(p.x-center.x)/(radius.x+padding);
        float z=(p.z-center.y)/(radius.y+padding);
        return x*x+z*z<1;
    }
    void GenerateLake(Vector2 center,Vector2 radius)
    {
        var lake = new Vector3(center.x,0,center.y);
        DressBank(lake,radius);
        var shore=new GameObject("Lakeshore").transform;
        shore.position=lake;
        Model(shore,"Shore "+radius,m=>m.TerrainDisc(Vector3.up*.05f,radius+Vector2.one*.65f,96,true,
            (.76f,0xf7d899),(.95f,0xf7d899),(.96f,0xc29262),(.99f,0xc29262),(1,0x805552)));
        var water=new GameObject("Water").transform;
        water.position=lake;
        Model(water,"Water "+radius,m=>m.TerrainDisc(Vector3.up*.15f,radius,96,true,
            (.64f,0x5cbbe2),(.66f,0x71cde5),(.88f,0x71cde5),(.90f,0x98dfdf),(.986f,0x98dfdf),(1,0xfffbe0)),surface:2);
        for(int i=0;i<7;i++)
        {
            float angle=i*2*Mathf.PI/7+.09f*Mathf.Sin(i*4.18f);
            var edge=lake+new Vector3(Mathf.Cos(angle)*(radius.x+.65f),0,Mathf.Sin(angle)*(radius.y+.65f));
            AddNode("鱼",edge);
            if(i%2==0)
            {
                var lily=new GameObject("Lotus").transform;
                lily.position=lake+new Vector3(Mathf.Cos(angle+.38f)*radius.x*.72f,.18f,Mathf.Sin(angle+.38f)*radius.y*.72f);
                Model(lily,"Lotus",SculptLotus);
            }
        }
    }
    void GenerateWorld()
    {
        BuildRoads();
        GenerateRegionTerrain();
        GenerateLake(LakeCenter,LakeRadius);
        GenerateLake(SecondLakeCenter,SecondLakeRadius);
        CreateWorkbench();
        DressCamp();

        // Visible resource clusters around the starting camp.
        AddNode("木材",new Vector3(-3,0,5));
        AddNode("木材",new Vector3(2,0,4));
        AddNode("木材",new Vector3(-6,0,2));
        AddNode("矿石",new Vector3(-2,0,3));
        AddNode("矿石",new Vector3(4,0,-2));
        AddNode("药草",new Vector3(1,0,2.8f));
        AddNode("药草",new Vector3(-3,0,-2.5f));
        AddNode("药草",new Vector3(4,0,1));
        AddNode("铜矿",new Vector3(-8,0,5));
        AddNode("铜矿",new Vector3(13,0,-2));
        AddNode("铜矿",new Vector3(-12,0,10));
        AddNode("铁矿",new Vector3(55,0,5));
        AddNode("铁矿",new Vector3(59,0,-5));

        foreach(var p in new[]{new Vector3(3,0,12),new Vector3(5,0,13),new Vector3(7,0,15),
            new Vector3(11,0,13),new Vector3(13,0,10),new Vector3(15,0,11),new Vector3(15,0,8),
            new Vector3(-6,0,-.5f),new Vector3(-9,0,-2),new Vector3(5,0,-8),new Vector3(7,0,-9)})
            AddNode("木材",p);
        var rng=new System.Random(174);
        foreach(int region in SurfaceRegions)
        {
            Vector3 offset=RegionCenters[region];
            int count = region==0?145:region==7?55:85;
            for(int i=0;i<count;i++)
            {
                var pos=offset+new Vector3(rng.Next(-46,47),0,rng.Next(-46,47));
                if(SurfaceRegion(pos)!=region || OnRoad(pos) || pos.sqrMagnitude<45 || InLake(pos,1.4f) || Vector3.Distance(pos,new Vector3(-10,0,-10))<4 || PlanarDistance(pos,WorkbenchPosition)<3 || NearGuardianSpawn(pos) || NearTreasure(pos)) continue;
                bool overlaps=false;
                foreach(var n in nodes)if((n.position-pos).sqrMagnitude<5){overlaps=true;break;}
                if(overlaps)continue;
                string resource=region==7?"鱼":i%3==0?"矿石":i%3==1?"木材":"药草";
                if(resource=="矿石"&&i%4==0)resource=region==0||region==4?"铜矿":"铁矿";
                AddNode(resource,pos);
            }
        }
        for(int i=0;i<12;i++) AddNode("鱼",new Vector3(-46.5f,0,53+i*7));
        PopulateFrontier();
        PlantGroves();
        CreateTreasures();
        InitializeSurfaceEnemies();
        Scenery("Mine entrance",new Vector3(-10,0,-10),7,3.96f);
    }
    void AddNode(string type,Vector3 p)
    {
        var obj=new GameObject(type);
        obj.transform.position=p;
        ResourceModel(obj.transform,type,p);
        // Keep the interaction point on walkable ground while fish swim in the shallows.
        if(type=="鱼" && InLake(p,1))
        {
            Vector2 center=InEllipse(p,LakeCenter,LakeRadius,1)?LakeCenter:SecondLakeCenter;
            obj.transform.position+=(new Vector3(center.x,0,center.y)-p).normalized*
                (1.58f+.56f*Mathf.Sin(p.x*4+p.z));
        }
        int hp=type=="木材"||IsOre(type)?3:1;
        var bounds=new Bounds(p+Vector3.up*.4f,Vector3.one*.4f);
        bounds.Encapsulate(obj.GetComponent<MeshRenderer>().bounds);
        var node=new Node{obj=obj,type=type,hp=hp,max=hp,position=p,hitBounds=bounds,
            obstacleRadius=type=="木材"?1.05f:IsOre(type)?.85f:0};
        nodes.Add(node);
        IndexObstacle(node);
        if(underground)cave.Add(obj);
        else GroupScenery(obj.transform,p);
    }
    void Update()
    {
        if(player==null)
        {
            if(enterRequested){enterRequested=false;EnterWorld();}
            return;
        }
        if(defeated)return;
        if(health<=0){DefeatHero();return;}
        float dt=Time.deltaTime;
        if(freezeFrame>0){freezeFrame-=dt;dt=0;}
        UpdateJourney(panel==""?dt:0);
        attackTimer-=dt; messageTime-=dt; autosave+=dt;
        ReadWorldPointer();
        if(panel=="")
        {
            if(roll<=0)MoveAdventurer(dt);
            ReadSkillKeys();
            if(Input.GetKeyDown(KeyCode.E)) Interact();
            if(Input.GetKey(KeyCode.Space)) Attack();
            if(Input.GetKeyDown(KeyCode.I)) OpenInventory();
        }
        RespawnResources();
        if(panel==""&&dt>0)
        {
            float before=health;
            TickCombat(dt);
            if(health<before)FocusCombat();
        }
        if(health<=0){DefeatHero();return;}
        PoseRanger(dt);
        UpdateCombatEffects(dt);
        if(panel==""&&health>0)UpdateLoot();
        UpdateRegionTravel();
        AnimateTreasures();
        if(autosave>15){Save();autosave=0;}
        UpdateCamera();
    }
    void UpdateCamera()
    {
        Quaternion rotation=ViewRotation;
        cameraRig.rotation=rotation;
        worldCamera.orthographicSize=BaseViewSize/data.zoom;
        cameraFocus=cameraInitialized?Vector3.Lerp(cameraFocus,player.position,1-Mathf.Exp(-7*Time.deltaTime)):player.position;
        // Scale the vertical offset with the view to keep the hero above the controls.
        Shader.SetGlobalVector("_RangerFocus",player.position);
        cameraRig.position=cameraFocus+rotation*new Vector3(0,2.8f/data.zoom,-42);
        if(shake>0)cameraRig.position+=cameraRig.right*(shake*Mathf.Sin(Time.time*110));
        // Ground footprint including camera tilt, zoom and tall foreground trees.
        float reach=worldCamera.orthographicSize*(1.8f+worldCamera.aspect)*.71f+7;
        ShowNearbyScenery(cameraFocus,Mathf.CeilToInt(reach/32));
        cameraInitialized=true;
    }
    void Tell(string s){message=s;messageTime=3;}
    void Interact()
    {
        if(!underground&&trial.Count==0&&Vector3.Distance(player.position,new Vector3(-10,1,-10))<3){ToggleCave();return;}
        if(underground&&Vector3.Distance(player.position,new Vector3(CaveX,1,0))<3){ToggleCave();return;}
        if(InteractWithChest()||RunePuzzle())return;
        Node best=null;float distance=3;
        foreach(var n in nodes)
        {
            if(!n.obj.activeSelf || !Allowed(n.position))continue;
            float d=PlanarDistance(player.position,n.position);
            if(d<distance){distance=d;best=n;}
        }
        if(best==null){Tell("点击资源或走近矿洞");return;}
        BeginGather(best);
    }
    void ToggleCave()
    {
        cameraInitialized=false;
        combatUntil=0;
        ClearCombatEffects();
        CancelMovement();
        if(underground)
        {
            ClearCaveLoot();
            depleted.RemoveAll(n=>cave.Contains(n.obj));
            nodes.RemoveAll(n=>cave.Contains(n.obj));enemies.RemoveAll(e=>cave.Contains(e.obj));RebuildObstacleIndex();
            foreach(var g in cave){if(Application.isPlaying)Destroy(g);else DestroyImmediate(g);}
            cave.Clear();underground=false;dungeon=0;player.position=surfacePosition;return;
        }
        surfacePosition=player.position;underground=true;player.position=new Vector3(CaveX,1,0);
        cave.Add(Shape("Mine floor",PrimitiveType.Cube,new Vector3(CaveX,-.55f,0),new Vector3(28,1,28),dungeon==1?new Color(.21f,.42f,.32f):dungeon==2?new Color(.4f,.19f,.17f):new Color(.30f,.29f,.35f)));
        cave.Add(Shape("Exit",PrimitiveType.Cylinder,new Vector3(CaveX,.08f,0),new Vector3(2,.15f,2),Color.cyan));
        var rng=new System.Random(++caveSeed+Environment.TickCount);
        for(int i=0;i<19;i++){Vector3 p=new Vector3(CaveX+rng.Next(-12,13),0,rng.Next(-12,13));if(Vector3.Distance(p,new Vector3(CaveX,0,0))>3 && PlanarDistance(p,new Vector3(CaveX+8,0,7))>3)AddNode(i%3==0?"药草":"矿石",p);}
        regionStarted[3]=false;
        StartRegionSpawns(3);
        if(dungeon==0)SpawnGuardian(new Vector3(CaveX+8,0,7),3);
        else CreateDungeon();
        EnsureWalkablePosition();
        Tell("进入"+DungeonNames[dungeon]+"，返回蓝色入口可离开");
    }
    void Save()
    {
        if(!Application.isPlaying||player==null)return;
        Vector3 p=defeated?Vector3.up:underground?surfacePosition:player.position;data.x=p.x;data.z=p.z;
        J.saved=DateTime.UtcNow.Ticks;
        PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(data));PlayerPrefs.Save();
    }
    void OnApplicationPause(bool paused){if(paused&&player!=null)Save();}
    void OnApplicationQuit(){if(player!=null)Save();}
    void OnGUI()
    {
        if(Event.current.type==EventType.Layout)return;
        float sx=Screen.width/720f, sy=Screen.height/1280f;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(sx,sy,1));

        if(uiFont!=null)
        {
            GUI.skin.font=uiFont;
            GUI.skin.label.font=uiFont;
            GUI.skin.button.font=uiFont;
            GUI.skin.box.font=uiFont;
        }
        GUI.skin.label.fontSize=24; GUI.skin.button.fontSize=26; GUI.skin.box.fontSize=25;
        PrepareInventoryStyles();
        if(player==null){DrawOpening();return;}
        if(defeated){DrawDefeat();return;}
        if(panel==""){
            DrawWeather();
            DrawLootLabels();
            DrawNotifications();
            DrawCombatHUD();
        }
        Frame(HudRect,PanelColor,Brass);
        GUI.Label(new Rect(36,44,450,42),"生命 "+Mathf.CeilToInt(health)+"/"+MaxHealth()+"   等级 "+CharacterLevel());
        if(data.weapon>=0) DrawItemIcon(new Rect(36,84,36,36),(ItemId)((int)ItemId.Sword+data.weapon));
        GUI.Label(new Rect(data.weapon>=0?76:36,89,410,34),EquippedWeaponName()+"  |  "+(underground?DungeonNames[dungeon]:RegionNames[Mathf.Max(0,CurrentRegion(player.position))]));
        DrawStock(new Rect(36,126,650,42),HudItems);
        if(messageTime>0) GUI.Box(new Rect(20,190,680,52),message);
        if(panel=="")
        {
            DrawQuestTracker();
            if(panel!="") return;
            DrawHeroHealth();
            DrawWorkbenchLabel();
            DrawGatherProgress();
            DrawMinimap();
            DrawControls();
            JourneyHud();
            return;
        }
        if(panel=="冒险"){JourneyMenu();return;}
        if(panel=="任务") DrawJournal();
        else if(panel=="制作")DrawCrafting();else if(panel=="装备")DrawEquipment();else if(panel=="角色")DrawCharacter();else DrawInventory();
    }
}
