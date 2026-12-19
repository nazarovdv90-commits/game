using System;

// Prototype calendar: twelve 30-day months, grouped into four 90-day seasons.
// Year zero starts at the beginning of day 1. The calendar controls presentation
// also drives prototype visuals and a displayed temperature, not gameplay modifiers.
public sealed class SeasonCalendar
{
    public const int DaysPerSeason = 90;
    public const int SeasonsPerYear = 4;
    public const int DaysPerYear = DaysPerSeason * SeasonsPerYear;
    public static readonly string[] Names = { "ВЕСНА", "ЛЕТО", "ОСЕНЬ", "ЗИМА" };

    public readonly int Year;
    public readonly int SeasonIndex;
    public readonly int AbsoluteSeason;
    public readonly int DayInSeason;
    public readonly float SeasonProgress;

    // Snow reaches zero at the beginning of the tenth spring day.
    public static float SpringSnow(int dayInSeason, float dayProgress)
    {
        float t=Math.Max(0f,Math.Min(1f,(dayInSeason-1+Math.Max(0f,Math.Min(dayProgress,1f)))/9f));
        return 1f-t*t*(3f-2f*t);
    }
    public SeasonCalendar(int day, float dayProgress)
    {
        if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
        float fraction = Math.Max(0f, Math.Min(dayProgress, .999999f));
        int elapsedDays = day - 1;
        Year = elapsedDays / DaysPerYear;
        AbsoluteSeason = elapsedDays / DaysPerSeason;
        SeasonIndex = AbsoluteSeason % SeasonsPerYear;
        DayInSeason = elapsedDays % DaysPerSeason + 1;
        SeasonProgress = (elapsedDays % DaysPerSeason + fraction) / DaysPerSeason;
    }
}
