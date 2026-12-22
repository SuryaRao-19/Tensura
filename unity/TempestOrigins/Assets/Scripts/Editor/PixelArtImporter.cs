#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TempestOrigins.EditorTools
{
    /// <summary>
    /// Ensures pixel-art sprite sheets, building sprites, and tangent-space normal maps
    /// always import cleanly (NPOT None, Point filter, uncompressed, no mipmaps).
    /// </summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            var importer = (TextureImporter)assetImporter;

            if (path.EndsWith("_n.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }

            if (path.Contains("/Resources/Sprites/") || path.Contains("/Resources/Buildings/"))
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
