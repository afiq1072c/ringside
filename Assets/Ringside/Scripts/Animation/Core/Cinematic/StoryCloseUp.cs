using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// A face filling the picture, for the lines that hurt: the same drawn head as everywhere else, four times the
    /// size with its edges smoothed, lit from one side against a place out of focus. Eyes blink; a tear may run.
    /// </summary>
    public static class StoryCloseUp
    {
        static readonly Dictionary<string, PixelCanvas> _faces = new Dictionary<string, PixelCanvas>();
        static readonly Dictionary<string, (int x, int y)[]> _eyes = new Dictionary<string, (int, int)[]>();

        /// <summary>Twice the size with stair-steps cut (EPX): lines stay lines, corners round off.</summary>
        static PixelCanvas Twice(PixelCanvas s)
        {
            var d = new PixelCanvas(s.Width * 2, s.Height * 2);
            for (int y = 0; y < s.Height; y++)
                for (int x = 0; x < s.Width; x++)
                {
                    Rgba p = s.Get(x, y), a = s.Get(x, y - 1), b = s.Get(x + 1, y), c = s.Get(x - 1, y), e = s.Get(x, y + 1);
                    bool ca = c.Equals(a), ab = a.Equals(b), be = b.Equals(e), ec = e.Equals(c);
                    d.Set(x * 2, y * 2, ca && !ec && !ab ? a : p); d.Set(x * 2 + 1, y * 2, ab && !ca && !be ? b : p);
                    d.Set(x * 2, y * 2 + 1, ec && !be && !ca ? c : p); d.Set(x * 2 + 1, y * 2 + 1, be && !ab && !ec ? e : p);
                }
            return d;
        }

        /// <summary>The top of a figure, four times the size. The origin is the middle of the top of the head.</summary>
        public static PixelCanvas Enlarge(PixelCanvas figure, int rows)
        {
            figure.OpaqueBounds(out int x0, out int y0, out int x1, out _);
            // the head's middle: the opaque pixels of the first rows
            int l = figure.Width, r = 0;
            for (int y = y0; y < y0 + 20; y++) for (int x = x0; x <= x1; x++) if (figure.Get(x, y).A != 0) { l = Math.Min(l, x); r = Math.Max(r, x); }
            var cut = new PixelCanvas(x1 - x0 + 5, rows + 2);
            cut.Draw(figure, 2 - x0, 2 - y0);
            var big = Twice(Twice(cut));
            big.OriginX = ((l + r) / 2 - x0 + 2) * 4; big.OriginY = 8;
            return big;
        }

        /// <summary>
        /// What reads as detail on a small figure and as dirt on a big one: short ink ticks on the chest, the hard ink of the
        /// ear, and the shadow all round the nose, which makes a ball of it.
        /// </summary>
        public static void Tidy(PixelCanvas f, Rgba skin, Rgba shadow)
        {
            f.OpaqueBounds(out int x0, out int y0, out int x1, out _);
            int w = f.Width, l = w, r = 0, end = Math.Min(f.Height, y0 + 70);
            for (int y = y0; y < y0 + 20; y++) for (int x = x0; x <= x1; x++) if (f.Get(x, y).A != 0) { l = Math.Min(l, x); r = Math.Max(r, x); }
            for (int y = y0 + 14; y < y0 + 21; y++) for (int x = r - 5; x <= r; x++) if (f.Get(x, y).Equals(shadow)) f.Set(x, y, skin);
            var done = new bool[w * end]; var blot = new List<int>();
            for (int i = y0 * w; i < w * end; i++)
            {
                if (done[i] || !Ink(f.Pixels[i])) continue;
                blot.Clear(); blot.Add(i); done[i] = true; bool open = false; int right = 0;
                for (int k = 0; k < blot.Count; k++)
                {
                    int x = blot[k] % w, y = blot[k] / w; right = Math.Max(right, x);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy; if (nx < 0 || nx >= w || ny < 0 || ny >= end) { open = true; continue; }
                            int n = ny * w + nx; if (f.Pixels[n].A == 0) open = true; else if (!done[n] && Ink(f.Pixels[n])) { done[n] = true; blot.Add(n); }
                        }
                }
                if (open || blot.Count > 16) continue;
                int top = i / w - y0; bool chest = top > 32, ear = top > 11 && top < 26 && right < (l + r) / 2 - 2;
                if (ear) foreach (int n in blot) f.Pixels[n] = shadow;
                else if (chest) foreach (int n in blot) f.Pixels[n] = Beside(f, n, w);
            }
        }

        static bool Ink(Rgba p) => p.A != 0 && p.R + p.G + p.B < 96;
        static Rgba Beside(PixelCanvas f, int n, int w)
        {
            for (int k = 1; k < 8; k++) if (n - k >= 0 && f.Pixels[n - k].A != 0 && !Ink(f.Pixels[n - k])) return f.Pixels[n - k];
            return f.Pixels[Math.Max(0, n - w)];
        }

        /// <summary>A figure as one unbroken shape.</summary>
        public static void Solid(PixelCanvas f, Rgba k)
        {
            for (int y = 0; y < f.Height; y++)
                for (int x = 4; x < f.Width - 4; x++)
                    if (f.Get(x, y).A == 0)
                    {
                        bool a = false, b = false; for (int i = 1; i <= 4; i++) { a |= f.Get(x - i, y).A != 0; b |= f.Get(x + i, y).A != 0; }
                        if (a && b) f.Set(x, y, k);
                    }
        }

        /// <summary>Light from one side, and the other side falling into the dark of the place.</summary>
        static void Light(PixelCanvas c, Rgba rim, int side, Rgba shade)
        {
            var was = (Rgba[])c.Pixels.Clone(); int w = c.Width;
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = was[y * w + x]; if (p.A == 0) continue;
                    float across = (x - c.OriginX) / 90f * -side; // 0 in the middle of the face, up to 1 on the dark side
                    float turn = Math.Max(0f, Math.Min(1f, (across + 0.75f) / 1.75f)); p = p.Mix(shade, 0.55f * turn * turn * (3f - 2f * turn)); // round, not two halves
                    for (int k = 1; k <= 5; k++)
                    {
                        int nx = x + side * k;
                        if (nx < 0 || nx >= w || was[y * w + nx].A == 0) { p = p.Mix(rim, k <= 3 ? 0.65f : 0.35f); break; }
                    }
                    c.Pixels[y * w + x] = p;
                }
        }

        /// <summary>
        /// Draws the close-up. <paramref name="figure"/> paints the small figure, eyes open or shut; <paramref name="tearAt"/>
        /// is when a tear starts (negative: never).
        /// </summary>
        public static void Draw(PixelCanvas c, string name, Func<bool, PixelCanvas> figure, int x, int y, bool flip, Rgba rim, Rgba shade, float t, float tearAt = -1f, float blinkEvery = 3.1f)
        {
            string open = name + "|o", shut = name + "|s";
            if (!_faces.ContainsKey(open))
            {
                if (_faces.Count > 10) { _faces.Clear(); _eyes.Clear(); }
                PixelCanvas a = figure(false), b = figure(true);
                if (a == null || b == null) return;
                PixelCanvas ea = Enlarge(a, 66), eb = Enlarge(b, 66);
                _eyes[name] = EyesOf(ea, eb);
                Light(ea, rim, flip ? 1 : -1, shade); Light(eb, rim, flip ? 1 : -1, shade);
                _faces[open] = ea; _faces[shut] = eb;
            }
            bool blink = blinkEvery > 0f && t > 0.6f && t % blinkEvery > blinkEvery - 0.16f;
            var f = _faces[blink ? shut : open];
            int bob = (int)Math.Round(Math.Sin(t * 1.5f) * 1.2f), left = x - (flip ? f.Width - 1 - f.OriginX : f.OriginX), top = y - f.OriginY + bob;
            c.Draw(f, left, top, flip);
            if (tearAt < 0f || t < tearAt) return;
            var eyes = _eyes[name];
            for (int i = 0; i < Math.Min(1, eyes.Length); i++)
            {
                int ex = eyes[i].x, ey = eyes[i].y; float run = Math.Min(1f, (t - tearAt) / 2.6f); int len = (int)(46 * run * run * (3 - 2 * run));
                for (int k = 0; k <= len; k++)
                {
                    int px = ex - k / 11, sx = left + (flip ? f.Width - 1 - px : px), sy = top + ey + k;
                    if (f.Get(px, ey + k).A == 0) break;
                    bool drop = k > len - 5;
                    c.FillRect(sx - (drop ? 1 : 0), sy, drop ? 4 : 2, 1, new Rgba(222, 236, 255, (byte)(drop ? 235 : 120)), true);
                }
            }
        }

        /// <summary>A thing at the same size as the faces.</summary>
        public static void Prop(PixelCanvas c, string name, Func<PixelCanvas> make, int left, int top)
        {
            if (!_faces.TryGetValue("prop:" + name, out var p)) _faces["prop:" + name] = p = Twice(make());
            c.Draw(p, left, top);
        }

        /// <summary>The eyes are where the open and the shut face differ: the middle of the lower lid of each, nearest first.</summary>
        static (int x, int y)[] EyesOf(PixelCanvas a, PixelCanvas b)
        {
            int l = int.MaxValue, r = -1, bottom = 0;
            for (int y = 0; y < a.Height; y++) for (int x = 0; x < a.Width; x++) if (!a.Get(x, y).Equals(b.Get(x, y))) { l = Math.Min(l, x); r = Math.Max(r, x); bottom = Math.Max(bottom, y); }
            return r < 0 ? new (int, int)[0] : new[] { (l + 8, bottom + 3) };
        }

        /// <summary>A place out of focus behind a face: its middle, enlarged, blurred and darkened.</summary>
        public static PixelCanvas Backdrop(PixelCanvas set)
        {
            int w = set.Width, h = set.Height; var src = new float[w * h * 3]; var tmp = new float[w * h * 3];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = set.Get(w / 4 + x / 2, h / 6 + y / 2); int o = (y * w + x) * 3;
                    src[o] = p.R; src[o + 1] = p.G; src[o + 2] = p.B;
                }
            const int R = 9;
            for (int pass = 0; pass < 4; pass++)
            {
                bool across = pass % 2 == 0; int n = across ? w : h, m = across ? h : w;
                for (int j = 0; j < m; j++)
                    for (int ch = 0; ch < 3; ch++)
                    {
                        int At(int i) { i = Math.Max(0, Math.Min(n - 1, i)); return ((across ? j * w + i : i * w + j) * 3) + ch; }
                        float sum = 0f; for (int i = -R; i <= R; i++) sum += src[At(i)];
                        for (int i = 0; i < n; i++) { tmp[At(i)] = sum / (2 * R + 1); sum += src[At(i + R + 1)] - src[At(i - R)]; }
                    }
                var s = src; src = tmp; tmp = s;
            }
            var c = new PixelCanvas(w, h);
            // Few enough levels to stay pixel art.
            for (int i = 0; i < w * h; i++) c.Pixels[i] = new Rgba(Step(src[i * 3], i, w), Step(src[i * 3 + 1], i, w), Step(src[i * 3 + 2], i, w));
            return c;
        }

        static byte Step(float v, int i, int w)
        {
            const float Q = 9f; float d = ((i % w / 2 + i / w / 2) % 2 == 0 ? 0.25f : -0.25f) * Q;
            return (byte)Math.Max(0, Math.Min(255, (int)((v * 0.62f + d) / Q) * Q));
        }
    }
}
