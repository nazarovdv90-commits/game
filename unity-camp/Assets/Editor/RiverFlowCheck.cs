using System;
using UnityEditor;
using UnityEngine;

// Manual test that exercises the exact runtime solver, without a test package.
public static class RiverFlowCheck
{
    [MenuItem("Far Horizon/Check river solver")]
    public static void Run()
    {
        try
        {
            var flat = new RiverFlow(new float[]{ 2, 2, 2, 2 }, 8f, 1.4f);
            for(int i=0;i<100;i++) flat.Step(.1f);
            for(int i=0;i<flat.Count;i++) Require(Math.Abs(flat.Depth(i)-1.4f)<.0001f, "Flat water changed without a slope.");
            var slope = new RiverFlow(new float[]{ 3, 2, 1, 0 }, 8f, 1.4f);
            slope.Step(.1f);
            Require(slope.Depth(3)>1.4f && slope.Depth(0)<1.4f, "Water did not move downhill.");
            float initial=0f; for(int i=0;i<slope.Count;i++)initial+=slope.Depth(i);
            for(int k=0;k<5000;k++){
                slope.Step(.1f);
                for(int i=0;i<slope.Count;i++)Require(slope.Depth(i)>=0f&&!float.IsNaN(slope.Depth(i))&&!float.IsInfinity(slope.Depth(i)),"Invalid water depth.");
            }
            float final=0f;for(int i=0;i<slope.Count;i++)final+=slope.Depth(i);
            Require(Math.Abs(final-initial)<.001f,"Water volume changed with closed boundaries.");
            Debug.Log("Far Horizon: river solver checks passed (flat, downhill, conservation, non-negative depth).");
            EditorUtility.DisplayDialog("Far Horizon", "Проверка модели воды пройдена. Это не тест отображения или производительности.", "OK");
        }
        catch(Exception e){Debug.LogError("Far Horizon river solver check failed: "+e);EditorUtility.DisplayDialog("Far Horizon", "Ошибка проверки: "+e.Message, "OK");}
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
