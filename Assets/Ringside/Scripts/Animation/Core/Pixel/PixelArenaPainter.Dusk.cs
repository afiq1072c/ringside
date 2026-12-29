using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The back yard at dusk, like the rest of the first company (WalkScenery.Yard, the cutscenes): the yard is painted in
    /// its own colours, then the evening is laid over it, warm by the ring's lamps and blue further out.
    /// </summary>
    public static partial class PixelArenaPainter
    {
        static readonly Rgba LampLight = Rgba.Hex(0xFFD884), Silhouette = Rgba.Hex(0x241E36);
        const int YardLampY = 26;
        static readonly int[] YardLamps = { 128, 352 };

        static void Dusk(PixelArenaLayers L, Style st, int seed)
        {
            var bg = L.Background;
            int w = bg.Width, h = bg.Height;
            var tint = EveningTint(w, h);
            Grade(bg, tint);
            foreach (var f in L.Crowd) Grade(f, tint);
            foreach (var c in new[] { L.RingBack, L.RingFront }) Grade(c, null);
            L.RopeColor = L.RopeColor.Shade(0.9f); L.RopeShade = L.RopeShade.Shade(0.9f);
            PaintRopes(L, null);

            // The sky goes in behind everything that is painted.
            var sky = new PixelCanvas(w, h);
            Gradient(sky, -My, 72, st.WallTop, st.WallBottom);
            Rect(sky, -Mx, 72, w, 40, st.WallBottom);
            var rng = new Random(seed * 13 + 5);
            for (int i = 0; i < 40; i++) Px(sky, rng.Next(-Mx, w - Mx), rng.Next(-My, 20), Rgba.Hex(0xE8E0D0));
            foreach (var (x, y, r) in new[] { (-70, 48, 26), (-36, 56, 18), (152, 52, 17), (250, 56, 14), (276, 50, 18), (452, 46, 24), (486, 56, 18), (560, 48, 26) })
            {
                sky.FillEllipse(x + Mx, y + My, r, r * 0.8f, Rgba.Hex(0x223A38));
                sky.FillEllipse(x - r / 4 + Mx, y - r / 4 + My, r / 2, r / 3, Rgba.Hex(0x305048));
            }
            Poly(sky, Silhouette, 176, 44, 212, 24, 248, 44, 248, 70, 176, 70); // the neighbours, at home
            Rect(sky, 192, 47, 9, 7, Rgba.Hex(0xE8B060)); Rect(sky, 222, 47, 9, 7, Rgba.Hex(0xE8B060));
            sky.Draw(bg, 0, 0);
            Array.Copy(sky.Pixels, bg.Pixels, bg.Pixels.Length);

            // What gives light: the kitchen windows, two lamps on poles, and a string of bulbs from the shed to the house.
            foreach (int x in new[] { 318, 372 }) { Rect(bg, x, 32, 16, 14, LampLight); Rect(bg, x + 7, 32, 2, 14, Silhouette); Rect(bg, x, 38, 16, 1, Silhouette); }
            foreach (int x in YardLamps)
            {
                Rect(bg, x - 1, YardLampY, 3, 70, Ink); Rect(bg, x, YardLampY, 1, 70, Rgba.Hex(0x5A5462));
                Rect(bg, x - 6, YardLampY - 5, 13, 7, Ink); Rect(bg, x - 5, YardLampY - 4, 11, 5, Rgba.Hex(0xFFF2C0));
                L.Lights.FillEllipse(x + Mx, YardLampY - 2 + My, 24, 15, new Rgba(255, 216, 132, 34));
                L.Lights.FillEllipse(x + Mx, YardLampY - 2 + My, 13, 9, new Rgba(255, 226, 160, 60));
            }
            String(bg, 84, 44, YardLamps[0], YardLampY); String(bg, YardLamps[0], YardLampY, YardLamps[1], YardLampY); String(bg, YardLamps[1], YardLampY, 480 + Mx, 34);
        }

        /// <summary>A sagging wire with bulbs on it.</summary>
        static void String(PixelCanvas c, int x0, int y0, int x1, int y1)
        {
            float sag = (x1 - x0) * 0.09f; int px = x0, py = y0;
            for (int x = x0; x <= x1; x += 2)
            {
                float t = (x - x0) / (float)(x1 - x0);
                int y = (int)(y0 + (y1 - y0) * t + sag * 4 * t * (1 - t));
                Ln(c, px, py, x, y, Ink); px = x; py = y;
                if (x > x0 + 4 && (x - x0) % 14 == 0) { Rect(c, x - 1, y + 1, 3, 3, Rgba.Hex(0xC87838)); Rect(c, x, y + 1, 1, 3, Rgba.Hex(0xFFE9B0)); Px(c, x - 1, y + 2, LampLight); Px(c, x + 1, y + 2, LampLight); }
            }
        }

        /// <summary>What each pixel of the yard is multiplied by (r, g, b): flat steps from the lamplight round the ring out to blue.</summary>
        static float[] EveningTint(int w, int h)
        {
            var t = new float[w * h * 3];
            float cx = Mx + Balance.PixelRingCenterX, cy = My + 142;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / 330f, dy = (y + 0.5f - cy) / 190f;
                    float far = Math.Min(1f, (float)Math.Sqrt(dx * dx + dy * dy) * 1.25f - 0.25f) * 5f;
                    float band = (float)Math.Floor(Math.Max(0f, far)), frac = Math.Max(0f, far) - band;
                    if (((x + y) & 1) == 0 ? frac > 0.5f : frac > 0.8f) band++;
                    float k = Math.Min(1f, band / 5f); int i = (y * w + x) * 3;
                    t[i] = 0.86f - 0.36f * k; t[i + 1] = 0.66f - 0.20f * k; t[i + 2] = 0.72f + 0.06f * k;
                }
            return t;
        }

        /// <summary>Lays the evening over a layer; without a tint map it is the lamplight on the ring itself.</summary>
        static void Grade(PixelCanvas c, float[] tint)
        {
            for (int i = 0; i < c.Pixels.Length; i++)
            {
                var p = c.Pixels[i];
                if (p.A == 0) continue;
                float r = tint == null ? 0.96f : tint[i * 3], g = tint == null ? 0.84f : tint[i * 3 + 1], b = tint == null ? 0.82f : tint[i * 3 + 2];
                c.Pixels[i] = new Rgba((byte)(p.R * r), (byte)(p.G * g), (byte)(p.B * b), p.A);
            }
        }
    }
}
