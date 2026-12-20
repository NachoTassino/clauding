using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CraftBuild
{
    public static void Build()
    {
        Prepare();
        Run("Build/Game.exe", BuildTarget.StandaloneWindows64);
    }

    // the phone version: a web page, in Build/Web
    public static void BuildWeb()
    {
        Prepare();
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        if (System.IO.Directory.Exists("Build/Web")) System.IO.Directory.Delete("Build/Web", true);
        PlayerSettings.WebGL.wasm2023 = false;                  // with it on, every touch throws SuspendError (Unity bug)
        Run("Build/Web", BuildTarget.WebGL);
        // our own page: fills the screen and caps the pixel count
        System.IO.File.Copy("Assets/Editor/phone.html", "Build/Web/index.html", true);
        const string data = "Build/Web/Build/Web.data";
        System.IO.File.WriteAllText(data + ".txt", System.Convert.ToBase64String(System.IO.File.ReadAllBytes(data)));
        System.IO.File.Delete(data);
        if (System.IO.Directory.Exists("Build/Web/TemplateData")) System.IO.Directory.Delete("Build/Web/TemplateData", true);
    }

    static void Run(string path, BuildTarget target)
    {
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    static void Prepare()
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
}
