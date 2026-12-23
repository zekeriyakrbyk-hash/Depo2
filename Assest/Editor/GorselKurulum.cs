// Konum: Assets/Editor/GorselKurulum.cs
// Men羹: Araclar > Gorsel Kurulum
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GorselKurulum
{
    const string DokuKlasoru = "Assets/Art/Textures/Buildings";
    const string MalzemeKlasoru = "Assets/Art/Materials";
    const string ProfilYolu = "Assets/Art/Materials/GorselProfil.asset";

    [MenuItem("Araclar/Gorsel Kurulum")]
    static void Kur()
    {
        Directory.CreateDirectory(DokuKlasoru);
        Directory.CreateDirectory(MalzemeKlasoru);
        AssetDatabase.Refresh();

        Malzemeler();
        Isik();
        Efektler();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("G繹rsel kurulum tamamland覺. Sahneyi kaydet (Ctrl+S).");
    }

    static void Malzemeler()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { Debug.LogError("URP Lit shader bulunamad覺."); return; }

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DokuKlasoru }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            string ad = Path.GetFileNameWithoutExtension(yol);
            if (ad.ToLowerInvariant().EndsWith("_n")) continue;

            string matYolu = MalzemeKlasoru + "/" + ad + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matYolu);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matYolu);
            }

            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(yol));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.enableInstancing = true;

            // Ayn覺 adl覺 "_n" dosyas覺 varsa normal haritas覺 olarak ba�lan覺r
            string nYolu = Path.GetDirectoryName(yol).Replace('\\', '/') + "/" + ad + "_n" + Path.GetExtension(yol);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nYolu);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
        }
    }

    static void Isik()
    {
        Light gunes = null;
        foreach (var l in Object.FindObjectsOfType<Light>())
            if (l.type == LightType.Directional) { gunes = l; break; }

        if (gunes == null)
        {
            gunes = new GameObject("Gunes").AddComponent<Light>();
            gunes.type = LightType.Directional;
        }
        gunes.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        gunes.color = new Color(1f, 0.95f, 0.84f);
        gunes.intensity = 1.2f;
        gunes.shadows = LightShadows.Soft;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
        RenderSettings.fogStartDistance = 40f;
        RenderSettings.fogEndDistance = 150f;
    }

    static void Efektler()
    {
        var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilYolu);
        if (profil == null)
        {
            profil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profil, ProfilYolu);

            var bloom = profil.Add<Bloom>();
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.4f);

            var renk = profil.Add<ColorAdjustments>();
            renk.contrast.Override(12f);
            renk.saturation.Override(10f);

            var ton = profil.Add<Tonemapping>();
            ton.mode.Override(TonemappingMode.Neutral);

            foreach (var parca in profil.components)
                AssetDatabase.AddObjectToAsset(parca, profil);
            EditorUtility.SetDirty(profil);
        }

        var obje = GameObject.Find("GorselVolume") ?? new GameObject("GorselVolume");
        var volume = obje.GetComponent<Volume>();
        if (volume == null) volume = obje.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profil;

        if (Camera.main != null)
            Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }
}
