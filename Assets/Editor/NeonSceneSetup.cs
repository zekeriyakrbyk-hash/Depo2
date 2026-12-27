using NeonSprint;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NeonSceneSetup
{
    [MenuItem("Araclar/Neon Sprint/Ana Sahneyi Olustur")]
    public static void Create()
    {
        // Klasörleri oluştur ve Unity'ye tanıt
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(0, 6.3f, 14.5f);
        // The runner is at +Z; the road and approaching obstacles extend toward -Z.
        // Aim down the road so the player and incoming gameplay are both visible.
        cam.transform.LookAt(new Vector3(0f, 1f, -18f));
        cam.GetComponent<Camera>().fieldOfView = 65f;
        cam.GetComponent<Camera>().nearClipPlane = 0.1f;
        cam.GetComponent<Camera>().farClipPlane = 180f;
        cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        cam.GetComponent<Camera>().backgroundColor = new Color(.03f, .02f, .08f);

        CreateEnvironment();

        var light = new GameObject("Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, 150, 0);

        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Runner";
        player.transform.position = new Vector3(0, 0, 3);
        var playerRenderer = player.GetComponent<Renderer>();
        if (playerRenderer) playerRenderer.enabled = false; // The detailed child model is rendered by NeonRunnerController.
        var playerCollider = player.GetComponent<CapsuleCollider>();
        if (playerCollider)
        {
            playerCollider.center = new Vector3(0f, .95f, 0f);
            playerCollider.height = 1.9f;
            playerCollider.radius = .38f;
        }
        var runner = player.AddComponent<NeonRunnerController>();
        var abilities = player.AddComponent<NeonRunnerAbilities>();

        var root = new GameObject("GameManager");
        var track = root.AddComponent<NeonTrackController>();
        var stageEnvironment = root.AddComponent<NeonStageEnvironment>();
        runner.track = track;
        var store = root.AddComponent<NeonCosmeticStore>();
        var manager = root.AddComponent<NeonGameManager>();
        manager.runner = runner;
        manager.abilities = abilities;
        manager.track = track;
        manager.stageEnvironment = stageEnvironment;
        manager.store = store;
        var input = root.AddComponent<NeonInputController>();
        input.manager = manager;
        input.runner = runner;
        root.AddComponent<NeonAudioSettings>();
        root.AddComponent<NeonRadioManager>();
        root.AddComponent<NeonNotificationManager>();
        root.AddComponent<NeonMonetizationBridge>();
        root.AddComponent<NeonMenuController>();
        root.AddComponent<NeonRuntimeDiagnostics>();

        const string keepPath = "Assets/Resources/Keep.mat";
        Material keep = AssetDatabase.LoadAssetAtPath<Material>(keepPath);
        if (keep == null || keep.shader == null)
        {
            Shader shader = ResolveRuntimeShader();
            if (shader == null)
                throw new System.Exception("Desteklenen bir Unity shader bulunamadı.");
            if (keep != null) AssetDatabase.DeleteAsset(keepPath);
            AssetDatabase.CreateAsset(new Material(shader) { name = "NeonRuntimeShaderKeep" }, keepPath);
            AssetDatabase.SaveAssets();
        }

        const string path = "Assets/Scenes/Main.unity";
        if (!EditorSceneManager.SaveScene(scene, path))
            throw new System.Exception("Sahne kaydedilemedi: " + path);
        // Var olan build sahnelerini silme; Main sahnesini listeye ekle veya etkinleştir.
        var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int existing = buildScenes.FindIndex(s => s.path == path);
        if (existing >= 0)
            buildScenes[existing] = new EditorBuildSettingsScene(path, true);
        else
            buildScenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    static void CreateEnvironment()
    {
        // Stage-specific 3D scenery is built by NeonStageEnvironment at runtime.
    }

    static Shader ResolveRuntimeShader()
    {
        Material keep = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Keep.mat");
        if (keep != null && keep.shader != null) return keep.shader;

        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        return shader;
    }

    static Material MakeMaterial(string name, Color color)
    {
        Shader shader = ResolveRuntimeShader();
        if (shader == null)
            throw new System.Exception("Desteklenen bir Unity shader bulunamadı.");
        var material = new Material(shader);
        material.name = name;
        material.color = color;
        return material;
    }

    static void MakeBox(string name, Vector3 position, Vector3 scale, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.position = position;
        box.transform.localScale = scale;
        var renderer = box.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
        var collider = box.GetComponent<Collider>();
        if (collider != null)
            Object.DestroyImmediate(collider);
    }
}
