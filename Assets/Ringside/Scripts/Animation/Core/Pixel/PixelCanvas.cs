using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>One 8-bit RGBA pixel (same layout as UnityEngine.Color32, so the Unity side copies it 1:1).</summary>
    public struct Rgba : IEquatable<Rgba>
    {
        public byte R, G, B, A;
        public Rgba(byte r, byte g, byte b, byte a = 255) { R = r; G = g; B = b; A = a; }

        public static readonly Rgba Clear = new Rgba(0, 0, 0, 0);
        public static readonly Rgba White = new Rgba(255, 255, 255);
        public static readonly Rgba Black = new Rgba(0, 0, 0);

        /// <summary>From 0..1 floats (WrestlerLook colors).</summary>
        public static Rgba FromFloats(float r, float g, float b, float a = 1f) =>
            new Rgba(ToByte(r), ToByte(g), ToByte(b), ToByte(a));

        public static Rgba Hex(int rgb) => new Rgba((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

        static byte ToByte(float v) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v * 255f)));

        /// <summary>Multiply brightness, nudging the hue slightly toward blue/purple (pixel-art shading).</summary>
        public Rgba Shade(float k)
        {
            float r = R * k * 0.96f, g = G * k * 0.97f, b = Math.Min(255f, B * k * 1.04f + 6f);
            return new Rgba(Clamp(r), Clamp(g), Clamp(b), A);
        }

        public Rgba Lighten(float t) =>
            new Rgba(Clamp(R + (255 - R) * t), Clamp(G + (255 - G) * t), Clamp(B + (255 - B) * t), A);

        public Rgba Mix(Rgba o, float t) =>
            new Rgba(Clamp(R + (o.R - R) * t), Clamp(G + (o.G - G) * t), Clamp(B + (o.B - B) * t), Clamp(A + (o.A - A) * t));

        public Rgba WithAlpha(byte a) => new Rgba(R, G, B, a);

        /// <summary>Perceived brightness 0..255.</summary>
        public int Luma => (R * 299 + G * 587 + B * 114) / 1000;

        static byte Clamp(float v) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v)));

        public bool Equals(Rgba o) => R == o.R && G == o.G && B == o.B && A == o.A;
        public override bool Equals(object obj) => obj is Rgba o && Equals(o);
        public override int GetHashCode() => (R << 24) | (G << 16) | (B << 8) | A;
        public override string ToString() => $"#{R:X2}{G:X2}{B:X2}{A:X2}";
    }

    /// <summary>
    /// A hard-pixel RGBA image, row 0 = TOP (art coordinates). Pure C#: painted at runtime by the
    /// procedural painters and uploaded to a Texture2D (FilterMode.Point) by the Unity side, or written
    /// to disk by the offline preview renderer.
    /// </summary>
    public sealed class PixelCanvas
    {
        public readonly int Width, Height;
        public readonly Rgba[] Pixels;

        /// <summary>
        /// Wrestler sprites: the pixel drawn at the feet position (column of the feet, the foot row). Painted 64x64
        /// cells use (32, Balance.PixelCellFootRow); baked frames (PixelMotionLibrary) carry their own. Flipping
        /// mirrors around the left edge of column OriginX, like a Unity sprite pivot.
        /// </summary>
        public int OriginX, OriginY;

        public PixelCanvas(int width, int height)
        {
            Width = Math.Max(1, width); Height = Math.Max(1, height);
            Pixels = new Rgba[Width * Height];
            OriginX = Width / 2; OriginY = Ringside.Balance.PixelCellFootRow;
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public Rgba Get(int x, int y) => InBounds(x, y) ? Pixels[y * Width + x] : Rgba.Clear;

        public void Set(int x, int y, Rgba c)
        {
            if (InBounds(x, y)) Pixels[y * Width + x] = c;
        }

        /// <summary>Alpha-blend (source over) one pixel.</summary>
        public void Blend(int x, int y, Rgba c)
        {
            if (!InBounds(x, y) || c.A == 0) return;
            if (c.A == 255) { Pixels[y * Width + x] = c; return; }
            var d = Pixels[y * Width + x];
            float a = c.A / 255f, da = d.A / 255f, oa = a + da * (1f - a);
            if (oa <= 0f) return;
            byte Ch(byte s, byte t) => (byte)Math.Round((s * a + t * da * (1f - a)) / oa);
            Pixels[y * Width + x] = new Rgba(Ch(c.R, d.R), Ch(c.G, d.G), Ch(c.B, d.B), (byte)Math.Round(oa * 255f));
        }

        public void Clear(Rgba c) { for (int i = 0; i < Pixels.Length; i++) Pixels[i] = c; }

        public void FillRect(int x, int y, int w, int h, Rgba c, bool blend = false)
        {
            for (int j = Math.Max(0, y); j < Math.Min(Height, y + h); j++)
                for (int i = Math.Max(0, x); i < Math.Min(Width, x + w); i++)
                    if (blend) Blend(i, j, c); else Pixels[j * Width + i] = c;
        }

        /// <summary>1 px Bresenham line.</summary>
        public void Line(int x0, int y0, int x1, int y1, Rgba c, bool blend = false)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                if (blend) Blend(x0, y0, c); else Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        /// <summary>Filled ellipse centered on (cx, cy) with radii (rx, ry) in pixels.</summary>
        public void FillEllipse(float cx, float cy, float rx, float ry, Rgba c, bool blend = false)
        {
            if (rx <= 0 || ry <= 0) return;
            for (int y = (int)Math.Floor(cy - ry); y <= (int)Math.Ceiling(cy + ry); y++)
                for (int x = (int)Math.Floor(cx - rx); x <= (int)Math.Ceiling(cx + rx); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) { if (blend) Blend(x, y, c); else Set(x, y, c); }
                }
        }

        /// <summary>Filled polygon (even-odd scanline, pixel centers).</summary>
        public void FillPolygon(float[] xs, float[] ys, Rgba c, bool blend = false)
        {
            int n = xs.Length;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < n; i++) { minY = Math.Min(minY, ys[i]); maxY = Math.Max(maxY, ys[i]); }
            var hits = new float[n];
            for (int y = Math.Max(0, (int)Math.Floor(minY)); y <= Math.Min(Height - 1, (int)Math.Ceiling(maxY)); y++)
            {
                float py = y + 0.5f; int k = 0;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    if ((ys[i] <= py && ys[j] > py) || (ys[j] <= py && ys[i] > py))
                        hits[k++] = xs[i] + (py - ys[i]) / (ys[j] - ys[i]) * (xs[j] - xs[i]);
                }
                Array.Sort(hits, 0, k);
                for (int h = 0; h + 1 < k; h += 2)
                    for (int x = (int)Math.Ceiling(hits[h] - 0.5f); x <= (int)Math.Floor(hits[h + 1] - 0.5f); x++)
                        if (blend) Blend(x, y, c); else Set(x, y, c);
            }
        }

        /// <summary>Copy <paramref name="src"/> with its top-left at (x, y); transparent pixels skipped, optional mirror.</summary>
        public void Draw(PixelCanvas src, int x, int y, bool flipX = false)
        {
            for (int j = 0; j < src.Height; j++)
                for (int i = 0; i < src.Width; i++)
                {
                    var c = src.Pixels[j * src.Width + (flipX ? src.Width - 1 - i : i)];
                    if (c.A != 0) Blend(x + i, y + j, c);
                }
        }

        /// <summary>Nearest-neighbour whole-number upscale.</summary>
        public PixelCanvas Upscale(int k)
        {
            var o = new PixelCanvas(Width * k, Height * k);
            for (int y = 0; y < o.Height; y++)
                for (int x = 0; x < o.Width; x++)
                    o.Pixels[y * o.Width + x] = Pixels[(y / k) * Width + x / k];
            return o;
        }

        public PixelCanvas Crop(int x, int y, int w, int h)
        {
            var o = new PixelCanvas(w, h);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    o.Pixels[j * w + i] = Get(x + i, y + j);
            return o;
        }

        public int CountOpaque()
        {
            int n = 0;
            foreach (var p in Pixels) if (p.A != 0) n++;
            return n;
        }

        /// <summary>Opaque bounds (minX, minY, maxX, maxY); all -1 when empty.</summary>
        public void OpaqueBounds(out int minX, out int minY, out int maxX, out int maxY)
        {
            minX = minY = int.MaxValue; maxX = maxY = -1;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (Pixels[y * Width + x].A != 0)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            if (maxX < 0) minX = minY = -1;
        }
    }
}
