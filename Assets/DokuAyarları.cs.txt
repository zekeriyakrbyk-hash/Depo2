// Konum: Assets/Editor/DokuAyarlari.cs
// Assets/Art/Textures altına eklenen dokuların ayarlarını otomatik yapar.
using UnityEditor;

public class DokuAyarlari : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Art/Textures/")) return;

        var imp = (TextureImporter)assetImporter;
        string ad = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();

        if (ad.EndsWith("_n")) imp.textureType = TextureImporterType.NormalMap;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.maxTextureSize = 1024;

        foreach (string platform in new[] { "Android", "iPhone" })
        {
            imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = platform,
                overridden = true,
                maxTextureSize = 1024,
                format = TextureImporterFormat.ASTC_6x6
            });
        }
    }
}
