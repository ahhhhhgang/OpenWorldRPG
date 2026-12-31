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
            // The outline pass reads alpha as ink coverage on articulated models.
            if(small && weights!=null)color.a=0;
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
            => TerrainDisc(center,radius,segments,false,bands);

        public void TerrainDisc(Vector3 center,Vector2 radius,int segments,bool shoreline,params (float radius,int rgb)[] bands)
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
                    if(shoreline)
                        offset*=1+.045f*Mathf.Sin(angle*5)+.028f*Mathf.Cos(angle*9)+.016f*Mathf.Cos(angle*17);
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

        // Three asymmetric rings keep rock and foliage silhouettes irregular at low cost.
        public void Crag(int rgb,Vector3 p,Vector3 size,float seed,float peak=.52f)
        {
            var tint=Tint(rgb);
            const int sides=8;
            int start=vertices.Count;
            for(int row=0;row<3;row++)
            for(int j=0;j<sides;j++){
                float a=j*Mathf.PI/4+seed+row*.19f;
                float w=(row==0?.74f:row==1?1:peak)*(.92f+.13f*Mathf.Sin(j*17+seed*8+row));
                float h=(row==0?-.76f:row==1?-.08f:.64f)+.14f*Mathf.Cos(j*9+seed+row);
                vertices.Add(p+Vector3.Scale(size,new Vector3(Mathf.Sin(a)*w,h,Mathf.Cos(a)*w)));
                colors.Add(tint);
                int k=start+row*sides+j,b=start+row*sides+(j+1)%sides;
                if(row>0){Triangle(k-sides,b-sides,k);Triangle(b-sides,b,k);}
            }
            int top=vertices.Count;
            vertices.Add(p+Vector3.Scale(size,new Vector3(.14f,1,-.08f)));colors.Add(tint);
            vertices.Add(p-Vector3.up*size.y);colors.Add(tint);
            for(int j=0;j<sides;j++){
                int a=start+j,b=start+(j+1)%sides;
                Triangle(a+16,b+16,top);
                Triangle(b,a,top+1);
            }
        }

        public void Blade(Vector3 basePoint,Vector3 tip,Vector3 width,int rgb)
        {
            Face(basePoint-width,basePoint+width,tip,Tint(rgb));
            Face(basePoint+width,basePoint-width,tip,Tint(rgb));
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

        public void Paver(Vector3 center,Vector3 side,Vector3 along,int color,float seed)
        {
            // A hand-cut stone with a narrow brown border and a sunlit bevel.
            int start=vertices.Count;
            vertices.Add(center);
            colors.Add(Tint(color));
            for(int ring=0;ring<3;ring++){
                float scale=ring==0?.77f:ring==1?.865f:1;
                for(int i=0;i<12;i++){
                    float a=i*Mathf.PI/6+.26f;
                    float x=Mathf.Cos(a),z=Mathf.Sin(a);
                    float w=scale*(1+.05f*Mathf.Sin(i*17+seed))/Mathf.Sqrt(Mathf.Sqrt(x*x*x*x+z*z*z*z));
                    vertices.Add(center+(x*side+z*along)*w);
                    colors.Add(Tint(ring==0?color:ring==1?0xd5bc92:0x886647));
                    int k=start+1+ring*12+i,b=start+1+ring*12+(i+1)%12;
                    if(ring==0)Triangle(start,b,k);
                    else {Triangle(k-12,b,k);Triangle(k-12,b-12,b);}
                }
            }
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
            if(surface>=4)mesh.UploadMeshData(true);
            modelMeshes.Add(key,mesh);
        }
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=root.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=(surface==4 || mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))?actorMaterial:surface>0?groundMaterial:visuals.material;
        colorBlock.Clear();
        colorBlock.SetColor("_Color",Color.white);
        colorBlock.SetFloat("_TintVertices",1);
        colorBlock.SetFloat("_Surface",surface);
        renderer.SetPropertyBlock(colorBlock);
        colorBlock.Clear();
    }

    const int Ink=0x24243f, Gold=0xffba45, Ivory=0xfff1c7, Jade=0x23d6bb;
    static void Ranger(Sculpture m)=>RangerFace(m,0);
    static void RangerFace(Sculpture m,int face)
    {
        m.Disc(Vector3.up*.07f,new Vector2(.83f,.67f),32,(.52f,0x293539),(1,0x476044));
        m.BeginBody();
        // Cloak, scarf tails, stitched tunic and belt.
        m.Part(0x123f54,0,.84f,-.31f,.61f,.64f,.31f,0,.46f,8,-19);
        m.Part(0x137d79,0,.88f,0,.45f,.56f,.35f,0,.72f);
        m.Part(0x653426,0,.73f,0,.49f,.11f,.39f,0,1);
        m.Part(Gold,0,.75f,.38f,.13f,.1f,.05f,0,1,4);
        m.Part(0x9e4c27,.42f,.69f,.23f,.18f,.19f,.13f,-8,.92f);
        m.Part(0xcf8044,.43f,.8f,.28f,.18f,.085f,.12f);
        m.Part(0xa91535,0,1.26f,0,.62f,.23f,.5f);
        m.Part(0xff5341,.02f,1.31f,.1f,.61f,.17f,.49f,9,.88f);
        m.Part(0xe62636,.82f,1.19f,-.48f,.18f,.78f,.08f,-74,.62f,6,-15);
        m.Part(0xff5837,1.34f,1.39f,-.57f,.17f,.48f,.075f,-49,0);
        m.Part(0xbc1633,.92f,1.09f,-.46f,.14f,.61f,.08f,-95,0);

        // Tip the face towards the isometric camera; the hood folds behind it.
        void Head(int color,float x,float y,float z,float w,float h,float d,float angle=0,float taper=.8f)
        {
            var p=Quaternion.Euler(-29,0,0)*new Vector3(x,y,z)+Vector3.up*1.96f;
            m.Part(color,p.x*1.205f,p.y+.075f,p.z*1.065f,w*1.205f,h*1.10f,d*1.065f,angle,taper,9,-29);
        }
        Head(0x17627a,0,.04f,-.17f,.767f,.78f,.74f);
        Head(0x25afa0,-.16f,.34f,-.36f,.65f,.68f,.55f,22,.46f);
        Head(0x075468,-.43f,.57f,-.58f,.32f,.66f,.31f,54,0);
        Head(0xfdbb49,0,.10f,.29f,.72f,.685f,.38f);
        Head(0x332039,0,.04f,.36f,.68f,.675f,.403f);
        Head(0xffb784,0,-.07f,.54f,.55f,.49f,.341f);
        Head(0xffdeb9,0,-.08f,.59f,.52f,.44f,.312f);
        if(face==2||face==4)Head(0x86344a,0,-.269f,.879f,.102f,.068f,.026f);
        Head(0x34202c,-.32f,.31f,.69f,.168f,.39f,.172f,-34);
        Head(0x512733,.06f,.39f,.73f,.153f,.346f,.144f,-35);
        Head(0x382032,.34f,.34f,.69f,.142f,.33f,.15f,36);
        Head(0x30afa1,0,.63f,.35f,.62f,.21f,.27f,0,.52f);
        Head(Gold,.49f,.56f,.53f,.13f,.15f,.09f);
        Head(0xf04a2a,.69f,.8f,.32f,.15f,.5f,.10f,-34,0);
        Head(0xffb63c,.835f,.68f,.33f,.115f,.34f,.085f,-56,0);
        for(int side=-1;side<=1;side+=2)
        {
            if(face==1||face==2||face==3)
                Head(Ink,side*.214f,-.072f,.885f,.128f,.028f,.05f,side*(face==2?15:face==3?-18:0));
            else{
                Head(0x392636,side*.211f,-.068f,.868f,.066f,.14f,.051f);
            }
            Head(0xff9684,side*.349f,-.18f,.813f,.081f,.037f,.025f);
            Head(0x34202c,side*.51f,.04f,.544f,.101f,.35f,.132f,side*12);
            m.Part(Ink,side*.22f,.421f,.03f,.18f,.37f,.18f,joint:Joint.Leg);
            m.Part(0x60322b,side*.239f,.206f,.114f,.209f,.22f,.292f,joint:Joint.Leg);
            m.Part(0xbd6938,side*.239f,.342f,.105f,.215f,.092f,.218f,joint:Joint.Leg);

        }
    }

    static void RangerArm(Sculpture m,int side)
    {
        m.Part(0xffdb9c,side*.53f,1.035f,.05f,.164f,.29f,.182f,side*19,joint:Joint.Arm);
        m.Part(0x803824,side*.645f,.842f,.19f,.17f,.219f,.17f,side*18,joint:Joint.Arm);
        m.Part(Gold,side*.614f,.95f,.17f,.176f,.058f,.174f,side*18,joint:Joint.Arm);
    }

    static void FreeArm(Sculpture m)
    {
        m.BeginBody();
        RangerArm(m,1);
    }

    static void SwordArm(Sculpture m)
    {
        m.BeginBody();
        RangerArm(m,-1);
        m.Part(0x60312a,-.81f,.89f,.33f,.067f,.37f,.067f,29,joint:Joint.Arm);
        m.Part(Gold,-.901f,1.058f,.33f,.348f,.088f,.091f,29,joint:Joint.Arm);
        m.Part(0xbadfee,-1.279f,1.77f,.33f,.175f,.902f,.086f,29,0,4,joint:Joint.Arm);
        m.Part(0xf7ffff,-1.324f,1.75f,.387f,.069f,.82f,.037f,29,0,4,joint:Joint.Arm);
        m.Part(Jade,-.901f,1.058f,.415f,.108f,.115f,.073f,joint:Joint.Arm);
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
        if(kind>=EnemyKind.Frog){SculptDungeon(m,kind);return;}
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
                m.Part(0x0d8659,-.22f,1.34f,0,.213f,.449f,.11f,57,0);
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
                m.Part(0x60354b,0,2.066f,0,.61f,.171f,.55f,11,.86f);
                m.Part(0xe63544,.57f,2.14f,.188f,.121f,.477f,.09f,-66,0);
                m.Part(Gold,0,2.145f,-.495f,.109f,.128f,.084f);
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
                m.Part(fur,0,.78f,.19f,boar?.786f:.62f,boar?.84f:.73f,.94f,0,.89f);
                if(boar)
                    for(int k=0;k<4;k++)
                        m.Part(0x432036,0,1.69f-k*.085f,-.77f+k*.344f,.219f,.44f,.24f,0,0,6,32);
                m.Part(boar?0x612e36:Ivory,0,.96f,-.4f,.71f,.83f,.57f);
                m.Part(fur,0,1.15f,-.83f,.61f,.66f,.56f,0,.84f);
                if(boar)
                {
                    m.Part(0xe57671,0,1.14f,-1.408f,.365f,.266f,.232f,0,1,8,25);
                    for(int side=-1;side<=1;side+=2)
                        m.Part(0x552237,side*.127f,1.229f,-1.606f,.07f,.089f,.05f);
                }
                else
                {
                    m.Part(Ivory,0,1.04f,-1.28f,.36f,.29f,.36f);
                    m.Part(Ink,0,1.18f,-1.56f,.16f,.11f,.1f);
                    m.Part(fur,0,1.09f,1.09f,.26f,.7f,.29f,0,0,6,43,joint:Joint.Tail);
                    m.Part(Ivory,0,1.45f,1.468f,.127f,.302f,.156f,0,0,6,43,joint:Joint.Tail);
                }
                break;
        }
        foreach(int s in new[]{-1,1})
        {
            switch(kind)
            {
                case EnemyKind.Slime:
                    m.Part(Ink,s*.25f,.79f,-.61f,.119f,.18f,.091f,0,.97f);
                    m.Part(Ivory,s*.25f-.02f,.84f,-.7f,.039f,.046f,.019f);
                    m.Part(0xff917c,s*.42f,.56f,-.5f,.11f,.05f,.08f);
                    break;
                case EnemyKind.Guardian:
                    m.Part(0x546987,s*.63f,.5f,0,.56f,.59f,.64f,joint:Joint.Leg);
                    m.Part(0x647b98,s*1.31f,2.1f,0,.72f,.7f,.78f);
                    m.Part(Gold,s*1.41f,2.62f,0,.59f,.19f,.63f);
                    m.Part(0x274877,s*1.41f,2.72f,0,.47f,.20f,.49f);
                    m.Part(Jade,s*1.52f,2.972f,0,.228f,.53f,.226f,-s*26,0);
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
                    m.Part(fur,s*.39f,1.65f,-.75f,.26f,boar?.35f:.53f,.21f,-s*19,0);
                    m.Part(0xda716b,s*.414f,1.66f,-.865f,.14f,.32f,.09f,-s*19,0);
                    m.Part(boar?0x632d38:Ink,s*.29f,1.443f,-1.241f,.226f,.067f,.093f,s*22);
                    for(int k=0;k<3;k++)
                    {
                        int mane=boar?0x642431:frost?0xbdefff:0x41436a;
                        m.Part(mane,s*.41f,1.47f-k*.115f,-.45f+k*.394f,.246f,.515f,.204f,-s*28,0,6,42);
                        m.Part(boar?0xab4836:Ivory,s*.52f,1.096f-k*.15f,-.91f+k*.12f,.154f,.341f,.19f,-s*62,0,6,30);
                    }
                    if(!boar) m.Part(Ivory,s*.159f,.871f,-1.506f,.059f,.168f,.046f,178,0);
                    m.Part(Ink,s*.28f,1.29f,-1.27f,.137f,.153f,.106f);
                    m.Part(0xff9798,s*.43f,1.15f,-1.206f,.103f,.054f,.044f);
                    m.Part(Ivory,s*.28f-.025f,1.33f,-1.368f,.047f,.052f,.027f);
                    for(int i=-1;i<=1;i+=2) m.Part(Ink,s*.36f,.35f,.53f*i+.18f,.19f,.38f,.2f,joint:Joint.Leg);
                    if(boar) m.Part(Ivory,s*.447f,1.23f,-1.40f,.137f,.491f,.149f,-s*22,0,6,-14);
                    if(frost) m.Part(0x30b1ff,s*.45f,1.4f,.2f,.23f,.69f,.27f,-s*25,0);
                    break;
            }
        }
    }
}
