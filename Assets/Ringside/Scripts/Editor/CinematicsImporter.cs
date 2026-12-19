using UnityEditor;
using UnityEngine;

namespace Ringside.EditorTools
{
    /// <summary>
    /// Import settings for the cinematic pixel-art stills (anything under Resources/Ringside/Cinematics): Sprite, Point
    /// filter, no compression, no mipmaps, PPU 16, clamped. The repo ships no .meta files, so this keeps every fresh
    /// import crisp (the runtime loader also forces Point filtering).
    /// </summary>
    public sealed class CinematicsImporter : AssetPostprocessor
    {
        const string Folder = "/Resources/Ringside/Cinematics/";

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 16;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = false;
            ti.isReadable = false;
        }
    }
}
