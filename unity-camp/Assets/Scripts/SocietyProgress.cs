using System;

// Game progression is provisional. Historical dates are context, not automatic unlock dates.
public static class SocietyProgress
{
    public const int MaxEra=6;
    public const int RequiredBuildings=2;
    public const int WoodCost=12;
    public const int StoneCost=10;
    public const int ModernDays=15;
    public static readonly string[] Names={"Ранний лагерь","Неолит","Бронзовый век","Железный век","Средневековье","Индустриальная эпоха","Современность"};
    public static readonly string[] Context={"Стоянки собирателей","Британия: земледелие около 4000 до н. э.","Британия: бронза около 2200 до н. э.","Британия: около 800 до н. э.","Англия: после раннего Средневековья","Британия: с XVIII века","Современная условная архитектура"};
    public static bool CanAdvance(int era,int eraBuildings,int wood,int stone,long startedTicks,long nowTicks)
    {
        if(era<0||era>=MaxEra||eraBuildings<RequiredBuildings||wood<WoodCost||stone<StoneCost)return false;
        if(era==MaxEra-1){
            if(startedTicks<=0||nowTicks<startedTicks)return false;
            return nowTicks-startedTicks>=TimeSpan.TicksPerDay*ModernDays;
        }
        return true;
    }
}
