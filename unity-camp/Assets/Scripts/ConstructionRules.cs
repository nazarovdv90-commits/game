// Early-camp building balance: temporary prototype numbers, not historical facts.
public static class ConstructionRules
{
    public const int WoodCost = 8;
    public const int StoneCost = 4;
    public const float RequiredWork = 30f;
    public const float MaxSlope = 20f;
    public const float MinSpacing = 18f;
    public const float EdgeMargin = 8f;
    public static bool CanAfford(int wood,int stone){return wood>=WoodCost&&stone>=StoneCost;}
    public static bool SiteAllowed(float x,float z,float size,float slope,float water,float nearest)
    {
        return x>=EdgeMargin&&z>=EdgeMargin&&x<=size-EdgeMargin&&z<=size-EdgeMargin&&
            slope<=MaxSlope&&water<=.2f&&nearest>=MinSpacing;
    }
}
