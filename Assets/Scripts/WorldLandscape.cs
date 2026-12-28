using UnityEngine;

public partial class WorldGame
{
    void ResourceModel(Transform root,string type,Vector3 position)
    {
        int region=SurfaceRegion(position);
        int variant=Mathf.Abs(Mathf.RoundToInt(position.x*7+position.z*3))%3;
        string key=type=="木材"?type+region+"-"+variant:type;
        Model(root,key,m=>{
            if(type!="鱼") m.Part(0x466438,0,.056f,0,.58f,.025f,.52f,0,1,10);
            if(type=="木材")
            {
                m.Part(0x754632,0,1,0,.33f,1.3f,.34f,0,.68f);
                if(region==5 || region==1 || variant==0)
                {
                    for(int i=0;i<3;i++)
                    {
                        float width=1.35f-.24f*i;
                        m.Part(i==0?0x125952:i==1?0x168560:0x50b960,0,1.78f+i*.76f,0,width,1.18f,width,0,0,9);
                        if(region==5) m.Part(0xf5ffff,0,2.12f+i*.76f,0,width*.79f,.94f,width*.79f,0,0,9);
                    }
                }
                else if(region==6 || region==7 || region==2)
                {
                    for(int i=0;i<7;i++)
                    {
                        float angle=i*Mathf.PI*2/7;
                        float x=Mathf.Cos(angle),z=Mathf.Sin(angle);
                        m.Part(i%2==0?0x38ad70:0x85c84c,x*.65f,2.15f,z*.65f,.32f,1.1f,.35f,-x*78,0,5,z*78);
                    }
                }
                else
                {
                    bool autumn=region==4 || variant==2;
                    m.Part(autumn?0xc8502c:0x208452,0,1.79f,0,1.22f,1.15f,1.19f,0,.83f,9);
                    m.Part(autumn?0xf48327:0x50af43,-.48f,2.38f,.17f,.96f,1.14f,.91f);
                    m.Part(autumn?0xffb832:0x8dd642,.42f,2.59f,-.14f,.92f,1.16f,.93f);
                }
            }
            else if(IsOre(type))
            {
                m.Part(0x69798e,0,.43f,0,.84f,.68f,.74f,17,.72f);
                m.Part(0x9eadbe,.53f,.24f,.32f,.4f,.39f,.43f);
                int gem=type=="铜矿"?0xff8543:type=="铁矿"?0x71e5ff:0xc6ced7;
                for(int i=-1;i<=1;i++) m.Part(gem,.28f*i,.95f-.19f*Mathf.Abs(i),-.17f,.19f,.59f,.21f,-i*32,.7f,5);
            }
            else if(type=="鱼")
            {
                m.Part(0x21c9e6,0,.32f,0,.52f,.28f,.25f);
                m.Part(0xff9753,-.45f,.32f,0,.23f,.26f,.15f,90,0);
                m.Part(Ink,.27f,.45f,-.12f,.06f,.07f,.07f);
            }
            else
            {
                for(int i=-2;i<=2;i++) m.Part(i%2==0?0x229957:0x98dc42,i*.14f,.35f,0,.15f,.54f,.23f,-i*29,0,5,i*18);
                m.Part(0xff496c,.13f,.76f,0,.18f,.21f,.16f);
                m.Part(0xff92ba,-.17f,.64f,-.13f,.14f,.16f,.14f);
            }
        });
    }

    void DressContinent()
    {
        var random=new System.Random(700);
        for(int x=-200;x<=200;x+=16)
        for(int z=-200;z<=200;z+=16)
        {
            Vector3 center=new Vector3(x,0,z);
            int region=SurfaceRegion(center);
            if(region<0 || region==7) continue;
            var tile=new GameObject("Ground cover").transform;
            tile.position=center;
            bool nearLake=region==0 && InLake(tile.position,18);
            bool roadside=RoadTile(tile.position) || center.sqrMagnitude>160*160 ||
                SurfaceRegion(center+Vector3.right*12)!=region || SurfaceRegion(center-Vector3.right*12)!=region ||
                SurfaceRegion(center+Vector3.forward*12)!=region || SurfaceRegion(center-Vector3.forward*12)!=region;
            string pattern=roadside?"Roadside "+region+" "+x+" "+z:nearLake?"Bank "+x+" "+z:"Meadow "+region+"-"+random.Next(4);
            Model(tile,pattern,m=>{
                bool sand=region==6 || region==2;
                int grass=region==5?0xb8d7ed:sand?0xffda81:region==1?0x388954:0x80bd4b;
                for(int i=0;i<(roadside?26:48);i++)
                {
                    float u=(float)random.NextDouble()*15-7.5f;
                    float v=(float)random.NextDouble()*15-7.5f;
                    Vector3 sample=center+new Vector3(u,0,v);
                    if(roadside && (OnRoad(sample) || SurfaceRegion(sample)!=region)) continue;
                    if(nearLake && InLake(tile.position+new Vector3(u,0,v),1.1f)) continue;
                    m.Disc(new Vector3(u,.014f,v),new Vector2(.27f+random.Next(10)*.1f,.42f),14,(1,grass));
                    if(i%2==0) continue;
                    for(int j=-1;j<=1;j++)
                        m.Part(grass,u+.09f*j,.12f,v,.064f,.22f,.07f,-j*32,0,4);
                    if(i%5==1)
                    {
                        int petals=sand?0xd19761:region==1?0xaba4ff:i%3==0?Ivory:0xff98ae;
                        for(int j=0;j<5;j++)
                        {
                            float angle=j*Mathf.PI*.4f;
                            m.Part(petals,u+.11f*Mathf.Cos(angle),.27f,v+.11f*Mathf.Sin(angle),.1f,.07f,.1f,0,.75f,4);
                        }
                        m.Part(Gold,u,.31f,v,.085f,.07f,.085f);
                    }
                }
            });
        }
    }
}
