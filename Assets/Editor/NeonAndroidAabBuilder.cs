using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NeonSprint.Editor
{
    /// <summary>
    /// Builds a Unity Android App Bundle from the Unity project.
    /// Signing credentials remain in the local Unity Editor configuration and are never written here.
    /// </summary>
    public static class NeonAndroidAabBuilder
    {
        const string ExpectedApplicationId = "com.neonsprint.threed";
        const string MainScene = "Assets/Scenes/Main.unity";
        const string DefaultOutput = "Build/Android/NeonSprint.aab";

        [MenuItem("Tools/Neon Sprint/Build Android App Bundle (AAB)")]
        public static void BuildFromEditor()
        {
            BuildAab(DefaultOutput);
        }

        // Supports: Unity -batchmode -quit -projectPath <path>
        //           -executeMethod NeonSprint.Editor.NeonAndroidAabBuilder.BuildFromCommandLine
        public static void BuildFromCommandLine()
        {
            string output = GetArgument("-neonOutput");
            BuildAab(string.IsNullOrWhiteSpace(output) ? DefaultOutput : output);
        }

        static void BuildAab(string outputPath)
        {
            NeonAndroidSigningBridge.ImportFromLegacyProperties();

            if (EditorApplication.isCompiling)
                throw new BuildFailedException("Unity is still compiling scripts. Wait for compilation to finish and retry.");

            string applicationId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (!string.Equals(applicationId, ExpectedApplicationId, StringComparison.Ordinal))
                throw new BuildFailedException("Android application ID mismatch. Expected " + ExpectedApplicationId +
                    " but found " + applicationId + ". The builder will not change it.");

            if (!PlayerSettings.Android.useCustomKeystore ||
                string.IsNullOrWhiteSpace(PlayerSettings.Android.keystoreName) ||
                string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasName))
                throw new BuildFailedException("Android upload signing is not fully configured in Unity Player Settings. " +
                    "Configure the existing authorized upload keystore before building. No signing values were changed.");

            if (!File.Exists(MainScene))
            {
                Debug.Log("Main.unity is missing; generating it from the checked-in Neon scene setup.");
                NeonSceneSetup.Create();
                AssetDatabase.Refresh();
            }

            if (!File.Exists(MainScene))
                throw new BuildFailedException("Main.unity could not be generated.");

            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int sceneIndex = scenes.FindIndex(scene => scene.path == MainScene);
            if (sceneIndex >= 0)
                scenes[sceneIndex] = new EditorBuildSettingsScene(MainScene, true);
            else
                scenes.Insert(0, new EditorBuildSettingsScene(MainScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new BuildFailedException("Could not switch Unity to Android. Confirm Android Build Support, SDK, NDK and OpenJDK modules are installed.");
            }

            string absoluteOutput = Path.GetFullPath(outputPath);
            string outputDirectory = Path.GetDirectoryName(absoluteOutput);
            if (!string.IsNullOrEmpty(outputDirectory))
                Directory.CreateDirectory(outputDirectory);

            // Build an AAB, not an APK. Existing package ID, version and signing settings are preserved.
            EditorUserBuildSettings.buildAppBundle = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = absoluteOutput,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log("Starting Neon Sprint Android App Bundle build. Output: " + absoluteOutput);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Neon Sprint AAB build failed. Result: " + summary.result +
                    "; errors: " + summary.totalErrors + "; warnings: " + summary.totalWarnings +
                    ". Review the Unity Editor build log.");

            if (!File.Exists(absoluteOutput))
                throw new BuildFailedException("Unity reported success but the expected AAB file was not found: " + absoluteOutput);

            Debug.Log("NEON SPRINT AAB BUILD SUCCEEDED. File: " + absoluteOutput +
                "; size: " + summary.totalSize + " bytes; duration: " + summary.totalTime);
        }

        static string GetArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return null;
        }
    }
}
