using UnityEngine;

public partial class WorldGame
{
    // One metre cells are shared by map sampling, foliage and resource placement.
    readonly bool[,] roadCells=new bool[Span,Span];

    bool OnRoad(Vector3 p)
    {
        int x=Mathf.RoundToInt(p.x)+Extent,z=Mathf.RoundToInt(p.z)+Extent;
        return x>=0 && x<Span && z>=0 && z<Span && roadCells[x,z];
    }

    bool RoadTile(Vector3 center)
    {
        for(int x=-8;x<=8;x++)
        for(int z=-8;z<=8;z++)
            if(OnRoad(center+new Vector3(x,0,z))) return true;
        return false;
    }

    void BuildRoads()
    {
        int index=0;
        void Road(Vector3 from,Vector3 to,float bend)
        {
            string key="Trail "+index;
            float height=.041f+.004f*index++;
            Vector3 side=Vector3.Cross(Vector3.up,(to-from).normalized);
            int steps=Mathf.CeilToInt(Vector3.Distance(from,to));
            var points=new Vector3[steps+1];
            for(int i=0;i<=steps;i++)
            {
                float t=(float)i/steps;
                Vector3 p=Vector3.Lerp(from,to,t)+Vector3.up*height+
                    side*(bend*Mathf.Sin(t*2*Mathf.PI)*Mathf.Sin(t*Mathf.PI));
                points[i]=p;
                for(int x=Mathf.FloorToInt(p.x)-2;x<=p.x+2;x++)
                for(int z=Mathf.FloorToInt(p.z)-2;z<=p.z+2;z++)
                    if((x-p.x)*(x-p.x)+(z-p.z)*(z-p.z)<3.3f) roadCells[x+Extent,z+Extent]=true;
            }
            Model(new GameObject(key).transform,key,m=>{
                Vector3[] last=new Vector3[4],next=new Vector3[4];
                for(int i=0;i<=steps;i++)
                {
                    Vector3 p=points[i];
                    float width=1.04f+.21f*Mathf.Sin(i*1.26f)+.18f*Mathf.Cos(i*2.47f);
                    next[0]=p-side*width;
                    next[1]=p-side*(width-.08f);
                    next[2]=p+side*(width-.08f);
                    next[3]=p+side*width;
                    if(i>0)
                        for(int j=0;j<3;j++)
                            m.RoadBand(last[j],next[j],last[j+1],next[j+1],j==1?0xedca8e:0xd1af78);
                    if(i%2==1)
                    {
                        Vector3 stone=p+side*(.85f*Mathf.Cos(i*2.4f))+Vector3.up*.008f;
                        m.Disc(stone,new Vector2(.17f,.105f),7,(1,0xf7b967));
                        m.Disc(stone+side*.26f+Vector3.forward*.18f,new Vector2(.09f,.07f),6,(1,0xffe197));
                    }
                    var swap=last;last=next;next=swap;
                }
            },surface:1);
        }
        Road(RegionCenters[4],RegionCenters[0],5);
        Road(RegionCenters[0],RegionCenters[1],-5);
        Road(RegionCenters[0],RegionCenters[2],-5);
        Road(RegionCenters[0],RegionCenters[6],4);
        Road(RegionCenters[1],RegionCenters[5],6);
        Road(RegionCenters[2],RegionCenters[5],-5);
        Road(RegionCenters[4],new Vector3(-161,0,14),7);
        Road(RegionCenters[6],new Vector3(16,0,-157),-6);
        Road(RegionCenters[1],new Vector3(158,0,-14),8);
        Road(RegionCenters[2],new Vector3(-12,0,156),-7);
        Road(new Vector3(-161,0,14),new Vector3(-224,0,22),-6);
        Road(new Vector3(16,0,-157),new Vector3(24,0,-224),7);
        Road(new Vector3(158,0,-14),new Vector3(224,0,-17),-7);
        Road(new Vector3(-12,0,156),new Vector3(-18,0,222),6);
        Road(new Vector3(0,0,-8),new Vector3(-10,0,-10),1);
    }
}
