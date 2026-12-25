using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Keeps the official game title consistent in Unity and generated Android packages.
/// Android's generated application label is taken from PlayerSettings.productName.
/// </summary>
[InitializeOnLoad]
public sealed class NeonProductIdentity : IPreprocessBuildWithReport
{
    public const string OfficialGameName = "Neon Sprint 3D";
    public const int OfficialAndroidVersionCode = 38;

    static NeonProductIdentity()
    {
        EditorApplication.delayCall += ApplyOfficialName;
    }

    public int callbackOrder => -1000;

    [MenuItem("Tools/Neon Sprint 3D/Apply Official Game Name")]
    public static void ApplyOfficialName()
    {
        if (PlayerSettings.productName != OfficialGameName)
        {
            PlayerSettings.productName = OfficialGameName;
            Debug.Log("[Neon Sprint 3D] Unity Product Name set to: " + OfficialGameName);
        }

        if (PlayerSettings.Android.bundleVersionCode != OfficialAndroidVersionCode)
        {
            PlayerSettings.Android.bundleVersionCode = OfficialAndroidVersionCode;
            Debug.Log("[Neon Sprint 3D] Android versionCode set to: " + OfficialAndroidVersionCode);
        }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        ApplyOfficialName();

        if (PlayerSettings.productName != OfficialGameName)
        {
            throw new BuildFailedException(
                "Android package name label must be '" + OfficialGameName + "'.");
        }
    }
}
