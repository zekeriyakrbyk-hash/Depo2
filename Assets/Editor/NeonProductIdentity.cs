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
    public const int OfficialAndroidVersionCode = 88;
    public const string OfficialVersionName = "1.1.88";
    public const AndroidSdkVersions MinimumAndroidVersion = AndroidSdkVersions.AndroidApiLevel26;
    public const AndroidSdkVersions TargetAndroidVersion = AndroidSdkVersions.AndroidApiLevel36;
    public const int AccelerometerUpdateFrequency = 60;
    public const AndroidApplicationEntry OfficialAndroidApplicationEntry = AndroidApplicationEntry.GameActivity;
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
        if (PlayerSettings.Android.applicationEntry != OfficialAndroidApplicationEntry)
        {
            PlayerSettings.Android.applicationEntry = OfficialAndroidApplicationEntry;
            Debug.Log("[Neon Sprint 3D] Android application entry point set to GameActivity.");
        }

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

        if (PlayerSettings.Android.targetSdkVersion != TargetAndroidVersion)
        {
            PlayerSettings.Android.targetSdkVersion = TargetAndroidVersion;
            Debug.Log("[Neon Sprint 3D] Android target SDK set to API 36.");
        }

        if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            Debug.Log("[Neon Sprint 3D] Default interface orientation set to Portrait.");
        }

        if (PlayerSettings.accelerometerFrequency != AccelerometerUpdateFrequency)
        {
            PlayerSettings.accelerometerFrequency = AccelerometerUpdateFrequency;
            Debug.Log("[Neon Sprint 3D] Accelerometer sampling enabled at 60 Hz.");
        }

        // Keep the existing custom keystore path, alias, and signing credentials untouched.
        // Unity exposes Use Custom Keystore, Keystore Name/Pass, and Key Alias Name/Pass
        // in Project Settings > Player > Android > Publishing Settings.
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
            PlayerSettings.Android.applicationEntry == OfficialAndroidApplicationEntry &&
            PlayerSettings.bundleVersion == OfficialVersionName;

        bool compatibilityValid =
            PlayerSettings.Android.minSdkVersion == MinimumAndroidVersion &&
            PlayerSettings.Android.targetSdkVersion == TargetAndroidVersion &&
            PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait &&
            PlayerSettings.accelerometerFrequency == AccelerometerUpdateFrequency &&
            PlayerSettings.Android.targetArchitectures == SupportedAndroidArchitectures;

        if (!identityValid || !compatibilityValid)
        {
            throw new BuildFailedException(
                "Android build settings did not match Neon Sprint 3D requirements. " +
                "Expected package " + OfficialAndroidPackageId +
                ", versionCode " + OfficialAndroidVersionCode +
                ", versionName " + OfficialVersionName +
                ", GameActivity entry point, minimum API 26, target API 36, Portrait orientation, 60 Hz accelerometer, " +
                "and ARMv7 + ARM64 architectures.");
        }
    }
}
