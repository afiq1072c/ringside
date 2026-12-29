using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// Backdrops, props and colouring for the story chapters (<see cref="StoryScenes"/>), to the scale of the life-size
    /// wrestlers (about 92 px to a metre, 480x270, drawn 1:1). Three things come back all through the story: the empty
    /// chair, the red boots and the red kite. In a memory everything is grey except what is red on purpose.
    /// </summary>
    public static partial class StoryArt
    {
        const int W = PixelLargeScenery.Width, H = PixelLargeScenery.Height;
        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        public static readonly Rgba KiteRed = Rgba.Hex(0xD8262C);

        static readonly Dictionary<string, PixelCanvas> _sets = new Dictionary<string, PixelCanvas>();

        /// <summary>A backdrop by name. "grey:X" is X as a memory and "dark:X" is X with the lights off; "close:X" is X out of focus behind a face; X is one of the
        /// story sets below or a <see cref="CinePlace"/>.</summary>
        public static PixelCanvas Set(string name)
        {
            if (_sets.TryGetValue(name, out var c)) return c;
            if (_sets.Count > 10) _sets.Clear();
            int colon = name.IndexOf(':');
            if (name.StartsWith("close:", StringComparison.Ordinal)) return _sets[name] = StoryCloseUp.Backdrop(Set(name.Substring(colon + 1)));
            if (colon > 0)
            {
                c = Copy(Set(name.Substring(colon + 1)));
                Recolour(c, name.StartsWith("grey", StringComparison.Ordinal) ? (Func<Rgba, Rgba>)Grey : Dark);
                return _sets[name] = c;
            }
            switch (name)
            {
                case "hill": c = Hill(); break;
                case "sky": c = Sky(); break;
                case "lake": c = Lake(); break;
                case "kitchen": c = Kitchen(); break;
                case "ringside": c = Ringside(true, false); break;
                case "ringside_empty": c = Ringside(false, false); break;
                case "ringside_yard": c = Ringside(true, true); break;
                case "door": c = Door(); break;
                case "hotel": c = Hotel(); break;
                case "dojo_late": c = PixelArenaPainter.CloseRing(1, global::Ringside.Sim.ArenaVenue.Dojo, 1, true); break;
                case "ward": c = Ward(); break;
                case "roadside": c = Roadside(); break;
                case "dome": c = PixelArenaPainter.WideRing(3); break;
                case "black": c = new PixelCanvas(W, H); c.Clear(Rgba.Hex(0x050408)); break;
                default:
                    c = Enum.TryParse(name, out CinePlace p) ? CineStage.PlaceSet(p) : Set("black");
                    break;
            }
            return _sets[name] = c;
        }

        // ------------------------------------------------------------------ colour

        static PixelCanvas Copy(PixelCanvas s)
        {
            var c = new PixelCanvas(s.Width, s.Height) { OriginX = s.OriginX, OriginY = s.OriginY };
            Array.Copy(s.Pixels, c.Pixels, s.Pixels.Length);
            return c;
        }

        public static void Recolour(PixelCanvas c, Func<Rgba, Rgba> f)
        {
            for (int i = 0; i < c.Pixels.Length; i++) if (c.Pixels[i].A != 0) c.Pixels[i] = f(c.Pixels[i]);
        }

        /// <summary>A memory: cold grey, a little faded.</summary>
        public static Rgba Grey(Rgba p)
        {
            float l = 14f + p.Luma * 0.80f;
            return new Rgba((byte)(l * 0.95f), (byte)(l * 0.97f), (byte)Math.Min(255f, l * 1.06f), p.A);
        }

        /// <summary>A memory of somebody who wore red: the red stays.</summary>
        public static Rgba GreyKeepRed(Rgba p) => IsRed(p) ? p : Grey(p);

        /// <summary>Cloth red, its shade and its highlight; never skin or brown hair, which have more green than blue.</summary>
        static bool IsRed(Rgba p) => p.R > 60 && p.G < p.R * 0.62f && System.Math.Abs(p.G - p.B) < p.R * 0.12f;

        /// <summary>The lights are off.</summary>
        public static Rgba Dark(Rgba p) => new Rgba((byte)(p.R * 0.26f + 4), (byte)(p.G * 0.28f + 5), (byte)(p.B * 0.40f + 12), p.A);

        /// <summary>Somebody against the light: only their shape.</summary>
        public static Rgba Silhouette(Rgba p) => new Rgba(12, 10, 20, p.A);

        /// <summary>A silhouette whose red boots still catch the light.</summary>
        public static Rgba SilhouetteKeepRed(Rgba p) => IsRed(p) ? p.Shade(0.8f) : Silhouette(p);

        /// <summary>A smaller copy of a sprite with hard pixels: each new pixel takes the commonest colour under it, and
        /// the outline is kept.</summary>
        public static PixelCanvas Shrink(PixelCanvas s, float k)
        {
            var d = new PixelCanvas((int)Math.Ceiling(s.Width * k), (int)Math.Ceiling(s.Height * k)) { OriginX = (int)(s.OriginX * k), OriginY = (int)(s.OriginY * k) };
            for (int y = 0; y < d.Height; y++)
                for (int x = 0; x < d.Width; x++)
                {
                    int sx = (int)((x + 0.5f) / k), sy = (int)((y + 0.5f) / k);
                    var p = s.Get(sx, sy);
                    if (p.A != 0 && !p.Equals(PixelWrestlerPainter.OutlineColor))
                        foreach (var (ox, oy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                            if (s.Get(sx + ox, sy + oy).A == 0) p = PixelWrestlerPainter.OutlineColor;
                    d.Set(x, y, p);
                }
            return d;
        }

        /// <summary>The white shirt and dark red tie in the open front of a suit jacket (nothing to see from behind).</summary>
        internal static void ShirtAndTie(PixelCanvas c, byte[] flags, PixelLook look, string shown)
        {
            if (flags == null || shown.EndsWith(".up", StringComparison.Ordinal) || shown.StartsWith("down", StringComparison.Ordinal)) return;
            int hx = 0, hn = 0, bottom = 0, chestR = 0;
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                    if ((flags[y * c.Width + x] & PixelMotionLibrary.FlagHead) != 0 && c.Get(x, y).A != 0) { hx += x; hn++; bottom = Math.Max(bottom, y); }
            if (hn == 0) return;
            hx /= hn;
            bool front = shown.EndsWith(".down", StringComparison.Ordinal);
            for (int x = 0; x < c.Width; x++)
                if ((flags[Math.Min(c.Height - 1, bottom + 14) * c.Width + x] & (PixelMotionLibrary.FlagTorso)) != 0) chestR = x;
            int cx = front ? hx : (hx + Math.Max(hx, chestR)) / 2 + 2, top = bottom - 6;
            var shirt = Rgba.Hex(0xE8E6EC); var tie = Rgba.Hex(0x7A1622);
            for (int y = 0; y < 34; y++)
            {
                int half = Math.Max(0, 8 - y / 4);
                for (int x = -half; x <= half; x++)
                {
                    int px = cx + x + (front ? 0 : y / 9), py = top + y;
                    if (c.Get(px, py).A == 0 || (flags[Math.Min(c.Height - 1, py) * c.Width + px] & PixelMotionLibrary.FlagSleeve) != 0) continue;
                    c.Set(px, py, Math.Abs(x) == half ? Ink : Math.Abs(x) <= (y < 6 ? 2 : 1) ? tie : shirt);
                }
            }
        }

        // ------------------------------------------------------------------ props

        /// <summary>The ringside chair, seen from behind its seat (towards) or turned to face us. Feet at (x, y).</summary>
        public static void Chair(PixelCanvas c, int x, int y, bool turned = false, bool grey = false)
        {
            var steel = grey ? Rgba.Hex(0x9A9CA8) : Rgba.Hex(0xA8A49C); var pad = grey ? Rgba.Hex(0x565864) : Rgba.Hex(0x3A4A6A);
            c.FillEllipse(x, y - 1, 34, 6, new Rgba(0, 0, 0, 90), true);
            void Leg(int x0, int y0, int x1, int y1)
            {
                for (int k = -2; k <= 3; k++) c.Line(x0 + k, y0, x1 + k, y1, k == -2 || k == 3 ? Ink : k == -1 ? steel.Lighten(0.3f) : steel);
            }
            if (turned) // its front to us: the seat first, the back behind it
            {
                Leg(x - 20, y - 46, x - 24, y - 7); Leg(x + 19, y - 46, x + 23, y - 7);
                Block(c, x - 23, y - 92, 46, 26, pad); Block(c, x - 25, y - 94, 5, 50, steel); Block(c, x + 20, y - 94, 5, 50, steel);
                Leg(x - 22, y - 40, x - 19, y); Leg(x + 21, y - 40, x + 18, y);
                c.FillPolygon(new[] { x - 22f, x + 22f, x + 28f, x - 28f }, new[] { y - 50f, y - 50f, y - 38f, y - 38f }, Ink);
                c.FillPolygon(new[] { x - 20f, x + 20f, x + 25f, x - 25f }, new[] { y - 48f, y - 48f, y - 40f, y - 40f }, pad.Lighten(0.12f));
                c.FillRect(x - 28, y - 38, 56, 4, Ink); c.FillRect(x - 26, y - 37, 52, 2, steel);
                return;
            }
            Leg(x - 19, y - 42, x - 22, y - 8); Leg(x + 18, y - 42, x + 21, y - 8);
            c.FillPolygon(new[] { x - 20f, x + 20f, x + 26f, x - 26f }, new[] { y - 54f, y - 54f, y - 42f, y - 42f }, Ink);
            c.FillPolygon(new[] { x - 18f, x + 18f, x + 24f, x - 24f }, new[] { y - 52f, y - 52f, y - 44f, y - 44f }, pad.Lighten(0.12f));
            Leg(x - 25, y - 92, x - 21, y); Leg(x + 24, y - 92, x + 20, y);
            Block(c, x - 25, y - 96, 50, 28, pad); c.FillRect(x - 21, y - 92, 42, 2, pad.Lighten(0.25f));
            c.FillRect(x - 22, y - 20, 44, 5, Ink); c.FillRect(x - 21, y - 19, 42, 3, steel);
        }

        /// <summary>A pair of red wrestling boots standing on the floor (x = middle, y = soles).</summary>
        public static void Boots(PixelCanvas c, int x, int y, int k = 1, Rgba? colour = null)
        {
            var main = colour ?? KiteRed;
            void Boot(int bx, Rgba red)
            {
                // shaft, foot, sole, laces
                c.FillRect(bx - 8 * k, y - 34 * k, 16 * k, 28 * k, Ink); c.FillRect(bx - 8 * k, y - 14 * k, 26 * k, 14 * k, Ink);
                c.FillRect(bx - 7 * k, y - 33 * k, 14 * k, 27 * k, red); c.FillRect(bx - 7 * k, y - 12 * k, 23 * k, 9 * k, red);
                c.FillRect(bx - 7 * k, y - 33 * k, 3 * k, 30 * k, red.Shade(0.65f)); c.FillRect(bx + 12 * k, y - 14 * k, 6 * k, 3 * k, Ink);
                c.FillRect(bx - 7 * k, y - 33 * k, 14 * k, 2 * k, red.Lighten(0.3f));
                c.FillRect(bx - 8 * k, y - 3 * k, 27 * k, 3 * k, Rgba.Hex(0x2A2028));
                for (int i = 0; i < 5; i++) c.FillRect(bx + 1 * k, y - (30 - i * 5) * k, 6 * k, 1 * k, Rgba.Hex(0xF0E8E0));
            }
            Boot(x - 11 * k, main.Shade(0.8f)); Boot(x + 9 * k, main);
        }

        /// <summary>The kite: a red diamond with a tail, leaning by <paramref name="lean"/>. (x, y) is its middle; the string is
        /// drawn to (hx, hy) when <paramref name="held"/>.</summary>
        public static void Kite(PixelCanvas c, float x, float y, float size, float lean, float t, bool held, float hx = 0, float hy = 0)
        {
            float co = (float)Math.Cos(lean), si = (float)Math.Sin(lean);
            (float x, float y) P(float px, float py) => (x + (px * co - py * si) * size, y + (px * si + py * co) * size);
            if (held)
            {
                float lx = x, ly = y;
                for (int i = 1; i <= 24; i++) // the string sags a little and trembles
                {
                    float k = i / 24f, nx = x + (hx - x) * k, ny = y + (hy - y) * k + (float)Math.Sin(k * Math.PI) * (16f + 2f * (float)Math.Sin(t * 3f));
                    c.Line((int)lx, (int)ly, (int)nx, (int)ny, new Rgba(235, 238, 245, 170), true);
                    lx = nx; ly = ny;
                }
            }
            var top = P(0, -1.3f); var right = P(0.9f, -0.2f); var bottom = P(0, 1.5f); var left = P(-0.9f, -0.2f);
            // tail
            float tx = bottom.x, ty = bottom.y;
            for (int i = 1; i <= 12; i++)
            {
                float nx = bottom.x - si * i * size * 0.32f + (float)Math.Sin(t * 5f - i * 0.8f) * size * 0.22f, ny = bottom.y + co * i * size * 0.32f;
                c.Line((int)tx, (int)ty, (int)nx, (int)ny, KiteRed.Shade(0.7f));
                if (i % 3 == 0) { int r = Math.Max(1, (int)(size * 0.13f)); c.FillRect((int)nx - r, (int)ny - r / 2, r * 2 + 1, r + 1, KiteRed); }
                tx = nx; ty = ny;
            }
            var xs = new[] { top.x, right.x, bottom.x, left.x }; var ys = new[] { top.y, right.y, bottom.y, left.y };
            c.FillPolygon(xs, ys, KiteRed);
            c.FillPolygon(new[] { top.x, bottom.x, left.x }, new[] { top.y, bottom.y, left.y }, KiteRed.Shade(0.78f));
            for (int i = 0, j = 3; i < 4; j = i++) c.Line((int)xs[j], (int)ys[j], (int)xs[i], (int)ys[i], Ink);
            c.Line((int)top.x, (int)top.y, (int)bottom.x, (int)bottom.y, KiteRed.Shade(0.5f));
            c.Line((int)left.x, (int)left.y, (int)right.x, (int)right.y, KiteRed.Shade(0.5f));
        }

        /// <summary>Somebody sitting in the ringside chair, seen from behind: a coat, a bent head. Never a face.</summary>
        public static void SeatedBack(PixelCanvas c, int x, int y, Rgba coat, Rgba hair)
        {
            Chair(c, x, y);
            c.FillPolygon(new[] { x - 14f, x + 14f, x + 34f, x + 36f, x - 36f, x - 34f }, new[] { y - 124f, y - 124f, y - 108f, y - 48f, y - 48f, y - 108f }, Ink);
            c.FillPolygon(new[] { x - 13f, x + 13f, x + 31f, x + 33f, x - 33f, x - 31f }, new[] { y - 121f, y - 121f, y - 106f, y - 50f, y - 50f, y - 106f }, coat);
            c.FillRect(x - 1, y - 118, 2, 66, coat.Shade(0.7f));
            c.FillEllipse(x, y - 138, 15, 18, Ink); c.FillEllipse(x, y - 138, 13, 16, hair);
            c.FillRect(x - 7, y - 126, 14, 7, hair.Shade(0.7f));
            // the chair back in front of the coat
            var pad = Rgba.Hex(0x3A4A6A);
            Block(c, x - 25, y - 96, 50, 28, pad); c.FillRect(x - 21, y - 92, 42, 2, pad.Lighten(0.25f));
            for (int s = -1; s <= 1; s += 2) c.FillRect(x + s * 24 - 2, y - 96, 5, 50, Rgba.Hex(0xA8A49C));
        }

        /// <summary>The ropes nearest us in the "ringside" sets, over whoever is in the ring.</summary>
        public static void NearRopes(PixelCanvas c, bool grey)
        {
            foreach (int y in new[] { 8, 38, 68 })
            {
                var r = Rgba.Hex(0xC83038); if (grey) r = Grey(r).Lighten(0.25f);
                c.FillRect(0, y, W, 7, Ink); c.FillRect(0, y + 1, W, 3, r); c.FillRect(0, y + 4, W, 2, r.Shade(0.7f));
            }
        }

        /// <summary>The wall phone's handset jumps while it rings.</summary>
        public static void Phone(PixelCanvas c, int x, int y, bool ringing, float t)
        {
            var body = Rgba.Hex(0x8C8E98);
            int j = ringing && (int)(t * 18f) % 2 == 0 ? 1 : 0;
            Block(c, x - 21, y - 34, 42, 70, body); c.FillRect(x - 17, y - 30, 34, 2, body.Lighten(0.3f));
            Block(c, x - 14, y - 4, 28, 32, body.Shade(0.6f));
            for (int r = 0; r < 4; r++) for (int k = 0; k < 3; k++) c.FillRect(x - 10 + k * 8, y + r * 7, 5, 4, Rgba.Hex(0xD8DAE2));
            Block(c, x - 27 + j, y - 33 - j, 13, 48, body.Shade(0.72f)); Block(c, x - 29 + j, y - 37 - j, 17, 14, body.Shade(0.8f)); Block(c, x - 29 + j, y + 6 - j, 17, 14, body.Shade(0.8f));
            for (int i = 0; i < 26; i++) c.FillRect(x - 22 + (int)(Math.Sin(i * 1.3f) * 4) + i / 3, y + 20 + i * 2, 3, 2, Ink); // the cord
            if (!ringing) return;
            for (int a = 0; a < 3; a++)
            {
                float k = (t * 2f + a / 3f) % 1f; byte al = (byte)(150 * (1f - k));
                int r = 30 + (int)(k * 26);
                for (int s = -1; s <= 1; s += 2)
                    for (int d = -14; d <= 14; d++)
                        c.FillRect(x + s * (int)(r * Math.Cos(d * 0.035f)), y - 6 + (int)(r * Math.Sin(d * 0.035f)), 2, 1, new Rgba(230, 232, 240, al), true);
            }
        }

        static void Block(PixelCanvas c, int x, int y, int w, int h, Rgba col)
        {
            c.FillRect(x, y, w, h, Ink); c.FillRect(x + 2, y + 2, w - 4, h - 4, col);
            if (w > 12 && h > 12) { c.FillRect(x + 2, y + 2, w - 4, 2, col.Lighten(0.14f)); c.FillRect(x + w - 5, y + 4, 3, h - 6, col.Shade(0.8f)); }
        }

        // ------------------------------------------------------------------ backdrops

        static void SkyOver(PixelCanvas c, int bottom)
        {
            var bands = new[] { 0x3C5A8C, 0x5A7CA8, 0x86A0BC, 0xB8B8B8, 0xE4C49C, 0xF4B47C };
            for (int i = 0; i < bands.Length; i++)
            {
                int y0 = bottom * i / bands.Length, y1 = bottom * (i + 1) / bands.Length;
                c.FillRect(0, y0, W, y1 - y0, Rgba.Hex(bands[i]));
                if (i > 0) for (int x = (i % 2) * 2; x < W; x += 4) { c.FillRect(x, y0 - 2, 2, 2, Rgba.Hex(bands[i])); c.FillRect(x + 2, y0, 2, 2, Rgba.Hex(bands[i - 1])); } // dithered edge
            }
            void Cloud(int x, int y, int w, Rgba col)
            {
                c.FillRect(x, y, w, 5, col); c.FillRect(x + w / 6, y - 4, w / 2, 4, col); c.FillRect(x + w / 3, y - 7, w / 4, 3, col); c.FillRect(x + w / 5, y + 5, w * 3 / 5, 2, col.Shade(0.9f));
            }
            Cloud(30, bottom * 30 / 100, 96, Rgba.Hex(0xA8B8CC)); Cloud(300, bottom * 22 / 100, 130, Rgba.Hex(0x8CA4C4));
            Cloud(170, bottom * 55 / 100, 84, Rgba.Hex(0xE0CDB8)); Cloud(390, bottom * 64 / 100, 100, Rgba.Hex(0xF4D8B4));
        }

        static PixelCanvas Sky()
        {
            var c = new PixelCanvas(W, H);
            SkyOver(c, H);
            return c;
        }

        /// <summary>A lake at the end of the day, and the jetty we are standing on.</summary>
        static PixelCanvas Lake()
        {
            var c = new PixelCanvas(W, H);
            SkyOver(c, 118);
            var rng = new Random(5);
            for (int x = 0; x < W; x += 5) // trees along the far shore
            {
                int h = 9 + rng.Next(9) + (int)(7 * Math.Sin(x * 0.021)); var tree = Rgba.Hex(rng.Next(2) == 0 ? 0x3E4C54 : 0x46565A);
                c.FillRect(x, 118 - h, 6, h + 3, tree); c.FillRect(x + 1, 116 - h, 3, 2, tree);
            }
            c.FillRect(352, 100, 26, 18, Rgba.Hex(0x5A4A48)); c.FillPolygon(new[] { 347f, 365f, 383f }, new[] { 101f, 89f, 101f }, Rgba.Hex(0x3E3438)); c.FillRect(359, 106, 6, 7, Rgba.Hex(0xFFD890)); // the house, with a light on
            for (int y = 120; y < H; y++) c.FillRect(0, y, W, 1, Rgba.Hex(0xE0B088).Mix(Rgba.Hex(0x34506E), Math.Min(1f, (y - 120) / 96f)));
            c.FillRect(0, 119, W, 2, Rgba.Hex(0x2E3A44));
            for (int i = 0; i < 200; i++)
            {
                int y = 124 + rng.Next(H - 126), w = 4 + (y - 120) / 8 + rng.Next(14);
                c.FillRect(rng.Next(W), y, w, 1, rng.Next(3) == 0 ? Rgba.Hex(0xF4CFA4) : Rgba.Hex(0x4A6A88));
            }
            for (int y = 122; y < 168; y += 3) c.FillRect(359 + rng.Next(4), y, 7, 1, Rgba.Hex(0xFFDCA0)); // its light on the water
            var plank = Rgba.Hex(0x7A6048);
            for (int i = 0, y = 206; y < H; i++) // the jetty, wider towards us
            {
                int h = 7 + i * 2, half = 126 + (y - 206) * 7 / 10;
                c.FillRect(240 - half - 2, y - 1, half * 2 + 4, h + 1, Ink); c.FillRect(240 - half, y, half * 2, h - 1, plank.Shade(0.92f + 0.05f * (i % 3))); c.FillRect(240 - half, y, half * 2, 1, plank.Lighten(0.2f));
                for (int k = 0; k < 5; k++) c.FillRect(240 - half + rng.Next(half * 2 - 24), y + 2 + rng.Next(Math.Max(1, h - 4)), 8 + rng.Next(16), 1, plank.Shade(0.76f));
                y += h;
            }
            foreach (int x in new[] { 112, 362 }) { Block(c, x, 180, 9, 42, Rgba.Hex(0x5C4836)); c.FillRect(x - 6, 222, 22, 2, new Rgba(20, 14, 28, 90), true); }
            return c;
        }

        /// <summary>A bare hill over a small town at the end of the day.</summary>
        static PixelCanvas Hill()
        {
            var c = new PixelCanvas(W, H);
            c.Clear(Rgba.Hex(0x5C6480));
            SkyOver(c, 176);
            var rng = new Random(11);
            for (int x = 0; x < W;) // the town below
            {
                int w = 12 + rng.Next(20), h = 6 + rng.Next(16);
                c.FillRect(x, 176 - h, w, h + 40, Rgba.Hex(0x5C6480));
                if (rng.Next(3) == 0) c.FillPolygon(new[] { x - 1f, x + w / 2f, x + w + 1f }, new[] { 176f - h, 168f - h, 176f - h }, Rgba.Hex(0x545A74));
                if (rng.Next(2) == 0) c.FillRect(x + 4, 180 - h, 2, 3, Rgba.Hex(0xF4D890));
                x += w + 1;
            }
            c.FillEllipse(240, 380, 420, 186, Rgba.Hex(0x3E5438)); c.FillEllipse(240, 384, 416, 184, Rgba.Hex(0x566E44));
            c.FillEllipse(230, 392, 380, 176, Rgba.Hex(0x607A4A));
            for (int i = 0; i < 420; i++) // grass
            {
                int x = rng.Next(W), y = 206 + rng.Next(64);
                if (c.Get(x, y).G < 100) continue;
                var g = rng.Next(2) == 0 ? Rgba.Hex(0x78925A) : Rgba.Hex(0x4A6240);
                c.Line(x, y, x + 1 + rng.Next(3), y - 3 - rng.Next(4), g);
            }
            var wood = Rgba.Hex(0x4A4038); // an old fence running off the edge
            for (int i = 0; i < 4; i++) { int x = 4 + i * 34, y = 218 - i * 3; Block(c, x, y - 34, 8, 40, wood); if (i < 3) { c.Line(x + 6, y - 26, x + 38, y - 29, Ink); c.Line(x + 6, y - 25, x + 38, y - 28, wood); c.Line(x + 6, y - 12, x + 38, y - 15, Ink); c.Line(x + 6, y - 11, x + 38, y - 14, wood); } }
            return c;
        }

        /// <summary>A kitchen wall at night. The phone itself is drawn by the scene.</summary>
        static PixelCanvas Kitchen()
        {
            var c = new PixelCanvas(W, H);
            c.FillRect(0, 0, W, 214, Rgba.Hex(0x5E5A52));
            for (int x = 0; x < W; x += 24) c.FillRect(x, 0, 2, 170, Rgba.Hex(0x66625A)); // wallpaper
            c.FillRect(0, 168, W, 5, Rgba.Hex(0x3C3830)); c.FillRect(0, 173, W, 41, Rgba.Hex(0x4A463E));
            // the window, night and rain behind it
            Block(c, 34, 20, 118, 112, Rgba.Hex(0x8A8070)); c.FillRect(42, 28, 102, 96, Rgba.Hex(0x121828));
            var rng = new Random(4);
            for (int i = 0; i < 14; i++) c.FillRect(44 + rng.Next(96), 84 + rng.Next(36), 3, 3, Rgba.Hex(0x9A8A5C));
            for (int i = 0; i < 40; i++) { int x = 46 + rng.Next(94), y = 30 + rng.Next(80); c.Line(x, y, x - 1, y + 5, Rgba.Hex(0x3C4A68)); }
            c.FillRect(90, 28, 5, 96, Rgba.Hex(0x8A8070)); c.FillRect(42, 74, 102, 5, Rgba.Hex(0x8A8070));
            // a calendar with one day ringed
            Block(c, 350, 34, 66, 78, Rgba.Hex(0xC8C4B8)); c.FillRect(352, 36, 62, 18, Rgba.Hex(0x6A6660));
            for (int r = 0; r < 4; r++) for (int k = 0; k < 6; k++) c.FillRect(357 + k * 9, 62 + r * 11, 5, 5, Rgba.Hex(0x9A968C));
            for (int a = 0; a < 40; a++) c.FillRect(386 + (int)(8 * Math.Cos(a * 0.157)), 86 + (int)(7 * Math.Sin(a * 0.157)), 2, 2, Rgba.Hex(0x2C2A30));
            // table with a cold cup, and one chair pushed in
            c.FillRect(0, 214, W, 56, Rgba.Hex(0x34302C)); for (int x = 0; x < W; x += 60) c.FillRect(x, 214, 2, 56, Rgba.Hex(0x2A2624));
            Block(c, 26, 196, 190, 12, Rgba.Hex(0x6E5A44)); Block(c, 38, 208, 10, 62, Rgba.Hex(0x4E4032)); Block(c, 194, 208, 10, 62, Rgba.Hex(0x4E4032));
            Block(c, 84, 178, 20, 18, Rgba.Hex(0xB8B4A8)); c.FillRect(104, 182, 5, 3, Ink); c.FillRect(107, 182, 3, 9, Ink);
            Block(c, 130, 190, 44, 6, Rgba.Hex(0xD8D4C4)); // a ticket he never used
            // light from another room
            c.FillPolygon(new[] { 210f, 330f, 420f, 180f }, new[] { 0f, 0f, 270f, 270f }, new Rgba(255, 240, 210, 22), true);
            return c;
        }

        /// <summary>From the ringside chair: the floor in front of us, the apron, the mat at chest height, the crowd or
        /// the empty seats across the ring. Feet in the ring go at y 96 (<see cref="RingFeet"/>).</summary>
        static PixelCanvas Ringside(bool crowd, bool yard)
        {
            var c = new PixelCanvas(W, H);
            for (int y = 0; y < 96; y++) c.FillRect(0, y, W, 1, Rgba.Hex(0x12101E).Mix(Rgba.Hex(0x241E38), y / 96f));
            var rng = new Random(21);
            Rgba[] shirts = { Rgba.Hex(0x8C3A3A), Rgba.Hex(0x3A5A8C), Rgba.Hex(0x7A7A50), Rgba.Hex(0x5A4A7A), Rgba.Hex(0x4A7A6A) };
            if (yard) // a back yard at night: fence, a string of bulbs, a dozen people
            {
                for (int x = 0; x < W; x += 14) { c.FillRect(x, 34, 13, 62, Rgba.Hex(0x3A3040)); c.FillRect(x + 11, 34, 2, 62, Rgba.Hex(0x2A2230)); }
                for (int x = 0; x < W; x += 3) c.Set(x, 20 + (int)(6 * Math.Sin(x * 0.035)), Rgba.Hex(0x50485C));
                for (int x = 12; x < W; x += 36) { int y = 23 + (int)(6 * Math.Sin(x * 0.035)); c.FillEllipse(x, y, 9, 9, new Rgba(255, 220, 140, 40), true); c.FillRect(x - 1, y - 1, 3, 4, Rgba.Hex(0xFFE4A0)); }
            }
            for (int r = yard ? 4 : 0; r < (yard ? 5 : 6); r++)
            {
                int y = 14 + r * 13; float dim = 0.28f + r * 0.08f;
                for (int x = (r % 2) * 8; x < W; x += 16)
                {
                    if (crowd)
                    {
                        if (rng.Next(12) < (yard ? 7 : 1)) continue;
                        c.FillEllipse(x, y + 12, 8, 8, shirts[rng.Next(shirts.Length)].Shade(dim));
                        c.FillEllipse(x, y + 2, 4.5f, 5.5f, Rgba.Hex(0xC8987A).Shade(dim)); c.FillEllipse(x, y - 1, 4.5f, 3f, Rgba.Hex(0x30241E).Shade(dim + 0.2f));
                    }
                    else { c.FillRect(x - 6, y + 2, 12, 9, Rgba.Hex(0x3A3450).Shade(0.5f + r * 0.09f)); c.FillRect(x - 5, y + 12, 10, 3, Rgba.Hex(0x2A2540).Shade(0.5f + r * 0.09f)); }
                }
            }
            if (crowd && !yard) foreach (int x in new[] { 90, 240, 390 }) c.FillPolygon(new[] { x - 6f, x + 6f, x + 70f, x - 70f }, new[] { 0f, 0f, 96f, 96f }, new Rgba(255, 244, 214, 34), true);
            // the mat edge on, and the apron
            c.FillRect(0, 84, W, 18, yard ? Rgba.Hex(0x5A98D0) : crowd ? Rgba.Hex(0xD8D4DC) : Rgba.Hex(0x9A98A8)); c.FillRect(0, 84, W, 2, Rgba.White); c.FillRect(0, 100, W, 4, Ink);
            var skirt = Rgba.Hex(yard ? 0x24406E : 0x2C2A40);
            c.FillRect(0, 104, W, 74, skirt);
            for (int x = 10; x < W; x += 26) { c.FillRect(x, 104, 3, 74, skirt.Shade(0.78f)); c.FillRect(x + 12, 104, 2, 74, skirt.Lighten(0.08f)); }
            c.FillRect(0, 104, W, 5, yard ? Rgba.Hex(0x4A6EA8) : Rgba.Hex(0x4A4768)); c.FillRect(0, 176, W, 3, Ink);
            if (yard) // the lawn
            {
                var grass = Rgba.Hex(0x35563A);
                c.FillRect(0, 179, W, H - 179, grass); c.FillRect(0, 179, W, 5, grass.Shade(0.7f));
                for (int i = 0; i < 520; i++) { int x = rng.Next(W), y = 184 + rng.Next(H - 186); c.FillRect(x, y, 1, 2 + rng.Next(3), rng.Next(3) == 0 ? grass.Lighten(0.14f) : grass.Shade(0.8f)); }
                c.FillEllipse(240, 248, 130, 24, new Rgba(255, 236, 190, 26), true);
                return c;
            }
            // floor mats, with a pool of light round the chair
            c.FillRect(0, 179, W, H - 179, Rgba.Hex(0x34323E));
            for (int y = 196; y < H; y += 26) c.FillRect(0, y, W, 2, Rgba.Hex(0x2A2834));
            foreach (int x in new[] { 60, 180, 300, 420 }) c.Line(x, 179, 240 + (x - 240) * 14 / 10, H, Rgba.Hex(0x2A2834));
            c.FillEllipse(240, 246, 130, 26, new Rgba(255, 250, 235, 26), true); c.FillEllipse(240, 248, 80, 16, new Rgba(255, 250, 235, 30), true);
            return c;
        }

        public const int RingFeet = 97;

        /// <summary>My front door, open on a wet night. Whoever stands in it is a shape against the light.</summary>
        static PixelCanvas Door()
        {
            var c = new PixelCanvas(W, H);
            c.FillRect(0, 0, W, 204, Rgba.Hex(0x1C1A26)); c.FillRect(0, 204, W, H - 204, Rgba.Hex(0x15131C));
            for (int x = 6; x < W; x += 26) c.FillRect(x, 0, 2, 200, Rgba.Hex(0x211F2C));
            c.FillRect(0, 196, W, 8, Rgba.Hex(0x282533));
            // a photograph nobody has taken down: two men and a belt
            Block(c, 92, 58, 60, 46, Rgba.Hex(0x4A4048)); c.FillRect(98, 64, 48, 34, Rgba.Hex(0x7A7C88));
            foreach (int x in new[] { 113, 131 }) { c.FillEllipse(x, 78, 4, 5, Rgba.Hex(0x3A3C48)); c.FillRect(x - 6, 83, 12, 15, Rgba.Hex(0x3A3C48)); }
            c.FillRect(110, 92, 24, 3, KiteRed);
            // the doorway and the street
            Block(c, 174, 14, 132, 194, Rgba.Hex(0x3E3444));
            c.FillRect(184, 22, 112, 186, Rgba.Hex(0x5C7492));
            for (int y = 0; y < 186; y++) c.FillRect(184, 22 + y, 112, 1, Rgba.Hex(0x3C5272).Mix(Rgba.Hex(0xA8BCCC), y / 186f));
            c.FillEllipse(274, 58, 34, 34, new Rgba(255, 236, 180, 40), true); c.FillEllipse(274, 58, 18, 18, new Rgba(255, 236, 180, 70), true);
            c.FillRect(271, 62, 5, 128, Rgba.Hex(0x283448)); c.FillRect(265, 52, 17, 9, Rgba.Hex(0xFFF2C8));
            for (int x = 186; x < 262; x += 26) c.FillRect(x, 132 - (x % 4) * 6, 22, 58, Rgba.Hex(0x34465E));
            Block(c, 150, 18, 26, 190, Rgba.Hex(0x4A3A34)); // the door, swung in
            // its light on my floor
            c.FillPolygon(new[] { 184f, 296f, 372f, 108f }, new[] { 208f, 208f, 270f, 270f }, new Rgba(168, 188, 206, 70), true);
            return c;
        }
    }
}
