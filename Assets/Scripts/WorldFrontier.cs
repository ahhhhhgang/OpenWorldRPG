using UnityEngine;

public partial class WorldGame
{
    int dungeon;
    static readonly string[] DungeonNames={"随机矿洞","迷雾沼泽","熔火山口"};
    void CreateDungeon()
    {
        bool marsh=dungeon==1;
        SpawnAt(new Vector3(CaveX+8,0,7),3,marsh?EnemyKind.Hydra:EnemyKind.Inferno,true);
        var rim=new GameObject(DungeonNames[dungeon]);
        cave.Add(rim);
        rim.transform.position=new Vector3(CaveX,0,0);
        Model(rim.transform,"Rim "+dungeon,m=>{
            for(int i=0;i<44;i++){
                float a=i*2*Mathf.PI/44;
                float radius=14/Mathf.Max(Mathf.Abs(Mathf.Cos(a)),Mathf.Abs(Mathf.Sin(a)));
                float x=radius*Mathf.Cos(a),z=radius*Mathf.Sin(a);
                float h=1.3f+.75f*Mathf.Sin(i*5);
                m.Part(marsh?0x385244:0x433348,x,.36f,z,2.4f,h,2.4f,0,.38f,6);
                m.Part(marsh?0x8aaf41:0xff6734,x,h+.27f,z,1.48f,.35f,1.46f);
                float r=5+6*Mathf.Abs(Mathf.Sin(i*47));
                m.Part(marsh?0x367775:0xb33f2b,r*Mathf.Cos(a),.01f,r*Mathf.Sin(a),1.45f,.03f,.61f);
            }
        });
    }
    static void SculptDungeon(Sculpture m,EnemyKind kind)
    {
        bool fire=kind>=EnemyKind.Ember;
        bool lord=kind==EnemyKind.Inferno;
        bool hydra=kind==EnemyKind.Hydra;
        bool croc=kind==EnemyKind.Crocodile;
        bool ghost=kind==EnemyKind.Ghost;
        int hide=fire?0x632f42:ghost?0xb5d8ef:hydra?0x237260:croc?0x477345:0x79b943;
        int light=fire?0xff8225:ghost?0x5b38b2:0xffdc4b;
        if(hydra){
            m.Part(hide,0,.85f,0,1.62f,.96f,1.28f);
            for(int i=-4;i<=4;i++){
                float x=i*.54f,neck=3.82f-.48f*(i%2==0?0:1)-Mathf.Abs(i)*.23f,z=i%2==0?0:-.75f;
                m.Part(hide,x*.56f,(neck+1)*.5f,z,.25f,(neck-.4f)*.58f,.28f,-i*6);
                m.Part(0x58a656,x,neck,z,.43f,.43f,.64f);
                for(int j=-1;j<=1;j+=2)m.Part(light,x+j*.22f,neck+.1f,z-.5f,.095f,.11f,.08f);
                m.Part(0xe34655,x,neck-.16f,z-.64f,.045f,.065f,.37f);
            }
            return;
        }
        float s=lord?1.88f:1;
        float y=ghost?1.54f:croc?.56f:1;
        m.Part(hide,0,y*s,0,.81f*s,.83f*s,croc?1.44f:.71f*s,0,.73f);
        if(croc)m.Part(hide,0,.49f,-1.14f,.68f,.34f,.94f);
        m.Part(light,0,(y-.22f)*s,-.56f*s,.5f*s,.38f*s,.2f*s);
        for(int j=-1;j<=1;j+=2){
            if(!ghost){
                m.Part(hide,j*.61f*s,.3f*s,0,.34f*s,.32f*s,.46f*s);
                m.Part(hide,j*.83f*s,y*s,0,.28f*s,.5f*s,.33f*s,j*24);
            }
            if(fire){
                m.Part(light,j*.45f*s,1.8f*s,0,.23f*s,.69f*s,.28f*s,-j*22,0);
                m.Part(0xffcb44,j*.84f*s,y*s,-.3f*s,.16f*s,.22f*s,.1f*s);
            }
            m.Part(light,j*.34f*s,(y+.32f)*s,-.55f*s,.2f*s,.2f*s,.18f*s);
            m.Part(0x281b38,j*.34f*s,(y+.32f)*s,-.71f*s,.08f*s,.13f*s,.06f*s);
        }
    }

    readonly Transform[] critters=new Transform[16];
    readonly Transform[] lanterns=new Transform[4];
    void CreateWildlife()
    {
        for(int i=0;i<critters.Length;i++){
            int type=i%4;
            var root=critters[i]=new GameObject("Wildlife").transform;
            Model(root,"Critter "+type,m=>{
                if(type<2){
                    for(int j=-1;j<=1;j+=2){
                        m.Part(type==0?0xff9376:0x355078,j*.17f,0,0,.19f,.05f,.18f,j*22);
                        m.Part(type==0?0xffdb5b:0xe5f6fe,j*.12f,0,-.14f,.12f,.05f,.1f);
                    }
                    m.Part(0x433349,0,0,0,.049f,.06f,.18f);
                }else{
                    int c=type==2?0xffefd6:0xbf582d;
                    m.Part(c,0,.25f,0,.22f,.23f,.31f);
                    m.Part(c,0,.45f,.19f,.21f,.2f,.2f);
                    for(int j=-1;j<=1;j+=2){
                        m.Part(c,j*.1f,.65f,.19f,.065f,type==2?.24f:.11f,.07f,-j*15);
                        m.Part(0x22162a,j*.1f,.47f,.35f,.04f,.04f,.04f);
                    }
                    m.Part(c,0,.37f,-.31f,.17f,type==2?.11f:.39f,.14f);
                }
            });
        }
        for(int i=0;i<4;i++){
            var p=new Vector3(-7+i*6,0,-7);
            var root=new GameObject("Lantern").transform;
            root.position=p;
            Model(root,"Lantern",m=>{
                Box(m,0x72382a,0,1,0,.14f,2,.14f);
                Box(m,0x42304b,0,2.46f,0,.68f,.16f,.68f);
                Box(m,0xe7a755,0,2.13f,0,.45f,.55f,.45f);
            });
            lanterns[i]=Shape("Glow",PrimitiveType.Sphere,p+Vector3.up*2.13f,Vector3.one*.68f,new Color(1,.92f,.33f)).transform;
        }
    }
    void AnimateWildlife(float t)
    {
        foreach(var light in lanterns)light.gameObject.SetActive(night);
        for(int i=0;i<critters.Length;i++){
            var actor=critters[i];
            bool visible=!underground&&!night&&(!J.low||i<4);
            actor.gameObject.SetActive(visible);
            if(!visible)continue;
            int type=i%4;
            float a=t*(type==1?.68f:.36f)+i*43;
            float r=type==1?8:2.4f;
            float h=type==1?5.3f:type==0?1.1f+.32f*Mathf.Sin(6*a):.23f*Mathf.Abs(Mathf.Sin(14*a));
            var p=new Vector3(Mathf.Floor((player.position.x+12)/24)*24+(i%4-1.5f)*5+r*Mathf.Cos(a),
                h,Mathf.Floor((player.position.z+12)/24)*24+(i/4-1.5f)*5+r*Mathf.Sin(a));
            if(type>=2&&!CanWalk(p)){actor.gameObject.SetActive(false);continue;}
            actor.position=p;
            actor.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,type<2?Mathf.Sin(t*12)*28:0);
        }
    }
}
