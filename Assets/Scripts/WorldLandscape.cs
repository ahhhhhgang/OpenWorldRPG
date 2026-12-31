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
            Paint(tile,pattern,forestPaint,b=>{
                bool sand=region==6 || region==2;
                for(int i=0;i<61;i++)
                {
                    float u=(float)random.NextDouble()*15-7.5f;
                    float v=(float)random.NextDouble()*15-7.5f;
                    Vector3 sample=center+new Vector3(u,0,v);
                    if(roadside && (OnRoad(sample) || SurfaceRegion(sample)!=region)) continue;
                    if(nearLake && InLake(sample,1.1f)) continue;
                    int sprite=sand?14:region==5?15:i%9==0?15:i%4==0?12:13;
                    float size=.38f+(float)random.NextDouble()*(sprite==13?.55f:1.02f);
                    b.Stamp(new Vector3(u,.018f,v),PropUV(sprite),size,size*.67f,i%2==0);
                }
            });
        }
    }
}
