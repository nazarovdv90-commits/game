using System;
using UnityEditor;
using UnityEngine;

public static class SocietyProgressCheck
{
    [MenuItem("Far Horizon/Check era progression")]
    public static void Run()
    {
        try{
            Require(!SocietyProgress.CanAdvance(0,1,1,1,30,24,25,25),"Too few homes");
            Require(!SocietyProgress.CanAdvance(0,2,0,1,30,24,25,25),"Store required");
            Require(!SocietyProgress.CanAdvance(0,2,1,0,30,24,25,25),"Workshop required");
            Require(!SocietyProgress.CanAdvance(0,2,1,1,29,24,25,25),"Wood required");
            Require(!SocietyProgress.CanAdvance(0,2,1,1,30,23,25,25),"Stone required");
            Require(!SocietyProgress.CanAdvance(0,2,1,1,30,24,24,25),"Food required");
            Require(!SocietyProgress.CanAdvance(0,2,1,1,30,24,25,24),"Water required");
            Require(SocietyProgress.CanAdvance(0,2,1,1,30,24,25,25),"Early stage");
            Require(SocietyProgress.CanAdvance(5,2,1,1,60,44,50,50),"Modern stage without time gate");
            Require(!SocietyProgress.CanAdvance(6,99,99,99,999,999,999,999),"Final stage");
            var previous=JsonUtility.FromJson<CampSaveData>("{\"version\":1,\"seed\":1,\"buildings\":[{\"type\":0,\"complete\":true}]}");
            Require(previous.era==0&&previous.buildings[0].level==0&&!previous.buildings[0].upgrading,"Legacy v1 defaults");
            Debug.Log("Far Horizon: era progression checks passed.");
            EditorUtility.DisplayDialog("Far Horizon","Проверка этапов пройдена. Баланс и визуальная часть требуют отдельной проверки.","OK");
        }catch(Exception e){Debug.LogError(e);EditorUtility.DisplayDialog("Far Horizon",e.Message,"OK");}
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
