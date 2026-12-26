using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Enables release-only Android Java bytecode shrinking, obfuscation and optimization.
/// Unity 6000.7 uses R8 automatically when Release minification is enabled.
/// This does not obfuscate the game's C# code compiled by IL2CPP.
/// </summary>
[InitializeOnLoad]
public sealed class NeonAndroidR8Configuration : IPreprocessBuildWithReport
{
    static NeonAndroidR8Configuration()
    {
        EditorApplication.delayCall += Apply;
    }

    public int callbackOrder => -900;

    [MenuItem("Tools/Neon Sprint/Enable Android R8 Release Optimization")]
    public static void Apply()
    {
        if (!PlayerSettings.Android.minifyRelease)
        {
            PlayerSettings.Android.minifyRelease = true;
            Debug.Log("[Neon Sprint] Android Release minification enabled. Unity 6000.7 will run R8 for Java/Kotlin bytecode.");
        }

        if (PlayerSettings.Android.minifyDebug)
        {
            PlayerSettings.Android.minifyDebug = false;
            Debug.Log("[Neon Sprint] Debug minification disabled so development builds remain easier to diagnose.");
        }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;

        Apply();
        if (!PlayerSettings.Android.minifyRelease || PlayerSettings.Android.minifyDebug)
            throw new BuildFailedException("Android R8 configuration could not be applied. Release minification must be enabled and Debug minification disabled.");
    }
}
