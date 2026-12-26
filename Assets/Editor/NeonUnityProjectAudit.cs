using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace NeonSprint.Editor
{
    /// <summary>
    /// Read-only preflight for the Unity Android migration.
    /// It deliberately never changes package ID, versioning, keystore, aliases or passwords.
    /// </summary>
    public static class NeonUnityProjectAudit
    {
        const string ExpectedApplicationId = "com.neonsprint.threed";
        const string MainScene = "Assets/Scenes/Main.unity";

        [MenuItem("Tools/Neon Sprint/Run Read-Only Project Audit")]
        public static void Run()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var passed = new List<string>();

            CheckFile("Unity main scene", MainScene, errors, passed);
            CheckFile("Scene setup generator", "Assets/Editor/NeonSceneSetup.cs", errors, passed);
            CheckFile("Build guard", "Assets/Editor/NeonUnityBuildGuard.cs", errors, passed);
            CheckFile("Runtime diagnostics", "Assets/Scripts/NeonRuntimeDiagnostics.cs", errors, passed);
            CheckFile("Android AAB builder", "Assets/Editor/NeonAndroidAabBuilder.cs", errors, passed);

            string[] gameplayFiles =
            {
                "Assets/Scripts/NeonGameManager.cs",
                "Assets/Scripts/NeonRunnerController.cs",
                "Assets/Scripts/NeonRunnerAbilities.cs",
                "Assets/Scripts/NeonTrackController.cs",
                "Assets/Scripts/NeonStageEnvironment.cs",
                "Assets/Scripts/NeonInputController.cs",
                "Assets/Scripts/NeonMenuController.cs",
                "Assets/Scripts/NeonRadioManager.cs",
                "Assets/Scripts/NeonMonetizationBridge.cs",
                "Assets/Scripts/NeonNotificationManager.cs"
            };

            foreach (string path in gameplayFiles)
                CheckFile("Gameplay component", path, errors, passed);

            string manifestPath = "Packages/manifest.json";
            if (File.Exists(manifestPath))
            {
                string manifest = File.ReadAllText(manifestPath);
                if (manifest.Contains("\"com.unity.mobile.notifications\": \"2.4.0\""))
                    passed.Add("Mobile Notifications package 2.4.0 is declared.");
                else
                    warnings.Add("Mobile Notifications 2.4.0 is not declared in Packages/manifest.json.");
            }
            else errors.Add("Packages/manifest.json is missing.");

            string applicationId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (applicationId == ExpectedApplicationId)
                passed.Add("Android application ID matches " + ExpectedApplicationId + ".");
            else
                errors.Add("Android application ID is '" + applicationId + "'; expected '" + ExpectedApplicationId + "'. No value was changed.");

            if (PlayerSettings.Android.bundleVersionCode == NeonProductIdentity.OfficialAndroidVersionCode)
                passed.Add("Android versionCode is " + NeonProductIdentity.OfficialAndroidVersionCode + ".");
            else
                errors.Add("Android versionCode is " + PlayerSettings.Android.bundleVersionCode + "; expected " + NeonProductIdentity.OfficialAndroidVersionCode + ".");

            if (PlayerSettings.Android.minSdkVersion == NeonProductIdentity.MinimumAndroidVersion)
                passed.Add("Android minimum API level is 26.");
            else
                warnings.Add("Android minimum API level differs from the configured API 26 compatibility baseline.");

            if (PlayerSettings.Android.targetSdkVersion == NeonProductIdentity.TargetAndroidVersion)
                passed.Add("Android target API level is 36.");
            else
                warnings.Add("Android target API is not 36. Run Tools > Neon Sprint 3D > Apply Official Android Settings.");

            if (PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait)
                passed.Add("Default interface orientation is Portrait.");
            else
                warnings.Add("Default interface orientation is not Portrait.");

            if (PlayerSettings.accelerometerFrequency == NeonProductIdentity.AccelerometerUpdateFrequency)
                passed.Add("Accelerometer sampling is enabled at 60 Hz.");
            else
                warnings.Add("Accelerometer sampling is not set to 60 Hz.");

            if (PlayerSettings.Android.targetArchitectures == NeonProductIdentity.SupportedAndroidArchitectures)
                passed.Add("Both ARMv7 and ARM64 architectures are enabled.");
            else
                warnings.Add("Android architectures are not set to both ARMv7 and ARM64; some existing devices may be excluded.");

            if (PlayerSettings.Android.useCustomKeystore)
            {
                if (!string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
                    passed.Add("Custom Android keystore path is configured (value not displayed).");
                else
                    warnings.Add("Custom keystore is enabled but its path is empty.");
                if (!string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
                    passed.Add("Android signing key alias is configured (value not displayed).");
                else
                    warnings.Add("Custom keystore is enabled but the key alias is empty.");
            }
            else
            {
                warnings.Add("Unity custom keystore is not enabled. Existing Play App Signing is not changed; verify the upload-key setup before producing an update AAB.");
            }

            bool mainSceneEnabled = false;
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.path == MainScene && scene.enabled) mainSceneEnabled = true;

            if (mainSceneEnabled)
                passed.Add("Main.unity is enabled in Build Settings.");
            else
                errors.Add("Main.unity is not enabled in Build Settings. Run Prepare and Validate Unity Build.");

            Debug.Log("NEON SPRINT UNITY PROJECT AUDIT\n\nPASS (" + passed.Count + ")\n- " +
                string.Join("\n- ", passed.ToArray()) + "\n\nWARNINGS (" + warnings.Count + ")\n- " +
                (warnings.Count == 0 ? "None" : string.Join("\n- ", warnings.ToArray())) +
                "\n\nERRORS (" + errors.Count + ")\n- " +
                (errors.Count == 0 ? "None" : string.Join("\n- ", errors.ToArray())));

            if (errors.Count > 0)
                Debug.LogError("Unity project audit found " + errors.Count + " blocking issue(s). See the audit report above.");
            else if (warnings.Count > 0)
                Debug.LogWarning("Unity project audit passed with " + warnings.Count + " warning(s). See the audit report above.");
            else
                Debug.Log("Unity project audit passed with no warnings.");
        }

        static void CheckFile(string label, string path, List<string> errors, List<string> passed)
        {
            if (File.Exists(path)) passed.Add(label + " exists: " + path);
            else errors.Add(label + " is missing: " + path);
        }
    }
}
