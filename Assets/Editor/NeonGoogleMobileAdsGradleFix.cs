using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Ensures the Google Mobile Ads GMA Next-Gen Android SDK is present in the
/// generated Gradle module. The Cloud Build log showed next-gen adapter classes
/// but the ads-mobile-sdk artifact was absent when R8 ran.
/// </summary>
public sealed class NeonGoogleMobileAdsGradleFix : IPostGenerateGradleAndroidProject
{
    const string RequiredDependency =
        "com.google.android.libraries.ads.mobile.sdk:ads-mobile-sdk:1.7.0";

    public int callbackOrder => 900;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new BuildFailedException("[Neon Ads] Gradle project path was empty.");

        string[] candidates =
        {
            Path.Combine(path, "build.gradle"),
            Path.Combine(path, "unityLibrary", "build.gradle"),
            Path.Combine(path, "launcher", "build.gradle"),
            Path.Combine(path, "..", "unityLibrary", "build.gradle"),
            Path.Combine(path, "..", "launcher", "build.gradle")
        };

        string moduleGradle = null;
        string modulePath = null;

        foreach (string candidate in candidates)
        {
            string fullPath = Path.GetFullPath(candidate);
            if (!File.Exists(fullPath))
                continue;

            string candidateText = File.ReadAllText(fullPath);
            bool isAndroidModule =
                candidateText.Contains("com.android.library") ||
                candidateText.Contains("com.android.application");

            if (!isAndroidModule)
                continue;

            // Prefer unityLibrary when the callback receives the project root.
            if (candidateText.Contains("com.android.library"))
            {
                moduleGradle = candidateText;
                modulePath = fullPath;
                break;
            }

            if (moduleGradle == null)
            {
                moduleGradle = candidateText;
                modulePath = fullPath;
            }
        }

        if (moduleGradle == null || modulePath == null)
        {
            throw new BuildFailedException(
                "[Neon Ads] Could not locate a generated Android module build.gradle " +
                "to add the GMA Next-Gen SDK dependency.");
        }

        if (moduleGradle.Contains(RequiredDependency))
        {
            Debug.Log("[Neon Ads] GMA Next-Gen SDK dependency already exists in " + modulePath);
            return;
        }

        Match dependenciesBlock = Regex.Match(
            moduleGradle,
            @"(?m)^\s*dependencies\s*\{");

        if (dependenciesBlock.Success)
        {
            int insertAt = dependenciesBlock.Index + dependenciesBlock.Length;
            moduleGradle = moduleGradle.Insert(
                insertAt,
                Environment.NewLine +
                "    implementation '" + RequiredDependency + "'" +
                Environment.NewLine);
        }
        else
        {
            moduleGradle +=
                Environment.NewLine +
                "dependencies {" + Environment.NewLine +
                "    implementation '" + RequiredDependency + "'" + Environment.NewLine +
                "}" + Environment.NewLine;
        }

        File.WriteAllText(modulePath, moduleGradle);
        EnsureGoogleMavenRepository(path);
        Debug.Log(
            "[Neon Ads] Added GMA Next-Gen SDK dependency " +
            RequiredDependency + " to " + modulePath);
    }
    static void EnsureGoogleMavenRepository(string unityLibraryPath)
    {
        // The GMA Next-Gen SDK is hosted in Google's Maven repository.
        // Unity's generated settings.gradle may use centralized repositories,
        // so adding the dependency to unityLibrary alone is not sufficient.
        string gradleRoot = Directory.GetParent(
            Path.GetFullPath(unityLibraryPath)).FullName;
        string settingsPath = Path.Combine(gradleRoot, "settings.gradle");

        if (!File.Exists(settingsPath))
        {
            throw new BuildFailedException(
                "[Neon Ads] Generated settings.gradle was not found; " +
                "cannot guarantee Google's Maven repository is configured.");
        }

        string settings = File.ReadAllText(settingsPath);
        Match repositories = Regex.Match(
            settings,
            @"(?s)dependencyResolutionManagement\\s*\\{.*?repositories\\s*\\{");

        if (repositories.Success)
        {
            string section = settings.Substring(repositories.Index, repositories.Length);
            if (!Regex.IsMatch(section, @"\\bgoogle\\s*\\("))
            {
                int insertAt = repositories.Index + repositories.Length;
                settings = settings.Insert(
                    insertAt,
                    Environment.NewLine + "        google()" + Environment.NewLine);
            }
        }
        else
        {
            // Older Unity templates can omit centralized repository management.
            Match allProjects = Regex.Match(settings, @"(?m)^\\s*allprojects\\s*\\{");
            if (!allProjects.Success)
            {
                throw new BuildFailedException(
                    "[Neon Ads] Could not locate dependencyResolutionManagement.repositories " +
                    "or allprojects in generated settings.gradle.");
            }
        }

        File.WriteAllText(settingsPath, settings);
        Debug.Log("[Neon Ads] Verified Google's Maven repository in settings.gradle.");
    }

}
