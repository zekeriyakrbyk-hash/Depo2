using NeonSprint.Native;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonSprint.Editor
{
    public static class NativeRunnerSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Tools/Neon Sprint/Create Native Unity Scene")]
        public static void CreateScene()
        {
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(NativeRunnerCamera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 5.2f, -8.5f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 180f;
            camera.backgroundColor = new Color(.16f,.22f,.30f);
            camera.clearFlags = CameraClearFlags.SolidColor;

            var sunObject = new GameObject("Directional Sun", typeof(Light));
            var sun = sunObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1f,.91f,.78f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f,-28f,0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.42f,.48f,.56f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.42f,.50f,.58f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = .006f;

            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Runner_Player";
            player.transform.position = new Vector3(0f, 0f, 0f);
            player.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Runner_Material", new Color(.12f,.72f,.86f));
            var body = player.AddComponent<Rigidbody>();
            body.mass = 65f;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            var motor = player.AddComponent<NativeRunnerMotor>();

            var root = new GameObject("Native_Unity_Game");
            var world = root.AddComponent<NativeRunnerWorld>();
            var game = root.AddComponent<NativeRunnerGame>();
            game.runner = motor;
            game.world = world;
            root.AddComponent<NativeRunnerInput>();
            root.AddComponent<NativeRunnerMenu>();
            cameraObject.GetComponent<NativeRunnerCamera>().target = player.transform;

            EditorSceneManager.SaveScene(scene, ScenePath);
            var build = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = new[] { build };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Native Unity scene created with the Neon Sprint menu. Run Play Mode and Android device tests before release.");
        }

        static Material MakeMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            return new Material(shader) { name = name, color = color };
        }
    }
}