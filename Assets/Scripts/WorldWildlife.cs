using UnityEngine;

public partial class WorldGame
{
    static void SculptCoffer(Sculpture m,bool royal)
    {
        int wood=royal?0x583589:0xa44b28;
        int lid=royal?0x9957d4:0xdd6931;
        int trim=royal?0xffdf77:Gold;
        m.Part(0x384637,0,.07f,0,1.15f,.02f,.86f,0,1,12);
        m.Block(0x472637,0,.45f,0,.87f,.4f,.55f);
        for(int i=0;i<3;i++) m.Block(wood,0,.25f+.21f*i,0,.88f,.095f,.565f);
        m.Block(trim,0,.82f,0,.93f,.062f,.6f);
        for(int i=0;i<3;i++)
        {
            float depth=.56f-.095f*i;
            m.Block(lid,0,.95f+i*.13f,0,.86f,.07f,depth);
            foreach(int s in new[]{-1,1}) m.Block(trim,.62f*s,.95f+i*.13f,0,.097f,.08f,depth+.025f);
        }
        foreach(int s in new[]{-1,1})
        {
            m.Block(trim,.62f*s,.46f,0,.092f,.37f,.59f);
            m.Block(trim,.72f*s,.16f,0,.19f,.1f,.6f);
            if(royal) m.Part(trim,.59f*s,1.36f,0,.15f,.36f,.18f,-s*26,0,5);
        }
        m.Block(Ink,0,.81f,-.62f,.23f,.22f,.07f);
        m.Block(trim,0,.81f,-.7f,.18f,.17f,.03f);
        m.Part(royal?0xff4085:Jade,0,.81f,-.75f,.14f,.16f,.08f,0,.6f,4);
    }

    static void SculptAltar(Sculpture m,int crystal)
    {
        m.Ring(0x354359,6,.55f,.115f);
        m.Ring(Gold,5.91f,.075f,.129f);
        m.Ring(crystal,5.56f,.065f,.13f);
        m.Ring(crystal,2.15f,.07f,.119f);
        for(int i=0;i<12;i++)
        {
            float angle=i*Mathf.PI/6;
            float x=Mathf.Cos(angle),z=Mathf.Sin(angle);
            m.Part(Gold,5.73f*x,.165f,5.73f*z,.26f,.045f,.26f,0,.8f,4);
            if(i%3!=0) continue;
            m.Part(0x354359,6.4f*x,.35f,6.4f*z,.63f,.52f,.63f,0,.78f,6);
            m.Part(Gold,6.4f*x,.69f,6.4f*z,.47f,.11f,.47f,0,.95f,6);
            m.Part(crystal,6.4f*x,1.45f,6.4f*z,.31f,.63f,.31f,0,.55f,5);
        }
    }

