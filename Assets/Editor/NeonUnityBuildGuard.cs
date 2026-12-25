using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonSprint.Editor
{
    /// <summary>
    /// Prevents an Android build from silently shipping without the Unity game scene.
    /// Run Tools > Neon Sprint > Prepare and Validate Unity Build before building.
    /// </summary>
    public sealed class NeonUnityBuildGuard : IPreprocessBuildWithReport
    {
        const string MainScene = "Assets/Scenes/Main.unity";

        public int callbackOrder => 0;

        // Unity projects imported from source control may not contain a generated scene yet.
        // Bootstrap it once after the editor has finished importing scripts, so the first
        // Android build is not an empty project and the user does not need to find a menu item.
        [InitializeOnLoadMethod]
        static void ScheduleProjectBootstrap()
        {
            EditorApplication.delayCall += EnsureMainSceneExists;
        }

        static void EnsureMainSceneExists()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null)
            {
                try
                {
                    PrepareAndValidate();
                }
                catch (System.Exception exception)
                {
                    Debug.LogError("Neon Sprint scene bootstrap failed. Open Tools > Neon Sprint > Prepare and Validate Unity Build after fixing the Console error.\\n" + exception);
                }
                return;
            }

            var scenes = EditorBuildSettings.scenes.ToList();
            int index = scenes.FindIndex(s => s.path == MainScene);
            if (index < 0 || !scenes[index].enabled)
            {
                if (index >= 0) scenes[index] = new EditorBuildSettingsScene(MainScene, true);
                else scenes.Insert(0, new EditorBuildSettingsScene(MainScene, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        [MenuItem("Tools/Neon Sprint/Prepare and Validate Unity Build")]
        public static void PrepareAndValidate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene);
            if (sceneAsset == null)
            {
                NeonSceneSetup.Create();
                AssetDatabase.Refresh();
                sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene);
            }

            if (sceneAsset == null)
            {
                Debug.LogError("Unity main scene could not be created. Open the Console and resolve compile errors.");
                return;
            }

            var scenes = EditorBuildSettings.scenes.ToList();
            int index = scenes.FindIndex(s => s.path == MainScene);
            if (index >= 0) scenes[index] = new EditorBuildSettingsScene(MainScene, true);
            else scenes.Insert(0, new EditorBuildSettingsScene(MainScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Debug.Log("Unity scene is present and enabled for builds. This validates project configuration only; it does not replace Play Mode or Android device testing.");
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            bool included = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == MainScene);
            if (!included || AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null)
                throw new BuildFailedException(
                    "Neon Sprint Unity main scene is missing or disabled. Run Tools > Neon Sprint > Prepare and Validate Unity Build first.");

            if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
                throw new BuildFailedException("Assets/Scripts folder is missing.");
        }
    }
}
