using System.Collections.Generic;
using UnityEngine;

public partial class WorldGame
{
    sealed class GroundLoot
    {
        public GameObject obj;
        public Vector3 position;
        public ItemId item;
        public int count,region;
        public float expires;
    }

    readonly List<GroundLoot> groundLoot=new List<GroundLoot>();
    readonly System.Random lootRandom=new System.Random();
    const float LootPickupRange=2.2f;
    const float LootLifetime=180f;

    ItemId SignatureLoot(EnemyKind kind)
    {
        switch(kind)
        {
            case EnemyKind.Frog:case EnemyKind.Crocodile:return ItemId.Venom;
            case EnemyKind.Ghost:return ItemId.Bone;
            case EnemyKind.Ember:case EnemyKind.Magma:return ItemId.Stone;
            case EnemyKind.Thorn:return ItemId.Venom;
            case EnemyKind.IceWisp:return ItemId.FrostCrystal;
            case EnemyKind.Seedling:
            case EnemyKind.Sprout:return ItemId.Herb;
            case EnemyKind.Moth:return ItemId.FrostCrystal;
            case EnemyKind.Ray:return ItemId.CrabShell;
            case EnemyKind.Armadillo:return ItemId.Stone;
            case EnemyKind.Slime:return ItemId.SlimeGel;
            case EnemyKind.Wolf:return ItemId.WolfPelt;
            case EnemyKind.Boar:return ItemId.BoarMeat;
            case EnemyKind.Skeleton:return ItemId.Bone;
            case EnemyKind.FrostWolf:return ItemId.FrostCrystal;
            case EnemyKind.Crab:return ItemId.CrabShell;
            case EnemyKind.Scorpion:return ItemId.Venom;
            default:return ItemId.GuardianShard;
        }
    }

    void DropEnemyLoot(Enemy enemy)
    {
        Vector3 pos=enemy.obj.transform.position;
        AddGroundLoot(SignatureLoot(enemy.kind),enemy.boss?3:lootRandom.Next(1,3),pos,enemy.region);
        if(enemy.boss||lootRandom.NextDouble()<.15)AddGroundLoot(RollEquipmentDrop(enemy.region,enemy.boss),1,pos+new Vector3(-.65f,0,.45f),enemy.region);
        if(enemy.boss||lootRandom.NextDouble()<.35)
        {
            ItemId bonus=enemy.boss?ItemId.Potion:lootRandom.Next(2)==0?ItemId.Herb:ItemId.Stone;
            AddGroundLoot(bonus,enemy.boss?2:1,pos+new Vector3(.65f,0,.45f),enemy.region);
        }
    }

    void AddGroundLoot(ItemId item,int count,Vector3 position,int region)
    {
        position.y=0;
        var obj=new GameObject("Loot "+item);
        obj.transform.position=position;
        Paint(obj.transform,"Drop "+item,(int)item<25?suppliesAtlas:gearAtlas,
            b=>b.Stamp(Vector3.up*.17f,IconUV(item),.88f,.88f));
        if(IsGear(item))Shape("Equipment beacon",PrimitiveType.Cylinder,new Vector3(0,1,0),new Vector3(.09f,1,.09f),new Color(1,.82f,.31f),obj.transform);
        groundLoot.Add(new GroundLoot{obj=obj,position=position,item=item,count=count,region=region,expires=Time.time+LootLifetime});
    }

    bool LootAvailable(GroundLoot loot)
    {
        return loot.obj!=null&&loot.obj.activeSelf&&RegionOpen(loot.region)&&(underground==(loot.region==3));
    }

    void UpdateLoot()
    {
        for(int i=groundLoot.Count-1;i>=0;i--)
        {
            var loot=groundLoot[i];
            if(Time.time>=loot.expires){RemoveLoot(i);continue;}
            if(!LootAvailable(loot))continue;
            if(PlanarDistance(player.position,loot.position)<=LootPickupRange)
            {
                AddLootToInventory(loot.item,loot.count);
                Tell("拾取 "+FindItem(loot.item).name+" ×"+loot.count);
                RemoveLoot(i);
                Save();
            }
        }
    }

    void RemoveLoot(int index)
    {
        var loot=groundLoot[index];
        if(loot.obj!=null)
        {
            loot.obj.SetActive(false);
            if(Application.isPlaying)Destroy(loot.obj);
            else DestroyImmediate(loot.obj);
        }
        groundLoot.RemoveAt(index);
    }

    void ClearCaveLoot()
    {
        for(int i=groundLoot.Count-1;i>=0;i--)if(groundLoot[i].region==3)RemoveLoot(i);
    }

    bool TrySelectLoot(Ray ray,Vector3 groundPoint)
    {
        foreach(var loot in groundLoot)
        {
            if(!LootAvailable(loot))continue;
            var bounds=new Bounds(loot.position+Vector3.up*.4f,Vector3.one*.9f);
            if(!bounds.IntersectRay(ray)&&PlanarDistance(loot.position,groundPoint)>.6f)continue;
            if(PlanarDistance(player.position,loot.position)<=LootPickupRange){UpdateLoot();return true;}
            CancelMovement();
            Vector3 point=new Vector3(loot.position.x,1,loot.position.z);
            if(TryPlanPath(player.position,point,out var path))SetPath(path,point);
            else if(TryApproach(loot.position,1.6f,out path,out point))SetPath(path,point);
            else Tell("无法到达掉落物");
            return true;
        }
        return false;
    }

    void AddLootToInventory(ItemId item,int count)
    {
        if(Application.isPlaying){pickup=item;pickupAt=Time.time;}
        if(IsGear(item)){for(int i=0;i<count;i++)CreateGear(item);return;}
        switch(item)
        {
            case ItemId.SlimeGel:data.slimeGel+=count;break;
            case ItemId.WolfPelt:data.wolfPelt+=count;break;
            case ItemId.BoarMeat:data.boarMeat+=count;break;
            case ItemId.Bone:data.bone+=count;break;
            case ItemId.GuardianShard:data.guardianShard+=count;break;
            case ItemId.CrabShell:data.crabShell+=count;break;
            case ItemId.FrostCrystal:data.frostCrystal+=count;break;
            case ItemId.Venom:data.venom+=count;break;
            case ItemId.Stone:data.stone+=count;break;
            case ItemId.Herb:data.herbs+=count;break;
            case ItemId.Potion:data.potions+=count;break;
        }
    }

    void DrawLootLabels()
    {
        foreach(var loot in groundLoot)
        {
            if(!LootAvailable(loot)||PlanarDistance(player.position,loot.position)>14)continue;
            Vector3 screen=worldCamera.WorldToScreenPoint(loot.position+Vector3.up*.9f);
            Vector2 ui=ToUI(new Vector2(screen.x,screen.y));
            if(screen.z<=0||ui.x<0||ui.x>720||ui.y<300||ui.y>ControlsTop-20)continue;
            Fill(new Rect(ui.x-94,ui.y-38,188,46),PanelColor);
            DrawItemIcon(new Rect(ui.x-91,ui.y-36,42,42),loot.item);
            GUI.Label(new Rect(ui.x-47,ui.y-38,140,46),FindItem(loot.item).name+" ×"+loot.count,inventorySmall);
        }
    }
}
