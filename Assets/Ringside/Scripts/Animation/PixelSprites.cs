using System;
using System.Collections.Generic;
using Ringside.Animation.Pixel;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>
    /// Unity side of the procedural pixel art: uploads <see cref="PixelCanvas"/> images as point-filtered,
    /// uncompressed Texture2D sprites at PPU 16, and caches one sprite set per wrestler look (palette swap).
    /// </summary>
    public static class PixelSprites
    {
        /// <summary>
        /// One look's sprites. Poses are painted when first shown (a match uses only some of them), so a new
        /// opponent doesn't stall the match start and unused poses never take memory.
        /// </summary>
        public sealed class WrestlerSet
        {
            readonly Dictionary<string, Sprite> _poses = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            readonly Dictionary<string, Sprite> _flash = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            readonly Dictionary<string, Sprite> _bloody = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            readonly Dictionary<string, PixelCanvas> _canvases;
            readonly HashSet<string> _names;
            readonly PixelLook _look;

            internal WrestlerSet(PixelLook look)
            {
                _look = look;
                if (look.Referee)
                {
                    _canvases = PixelRefereePoses.PaintAll(look);
                    _names = new HashSet<string>(_canvases.Keys, StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    _canvases = new Dictionary<string, PixelCanvas>(StringComparer.OrdinalIgnoreCase);
                    _names = PixelWrestlerPainter.AllSpriteNames();
                }
            }

            string Known(string spriteName) => spriteName != null && _names.Contains(spriteName) ? spriteName : PoseNames.Idle;

            PixelCanvas Canvas(string spriteName)
            {
                if (!_canvases.TryGetValue(spriteName, out var c))
                    using (Ringside.Presentation.Hitch.Time("sprite " + spriteName)) _canvases[spriteName] = c = PixelWrestlerPainter.Paint(_look, spriteName);
                return c;
            }

            /// <summary>A pose with blood on it (hardcore matches); built on first use.</summary>
            public Sprite Bloody(string spriteName, int level)
            {
                spriteName = Known(spriteName);
                string key = level + " " + spriteName;
                if (!_bloody.TryGetValue(key, out var s))
                {
                    var c = PixelHardcorePainter.Bloodied(Canvas(spriteName), spriteName, level, _look);
                    _bloody[key] = s = ToSprite(c, "blood " + key, PivotOf(c));
                }
                return s;
            }

            public Sprite Get(string spriteName)
            {
                spriteName = Known(spriteName);
                if (!_poses.TryGetValue(spriteName, out var s))
                {
                    var c = Canvas(spriteName);
                    _poses[spriteName] = s = ToSprite(c, spriteName, PivotOf(c));
                }
                return s;
            }

            /// <summary>White silhouette of a pose (flash on heavy hits); built on first use.</summary>
            public Sprite Flash(string spriteName)
            {
                spriteName = Known(spriteName);
                if (!_flash.TryGetValue(spriteName, out var s))
                {
                    var c = Canvas(spriteName);
                    _flash[spriteName] = s = ToSprite(PixelWrestlerPainter.WhiteSilhouette(c), "flash " + spriteName, PivotOf(c));
                }
                return s;
            }

            /// <summary>Free the textures (they are not garbage collected).</summary>
            internal void Release()
            {
                foreach (var d in new[] { _poses, _flash, _bloody })
                {
                    foreach (var s in d.Values) Destroy(s);
                    d.Clear();
                }
            }
        }

        /// <summary>Looks kept painted. More than one match needs (four wrestlers and the referee), so a set on screen is never freed.</summary>
        const int MaxCachedLooks = 10;
        static readonly List<string> _recent = new List<string>();

        /// <summary>Destroy a sprite made by <see cref="ToSprite"/> together with its texture.</summary>
        public static void Destroy(Sprite s)
        {
            if (s == null) return;
            var tex = s.texture;
            UnityEngine.Object.Destroy(s);
            UnityEngine.Object.Destroy(tex);
        }

        static readonly Dictionary<string, WrestlerSet> _wrestlers = new Dictionary<string, WrestlerSet>();
        static Sprite _shadow;

        /// <summary>Pivot of a 64x64 wrestler cell: column 32, just under the foot row.</summary>
        public static Vector2 FeetPivot => new Vector2(0.5f, (Balance.PixelCell - Balance.PixelCellFootRow - 1f) / Balance.PixelCell);

        /// <summary>Feet pivot of any wrestler canvas (painted cells: same as <see cref="FeetPivot"/>; baked frames: their origin).</summary>
        public static Vector2 PivotOf(PixelCanvas c) => new Vector2(c.OriginX / (float)c.Width, (c.Height - c.OriginY - 1f) / c.Height);

        public static Texture2D ToTexture(PixelCanvas c, string name)
        {
            var tex = new Texture2D(c.Width, c.Height, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0,
            };
            var px = new Color32[c.Width * c.Height];
            for (int y = 0; y < c.Height; y++)
            {
                int src = y * c.Width, dst = (c.Height - 1 - y) * c.Width; // canvas row 0 = top, texture row 0 = bottom
                for (int x = 0; x < c.Width; x++)
                {
                    var p = c.Pixels[src + x];
                    px[dst + x] = new Color32(p.R, p.G, p.B, p.A);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        public static Sprite ToSprite(PixelCanvas c, string name, Vector2 pivot)
        {
            var s = Sprite.Create(ToTexture(c, name), new Rect(0, 0, c.Width, c.Height), pivot, Balance.PixelPPU, 0, SpriteMeshType.FullRect);
            s.name = name;
            return s;
        }

        public static Sprite Shadow => _shadow != null ? _shadow : (_shadow = ToSprite(PixelWrestlerPainter.Shadow(), "shadow", new Vector2(0.5f, 0.5f)));

        public static WrestlerSet For(PixelLook look)
        {
            string key = look.Key;
            _recent.Remove(key);
            _recent.Add(key);
            if (_wrestlers.TryGetValue(key, out var set) && set.Get(PoseNames.Idle) != null) return set;
            PixelMotionAssets.EnsureLoaded();
            _wrestlers[key] = set = new WrestlerSet(look);
            while (_recent.Count > MaxCachedLooks)
            {
                if (_wrestlers.TryGetValue(_recent[0], out var old)) { old.Release(); _wrestlers.Remove(_recent[0]); }
                _recent.RemoveAt(0);
            }
            return set;
        }

        /// <summary>Palette-swap look from a WrestlerLook (colors, head) + archetype; tights vs trunks from the name.</summary>
        public static PixelLook LookFrom(WrestlerLook look, Archetype archetype, string name)
        {
            look = look ?? new WrestlerLook();
            uint h = 2166136261;
            foreach (char ch in name ?? "") { h ^= ch; h *= 16777619; }
            Rgba C(Color c) => Rgba.FromFloats(c.r, c.g, c.b);
            bool tights = look.Gear == GearStyle.Auto ? (h >> 7) % 3 == 0 : look.Gear == GearStyle.Tights || look.Gear == GearStyle.Bodysuit;
            return new PixelLook
            {
                Skin = C(look.Skin), Trunks = C(look.Primary), Boots = C(look.Secondary), Hair = C(look.Hair),
                Head = (PixelHead)(int)look.Head, Archetype = archetype, Tights = tights,
                Singlet = look.Gear == GearStyle.Singlet || look.Gear == GearStyle.Bodysuit,
                CustomPads = look.CustomPads, Pads = look.CustomPads ? C(look.Pads) : default,
                Body = (PixelBody)(int)look.Body,
            };
        }
    }
}
