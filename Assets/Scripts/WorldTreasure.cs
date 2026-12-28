using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    sealed class Den
    {
        public readonly int region;
        public readonly EnemyKind kind;
        public readonly Vector3 position;
        public readonly float radius,windup;
        public readonly int color;

        public Den(int region,EnemyKind kind,float x,float z,float radius,float windup,int color)
        {
            this.region=region;
            this.kind=kind;
            position=new Vector3(x,0,z);
            this.radius=radius;
            this.windup=windup;
            this.color=color;
        }
    }

    static readonly Den[] Dens={
        new Den(5,EnemyKind.Stag,96,96,3.2f,1.45f,0x78edff),
        new Den(6,EnemyKind.Phoenix,0,-96,4.6f,1.8f,0xff7635),
        new Den(7,EnemyKind.Leviathan,-96,96,3.7f,1.35f,0xb28aff)
    };

    sealed class Site
    {
        public readonly int id,region;
        public readonly Vector3 position;
        public readonly ItemId reward;
        public readonly Den den;

        // The region number is a stable save bit. Crown chests use a separate bank.
        public Site(int region,float x,float z,ItemId reward,Den den=null)
        {
            this.region=region;
            id=den==null?region:region+RegionCount;
            position=new Vector3(x,0,z);
            this.reward=reward;
            this.den=den;
        }
    }

    static readonly Site[] Sites={
        new Site(0,2.7f,-.35f,ItemId.DawnBand),
        new Site(1,87,-12,ItemId.ThornGuard),
        new Site(2,16,85,ItemId.TideBoots),
        new Site(4,-82,13,ItemId.AmberCharm),
        new Site(5,72,78,ItemId.Potion),
        new Site(6,17,-72,ItemId.Potion),
        new Site(7,-119,74,ItemId.Potion),
        new Site(5,99,99,ItemId.FrostCrown,Dens[0]),
        new Site(6,3,-93,ItemId.EmberGrips,Dens[1]),
        new Site(7,-93,99,ItemId.AbyssMail,Dens[2])
    };

    sealed class Chest
    {
        public Site site;
        public GameObject root,seal;
        public Transform jewel;
    }

    readonly List<Chest> chests=new List<Chest>();
    Chest chestTarget;

    static bool NearTreasure(Vector3 point)
    {
        foreach(var site in Sites)
            if(PlanarDistance(site.position,point)<2.8f) return true;
        foreach(var den in Dens)
            if(PlanarDistance(den.position,point)<7.5f) return true;
        return false;
    }

    bool BossDefeated(int region) => (data.defeatedBosses & (1<<region))!=0;
    bool ChestLocked(Chest chest) => chest.site.den!=null && !BossDefeated(chest.site.region);
    bool ChestAvailable(Chest chest) => !underground && RegionOpen(chest.site.region) &&
        (data.openedChests & (1<<chest.site.id))==0;

    void CreateTreasures()
    {
        foreach(var den in Dens)
        {
            var altar=new GameObject("Sanctuary "+den.kind).transform;
            altar.position=den.position;
            Model(altar,altar.name,m=>SculptAltar(m,den.color));
        }
        foreach(var site in Sites)
        {
            var root=new GameObject("Treasure "+site.id);
            root.transform.position=site.position;
            root.transform.rotation=Quaternion.Euler(0,35,0);
            bool royal=site.den!=null;
            Model(root.transform,royal?"Crown coffer":"Field coffer",m=>SculptCoffer(m,royal));
            var jewel=new GameObject("Guiding gem").transform;
            jewel.SetParent(root.transform,false);
            jewel.localPosition=Vector3.up*1.85f;
            Model(jewel,"Guiding gem",m=>m.Part(0xffea77,0,0,0,.19f,.34f,.19f,0,.6f,4));
            var chest=new Chest{site=site,root=root,jewel=jewel};
            if(royal)
            {
                chest.seal=new GameObject("Sealed");
                chest.seal.transform.SetParent(root.transform,false);
                Model(chest.seal.transform,"Crown seal",m=>{
                    m.Ring(0xff452a,1.14f,.12f,.18f);
                    m.Part(0xff452a,0,1.78f,0,.23f,.4f,.23f,0,.55f,4);
                });
            }
            chests.Add(chest);
        }
        RefreshChests();
    }

    void RefreshChests()
    {
        foreach(var chest in chests)
        {
            chest.root.SetActive((data.openedChests & (1<<chest.site.id))==0);
            bool locked=ChestLocked(chest);
            chest.jewel.gameObject.SetActive(!locked);
            if(chest.seal!=null) chest.seal.SetActive(locked);
        }
    }

    void AnimateTreasures()
    {
        foreach(var chest in chests)
        {
            if(!ChestAvailable(chest) || ChestLocked(chest) || PlanarDistance(player.position,chest.site.position)>18) continue;
            chest.jewel.localPosition=Vector3.up*(1.85f+.13f*Mathf.Sin(Time.time*3));
            chest.jewel.localRotation=Quaternion.Euler(0,Time.time*90,0);
        }
    }

    bool TrySelectChest(Ray ray,Vector3 point)
    {
        foreach(var chest in chests)
        {
            if(!ChestAvailable(chest)) continue;
            var pos=chest.site.position;
            var bounds=new Bounds(pos+Vector3.up,Vector3.one*2.1f);
            if(!bounds.IntersectRay(ray) && PlanarDistance(pos,point)>1) continue;
            CancelMovement();
            if(ChestLocked(chest) || PlanarDistance(player.position,pos)<=GatherRange) OpenChest(chest);
            else if(TryApproach(pos,1.7f,out var path,out var destinationPoint))
            {
                chestTarget=chest;
                SetPath(path,destinationPoint);
            }
            else Tell("无法到达宝箱");
            return true;
        }
        return false;
    }

    bool InteractWithChest()
    {
        foreach(var chest in chests)
        {
            if(!ChestAvailable(chest) || PlanarDistance(player.position,chest.site.position)>GatherRange) continue;
            CancelMovement();
            OpenChest(chest);
            return true;
        }
        return false;
    }

    void OpenChest(Chest chest)
    {
        var site=chest.site;
        if(!ChestAvailable(chest)) return;
        if(ChestLocked(chest))
        {
            Tell("先击败"+MonsterStats[(int)site.den.kind].name+"，解锁王冠宝箱");
            return;
        }
        if(PlanarDistance(player.position,site.position)>GatherRange) return;
        int gold=site.den==null?35:120;
        int count=site.reward==ItemId.Potion?3:1;
        AddLootToInventory(site.reward,count);
        data.gold+=gold;
        data.openedChests|=1<<site.id;
        RefreshChests();
        Save();
        string reward=FindItem(site.reward).name+(count>1?" ×"+count:"");
        Tell("开启宝箱  "+reward+"  金币+"+gold);
        AddDamageText(site.position+Vector3.up,reward,new Color(1,.88f,.28f));
        ShowHitEffect(site.position+Vector3.up,Color.yellow);
    }
}
