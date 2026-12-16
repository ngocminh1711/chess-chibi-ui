using System;
using ChibiRealms.App;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class MobileBuild
{
    const string Scene = "Assets/_Project/Scenes/Casual.unity";
    public static void Prepare()
    {
        if (!System.IO.File.Exists(Scene))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Match").AddComponent<MatchScreen>();
            EditorSceneManager.SaveScene(scene, Scene);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        PlayerSettings.companyName = "Chibi Realms";
        PlayerSettings.productName = "Chibi Realms";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.chibirealms.chess");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.chibirealms.chess");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
    }
    public static void Android() => Build(BuildTarget.Android, "Builds/Android/ChibiRealms.apk");
    public static void AndroidRelease()
    {
        MobileAssetSettings.Apply();
        Prepare();
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(new[] { Scene }, "Builds/Android/ChibiRealms-Release.apk",
            BuildTarget.Android, BuildOptions.CompressWithLz4HC);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception(report.summary.result.ToString());
        Debug.Log($"Android Release size: {report.summary.totalSize} bytes");
    }
    public static void IOS() => Build(BuildTarget.iOS, "Builds/iOS");
    static void Build(BuildTarget target, string path)
    {
        Prepare();
        var report = BuildPipeline.BuildPlayer(new[] { Scene }, path, target, BuildOptions.Development);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception(report.summary.result.ToString());
    }
}
