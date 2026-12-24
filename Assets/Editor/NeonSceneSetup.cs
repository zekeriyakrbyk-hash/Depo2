using UnityEditor;

public static class NeonSceneSetup
{
    [MenuItem("Araclar/Neon Sprint/Ana Sahneyi Olustur")]
    public static void Create()
    {
        NeonSprint.Editor.NativeRunnerSceneBuilder.CreateScene();
    }
}
