using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;
using System.IO;
public static class Pilot {
    const string PathName="Assets/Main.unity";
    [MenuItem("GamePilot/Prepare scene")]
    public static void Check(){
        if(!File.Exists(PathName)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Стоянка");
            if(!EditorSceneManager.SaveScene(scene,PathName)) throw new System.Exception("Save failed");
        } else EditorSceneManager.OpenScene(PathName);
        PlayerSettings.companyName="DalniyRubezh";
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(PathName,true)};
        PlayerSettings.productName=new DirectoryInfo(Application.dataPath).Parent.Name;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.defaultScreenWidth=1600;
        PlayerSettings.defaultScreenHeight=900;
        AssetDatabase.SaveAssets();
        Debug.Log("PILOT_CHECK_OK");
    }
    public static void Build(){
        Check();
        Directory.CreateDirectory("Build");
        var report=BuildPipeline.BuildPlayer(new[]{PathName},"Build/Game.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new System.Exception("Build failed");
        Debug.Log("PILOT_BUILD_OK");
    }
}



