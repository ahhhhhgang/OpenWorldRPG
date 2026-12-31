using UnityEngine;

public partial class WorldGame
{
    const int LevelCap=30;
    static int LevelCost(int level)=>60+15*(level-1);
    static int LevelStart(int level)=>(level-1)*(120+15*(level-2))/2;
    static readonly int MaxXp=LevelStart(LevelCap);
    int Awardable(int amount)=>Mathf.Clamp(amount,0,MaxXp-data.xp);
    const int PointsPerLevel=3;
    enum CharacterAttribute { Strength, Vitality, Endurance, Agility }
    static readonly string[] AttributeNames={"力量","体质","耐力","敏捷"};
    static readonly string[] AttributeEffects={"攻击力 +2","最大生命 +10","防御力 +1","移动速度 +0.05"};

    int CharacterLevel()
    {
        int low=1,high=LevelCap;
        while(low<high){
            int mid=(low+high+1)/2;
            if(LevelStart(mid)<=data.xp)low=mid;else high=mid-1;
        }
        return low;
    }
    int AvailableAttributePoints()=>Mathf.Max(0,(CharacterLevel()-1)*PointsPerLevel-
        data.strength-data.vitality-data.endurance-data.agility);
    int CharacterAttack()=>CharacterLevel()-1+data.strength*2;
    int CharacterDefense()=>data.endurance;
    int CharacterHealth()=>100+(CharacterLevel()-1)*5+data.vitality*10;
    float CharacterSpeed()=>5+data.agility*.05f;
    int TotalAttack()=>WeaponDamage()+CharacterAttack()+TotalEquipmentStats().attack;
    int TotalDefense()=>CharacterDefense()+TotalEquipmentStats().defense;

    void NormalizeCharacter()
    {
        if(data.levelVersion==0){
            int old=Mathf.Max(0,data.xp);
            int level=Mathf.Min(LevelCap,old/30+1);
            data.xp=LevelStart(level)+old%30*LevelCost(level)/30;
            data.levelVersion=1;
        }
        data.xp=Mathf.Clamp(data.xp,0,MaxXp);
        int budget=(CharacterLevel()-1)*PointsPerLevel;
        data.strength=Mathf.Clamp(data.strength,0,budget);budget-=data.strength;
        data.vitality=Mathf.Clamp(data.vitality,0,budget);budget-=data.vitality;
        data.endurance=Mathf.Clamp(data.endurance,0,budget);budget-=data.endurance;
        data.agility=Mathf.Clamp(data.agility,0,budget);
    }

    bool GainExperience(int amount)
    {
        if(amount<=0)return false;
        int previous=CharacterLevel();
        data.xp+=Awardable(amount);
        if(CharacterLevel()==previous)return false;
        Celebrate("等级提升 · Lv."+CharacterLevel());
        health=MaxHealth();
        return true;
    }

    int AttributeValue(CharacterAttribute attribute)
    {
        switch(attribute)
        {
            case CharacterAttribute.Strength:return data.strength;
            case CharacterAttribute.Vitality:return data.vitality;
            case CharacterAttribute.Endurance:return data.endurance;
            case CharacterAttribute.Agility:return data.agility;
            default:return 0;
        }
    }

    bool AllocateAttribute(CharacterAttribute attribute)
    {
        if(AvailableAttributePoints()==0){Tell("属性点不足");return false;}
        switch(attribute)
        {
            case CharacterAttribute.Strength:data.strength++;break;
            case CharacterAttribute.Vitality:
                data.vitality++;
                health=Mathf.Min(MaxHealth(),health+10);
                break;
            case CharacterAttribute.Endurance:data.endurance++;break;
            case CharacterAttribute.Agility:data.agility++;break;
            default:return false;
        }
        Tell(AttributeNames[(int)attribute]+" +1");
        Save();
        return true;
    }

    void OpenCharacter()
    {
        CancelMovement();
        panel="角色";
        RenderPortrait();
    }

    RenderTexture portrait;
    static readonly ItemId[] AttributeIcons={ItemId.Sword,ItemId.Potion,ItemId.IronShield,ItemId.LeatherBoots};

