using UnityEngine;
using System.Collections.Generic;

public partial class WorldGame
{
    const int Extent=288;
    const int Span=2*Extent+1;
    readonly sbyte[] biomes=new sbyte[Span*Span];
    readonly Color32[] groundColors=new Color32[Span*Span];
    static int Cell(int x,int z)=>(z+Extent)*Span+x+Extent;

    int SurfaceRegion(Vector3 p)
    {
        int x=Mathf.RoundToInt(p.x),z=Mathf.RoundToInt(p.z);
        return Mathf.Abs(x)>Extent || Mathf.Abs(z)>Extent ? -1 : biomes[Cell(x,z)];
    }

    static readonly Vector3[] Islands={
        new Vector3(-119,0,77),new Vector3(-78,0,117),new Vector3(-74,0,69),
        new Vector3(-192,0,114),new Vector3(-103,0,194),new Vector3(-156,0,151)
    };

    static float IslandHeight(float x,float z)
    {
        float h=-20;
        for(int i=0;i<Islands.Length;i++)
        {
            float dx=x-Islands[i].x,dz=z-Islands[i].z;
            if(Mathf.Abs(dx)>19 || Mathf.Abs(dz)>19) continue;
            dx+=Mathf.Sin(z*.46f)*1.45f;
            dz+=Mathf.Cos(x*.5f)*1.15f;
            h=Mathf.Max(h,9+i*.7f-Mathf.Sqrt(dx*dx*.87f+dz*dz*1.42f));
        }
        return h;
    }

    // Warp the sampling coordinates, keeping landmarks in world space.
    void GenerateContinent()
    {
        var distances=new float[RegionCount];
        Color deep=new Color(.065f,.29f,.48f),shallows=new Color(.17f,.75f,.75f);
        Color sand=new Color(.92f,.81f,.56f);
        for(int z=-Extent;z<=Extent;z++)
        for(int x=-Extent;x<=Extent;x++)
        {
            int cell=Cell(x,z);
            float u=x-7*Mathf.Sin(z*.081f)+3*Mathf.Sin(z*.19f+x*.041f);
            float v=z+8*Mathf.Sin(x*.071f)+3*Mathf.Sin(x*.17f-z*.047f);
            float shore=249-Mathf.Sqrt(u*u+v*v)+9*Mathf.Sin(x*.052f+z*.031f)
                        +5*Mathf.Cos(z*.105f-x*.069f)+3*Mathf.Sin(z*.24f+x*.16f);
            if(shore < -15){biomes[cell]=-1;groundColors[cell]=deep;continue;}
            int nearest=0;
            float best=float.MaxValue;
            foreach(int r in SurfaceRegions)
            {
                float dx=u-RegionCenters[r].x,dz=v-RegionCenters[r].z;
                float d=dx*dx+dz*dz;
                distances[r]=d;
                if(d<best){nearest=r;best=d;}
            }
            biomes[cell]=(sbyte)(shore>=0?nearest:-1);
            Color tint=Color.clear;
            float weight=0,sea=0;
            foreach(int r in SurfaceRegions)
            {
                float w=Mathf.Max(0,1-(distances[r]-best)/3200f);
                w*=w;
                tint+=RegionColors[r]*w;
                weight+=w;
                if(r==7) sea=w;
            }
            tint/=weight;
            sea/=weight;
            float grain=Mathf.PerlinNoise((x+300)*.089f,(z+300)*.089f);
            tint*=.975f+.045f*grain;
            tint=Color.Lerp(tint,sand,Mathf.Clamp01(1-shore/7)* (1-sea));
            tint=Color.Lerp(tint,sand,Mathf.Clamp01(1-Mathf.Abs(sea-.29f)*4));
            float water=Mathf.Max(Mathf.SmoothStep(0,1,(sea-.32f)*2.5f),Mathf.Clamp01((1-shore)/3));
            float depth=Mathf.Clamp01((sea-.5f)*2);
            Color ocean=Color.Lerp(shallows,RegionColors[7],depth);
            ocean=Color.Lerp(ocean,deep,Mathf.Clamp01(-shore/15));
            tint=Color.Lerp(tint,ocean,water);
            if(nearest==7)
            {
                float h=IslandHeight(x,z);
                tint=Color.Lerp(tint,shallows,Mathf.Clamp01((h+6)/6));
                tint=Color.Lerp(tint,sand,Mathf.Clamp01((h+1)/2));
                tint=Color.Lerp(tint,RegionColors[4]*(.82f+grain*.3f),Mathf.Clamp01((h-1)/4));
                water*=Mathf.Clamp01((1-h)/2);
            }
            tint.a=water;
            groundColors[cell]=tint;
        }
        for(int z=-Extent;z<Extent;z+=32)
        for(int x=-Extent;x<Extent;x+=32) TerrainTile(x,z);
        MarkBorders();
    }

