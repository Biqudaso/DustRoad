using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;


public static class RoadBuild
{
    public const string Scene = "Assets/Road.unity";

    public static void EnsureModelsReadable()
    {
        foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Models" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(path);
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            if (imp != null && !imp.isReadable)
            {
                imp.isReadable = true;
                imp.SaveAndReimport();
            }
        }
    }

    public static void RefreshBuild()
    {
        AggregateMap.Generate();
        EnsureModelsReadable();
        RoadScene.Create();
        Build();
    }

    public static void Build()
    {
        if(Application.isBatchMode)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        else EditorSceneManager.OpenScene(Scene);
        PlayerSettings.companyName = "Roadside";
        PlayerSettings.productName = "Dust Road";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        var report = BuildPipeline.BuildPlayer(new []{Scene}, "Build/DustRoad.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception(report.summary.result.ToString());
    }
}












