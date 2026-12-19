using System;
using UnityEditor;
using UnityEngine;

public static class ConstructionCheck
{
    [MenuItem("Far Horizon/Check construction rules")]
    public static void Run()
    {
        try{
            Require(ConstructionRules.CanAfford(8,4),"Exact resource balance");
            Require(!ConstructionRules.CanAfford(7,4)&&!ConstructionRules.CanAfford(8,3),"Insufficient resources");
            Require(ConstructionRules.SiteAllowed(500,500,2048,10,0,30),"Valid site");
            Require(!ConstructionRules.SiteAllowed(500,500,2048,21,0,30),"Steep slope");
            Require(!ConstructionRules.SiteAllowed(500,500,2048,10,.3f,30),"Water");
            Require(!ConstructionRules.SiteAllowed(500,500,2048,10,0,5),"Overlap");
            Require(!ConstructionRules.SiteAllowed(0,500,2048,10,0,30),"Map edge");
            Require(ConstructionRules.HaulBonus(0,true,true,true,true,true)==2,"Berry bonuses");
            Require(ConstructionRules.HaulBonus(1,true,true,true,true,true)==1,"Wood bonus");
            Require(ConstructionRules.HaulBonus(2,true,true,true,true,true)==2,"Stone bonuses");
            Require(ConstructionRules.HaulBonus(3,true,true,true,true,true)==1,"Water bonus");
            Require(ConstructionRules.HaulBonus(7,true,true,true,true,true)==0,"Unknown resource");
            Debug.Log("Far Horizon: construction rule checks passed.");
            EditorUtility.DisplayDialog("Far Horizon","Проверка правил строительства пройдена; игровой процесс требует отдельного теста.","OK");
        }catch(Exception e){Debug.LogError("Construction check: "+e);EditorUtility.DisplayDialog("Far Horizon",e.Message,"OK");}
    }
    static void Require(bool value,string text){if(!value)throw new InvalidOperationException(text);}
}
