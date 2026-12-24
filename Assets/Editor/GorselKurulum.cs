// Konum: Assets/Editor/GorselKurulum.cs
// Menü: Araclar > Gorsel Kurulum
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GorselKurulum
{
    const string DokuKlasoru = "Assets/Art/Textures/Buildings";
    const string MalzemeKlasoru = "Assets/Art/Materials";

    [MenuItem("Araclar/Gorsel Kurulum")]
    static void Kur()
    {
        Directory.CreateDirectory(DokuKlasoru);
        Directory.CreateDirectory(MalzemeKlasoru);
        AssetDatabase.Refresh();

        Malzemeler();
        Isik();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Görsel kurulum tamamlandı. Sahneyi kaydet (Ctrl+S).");
    }

    static void Malzemeler()
    {
        Shader standart = Shader.Find("Standard");
        if (standart == null) { Debug.LogError("Standard shader bulunamadı."); return; }

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DokuKlasoru }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            string ad = Path.GetFileNameWithoutExtension(yol);
            if (ad.ToLowerInvariant().EndsWith("_n")) continue;

            string matYolu = MalzemeKlasoru + "/" + ad + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matYolu);
            if (mat == null)
            {
                mat = new Material(standart);
                AssetDatabase.CreateAsset(mat, matYolu);
            }

            mat.shader = standart;
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(yol));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Glossiness", 0.15f);
            mat.enableInstancing = true;

            // Aynı adlı "_n" dosyası varsa normal haritası olarak bağlanır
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
        foreach (var kok in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (var l in kok.GetComponentsInChildren<Light>())
                if (l.type == LightType.Directional) { gunes = l; break; }
            if (gunes != null) break;
        }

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
}
