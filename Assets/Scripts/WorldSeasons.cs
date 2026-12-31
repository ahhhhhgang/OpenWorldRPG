using UnityEngine;
using System.Collections.Generic;

public partial class WorldGame
{
    static readonly string[] Weather={"晴","雨","雾","雪"};
    readonly List<Transform> mills=new List<Transform>();
    Transform flame,petModel,mountModel,gearModel;
    float nextWildlifePose;
    bool weatherEnabled,wildlifeUnderground;
    int weather,look=-1;
    bool night;
    float stepAt;
    static void Box(Sculpture m,int rgb,float x,float y,float z,float width,float height,float depth)
        =>m.Block(rgb,x,y,z,width*.5f,height*.5f,depth*.5f);
    void BuildModel(Building b)
    {
        int t=b.type;
        var root=new GameObject(Buildings[t]).transform;
        root.position=b.point;
        Model(root,"Camp "+t,m=>{
            Box(m,0x875337,0,.09f,0,3,.18f,2.6f);
            if(t>=4&&t<=6){
                for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)
                    m.Part(t==4?0xe5b536:t==5?0x56ae59:0x91b54a,i*.53f,.32f,j*.46f,.19f,.29f,.18f);
                if(t==6){
                    m.Part(0xfff2da,0,.76f,0,.62f,.44f,.43f);
                    m.Part(0x523a3c,.52f,.91f,0,.26f,.28f,.24f);
                }
                return;
            }
            Box(m,0xf3c080,0,1,0,2.45f,2,2);
            Box(m,0x583137,0,.73f,1.04f,.76f,1.44f,.1f);
            for(int i=-1;i<=1;i+=2){
                Box(m,0x694139,i*1.12f,1,1,.18f,2,.18f);
                Box(m,0xffdf75,i*.76f,1.2f,1.04f,.39f,.56f,.14f);
            }
            m.Part(t==1?0x425374:t==2?0x167c76:t==3?0x90603d:0xc04d36,0,2.51f,0,2.1f,.83f,1.75f,0,.08f,4);
            if(t==1)Box(m,0x483441,.7f,2.9f,0,.42f,1.43f,.42f);
        });
        if(t==7){
            var mill=new GameObject("Blades").transform;
            mill.SetParent(root,false);mill.localPosition=new Vector3(0,2.64f,1.86f);
            Model(mill,"Sails",m=>{
                Box(m,0xffedc6,0,0,0,.36f,4,.1f);Box(m,0xffedc6,0,0,0,4,.36f,.1f);
                m.Part(0x74362c,0,0,.1f,.3f,.3f,.24f);
            });
            mills.Add(mill);
        }
    }
    void CreateSeason()
    {
        flame=Shape("Embers",PrimitiveType.Sphere,new Vector3(-5.9f,.71f,-4.9f),Vector3.one,new Color(1,.56f,.08f)).transform;
        CreateWildlife();
        var stream=new GameObject("Ford").transform;
        stream.position=new Vector3(7,0,7);
        Model(stream,"Creek",m=>{
            Vector3 lastLeft=default,lastRight=default;
            for(int i=0;i<=60;i++){
                float z=i*.5f;
                float w=1.32f+.12f*Mathf.Sin(z*1.9f)+.13f*Mathf.Cos(z*3.4f);
                var mid=new Vector3(1.6f*Mathf.Sin(z*.27f),.129f,z);
                var left=mid-Vector3.right*w;
                var right=mid+Vector3.right*w;
                if(i>0){
                    m.RoadBand(lastLeft,left,lastRight,right,0x68c5df);
                    m.RoadBand(lastLeft-Vector3.right*.21f,left-Vector3.right*.21f,lastLeft,left,0xb6ede6);
                    m.RoadBand(lastRight,right,lastRight+Vector3.right*.21f,right+Vector3.right*.21f,0xb6ede6);
                }
                lastLeft=left;lastRight=right;
            }
        },2);
        var bridge=new GameObject("Timber crossing").transform;
        bridge.position=stream.position;
        Model(bridge,"Timber crossing",m=>{
            for(int i=8;i<59;i++){
                float z=i*.5f;
                float x=1.6f*Mathf.Sin(z*.27f)+(i%2==0?1:-1)*(1.47f+.22f*Mathf.Sin(i));
                m.Crag(i%3==0?0x6f813e:0x858574,new Vector3(x,.07f,z),Vector3.one*(.24f+.15f*Mathf.Sin(7*i)),i);
            }
            for(int i=-5;i<=5;i++)Box(m,i%2==0?0xab6235:0xc97e46,i*.42f-.22f,.18f,12,.39f,.16f,2);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)Box(m,0x724636,i*2-.22f,.44f,12+j,.23f,.94f,.23f);
        });
        petModel=new GameObject("Pet").transform;
        Model(petModel,"Pet",m=>{
            m.Part(0xf59d35,0,.4f,0,.36f,.39f,.36f);
            for(int i=-1;i<=1;i+=2){
                m.Part(0xffdd95,.2f*i,.8f,0,.1f,.28f,.1f,i*-18);
                m.Part(0x362234,.14f*i,.47f,.32f,.045f,.07f,.05f);
            }
        });
        petModel.position=player.position-Vector3.up;
        UpdateSeason();
    }
    void UpdateSeason()
    {
        float t=J.clock;
        float dark=Mathf.SmoothStep(0,1,Mathf.Clamp01(-Mathf.Cos(t*Mathf.PI/120)*2+.5f));
        night=dark>.55f;
        bool bossFight=false;
        if(!underground)
            foreach(var e in enemies)
                if((e.boss||e.variant==4||e.variant==6)&&EnemyAvailable(e)&&
                   PlanarDistance(player.position,e.obj.transform.position)<=Stats(e).aggro){bossFight=true;break;}
        weatherEnabled=!underground && (bossFight || Claimed(6));
        weather=!weatherEnabled?0:CurrentRegion(player.position)==5?3:bossFight?1:(int)(t/55)%4;
        Shader.SetGlobalVector("_JourneySky",new Vector4(underground?0:dark,weather==2?1:0,weather==1?.17f:0,0));
        flame.gameObject.SetActive(night);
        flame.localScale=new Vector3(.34f,.6f+.14f*Mathf.Sin(t*11),.34f);
        if(t>=nextWildlifePose || underground!=wildlifeUnderground){
            nextWildlifePose=t+1f/30;
            wildlifeUnderground=underground;
            AnimateWildlife(t);
        }
        foreach(var mill in mills)mill.localRotation=Quaternion.Euler(0,0,t*37);
        petModel.gameObject.SetActive(J.pet>0);
        if(J.pet>0){
            var p=player.position-player.forward*1.7f-Vector3.up*(1-.28f*Mathf.Abs(Mathf.Sin(t*5)));
            petModel.position=Vector3.Lerp(petModel.position,p,Time.deltaTime*6);
            petModel.rotation=player.rotation;
        }
        UpdateLook();
        ranger.localRotation=Quaternion.Euler(roll>0?360*(1-roll/.27f):0,0,0);
        ranger.localPosition=Vector3.up*(-1+(J.riding?.72f:0)+(roll>0?1:0));
        if(rangerSpeed>.5f&&t>stepAt&&!J.low){
            stepAt=t+.21f;
            Vector3 p=player.position-Vector3.up*.88f;
            var root=new GameObject("Dust");
            Shape("Dust",PrimitiveType.Sphere,Vector3.zero,new Vector3(.22f,.13f,.26f),new Color(.87f,.73f,.47f),root.transform);
            root.transform.position=p;
            combatEffects.Add(new CombatEffect{obj=root,from=p,to=p+Vector3.up*.36f,duration=.4f,growth=-1});
        }
    }
    int expression;
    float lastHealth,injuredUntil;
    void FacePose()
    {
        if(health<lastHealth)injuredUntil=Time.time+.38f;
        lastHealth=health;
        int next=Time.time<injuredUntil?3:roll>0?4:killTime>5.25f?2:
            J.clock%3.81f<(health<MaxHealth()*.25f?.55f:.13f)?1:0;
        if(expression==next)return;
        expression=next;
        string name=next==0?"Ranger":"Face "+next;
        if(!modelMeshes.TryGetValue(name,out Mesh mesh)){
            var sculpt=new Sculpture();RangerFace(sculpt,next);
            mesh=sculpt.Bake(name);modelMeshes.Add(name,mesh);
        }
        ranger.GetComponent<MeshFilter>().sharedMesh=mesh;
    }
    void UpdateLook()
    {
        int head=EquippedGear(GearSlot.Head)?.item??0,body=EquippedGear(GearSlot.Chest)?.item??0;
        int key=(((head*256+body)*5+J.mount)*4+J.outfit)*32+J.element*8+data.weapon+1;
        if(key==look)return;
        look=key;
        if(gearModel!=null)Destroy(gearModel.gameObject);
        gearModel=new GameObject("Outfit").transform;gearModel.SetParent(ranger,false);
        int tint=new[]{0x218e76,0x7e47ab,0xd4432e,0x3363b3}[J.outfit];
        Model(gearModel,"Wear "+head+" "+body+" "+J.outfit,m=>{
            m.Part(tint,0,.91f,-.46f,.71f,.68f,.28f,0,.65f);
            if(head!=0){
                m.Part(0x516487,0,2.65f,-.26f,.95f,.5f,.92f);
                m.Part(Gold,0,2.76f,.56f,.16f,.28f,.13f);
            }
            if(body!=0)for(int i=-1;i<=1;i+=2)m.Part(0xe0a746,i*.58f,1.12f,0,.34f,.27f,.46f);
        });
        if(mountModel!=null)Destroy(mountModel.gameObject);
        if(J.riding){
            mountModel=new GameObject("Mount").transform;mountModel.SetParent(player,false);mountModel.localPosition=Vector3.down;
            int type=J.mount;
            Model(mountModel,"Ride "+type,m=>{
                int c=new[]{0,0x995532,0x566583,0xc38646,0x258871}[type];
                m.Part(c,0,.77f,0,.55f,.45f,1.04f);
                m.Part(c,0,1.32f,.94f,.39f,.51f,.47f);
                for(int i=-1;i<=1;i+=2){
                    for(int j=-1;j<=1;j+=2)m.Part(c,i*.34f,.39f,j*.63f,.14f,.4f,.16f);
                    m.Part(0x302037,i*.27f,1.44f,1.21f,.07f,.08f,.08f);
                    m.Part(type==3?Gold:c,i*.24f,1.79f,1,.115f,type==3?.5f:.24f,.14f,-i*21);
                    if(type==4)m.Part(0x58ba96,i*.95f,1.14f,-.2f,.33f,.94f,.64f,-i*54);
                }
            });
        }
        var filter=swordRenderer.GetComponent<MeshFilter>();
        string weaponKey="Blade "+data.weapon+" "+J.element;
        if(!modelMeshes.TryGetValue(weaponKey,out Mesh mesh)){
            var m=new Sculpture();
            m.BeginBody();RangerArm(m,-1);
            int c=new[]{0xff6828,0x68eaff,0x98f253,0xbe85ff}[J.element];
            if(data.weapon>=0){
                m.Part(0x693b2a,-.81f,.89f,.33f,.083f,.41f,.083f,29,joint:Joint.Arm);
                if(data.weapon==3){
                    for(int i=-1;i<=1;i+=2)m.Part(c,-1.05f,1+i*.47f,.33f,.08f,.58f,.08f,-i*26,joint:Joint.Arm);
                }else{
                    m.Part(Gold,-.91f,1.06f,.33f,.35f,.09f,.09f,29,joint:Joint.Arm);
                    m.Part(c,-1.28f,1.77f,.33f,data.weapon==1?.08f:data.weapon==4?.24f:.16f,data.weapon==1?1.45f:.9f,.09f,29,0,4,joint:Joint.Arm);
                    if(data.weapon==2)m.Part(0x647598,-1.57f,2.29f,.33f,.55f,.32f,.33f,29,1,6,joint:Joint.Arm);
                }
            }
            mesh=m.Bake(weaponKey);modelMeshes.Add(weaponKey,mesh);
        }
        filter.sharedMesh=mesh;
    }
    void DrawWeather()
    {
        if(!weatherEnabled||Event.current.type!=EventType.Repaint)return;
        bool rain=weather==1,snow=weather==3;
        int count=rain||snow?90:night?23:10;
        for(int i=0;i<(J.low?count/3:count);i++){
            float t=J.clock*(.75f+.5f*Mathf.Sin(i*94));
            float x=Mathf.Repeat(i*451.7f+25*Mathf.Sin(i+t),720);
            float y=Mathf.Repeat(i*137.5f+(rain?t*870:snow?t*128:40*Mathf.Cos(t+i)),1280);
            if(rain)Fill(new Rect(x,y,2,22),new Color(.64f,.86f,1,.53f));
            else Pill(new Rect(x,y,6,6),snow?Color.white:night?new Color(1,1,.36f,.64f+.35f*Mathf.Sin(t*5)):new Color(.99f,.65f,.25f,.8f));
        }
    }
}
