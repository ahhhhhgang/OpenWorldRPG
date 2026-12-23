using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;

public static class GameSetup
{
    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/World.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/World.unity", true) };
        PlayerSettings.productName = "OpenWorldRPG";
        PlayerSettings.companyName = "OpenWorldStudio";
        AssetDatabase.SaveAssets();
    }

    public static void BuildWindows()
    {
        WorldVisualSetup.Prepare();
        if (!File.Exists("Assets/Scenes/World.unity")) CreateScene();
        Directory.CreateDirectory("Builds/Windows");
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/World.unity" }, "Builds/Windows/OpenWorldRPG.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Windows build failed: " + report.summary.result);
    }
    public static void BuildAndroid()
    {
        WorldVisualSetup.Prepare();
        EditorPrefs.SetBool("SdkUseEmbedded", false);
        EditorPrefs.SetBool("NdkUseEmbedded", false);
        EditorPrefs.SetBool("JdkUseEmbedded", false);
        EditorPrefs.SetString("AndroidSdkRoot", @"D:\Tuanjie\AndroidTools\SDK");
        EditorPrefs.SetString("AndroidNdkRoot", @"D:\Tuanjie\AndroidTools\NDK\android-ndk-r23b");
        EditorPrefs.SetString("JdkPath", @"D:\Tuanjie\AndroidTools\JDK\jdk-17.0.21.1+2");
        UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = @"D:\Tuanjie\AndroidTools\JDK\jdk-17.0.21.1+2";
        UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = @"D:\Tuanjie\AndroidTools\SDK";
        UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = @"D:\Tuanjie\AndroidTools\NDK\android-ndk-r23b";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.openworldstudio.openworldrpg");
        PlayerSettings.productName = "OpenWorldRPG";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;
        Directory.CreateDirectory("Builds/Android");
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/World.unity" }, "Builds/Android/OpenWorldRPG.apk", BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Android build failed: " + report.summary.result);
    }
}







