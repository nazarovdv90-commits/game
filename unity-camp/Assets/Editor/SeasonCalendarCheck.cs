using System;
using UnityEditor;
using UnityEngine;

public static class SeasonCalendarCheck
{
    [MenuItem("Far Horizon/Check season calendar")]
    public static void Run()
    {
        try
        {
            Check(1, 0, 0, 1); Check(90, 0, 0, 90); Check(91, 0, 1, 1);
            Check(181, 0, 2, 1); Check(271, 0, 3, 1); Check(360, 0, 3, 90);
            Check(361, 1, 0, 1); Check(721, 2, 0, 1);
            var noon = new SeasonCalendar(1,.5f);
            if(Math.Abs(noon.SeasonProgress-(.5f/90f))>.00001f) throw new InvalidOperationException("Fractional progress failed.");
            if(SeasonCalendar.SpringSnow(1,0f)!=1f || SeasonCalendar.SpringSnow(10,0f)!=0f || SeasonCalendar.SpringSnow(20,0f)!=0f || SeasonCalendar.SpringSnow(5,.5f)<=0f)
                throw new InvalidOperationException("Spring snow transition failed.");
            Debug.Log("Far Horizon: calendar boundary checks passed.");
            EditorUtility.DisplayDialog("Far Horizon", "Проверка календаря пройдена.", "OK");
        }
        catch(Exception e){Debug.LogError("Far Horizon: calendar check failed: "+e);EditorUtility.DisplayDialog("Far Horizon", "Ошибка календаря: "+e.Message, "OK");}
    }
    static void Check(int day,int year,int season,int dayInSeason)
    {
        var c=new SeasonCalendar(day,0f);
        if(c.Year!=year||c.SeasonIndex!=season||c.DayInSeason!=dayInSeason)
            throw new InvalidOperationException("Incorrect date on day "+day);
    }
}