    // Only the parents are culled. Node.activeSelf still records harvest state
    // so off-screen routes, quest targets and respawn checks stay valid.
    readonly Dictionary<Vector2Int,GameObject> sceneryChunks=new Dictionary<Vector2Int,GameObject>();
    static Vector2Int ChunkAt(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/32),Mathf.FloorToInt(p.z/32));
    Vector2Int lastChunk=new Vector2Int(int.MinValue,0);
    int lastRadius;
    void GroupScenery(Transform item,Vector3 center)
    {
        var id=ChunkAt(center);
        if(!sceneryChunks.TryGetValue(id,out var chunk)){
            chunk=new GameObject("Landscape "+id);
            sceneryChunks.Add(id,chunk);
        }
        item.SetParent(chunk.transform,false);
    }

    void ShowNearbyScenery(Vector3 focus,int radius)
    {
        var id=ChunkAt(focus);
        if(id==lastChunk&&radius==lastRadius)return;
        lastChunk=id;lastRadius=radius;
        foreach(var pair in sceneryChunks)
        {
            bool show=Mathf.Abs(pair.Key.x-id.x)<=radius && Mathf.Abs(pair.Key.y-id.y)<=radius;
            if(show!=pair.Value.activeSelf)pair.Value.SetActive(show);
        }
    }

    void TerrainTile(int x,int z)
    {
        const int n=17;
        var vertices=new Vector3[n*n];
        var colors=new Color32[n*n];
        var indices=new int[16*16*6];
        int k=0;
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
        {
            int a=j*n+i;
            int px=x+i*2,pz=z+j*2;
            colors[a]=groundColors[Cell(px,pz)];
            vertices[a]=new Vector3(px,-.055f+.041f*Mathf.Sin(px*.37f)*Mathf.Cos(pz*.43f),pz);
            if(i==0 || j==0) continue;
            indices[k++]=a-n-1;indices[k++]=a-1;indices[k++]=a;
            indices[k++]=a-n-1;indices[k++]=a;indices[k++]=a-n;
        }
        var mesh=new Mesh{name="Coastal terrain",vertices=vertices,colors32=colors,triangles=indices};
        mesh.RecalculateNormals();
        var tile=new GameObject(mesh.name);
        GroupScenery(tile.transform,new Vector3(x+16,0,z+16));
        tile.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=tile.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=groundMaterial;
        colorBlock.Clear();
        colorBlock.SetFloat("_Surface",3);
        colorBlock.SetFloat("_TintVertices",1);
        colorBlock.SetColor("_Color",Color.white);
        renderer.SetPropertyBlock(colorBlock);
        colorBlock.Clear();
    }

    void PopulateFrontier()
    {
        var rng=new System.Random(8135);
        for(int x=-264;x<264;x+=10)
        for(int z=-264;z<264;z+=10)
        {
            var p=new Vector3(x+rng.Next(1,9),0,z+rng.Next(1,9));
            int r=SurfaceRegion(p);
            if(r<0 || OnRoad(p)) continue;
            var delta=p-RegionCenters[r];
            if(Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.z))<48) continue;
            if(SurfaceRegion(p+Vector3.right*3)!=r || SurfaceRegion(p-Vector3.right*3)!=r ||
               SurfaceRegion(p+Vector3.forward*3)!=r || SurfaceRegion(p-Vector3.forward*3)!=r) continue;
            int roll=rng.Next(10);
            string kind=r==7?"鱼":roll<2?"药草":roll<4?"铜矿":roll==4?"铁矿":
                roll<7 || r==6?"矿石":"木材";
            AddNode(kind,p);
        }
    }

    void MarkBorders()
    {
        var groups=new Dictionary<int,List<Vector3>>();
        void Mark(int a,int b,int x,int z)
        {
            if(a<0 || b<0 || a==b) return;
            int key=Mathf.Min(a,b)*RegionCount+Mathf.Max(a,b);
            if(!groups.TryGetValue(key,out var points)) groups[key]=points=new List<Vector3>();
            points.Add(new Vector3(x,0,z));
        }
        for(int z=-Extent+1;z<=Extent;z++)
        for(int x=-Extent+1;x<=Extent;x++)
        {
            int i=Cell(x,z);
            if(z%4==0) Mark(biomes[i],biomes[i-1],x,z);
            if(x%4==0) Mark(biomes[i],biomes[i-Span],x,z);
        }
        foreach(var pair in groups)
        {
            var gate=new GameObject("Boundary "+pair.Key);
            Model(gate.transform,gate.name,m=>{
                foreach(var p in pair.Value)
                {
                    m.Part(0x776498,p.x,.22f,p.z,.23f,.35f,.23f,0,.67f,5);
                    m.Part(0xd6a3ff,p.x,.83f,p.z,.14f,.31f,.14f,0,0,5);
                }
            });
            regionGates.Add(new RegionGate{first=pair.Key/RegionCount,second=pair.Key%RegionCount,obj=gate});
        }
    }
}
