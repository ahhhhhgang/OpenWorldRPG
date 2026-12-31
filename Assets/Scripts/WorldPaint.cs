using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    readonly Dictionary<Texture2D,Material> paintMaterials=new Dictionary<Texture2D,Material>();
    Texture2D forestPaint,campPaint;
    Material actorMaterial,groundMaterial;
    void PrepareArt()
    {
        forestPaint=Resources.Load<Texture2D>("ForestPaint");
        campPaint=Resources.Load<Texture2D>("CampPaint");
        actorMaterial=new Material(Resources.Load<Shader>("StoryActors"));
        groundMaterial=new Material(visuals.material);
        groundMaterial.SetTexture("_Meadow",Resources.Load<Texture2D>("Meadow"));
    }
    static readonly Quaternion ViewRotation=Quaternion.LookRotation(new Vector3(12,-18,12));

    sealed class Brush
    {
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> faces=new List<int>();

        public void Stamp(Vector3 foot,Rect rect,float width,float height,bool flip=false)
        {
            int n=points.Count;
            Vector3 right=ViewRotation*Vector3.right*(width*.5f);
            bool shadow=rect.x<0;
            Vector3 up=(shadow?Quaternion.Euler(0,45,0)*Vector3.forward:ViewRotation*Vector3.up)*height;
            points.Add(foot-right);points.Add(foot+right);
            points.Add(foot-right+up);points.Add(foot+right+up);
            float a=flip?rect.xMax:rect.xMin,b=flip?rect.xMin:rect.xMax;
            uv.Add(new Vector2(a,rect.yMin));uv.Add(new Vector2(b,rect.yMin));
            uv.Add(new Vector2(a,rect.yMax));uv.Add(new Vector2(b,rect.yMax));
            faces.Add(n);faces.Add(n+2);faces.Add(n+1);
            faces.Add(n+1);faces.Add(n+2);faces.Add(n+3);
        }

        public Mesh Bake(string key)
        {
            var mesh=new Mesh{name=key};
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(faces,0);
            return mesh;
        }
    }

    // Atlas layout: trees, minerals, forage and chests, then ground cover.
    static Rect PropUV(int id)
    {
        // The painted rows have slightly different gutters.
        int row=id/4;
        float top=row==0?0:row==1?313:row==2?628:934;
        float bottom=row==0?313:row==1?621:row==2?932:1240;
        return Rect.MinMaxRect((id%4)*.25f+.002f,1-bottom/1254,
            (id%4+1)*.25f-.002f,1-top/1254);
    }

    void Paint(Transform root,string key,Texture2D atlas,System.Action<Brush> draw)
    {
        if(!paintMaterials.TryGetValue(atlas,out var material))
        {
            material=new Material(Resources.Load<Shader>("PaintedProps")){mainTexture=atlas};
            paintMaterials.Add(atlas,material);
        }
        if(!modelMeshes.TryGetValue(key,out var mesh))
        {
            var brush=new Brush();
            draw(brush);
            mesh=brush.Bake(key);
            modelMeshes.Add(key,mesh);
        }
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    void Prop(Transform root,int id,float size,bool flip=false)
    {
        Paint(root,"Prop "+id+" "+flip,forestPaint,b=>{
            if(id!=9)
            {
                float w=size*(id<5?.83f:.98f);
                b.Stamp(new Vector3(-w*.016f,.096f,-w*.132f),new Rect(-3,-3,2,2),w,w*.51f);
            }
            float lift=id==9?.16f:.018f;
            b.Stamp(Vector3.up*lift,PropUV(id),size,size,flip);
            if(id<5)
                b.Stamp(new Vector3(.5f,.14f,-.58f),PropUV(12),1.18f,.78f,flip);
        });
    }

    static Rect CampUV(int id)
    {
        float x=id%3/3f,y=(2-id/3)/3f;
        return new Rect(x+.002f,y+.002f,1f/3-.004f,1f/3-.004f);
    }

    void Scenery(string name,Vector3 p,int id,float size)
    {
        var obj=new GameObject(name).transform;
        obj.position=p;
        Paint(obj,name,campPaint,b=>{
            b.Stamp(new Vector3(-.012f*size,.101f,-.073f*size),new Rect(-3,-3,2,2),size,.48f*size);
            b.Stamp(Vector3.zero,CampUV(id),size,size);
        });
    }

    void DressBank(Vector3 center,Vector2 radius)
    {
        var bank=new GameObject("Lake fringe").transform;
        bank.position=center;
        Paint(bank,"Lake fringe "+radius,campPaint,b=>{
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI/16;
                Vector3 p=new Vector3(Mathf.Cos(a)*(radius.x+.27f),.17f,Mathf.Sin(a)*(radius.y+.27f));
                if(OnRoad(center+p) || i%8==5 || i%8==6 || i==3 || i==4) continue;
                float size=1.27f+.56f*Mathf.Sin(i*7.47f);
                int id=i%4==1?4:i%7==0?5:3;
                b.Stamp(p,CampUV(id),size,size*(id==3?.73f:1),i%3==0);
            }
            b.Stamp(new Vector3(radius.x*.562f,.18f,radius.y*.521f),CampUV(8),3.85f,3.68f);
        });
    }

    void PlantGroves()
    {
        // Each tree still participates in gathering, respawn and pathfinding.
        var rng=new System.Random(911);
        var occupied=new Dictionary<Vector2Int,List<Vector3>>();
        void Remember(Vector3 p)
        {
            var cell=Bucket(p);
            if(!occupied.TryGetValue(cell,out var group))occupied[cell]=group=new List<Vector3>();
            group.Add(p);
        }
        bool Clear(Vector3 p)
        {
            var cell=Bucket(p);
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                if(occupied.TryGetValue(cell+new Vector2Int(x,z),out var group))
                    foreach(var other in group)if((other-p).sqrMagnitude<4.6f)return false;
            return true;
        }
        foreach(var node in nodes)Remember(node.position);
        int original=nodes.Count;
        for(int n=0;n<original;n++)
        {
            var tree=nodes[n];
            if(tree.type!="木材") continue;
            var origin=tree.position;
            int region=SurfaceRegion(origin);
            if(region==7 || region==6 || region==5 || origin.sqrMagnitude<70) continue;
            if(region!=1 && rng.Next(3)!=0) continue;
            for(int j=0;j<(region==1?3:2);j++)
            {
                float a=(float)rng.NextDouble()*Mathf.PI*2;
                Vector3 p=origin+new Vector3(Mathf.Cos(a)*2.38f,0,Mathf.Sin(a)*2.38f);
                if(OnRoad(p) || InLake(p,1.55f) || SurfaceRegion(p)!=region ||
                    NearGuardianSpawn(p) || NearTreasure(p) || PlanarDistance(p,new Vector3(-10,0,-10))<5) continue;
                if(Clear(p)){AddNode("木材",p);Remember(p);}
            }
        }
    }

    void ResourceModel(Transform root,string type,Vector3 position)
    {
        int region=SurfaceRegion(position);
        int variant=Mathf.Abs(Mathf.RoundToInt(position.x*7+position.z*3));
        bool flip=variant%2==0;
        if(type=="木材")
        {
            int tree=region==5?3:region==6 || region==2 || region==7?4:
                region==4?1:region==1 || variant%4==0?2:0;
            Prop(root,tree,tree==2 || tree==3?4.55f:4.12f,flip);
            root.localScale=Vector3.one*(.86f+.042f*(variant%7));
        }
        else if(IsOre(type)) Prop(root,type=="铜矿"?6:type=="铁矿"?7:5,1.92f,flip);
        else if(type=="鱼") Prop(root,9,.91f,flip);
        else Prop(root,8,1.33f,flip);
    }
}
