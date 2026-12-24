using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonSprint
{
    /// <summary>
    /// Local, privacy-conscious diagnostics for Unity player errors.
    /// Reports stay on-device until the player explicitly exports them.
    /// </summary>
    public sealed class NeonDiagnostics : MonoBehaviour
    {
        private const string FileName = "neon-diagnostics.log";
        private static NeonDiagnostics instance;
        private static readonly object FileLock = new object();
        private static string LogPath => Path.Combine(Application.persistentDataPath, FileName);
        private const long MaxLogBytes = 512 * 1024;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var host = new GameObject("NeonDiagnostics");
            instance = host.AddComponent<NeonDiagnostics>();
            DontDestroyOnLoad(host);
        }

        private void OnEnable()
        {
            Application.logMessageReceivedThreaded += OnUnityLog;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Write("INFO", "Diagnostics started. Unity=" + Application.unityVersion +
                "; App=" + Application.version + "; Platform=" + Application.platform);
        }

        private void OnDisable()
        {
            Application.logMessageReceivedThreaded -= OnUnityLog;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Write("INFO", "Application paused.");
        }

        private void OnApplicationQuit()
        {
            Write("INFO", "Application quitting.");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Write("SCENE", "Loaded scene: " + scene.name + " (" + mode + ")");
        }

        private void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
                return;

            Write(type.ToString().ToUpperInvariant(), condition + Environment.NewLine + stackTrace);
        }

        public static void RecordHandledException(string area, Exception exception)
        {
            if (exception == null) return;
            Write("HANDLED/" + Safe(area), exception.ToString());
        }

        public static void AddBreadcrumb(string area, string message)
        {
            Write("BREADCRUMB/" + Safe(area), message);
        }

        public static string GetLogPath()
        {
            return LogPath;
        }

        public static void ClearLocalLog()
        {
            lock (FileLock)
            {
                try { if (File.Exists(LogPath)) File.Delete(LogPath); }
                catch (Exception ex) { Debug.LogWarning("Diagnostics clear failed: " + ex.Message); }
            }
        }

        private static string Safe(string value)
        {
            if (string.IsNullOrEmpty(value)) return "General";
            return value.Replace("\r", " ").Replace("\n", " ").Substring(0, Math.Min(value.Length, 48));
        }

        private static void Write(string category, string message)
        {
            lock (FileLock)
            {
                try
                {
                    Directory.CreateDirectory(Application.persistentDataPath);
                    var info = new FileInfo(LogPath);
                    if (info.Exists && info.Length > MaxLogBytes)
                    {
                        string previous = LogPath + ".old";
                        if (File.Exists(previous)) File.Delete(previous);
                        File.Move(LogPath, previous);
                    }

                    string entry = "[" + DateTime.UtcNow.ToString("O") + "] [" + category + "] " +
                        "Scene=" + SceneManager.GetActiveScene().name + Environment.NewLine +
                        (message ?? string.Empty) + Environment.NewLine + Environment.NewLine;
                    File.AppendAllText(LogPath, entry, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Diagnostics write failed: " + ex.Message);
                }
            }
        }
    }
}