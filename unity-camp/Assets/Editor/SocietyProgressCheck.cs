using System;
using UnityEditor;
using UnityEngine;

public static class SocietyProgressCheck
{
    [MenuItem("Far Horizon/Check era progression")]
    public static void Run()
    {
        try{
            long start=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc).Ticks;
            Require(!SocietyProgress.CanAdvance(0,1,12,10,start,start),"Too few buildings");
            Require(!SocietyProgress.CanAdvance(0,2,11,10,start,start),"Not enough wood");
            Require(!SocietyProgress.CanAdvance(0,2,12,9,start,start),"Not enough stone");
            Require(SocietyProgress.CanAdvance(0,2,12,10,start,start),"Early transition");
            Require(!SocietyProgress.CanAdvance(5,2,12,10,start,start+15*TimeSpan.TicksPerDay-1),"Modern gate before 15 days");
            Require(SocietyProgress.CanAdvance(5,2,12,10,start,start+15*TimeSpan.TicksPerDay),"Modern gate at 15 days");
            Require(!SocietyProgress.CanAdvance(6,99,99,99,start,start+30*TimeSpan.TicksPerDay),"Final era");
            var previous=JsonUtility.FromJson<CampSaveData>("{\"version\":1,\"seed\":1,\"buildings\":[{\"type\":0,\"complete\":true}]}");
            Require(previous.era==0&&previous.buildings[0].level==0&&!previous.buildings[0].upgrading,"Legacy v1 save defaults");
            Debug.Log("Far Horizon: era progression checks passed.");
            EditorUtility.DisplayDialog("Far Horizon","Проверка этапов пройдена. Время устройства может быть изменено; визуальная проверка требуется отдельно.","OK");
        }catch(Exception e){Debug.LogError(e);EditorUtility.DisplayDialog("Far Horizon",e.Message,"OK");}
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
