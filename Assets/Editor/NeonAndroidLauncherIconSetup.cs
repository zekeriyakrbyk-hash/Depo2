using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public static class NeonAndroidLauncherIconSetup : IPreprocessBuildWithReport
{
    const string Folder = "Assets/Art/AppIcon";
    const string BackgroundPath = Folder + "/NeonIconBackground.png";
    const string ForegroundPath = Folder + "/NeonIconForeground.png";
    const string LegacyPath = Folder + "/NeonIcon.png";

    static NeonAndroidLauncherIconSetup()
    {
        EditorApplication.delayCall += Prepare;
    }

    public int callbackOrder => -900;

    static void Prepare()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        try
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art"))
                AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Art", "AppIcon");

            bool created = false;
            if (!File.Exists(BackgroundPath))
            {
                File.WriteAllBytes(BackgroundPath, CreatePng(false));
                created = true;
            }
            if (!File.Exists(ForegroundPath))
            {
                File.WriteAllBytes(ForegroundPath, CreatePng(true));
                created = true;
            }
            if (!File.Exists(LegacyPath))
            {
                File.WriteAllBytes(LegacyPath, CreatePng(false, true));
                created = true;
            }

            if (created)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                EditorApplication.delayCall += Apply;
            }
            else Apply();
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Neon Sprint 3D] Launcher icon setup failed: " + e);
        }
    }

    static void Apply()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        Texture2D background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
        Texture2D foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(ForegroundPath);
        Texture2D legacyTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(LegacyPath);
        if (background == null || foreground == null || legacyTexture == null)
        {
            Debug.LogWarning("[Neon Sprint 3D] Icon textures are importing; they will be applied before Android build.");
            return;
        }

        try
        {
            NamedBuildTarget target = NamedBuildTarget.Android;

            PlatformIcon[] adaptive = PlayerSettings.GetPlatformIcons(target, AndroidPlatformIconKind.Adaptive);
            for (int i = 0; i < adaptive.Length; i++)
                adaptive[i].SetTextures(new[] { background, foreground });
            if (adaptive.Length > 0)
                PlayerSettings.SetPlatformIcons(target, AndroidPlatformIconKind.Adaptive, adaptive);

            ApplySingleLayer(target, AndroidPlatformIconKind.Legacy, legacyTexture);
            ApplySingleLayer(target, AndroidPlatformIconKind.Round, legacyTexture);

            AssetDatabase.SaveAssets();
            Debug.Log("[Neon Sprint 3D] Adaptive, legacy and round Android launcher icons are configured.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Neon Sprint 3D] Android icon assignment failed. Check Android Build Support: " + e);
        }
    }

    static void ApplySingleLayer(NamedBuildTarget target, PlatformIconKind kind, Texture2D texture)
    {
        PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(target, kind);
        for (int i = 0; i < icons.Length; i++)
            icons[i].SetTexture(texture, 0);
        if (icons.Length > 0)
            PlayerSettings.SetPlatformIcons(target, kind, icons);
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.Android)
            Apply();
    }

    static byte[] CreatePng(bool foreground, bool solidBackground = false)
    {
        const int size = 512;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x - 255.5f) / 256f;
            float ny = (y - 255.5f) / 256f;

            if (!foreground)
            {
                float glow = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny) * 0.72f);
                byte r = (byte)Mathf.Lerp(7f, 27f, glow);
                byte g = (byte)Mathf.Lerp(12f, 25f, glow);
                byte b = (byte)Mathf.Lerp(34f, 82f, glow);
                pixels[y * size + x] = new Color32(r, g, b, 255);
                continue;
            }

            float d1 = DistanceToSegment(x, y, 145, 365, 145, 147);
            float d2 = DistanceToSegment(x, y, 145, 147, 367, 365);
            float d3 = DistanceToSegment(x, y, 367, 365, 367, 147);
            float distance = Mathf.Min(d1, Mathf.Min(d2, d3));
            float alpha = Mathf.Clamp01((48f - distance) / 5f);
            float core = Mathf.Clamp01((27f - distance) / 7f);
            float blend = Mathf.Clamp01((x - 130f) / 250f);
            Color cyan = new Color(0.05f, 0.92f, 1f, 1f);
            Color magenta = new Color(1f, 0.12f, 0.72f, 1f);
            Color color = Color.Lerp(cyan, magenta, blend);
            color = Color.Lerp(color * 0.55f, Color.white, core * 0.72f);
            color.a = alpha;
            pixels[y * size + x] = (Color32)color;
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        byte[] png = texture.EncodeToPNG();
        Object.DestroyImmediate(texture);
        return png;
    }

    static float DistanceToSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax;
        float dy = by - ay;
        float length = dx * dx + dy * dy;
        float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / length);
        float x = ax + t * dx;
        float y = ay + t * dy;
        float ox = px - x;
        float oy = py - y;
        return Mathf.Sqrt(ox * ox + oy * oy);
    }
}