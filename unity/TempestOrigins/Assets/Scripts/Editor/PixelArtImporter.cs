#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TempestOrigins.EditorTools
{
    /// <summary>
    /// Ensures pixel-art sprite sheets under Assets/Resources/Sprites/ always import
    /// at exact original dimensions (NPOT None, Point filter, uncompressed, no mipmaps)
    /// so frame slicing never bleeds neighboring frames together.
    /// </summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            var importer = (TextureImporter)assetImporter;

            if (path.Contains("/Resources/Sprites/"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            else if (path.Contains("/Resources/Environments/"))
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }
    }
}
#endif
