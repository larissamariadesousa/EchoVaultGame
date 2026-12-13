// ECHO VAULT - imports every PNG in EchoVault/Resources/Sprites as crisp pixel art automatically.
// (Sprite, Single, 16 pixels per unit, Point filter, no compression, no mipmaps.)
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace EchoVault.EditorTools
{
    public class EchoVaultSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("EchoVault/Resources/Sprites/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }
    }
}
#endif
