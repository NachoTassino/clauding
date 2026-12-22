using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CraftBuild
{
    public static void Build() { Setup(); Player("Build/Game.exe", BuildTarget.StandaloneWindows64); }

    // the browser version (itch.io): a folder with index.html. One thread and no Burst there, so it runs slower than the download
    public static void BuildWeb()
    {
        Setup();
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;      // works whatever headers the host sends
        PlayerSettings.WebGL.maximumMemorySize = 4032;          // the world alone takes about half a gigabyte
        Player("Build-web", BuildTarget.WebGL);
    }

    static void Setup()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Game").AddComponent<Game>();
        RenderSettings.fog = true;              // keeps the fog shader variants in the build
        RenderSettings.fogMode = FogMode.Linear;
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };

        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.productName = "Corefall";
        PlayerSettings.companyName = "Corefall";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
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
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
