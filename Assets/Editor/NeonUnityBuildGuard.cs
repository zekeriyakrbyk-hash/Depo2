using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonSprint.Editor
{
    /// <summary>
    /// Ensures the generated game scene exists and is included in every Unity build.
    /// </summary>
    public sealed class NeonUnityBuildGuard : IPreprocessBuildWithReport
    {
        const string MainScene = "Assets/Scenes/Main.unity";

        public int callbackOrder => 0;

        [InitializeOnLoadMethod]
        static void ScheduleProjectBootstrap()
        {
            EditorApplication.delayCall += EnsureMainSceneExists;
        }

        static void EnsureMainSceneExists()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                PrepareAndValidate();
            }
            catch (System.Exception exception)
            {
                Debug.LogError("Neon Sprint scene bootstrap failed. Resolve the Console error before building.\n" + exception);
            }
        }

        [MenuItem("Tools/Neon Sprint/Prepare and Validate Unity Build")]
        public static void PrepareAndValidate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            // Runtime-created materials rely on shaders that Shader.Find alone does not
            // guarantee will survive Unity's player-build shader stripping. Keep a real
            // material reference in Resources so its shader is included in Android builds.
            const string keepMaterialPath = "Assets/Resources/Keep.mat";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            Material keepMaterial = AssetDatabase.LoadAssetAtPath<Material>(keepMaterialPath);
            if (keepMaterial == null || keepMaterial.shader == null)
            {
                Shader keepShader = Shader.Find("Standard");
                if (keepShader == null)
                    keepShader = Shader.Find("Universal Render Pipeline/Lit");
                if (keepShader == null)
                    throw new BuildFailedException(
                        "No supported runtime shader was found. Install/configure the project's render pipeline before building.");

                if (keepMaterial != null)
                    AssetDatabase.DeleteAsset(keepMaterialPath);
                keepMaterial = new Material(keepShader) { name = "NeonRuntimeShaderKeep" };
                AssetDatabase.CreateAsset(keepMaterial, keepMaterialPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene);
            if (sceneAsset == null)
            {
                NeonSceneSetup.Create();
                AssetDatabase.Refresh();
                sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene);
            }

            if (sceneAsset == null)
            {
                Debug.LogError("Unity main scene could not be created. Resolve script compile errors in the Console.");
                return;
            }

            var scenes = EditorBuildSettings.scenes.ToList();
            int index = scenes.FindIndex(s => s.path == MainScene);
            if (index >= 0) scenes[index] = new EditorBuildSettingsScene(MainScene, true);
            else scenes.Insert(0, new EditorBuildSettingsScene(MainScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Debug.Log("Neon Sprint main scene is present and enabled for builds.");
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            // Do this synchronously during the build callback. A delayed editor bootstrap
            // is not guaranteed to finish before Cloud Build starts the player build.
            PrepareAndValidate();

            bool included = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == MainScene);
            if (!included || AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null)
                throw new BuildFailedException(
                    "Neon Sprint main scene could not be prepared or is disabled. Check the Unity Console.");

            if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
                throw new BuildFailedException("Assets/Scripts folder is missing.");
        }
    }
}
