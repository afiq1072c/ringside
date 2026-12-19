using System;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Data;
using UnityEngine;

namespace Ringside.Presentation.Art
{
    /// <summary>
    /// Turns <see cref="ArtCanvas"/> paintings into cached Texture2D/Sprites (bilinear, clamped, non-readable).
    /// Every generated sprite is keyed by what was painted, so the same look is painted once per session.
    /// SPRITE SWAP POINT: drawn art replaces these generated sprites; callers only see Sprite.
    /// </summary>
    public static class SpriteFactory
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Runtime toggle (defaults to Balance.ArtCartoonEnabled). Off = old flat rects everywhere.</summary>
        public static bool Enabled = Balance.ArtCartoonEnabled;

        public static int CachedCount => Cache.Count;

        /// <summary>Same unlit sprite material the placeholder rig uses (null = renderer default).</summary>
        public static Material Material => PrimitiveSprites.UnlitMaterial;

        public static Color ToColor(Rgba c) => new Color(c.R, c.G, c.B, c.A);
        public static Rgba ToRgba(Color c) => new Rgba(c.r, c.g, c.b, c.a);

        /// <summary>Canvas to texture (bottom-up rows match Texture2D).</summary>
        public static Texture2D ToTexture(ArtCanvas c, string name, bool keepReadable = false)
        {
            c.BleedTransparent(CartoonPainter.Ink);
            var tex = new Texture2D(c.W, c.H, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            };
            tex.LoadRawTextureData(c.ToBytes());
            tex.Apply(false, !keepReadable);
            return tex;
        }

        /// <summary>Canvas to sprite with the pivot at the given unit-space point (e.g. the joint at (0,0)).</summary>
        public static Sprite ToSprite(ArtCanvas c, string name, V2 pivotUnits, Vector4 border = default)
        {
            var tex = ToTexture(c, name);
            var pv = c.PivotOf(pivotUnits);
            var s = Sprite.Create(tex, new Rect(0, 0, c.W, c.H), new Vector2(pv.X, pv.Y), c.Ppu, 0, SpriteMeshType.FullRect, border);
            s.name = name;
            return s;
        }

