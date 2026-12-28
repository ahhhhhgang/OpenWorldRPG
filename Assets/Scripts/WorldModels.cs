using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    enum Joint { Body, Wing, Leg, Arm, Tail }

    // Rounded parts share vertices within each surface. Hard edges stay separate.
    sealed class Sculpture
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();

        List<Vector4> weights;

        public void BeginBody()
        {
            // Keep the ground shadow stationary under the animated mesh.
            weights=new List<Vector4>(vertices.Count);
            for(int i=0;i<vertices.Count;i++) weights.Add(Vector4.zero);
        }

        static Color32 Tint(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        void Triangle(int a,int b,int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        void Face(Vector3 a,Vector3 b,Vector3 c,Color32 color)
        {
            indices.Add(vertices.Count);
            vertices.Add(a);
            indices.Add(vertices.Count);
            vertices.Add(b);
            indices.Add(vertices.Count);
            vertices.Add(c);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
        }

        // Latitude profiles preserve the original pivot, silhouette and extremities.
        public void Part(int rgb,float x,float y,float z,float width,float height,float depth,
                         float tilt=0,float crown=.55f,int sides=7,float pitch=0,Joint joint=Joint.Body)
        {
            var color=Tint(rgb);
            var center=new Vector3(x,y,z);
            var rotation=Quaternion.Euler(pitch,0,tilt);
            bool small=Mathf.Max(width,height,depth)<.24f;
            bool spike=crown==0;
            sides=small?Mathf.Max(6,sides):Mathf.Max(12,sides*2);
            int previous=-1;

            void Vertex(Vector3 offset)
            {
                Vector3 point=center+rotation*offset;
                vertices.Add(point);
                colors.Add(color);
                if(weights==null) return;
                var weight=new Vector4(1,0,0,0);
                switch(joint)
                {
                    case Joint.Wing:
                        weight.y=Mathf.Max(0,Mathf.Abs(point.x)-.18f);
                        break;
                    case Joint.Leg:
                        weight.z=Mathf.Sign(x)*Mathf.Sign(z)*Mathf.Clamp01(1.2f-point.y);
                        break;
                    case Joint.Arm:
                        weight.z=-Mathf.Sign(x);
                        break;
                    case Joint.Tail:
                        weight.w=Mathf.Clamp01(point.z*.62f+point.y*.23f);
                        break;
                }
                weights.Add(weight);
            }

            int bottom=vertices.Count;
            Vertex(Vector3.down*height);
            void Band(float level,float radius)
            {
                int start=vertices.Count;
                for(int i=0;i<sides;i++)
                {
                    float angle=i*Mathf.PI*2/sides;
                    Vertex(new Vector3(width*radius*Mathf.Sin(angle),height*level,depth*radius*Mathf.Cos(angle)));
                    int next=(i+1)%sides;
                    if(previous<0) Triangle(bottom,start+next,start+i);
                    else
                    {
                        Triangle(previous+i,previous+next,start+i);
                        Triangle(previous+next,start+next,start+i);
                    }
                }
                previous=start;
            }

            if(!small) Band(-.9f,.51f);
            Band(-.68f,.85f);
            Band(-.35f,1);
            if(spike)
            {
                Band(-.15f,.93f);
                Band(.53f,.42f);
            }
            else
            {
                Band(0,Mathf.Lerp(.82f,1,crown));
                if(!small) Band(.29f,Mathf.Lerp(.57f,1,crown));
                Band(.55f,Mathf.Lerp(.27f,.94f,crown));
                Band(.82f,Mathf.Lerp(.14f,.68f,crown));
                if(!small) Band(.95f,Mathf.Lerp(.07f,.38f,crown));
            }
            int top=vertices.Count;
            Vertex(Vector3.up*height);
            for(int i=0;i<sides;i++) Triangle(previous+i,previous+(i+1)%sides,top);
        }

        // Concentric strips interpolate the palette from the centre to the rim.
        public void Disc(Vector3 center,Vector2 radius,int segments,params (float radius,int rgb)[] bands)
        {
            int start=vertices.Count;
            vertices.Add(center);
            colors.Add(Tint(bands[0].rgb));
            for(int band=0;band<bands.Length;band++)
            {
                int row=vertices.Count;
                var color=Tint(bands[band].rgb);
                for(int j=0;j<segments;j++)
                {
                    float angle=j*Mathf.PI*2/segments;
                    var offset=new Vector3(radius.x*Mathf.Sin(angle),0,radius.y*Mathf.Cos(angle));
                    vertices.Add(center+offset*bands[band].radius);
                    colors.Add(color);
                    int a=row+j;
                    int b=row+(j+1)%segments;
                    if(band==0) Triangle(start,a,b);
                    else
                    {
                        Triangle(a,b,a-segments);
                        Triangle(a-segments,b,b-segments);
                    }
                }
            }
        }

        public void Ring(int rgb,float radius,float thickness,float height,float x=0,float z=0)
        {
            var color=Tint(rgb);
            Vector3 center=new Vector3(x,height,z);
            Vector3 previous=Vector3.forward;
            for(int i=1;i<=48;i++)
            {
                float angle=i*Mathf.PI/24;
                var next=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                var a=center+previous*radius;
                var b=center+next*radius;
                var c=center+previous*(radius-thickness);
                var d=center+next*(radius-thickness);
                Face(a,b,c,color);
                Face(c,b,d,color);
                previous=next;
            }
        }

        public void Block(int rgb,float x,float y,float z,float width,float height,float depth)
        {
            var color=Tint(rgb);
            var center=new Vector3(x,y,z);
            var right=Vector3.right*width;
            var up=Vector3.up*height;
            var front=Vector3.forward*depth;
            void Side(Vector3 normal,Vector3 u,Vector3 v)
            {
                var p=center+normal;
                Face(p-u-v,p+u-v,p+u+v,color);
                Face(p-u-v,p+u+v,p-u+v,color);
            }
            Side(right,up,front);
            Side(-right,front,up);
            Side(up,front,right);
            Side(-up,right,front);
            Side(front,right,up);
            Side(-front,up,right);
        }

        public void RoadBand(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int rgb)
        {
            Face(a,b,c,Tint(rgb));
            Face(c,b,d,Tint(rgb));
        }

        public Mesh Bake(string name)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            if(weights!=null)
            {
                mesh.SetUVs(0,weights);
                var bounds=mesh.bounds;
                bounds.Expand(new Vector3(1.6f,4,1.8f));
                mesh.bounds=bounds;
            }
            return mesh;
        }
    }

    readonly Dictionary<string,Mesh> modelMeshes=new Dictionary<string,Mesh>();
    void Model(Transform root,string key,System.Action<Sculpture> create,float surface=0)
    {
        if(!modelMeshes.TryGetValue(key,out Mesh mesh))
        {
            var sculpture=new Sculpture();
            create(sculpture);
            mesh=sculpture.Bake(key);
            modelMeshes.Add(key,mesh);
        }
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=root.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=visuals.material;
        colorBlock.Clear();
        colorBlock.SetColor("_Color",Color.white);
        colorBlock.SetFloat("_TintVertices",1);
        colorBlock.SetFloat("_Surface",surface);
        renderer.SetPropertyBlock(colorBlock);
        colorBlock.Clear();
    }

    const int Ink=0x24243f, Gold=0xffba45, Ivory=0xfff1c7, Jade=0x23d6bb;
    static void Ranger(Sculpture m)
    {
        m.Disc(Vector3.up*.07f,new Vector2(.83f,.67f),32,(.52f,0x293539),(1,0x476044));
        // Boots, indigo coat, gold clasps and split vermilion scarf.
        m.Part(0x304668,0,.81f,0,.49f,.62f,.36f,0,.83f);
        m.Part(0x753932,0,.69f,0,.51f,.14f,.39f,0,1);
        m.Part(Gold,0,.69f,.38f,.13f,.13f,.055f,0,.9f,4);
        m.Part(0xb82442,0,.82f,-.37f,.64f,.71f,.17f,0,.62f,7,18);
        m.Part(0xff522e,0,1.24f,0,.63f,.23f,.54f,0,.9f);
        m.Part(0xff5633,.68f,1.13f,-.47f,.19f,.65f,.1f,-65,0,5);
        m.Part(0x126975,0,1.83f,-.1f,.79f,.84f,.72f,0,.82f,10);
        m.Part(0x25af9a,0,2.13f,-.14f,.73f,.57f,.68f,0,.7f,9,-18);
        m.Part(Gold,0,1.82f,.345f,.67f,.67f,.33f,0,.85f,10);
        m.Part(Ink,0,1.81f,.41f,.61f,.59f,.34f,0,.86f,10);
        m.Part(0xff7540,.32f,2.58f,-.12f,.18f,.5f,.15f,-42,0,5);
        m.Part(Gold,.05f,2.38f,.36f,.17f,.2f,.09f);
        foreach(int side in new[]{-1,1})
        {
            m.Part(Ink,side*.24f,.24f,.07f,.23f,.27f,.34f,0,.85f);
            m.Part(0x813f32,side*.55f,.9f,.08f,.2f,.38f,.23f,side*15);
            m.Part(Gold,side*.54f,1.12f,0,.28f,.22f,.29f);
            m.Part(0x89fff6,side*.225f,1.81f,.705f,.07f,.16f,.06f,0,.95f);
        }
        m.Part(0x664332,-.76f,.85f,.37f,.08f,.42f,.08f,23);
        m.Part(Gold,-.84f,1.03f,.37f,.36f,.09f,.1f,23);
        m.Part(0xc4faff,-1.11f,1.65f,.37f,.18f,.89f,.1f,23,0,4);
        m.Part(Jade,-.84f,1.03f,.48f,.1f,.12f,.07f);
    }

    GameObject BuildMonster(EnemyKind kind)
    {
        var root=new GameObject("Monster "+kind);
        root.transform.localScale=Vector3.one*ModelScale;
        Model(root.transform,kind.ToString(),m=>SculptMonster(m,kind));
        return root;
    }

    static void SculptMonster(Sculpture m,EnemyKind kind)
    {
        float shadow=kind==EnemyKind.Guardian || kind==EnemyKind.Stag || kind==EnemyKind.Phoenix || kind==EnemyKind.Leviathan?1.65f:.78f;
        m.Disc(Vector3.up*.07f,Vector2.one*shadow,32,(.52f,0x293539),(1,0x45605a));
        m.BeginBody();
        if(IsShooter(kind)){SculptShooter(m,kind);return;}
        if(SculptWildlife(m,kind)) return;
        bool boar=kind==EnemyKind.Boar;
        bool crab=kind==EnemyKind.Crab;
        bool frost=kind==EnemyKind.FrostWolf;
        int fur=boar?0xb65131:frost?0x80daff:0x657399;
        int shell=crab?0xf34c39:0x764297;
        switch(kind)
        {
            case EnemyKind.Slime:
                m.Part(0x00b594,0,.43f,0,.78f,.53f,.7f,0,.9f,10);
                m.Part(0x7af552,0,.72f,0,.68f,.55f,.64f,0,.76f,10);
                m.Part(0x108456,.13f,1.27f,0,.15f,.35f,.13f,-42,0);
                m.Part(0xff6288,-.09f,1.22f,0,.17f,.2f,.17f);
                m.Part(Ivory,.32f,1.04f,-.37f,.12f,.07f,.1f);
                break;
            case EnemyKind.Guardian:
                m.Part(0x354365,0,1.58f,0,1.17f,1.24f,.84f,0,1,6);
                m.Part(0x1d284a,0,2.62f,0,.79f,.79f,.7f,0,.92f);
                m.Part(Gold,0,1.67f,-.79f,.54f,.65f,.18f,0,.52f,4);
                m.Part(Jade,0,1.67f,-.95f,.34f,.48f,.19f,0,.45f,4);
                m.Part(Gold,0,3.16f,0,.84f,.22f,.77f,0,.95f);
                m.Part(0x89ffef,0,3.52f,0,.25f,.65f,.24f,0,0);
                break;
            case EnemyKind.Skeleton:
                m.Part(Ink,0,1,0,.45f,.63f,.32f);
                m.Part(Ivory,0,1.72f,0,.6f,.63f,.54f,0,.92f,9);
                m.Part(0x843659,0,1.2f,0,.51f,.16f,.4f);
                for(int i=0;i<3;i++) m.Part(Ivory,0,.8f+i*.135f,-.28f,.32f,.055f,.09f);
                break;
            case EnemyKind.Crab:
            case EnemyKind.Scorpion:
                m.Part(shell,0,.52f,0,.82f,.53f,.77f,0,.91f);
                m.Part(crab?0xff9538:0xb56ef1,0,.8f,0,.61f,.32f,.55f);
                if(!crab)
                {
                    for(int i=0;i<5;i++) m.Part(shell,0,.61f+i*.27f,.58f+Mathf.Sin(i*.76f)*.4f,.21f,.27f,.24f,joint:Joint.Tail);
                    m.Part(0xff6383,0,1.65f,.35f,.22f,.47f,.24f,0,0,6,-115,joint:Joint.Tail);
                }
                break;
            default:
                m.Part(fur,0,.78f,.19f,.62f,.73f,.94f,0,.89f);
                m.Part(boar?0x612e36:Ivory,0,.96f,-.4f,.71f,.83f,.57f);
                m.Part(fur,0,1.15f,-.83f,.61f,.66f,.56f,0,.84f);
                m.Part(boar?0xff946e:Ivory,0,.99f,-1.28f,.36f,.29f,.36f);
                m.Part(Ink,0,1.1f,-1.56f,.16f,.11f,.1f);
                m.Part(fur,0,1.09f,1.09f,.26f,.7f,.29f,0,0,6,43,joint:Joint.Tail);
                break;
        }
        foreach(int s in new[]{-1,1})
        {
            switch(kind)
            {
                case EnemyKind.Slime:
                    m.Part(Ink,s*.25f,.69f,-.61f,.085f,.14f,.065f,0,.97f);
                    m.Part(Ivory,s*.25f-.02f,.73f,-.672f,.032f,.033f,.018f);
                    m.Part(0xff917c,s*.42f,.56f,-.5f,.11f,.05f,.08f);
                    break;
                case EnemyKind.Guardian:
                    m.Part(0x546987,s*.63f,.5f,0,.56f,.59f,.64f,joint:Joint.Leg);
                    m.Part(0x647b98,s*1.31f,2.1f,0,.72f,.7f,.78f);
                    m.Part(Gold,s*1.53f,1.66f,-.17f,.58f,.23f,.56f,0,.94f,joint:Joint.Arm);
                    m.Part(0x354365,s*1.59f,1.08f,-.26f,.62f,.71f,.62f,0,.88f,joint:Joint.Arm);
                    m.Part(Gold,s*.61f,3.37f,0,.23f,.68f,.22f,-s*32,0);
                    m.Part(0x7bfff5,s*.28f,2.67f,-.61f,.21f,.085f,.1f,s*18);
                    break;
                case EnemyKind.Skeleton:
                    m.Part(Ink,s*.22f,1.77f,-.47f,.17f,.18f,.105f);
                    m.Part(0xff4560,s*.22f,1.76f,-.56f,.068f,.08f,.06f);
                    m.Part(Ivory,s*.53f,.95f,0,.11f,.48f,.13f,s*14,joint:Joint.Arm);
                    m.Part(Ivory,s*.22f,.39f,0,.13f,.43f,.14f,joint:Joint.Leg);
                    break;
                case EnemyKind.Crab:
                case EnemyKind.Scorpion:
                    for(int i=-1;i<=1;i++) m.Part(shell,s*.82f,.26f,i*.42f,.46f,.1f,.11f,-s*28,joint:Joint.Leg);
                    m.Part(shell,s*.91f,.62f,-.77f,.37f,.39f,.46f,joint:Joint.Arm);
                    m.Part(Ivory,s*1.06f,.8f,-1.05f,.16f,.33f,.17f,s*25,0,5,-55,joint:Joint.Arm);
                    m.Part(Ink,s*.28f,.87f,-.55f,.11f,.2f,.12f);
                    break;
                default:
                    m.Part(fur,s*.39f,1.65f,-.75f,.24f,.46f,.21f,-s*17,0);
                    m.Part(Ink,s*.28f,1.29f,-1.27f,.12f,.135f,.095f);
                    m.Part(Ivory,s*.28f-.025f,1.33f,-1.353f,.034f,.038f,.024f);
                    for(int i=-1;i<=1;i+=2) m.Part(Ink,s*.36f,.35f,.53f*i+.18f,.19f,.38f,.2f,joint:Joint.Leg);
                    if(boar) m.Part(Ivory,s*.36f,1.03f,-1.37f,.115f,.36f,.12f,-s*19,0);
                    if(frost) m.Part(0x30b1ff,s*.45f,1.4f,.2f,.23f,.69f,.27f,-s*25,0);
                    break;
            }
        }
    }
}
