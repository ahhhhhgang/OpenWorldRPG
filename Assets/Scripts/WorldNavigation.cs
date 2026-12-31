using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    const float NavigationStep=1f;
    const float PlayerClearance=.58f;
    const float GatherRange=2.6f;
    const float ObstacleBucketSize=4f;
    readonly Dictionary<Vector2Int,List<Node>> obstacleBuckets=new Dictionary<Vector2Int,List<Node>>();
    readonly List<Vector3> waypoints=new List<Vector3>();
    int waypointIndex;
    Node gatherTarget;
    float gatherElapsed, gatherDuration;
    bool gathering;

    static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1,0),new Vector2Int(-1,0),new Vector2Int(0,1),new Vector2Int(0,-1),
        new Vector2Int(1,1),new Vector2Int(1,-1),new Vector2Int(-1,1),new Vector2Int(-1,-1)
    };

    struct PathCandidate
    {
        public Vector2Int cell;
        public float cost, priority;
        public PathCandidate(Vector2Int cell,float cost,float priority)
        {
            this.cell=cell; this.cost=cost; this.priority=priority;
        }
    }

    sealed class PathQueue
    {
        readonly List<PathCandidate> entries=new List<PathCandidate>();
        public int Count=>entries.Count;
        public void Push(PathCandidate item)
        {
            entries.Add(item);
            int i=entries.Count-1;
            while(i>0)
            {
                int parent=(i-1)/2;
                if(entries[parent].priority<=item.priority)break;
                entries[i]=entries[parent]; i=parent;
            }
            entries[i]=item;
        }
        public PathCandidate Pop()
        {
            PathCandidate first=entries[0], last=entries[entries.Count-1];
            entries.RemoveAt(entries.Count-1);
            if(entries.Count==0)return first;
            int i=0;
            while(i*2+1<entries.Count)
            {
                int child=i*2+1;
                if(child+1<entries.Count && entries[child+1].priority<entries[child].priority)child++;
                if(entries[child].priority>=last.priority)break;
                entries[i]=entries[child]; i=child;
            }
            entries[i]=last;
            return first;
        }
    }

    static Vector2Int Bucket(Vector3 p)
    {
        return new Vector2Int(Mathf.FloorToInt(p.x/ObstacleBucketSize),Mathf.FloorToInt(p.z/ObstacleBucketSize));
    }

    void IndexObstacle(Node node)
    {
        if(node.obstacleRadius<=0)return;
        var key=Bucket(node.position);
        if(!obstacleBuckets.TryGetValue(key,out var bucket))
        {
            bucket=new List<Node>();
            obstacleBuckets.Add(key,bucket);
        }
        bucket.Add(node);
    }

    void RebuildObstacleIndex()
    {
        obstacleBuckets.Clear();
        foreach(var node in nodes)IndexObstacle(node);
    }

    bool CanWalk(Vector3 p)
    {
        if(!Allowed(p) || !Allowed(p+Vector3.right*PlayerClearance) ||
            !Allowed(p-Vector3.right*PlayerClearance) ||
            !Allowed(p+Vector3.forward*PlayerClearance) ||
            !Allowed(p-Vector3.forward*PlayerClearance))return false;

        if(!underground&&data.journey!=null&&J.buildings!=null)
            foreach(var b in J.buildings)
                if((b.type<4||b.type==7)&&PlanarDistance(p,b.point)<1.65f)return false;
        if(!underground&&PlanarDistance(p,WorkbenchPosition)<1.2f+PlayerClearance)return false;
        var key=Bucket(p);
        for(int x=-1;x<=1;x++)
        for(int z=-1;z<=1;z++)
        {
            if(!obstacleBuckets.TryGetValue(key+new Vector2Int(x,z),out var bucket))continue;
            foreach(var node in bucket)
            {
                if(!node.obj.activeSelf)continue;
                float dx=p.x-node.position.x,dz=p.z-node.position.z;
                float radius=node.obstacleRadius+PlayerClearance;
                if(dx*dx+dz*dz<radius*radius)return false;
            }
        }
        return true;
    }

    bool SegmentClear(Vector3 from,Vector3 to)
    {
        int samples=Mathf.Max(1,Mathf.CeilToInt(PlanarDistance(from,to)/.3f));
        for(int i=0;i<=samples;i++)if(!CanWalk(Vector3.Lerp(from,to,(float)i/samples)))return false;
        return true;
    }

    static float PlanarDistance(Vector3 a,Vector3 b)
    {
        float x=a.x-b.x,z=a.z-b.z;
        return Mathf.Sqrt(x*x+z*z);
    }

    static Vector2Int GridCell(Vector3 p)
    {
        return new Vector2Int(Mathf.RoundToInt(p.x/NavigationStep),Mathf.RoundToInt(p.z/NavigationStep));
    }

    static Vector3 GridPosition(Vector2Int cell)
    {
        return new Vector3(cell.x*NavigationStep,1,cell.y*NavigationStep);
    }

    bool TryGridAnchor(Vector3 point,out Vector2Int anchor)
    {
        anchor=GridCell(point);
        float nearest=float.MaxValue;
        Vector2Int center=anchor;
        for(int x=-2;x<=2;x++)
        for(int z=-2;z<=2;z++)
        {
            var cell=center+new Vector2Int(x,z);
            Vector3 candidate=GridPosition(cell);
            float distance=PlanarDistance(point,candidate);
            if(distance>=nearest || !SegmentClear(point,candidate))continue;
            nearest=distance;anchor=cell;
        }
        return nearest<float.MaxValue;
    }

    bool TryPlanPath(Vector3 from,Vector3 to,out List<Vector3> path)
    {
        path=new List<Vector3>();
        if(!CanWalk(from)||!CanWalk(to))return false;
        if(SegmentClear(from,to)){path.Add(to);return true;}
        if(!TryGridAnchor(from,out var start)||!TryGridAnchor(to,out var goal))return false;

        var open=new PathQueue();
        var cost=new Dictionary<Vector2Int,float>();
        var parents=new Dictionary<Vector2Int,Vector2Int>();
        var closed=new HashSet<Vector2Int>();
        cost[start]=0;
        open.Push(new PathCandidate(start,0,Vector2Int.Distance(start,goal)));
        while(open.Count>0)
        {
            var current=open.Pop();
            if(!closed.Add(current.cell))continue;
            if(current.cell==goal)
            {
                var raw=new List<Vector3>();
                var cursor=goal;
                raw.Add(GridPosition(cursor));
                while(cursor!=start){cursor=parents[cursor];raw.Add(GridPosition(cursor));}
                raw.Reverse();
                raw.Add(to);
                Vector3 last=from;
                for(int i=0;i<raw.Count;)
                {
                    int furthest=i;
                    for(int j=i+1;j<raw.Count;j++)
                    {
                        if(!SegmentClear(last,raw[j]))break;
                        furthest=j;
                    }
                    Vector3 point=raw[furthest];
                    if(PlanarDistance(last,point)>.01f)path.Add(point);
                    last=point;i=furthest+1;
                }
                return path.Count>0;
            }
            Vector3 currentPos=GridPosition(current.cell);
            foreach(var direction in Directions)
            {
                var next=current.cell+direction;
                if(closed.Contains(next))continue;
                Vector3 nextPos=GridPosition(next);
                if(!SegmentClear(currentPos,nextPos))continue;
                float nextCost=current.cost+direction.magnitude;
                if(cost.TryGetValue(next,out float existing)&&nextCost>=existing)continue;
                cost[next]=nextCost;
                parents[next]=current.cell;
                open.Push(new PathCandidate(next,nextCost,nextCost+Vector2Int.Distance(next,goal)));
            }
        }
        return false;
    }

    void EnsureWalkablePosition()
    {
        if(CanWalk(player.position))return;
        Vector3 original=player.position;
        for(int radius=1;radius<=8;radius++)
        for(int i=0;i<24;i++)
        {
            float angle=i*2*Mathf.PI/24;
            var candidate=original+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
            if(CanWalk(candidate)){player.position=candidate;return;}
        }
        player.position=underground?new Vector3(CaveX,1,0):new Vector3(0,1,0);
    }

    Node PickResource(Ray ray,Vector3 groundPoint)
    {
        Node best=null;
        float nearest=float.MaxValue;
        foreach(var node in nodes)
        {
            if((node.position-groundPoint).sqrMagnitude>144 || !node.obj.activeSelf || !Allowed(node.position))continue;
            if(node.hitBounds.IntersectRay(ray,out float distance) && distance<nearest)
            {
                best=node;nearest=distance;
            }
        }
        if(best!=null)return best;
        nearest=.65f;
        foreach(var node in nodes)
        {
            if((node.position-groundPoint).sqrMagnitude>144 || !node.obj.activeSelf || !Allowed(node.position))continue;
            float distance=PlanarDistance(groundPoint,node.position);
            if(distance<nearest){nearest=distance;best=node;}
        }
        return best;
    }

    readonly List<Node> depleted=new List<Node>();
    void RespawnResources()
    {
        for(int i=depleted.Count-1;i>=0;i--)
        {
            var n=depleted[i];
            if(Time.time<n.respawn || (n.obstacleRadius>0 && PlanarDistance(player.position,n.position)<=n.obstacleRadius+PlayerClearance+.2f))continue;
            n.hp=n.max;n.obj.SetActive(true);n.respawn=0;
            depleted.RemoveAt(i);
        }
    }

    void StartGroundMovement(Vector3 point)
    {
        CancelMovement();
        if(!TryPlanPath(player.position,point,out var path)){Tell("无法到达此处");return;}
        SetPath(path,point);
    }

    void SetPath(List<Vector3> path,Vector3 point)
    {
        waypoints.Clear();
        waypoints.AddRange(path);
        waypointIndex=0;
        destination=point;
        movingToTarget=waypoints.Count>0;
        destinationMarker.transform.position=new Vector3(point.x,.04f,point.z);
        destinationMarker.SetActive(movingToTarget);
    }

    bool WithinGatherRange(Node node)
    {
        return PlanarDistance(player.position,node.position)<=GatherRange;
    }

    void BeginGather(Node node)
    {
        if(InCombat){Tell("战斗中，脱战后可采集");return;}
        if(node==null||!node.obj.activeSelf || !Allowed(node.position))return;
        if(gatherTarget==node&&(gathering||movingToTarget))return;
        var activeTool=ToolForResource(node.type);
        if(!CanGatherResource(node.type)){CancelMovement();Tell("需要 "+ToolTiers[RequiredToolLevel(node.type)-1]+ToolNames[(int)activeTool]);return;}
        CancelMovement();
        gatherTarget=node;
        if(WithinGatherRange(node)){StartGatherTimer();return;}

        float approach=Mathf.Max(1.6f,node.obstacleRadius+PlayerClearance+.2f);
        if(TryApproach(node.position,approach,out var path,out var point))
        {
            SetPath(path,point);
            Tell("前往"+node.type);
            return;
        }
        CancelMovement();
        Tell("无法到达资源");
    }

    bool TryApproach(Vector3 position,float approach,out List<Vector3> path,out Vector3 destinationPoint)
    {
        path=null;
        destinationPoint=position;
        var candidates=new List<Vector3>();
        for(int i=0;i<16;i++)
        {
            float angle=i*2*Mathf.PI/16;
            var point=position+new Vector3(Mathf.Cos(angle)*approach,1,Mathf.Sin(angle)*approach);
            if(CanWalk(point))candidates.Add(point);
        }
        candidates.Sort((a,b)=>PlanarDistance(player.position,a).CompareTo(PlanarDistance(player.position,b)));
        foreach(var point in candidates)
        {
            if(!TryPlanPath(player.position,point,out var route))continue;
            path=route;destinationPoint=point;
            return true;
        }
        return false;
    }
    void StartGatherTimer()
    {
        if(gatherTarget==null||!gatherTarget.obj.activeSelf){CancelMovement();return;}
        movingToTarget=false;
        destinationMarker.SetActive(false);
        gatherElapsed=0;
        gatherDuration=ResourceGatherTime(gatherTarget.type);
        gathering=true;
        StartToolPose();
    }

    void TickGather(float dt)
    {
        if(!gathering)return;
        if(gatherTarget==null||!gatherTarget.obj.activeSelf||!WithinGatherRange(gatherTarget))
        {
            CancelMovement();
            return;
        }
        gatherElapsed+=dt;
        if(gatherElapsed<gatherDuration)return;
        Node gathered=gatherTarget;
        CancelMovement();
        CollectNode(gathered);
    }

    void CollectNode(Node node)
    {
        if(!node.obj.activeSelf)return;
        int count=ResourceYield(node.type);
        switch(node.type)
        {
            case "木材":
                data.wood+=count;
                data.questWood+=count;
                break;
            case "矿石":data.stone+=count;break;
            case "铜矿":data.copperOre+=count;break;
            case "铁矿":data.ironOre+=count;break;
            case "鱼":data.fish+=count;break;
            default:data.herbs+=count;break;
        }
        node.hp=0;
        node.obj.SetActive(false);
        node.respawn=Time.time+35;
        depleted.Add(node);
        Tell("获得 "+node.type+" ×"+count);
        Save();
    }

    void DrawGatherProgress()
    {
        if(!gathering||gatherTarget==null)return;
        Vector3 point=worldCamera.WorldToScreenPoint(player.position);
        Vector2 ui=ToUI(new Vector2(point.x,point.y));
        float x=Mathf.Clamp(ui.x-130,20,440);
        float y=Mathf.Clamp(ui.y+58,250,ControlsTop-78);
        Pill(new Rect(x+9,y,242,60),new Color(.125f,.12f,.215f,.88f));
        DrawItemIcon(new Rect(x+25,y+10,39,39),(ItemId)((int)ItemId.Axe+(int)workingTool));
        GUI.Label(new Rect(x+60,y+2,170,34),GatherVerbs[(int)workingTool]+" · "+gatherTarget.type,inventoryCenter);
        float progress=Mathf.Clamp01(gatherElapsed/gatherDuration);
        Pill(new Rect(x+70,y+39,152,8),new Color(.29f,.29f,.375f));
        Pill(new Rect(x+70,y+39,152*progress,8),new Color(.45f,.93f,.74f));
    }
}
