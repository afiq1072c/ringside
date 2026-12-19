using System;

namespace Ringside.Animation.Pixel
{
    public enum PixelFxKind { Spark, BigSpark, Dust, Sweat }

    /// <summary>Tiny frame-by-frame pixel effects (hit sparks, dust, sweat). Each frame is a small canvas centered on the effect point.</summary>
    public static class PixelFxPainter
    {
        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        static readonly Rgba Yellow = Rgba.Hex(0xFFE45A), Orange = Rgba.Hex(0xFF8A2A), White = Rgba.Hex(0xFFFFF4);
        static readonly Rgba DustA = Rgba.Hex(0xD8D0C4), DustB = Rgba.Hex(0xA89E94);
        static readonly Rgba Drop = Rgba.Hex(0xBFE8FF), DropShade = Rgba.Hex(0x6AA8E0);

        /// <summary>Frames (animation frames at 60 fps) each image is held.</summary>
        public static int HoldFrames(PixelFxKind k) => k == PixelFxKind.Dust ? 6 : k == PixelFxKind.Sweat ? 6 : 4;

        public static PixelCanvas[] Frames(PixelFxKind kind)
        {
            switch (kind)
            {
                case PixelFxKind.BigSpark: return new[] { Star(21, 9, true), Burst(25, 11), Scatter(25, 7) };
                case PixelFxKind.Dust: return new[] { Puff(20, 0), Puff(20, 1), Puff(20, 2) };
                case PixelFxKind.Sweat: return new[] { Sweat(15, 0), Sweat(15, 1), Sweat(15, 2) };
                default: return new[] { Star(13, 5, false), Burst(15, 6), Scatter(15, 4) };
            }
        }

        static PixelCanvas Star(int size, int r, bool big)
        {
            var c = new PixelCanvas(size, size); int m = size / 2;
            for (int i = -r; i <= r; i++)
            {
                c.Set(m + i, m, Ink); c.Set(m, m + i, Ink);
                if (Math.Abs(i) <= r * 2 / 3) { c.Set(m + i, m + i, Ink); c.Set(m + i, m - i, Ink); }
            }
            for (int i = -r + 1; i <= r - 1; i++)
            {
                c.Set(m + i, m, Yellow); c.Set(m, m + i, Yellow);
                if (Math.Abs(i) <= r * 2 / 3 - 1) { c.Set(m + i, m + i, Orange); c.Set(m + i, m - i, Orange); }
            }
            c.FillEllipse(m + 0.5f, m + 0.5f, big ? 3.2f : 2.2f, big ? 3.2f : 2.2f, White);
            return c;
        }

        static PixelCanvas Burst(int size, int r)
        {
            var c = new PixelCanvas(size, size); int m = size / 2;
            for (int k = 0; k < 8; k++)
            {
                double a = k * Math.PI / 4 + Math.PI / 8;
                for (int d = r - 3; d <= r; d++)
                {
                    int x = m + (int)Math.Round(Math.Cos(a) * d), y = m + (int)Math.Round(Math.Sin(a) * d);
                    c.Set(x, y, d == r ? Orange : Yellow);
                }
            }
            c.FillEllipse(m + 0.5f, m + 0.5f, 2f, 2f, White);
            return c;
        }

        static PixelCanvas Scatter(int size, int r)
        {
            var c = new PixelCanvas(size, size); int m = size / 2;
            for (int k = 0; k < 6; k++)
            {
                double a = k * Math.PI / 3;
                c.Set(m + (int)Math.Round(Math.Cos(a) * r), m + (int)Math.Round(Math.Sin(a) * r), Yellow);
            }
            return c;
        }

        static PixelCanvas Puff(int size, int step)
        {
            var c = new PixelCanvas(size, size / 2); float m = size / 2f, y = size / 2f - 3;
            float spread = 3 + step * 3, rad = 3.2f - step * 0.7f;
            foreach (int s in new[] { -1, 1 })
            {
                c.FillEllipse(m + s * spread, y, rad + 0.8f, rad * 0.8f + 0.6f, DustB);
                c.FillEllipse(m + s * spread - s * 0.5f, y - 0.6f, rad, rad * 0.8f, DustA);
            }
            return c;
        }

        static PixelCanvas Sweat(int size, int step)
        {
            var c = new PixelCanvas(size, size); int m = size / 2;
            int[,] dirs = { { -1, -1 }, { 1, -1 }, { -2, 0 }, { 2, -1 } };
            for (int k = 0; k < 4; k++)
            {
                int x = m + dirs[k, 0] * (2 + step * 2), y = m + dirs[k, 1] * (2 + step * 2) + step * step;
                c.Set(x, y, Drop); c.Set(x, y + 1, DropShade);
            }
            return c;
        }
    }
}
