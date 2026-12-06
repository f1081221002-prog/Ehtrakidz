using UnityEditor;
using UnityEngine;

public class Psd2UnityPngSingle : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        // Folder Live2D (tekstur model Cubism & gambar preview premultiplied) dikelola sendiri - jangan dipaksa menjadi Sprite.
        if (assetPath.StartsWith("Assets/Live2D/")) return;

        TextureImporter importer = (TextureImporter)assetImporter;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
    }
}