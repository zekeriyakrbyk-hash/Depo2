using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Enforces the public Android identity before every Unity build.
/// Keep the package ID and signing configuration stable for Play Store updates.
/// </summary>
[InitializeOnLoad]
public sealed class NeonProductIdentity : IPreprocessBuildWithReport
{
    public const string OfficialGameName = "Neon Sprint 3D";
    public const string OfficialAndroidPackageId = "com.neonsprint.threed";
    public const int OfficialAndroidVersionCode = 38;

    static NeonProductIdentity()
    {
        EditorApplication.delayCall += ApplyOfficialIdentity;
    }

    public int callbackOrder => -1000;

    [MenuItem("Tools/Neon Sprint 3D/Apply Official Game Identity")]
    public static void ApplyOfficialIdentity()
    {
        if (PlayerSettings.productName != OfficialGameName)
        {
            PlayerSettings.productName = OfficialGameName;
            Debug.Log("[Neon Sprint 3D] Product name set to: " + OfficialGameName);
        }

        if (PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) != OfficialAndroidPackageId)
        {
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, OfficialAndroidPackageId);
            Debug.Log("[Neon Sprint 3D] Android package ID set to: " + OfficialAndroidPackageId);
        }

        if (PlayerSettings.Android.bundleVersionCode != OfficialAndroidVersionCode)
        {
            PlayerSettings.Android.bundleVersionCode = OfficialAndroidVersionCode;
            Debug.Log("[Neon Sprint 3D] Android versionCode set to: " + OfficialAndroidVersionCode);
        }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.Android)
        {
            ApplyOfficialIdentity();

            if (PlayerSettings.productName != OfficialGameName ||
                PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) != OfficialAndroidPackageId ||
                PlayerSettings.Android.bundleVersionCode != OfficialAndroidVersionCode)
            {
                throw new BuildFailedException(
                    "Android identity mismatch. Expected name '" + OfficialGameName +
                    "', package '" + OfficialAndroidPackageId +
                    "', and versionCode " + OfficialAndroidVersionCode + ".");
            }
        }
    }
}