        /// <summary>Get or paint-and-cache. <paramref name="paint"/> returns the canvas and the pivot in units.</summary>
        public static Sprite Get(string key, Func<(ArtCanvas canvas, V2 pivot)> paint, Vector4 border = default)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var (canvas, pivot) = paint();
            s = ToSprite(canvas, key, pivot, border);
            Cache[key] = s;
            return s;
        }

        /// <summary>Destroy every generated texture (call between screens if memory matters; live renderers lose their art).</summary>
        public static void ClearCache()
        {
            foreach (var s in Cache.Values)
            {
                if (s == null) continue;
                var t = s.texture;
                UnityEngine.Object.Destroy(s);
                if (t != null) UnityEngine.Object.Destroy(t);
            }
            Cache.Clear();
            HeadBases.Clear();
            if (_fans != null) foreach (var f in _fans) if (f != null) UnityEngine.Object.Destroy(f);
            if (_fanAtlas != null) UnityEngine.Object.Destroy(_fanAtlas);
            _fans = null; _fanAtlas = null;
        }

        // ================================================================== looks

        public static LookSpec Spec(WrestlerLook look)
        {
            look ??= new WrestlerLook();
            var spec = new LookSpec
            {
                Skin = ToRgba(look.Skin), Primary = ToRgba(look.Primary), Secondary = ToRgba(look.Secondary), Hair = ToRgba(look.Hair),
                Build = (BodyBuild)Mathf.Clamp((int)look.ResolvedBody, 0, 3),
            };
            switch (look.Head)
            {
                case HeadVariant.Bald: spec.Style = HairStyle.Bald; break;
                case HeadVariant.Mohawk: spec.Style = HairStyle.Mohawk; break;
                case HeadVariant.LongHair: spec.Style = HairStyle.Long; break;
                case HeadVariant.Mask: spec.Style = HairStyle.Mask; break;
                case HeadVariant.Pompadour: spec.Style = HairStyle.Pompadour; break;
                default: spec.Style = HairStyle.Short; break;
            }
            return spec;
        }

        static float Ppu => Balance.ArtPixelsPerUnit;

        static readonly Dictionary<string, ArtCanvas> HeadBases = new Dictionary<string, ArtCanvas>();

        public static Sprite Head(LookSpec look, Expression ex) => Get("head|" + ex + "|" + look.Key, () =>
        {
            // Paint the base once per look, then only the face layer per expression.
            string bk = look.Key;
            if (!HeadBases.TryGetValue(bk, out var baseCanvas))
            {
                CartoonPainter.HeadBounds(look, out var x0, out var y0, out var x1, out var y1);
                baseCanvas = new ArtCanvas(x0, y0, x1, y1, Ppu);
                CartoonPainter.PaintHeadBase(baseCanvas, look, new V2(0, 0));
                if (HeadBases.Count > 32) HeadBases.Clear();
                HeadBases[bk] = baseCanvas;
            }
            var c = baseCanvas.Clone();
            CartoonPainter.PaintHeadFace(c, look, ex, new V2(0, 0));
            return (c, new V2(0, 0));
        });

        public static Sprite Torso(LookSpec look) => Get("torso|" + look.Key, () =>
        {
            CartoonPainter.TorsoBounds(look, out var x0, out var y0, out var x1, out var y1);
            var c = new ArtCanvas(x0, y0, x1, y1, Ppu);
            CartoonPainter.PaintTorso(c, look, new V2(0, 0));
            return (c, new V2(0, 0));
        });

        public static Sprite Arm(LookSpec look, bool far) => Get("arm|" + far + "|" + look.Key, () =>
        {
            CartoonPainter.ArmBounds(look, out var x0, out var y0, out var x1, out var y1);
            var c = new ArtCanvas(x0, y0, x1, y1, Ppu);
            CartoonPainter.PaintArm(c, look, far, new V2(0, 0));
            return (c, new V2(0, 0));
        });

        public static Sprite Leg(LookSpec look, bool far) => Get("leg|" + far + "|" + look.Key, () =>
        {
            CartoonPainter.LegBounds(look, out var x0, out var y0, out var x1, out var y1);
            var c = new ArtCanvas(x0, y0, x1, y1, Ppu);
            CartoonPainter.PaintLeg(c, look, far, new V2(0, 0));
            return (c, new V2(0, 0));
        });

        /// <summary>Portrait texture for UI (VisualElement backgroundImage). Cached per look + frame color.</summary>
        public static Texture2D Portrait(WrestlerLook look, Color frame, Expression ex = Expression.Angry)
        {
            var spec = Spec(look);
            var bg = ToRgba(frame);
            string key = "portrait|" + ex + "|" + spec.Key + "|" + ColorUtility.ToHtmlStringRGB(frame);
            var s = Get(key, () => (CartoonPainter.PaintPortrait(spec, ex, bg, Balance.ArtPortraitPixels), new V2(0, 0)));
            return s != null ? s.texture : null;
        }

        // ================================================================== FX

        static float FxPpu => Balance.ArtFxPixelsPerUnit;

        public static Sprite StarBurst => Get("fx|star", () => (CartoonPainter.StarBurst(FxPpu), new V2(0, 0)));
        /// <summary>Pivot at the base of the spike; 1 unit long, 1 unit tall canvas (scale y for width).</summary>
        public static Sprite SpeedSpike => Get("fx|spike", () => (CartoonPainter.SpeedSpike(64f), new V2(0, 0)));
        public static Sprite SweatDrop => Get("fx|sweat", () => (CartoonPainter.SweatDrop(FxPpu), new V2(0, 0)));
        public static Sprite DustPuff => Get("fx|dust", () => (CartoonPainter.DustPuff(FxPpu), new V2(0, -0.16f)));

        // ================================================================== generic shapes for the stage

        /// <summary>
        /// White rounded panel with dark outline and a bottom shade band, 9-sliced so it stretches to any size
        /// with a constant outline (use SpriteDrawMode.Sliced + size). Tint with SpriteRenderer.color.
        /// </summary>
        public static Sprite Panel(float radius = 0.22f) => Get("panel|" + radius.ToString("0.00"), () =>
        {
            float ppu = Balance.ArtStagePixelsPerUnit;
            float half = Mathf.Max(0.5f, radius + 0.25f);
            var c = new ArtCanvas(-half, -half, half, half, ppu);
            var shape = Shape.RoundRect(new V2(0, 0), new V2(half - 0.03f, half - 0.03f), radius);
            c.Draw(shape, new Paint
            {
                Fill = Rgba.White, Shade = CartoonPainter.ShadeOf(Rgba.White), Ink = CartoonPainter.Ink,
                Outline = Balance.ArtStageOutline, ShadeWidth = 0.14f,
            });
            return (c, new V2(0, 0));
        }, SliceBorder(radius));

        static Vector4 SliceBorder(float radius)
        {
            float ppu = Balance.ArtStagePixelsPerUnit;
            float half = Mathf.Max(0.5f, radius + 0.25f);
            int w = Mathf.CeilToInt(half * 2f * ppu);
            float b = Mathf.Min(w * 0.45f, Mathf.Ceil((radius + 0.2f) * ppu));
            return new Vector4(b, b, b, b);
        }

        /// <summary>White ellipse (or circle) with outline + cel shade at a given world size (painted at that size so the outline stays even).</summary>
        public static Sprite Blob(float w, float h, bool outline = true, bool shade = true) =>
            Get($"blob|{w:0.00}|{h:0.00}|{outline}|{shade}", () =>
            {
                float ppu = Mathf.Min(Balance.ArtStagePixelsPerUnit, 512f / Mathf.Max(w, h));
                float o = outline ? Balance.ArtStageOutline : 0f;
                var c = new ArtCanvas(-w * 0.5f - o - 0.05f, -h * 0.5f - o - 0.05f, w * 0.5f + o + 0.05f, h * 0.5f + o + 0.05f, ppu);
                c.Draw(Shape.Ellipse(new V2(0, 0), w * 0.5f, h * 0.5f), new Paint
                {
                    Fill = Rgba.White, Shade = shade ? CartoonPainter.ShadeOf(Rgba.White) : Rgba.White, Ink = CartoonPainter.Ink,
                    Outline = o, ShadeWidth = shade ? Mathf.Min(w, h) * 0.18f : 0f,
                });
                return (c, new V2(0, 0));
            });

        /// <summary>Soft vertical gradient (bottom to top), stretched by scale. For skies and light beams.</summary>
        public static Sprite Gradient(Color bottom, Color top) =>
            Get("grad|" + ColorUtility.ToHtmlStringRGBA(bottom) + "|" + ColorUtility.ToHtmlStringRGBA(top), () =>
            {
                var c = new ArtCanvas(-0.5f, -0.5f, 0.5f, 0.5f, 64f);
                c.VerticalGradient(ToRgba(bottom), ToRgba(top));
                return (c, new V2(0, 0));
            });

        /// <summary>A free-form full-color painting for a stage prop (key must describe everything painted).</summary>
        public static Sprite Prop(string key, float minX, float minY, float maxX, float maxY, Action<ArtCanvas> paint, V2 pivot, float ppu = -1f) =>
            Get("prop|" + key, () =>
            {
                var c = new ArtCanvas(minX, minY, maxX, maxY, ppu > 0 ? ppu : Balance.ArtStagePixelsPerUnit);
                paint(c);
                return (c, pivot);
            });

        // ================================================================== crowd + stage

        static Sprite[] _fans;
        static Texture2D _fanAtlas;

        /// <summary>A fan from the shared crowd atlas (one texture for the whole crowd, so it batches).</summary>
        public static Sprite Fan(int variant, bool cheer)
        {
            if (_fans == null || _fanAtlas == null)
            {
                var c = StagePainter.PaintFanAtlas();
                _fanAtlas = ToTexture(c, "RingsideFanAtlas");
                _fans = new Sprite[Balance.ArtCrowdVariants * 2];
                float ppu = c.Ppu;
                for (int v = 0; v < Balance.ArtCrowdVariants; v++)
                    for (int k = 0; k < 2; k++)
                    {
                        StagePainter.FanCell(v, k == 1, out float x0, out float y0);
                        var rect = new Rect(Mathf.Round(x0 * ppu), Mathf.Round(y0 * ppu), Mathf.Round(StagePainter.FanCellW * ppu), Mathf.Round(StagePainter.FanCellH * ppu));
                        var pivot = new Vector2(0.5f, 0.16f / StagePainter.FanCellH);
                        var s = Sprite.Create(_fanAtlas, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
                        s.name = "fan" + v + (k == 1 ? "cheer" : "");
                        _fans[v * 2 + k] = s;
                    }
            }
            int i = Mathf.Clamp(variant, 0, Balance.ArtCrowdVariants - 1) * 2 + (cheer ? 1 : 0);
            return _fans[i];
        }

        /// <summary>Sprite for a stage recipe (cached by its key).</summary>
        public static Sprite Stage(PropArt art) => Get("stage|" + art.Key, () =>
        {
            var c = new ArtCanvas(art.MinX, art.MinY, art.MaxX, art.MaxY, art.Ppu);
            art.Paint?.Invoke(c);
            return (c, art.Pivot);
        });

        // ================================================================== renderer helper

        public static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            var mat = Material;
            if (mat != null) sr.sharedMaterial = mat;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>A 9-sliced tinted panel of the given world size centred on (x, y).</summary>
        public static SpriteRenderer SlicedPanel(Transform parent, string name, float x, float y, float w, float h, Color color, int order, float radius = 0.22f)
        {
            var sr = Renderer(parent, name, Panel(radius), color, order);
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(Mathf.Max(0.05f, w), Mathf.Max(0.05f, h));
            sr.transform.localPosition = new Vector3(x, y, 0f);
            return sr;
        }
    }
}
