using System;
using UnityEditor;
using UnityEngine;

public static class CampSaveCheck
{
    [MenuItem("Far Horizon/Check save data")]
    public static void Run()
    {
        try{
            var rng=new WorldRandom(42);rng.Next();uint state=rng.State;int expected=rng.Next();
            var resumed=new WorldRandom(1);resumed.State=state;Require(resumed.Next()==expected,"Random state");
            var flow=new RiverFlow(new float[]{2,1,0},8,1);flow.Step(.1f);
            var restored=new RiverFlow(new float[]{2,1,0},8,1);restored.Restore(flow.CopyDepth(),flow.CopyFlux());
            flow.Step(.1f);restored.Step(.1f);Require(Math.Abs(flow.Depth(0)-restored.Depth(0))<.000001,"Flow state");
            var sample=new CampSaveData{seed=42,day=10,speedIndex=1,startedUtcTicks=DateTime.UtcNow.Ticks,randomState=state,
                residents=new[]{new SavedResident{female=true,mother=-1,intelligence=31,diseases=new[]{0,1}}},
                buildings=new[]{new SavedBuilding{type=1,work=12.5f,priorityCode=3}},rivers=new[]{new SavedRiver{depth=flow.CopyDepth(),flux=flow.CopyFlux()}}};
            var copy=JsonUtility.FromJson<CampSaveData>(JsonUtility.ToJson(sample));
            Require(copy.seed==42&&copy.day==10&&copy.speedIndex==1&&copy.residents[0].intelligence==31&&copy.buildings[0].work==12.5f&&copy.buildings[0].priorityCode==3&&copy.rivers[0].depth.Length==3,"JSON data roundtrip");
            Debug.Log("Far Horizon: save data checks passed.");EditorUtility.DisplayDialog("Far Horizon","Проверка формата сохранения пройдена. Полная загрузка мира требует проверки в игре.","OK");
        }catch(Exception e){Debug.LogError(e);EditorUtility.DisplayDialog("Far Horizon",e.Message,"OK");}
    }
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
