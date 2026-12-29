using UnityEngine;

public partial class WorldGame
{
    const string SaveKey="world-save-v1";
    Texture2D openingArt;
    SaveData previousSave;
    bool unreadableSave,confirmNew,enterRequested;
    GUIStyle openingTitle;

    void ReadOpeningSave(string json)
    {
        try { previousSave=JsonUtility.FromJson<SaveData>(json); }
        catch(System.ArgumentException) { previousSave=null; }
        unreadableSave=previousSave==null;
    }

    // Defer world generation to Update so the opening click cannot move the hero.
    void RequestNewAdventure()
    {
        if(!confirmNew && (previousSave!=null || unreadableSave))
        {
            confirmNew=true;
            return;
        }
        data=new SaveData();
        enterRequested=true;
    }

    void RequestContinue()
    {
        if(previousSave==null)return;
        data=previousSave;
        enterRequested=true;
    }

    void DrawOpening()
    {
        if(openingArt!=null)GUI.DrawTexture(new Rect(0,0,720,1280),openingArt);
        else Fill(new Rect(0,0,720,1280),CardColor);
        if(openingTitle==null)
            openingTitle=new GUIStyle(inventoryCenter){fontSize=58};
        Fill(new Rect(82,256,556,174),new Color(.025f,.11f,.13f,.82f));
        Fill(new Rect(322,256,76,5),AccentColor);
        GUI.Label(new Rect(82,272,556,84),"雾海归灯",openingTitle);
        GUI.Label(new Rect(82,357,556,52),"守灯人阿岚失踪了。金箱里有她的信。",inventoryCenter);

        Fill(new Rect(40,904,640,306),PanelColor);
        if(confirmNew)
        {
            GUI.Label(new Rect(76,928,578,62),"从头开始冒险？",inventoryTitle);
            GUI.Label(new Rect(76,997,574,74),"新角色将从营地出发。原来的角色、背包、任务和营地进度都会被覆盖，无法恢复。",inventoryText);
            if(InventoryButton(new Rect(76,1095,274,84),"返回",true))confirmNew=false;
            if(InventoryButton(new Rect(370,1095,274,84),"确认覆盖",false))RequestNewAdventure();
            return;
        }

        DrawItemIcon(new Rect(72,928,62,62),ItemId.Sword);
        GUI.Label(new Rect(148,920,504,42),"点击地面移动，点击金箱自动开箱。",inventoryText);
        GUI.Label(new Rect(148,964,504,40),"也可以点任务栏的「前往」自动寻路。",inventorySmall);
        if(InventoryButton(new Rect(76,1022,568,80),"开始新冒险",true))RequestNewAdventure();
        if(previousSave!=null)
        {
            if(InventoryButton(new Rect(76,1116,568,68),"继续冒险",false))RequestContinue();
        }
        else GUI.Label(new Rect(58,1116,604,68),unreadableSave?
            "存档无法读取，开始新冒险前会请你确认覆盖。":"草原营地  ·  1 级  ·  0 经验",inventoryCenter);
    }
}
