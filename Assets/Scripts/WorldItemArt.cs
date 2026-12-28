using UnityEngine;

public partial class WorldGame
{
    Texture2D suppliesAtlas,gearAtlas;
    static readonly ItemId[] HudItems={ItemId.Wood,ItemId.Stone,ItemId.Fish,ItemId.Herb,ItemId.Gold};
    static readonly ItemId[] WorkshopItems={ItemId.Wood,ItemId.Stone,ItemId.Copper,ItemId.Iron,ItemId.Herb};

    // Source pixel boundaries. A few wide pieces need extra space in their row.
    static readonly int[,] GearColumns={
        {0,263,502,766,1002,1254},
        {0,240,518,755,986,1254},
        {0,256,501,752,998,1254},
        {0,248,496,748,1001,1254},
        {0,268,474,742,991,1254}
    };
    static readonly int[] GearRows={0,258,506,749,1001,1254};

    void LoadItemArt()
    {
        suppliesAtlas=Resources.Load<Texture2D>("ItemSupplies");
        gearAtlas=Resources.Load<Texture2D>("ItemGear");
        if(!suppliesAtlas || !gearAtlas) throw new System.InvalidOperationException("Missing item artwork");
    }

    static Rect IconUV(ItemId id)
    {
        int index=(int)id;
        if(index<25) return new Rect(index%5*.2f,(4-index/5)*.2f,.2f,.2f);
        int row=(index-25)/5;
        int col=index%5;
        return Rect.MinMaxRect(GearColumns[row,col]/1254f,1-GearRows[row+1]/1254f,
            GearColumns[row,col+1]/1254f,1-GearRows[row]/1254f);
    }

    void DrawItemIcon(Rect rect,ItemId id)
    {
        GUI.DrawTextureWithTexCoords(rect,(int)id<25?suppliesAtlas:gearAtlas,IconUV(id),true);
    }

    void DrawStock(Rect rect,ItemId[] items)
    {
        float width=rect.width/items.Length;
        for(int i=0;i<items.Length;i++)
        {
            float x=rect.x+i*width;
            DrawItemIcon(new Rect(x,rect.center.y-18,36,36),items[i]);
            GUI.Label(new Rect(x+39,rect.y,width-40,rect.height),ItemCount(items[i]).ToString(),inventorySmall);
        }
    }

    void DrawIngredients(float x,float y,RecipeCost cost)
    {
        void Ingredient(ItemId id,int amount)
        {
            if(amount<=0) return;
            DrawItemIcon(new Rect(x,y,32,32),id);
            GUI.Label(new Rect(x+34,y,52,32),"×"+amount,inventorySmall);
            x+=87;
        }
        Ingredient(ItemId.Wood,cost.wood);
        Ingredient(ItemId.Stone,cost.stone);
        Ingredient(ItemId.Copper,cost.copper);
        Ingredient(ItemId.Iron,cost.iron);
        Ingredient(ItemId.Herb,cost.herbs);
    }
}
