using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Android runtime diagnostics. Writes Unity errors/exceptions to Android Logcat
    /// and a bounded local log file. Keeps the display awake while the game is active.
    /// No log data is uploaded or sent to a third party.
    /// </summary>
    public sealed class NeonAndroidDiagnostics : MonoBehaviour
    {
        private const long MaxLogBytes = 256 * 1024;
        private const string LogFileName = "neon-runtime.log";
        private static NeonAndroidDiagnostics instance;
        private static readonly object fileLock = new object();

        private string LogPath
        {
            get { return Path.Combine(Application.persistentDataPath, LogFileName); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var host = new GameObject("Neon Android Diagnostics");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<NeonAndroidDiagnostics>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            Application.logMessageReceivedThreaded += HandleUnityLog;
            Application.lowMemory += HandleLowMemory;

            // Start conservatively on low-memory Android devices to reduce GPU pressure.
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            int ramMb = SystemInfo.systemMemorySize;
            int gpuMb = SystemInfo.graphicsMemorySize;
            bool lowMemoryDevice = (ramMb > 0 && ramMb <= 3072) ||
                (gpuMb > 0 && gpuMb <= 512);
            if (lowMemoryDevice)
            {
                QualitySettings.SetQualityLevel(0, true);
                Application.targetFrameRate = 30;
            }
            WriteLocal("INFO", "Device profile: RAM=" + ramMb + "MB; GPU memory=" +
                gpuMb + "MB; quality=" + QualitySettings.GetQualityLevel() +
                "; targetFPS=" + Application.targetFrameRate);

#if UNITY_ANDROID && !UNITY_EDITOR
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#endif
            WriteLocal("INFO", "Diagnostics started. Unity version=" + Application.unityVersion +
                "; platform=" + Application.platform + "; device=" + SystemInfo.deviceModel);
            Debug.Log("[NeonAndroidDiagnostics] Android diagnostics active; screen sleep disabled while the game runs.");
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                WriteLocal("INFO", "Application paused.");
            else
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
#endif
                WriteLocal("INFO", "Application resumed.");
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
#endif
            }
        }

        private void HandleLowMemory()
        {
            // Drop visual quality immediately and ask Unity to release unused assets.
            QualitySettings.SetQualityLevel(0, true);
            Application.targetFrameRate = 30;
            Resources.UnloadUnusedAssets();
            GC.Collect();
            WriteLocal("WARNING", "Android reported low memory; switched to minimum quality and requested unused-asset cleanup.");
        }

        private void HandleUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Assert &&
                type != LogType.Exception && type != LogType.Warning)
                return;

            string message = condition ?? "(empty Unity log message)";
            if (message.Length > 8000) message = message.Substring(0, 8000) + " [truncated]";
            string stack = stackTrace ?? string.Empty;
            if (stack.Length > 12000) stack = stack.Substring(0, 12000) + " [truncated]";
            WriteLocal(type.ToString().ToUpperInvariant(), message +
                (stack.Length == 0 ? string.Empty : Environment.NewLine + stack));
        }

        private void OnApplicationQuit()
        {
            WriteLocal("INFO", "Application quitting normally.");
        }

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= HandleUnityLog;
            Application.lowMemory -= HandleLowMemory;
            if (instance == this) instance = null;
        }

        private void WriteLocal(string level, string message)
        {
            try
            {
                lock (fileLock)
                {
                    string directory = Application.persistentDataPath;
                    Directory.CreateDirectory(directory);
                    string path = LogPath;
                    var info = new FileInfo(path);
                    if (info.Exists && info.Length >= MaxLogBytes)
                    {
                        string previous = path + ".old";
                        if (File.Exists(previous)) File.Delete(previous);
                        File.Move(path, previous);
                    }

                    string line = DateTime.UtcNow.ToString("O") + " [" + level + "] " +
                        (message ?? string.Empty) + Environment.NewLine;
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // Diagnostics must never interrupt gameplay if storage is unavailable.
            }
        }
    }
}
