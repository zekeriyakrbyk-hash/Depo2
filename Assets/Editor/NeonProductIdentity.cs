using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Enforces the Android identity and broad device compatibility before every Unity build.
/// Keep the package ID and signing configuration stable for Play Store updates.
/// </summary>
[InitializeOnLoad]
public sealed class NeonProductIdentity : IPreprocessBuildWithReport
{
    public const string OfficialGameName = "Neon Sprint 3D";
    public const string OfficialAndroidPackageId = "com.neonsprint.threed";
    public const int OfficialAndroidVersionCode = 43;
    public const string OfficialVersionName = "1.1.3";
    public const AndroidSdkVersions MinimumAndroidVersion = AndroidSdkVersions.AndroidApiLevel26;
    public const AndroidArchitecture SupportedAndroidArchitectures =
        AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

    static NeonProductIdentity()
    {
        EditorApplication.delayCall += ApplyOfficialIdentity;
    }

    public int callbackOrder => -1000;

    [MenuItem("Tools/Neon Sprint 3D/Apply Official Android Settings")]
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

        if (PlayerSettings.bundleVersion != OfficialVersionName)
        {
            PlayerSettings.bundleVersion = OfficialVersionName;
            Debug.Log("[Neon Sprint 3D] Version name set to: " + OfficialVersionName);
        }

        if (PlayerSettings.Android.bundleVersionCode != OfficialAndroidVersionCode)
        {
            PlayerSettings.Android.bundleVersionCode = OfficialAndroidVersionCode;
            Debug.Log("[Neon Sprint 3D] Android versionCode set to: " + OfficialAndroidVersionCode);
        }

        if (PlayerSettings.Android.minSdkVersion != MinimumAndroidVersion)
        {
            PlayerSettings.Android.minSdkVersion = MinimumAndroidVersion;
            Debug.Log("[Neon Sprint 3D] Android minimum SDK set to API 26 to preserve the project's stated baseline.");
        }

        if (PlayerSettings.Android.targetArchitectures != SupportedAndroidArchitectures)
        {
            PlayerSettings.Android.targetArchitectures = SupportedAndroidArchitectures;
            Debug.Log("[Neon Sprint 3D] Android architectures enabled: ARMv7 + ARM64.");
        }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;

        ApplyOfficialIdentity();

        bool identityValid =
            PlayerSettings.productName == OfficialGameName &&
            PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) == OfficialAndroidPackageId &&
            PlayerSettings.Android.bundleVersionCode == OfficialAndroidVersionCode &&
            PlayerSettings.bundleVersion == OfficialVersionName;

        bool compatibilityValid =
            PlayerSettings.Android.minSdkVersion == MinimumAndroidVersion &&
            PlayerSettings.Android.targetArchitectures == SupportedAndroidArchitectures;

        if (!identityValid || !compatibilityValid)
        {
            throw new BuildFailedException(
                "Android build settings did not match Neon Sprint 3D requirements. " +
                "Expected package " + OfficialAndroidPackageId +
                ", versionCode " + OfficialAndroidVersionCode +
                ", versionName " + OfficialVersionName +
                ", minimum API 26, and ARMv7 + ARM64 architectures.");
        }
    }
}
