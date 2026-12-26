using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Configures Google Mobile Ads Unity Plugin 11.8.0 for the Android GMA
/// Next-Gen SDK. The settings asset is created by the plugin's own API,
/// so Unity writes valid serialized data and its own asset metadata.
/// </summary>
[InitializeOnLoad]
public static class NeonGoogleMobileAdsSettingsBootstrap
{
    private const string TestAndroidAppId =
        "ca-app-pub-3940256099942544~3347511713";
    private const string SettingsTypeName =
        "GoogleMobileAds.Editor.GoogleMobileAdsSettings";

    static NeonGoogleMobileAdsSettingsBootstrap()
    {
        EditorApplication.delayCall += ApplySettings;
    }

    [MenuItem("Tools/Neon Sprint 3D/Apply Google Mobile Ads Next-Gen Settings")]
    public static void ApplySettings()
    {
        Type settingsType = FindSettingsType();
        if (settingsType == null)
        {
            Debug.LogError(
                "[Neon Ads] GoogleMobileAdsSettings type was not found. " +
                "Confirm Google Mobile Ads Unity Plugin 11.8.0 is installed.");
            return;
        }

        MethodInfo loadInstance = settingsType.GetMethod(
            "LoadInstance",
            BindingFlags.Static | BindingFlags.NonPublic);

        if (loadInstance == null)
        {
            Debug.LogError("[Neon Ads] Plugin LoadInstance API was not found; settings were not changed.");
            return;
        }

        object settings = loadInstance.Invoke(null, null);
        if (settings == null)
        {
            Debug.LogError("[Neon Ads] Plugin did not create its settings asset.");
            return;
        }

        // Preserve a real App ID if one has already been entered. Only supply
        // Google's test App ID when the plugin settings field is blank.
        PropertyInfo appId = settingsType.GetProperty("GoogleMobileAdsAndroidAppId");
        if (appId == null || !appId.CanRead || !appId.CanWrite)
        {
            Debug.LogError("[Neon Ads] Android App ID setting was not available.");
            return;
        }

        string currentAppId = appId.GetValue(settings, null) as string;
        if (string.IsNullOrWhiteSpace(currentAppId))
        {
            appId.SetValue(settings, TestAndroidAppId, null);
        }

        // Plugin 11.8.0 stores the two UI choices as an architecture override
        // plus the selected SDK enum: Standard=0, NextGen=1.
        PropertyInfo overrideSdk = settingsType.GetProperty("OverrideDefaultGmaAndroidSdk");
        PropertyInfo selectedSdk = settingsType.GetProperty("SelectedGmaAndroidSdk");
        if (overrideSdk == null || selectedSdk == null ||
            !overrideSdk.CanWrite || !selectedSdk.CanWrite)
        {
            Debug.LogError("[Neon Ads] Next-Gen architecture settings were not available.");
            return;
        }

        overrideSdk.SetValue(settings, true, null);
        selectedSdk.SetValue(settings, 1, null);

        EditorUtility.SetDirty(settings as UnityEngine.Object);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string finalAppId = appId.GetValue(settings, null) as string;
        bool nextGenEnabled =
            (bool)overrideSdk.GetValue(settings, null) &&
            Convert.ToInt32(selectedSdk.GetValue(settings, null)) == 1;

        if (nextGenEnabled && !string.IsNullOrWhiteSpace(finalAppId))
        {
            Debug.Log(
                "[Neon Ads] VERIFIED: GMA Next-Gen SDK enabled and Android App ID configured. " +
                "The existing App ID was preserved if it was already populated.");
        }
        else
        {
            Debug.LogError("[Neon Ads] GMA Next-Gen settings could not be verified.");
        }
    }

    private static Type FindSettingsType()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type candidate = assembly.GetType(SettingsTypeName, false);
            if (candidate != null)
                return candidate;
        }

        return null;
    }
}
