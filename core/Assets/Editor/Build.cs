using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Build
{
    public static void Windows() { Setup(); Player("Build/Core.exe", BuildTarget.StandaloneWindows64); }

    public static void Web()
    {
        Setup();
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        Player("Build-web", BuildTarget.WebGL);
    }

    static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("App").AddComponent<App>();
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        PlayerSettings.productName = "Core";
        PlayerSettings.companyName = "Corefall";
        PlayerSettings.colorSpace = ColorSpace.Gamma;                 // the colours in the table are the colours on screen
        PlayerSettings.defaultScreenWidth = 427 * 3;
        PlayerSettings.defaultScreenHeight = 242 * 3;
        PlayerSettings.defaultWebScreenWidth = 427 * 3;
        PlayerSettings.defaultWebScreenHeight = 242 * 3;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var input = settings.FindProperty("activeInputHandler");
        if (input != null) { input.intValue = 0; settings.ApplyModifiedPropertiesWithoutUndo(); }
        AssetDatabase.SaveAssets();
    }

    static void Player(string path, BuildTarget target)
    {
        var began = System.DateTime.Now;
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" }, path, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) { EditorApplication.Exit(1); return; }
        if (System.IO.File.Exists(path)) System.IO.File.SetLastWriteTime(path, began);       // Unity leaves its date alone: Tools/test.ps1 tells by it a build older than the code
    }
}
