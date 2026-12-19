using UnityEditor;
using UnityEngine;

namespace Ringside.EditorTools
{
    /// <summary>
    /// Import settings for the baked Blender sprite atlases (Resources/Ringside/PixelSprites): the pixels are palette
    /// indices, not colors, so they must arrive byte-exact. Plain texture, read/write on (the loader reads them on the
    /// CPU), point filter, no compression, no mipmaps, linear (no sRGB conversion), no alpha bleeding, clamped.
    /// </summary>
    public sealed class PixelMotionImporter : AssetPostprocessor
    {
        const string Folder = "/Resources/Ringside/PixelSprites/";

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.isReadable = true;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.sRGBTexture = false;
            ti.alphaIsTransparency = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            var ps = ti.GetDefaultPlatformTextureSettings();
            ps.format = TextureImporterFormat.RGBA32;
            ps.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SetPlatformTextureSettings(ps);
        }
    }
}
