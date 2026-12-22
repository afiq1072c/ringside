using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// The wrestler shown in menus: the large cutscene model painted for their look (<see cref="PortraitArt"/>).
    /// Textures are kept in memory only, so rebuilding a list doesn't repaint it.
    /// </summary>
    public static class WrestlerPortrait
    {
        const int MaxCached = 96;
        static readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();
        static readonly List<string> _recent = new List<string>();

        /// <summary>Full figure, fitted into a box of the given size, feet on its bottom edge.</summary>
        public static VisualElement Body(WrestlerLook look, Archetype archetype, string name, float width, float height) =>
            Box(Texture(look, archetype, name, false), width, height);

        /// <summary>Head and shoulders in a square.</summary>
        public static VisualElement Head(WrestlerLook look, Archetype archetype, string name, float size) =>
            Box(Texture(look, archetype, name, true), size, size);

        static VisualElement Box(Texture2D texture, float width, float height)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.width = width; box.style.height = height;
            box.style.flexShrink = 0;
            box.style.justifyContent = Justify.FlexEnd;
            box.style.alignItems = Align.Center;
            float k = Mathf.Min(width / texture.width, height / texture.height);
            var image = new Image { image = texture, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            image.style.width = texture.width * k; image.style.height = texture.height * k;
            image.style.flexShrink = 0;
            box.Add(image);
            return box;
        }

        static Texture2D Texture(WrestlerLook look, Archetype archetype, string name, bool head)
        {
            var pixel = PixelSprites.LookFrom(look, archetype, name);
            string key = (head ? "head " : "body ") + pixel.Key;
            _recent.Remove(key);
            _recent.Add(key);
            if (_cache.TryGetValue(key, out var t) && t != null) return t;
            PixelMotionAssets.EnsureLoaded();
            _cache[key] = t = PixelSprites.ToTexture(head ? PortraitArt.Head(pixel) : PortraitArt.Body(pixel), key);
            while (_recent.Count > MaxCached)
            {
                if (_cache.TryGetValue(_recent[0], out var old)) { Object.Destroy(old); _cache.Remove(_recent[0]); }
                _recent.RemoveAt(0);
            }
            return t;
        }
    }
}
