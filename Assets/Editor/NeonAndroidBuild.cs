using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class NeonAndroidBuild
{
    [MenuItem("Araclar/Neon Sprint/Android Test APK Derle")]
    public static void BuildDevelopmentApk()
    {
        const string scenePath = "Assets/Scenes/Main.unity";
        const string outputPath = "Build/Android/NeonSprint-development.apk";

        if (!File.Exists(scenePath))
            throw new System.Exception("Ana sahne yok. Önce Ana Sahneyi Oluştur menüsünü çalıştır.");

        var scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (!scenes.Contains(scenePath))
            throw new System.Exception("Main.unity Build Settings içinde etkin değil.");

        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new System.Exception("Unity Android Build Support kurulu değil.");

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.neonsprint.threed");
        PlayerSettings.productName = "Neon Sprint 3D";
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.Development | BuildOptions.AllowDebugging
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Android test APK derlemesi başarısız: " + report.summary.result);

        Debug.Log("Android test APK hazır: " + outputPath +
                  " | Boyut: " + report.summary.totalSize +
                  " | Süre: " + report.summary.totalTime);
    }
}
