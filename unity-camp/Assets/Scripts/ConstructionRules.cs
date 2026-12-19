// Early-camp building balance: temporary prototype numbers, not historical facts.
public static class ConstructionRules
{
    public const int MaxBuildingType = 7;
    public const int WoodCost = 8;
    public const int StoneCost = 4;
    public const float RequiredWork = 30f;
    public const float MaxSlope = 20f;
    public const float MinSpacing = 18f;
    public const float EdgeMargin = 8f;
    // 0 berries, 1 wood, 2 stone, 3 water. Bonuses apply once per type.
    public static int HaulBonus(int resource,bool storage,bool hearth,bool waterStore,bool drying,bool knapping)
    {
        switch(resource){
            case 0:return (hearth?1:0)+(drying?1:0);
            case 1:return storage?1:0;
            case 2:return (storage?1:0)+(knapping?1:0);
            case 3:return waterStore?1:0;
            default:return 0;
        }
    }
    public static bool CanAfford(int wood,int stone){return wood>=WoodCost&&stone>=StoneCost;}
    public static bool SiteAllowed(float x,float z,float size,float slope,float water,float nearest)
    {
        return x>=EdgeMargin&&z>=EdgeMargin&&x<=size-EdgeMargin&&z<=size-EdgeMargin&&
            slope<=MaxSlope&&water<=.2f&&nearest>=MinSpacing;
    }
}
