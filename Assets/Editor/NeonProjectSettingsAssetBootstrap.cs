using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Applies the project's official Android identity through Unity PlayerSettings,
/// then checks for Unity's own serialized ProjectSettings.asset file.
/// Does not create guessed YAML and never changes keystore credentials.
/// </summary>
public static class NeonProjectSettingsAssetBootstrap
{
    private const string ProjectSettingsAssetPath = "ProjectSettings/ProjectSettings.asset";

    [MenuItem("Tools/Neon Sprint 3D/Create or Verify Project Settings Asset")]
    public static void CreateOrVerify()
    {
        // Assign the complete, known identity through Unity's API. Unity Editor,
        // not this script, owns serialization of ProjectSettings.asset.
        PlayerSettings.productName = NeonProductIdentity.OfficialGameName;
        PlayerSettings.SetApplicationIdentifier(
            BuildTargetGroup.Android,
            NeonProductIdentity.OfficialAndroidPackageId);
        PlayerSettings.bundleVersion = NeonProductIdentity.OfficialVersionName;
        PlayerSettings.Android.bundleVersionCode = NeonProductIdentity.OfficialAndroidVersionCode;
        PlayerSettings.Android.minSdkVersion = NeonProductIdentity.MinimumAndroidVersion;
        PlayerSettings.Android.targetArchitectures = NeonProductIdentity.SupportedAndroidArchitectures;

        // Save normal assets and allow the Editor to process the PlayerSettings changes.
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorApplication.delayCall += VerifyAfterEditorSave;
        Debug.Log("[Neon Sprint 3D] Official PlayerSettings were assigned. Unity Editor must serialize its native project settings; keystore settings were not read or changed.");
    }

    private static void VerifyAfterEditorSave()
    {
        string fullPath = Path.GetFullPath(ProjectSettingsAssetPath);

        if (File.Exists(fullPath))
        {
            Debug.Log("[Neon Sprint 3D] VERIFIED: ProjectSettings/ProjectSettings.asset exists. Package ID, version and Android compatibility settings were applied. Signing credentials were not changed.");
            return;
        }

        Debug.LogError("[Neon Sprint 3D] ProjectSettings.asset is still absent. This script will not fabricate Unity YAML. Open Edit > Project Settings > Player, confirm the settings, then close Unity normally to let the Editor write its native settings file. Do not change Publishing Settings or keystore fields.");
    }
}