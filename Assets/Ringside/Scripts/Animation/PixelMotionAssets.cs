using System.Collections.Generic;
using Ringside.Animation.Pixel;
using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>
    /// Loads the baked Blender frames (Resources/Ringside/PixelSprites: pixel_motion.json + palette-index atlases)
    /// into <see cref="PixelMotionLibrary.Active"/> once, when Balance.PixelUseBlenderMotion is on. A missing or bad
    /// asset leaves it null: the procedural painter then draws every sprite.
    /// </summary>
    public static class PixelMotionAssets
    {
        public const string Folder = "Ringside/PixelSprites/";
        static bool _tried;

        public static void EnsureLoaded()
        {
            if (_tried) return;
            _tried = true;
            PixelMotionLibrary.Active = null;
            LoadLarge();
            if (!Balance.PixelUseBlenderMotion) return;
            var manifest = Resources.Load<TextAsset>(Folder + "pixel_motion");
            if (manifest == null) return;
            var errors = new List<string>();
            PixelMotionLibrary.Active = PixelMotionLibrary.Load(manifest.text, LoadAtlas, errors);
            foreach (var e in errors) Debug.LogWarning("[Ringside] " + e);
        }

        /// <summary>The large cutscene wrestlers (pixel_large.json); absent or bad = cutscenes use the match sprites.</summary>
        static void LoadLarge()
        {
            PixelLargePainter.Library = null;
            var manifest = Resources.Load<TextAsset>(Folder + "pixel_large");
            if (manifest == null) return;
            var errors = new List<string>();
            PixelLargePainter.Library = PixelMotionLibrary.Load(manifest.text, LoadAtlas, errors);
            foreach (var e in errors) Debug.LogWarning("[Ringside] " + e);
        }

        static PixelMotionAtlas LoadAtlas(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var tex = Resources.Load<Texture2D>(Folder + name);
            if (tex == null) return null;
            Color32[] px;
            try { px = tex.GetPixels32(); }
            catch (UnityException e)
            {
                Debug.LogWarning("[Ringside] pixel motion atlas " + name + " is not readable: " + e.Message);
                return null;
            }
            int w = tex.width, h = tex.height;
            var rgba = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                int src = (h - 1 - y) * w; // texture row 0 = bottom, atlas row 0 = top
                for (int x = 0; x < w; x++)
                {
                    var p = px[src + x];
                    int o = (y * w + x) * 4;
                    rgba[o] = p.r; rgba[o + 1] = p.g; rgba[o + 2] = p.b; rgba[o + 3] = p.a;
                }
            }
            Resources.UnloadAsset(tex); // the bytes are copied; the texture itself is never drawn
            return new PixelMotionAtlas { Width = w, Height = h, Rgba = rgba };
        }
    }
}
