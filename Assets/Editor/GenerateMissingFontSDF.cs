using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Membuat TMP Font Asset (SDF) otomatis untuk font di Assets/Fonts-Game
/// (termasuk subfolder) yang belum punya "&lt;NamaFont&gt; SDF.asset".
///
/// OTOMATIS: setiap kali file font (.ttf / .otf) baru dimasukkan ke folder
/// Assets/Fonts-Game (atau dipindah ke sana), "&lt;NamaFont&gt; SDF.asset" langsung
/// dibuat di sebelah file font-nya. Tidak perlu menjalankan apa pun.
///
/// MANUAL (cadangan, mis. kalau SDF terhapus): menu
/// Tools > Fonts > Generate Missing SDF Font Assets, atau lewat command line:
/// Unity.exe -batchmode -quit -projectPath "&lt;path&gt;" -executeMethod GenerateMissingFontSDF.Run
///
/// Font yang SDF-nya sudah ada tidak pernah ditimpa.
///
/// Memakai TMP_FontAsset.CreateFontAsset(Font) dengan setting default
/// (point size 90, padding 9, SDFAA, atlas 1024x1024, Atlas Population
/// Mode = Dynamic) -- sama seperti font SDF yang sudah ada di folder ini,
/// jadi glyph baru otomatis ditambahkan ke atlas saat teks dengan font itu
/// benar-benar dipakai di Editor/Play mode.
/// </summary>
public static class GenerateMissingFontSDF
{
    internal const string FolderPath = "Assets/Fonts-Game";

    [MenuItem("Tools/Fonts/Generate Missing SDF Font Assets")]
    public static void Run()
    {
        AssetDatabase.Refresh();

        List<string> fontPaths = new();

        foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { FolderPath }))
            fontPaths.Add(AssetDatabase.GUIDToAssetPath(guid));

        Generate(fontPaths);
    }

    /// <summary>Buat SDF untuk daftar font yang diberikan (yang sudah punya SDF dilewati).</summary>
    internal static void Generate(List<string> fontPaths)
    {
        int created = 0;
        int skipped = 0;
        int failed = 0;

        // AssetDatabase.StartAssetEditing/StopAssetEditing sengaja tidak dipakai:
        // CreateAsset + AddObjectToAsset + ImportAsset harus langsung selesai.
        foreach (string sourcePath in fontPaths)
        {
            if (!IsFontFile(sourcePath))
                continue;

            string baseName = Path.GetFileNameWithoutExtension(sourcePath);
            string directory = Path.GetDirectoryName(sourcePath).Replace('\\', '/');
            string outputPath = $"{directory}/{baseName} SDF.asset";

            if (File.Exists(outputPath))
            {
                skipped++;
                continue;
            }

            Font font = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);

            if (font == null)
            {
                Debug.LogError($"GenerateMissingFontSDF: gagal memuat font source di '{sourcePath}'.");
                failed++;
                continue;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font);

            if (fontAsset == null)
            {
                Debug.LogError(
                    $"GenerateMissingFontSDF: TMP_FontAsset.CreateFontAsset gagal untuk '{sourcePath}'. " +
                    "Pastikan 'Include Font Data' aktif di Font Import Settings."
                );
                failed++;
                continue;
            }

            AssetDatabase.CreateAsset(fontAsset, outputPath);

            if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0)
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);

            if (fontAsset.material != null)
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(fontAsset));

            Debug.Log($"GenerateMissingFontSDF: berhasil membuat '{outputPath}'.");
            created++;
        }

        if (created > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log(
            $"GenerateMissingFontSDF: selesai. Dibuat={created}, dilewati (sudah ada)={skipped}, gagal={failed}."
        );
    }

    internal static bool IsFontFile(string assetPath)
    {
        string extension = Path.GetExtension(assetPath).ToLowerInvariant();
        return extension == ".ttf" || extension == ".otf";
    }

    internal static bool IsInsideFontFolder(string assetPath)
    {
        return assetPath.StartsWith(FolderPath + "/");
    }
}

/// <summary>
/// Mendeteksi font baru yang masuk ke Assets/Fonts-Game dan membuatkan
/// SDF-nya otomatis.
/// </summary>
internal sealed class FontImportWatcher : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        List<string> newFonts = null;

        Collect(importedAssets, ref newFonts);
        Collect(movedAssets, ref newFonts);

        if (newFonts == null)
            return;

        // Aset tidak boleh dibuat di dalam callback import; tunda sampai
        // import selesai.
        EditorApplication.delayCall += () => GenerateMissingFontSDF.Generate(newFonts);
    }

    private static void Collect(string[] assetPaths, ref List<string> result)
    {
        foreach (string assetPath in assetPaths)
        {
            if (!GenerateMissingFontSDF.IsInsideFontFolder(assetPath) || !GenerateMissingFontSDF.IsFontFile(assetPath))
                continue;

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            string directory = Path.GetDirectoryName(assetPath).Replace('\\', '/');

            // Font lama yang sekadar di-reimport: SDF-nya sudah ada, abaikan
            // supaya tidak ada pekerjaan/log sia-sia.
            if (File.Exists($"{directory}/{baseName} SDF.asset"))
                continue;

            result ??= new List<string>();
            result.Add(assetPath);
        }
    }
}
