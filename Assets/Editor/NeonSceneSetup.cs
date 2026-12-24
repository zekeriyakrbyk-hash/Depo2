using NeonSprint;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NeonSceneSetup
{
    [MenuItem("Araclar/Neon Sprint/Ana Sahneyi Olustur")]
    public static void Create()
    {
        // Keep legacy touch/keyboard input available in the generated Android player.
        PlayerSettings.activeInputHandler = PlayerSettings.ActiveInputHandler.InputManager;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.neonsprint.threed");

        // Klasörleri oluştur ve Unity'ye tanıt
        System.IO.Directory.CreateDirectory("Assets/Resources");
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();

        // Additive mode keeps existing and unsaved user scenes untouched.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(0, 5, 11);
        cam.transform.rotation = Quaternion.Euler(18, 180, 0);
        cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        cam.GetComponent<Camera>().backgroundColor = new Color(.03f, .02f, .08f);

        CreateEnvironment();

        var light = new GameObject("Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, 150, 0);

        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Runner";
        player.transform.position = new Vector3(0, 0, 3);
        var runner = player.AddComponent<NeonRunnerController>();
        var cameraFollow = cam.AddComponent<NeonCameraFollow>();
        cameraFollow.target = player.transform;

        var root = new GameObject("GameManager");
        var store = root.AddComponent<NeonCosmeticStore>();
        root.AddComponent<NeonAudioSettings>();
        var radioAudio = root.AddComponent<AudioSource>();
        radioAudio.playOnAwake = false;
        radioAudio.loop = true;
        radioAudio.spatialBlend = 0f;
        var radio = root.AddComponent<NeonRadioManager>();
        radio.audioSource = radioAudio;
        var manager = root.AddComponent<NeonGameManager>();
        manager.runner = runner;
        manager.store = store;
        var input = root.AddComponent<NeonInputController>();
        input.manager = manager;
        input.runner = runner;

        var hud = root.AddComponent<NeonRuntimeUI>();
        hud.manager = manager;
        hud.store = store;
        hud.audioSettings = root.GetComponent<NeonAudioSettings>();
        hud.radio = radio;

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

    static void CreateEnvironment()
    {
        Material road = MakeMaterial("Road", new Color(0.075f, 0.09f, 0.12f));
        Material sidewalk = MakeMaterial("Sidewalk", new Color(0.34f, 0.39f, 0.43f));
        Material stripe = MakeMaterial("LaneStripe", new Color(0.82f, 0.86f, 0.82f));
        Material[] buildingMats =
        {
            MakeMaterial("BuildingBlue", new Color(0.18f, 0.28f, 0.38f)),
            MakeMaterial("BuildingTeal", new Color(0.20f, 0.37f, 0.38f)),
            MakeMaterial("BuildingWarm", new Color(0.40f, 0.31f, 0.29f))
        };

        MakeBox("Road", new Vector3(0f, -0.30f, -28f), new Vector3(10f, 0.4f, 150f), road);
        MakeBox("LeftSidewalk", new Vector3(-6.1f, -0.16f, -28f), new Vector3(2.1f, 0.25f, 150f), sidewalk);
        MakeBox("RightSidewalk", new Vector3(6.1f, -0.16f, -28f), new Vector3(2.1f, 0.25f, 150f), sidewalk);

        for (int z = -96; z <= 24; z += 10)
        {
            MakeBox("LaneMarkL_" + z, new Vector3(-1.45f, -0.075f, z),
                new Vector3(0.07f, 0.025f, 4.2f), stripe);
            MakeBox("LaneMarkR_" + z, new Vector3(1.45f, -0.075f, z),
                new Vector3(0.07f, 0.025f, 4.2f), stripe);
        }

        for (int i = 0; i < 7; i++)
        {
            float z = -82f + i * 18f;
            float height = 7f + (i % 3) * 2.5f;
            MakeBox("Building_L_" + i, new Vector3(-9.2f, height * 0.5f - 0.2f, z),
                new Vector3(4.2f, height, 10f), buildingMats[i % buildingMats.Length]);
            MakeBox("Building_R_" + i, new Vector3(9.2f, height * 0.5f - 0.2f, z - 7f),
                new Vector3(4.2f, height + 2f, 10f), buildingMats[(i + 1) % buildingMats.Length]);
        }
    }

    static Material MakeMaterial(string name, Color color)
    {
        var shader = Shader.Find("Standard");
        if (shader == null)
            throw new System.Exception("Standard shader bulunamadı");

        const string folder = "Assets/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "Materials");

        string assetPath = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (material == null)
        {
            material = new Material(shader);
            material.name = name;
            material.color = color;
            AssetDatabase.CreateAsset(material, assetPath);
        }
        else
        {
            material.shader = shader;
            material.color = color;
            EditorUtility.SetDirty(material);
        }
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