    static bool SculptWildlife(Sculpture m,EnemyKind kind)
    {
        switch(kind)
        {
            case EnemyKind.Sprout:
                m.Part(0xffdfa1,0,.64f,0,.51f,.66f,.43f,0,.73f);
                m.Part(Ivory,0,1.05f,0,1.01f,.18f,.95f,0,.9f,10);
                m.Part(0xfa4c3b,0,1.34f,0,.96f,.69f,.9f,0,.67f,10);
                m.Part(Ivory,0,1.98f,-.13f,.24f,.09f,.21f);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Part(Ink,s*.19f,.7f,-.37f,.065f,.11f,.07f);
                    m.Part(0x744238,s*.26f,.18f,-.08f,.2f,.19f,.26f,joint:Joint.Leg);
                    m.Part(0x59bc4a,s*.59f,.62f,0,.19f,.44f,.17f,-s*57,0,joint:Joint.Arm);
                    m.Part(Ivory,s*.39f,1.54f,-.675f,.16f,.13f,.1f);
                    m.Part(0xffb654,s*.73f,1.53f,.29f,.14f,.11f,.14f);
                }
                return true;
            case EnemyKind.Moth:
                m.Part(0x513776,0,1.02f,0,.23f,.55f,.24f);
                m.Part(0xffeb9c,0,1.43f,-.09f,.32f,.31f,.3f);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Part(0x6a45b2,s*.69f,1.51f,.03f,.46f,.98f,.13f,-s*48,.47f,6,joint:Joint.Wing);
                    m.Part(0xc593ff,s*.73f,1.5f,-.09f,.35f,.79f,.1f,-s*48,.5f,6,joint:Joint.Wing);
                    m.Part(Jade,s*.92f,1.67f,-.17f,.19f,.23f,.065f,joint:Joint.Wing);
                    m.Part(0x5463ba,s*.56f,.92f,.08f,.29f,.77f,.13f,s*51,.7f,joint:Joint.Wing);
                    m.Part(Gold,s*.71f,.8f,-.02f,.14f,.13f,.08f,joint:Joint.Wing);
                    m.Part(Ink,s*.14f,1.47f,-.34f,.07f,.1f,.05f);
                    m.Part(Gold,s*.2f,1.76f,0,.045f,.29f,.05f,-s*28);
                }
                return true;
            case EnemyKind.Armadillo:
                m.Part(0x944233,0,.67f,0,.78f,.74f,1.14f);
                for(int i=-1;i<=1;i++)
                {
                    m.Part(0x434263,0,.97f,i*.49f,.86f,.69f,.47f,0,.84f);
                    m.Part(0xff8d39,0,1.51f,i*.49f,.22f,.51f,.21f,0,0,5,20);
                }
                m.Part(0xf1a354,0,.65f,-1,.53f,.45f,.54f);
                m.Part(Ink,0,.58f,-1.46f,.16f,.11f,.12f);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Part(Ink,s*.26f,.77f,-1.31f,.08f,.1f,.08f);
                    for(int z=-1;z<=1;z+=2) m.Part(0x593449,s*.58f,.27f,z*.61f,.27f,.31f,.28f,joint:Joint.Leg);
                }
                return true;
            case EnemyKind.Ray:
                m.Part(0x274995,0,.74f,0,.73f,.42f,1.16f);
                m.Part(0x35e3e0,0,.76f,1.24f,.12f,.96f,.1f,0,0,5,75,joint:Joint.Tail);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Part(0x228dc8,s*.84f,.88f,0,.22f,1.18f,.82f,-s*74,0,joint:Joint.Wing);
                    m.Part(Ivory,s*.31f,.88f,-.81f,.105f,.12f,.1f);
                    for(int i=0;i<3;i++) m.Part(0x8fffff,s*(.45f+i*.24f),1.07f,.28f-i*.23f,.09f,.07f,.095f,joint:Joint.Wing);
                }
                return true;
            case EnemyKind.Stag: SculptStag(m);return true;
            case EnemyKind.Phoenix: SculptPhoenix(m);return true;
            case EnemyKind.Leviathan: SculptDragon(m);return true;
            default:return false;
        }
    }

    static void SculptStag(Sculpture m)
    {
        m.Part(0x609bdf,0,1.46f,.26f,.88f,.95f,1.57f,0,.85f);
        m.Part(Ivory,0,2.02f,-.66f,.89f,1.21f,.79f,0,.81f,8,-25);
        m.Part(0xe2fcff,0,2.7f,-1.19f,.77f,.86f,.8f,0,.78f);
        m.Part(0x335891,0,2.42f,-1.87f,.38f,.27f,.29f);
        m.Part(Jade,0,3.18f,-1.79f,.2f,.46f,.19f,0,.45f,5);
        for(int s=-1;s<=1;s+=2)
        {
            for(int z=-1;z<=1;z+=2)
            {
                m.Part(0x375487,s*.55f,.72f,.87f*z+.26f,.22f,.84f,.23f,joint:Joint.Leg);
                m.Part(Gold,s*.55f,.36f,.87f*z+.26f,.23f,.16f,.24f,joint:Joint.Leg);
            }
            m.Part(Ink,s*.34f,2.77f,-1.84f,.12f,.17f,.09f);
            m.Part(0x48cefc,s*.85f,2.96f,-1.05f,.23f,.59f,.19f,-s*58,0);
            m.Part(Gold,s*.96f,3.53f,-1.13f,.16f,1.04f,.19f,-s*58,.92f);
            for(int t=0;t<3;t++)
                m.Part(0x62ecff,s*(.66f+t*.49f),3.72f+t*.23f,-1.14f,.14f,.64f,.17f,-s*(t*12),0,5);
        }
    }

    static void SculptPhoenix(Sculpture m)
    {
        m.Part(0xaa2142,0,1.67f,0,.79f,1.31f,.79f);
        m.Part(0xffbc2c,0,1.8f,-.47f,.53f,.96f,.45f);
        m.Part(0xff552a,0,2.82f,-.37f,.7f,.77f,.68f);
        m.Part(Gold,0,2.66f,-1.02f,.31f,.55f,.28f,0,0,5,-99);
        for(int s=-1;s<=1;s+=2)
        {
            m.Part(Ink,s*.31f,2.91f,-.91f,.145f,.1f,.09f,s*24);
            m.Part(Gold,s*.33f,3.48f,-.25f,.22f,.71f,.19f,-s*31,0,5,24);
            m.Part(0xf5451d,s*.94f,2.21f,0,.57f,1.17f,.58f,-s*45,joint:Joint.Wing);
            for(int i=0;i<5;i++)
            {
                m.Part(i%2==0?0xffcd36:0xff6721,s*(1.62f-.1f*i),2.86f-i*.41f,.21f*i,.27f,1.36f,.35f,-s*(45+14*i),0,6,joint:Joint.Wing);
                m.Part(i%2==0?0xff6721:0xc21f44,s*(1.18f-.08f*i),2.55f-i*.31f,.21f*i-.32f,.19f,.79f,.25f,-s*(45+14*i),0,6,joint:Joint.Wing);
            }
            m.Part(0xff7021,s*.53f,1.14f,1.02f,.34f,1.48f,.28f,-s*24,0,6,110,joint:Joint.Tail);
        }
    }

    static void SculptDragon(Sculpture m)
    {
        for(int i=0;i<6;i++)
        {
            float size=.89f-i*.095f;
            float x=Mathf.Sin(i*.88f)*1.1f;
            m.Part(i%2==0?0x244490:0x5654cb,x,.59f,.47f*i,size,size,size,joint:Joint.Tail);
            m.Part(Jade,x,.99f+size*.5f,.47f*i,.23f,.59f,.24f,0,0,6,28,joint:Joint.Tail);
        }
        m.Part(0x413c91,0,1.95f,-.42f,1.12f,1.56f,1);
        m.Part(0x70dfef,0,1.62f,-.95f,.78f,1.21f,.64f);
        m.Part(0x7456c8,0,2.84f,-.92f,1.14f,1.02f,1,0,.89f);
        m.Part(0x393783,0,2.46f,-1.68f,.85f,.49f,.78f);
        m.Part(Gold,0,3.59f,-1.36f,.28f,.62f,.21f,0,.5f,4);
        for(int s=-1;s<=1;s+=2)
        {
            m.Part(Gold,s*.7f,3.58f,-.73f,.25f,.98f,.24f,-s*29,0,6,30);
            m.Part(0x96fff5,s*.56f,2.98f,-1.68f,.23f,.14f,.15f,s*18);
            m.Part(Ivory,s*.49f,2.18f,-2.27f,.15f,.48f,.14f,s*16,0,6,180);
            for(int i=0;i<3;i++)
                m.Part(i%2==0?Jade:0x4b95ff,s*1.28f,3-i*.41f,-.57f,.29f,.99f,.38f,-s*(55+i*22),0);
        }
    }
}