    // Snapshot the equipped model once per opening. No second camera during play.
    void RenderPortrait()
    {
        if(!ranger)return;
        if(portrait==null)portrait=new RenderTexture(384,432,16,RenderTextureFormat.ARGB32);
        Vector3 stage=new Vector3(0,1200,0);
        var copy=Instantiate(ranger,stage,Quaternion.Euler(0,215,0));
        copy.localScale=Vector3.one*.8f;
        var sky=Shader.GetGlobalVector("_JourneySky");
        var cam=new GameObject("Portrait").AddComponent<Camera>();
        cam.enabled=false;
        try
        {
            foreach(var part in copy.GetComponentsInChildren<MeshRenderer>())part.SetPropertyBlock(null);
            var arm=copy.Find("Sword arm");
            arm.localRotation=Quaternion.identity;
            arm.localPosition=Vector3.zero;
            copy.GetComponent<MeshFilter>().sharedMesh=modelMeshes["Ranger"];
            cam.orthographic=true;
            cam.orthographicSize=data.weapon==1?2.14f:1.82f;
            cam.aspect=384f/432;
            cam.farClipPlane=20;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Color.clear;
            var focus=stage+Vector3.up*1.24f;
            cam.transform.position=focus+new Vector3(-6,4.7f,-6);
            cam.transform.LookAt(focus);
            cam.targetTexture=portrait;
            Shader.SetGlobalVector("_JourneySky",Vector4.zero);
            cam.Render();
        }
        finally
        {
            Shader.SetGlobalVector("_JourneySky",sky);
            cam.targetTexture=null;
            if(Application.isPlaying){Destroy(copy.gameObject);Destroy(cam.gameObject);}
            else {DestroyImmediate(copy.gameObject);DestroyImmediate(cam.gameObject);}
        }
    }

    void DrawCharacter()
    {
        PrepareInventoryStyles();
        PageHeader("角色成长",ItemId.DawnBand);
        if(InventoryButton(new Rect(546,280,130,52),"关闭",false)){CloseInventory();return;}
        Frame(new Rect(42,356,278,324),new Color(.11f,.23f,.25f),Brass);
        Pill(new Rect(66,385,230,230),new Color(.17f,.32f,.33f));
        if(portrait!=null)GUI.DrawTexture(new Rect(46,358,270,304),portrait);
        GUI.Label(new Rect(46,630,270,42),EquippedWeaponName(),inventoryCenter);
        int level=CharacterLevel(),cost=LevelCost(level);
        int progress=level==LevelCap?cost:data.xp-LevelStart(level);
        Frame(new Rect(332,356,346,324),CardColor,Trim);
        GUI.Label(new Rect(354,365,303,54),"等级 "+level+" / "+LevelCap,inventoryTitle);
        GUI.Label(new Rect(354,422,304,38),level==LevelCap?"已达等级上限":"经验 "+progress+" / "+cost,inventorySmall);
        Pill(new Rect(354,463,302,12),PanelColor);
        Pill(new Rect(354,463,302*progress/(float)cost,12),Brass);
        GUI.Label(new Rect(354,491,306,42),"生命  "+Mathf.CeilToInt(health)+" / "+MaxHealth(),inventoryText);
        GUI.Label(new Rect(354,546,306,42),"攻击  "+TotalAttack()+"    防御  "+TotalDefense(),inventoryText);
        GUI.Label(new Rect(354,601,306,42),"移速  "+MoveSpeed().ToString("0.##"),inventoryText);
        GUI.Label(new Rect(46,693,636,52),"可分配属性点  "+AvailableAttributePoints(),inventoryTitle);
        for(int i=0;i<AttributeNames.Length;i++)
        {
            var attribute=(CharacterAttribute)i;
            Rect row=new Rect(42,758+i*100,636,90);
            ItemTile(row,AttributeIcons[i],false);
            GUI.Label(new Rect(row.x+88,row.y+4,400,44),AttributeNames[i]+"  "+AttributeValue(attribute),inventoryText);
            GUI.Label(new Rect(row.x+88,row.y+45,400,36),AttributeEffects[i],inventorySmall);
            if(InventoryButton(new Rect(row.x+462,row.y+15,158,60),"加点 +1",AvailableAttributePoints()>0))
                AllocateAttribute(attribute);
        }
        GUI.Label(new Rect(46,1162,630,55),messageTime>0?message:"每级获得 3 点属性，面板已计入装备加成。",inventorySmall);
    }
}
