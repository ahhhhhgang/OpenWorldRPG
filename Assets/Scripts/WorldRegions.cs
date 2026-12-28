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
        new Color(.38f,.68f,.37f),new Color(.22f,.48f,.35f),new Color(.69f,.66f,.43f),Color.gray,
        new Color(.63f,.77f,.34f),new Color(.87f,.94f,.98f),new Color(.84f,.66f,.36f),new Color(.12f,.48f,.72f)
    };
    readonly List<RegionGate> regionGates=new List<RegionGate>();
    GameObject boat;

    sealed class RegionGate
    {
        public int first,second;
        public GameObject obj;
    }

    int SurfaceRegion(Vector3 p)
    {
        foreach(int region in SurfaceRegions)
        {
            Vector3 center=RegionCenters[region];
            if(p.x>=center.x-RegionHalfSize&&p.x<center.x+RegionHalfSize&&
               p.z>=center.z-RegionHalfSize&&p.z<center.z+RegionHalfSize)return region;
        }
        return -1;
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

    GameObject AddRegionGate(int first,int second)
    {
        Vector3 a=RegionCenters[first],b=RegionCenters[second],mid=(a+b)*.5f;
        Vector3 size=Mathf.Abs(a.x-b.x)>1?new Vector3(.45f,2,96):new Vector3(96,2,.45f);
        var obj=Shape("Region seal "+first+"-"+second,PrimitiveType.Cube,mid+Vector3.up,size,new Color(.55f,.36f,.84f));
        regionGates.Add(new RegionGate{first=first,second=second,obj=obj});
        return obj;
    }

    void RefreshRegionGates()
    {
        foreach(var gate in regionGates)gate.obj.SetActive(!RegionOpen(gate.first)||!RegionOpen(gate.second));
    }

    void GenerateRegionTerrain()
    {
        foreach(int region in SurfaceRegions)
        {
            Vector3 center=RegionCenters[region];
            DressRegion(region,center);
            Shape(RegionNames[region],PrimitiveType.Cube,center+Vector3.down*.55f,new Vector3(96,1,96),RegionColors[region],surface:region==7?2:1);
        }
        forestGate=AddRegionGate(0,1);
        coastGate=AddRegionGate(0,2);
        AddRegionGate(1,5);AddRegionGate(2,5);AddRegionGate(0,6);
        AddRegionGate(4,7);AddRegionGate(2,7);
        RefreshRegionGates();

        var rng=new System.Random(617);
        for(int i=0;i<28;i++)
        {
            Vector3 p=RegionCenters[5]+new Vector3(rng.Next(-44,45),.02f,rng.Next(-44,45));
            Shape("Snow drift",PrimitiveType.Sphere,p,new Vector3(4,.18f,2.3f),new Color(.76f,.87f,.95f));
            p=RegionCenters[6]+new Vector3(rng.Next(-44,45),.01f,rng.Next(-44,45));
            Shape("Sand dune",PrimitiveType.Sphere,p,new Vector3(5,.15f,3),new Color(.91f,.75f,.43f));
            p=RegionCenters[7]+new Vector3(rng.Next(-44,45),.03f,rng.Next(-44,45));
            Shape("Sea ripple",PrimitiveType.Cube,p,new Vector3(2.0f,.03f,.13f),new Color(.42f,.79f,.91f));
            p=RegionCenters[4]+new Vector3(rng.Next(-44,45),.01f,rng.Next(-44,45));
            Shape("Plain grass patch",PrimitiveType.Cylinder,p,new Vector3(3,.02f,3),new Color(.54f,.70f,.29f));
        }
        foreach(Vector3 offset in new[]{new Vector3(-23,0,-19),new Vector3(18,0,21),new Vector3(22,0,-27)})
        {
            Vector3 p=RegionCenters[7]+offset;
            Shape("Island",PrimitiveType.Cylinder,p+Vector3.up*.03f,new Vector3(17,.06f,13),new Color(.80f,.72f,.47f));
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
        bool atSea=!underground&&SurfaceRegion(player.position)==7;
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
