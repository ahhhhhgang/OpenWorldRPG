using UnityEngine;

public partial class WorldGame
{
    static void SculptLotus(Sculpture m)
    {
        m.Part(0x188771,0,0,0,.58f,.045f,.48f,0,.94f,9);
        m.Part(0x5cc275,.39f,0,-.3f,.33f,.03f,.28f,0,.95f,9);
        for(int i=0;i<7;i++)
        {
            float angle=i*Mathf.PI*2/7;
            m.Part(i%2==0?0xff7eab:0xffb7cc,.16f*Mathf.Cos(angle),.15f,.16f*Mathf.Sin(angle),
                .115f,.21f,.115f,-44*Mathf.Cos(angle),0,5,44*Mathf.Sin(angle));
        }
        m.Part(Gold,0,.2f,0,.11f,.14f,.11f);
    }

    void DressCamp()
    {
        var camp=new GameObject("Ranger trail").transform;
        Model(camp,"Ranger trail",m=>{
            for(int i=0;i<12;i++)
            {
                float t=i/11f;
                m.Part(i%3==0?0x998a70:0xbfaa7e,-4+6*t,.06f,-4+6*t+Mathf.Sin(t*6)*.45f,
                    .53f,.047f,.36f,0,.87f,6);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=-10+s*1.54f;
                m.Block(0x4d516e,x,.75f,-10,.32f,.75f,.32f);
                m.Block(Gold,x,1.42f,-10,.36f,.08f,.36f);
                m.Part(0xc17cfa,x,2.06f,-10,.28f,.47f,.27f,0,.6f,5);
            }
            m.Ring(0xd09bff,1.47f,.12f,.18f,-10,-10);
            m.Ring(Gold,1.16f,.045f,.18f,-10,-10);
            m.Part(0x693c2c,-4.9f,1.53f,-4.56f,.09f,1.74f,.09f,0,1);
            m.Part(Gold,-4.9f,3.05f,-4.56f,.13f,.31f,.13f,0,0);
            m.Block(0xe44338,-4.41f,2.34f,-4.56f,.46f,.5f,.04f);
            m.Block(Gold,-4.41f,2.82f,-4.56f,.51f,.043f,.055f);
            m.Part(Ivory,-4.41f,2.35f,-4.62f,.2f,.29f,.04f,0,.44f,4);
        });
    }

    // Optional equipment silhouettes are children of the player, independent of combat stats.
    readonly System.Collections.Generic.Dictionary<ItemId,GameObject> relicModels=
        new System.Collections.Generic.Dictionary<ItemId,GameObject>();

    void RefreshRelics()
    {
        if(player==null) return;
        foreach(var spec in GearCatalog)
        {
            if(!spec.treasureOnly) continue;
            bool worn=EquippedGearCount(spec.item)>0;
            if(!relicModels.TryGetValue(spec.item,out var relic))
            {
                if(!worn) continue;
                relic=new GameObject(spec.item.ToString());
                relic.transform.SetParent(player,false);
                relic.transform.localPosition=Vector3.down;
                Model(relic.transform,relic.name,m=>SculptRelic(m,spec.item));
                relicModels.Add(spec.item,relic);
            }
            relic.SetActive(worn);
        }
    }

    static void SculptRelic(Sculpture m,ItemId item)
    {
        switch(item)
        {
            case ItemId.ThornGuard:
                m.Part(Gold,.76f,.92f,.36f,.52f,.68f,.18f,0,.8f,6);
                m.Part(0x177e66,.76f,.92f,.43f,.44f,.59f,.18f,0,.77f,6);
                m.Part(Jade,.76f,.98f,.63f,.19f,.29f,.09f,0,.4f,4);
                break;
            case ItemId.AmberCharm:
                m.Part(Gold,0,1.07f,-.64f,.19f,.31f,.11f,0,.48f,5);
                m.Part(0xff5a23,0,1.08f,-.74f,.1f,.22f,.08f);
                break;
            case ItemId.DawnBand:
                m.Part(Gold,-.65f,.76f,.21f,.18f,.105f,.2f,0,.9f);
                break;
            case ItemId.FrostCrown:
                m.Ring(Gold,.71f,.13f,2.42f);
                for(int i=0;i<7;i++)
                {
                    float angle=i*Mathf.PI*2/7;
                    m.Part(0x87eaff,.58f*Mathf.Sin(angle),2.55f,.58f*Mathf.Cos(angle)-.1f,
                        .16f,.36f,.14f,0,0,5);
                }
                break;
            case ItemId.AbyssMail:
                m.Part(0x4f40ab,0,.88f,0,.57f,.54f,.42f,0,.9f);
                m.Part(Jade,0,.97f,.44f,.16f,.22f,.11f,0,.56f,4);
                for(int s=-1;s<=1;s+=2) m.Part(0x9071ee,s*.62f,1.22f,0,.24f,.37f,.32f,-s*58,0);
                break;
            case ItemId.EmberGrips:
                for(int s=-1;s<=1;s+=2) m.Part(0xff5120,s*.61f,.86f,.12f,.24f,.3f,.24f,s*16,.89f);
                break;
            case ItemId.TideBoots:
                for(int s=-1;s<=1;s+=2) m.Part(0x267cc6,s*.24f,.25f,.08f,.25f,.29f,.37f,0,.88f);
                break;
        }
    }
}
