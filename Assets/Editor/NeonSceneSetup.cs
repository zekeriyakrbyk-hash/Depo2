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
        System.IO.Directory.CreateDirectory("Assets/Resources");
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(0, 5, 11);
        cam.transform.rotation = Quaternion.Euler(18, 180, 0);
        cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        cam.GetComponent<Camera>().backgroundColor = new Color(.03f, .02f, .08f);

        var light = new GameObject("Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, 150, 0);

        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Runner";
        player.transform.position = new Vector3(0, 0, 3);
        var runner = player.AddComponent<NeonRunnerController>();

        var root = new GameObject("GameManager");
        var store = root.AddComponent<NeonCosmeticStore>();
        var manager = root.AddComponent<NeonGameManager>();
        manager.runner = runner;
        manager.store = store;
        var input = root.AddComponent<NeonInputController>();
        input.manager = manager;
        input.runner = runner;

        if (!AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Keep.mat"))
        {
            var shader = Shader.Find("Standard");
            if (shader == null)
                throw new System.Exception("Standard shader bulunamadı");
            AssetDatabase.CreateAsset(new Material(shader), "Assets/Resources/Keep.mat");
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
}
