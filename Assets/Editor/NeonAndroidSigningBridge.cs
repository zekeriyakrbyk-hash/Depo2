#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace NeonSprint.Editor
{
    /// <summary>
    /// Imports the existing Android upload-key settings from the local, git-ignored
    /// android/key.properties file into Unity Player Settings. Passwords are never logged.
    /// </summary>
    public static class NeonAndroidSigningBridge
    {
        const string ApplicationId = "com.neonsprint.threed";
        const string PropertiesPath = "android/key.properties";

        [MenuItem("Tools/Neon Sprint/Import Existing Android Signing")]
        public static void ImportFromLegacyProperties()
        {
            string propertiesFile = Path.GetFullPath(PropertiesPath);
            if (!File.Exists(propertiesFile))
                throw new BuildFailedException(
                    "Existing signing properties were not found at android/key.properties. " +
                    "Create this local file using the existing upload-key values; do not commit it.");

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rawLine in File.ReadAllLines(propertiesFile))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("!"))
                    continue;

                int separator = line.IndexOf('=');
                if (separator < 0) separator = line.IndexOf(':');
                if (separator <= 0) continue;

                string key = line.Substring(0, separator).Trim();
                string value = line.Substring(separator + 1).Trim();
                values[key] = value;
            }

            string storeFile = Get(values, "storeFile");
            string storePassword = Get(values, "storePassword");
            string keyAlias = Get(values, "keyAlias");
            string keyPassword = Get(values, "keyPassword");

            if (string.IsNullOrWhiteSpace(storePassword) ||
                string.IsNullOrWhiteSpace(keyAlias) ||
                string.IsNullOrWhiteSpace(keyPassword))
                throw new BuildFailedException(
                    "android/key.properties is missing storePassword, keyAlias or keyPassword. " +
                    "No signing settings were changed.");

            string keystorePath = ResolveKeystore(storeFile);
            if (!File.Exists(keystorePath))
                throw new BuildFailedException(
                    "The configured upload keystore could not be found. Expected the existing file " +
                    "android/app/NeonRun.jks or the path configured by storeFile.");

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, ApplicationId);
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = storePassword;
            PlayerSettings.Android.keyaliasName = keyAlias;
            PlayerSettings.Android.keyaliasPass = keyPassword;

            Debug.Log("Existing Android application ID and local upload signing settings were imported into Unity. Secret values were not logged.");
        }

        static string Get(Dictionary<string, string> values, string key)
        {
            return values.TryGetValue(key, out string value) ? value : string.Empty;
        }

        static string ResolveKeystore(string configuredPath)
        {
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(configuredPath))
            {
                candidates.Add(configuredPath);
                candidates.Add(Path.Combine("android", configuredPath));
                candidates.Add(Path.Combine("android", "app", Path.GetFileName(configuredPath)));
            }

            candidates.Add(Path.Combine("android", "app", "NeonRun.jks"));
            foreach (string candidate in candidates)
            {
                string fullPath = Path.GetFullPath(candidate);
                if (File.Exists(fullPath)) return fullPath;
            }

            return Path.GetFullPath(candidates[candidates.Count - 1]);
        }
    }
}
#endif
