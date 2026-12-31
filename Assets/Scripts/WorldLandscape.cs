using UnityEngine;

public partial class WorldGame
{
    void DressContinent()
    {
        var random=new System.Random(700);
        for(int x=-264;x<=264;x+=16)
        for(int z=-264;z<=264;z+=16)
        {
            Vector3 center=new Vector3(x,0,z);
            int region=SurfaceRegion(center);
            if(region<0 || region==7) continue;
            var tile=new GameObject("Ground cover").transform;
            tile.position=center;
            GroupScenery(tile,center);
            bool nearLake=region==0 && InLake(tile.position,18);
            bool roadside=RoadTile(tile.position) || center.sqrMagnitude>224*224 ||
                SurfaceRegion(center+Vector3.right*12)!=region || SurfaceRegion(center-Vector3.right*12)!=region ||
                SurfaceRegion(center+Vector3.forward*12)!=region || SurfaceRegion(center-Vector3.forward*12)!=region;
            string pattern=roadside?"Roadside "+region+" "+x+" "+z:nearLake?"Bank "+x+" "+z:"Meadow "+region+"-"+random.Next(4);
            Model(tile,pattern,m=>{
                bool sand=region==6 || region==2;
                for(int i=0;i<146;i++)
                {
                    float u=(float)random.NextDouble()*15-7.5f;
                    float v=(float)random.NextDouble()*15-7.5f;
                    Vector3 sample=center+new Vector3(u,0,v);
                    if(roadside && (OnRoad(sample) || SurfaceRegion(sample)!=region)) continue;
                    if(nearLake && InLake(sample,1.1f)) continue;
                    if(sample.z>=7 && sample.z<38 && Mathf.Abs(sample.x-7-1.6f*Mathf.Sin((sample.z-7)*.27f))<1.78f)continue;
                    float a=(float)random.NextDouble()*6.28f;
                    float h=.09f+.21f*(float)random.NextDouble();
                    var foot=new Vector3(u,-.056f,v);
                    int color=sand?0xc3a76a:region==5?0x9bb4c5:i%3==0?0x8eae45:0x5c903b;
                    for(int j=0;j<4;j++){
                        var d=new Vector3(Mathf.Sin(a+j*2.4f),0,Mathf.Cos(a+j*2.4f));
                        m.Blade(foot+d*.07f,foot+d*h+Vector3.up*(h+.04f*j),Vector3.Cross(d,Vector3.up)*.052f,color);
                    }
                    if(!sand && i%10==0)
                        for(int j=0;j<3;j++)
                            m.Crag(i%2==0?0xffcc53:0xf9f2d5,foot+new Vector3(j*.117f,h+.07f,.09f*Mathf.Sin(j*7)),Vector3.one*.061f,j);
                }
            },6);
        }
    }
}
