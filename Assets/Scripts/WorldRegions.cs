using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    const int RegionCount=8;
    static readonly int[] SurfaceRegions={0,1,2,4,5,6,7};
    static readonly Vector3[] RegionCenters={
        Vector3.zero,new Vector3(96,0,0),new Vector3(0,0,96),new Vector3(CaveX,0,0),
        new Vector3(-96,0,0),new Vector3(96,0,96),new Vector3(0,0,-96),new Vector3(-96,0,96)
    };
    static readonly string[] RegionNames={"草原","森林","海岸","矿洞","平原","雪地","沙漠","海洋"};
    static readonly Color[] RegionColors={
        new Color(.718f,.818f,.415f),new Color(.413f,.71f,.426f),new Color(.69f,.66f,.43f),Color.gray,
        new Color(.81f,.845f,.455f),new Color(.87f,.94f,.98f),new Color(.84f,.66f,.36f),new Color(.12f,.48f,.72f)
    };
    readonly List<RegionGate> regionGates=new List<RegionGate>();
    GameObject boat;

    sealed class RegionGate
    {
        public int first,second;
        public GameObject obj;
    }

    bool RegionOpen(int region)
    {
        switch(region)
        {
            case 0:case 3:case 4:return true;
            case 1:return data.forest;
            case 2:case 5:return data.coast;
            case 6:return data.desert;
            case 7:return data.ocean;
            default:return false;
        }
    }

    bool Allowed(Vector3 p)
    {
        if(underground)return Mathf.Abs(p.x-CaveX)<13&&Mathf.Abs(p.z)<13;
        return RegionOpen(SurfaceRegion(p))&&!InLake(p,.12f);
    }

    void RefreshRegionGates()
    {
        foreach(var gate in regionGates)gate.obj.SetActive(!RegionOpen(gate.first)||!RegionOpen(gate.second));
    }

    void GenerateRegionTerrain()
    {
        GenerateContinent();
        DressContinent();
        RefreshRegionGates();

        var rng=new System.Random(617);
        for(int i=0;i<28;i++)
        {
            Vector3 p=RegionCenters[5]+new Vector3(rng.Next(-44,45),.02f,rng.Next(-44,45));
            if(SurfaceRegion(p)==5 && !OnRoad(p)) Shape("Snow drift",PrimitiveType.Sphere,p,new Vector3(4,.18f,2.3f),new Color(.76f,.87f,.95f));
            p=RegionCenters[6]+new Vector3(rng.Next(-44,45),.01f,rng.Next(-44,45));
            if(SurfaceRegion(p)==6 && !OnRoad(p)) Shape("Sand dune",PrimitiveType.Sphere,p,new Vector3(5,.15f,3),new Color(.91f,.75f,.43f));
            p=RegionCenters[7]+new Vector3(rng.Next(-44,45),.03f,rng.Next(-44,45));
            if(SurfaceRegion(p)==7 && IslandHeight(p.x,p.z)<-1) Shape("Sea ripple",PrimitiveType.Cube,p,new Vector3(2.0f,.03f,.13f),new Color(.42f,.79f,.91f));
            p=RegionCenters[4]+new Vector3(rng.Next(-44,45),.01f,rng.Next(-44,45));
            if(SurfaceRegion(p)==4 && !OnRoad(p)) Shape("Plain grass patch",PrimitiveType.Cylinder,p,new Vector3(3,.02f,3),new Color(.54f,.70f,.29f));
        }
        foreach(Vector3 p in Islands)
        {
            AddNode("木材",p+new Vector3(2,0,2));
            AddNode("矿石",p+new Vector3(-3,0,-2));
            AddNode("药草",p+new Vector3(1,0,-3));
        }
    }

    bool NearGuardianSpawn(Vector3 p)
    {
        return PlanarDistance(p,new Vector3(41,0,8))<3||PlanarDistance(p,new Vector3(105,0,10))<3||
               PlanarDistance(p,new Vector3(-125,0,8))<3||PlanarDistance(p,new Vector3(0,0,126))<3;
    }

    void UpdateRegionTravel()
    {
        bool atSea=!underground&&SurfaceRegion(player.position)==7 && IslandHeight(player.position.x,player.position.z)<0;
        if(boat==null)
        {
            boat=new GameObject("Sea boat");
            boat.transform.SetParent(player,false);
            Shape("Hull",PrimitiveType.Sphere,new Vector3(0,-.82f,0),new Vector3(1.6f,.46f,2.8f),new Color(.64f,.35f,.15f),boat.transform);
            Shape("Deck",PrimitiveType.Cube,new Vector3(0,-.65f,0),new Vector3(1.3f,.13f,2.05f),new Color(.83f,.61f,.32f),boat.transform);
        }
        boat.SetActive(atSea);
    }
}
