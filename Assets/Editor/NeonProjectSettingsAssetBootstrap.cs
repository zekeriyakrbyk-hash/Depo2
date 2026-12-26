using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Requests Unity Editor to persist the project's official Android PlayerSettings,
/// then verifies whether Unity has generated ProjectSettings/ProjectSettings.asset.
/// This script deliberately does not read, write, reset, or replace keystore credentials.
/// </summary>
public static class NeonProjectSettingsAssetBootstrap
{
    const string ProjectSettingsAssetPath = "ProjectSettings/ProjectSettings.asset";

    [MenuItem("Tools/Neon Sprint 3D/Create or Verify Project Settings Asset")]
    public static void CreateOrVerify()
    {
        // Reuse the project's single source of truth for product/package/version/API settings.
        NeonProductIdentity.ApplyOfficialIdentity();

        // Save imported/modified Unity assets. PlayerSettings themselves are serialized by
        // Unity Editor into ProjectSettings; no hand-written YAML is generated here.
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorApplication.delayCall += VerifyAfterEditorSave;
        Debug.Log("[Neon Sprint 3D] Official PlayerSettings were applied. Unity Editor will now be checked for its native ProjectSettings asset.");
    }

    static void VerifyAfterEditorSave()
    {
        string fullPath = Path.GetFullPath(ProjectSettingsAssetPath);
        if (File.Exists(fullPath))
        {
            Debug.Log("[Neon Sprint 3D] VERIFIED: Unity's native ProjectSettings/ProjectSettings.asset exists. Package identity and version values were applied by NeonProductIdentity. Android signing credentials were not changed.");
            return;
        }

        Debug.LogError("[Neon Sprint 3D] ProjectSettings/ProjectSettings.asset is still missing. This script will not fabricate Unity's serialized settings file. Open the project in the matching Unity Editor, open Edit > Project Settings > Player, confirm the Neon Sprint 3D Android identity, then close Unity normally so the Editor can serialize its native project settings. Do not change Publishing Settings or keystore fields.");
    }
}
