using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NeonProjectValidator
{
    const string MainScene = "Assets/Scenes/Main.unity";
    const string PackageId = "com.neonsprint.threed";

    [MenuItem("Araclar/Neon Sprint/Projeyi Denetle")]
    public static void Validate()
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var passed = new List<string>();

        CheckFile("Assets/Scripts/NeonGameManager.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonRunnerController.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonInputController.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonRadioManager.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonCosmeticStore.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonAudioSettings.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonAudioManager.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonWorldVisuals.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonEnvironmentScroller.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonRuntimeUI.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonEnvironmentController.cs", errors, passed);
        CheckFile("Assets/Scripts/NeonDiagnostics.cs", errors, passed);
        CheckFile("Assets/Plugins/Android/AndroidManifest.xml", errors, passed);
        CheckFile("Assets/Editor/NeonSceneSetup.cs", errors, passed);
        CheckFile("Assets/Editor/NeonAndroidBuild.cs", errors, passed);

        if (File.Exists(MainScene))
        {
            passed.Add("Ana sahne dosyası mevcut.");
            var sceneEntry = Array.Find(EditorBuildSettings.scenes, x => x.path == MainScene && x.enabled);
            if (sceneEntry == null) errors.Add("Main.unity Build Settings listesinde etkin değil.");
            else passed.Add("Ana sahne Build Settings içinde etkin.");
        }
        else
        {
            errors.Add("Ana sahne henüz yok. Önce Araclar/Neon Sprint/Ana Sahneyi Olustur komutunu çalıştır.");
        }

        string packageId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
        if (packageId == PackageId) passed.Add("Android application ID doğru: " + packageId);
        else warnings.Add("Android application ID şu anda '" + packageId + "'. Beklenen: " + PackageId);

        if (PlayerSettings.activeInputHandler == PlayerSettings.ActiveInputHandler.InputManager ||
            PlayerSettings.activeInputHandler == PlayerSettings.ActiveInputHandler.Both)
            passed.Add("Eski Input Manager etkin; mevcut dokunmatik kontroller destekleniyor.");
        else
            errors.Add("Eski Input Manager etkin değil. Dokunmatik kontrol betiği ENABLE_LEGACY_INPUT_MANAGER olmadan derlenmeyebilir.");

        if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            passed.Add("Unity Android Build Support kurulu.");
        else
            warnings.Add("Bu Unity kurulumunda Android Build Support bulunamadı.");

        CheckPackage("com.unity.modules.unitywebrequest", errors, passed);
        CheckPackage("com.unity.modules.unitywebrequestaudio", errors, passed);
        CheckPackage("com.unity.modules.audio", errors, passed);

        warnings.Add("Unity Ads/AdMob ve uygulama içi satın alma SDK'ları Unity paketlerinde henüz doğrulanmadı.");
        warnings.Add("Unity Editor C# derleme ve Android AAB testi bu menü çalıştırılmadan doğrulanmış sayılmaz.");
        warnings.Add("Mevcut Capacitor Android projesi ayrı korunur; bu kontrol onun imzalı AAB'sini değiştirmez.");

        var report = new StringBuilder();
        report.AppendLine("NEON SPRINT UNITY PROJECT CHECK");
        report.AppendLine(DateTime.UtcNow.ToString("O"));
        report.AppendLine();
        Append(report, "PASSED", passed);
        Append(report, "ERRORS", errors);
        Append(report, "WARNINGS", warnings);

        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/NeonSprint-Unity-Validation.txt"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, report.ToString(), Encoding.UTF8);

        Debug.Log("Neon Sprint kontrolü tamamlandı. Başarılı: " + passed.Count +
                  ", hata: " + errors.Count + ", uyarı: " + warnings.Count +
                  ". Rapor: " + output);

        if (errors.Count > 0) Debug.LogError(string.Join("\n", errors.ToArray()));
        if (warnings.Count > 0) Debug.LogWarning(string.Join("\n", warnings.ToArray()));
        EditorUtility.RevealInFinder(output);
    }

    static void CheckFile(string path, List<string> errors, List<string> passed)
    {
        if (File.Exists(path)) passed.Add("Dosya mevcut: " + path);
        else errors.Add("Eksik dosya: " + path);
    }

    static void CheckPackage(string packageId, List<string> errors, List<string> passed)
    {
        string manifest = "Packages/manifest.json";
        if (!File.Exists(manifest))
        {
            errors.Add("Packages/manifest.json bulunamadı.");
            return;
        }
        string contents = File.ReadAllText(manifest);
        if (contents.Contains("\"" + packageId + "\""))
            passed.Add("Unity modülü listede: " + packageId);
        else
            errors.Add("Gerekli Unity modülü manifestte yok: " + packageId);
    }

    static void Append(StringBuilder builder, string heading, List<string> values)
    {
        builder.AppendLine("[" + heading + "]");
        foreach (string value in values) builder.AppendLine("- " + value);
        builder.AppendLine();
    }
}
