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

        // Always configure Google's Maven repository, even when another
        // post-process callback has already inserted the SDK dependency.
        EnsureGoogleMavenRepository(path);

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
        Debug.Log(
            "[Neon Ads] Added GMA Next-Gen SDK dependency " +
            RequiredDependency + " to " + modulePath);
    }
    static void EnsureGoogleMavenRepository(string unityLibraryPath)
    {
        // The GMA Next-Gen SDK is hosted in Google's Maven repository.
        // Add it to centralized repositories so the generated dependency resolves.
        // Unity versions/callback implementations may pass either the Gradle
        // project root or the unityLibrary module directory. Walk upward instead
        // of assuming the callback path is always exactly one level below root.
        string startDirectory = Path.GetFullPath(unityLibraryPath);
        string gradleRoot = null;
        DirectoryInfo current = new DirectoryInfo(startDirectory);
        for (int depth = 0; current != null && depth <= 5; depth++, current = current.Parent)
        {
            string candidate = Path.Combine(current.FullName, "settings.gradle");
            if (File.Exists(candidate))
            {
                gradleRoot = current.FullName;
                break;
            }
        }

        if (gradleRoot == null)
        {
            throw new BuildFailedException(
                "[Neon Ads] Could not locate generated settings.gradle from callback path: " +
                startDirectory + ". Google's Maven repository cannot be verified.");
        }

        string settingsPath = Path.Combine(gradleRoot, "settings.gradle");

        string settings = File.ReadAllText(settingsPath);
        int managementStart = settings.IndexOf(
            "dependencyResolutionManagement", StringComparison.Ordinal);
        if (managementStart < 0)
        {
            throw new BuildFailedException(
                "[Neon Ads] dependencyResolutionManagement is missing from settings.gradle.");
        }

        int repositoriesStart = settings.IndexOf(
            "repositories", managementStart, StringComparison.Ordinal);
        int repositoriesBrace = repositoriesStart < 0
            ? -1
            : settings.IndexOf('{', repositoriesStart);
        if (repositoriesBrace < 0)
        {
            throw new BuildFailedException(
                "[Neon Ads] Could not locate dependencyResolutionManagement.repositories.");
        }

        int blockEnd = settings.IndexOf('}', repositoriesBrace + 1);
        if (blockEnd < 0)
        {
            throw new BuildFailedException(
                "[Neon Ads] Repositories block in settings.gradle is incomplete.");
        }

        string repositoriesBlock = settings.Substring(
            repositoriesBrace, blockEnd - repositoriesBrace);
        if (!repositoriesBlock.Contains("google()"))
        {
            settings = settings.Insert(
                repositoriesBrace + 1,
                Environment.NewLine + "        google()" + Environment.NewLine);
            File.WriteAllText(settingsPath, settings);
            Debug.Log("[Neon Ads] Added Google's Maven repository to settings.gradle.");
        }
        else
        {
            Debug.Log("[Neon Ads] Google's Maven repository is already configured.");
        }
    }

}
