using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    readonly Dictionary<Texture2D,Material> paintMaterials=new Dictionary<Texture2D,Material>();
    Texture2D forestPaint,noise;
    Material actorMaterial,groundMaterial;
    void PrepareArt()
    {
        forestPaint=Resources.Load<Texture2D>("ForestPaint");

        actorMaterial=new Material(Resources.Load<Shader>("StoryActors"));
        groundMaterial=new Material(visuals.material);
        // One small repeatable noise tile supplies all the scales of surface detail.
        noise=new Texture2D(128,128,TextureFormat.RGBA32,true,true);
        var bytes=new byte[128*128*4];
        new System.Random(534).NextBytes(bytes);
        noise.SetPixelData(bytes,0);
        noise.Apply(true,true);
        groundMaterial.SetTexture("_Noise",noise);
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

    void Scenery(string name,Vector3 p,int id,float size)
    {
        var obj=new GameObject(name).transform;
        obj.position=p;
        obj.rotation=Quaternion.Euler(0,id==0?22:32,0);
        Model(obj,name,m=>{
            if(id==0){
                // Ridge tent with two open flaps and a recessed dark interior.
                Vector3 ridge=new Vector3(0,2.35f,-1.16f);
                for(int side=-1;side<=1;side+=2){
                    var foot=new Vector3(side*1.45f,.03f,-1.16f);
                    var back=Vector3.forward*2.32f;
                    var seam=new Vector3(side*.78f,.04f,-1.3f);
                    m.RoadBand(foot,ridge,foot+back,ridge+back,0xf1bb73);
                    m.RoadBand(ridge,foot,ridge+back,foot+back,0xd8a15f);
                    m.RoadBand(foot,seam,ridge,ridge,0xf3c57b);
                    m.RoadBand(seam,foot,ridge,ridge,0xf3c57b);
                    m.Part(0x81482b,side*.74f,1.13f,-1.2f,.065f,1.52f,.065f,side*32);
                    m.Block(0x734028,side*1.44f,.2f,-1.16f,.08f,.32f,.08f);
                }
                m.Block(0x56342b,0,1.1f,0,.07f,1.3f,.07f);
                m.Blade(new Vector3(0,0,-.96f),new Vector3(0,2.29f,-.96f),Vector3.right*1.27f,0x503233);
                m.Part(0x663d22,0,2.34f,0,.08f,1.41f,.08f,0,1,7,90);
                m.Block(0x673525,0,2.61f,-1.2f,.036f,.49f,.036f);
                m.Blade(new Vector3(0,2.88f,-1.2f),new Vector3(.79f,2.83f,-1.2f),Vector3.up*.22f,0xe84121);
            }else if(id==1){
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                    m.Block(0x754427,i*.84f,.52f,j*.41f,.11f,.55f,.11f);
                for(int j=-1;j<=1;j++)m.Block(j==0?0xb26b37:0xc48043,0,1,j*.42f,1.15f,.09f,.199f);
                m.Block(0x404249,0,1.2f,0,.43f,.1f,.3f);
                m.Block(0x515765,0,1.37f,0,.31f,.13f,.24f);
                m.Block(0x818992,0,1.55f,0,.55f,.095f,.28f);
                m.Part(0x939998,.55f,1.55f,0,.14f,.38f,.17f,-90,0);
                m.Block(0x69472b,-.7f,1.15f,-.27f,.065f,.06f,.32f);
                m.Block(0x616672,-.7f,1.18f,-.03f,.24f,.11f,.12f);
            }else if(id==2){
                for(int i=0;i<10;i++){
                    float a=i*.628f;
                    m.Crag(0x7e7269,new Vector3(.58f*Mathf.Sin(a),.13f,.58f*Mathf.Cos(a)),Vector3.one*.22f,a);
                    m.Part(i%2==0?0xff7624:0xffce46,.21f*Mathf.Cos(a),.42f,.21f*Mathf.Sin(a),.13f,.39f,.12f,18*Mathf.Sin(a),0);
                }
            }else{
                for(int i=-1;i<=1;i+=2){
                    for(int k=0;k<4;k++)m.Block(k%2==0?0x777976:0x959580,i*1.18f,k*.62f+.29f,0,.41f,.30f,.59f);
                    m.Crag(0x748f35,new Vector3(i*1.29f,2.69f,0),new Vector3(.66f,.37f,.73f),i);
                }
                m.Block(0x7a8176,0,2.51f,0,1.72f,.26f,.63f);
                if(id==7){
                    m.Block(0x302830,0,1.13f,.31f,1,1.13f,.2f);
                    m.Block(0x79502f,0,2.12f,-.49f,1.23f,.15f,.14f);
                }
                else m.Part(0x69e4dc,0,1.36f,0,.24f,.49f,.24f,0,0,4);
            }
        },4);
        GroundShade(obj,size*1.2f,size,.22f);
    }

    void GroundShade(Transform root,float width,float length,float offset)
    {
        var shade=new GameObject("Contact shade").transform;
        shade.SetParent(root,false);
        Paint(shade,"Shade "+width+" "+length,forestPaint,b=>{
            b.Stamp(new Vector3(-.354f*length,.123f,-.354f*length)+new Vector3(offset,0,-offset*.36f),
                new Rect(-3,-3,2,2),width,length);
            b.Stamp(new Vector3(-.148f*length,.126f,-.148f*length),new Rect(-3,-3,2,2),width*.44f,length*.42f);
        });
    }

    static void Woodland(Sculpture m,int tree,int seed)
    {
        float a=seed*.89f;
        int bark=tree==1?0xae7850:0x755039;
        m.Part(bark,0,1.08f,0,.31f,1.35f,.31f,5*Mathf.Sin(a),.48f,6);
        for(int i=0;i<5;i++){
            float t=a+1.257f*i,x=Mathf.Cos(t),z=Mathf.Sin(t);
            m.Crag(0x654631,new Vector3(x*.28f,.12f,z*.28f),new Vector3(.32f,.31f,.32f),t);
            m.Part(bark,x*.42f,1.92f,z*.42f,.145f,.86f,.145f,-x*42,.5f,6,z*42);
        }
        bool pine=tree==2||tree==3;
        int dark=tree==1?0x77863c:tree==4?0x247565:pine?0x245e50:0x2c6639;
        int leaf=tree==1?0xb9bc56:tree==4?0x4fa76b:pine?0x408553:0x61963b;
        int light=tree==1?0xe7ce64:tree==3?0xd4e9ef:pine?0x73a856:0x95b84a;
        if(pine){
            for(int i=0;i<4;i++){
                float r=1.43f-i*.24f;
                var pos=new Vector3(0,1.99f+i*.75f,0);
                m.Crag(i<2?dark:leaf,pos,new Vector3(r,1.02f,r),a+i,.28f);
                if(tree==3||i==3)m.Crag(light,pos+Vector3.up*.32f,new Vector3(r*.85f,.86f,r*.85f),a+i,.25f);
            }
            return;
        }
        m.Crag(dark,new Vector3(0,2.58f,0),new Vector3(1.52f,1.28f,1.45f),a);
        for(int i=0;i<10;i++){
            float t=a+i*2.4f,r=i<6?1.06f:.65f;
            var p=new Vector3(r*Mathf.Cos(t),2.47f+i*.135f+.21f*Mathf.Sin(5*t),r*Mathf.Sin(t));
            float w=.76f+.16f*Mathf.Cos(3*t);
            m.Crag(i<3?dark:i<8?leaf:light,p,new Vector3(w,w*.95f,w),t,.68f);
            for(int j=0;j<5;j++){
                float angle=t+j*1.257f;
                Vector3 bud=p+new Vector3(.53f*Mathf.Cos(angle),.24f+.23f*Mathf.Sin(angle*3),.53f*Mathf.Sin(angle));
                m.Crag(i<3?dark:i<8?leaf:light,bud,Vector3.one*(.34f+.105f*Mathf.Sin(angle*4)),angle);
            }
        }
        m.Crag(light,new Vector3(.04f,3.85f,0),new Vector3(.91f,.69f,.88f),a);
    }

    static void Boulder(Sculpture m,int mineral,float seed)
    {
        m.Crag(0x858681,new Vector3(0,.42f,0),new Vector3(.92f,.84f,.79f),seed,.77f);
        for(int i=0;i<5;i++){
            float a=seed+i*1.26f;
            m.Crag(i%2==0?0x6d7474:0x959686,new Vector3(.71f*Mathf.Cos(a),.19f,.61f*Mathf.Sin(a)),
                new Vector3(.38f,.4f,.37f),a);
        }
        int ore=mineral==6?0xe88749:mineral==7?0x91cbe2:0xc9c5ae;
        for(int i=-1;i<=1;i++)
            m.Crag(ore,new Vector3(i*.32f,1.06f-.16f*i*i,-.34f),new Vector3(.17f,.46f,.18f),seed+i,.34f);
    }

    void DressBank(Vector3 center,Vector2 radius)
    {
        var bank=new GameObject("Lake fringe").transform;
        bank.position=center;
        Model(bank,"Reed beds "+radius,m=>{
            for(int i=0;i<81;i++){
                float a=i*2.4f;
                Vector3 p=new Vector3(Mathf.Cos(a)*(radius.x+.28f),.095f,Mathf.Sin(a)*(radius.y+.28f));
                if(OnRoad(center+p)||Mathf.Sin(a*4)<-.52f)continue;
                float r=.19f+.16f*Mathf.Cos(i*5);
                m.Crag(i%2==0?0x787f70:0x979788,p,new Vector3(r*1.55f,r,r*1.28f),a);
                if(i%3==0)for(int j=0;j<10;j++){
                    var d=new Vector3(Mathf.Sin(j*2.4f),0,Mathf.Cos(j*2.4f));
                    m.Blade(p+d*.16f,p+d*.46f+Vector3.up*(.48f+j*.063f),Vector3.Cross(d,Vector3.up)*.09f,
                        j%2==0?0x699739:0xc1c553);
                }
            }
        },4);
        var falls=new GameObject("Spring rocks").transform;
        falls.position=center+new Vector3(radius.x*.61f,0,radius.y*.65f);
        falls.rotation=Quaternion.Euler(0,45,0);
        Model(falls,"Spring rocks",m=>{
            for(int i=-2;i<=2;i++){
                var p=new Vector3(i*.56f,.68f,.22f-.31f*Mathf.Abs(i));
                float h=1.37f-.18f*i*i;
                m.Crag(0x737e7b,p,new Vector3(.89f,h,.95f),i,.83f);
                m.Crag(0x84a548,p+Vector3.up*h*.83f,new Vector3(.8f,.29f,.74f),i);
            }
        },4);
        var water=new GameObject("Cascade").transform;
        water.SetParent(falls,false);
        Model(water,"Cascade",m=>{
            for(int i=-4;i<=4;i++){
                float x=i*.12f;
                m.Part(i%3==0?0xabe8ed:0x63cfdf,x,1.13f,-.96f+.08f*Mathf.Cos(i*8),.14f,1.08f,.16f,0,1,6,16);
                m.Part(0xb8edf0,x*1.15f,.21f,-1.57f+.12f*Mathf.Sin(i*5),.18f,.09f,.23f);
                m.Part(0xe3fbf5,x,.27f,-1.31f,.34f,.16f+.075f*Mathf.Sin(i*14),.28f);
            }
        },5);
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

        if(type=="木材")
        {
            int tree=region==5?3:region==6 || region==2 || region==7?4:
                region==4?1:region==1 || variant%4==0?2:0;
            int seed=variant%9;
            Model(root,"Canopy "+tree+" "+seed,m=>Woodland(m,tree,seed),4);
            GroundShade(root,4.45f,4.65f,1.08f);
            root.localScale=Vector3.one*(.86f+.042f*(variant%7));
        }
        else if(IsOre(type)){
            int ore=type=="铜矿"?6:type=="铁矿"?7:5;
            Model(root,"Ore "+ore+" "+variant%7,m=>Boulder(m,ore,variant%7),4);
            GroundShade(root,2.85f,2.5f,.35f);
        }
        else if(type=="鱼"){
            root.rotation=Quaternion.Euler(0,variant*63,0);
            root.localScale=Vector3.one*.84f;
            Model(root,"Koi",m=>{
                m.Part(0xf58438,0,.23f,0,.15f,.13f,.44f);
                m.Part(0xf9e7b4,0,.24f,.08f,.156f,.13f,.085f);
                for(int side=-1;side<=1;side+=2){
                    m.Part(0xd96935,side*.09f,.22f,-.42f,.083f,.06f,.2f,0,0,6,90);
                    m.Part(0x3a3335,side*.085f,.305f,.25f,.033f,.033f,.033f);
                }
            });
        }
        else{
            Model(root,"Flowering herb",m=>{
                for(int i=0;i<10;i++){
                    float a=i*2.4f;
                    m.Part(i%2==0?0x368046:0x75ac3d,.27f*Mathf.Cos(a),.29f,.27f*Mathf.Sin(a),
                        .131f,.45f,.16f,-52*Mathf.Cos(a),0,6,52*Mathf.Sin(a));
                }
                for(int i=0;i<3;i++){
                    var p=new Vector3(.23f*Mathf.Cos(i*2.1f),.58f+i*.09f,.22f*Mathf.Sin(i*2.1f));
                    for(int j=0;j<5;j++)
                        m.Crag(0xf45258,p+new Vector3(.12f*Mathf.Cos(j*1.257f),0,.12f*Mathf.Sin(j*1.257f)),new Vector3(.11f,.095f,.11f),j);
                    m.Crag(Gold,p+Vector3.up*.06f,Vector3.one*.089f,i);
                }
            },4);
        }
    }
}
