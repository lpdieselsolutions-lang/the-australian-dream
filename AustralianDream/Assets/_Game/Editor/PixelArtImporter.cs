using UnityEditor;
using UnityEngine;

namespace AD.EditorTools
{
    /// Every PNG under _Game/Resources/Sprites or /Backgrounds is imported as crisp pixel art:
    /// point filtering, no compression, bottom-centre pivot, and a pixels-per-unit that keeps
    /// characters, items and buildings at the right size next to each other.
    public class PixelArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.Contains("/_Game/Resources/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);

            if (path.Contains("/Sprites/player/") || path.Contains("/Sprites/enemies/")) ti.spritePixelsPerUnit = 24;
            else if (path.Contains("/Sprites/items/")) ti.spritePixelsPerUnit = 30;
            else if (path.Contains("/Sprites/buildings/")) ti.spritePixelsPerUnit = 16;
            else if (path.Contains("/Backgrounds/")) { ti.spritePixelsPerUnit = 16; ti.wrapMode = TextureWrapMode.Clamp; }
            else ti.spritePixelsPerUnit = 16;
        }
    }
}
