using UnityEngine;

public partial class WorldGame
{
    const int ExperiencePerLevel=30;
    const int PointsPerLevel=3;
    enum CharacterAttribute { Strength, Vitality, Endurance, Agility }
    static readonly string[] AttributeNames={"力量","体质","耐力","敏捷"};
    static readonly string[] AttributeEffects={"攻击力 +2","最大生命 +10","防御力 +1","移动速度 +0.05"};

    int CharacterLevel()=>1+Mathf.Max(0,data.xp)/ExperiencePerLevel;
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
        data.xp=Mathf.Max(0,data.xp);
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
        data.xp=(int)System.Math.Min(int.MaxValue,(long)data.xp+amount);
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
    }

    void DrawCharacter()
    {
        PrepareInventoryStyles();
        Fill(new Rect(0,248,720,1032),new Color(0,0,0,.35f));
        Fill(new Rect(20,264,680,980),PanelColor);
        GUI.Label(new Rect(42,274,350,60),"角色成长",inventoryTitle);
        if(InventoryButton(new Rect(546,280,130,52),"关闭",false)){CloseInventory();return;}
        Fill(new Rect(42,350,636,136),CardColor);
        GUI.Label(new Rect(58,355,600,44),"等级 "+CharacterLevel()+"    累计经验 "+data.xp,inventoryText);
        int progress=data.xp%ExperiencePerLevel;
        Fill(new Rect(58,408,604,18),PanelColor);
        Fill(new Rect(58,408,604*progress/(float)ExperiencePerLevel,18),AccentColor);
        GUI.Label(new Rect(58,431,604,40),"升级经验 "+progress+" / "+ExperiencePerLevel+"    每级获得 3 点",inventorySmall);
        Fill(new Rect(42,500,636,150),CardColor);
        GUI.Label(new Rect(58,505,604,55),"攻击 "+TotalAttack()+"   防御 "+TotalDefense(),inventoryText);
        GUI.Label(new Rect(58,552,604,46),"生命 "+Mathf.CeilToInt(health)+" / "+MaxHealth()+"   移动 "+MoveSpeed().ToString("0.##"),inventoryText);
        GUI.Label(new Rect(58,602,604,38),"已包含装备属性",inventorySmall);
        GUI.Label(new Rect(42,665,636,56),"可分配属性点 "+AvailableAttributePoints(),inventoryTitle);
        for(int i=0;i<AttributeNames.Length;i++)
        {
            var attribute=(CharacterAttribute)i;
            Rect row=new Rect(42,730+i*100,636,90);
            Fill(row,CardColor);
            GUI.Label(new Rect(row.x+16,row.y+4,400,44),AttributeNames[i]+"  "+AttributeValue(attribute),inventoryText);
            GUI.Label(new Rect(row.x+16,row.y+45,400,36),AttributeEffects[i],inventorySmall);
            if(InventoryButton(new Rect(row.x+462,row.y+15,158,60),"加点 +1",AvailableAttributePoints()>0))
                AllocateAttribute(attribute);
        }
        GUI.Label(new Rect(42,1140,636,55),messageTime>0?message:"击败怪物获得经验，升级恢复生命。",inventorySmall);
    }
}
