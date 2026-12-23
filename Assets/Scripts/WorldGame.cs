using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame : MonoBehaviour
{
    [Serializable] public class SaveData
    {
        public int wood, stone, fish, herbs, gold, xp, weapon, armor, accessory;
        public bool forest, coast; public int unlockedWeapons = 1;
        public int axeLevel=1,pickLevel=1,sickleLevel=1,rodLevel=1;
        public int copperOre,ironOre,potions;
        public float x, z;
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
        public bool boss;
    }
    readonly List<Node> nodes = new List<Node>();
    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<GameObject> cave = new List<GameObject>();
    SaveData data = new SaveData();
    Transform player, cameraRig;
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
    GameObject forestGate, coastGate;
    float health = 100, attackTimer, messageTime, autosave;
    string message = "", panel = "";
    Vector3 destination;
    bool movingToTarget;
    Texture2D playerIcon;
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
        if (PlayerPrefs.HasKey("world-save-v1"))
            try { data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString("world-save-v1")) ?? new SaveData(); } catch { data = new SaveData(); }
        NormalizeTools();
        uiFont=Resources.Load<Font>("NotoSansSC");
        if(uiFont==null) Debug.LogError("Embedded Chinese font was not loaded.");
        colorBlock=new MaterialPropertyBlock();
        visuals=Resources.Load<WorldVisualAssets>("WorldVisualAssets");
        if(visuals==null || visuals.material==null) throw new InvalidOperationException("Missing world visual assets");
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.Portrait;
        RenderSettings.ambientLight = new Color(.55f,.62f,.68f);
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.3f;
        light.transform.rotation = Quaternion.Euler(50,-35,0);
        var cam = Camera.main;
        if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); }
        worldCamera = cam; cameraRig = cam.transform; cam.orthographic = true; cam.orthographicSize = 10.5f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.36f,.60f,.68f);
        CreateAdventurer(new Vector3(data.x,1,data.z));
        destinationMarker = Shape("Destination", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.65f,.025f,.65f), new Color(.96f,.85f,.40f));
        destinationMarker.SetActive(false);
        GenerateWorld();
        EnsureWalkablePosition();
        UpdateCamera();
    }
    void CreateAdventurer(Vector3 position)
    {
        player = new GameObject("Red ball player").transform;
        if(!Allowed(position)) position = new Vector3(0,1,0);
        player.position = position;
        Shape("Red ball", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.15f,
            new Color(1f,.035f,.035f), player);
        playerIcon = new Texture2D(64,64,TextureFormat.RGBA32,false);
        playerIcon.name = "Player icon";
        var pixels = new Color32[64*64];
        for(int y=0;y<64;y++)
        for(int x=0;x<64;x++)
        {
            float r = Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));
            if(r>31.5f) continue;
            float light = Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(22,43))/55f);
            Color color = r>28 ? new Color(.9f,.88f,.80f) : Color.Lerp(new Color(.62f,.02f,.02f),new Color(1f,.18f,.12f),light);
            color.a = Mathf.Clamp01(31.5f-r);
            pixels[y*64+x] = color;
        }
        playerIcon.SetPixels32(pixels);
        playerIcon.Apply();
    }
    void DrawPlayerMarker()
    {
        if(playerIcon==null || player==null || worldCamera==null) return;
        Vector3 point=worldCamera.WorldToScreenPoint(player.position);
        if(point.z<=0) return;
        Vector2 ui=ToUI(new Vector2(point.x,point.y));
        GUI.DrawTexture(new Rect(ui.x-36,ui.y-36,72,72),playerIcon,ScaleMode.StretchToFill,true);
    }
    static Rect HudRect => new Rect(20,32,680,148);
    static Rect BagRect => new Rect(500,48,180,54);
    static Rect InteractRect => new Rect(20,1160,325,88);
    static Rect AttackRect => new Rect(375,1160,325,88);
    Vector2 ToUI(Vector2 screen)
    {
        return new Vector2(screen.x*720f/Screen.width,(Screen.height-screen.y)*1280f/Screen.height);
    }
    void SelectDestination(Vector2 screen)
    {
        Vector2 ui = ToUI(screen);
        if(ui.y < 250 || HudRect.Contains(ui) || InteractRect.Contains(ui) || AttackRect.Contains(ui) || ui.y >= ToolBarRect.y) return;
        Ray ray=worldCamera.ScreenPointToRay(screen);
        if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance)) return;
        Vector3 point=ray.GetPoint(distance);
        point.y=1;
        if(!underground&&workbenchBounds.IntersectRay(ray)){ApproachWorkbench();return;}
        Node resource=PickResource(ray,point);
        if(resource!=null){BeginGather(resource);return;}
        if(!Allowed(point)){CancelMovement();Tell("该区域暂时无法进入");return;}
        StartGroundMovement(point);
    }
    void CancelMovement()
    {
        movingToTarget=false;
        waypoints.Clear();
        waypointIndex=0;
        gatherTarget=null;
        workbenchRequested=false;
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
            Vector3 next=player.position+Vector3.ClampMagnitude(direction,1)*5*dt;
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
        Vector3 nextPosition=Vector3.MoveTowards(player.position,waypoint,5*dt);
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
        if(workbenchRequested){workbenchRequested=false;if(PlanarDistance(player.position,WorkbenchPosition)<=GatherRange)OpenCrafting();return;}
        if(gatherTarget!=null && WithinGatherRange(gatherTarget))StartGatherTimer();
        else gatherTarget=null;
    }
    GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Transform parent = null)
    {
        var g = new GameObject(name);
        if(parent != null) { g.transform.SetParent(parent,false); g.transform.localPosition=position; }
        else g.transform.position=position;
        g.transform.localScale=scale;
        g.AddComponent<MeshFilter>().sharedMesh=visuals.GetMesh(type);
        var renderer=g.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=visuals.material;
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
        Shape("Sandy lake shore",PrimitiveType.Cylinder,lake+Vector3.up*.015f,new Vector3((radius.x+.65f)*2,.08f,(radius.y+.65f)*2),new Color(.77f,.71f,.44f));
        Shape("Freshwater lake",PrimitiveType.Cylinder,lake+Vector3.up*.12f,new Vector3(radius.x*2,.035f,radius.y*2),new Color(.15f,.58f,.82f));
        for(int i=0;i<7;i++)
        {
            float angle=i*2*Mathf.PI/7;
            var edge=lake+new Vector3(Mathf.Cos(angle)*(radius.x+.65f),0,Mathf.Sin(angle)*(radius.y+.65f));
            AddNode("鱼",edge);
            Shape("Water ripple",PrimitiveType.Cube,lake+new Vector3(Mathf.Cos(angle)*radius.x*.58f,.18f,Mathf.Sin(angle)*radius.y*.58f),new Vector3(1.2f,.025f,.12f),new Color(.57f,.85f,.94f));
        }
    }
    void GenerateWorld()
    {
        Shape("Meadow",PrimitiveType.Cube,new Vector3(0,-.55f,0),new Vector3(96,1,96),new Color(.43f,.68f,.32f));
        Shape("Forest",PrimitiveType.Cube,new Vector3(96,-.55f,0),new Vector3(96,1,96),new Color(.27f,.48f,.26f));
        Shape("Coast",PrimitiveType.Cube,new Vector3(0,-.55f,96),new Vector3(96,1,96),new Color(.69f,.66f,.43f));
        Shape("Ocean",PrimitiveType.Cube,new Vector3(-64,-.35f,96),new Vector3(32,.4f,96),new Color(.20f,.58f,.78f));
        forestGate=Shape("Forest seal",PrimitiveType.Cube,new Vector3(48,1,0),new Vector3(.5f,2,96),new Color(.51f,.26f,.65f));
        coastGate=Shape("Coast seal",PrimitiveType.Cube,new Vector3(0,1,48),new Vector3(96,2,.5f),new Color(.35f,.59f,.84f));
        forestGate.SetActive(!data.forest); coastGate.SetActive(!data.coast);

        GenerateLake(LakeCenter,LakeRadius);
        GenerateLake(SecondLakeCenter,SecondLakeRadius);
        CreateWorkbench();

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

        var rng=new System.Random(174);
        for(int region=0;region<3;region++)
        {
            Vector3 offset=region==1?new Vector3(96,0,0):region==2?new Vector3(0,0,96):Vector3.zero;
            int count = region==0?145:105;
            for(int i=0;i<count;i++)
            {
                var pos=offset+new Vector3(rng.Next(-46,47),0,rng.Next(-46,47));
                if(pos.sqrMagnitude<45 || InLake(pos,1.4f) || Vector3.Distance(pos,new Vector3(-10,0,-10))<4 || PlanarDistance(pos,WorkbenchPosition)<3) continue;
                bool overlaps=false;
                foreach(var n in nodes)if((n.position-pos).sqrMagnitude<5){overlaps=true;break;}
                if(overlaps)continue;
                string resource=i%3==0?"矿石":i%3==1?"木材":"药草";
                if(resource=="矿石"&&i%4==0)resource=region==0?"铜矿":"铁矿";
                AddNode(resource,pos);
            }
            for(int i=0;i<12;i++)
            {
                var pos=offset+new Vector3(rng.Next(-42,43),0,rng.Next(-42,43));
                if(pos.sqrMagnitude>110&&!InLake(pos,1))AddEnemy(pos,region,false);
            }
        }
        for(int i=0;i<12;i++) AddNode("鱼",new Vector3(-46.5f,0,53+i*7));
        if(!data.forest) AddEnemy(new Vector3(41,0,8),0,true);
        if(!data.coast) AddEnemy(new Vector3(105,0,10),1,true);
        Shape("Mine portal",PrimitiveType.Cylinder,new Vector3(-10,.08f,-10),new Vector3(3,.15f,3),new Color(.42f,.36f,.54f));
    }
    void AddNode(string type,Vector3 p)
    {
        var obj=new GameObject(type);
        obj.transform.position=p;
        var root=obj.transform;
        if(type=="木材")
        {
            Shape("Trunk",PrimitiveType.Cylinder,new Vector3(0,.9f,0),new Vector3(.45f,.9f,.45f),new Color(.46f,.25f,.12f),root);
            Shape("Lower canopy",PrimitiveType.Sphere,new Vector3(0,1.9f,0),new Vector3(2.3f,1.6f,2.2f),new Color(.15f,.46f,.19f),root);
            Shape("Upper canopy",PrimitiveType.Sphere,new Vector3(.18f,2.8f,-.12f),new Vector3(1.65f,1.6f,1.65f),new Color(.27f,.64f,.24f),root);
        }
        else if(IsOre(type))
        {
            Color oreColor=type=="铜矿"?new Color(.72f,.41f,.23f):type=="铁矿"?new Color(.36f,.40f,.49f):new Color(.48f,.53f,.57f);
            var rock=Shape("Rock",PrimitiveType.Sphere,new Vector3(0,.40f,0),new Vector3(1.45f,.95f,1.12f),oreColor,root);
            rock.transform.localRotation=Quaternion.Euler(18,30,12);
            Shape("Small stone",PrimitiveType.Sphere,new Vector3(.58f,.18f,.35f),new Vector3(.62f,.44f,.74f),Color.Lerp(oreColor,Color.white,.25f),root);
        }
        else if(type=="鱼")
        {
            Shape("Fish",PrimitiveType.Sphere,new Vector3(0,.28f,0),new Vector3(.85f,.44f,.5f),new Color(.20f,.70f,.87f),root);
            var tail=Shape("Tail",PrimitiveType.Cube,new Vector3(-.42f,.28f,0),new Vector3(.36f,.14f,.4f),new Color(.43f,.84f,.92f),root);
            tail.transform.localRotation=Quaternion.Euler(0,45,0);
        }
        else
        {
            for(int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI*.5f;
                var leaf=Shape("Grass blade",PrimitiveType.Capsule,new Vector3(Mathf.Cos(angle)*.22f,.34f,Mathf.Sin(angle)*.22f),new Vector3(.19f,.40f,.19f),new Color(.23f+i*.06f,.66f,.17f),root);
                leaf.transform.localRotation=Quaternion.Euler(Mathf.Sin(angle)*28,0,-Mathf.Cos(angle)*28);
            }
        }
        int hp=type=="木材"||IsOre(type)?3:1;
        var bounds=new Bounds(p+Vector3.up*.4f,Vector3.one*.4f);
        foreach(var renderer in obj.GetComponentsInChildren<MeshRenderer>())bounds.Encapsulate(renderer.bounds);
        var node=new Node{obj=obj,type=type,hp=hp,max=hp,position=p,hitBounds=bounds,
            obstacleRadius=type=="木材"?1.05f:IsOre(type)?.85f:0};
        nodes.Add(node);
        IndexObstacle(node);
        if(underground)cave.Add(obj);
    }
    void AddEnemy(Vector3 p,int region,bool boss)
    {
        float size=boss?2.3f:.85f;
        var obj=Shape(boss?"Guardian":"Slime",PrimitiveType.Sphere,p+Vector3.up*size*.5f,Vector3.one*size,boss?new Color(.7f,.21f,.17f):new Color(.66f,.34f,.38f));
        float hp=boss?100+region*35:25+region*12;
        enemies.Add(new Enemy{obj=obj,home=obj.transform.position,hp=hp,max=hp,region=region,boss=boss});
        if(underground)cave.Add(obj);
    }
    void Update()
    {
        float dt=Time.deltaTime;
        attackTimer-=dt; messageTime-=dt; autosave+=dt;
        if(panel=="")
        {
            if (Input.touchCount > 0)
            {
                foreach(Touch touch in Input.touches)
                    if(touch.phase == TouchPhase.Began) SelectDestination(touch.position);
            }
            else if(Input.GetMouseButtonDown(0)) SelectDestination(Input.mousePosition);
            MoveAdventurer(dt);
            if(Input.GetKeyDown(KeyCode.E)) Interact();
            if(Input.GetKey(KeyCode.Space)) Attack();
            if(Input.GetKeyDown(KeyCode.I)) OpenInventory();
        }
        foreach(var n in nodes)
            if(!n.obj.activeSelf && n.respawn>0 && Time.time>=n.respawn && (n.obstacleRadius<=0 || PlanarDistance(player.position,n.position)>n.obstacleRadius+PlayerClearance+.2f)){n.hp=n.max;n.obj.SetActive(true);n.respawn=0;}
        foreach(var e in enemies)
        {
            if(!e.obj.activeSelf)continue;
            if((underground!=(e.region==3))||!RegionOpen(e.region))continue;
            var delta=player.position-e.obj.transform.position;delta.y=0;
            float distance=delta.magnitude;
            e.cooldown-=dt;
            if(distance<7 && distance>1.5f)
            {
                Vector3 next=e.obj.transform.position+delta.normalized*(e.boss?1.5f:2f)*dt;
                if(Allowed(next))e.obj.transform.position=next;
            }
            if(distance<1.8f && e.cooldown<=0){health-=Mathf.Max(2,(e.boss?12:6)-data.armor*2);e.cooldown=1.2f;}
        }
        if(health<=0){cameraInitialized=false;CancelMovement();health=100;if(underground) ToggleCave();player.position=new Vector3(0,1,0);data.gold=Mathf.Max(0,data.gold-5);Tell("你回到了营地");}
        if(autosave>15){Save();autosave=0;}
        UpdateCamera();
    }
    bool RegionOpen(int r){return r==0||r==3||(r==1&&data.forest)||(r==2&&data.coast);}
    bool Allowed(Vector3 p)
    {
        if(underground)return Mathf.Abs(p.x-CaveX)<13&&Mathf.Abs(p.z)<13;
        if(p.x < -RegionHalfSize || p.z < -RegionHalfSize || InLake(p,.12f))return false;
        if(p.x>RegionHalfSize && p.x<RegionHalfSize*3 && Mathf.Abs(p.z)<RegionHalfSize)return data.forest;
        if(p.z>RegionHalfSize && p.z<RegionHalfSize*3 && Mathf.Abs(p.x)<RegionHalfSize)return data.coast;
        return p.x<=RegionHalfSize&&p.z<=RegionHalfSize;
    }
    void UpdateCamera()
    {
        Quaternion rotation=Quaternion.LookRotation(new Vector3(12,-18,12));
        cameraRig.rotation=rotation;
        Vector3 target = player.position+new Vector3(-12,18,-12)+rotation*Vector3.up*2.8f;
        cameraRig.position = cameraInitialized ? Vector3.Lerp(cameraRig.position,target,Mathf.Clamp01(Time.deltaTime*7)) : target;
        cameraInitialized=true;
    }
    void Tell(string s){message=s;messageTime=3;}
    void Interact()
    {
        if(!underground&&Vector3.Distance(player.position,new Vector3(-10,1,-10))<3){ToggleCave();return;}
        if(underground&&Vector3.Distance(player.position,new Vector3(CaveX,1,0))<3){ToggleCave();return;}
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
    void Attack()
    {
        if(attackTimer>0)return;
        attackTimer=data.weapon==2?1.05f:.55f;
        float range=data.weapon==3?8:data.weapon==1?4:2.7f;
        Enemy best=null;float distance=range;
        foreach(var e in enemies)if(e.obj.activeSelf&&RegionOpen(e.region)&&underground==(e.region==3))
        {float d=Vector3.Distance(player.position,e.obj.transform.position);if(d<distance){best=e;distance=d;}}
        if(best==null){Tell("攻击范围内没有敌人");return;}
        best.hp-= (data.weapon==4?35:data.weapon==2?24:data.weapon==1?16:data.weapon==3?13:12)+data.xp/30;
        Tell("命中 "+Mathf.Max(0,Mathf.CeilToInt(best.hp))+"/"+best.max);
        if(best.hp<=0)
        {
            best.obj.SetActive(false);data.gold+=best.boss?30:3;data.xp+=best.boss?50:8;
            if(best.boss&&best.region==0){data.forest=true;forestGate.SetActive(false);Tell("森林区域已解锁");}
            if(best.boss&&best.region==1){data.coast=true;coastGate.SetActive(false);Tell("海岸区域已解锁");}
            Save();
        }
    }
    void ToggleCave()
    {
        cameraInitialized=false;
        CancelMovement();
        if(underground)
        {
            nodes.RemoveAll(n=>cave.Contains(n.obj));enemies.RemoveAll(e=>cave.Contains(e.obj));RebuildObstacleIndex();
            foreach(var g in cave)Destroy(g);cave.Clear();underground=false;player.position=surfacePosition;return;
        }
        surfacePosition=player.position;underground=true;player.position=new Vector3(CaveX,1,0);
        cave.Add(Shape("Mine floor",PrimitiveType.Cube,new Vector3(CaveX,-.55f,0),new Vector3(28,1,28),new Color(.30f,.29f,.35f)));
        cave.Add(Shape("Exit",PrimitiveType.Cylinder,new Vector3(CaveX,.08f,0),new Vector3(2,.15f,2),Color.cyan));
        var rng=new System.Random(++caveSeed+Environment.TickCount);
        for(int i=0;i<19;i++){Vector3 p=new Vector3(CaveX+rng.Next(-12,13),0,rng.Next(-12,13));if(Vector3.Distance(p,new Vector3(CaveX,0,0))>3)AddNode(i%3==0?"药草":"矿石",p);}
        for(int i=0;i<6;i++)AddEnemy(new Vector3(CaveX+rng.Next(-11,12),0,rng.Next(-11,12)),3,i==5);
        EnsureWalkablePosition();
        Tell("进入随机矿洞，返回蓝色入口可离开");
    }
    void Save()
    {
        if(!Application.isPlaying||player==null)return;
        Vector3 p=underground?surfacePosition:player.position;data.x=p.x;data.z=p.z;
        PlayerPrefs.SetString("world-save-v1",JsonUtility.ToJson(data));PlayerPrefs.Save();
    }
    void OnApplicationPause(bool paused){if(paused&&player!=null)Save();}
    void OnApplicationQuit(){if(player!=null)Save();}
    void OnGUI()
    {
        float sx=Screen.width/720f, sy=Screen.height/1280f;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(sx,sy,1));
        DrawPlayerMarker();
        if(uiFont!=null)
        {
            GUI.skin.font=uiFont;
            GUI.skin.label.font=uiFont;
            GUI.skin.button.font=uiFont;
            GUI.skin.box.font=uiFont;
        }
        GUI.skin.label.fontSize=24; GUI.skin.button.fontSize=26; GUI.skin.box.fontSize=25;
        GUI.Box(HudRect,"");
        GUI.Label(new Rect(36,44,450,42),"生命 "+Mathf.CeilToInt(health)+"/100   等级 "+(1+data.xp/30));
        GUI.Label(new Rect(36,89,460,34),weapons[data.weapon]+"  |  "+(underground?"随机矿洞":data.coast?"海岸已开放":data.forest?"森林已开放":"草原营地"));
        GUI.Label(new Rect(36,128,630,35),"木 "+data.wood+"   石 "+data.stone+"   鱼 "+data.fish+"   草 "+data.herbs+"   金 "+data.gold);
        if(GUI.Button(BagRect,"背包 / 装备")){if(panel=="") OpenInventory();else CloseInventory();}
        GUI.Box(new Rect(20,190,505,52),messageTime>0?message:"点击资源自动采集");
        if(GUI.Button(new Rect(535,190,165,52),"制作"))OpenCrafting();
        if(panel=="")
        {
            DrawWorkbenchLabel();
            DrawGatherProgress();
            DrawToolBar();
            if(GUI.Button(InteractRect,"采集 / 互动")) Interact();
            if(GUI.RepeatButton(AttackRect,"攻击")) Attack();
            return;
        }
        if(panel=="制作")DrawCrafting();else DrawInventory();
    }
}





