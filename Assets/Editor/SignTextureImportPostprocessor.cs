using UnityEditor;
using UnityEngine;

namespace ArSL.Editor
{
    /// <summary>
    /// Ensures all ArSL sign card images import as crisp, uncompressed UI Sprites
    /// without mipmap blur or DXT compression block artifacts.
    /// </summary>
    public class SignTextureImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.Contains("Assets/Resources/Signs/") && !normalized.Contains("Assets/Resources/Branding/"))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
