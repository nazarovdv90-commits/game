using System;
using UnityEditor;
using UnityEngine;

public static class CampTaskCheck
{
    [MenuItem("Far Horizon/Check task priorities")]
    public static void Run()
    {
        try{
            Require(!CampTaskRules.IsPreferred(0,0,0,float.MaxValue),"Paused task selected");
            Require(CampTaskRules.IsPreferred(2,1000,1,1),"High priority must win over medium");
            Require(CampTaskRules.IsPreferred(1,4,1,9),"Nearby task must win ties");
            Require(!CampTaskRules.IsPreferred(1,9,1,4),"Distant task must lose ties");
            Require(CampTaskRules.DecodePriority(0)==1,"Legacy priority");
            for(int i=0;i<=2;i++)Require(CampTaskRules.DecodePriority(CampTaskRules.EncodePriority(i))==i,"Priority roundtrip");
            Debug.Log("Far Horizon: task priority checks passed.");
            EditorUtility.DisplayDialog("Far Horizon","Проверка правил задач пройдена. Игровой сценарий требует отдельной проверки.","OK");
        }catch(Exception e){Debug.LogError(e);EditorUtility.DisplayDialog("Far Horizon",e.Message,"OK");}
    }
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
