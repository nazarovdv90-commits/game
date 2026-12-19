// Provisional gameplay balancing, not historical facts.
public static class SocietyProgress
{
    public const int MaxEra=6;
    public const int RequiredHomes=2;
    public static int WoodCost(int era){return 30+era*6;}
    public static int StoneCost(int era){return 24+era*4;}
    public static int FoodRequired(int era){return 25+era*5;}
    public static int WaterRequired(int era){return 25+era*5;}
    public static readonly string[] Names={"Ранний лагерь","Неолит","Бронзовый век","Железный век","Средневековье","Индустриальная эпоха","Современность"};
    public static readonly string[] Context={"Стоянки собирателей","Британия: земледелие около 4000 до н. э.","Британия: бронза около 2200 до н. э.","Британия: около 800 до н. э.","Англия: после раннего Средневековья","Британия: с XVIII века","Современная условная архитектура"};
    public static bool CanAdvance(int era,int homes,int stores,int workshops,int wood,int stone,int food,int water)
    {
        return era>=0&&era<MaxEra&&homes>=RequiredHomes&&stores>=1&&workshops>=1&&
            wood>=WoodCost(era)&&stone>=StoneCost(era)&&food>=FoodRequired(era)&&water>=WaterRequired(era);
    }
}
