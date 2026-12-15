using UnityEditor;
using UnityEngine;

namespace Ethrakidz.Orbitarium.EditorTools
{
    /// <summary>
    /// Aturan import tekstur planet (hanya folder Assets/Design/Orbitarium/Textures/).
    /// Berjalan SETELAH Psd2UnityPngSingle (yang memaksa semua tekstur menjadi Sprite tanpa mipmap),
    /// sehingga tekstur planet tetap Default/NormalMap dengan mipmap. File proyek lain tidak diubah.
    /// Nama file menentukan jenis: *_Normal_* = normal map, *_Masks_* = data linear, *_Height_* = peta ketinggian
    /// (satu kanal, linear), *_Detail_* = detail berulang (linear, berulang di kedua arah), selain itu = warna (sRGB).
    /// </summary>
    internal class OrbitariumTexturePostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/Design/Orbitarium/Textures/";

        public override int GetPostprocessOrder() => 1000;

        private static TextureImporterFormat AndroidFormat(bool normal, bool ring, bool height, bool detail) =>
            height ? TextureImporterFormat.EAC_R : normal || ring || detail ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;

        /// <summary>True jika setelan importer sudah sesuai aturan (dipakai builder untuk memutuskan reimport).</summary>
        public static bool Matches(TextureImporter ti, string path)
        {
            string file = System.IO.Path.GetFileName(path);
            bool normal = file.Contains("_Normal");
            bool ring = file.Contains("_Ring");
            bool sky = file.StartsWith("Sky_");
            bool height = file.Contains("_Height");
            bool detail = file.Contains("_Detail");
            var expectedType = normal ? TextureImporterType.NormalMap : height ? TextureImporterType.SingleChannel : TextureImporterType.Default;
            var expectedAlpha = ring ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            var android = ti.GetPlatformTextureSettings("Android");
            bool linearOk = !(height || detail) || !ti.sRGBTexture;
            bool wrapOk = !detail || ti.wrapModeV == TextureWrapMode.Repeat;
            if (height)
            {
                var st = new TextureImporterSettings();
                ti.ReadTextureSettings(st);
                linearOk &= st.singleChannelComponent == TextureImporterSingleChannelComponent.Red;
            }
            return ti.textureType == expectedType && ti.alphaSource == expectedAlpha && ti.mipmapEnabled == !sky
                   && (ti.textureShape == TextureImporterShape.TextureCube) == sky
                   && android.overridden && android.format == AndroidFormat(normal, ring, height, detail) && linearOk && wrapOk;
        }

        /// <summary>
        /// Gambar 2D BARU (minigame dan UI Orbitarium) langsung memakai ASTC 4x4 di Android. Bawaan proyek (ETC2) hanya bekerja bila
        /// lebar dan tinggi kelipatan 4; selain itu Unity diam-diam memakai RGBA32 tanpa kompresi. Gambar yang sudah punya setelan
        /// sendiri (.meta) tidak disentuh, supaya ikon detail yang sengaja tanpa kompresi tetap utuh.
        /// </summary>
        private void CompressNew2D(TextureImporter ti)
        {
            if (!ti.importSettingsMissing) return;
            if (!assetPath.StartsWith("Assets/Design/Mini-Game/") && !assetPath.StartsWith("Assets/Design/Orbitarium/2D UI/")) return;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = ti.maxTextureSize;
            android.format = TextureImporterFormat.ASTC_4x4;
            android.compressionQuality = 100;
            ti.SetPlatformTextureSettings(android);
        }

        private void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            if (!assetPath.StartsWith(Root)) { CompressNew2D(ti); return; }
            string file = System.IO.Path.GetFileName(assetPath);
            bool normal = file.Contains("_Normal");
            bool linear = file.Contains("_Masks");
            bool ring = file.Contains("_Ring");      // strip radial cincin (RGBA)
            bool sky = file.StartsWith("Sky_");     // skybox: cubemap dari peta lintang-bujur, sampel LOD 0, tanpa mipmap
            bool height = file.Contains("_Height"); // peta ketinggian (LOLA/MOLA): satu kanal linear, untuk bayangan relief
            bool detail = file.Contains("_Detail"); // detail dekat: RG normal + B albedo, diulang di kedua arah
            int size = sky ? 1024 : file.Contains("_4k") ? 4096 : file.Contains("_1k") ? 1024 : 2048;

            ti.textureType = normal ? TextureImporterType.NormalMap : height ? TextureImporterType.SingleChannel : TextureImporterType.Default;
            if (height)
            {
                // Kanal tunggal diambil dari R (PNG abu-abu tanpa alpha; bawaan Unity = alpha).
                var st = new TextureImporterSettings();
                ti.ReadTextureSettings(st);
                st.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
                ti.SetTextureSettings(st);
            }
            ti.textureShape = sky ? TextureImporterShape.TextureCube : TextureImporterShape.Texture2D;
            if (sky) ti.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
            ti.sRGBTexture = !normal && !linear && !height && !detail;
            ti.alphaSource = ring ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = ring;
            ti.mipmapEnabled = !sky;
            ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            ti.wrapModeU = ring ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;   // bujur menyambung tanpa seam
            ti.wrapModeV = ring || detail ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;   // kutub tidak bocor
            ti.filterMode = sky ? FilterMode.Bilinear : FilterMode.Trilinear;
            ti.anisoLevel = sky ? 1 : 2;   // langit: tanpa mipmap dan selalu tegak lurus pandangan, penyaringan lebih hanya membebani
            ti.maxTextureSize = size;
            ti.isReadable = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;

            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = size;
            android.format = AndroidFormat(normal, ring, height, detail);
            android.compressionQuality = 50;
            ti.SetPlatformTextureSettings(android);
        }
    }
}
