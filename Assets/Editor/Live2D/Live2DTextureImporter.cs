using UnityEditor;
using UnityEngine;

/// <summary>
/// Atlas tekstur model Cubism (Assets/Live2D/Models/**/texture_*.png, 4096x4096) harus diimpor TANPA diperkecil:
/// Unity memberi Max Size 2048 secara bawaan sehingga atlas dipotong setengah resolusi (rambut/garis tipis jadi kabur-pecah).
/// Gambar preview (*_Preview.png) diatur oleh Live2DCubismSetup.
/// </summary>
public class Live2DTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Live2D/Models/") || assetPath.EndsWith("_Preview.png")) return;
        if (!System.IO.Path.GetFileName(assetPath).StartsWith("texture_")) return;

        var imp = (TextureImporter)assetImporter;
        imp.maxTextureSize = 4096;
        imp.mipmapEnabled = false;                                   // atlas hanya diperkecil ~0.8x; mip membuat kabur
        imp.filterMode = FilterMode.Bilinear;
        imp.anisoLevel = 0;
        imp.crunchedCompression = false;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7/ASTC 4x4: nyaris tanpa kotak-kotak kompresi

        foreach (var platform in new[] { "Standalone", "Android", "iPhone" })
        {
            var ps = imp.GetPlatformTextureSettings(platform);
            ps.overridden = true;
            ps.maxTextureSize = 4096;
            ps.textureCompression = TextureImporterCompression.CompressedHQ;
            ps.compressionQuality = 100;
            ps.crunchedCompression = false;
            if (platform == "Android") ps.format = TextureImporterFormat.ASTC_4x4;
            imp.SetPlatformTextureSettings(ps);
        }
    }
}
