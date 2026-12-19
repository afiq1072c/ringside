using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>The painted layers of one arena (all the same size; top-left = screen px (-MarginX, -MarginY)).</summary>
    public sealed class PixelArenaLayers
    {
        public int Tier;
        /// <summary>Walls, floor, entrance stage/curtain, ramp (furthest back).</summary>
        public PixelCanvas Background;
        /// <summary>Crowd animation frames (drawn over the background, behind the ring).</summary>
        public PixelCanvas[] Crowd;
        /// <summary>Mat, skirts, back posts and back ropes (behind the wrestlers).</summary>
        public PixelCanvas RingBack;
        /// <summary>Front posts, side and front ropes (in front of the wrestlers).</summary>
        public PixelCanvas RingFront;
        /// <summary>Clear color around the art (camera background).</summary>
        public Rgba Sky;
        public int Width => Background.Width;
        public int Height => Background.Height;
    }

    /// <summary>
    /// Paints the ring, ropes, turnbuckles, apron, entrance curtain + ramp, crowd (pixel heads, 2 animation
    /// frames) and per-tier dressing (0 backyard, 1 indie hall, 2 TV studio, 3 big arena) at PPU 16.
    /// Fixed, slightly high camera: the ring is a trapezoid (back edge narrower than the front), the
    /// whole ring and the crowd/apron edges are in view. Pure C#, deterministic per (tier, seed).
    /// </summary>
    public static class PixelArenaPainter
    {
        sealed class Style
        {
            public Rgba WallTop, WallBottom, Floor, FloorAlt, Mat, MatEdge, Skirt, SkirtTrim, Rope, RopeShade, Post, Pad, Ramp, RampEdge, Curtain, CurtainShade, Rail;
            public float CrowdDensity, CrowdDark;
            public int CrowdRows;
        }

        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        static int Mx => Balance.PixelArenaMarginX;
        static int My => Balance.PixelArenaMarginY;

        static Style StyleFor(int tier)
        {
            switch (tier)
            {
                case 0:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x6FB6F0), WallBottom = Rgba.Hex(0xB4E0FA), Floor = Rgba.Hex(0x58A83C), FloorAlt = Rgba.Hex(0x47902F),
                        Mat = Rgba.Hex(0x5AA8E8), MatEdge = Rgba.Hex(0x3C7FC0), Skirt = Rgba.Hex(0x2D5FA8), SkirtTrim = Rgba.Hex(0xE8E8E8),
                        Rope = Rgba.Hex(0xF5D33C), RopeShade = Rgba.Hex(0xB08A20), Post = Rgba.Hex(0x8A5A32), Pad = Rgba.Hex(0xE04848),
                        Ramp = Rgba.Hex(0x9C7A50), RampEdge = Rgba.Hex(0x7A5A38), Curtain = Rgba.Hex(0xA8643A), CurtainShade = Rgba.Hex(0x7E4628),
                        Rail = Rgba.Hex(0x9E6C3C), CrowdDensity = 0.22f, CrowdDark = 1f, CrowdRows = 2,
                    };
                case 1:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x4A3B38), WallBottom = Rgba.Hex(0x6E5648), Floor = Rgba.Hex(0xB07A44), FloorAlt = Rgba.Hex(0x9A6838),
                        Mat = Rgba.Hex(0xDCDCE2), MatEdge = Rgba.Hex(0xB2B2BC), Skirt = Rgba.Hex(0x23305E), SkirtTrim = Rgba.Hex(0xE8E8E8),
                        Rope = Rgba.Hex(0xE0383C), RopeShade = Rgba.Hex(0x9A2428), Post = Rgba.Hex(0x9A9AA8), Pad = Rgba.Hex(0x23305E),
                        Ramp = Rgba.Hex(0x3A3440), RampEdge = Rgba.Hex(0x25202C), Curtain = Rgba.Hex(0x26222E), CurtainShade = Rgba.Hex(0x16131C),
                        Rail = Rgba.Hex(0x8C8C98), CrowdDensity = 0.55f, CrowdDark = 0.85f, CrowdRows = 5,
                    };
                case 2:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x0C0B1A), WallBottom = Rgba.Hex(0x1C1A34), Floor = Rgba.Hex(0x22203A), FloorAlt = Rgba.Hex(0x1A1830),
                        Mat = Rgba.Hex(0xC4CCDE), MatEdge = Rgba.Hex(0x98A2BC), Skirt = Rgba.Hex(0x121218), SkirtTrim = Rgba.Hex(0x3C6CF0),
                        Rope = Rgba.Hex(0x3C6CF0), RopeShade = Rgba.Hex(0x24409C), Post = Rgba.Hex(0xC0C0CC), Pad = Rgba.Hex(0x3C6CF0),
                        Ramp = Rgba.Hex(0x30304A), RampEdge = Rgba.Hex(0x5A80F0), Curtain = Rgba.Hex(0x1E2450), CurtainShade = Rgba.Hex(0x121634),
                        Rail = Rgba.Hex(0x3C6CF0), CrowdDensity = 0.85f, CrowdDark = 0.55f, CrowdRows = 7,
                    };
                default:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x05050E), WallBottom = Rgba.Hex(0x120E22), Floor = Rgba.Hex(0x14121E), FloorAlt = Rgba.Hex(0x0E0C16),
                        Mat = Rgba.Hex(0xF2F2F6), MatEdge = Rgba.Hex(0xC8C8D4), Skirt = Rgba.Hex(0x9C1420), SkirtTrim = Rgba.Hex(0xF5C842),
                        Rope = Rgba.Hex(0xF5C842), RopeShade = Rgba.Hex(0xA88420), Post = Rgba.Hex(0xD8C070), Pad = Rgba.Hex(0x9C1420),
                        Ramp = Rgba.Hex(0x8C1420), RampEdge = Rgba.Hex(0xF5C842), Curtain = Rgba.Hex(0x2A0A10), CurtainShade = Rgba.Hex(0x180408),
                        Rail = Rgba.Hex(0xF5C842), CrowdDensity = 0.96f, CrowdDark = 0.5f, CrowdRows = 8,
                    };
            }
        }

        public static PixelArenaLayers Paint(int tier, int seed)
        {
            tier = Math.Max(0, Math.Min(3, tier));
            var st = StyleFor(tier);
            int w = Balance.PixelRefWidth + Mx * 2, h = Balance.PixelRefHeight + My * 2;
            var L = new PixelArenaLayers
            {
                Tier = tier, Sky = st.WallTop,
                Background = new PixelCanvas(w, h), RingBack = new PixelCanvas(w, h), RingFront = new PixelCanvas(w, h),
                Crowd = new[] { new PixelCanvas(w, h), new PixelCanvas(w, h) },
            };
            Backdrop(L.Background, st, tier, seed);
            Stage(L.Background, st, tier);
            CrowdLayer(L.Crowd, st, tier, seed);
            Ring(L.RingBack, L.RingFront, st, tier);
            return L;
        }

        // ------------------------------------------------------------------ helpers (screen coords)

        static void Rect(PixelCanvas c, int sx, int sy, int w, int h, Rgba col) => c.FillRect(sx + Mx, sy + My, w, h, col);
        static void Px(PixelCanvas c, int sx, int sy, Rgba col) => c.Set(sx + Mx, sy + My, col);
        static void Ln(PixelCanvas c, int x0, int y0, int x1, int y1, Rgba col) => c.Line(x0 + Mx, y0 + My, x1 + Mx, y1 + My, col);
        static void Poly(PixelCanvas c, Rgba col, params float[] xy)
        {
            var xs = new float[xy.Length / 2]; var ys = new float[xy.Length / 2];
            for (int i = 0; i < xs.Length; i++) { xs[i] = xy[i * 2] + Mx; ys[i] = xy[i * 2 + 1] + My; }
            c.FillPolygon(xs, ys, col);
        }

        /// <summary>Two-color ordered dither band (top color -> bottom color).</summary>
        static void Gradient(PixelCanvas c, int y0, int y1, Rgba top, Rgba bottom)
        {
            for (int y = y0; y < y1; y++)
            {
                float t = (y - y0) / (float)Math.Max(1, y1 - y0 - 1);
                int steps = 4; float q = t * steps; int band = (int)q; float frac = q - band;
                for (int x = -Mx; x < Balance.PixelRefWidth + Mx; x++)
                {
                    bool up = ((x + y) & 1) == 0 ? frac > 0.5f : frac > 0.75f;
                    float tt = Math.Min(steps, band + (up ? 1 : 0)) / (float)steps;
                    Px(c, x, y, top.Mix(bottom, tt));
                }
            }
        }

        // ------------------------------------------------------------------ backdrop + floor

        static void Backdrop(PixelCanvas c, Style st, int tier, int seed)
        {
            var rng = new Random(seed ^ 0x5EED);
            int top = -My, wallEnd = 98, right = Balance.PixelRefWidth + Mx;
            Gradient(c, top, wallEnd, st.WallTop, st.WallBottom);
            switch (tier)
            {
                case 0:
                    // Sun, clouds, house, fence.
                    c.FillEllipse(420 + Mx, 22 + My, 11, 11, Rgba.Hex(0xFFE36A));
                    for (int i = 0; i < 5; i++)
                    {
                        int cx = 140 + i * 70 + rng.Next(-10, 10), cy = 12 + rng.Next(0, 18);
                        c.FillEllipse(cx + Mx, cy + My, 14, 4, Rgba.Hex(0xF6FBFF)); c.FillEllipse(cx + 6 + Mx, cy - 3 + My, 8, 4, Rgba.White);
                    }
                    Rect(c, 300, 18, 110, 52, Rgba.Hex(0xE8D8B4)); Poly(c, Rgba.Hex(0x9A3C30), 292, 20, 418, 20, 404, 4, 306, 4);
                    Rect(c, 318, 32, 16, 14, Rgba.Hex(0x7FB8E6)); Rect(c, 372, 32, 16, 14, Rgba.Hex(0x7FB8E6)); Rect(c, 346, 40, 14, 30, Rgba.Hex(0x8A5A32));
                    for (int x = -Mx; x < right; x += 8)
                    {
                        Rect(c, x, 58, 7, 40, (x / 8) % 2 == 0 ? Rgba.Hex(0xB0804C) : Rgba.Hex(0xA0723F));
                        Rect(c, x + 7, 58, 1, 40, Rgba.Hex(0x6E4824)); Poly(c, Rgba.Hex(0xB0804C), x, 58, x + 7, 58, x + 3.5f, 54);
                    }
                    Rect(c, -Mx, 66, right + Mx, 2, Rgba.Hex(0x6E4824)); Rect(c, -Mx, 88, right + Mx, 2, Rgba.Hex(0x6E4824));
                    break;
                case 1:
                    // Painted cinder-block wall, high windows, banner.
                    for (int y = 0; y < wallEnd; y += 6) Ln(c, -Mx, y, right, y, st.WallTop.Shade(0.8f));
                    for (int y = 0; y < wallEnd; y += 6) for (int x = (y / 6) % 2 * 8; x < right; x += 16) Ln(c, x, y, x, y + 5, st.WallTop.Shade(0.8f));
                    for (int i = 0; i < 4; i++) { Rect(c, 150 + i * 80, 6, 34, 14, Rgba.Hex(0x9CC2DE)); Rect(c, 150 + i * 80 + 16, 6, 2, 14, st.WallTop); }
                    Rect(c, 196, 24, 120, 12, Rgba.Hex(0xC82C30)); Rect(c, 200, 27, 112, 6, Rgba.Hex(0xF2E6C8));
                    for (int x = 206; x < 306; x += 6) Rect(c, x, 28, 3, 4, Rgba.Hex(0xC82C30));
                    // Bleacher steps.
                    for (int r = 0; r < 6; r++) Rect(c, 112, 44 + r * 9, 400, 2, Rgba.Hex(0x8C8C98));
                    break;
                case 2:
                    // Lighting truss + lamps, side LED walls.
                    Rect(c, -Mx, 2, right + Mx, 5, Rgba.Hex(0x5A5A6E));
                    for (int x = -Mx; x < right; x += 6) { Ln(c, x, 2, x + 3, 6, Rgba.Hex(0x34344A)); Ln(c, x + 3, 6, x + 6, 2, Rgba.Hex(0x34344A)); }
                    for (int i = 0; i < 9; i++) { int lx = 130 + i * 30; Rect(c, lx, 7, 5, 4, Rgba.Hex(0x2A2A38)); Rect(c, lx + 1, 10, 3, 2, Rgba.Hex(0xFFF2B0)); }
                    for (int i = 0; i < 2; i++)
                    {
                        int x0 = i == 0 ? 160 : 330;
                        Rect(c, x0, 16, 70, 22, Rgba.Hex(0x0A0A12));
                        for (int y = 18; y < 36; y += 2) for (int x = x0 + 2; x < x0 + 68; x += 2) Px(c, x, y, ((x + y) / 2) % 5 == 0 ? Rgba.Hex(0x3C6CF0) : Rgba.Hex(0x1C2450));
                    }
                    break;
                default:
                    // Jumbotron, banners, spot rigs.
                    Rect(c, 186, 6, 108, 38, Rgba.Hex(0x2A2A34)); Rect(c, 189, 9, 102, 32, Rgba.Hex(0x0E0A16));
                    for (int y = 11; y < 39; y++) for (int x = 191; x < 289; x++)
                        if (((x * 3 + y * 7) % 11) == 0) Px(c, x, y, Rgba.Hex(0x9C1420));
                    Rect(c, 206, 20, 68, 10, Rgba.Hex(0xF5C842)); Rect(c, 209, 22, 62, 6, Rgba.Hex(0x9C1420));
                    for (int i = 0; i < 6; i++) { int bx = 126 + i * 44 + (i >= 3 ? 130 : 0) - (i >= 3 ? 130 : 0); if (bx > 180 && bx < 300) continue; Rect(c, bx, 4, 14, 24, i % 2 == 0 ? Rgba.Hex(0x9C1420) : Rgba.Hex(0xF5C842)); Poly(c, i % 2 == 0 ? Rgba.Hex(0x9C1420) : Rgba.Hex(0xF5C842), bx, 28, bx + 14, 28, bx + 7, 33); }
                    for (int i = 0; i < 14; i++) { int lx = 110 + i * 28; Px(c, lx, 1, Rgba.Hex(0xFFF6D0)); Px(c, lx + 1, 1, Rgba.Hex(0xFFF6D0)); }
                    break;
            }

            // Floor (from the back barricade to the bottom), with a subtle pattern.
            for (int y = wallEnd; y < Balance.PixelRefHeight + My; y++)
                for (int x = -Mx; x < right; x++)
                {
                    bool alt = tier == 0 ? rng.Next(7) == 0 : tier == 1 ? (y % 7 == 0) : ((x / 4 + y / 4) % 2 == 0 && tier == 2);
                    Px(c, x, y, alt ? st.FloorAlt : st.Floor);
                }
            if (tier >= 2)
            {
                // Mats around the ring.
                Poly(c, tier == 3 ? Rgba.Hex(0x1C1A2A) : Rgba.Hex(0x1E2C64), 82, 100, 398, 100, 420, 232, 60, 232);
            }
            // Back barricade (in front of the back crowd) and the front barricade.
            if (tier > 0)
            {
                Rect(c, 112, 96, 400, 4, st.Rail); Rect(c, 112, 99, 400, 1, st.Rail.Shade(0.6f));
                Rect(c, -Mx, 232, Balance.PixelRefWidth + Mx * 2, 4, st.Rail); Rect(c, -Mx, 235, Balance.PixelRefWidth + Mx * 2, 1, st.Rail.Shade(0.6f));
            }
        }

        // ------------------------------------------------------------------ entrance stage + ramp

        static void Stage(PixelCanvas c, Style st, int tier)
        {
            int cx = Balance.PixelCurtainX, cy = Balance.PixelCurtainY;
            // Ramp / aisle from the stage down to ringside.
            float rx0 = cx - 13, rx1 = cx + 13, bx = Balance.PixelRampBottomX;
            int by = Balance.PixelRampBottomY;
            Poly(c, st.RampEdge, rx0 - 2, cy, rx1 + 2, cy, bx + 16, by + 4, bx - 16, by + 4);
            Poly(c, st.Ramp, rx0, cy, rx1, cy, bx + 14, by + 2, bx - 14, by + 2);
            if (tier == 3)
                for (int y = cy + 6; y < by; y += 10) { float t = (y - cy) / (float)(by - cy); int x = (int)(cx + (bx - cx) * t); Rect(c, x - 1, y, 3, 2, st.RampEdge); }
            if (tier == 0)
            {
                // Shed with a door instead of a curtain.
                Rect(c, cx - 26, cy - 46, 52, 46, Rgba.Hex(0x8C5A34)); Poly(c, Rgba.Hex(0x5C3A22), cx - 30, cy - 44, cx + 30, cy - 44, cx, cy - 58);
                for (int x = cx - 24; x < cx + 26; x += 5) Rect(c, x, cy - 44, 1, 44, Rgba.Hex(0x6E4628));
                Rect(c, cx - 9, cy - 30, 18, 30, Ink); Rect(c, cx - 8, cy - 29, 16, 29, Rgba.Hex(0x3A2414));
                return;
            }
            // Stage deck + curtain + header.
            Rect(c, cx - 36, cy - 6, 72, 8, st.RampEdge); Rect(c, cx - 36, cy - 6, 72, 2, st.RampEdge.Lighten(0.2f));
            Rect(c, cx - 30, cy - 50, 60, 44, st.Curtain);
            for (int x = cx - 30; x < cx + 30; x += 5) { Rect(c, x, cy - 50, 2, 44, st.CurtainShade); Px(c, x + 3, cy - 50, st.Curtain.Lighten(0.15f)); }
            Rect(c, cx - 2, cy - 46, 4, 40, Ink); // the split in the curtain
            Rect(c, cx - 34, cy - 56, 68, 8, tier >= 2 ? Rgba.Hex(0x0A0A12) : Rgba.Hex(0x3A3440));
            for (int x = cx - 32; x < cx + 32; x += 3) Px(c, x, cy - 52, tier == 3 ? Rgba.Hex(0xF5C842) : tier == 2 ? Rgba.Hex(0x3C6CF0) : Rgba.Hex(0xC8C8D0));
            if (tier >= 2)
            {
                // Light towers either side of the stage.
                foreach (int px in new[] { cx - 40, cx + 36 })
                {
                    Rect(c, px, cy - 58, 4, 58, Rgba.Hex(0x3A3A4A));
                    for (int y = cy - 54; y < cy - 4; y += 8) Rect(c, px, y, 4, 2, tier == 3 ? Rgba.Hex(0xFFD860) : Rgba.Hex(0x9CB8FF));
                }
            }
        }

        // ------------------------------------------------------------------ crowd

        static void CrowdLayer(PixelCanvas[] frames, Style st, int tier, int seed)
        {
            var rng = new Random(seed * 31 + tier);
            int right = Balance.PixelRefWidth + Mx;
            // Back stands: rows from the top of the stands down to the back barricade.
            int rows = st.CrowdRows;
            for (int r = 0; r < rows; r++)
            {
                int y = 94 - (rows - 1 - r) * 8; // feet row of this crowd row (front row lowest)
                if (tier == 0) y = 96 - r * 4;
                float dark = st.CrowdDark + (1f - st.CrowdDark) * (r / (float)Math.Max(1, rows - 1));
                for (int x = 112 + (r % 2) * 4; x < right - 4; x += 8)
                {
                    if (rng.NextDouble() > st.CrowdDensity) continue;
                    Fan(frames, x + rng.Next(-1, 2), y, dark, rng, tier, false);
                }
            }
            // Front rows (backs of heads) along the bottom edge, in front of the front barricade.
            if (tier > 0)
            {
                for (int r = 0; r < 2; r++)
                    for (int x = -Mx + 4 + r * 4; x < right - 2; x += 8)
                    {
                        if (rng.NextDouble() > Math.Min(1f, st.CrowdDensity + 0.15f)) continue;
                        Fan(frames, x + rng.Next(-1, 2), 252 + r * 14, 0.55f + r * 0.1f, rng, tier, true);
                    }
            }
            else
            {
                // Backyard: a few kids sitting on the grass at the front.
                for (int i = 0; i < 9; i++) Fan(frames, 120 + i * 30 + rng.Next(-6, 6), 254, 1f, rng, tier, true);
            }
            // Camera flashes (TV + arena) on the second frame.
            if (tier >= 2)
                for (int i = 0; i < 10 + tier * 6; i++)
                {
                    int fx = rng.Next(120, 500), fy = rng.Next(40, 92);
                    Px(frames[1], fx, fy, Rgba.White); Px(frames[1], fx + 1, fy, Rgba.Hex(0xFFF6C8)); Px(frames[1], fx, fy - 1, Rgba.Hex(0xFFF6C8));
                }
        }

        static readonly Rgba[] Shirts =
        {
            Rgba.Hex(0xD83A3A), Rgba.Hex(0x3A6AD8), Rgba.Hex(0xE8E8E8), Rgba.Hex(0x2E2E36), Rgba.Hex(0x3AB060), Rgba.Hex(0xE8C83A),
            Rgba.Hex(0x9A4AC8), Rgba.Hex(0xE8843A), Rgba.Hex(0x48B8C8),
        };
        static readonly Rgba[] Skins = { Rgba.Hex(0xF6CCA6), Rgba.Hex(0xE0A878), Rgba.Hex(0xB57A50), Rgba.Hex(0x8A5634), Rgba.Hex(0x5E3A24) };
        static readonly Rgba[] Hairs = { Rgba.Hex(0x2A1A10), Rgba.Hex(0x5A3A1C), Rgba.Hex(0xD8B860), Rgba.Hex(0x1A1A1A), Rgba.Hex(0x9A3A20), Rgba.Hex(0xB8B8C0) };

        /// <summary>One fan: 4x4 head + 6x5 shirt. Frame 1: some bob up 1 px, some throw their arms up.</summary>
        static void Fan(PixelCanvas[] frames, int x, int y, float dark, Random rng, int tier, bool fromBehind)
        {
            var shirt = Shirts[rng.Next(Shirts.Length)].Shade(dark);
            var skin = Skins[rng.Next(Skins.Length)].Shade(dark);
            var hair = Hairs[rng.Next(Hairs.Length)].Shade(dark);
            var ink = Ink;
            int mode = rng.Next(10); // 0..3 arms up on frame 1, 4..6 bob, rest still
            for (int f = 0; f < frames.Length; f++)
            {
                var c = frames[f];
                int dy = f == 1 && mode >= 4 && mode <= 6 ? -1 : 0;
                bool arms = f == 1 && mode <= 3;
                int by = y + dy;
                // Shirt.
                Rect(c, x - 3, by - 5, 6, 5, shirt);
                Rect(c, x - 3, by - 5, 1, 5, shirt.Shade(0.75f));
                // Head.
                Rect(c, x - 2, by - 9, 4, 4, skin);
                if (fromBehind) Rect(c, x - 2, by - 9, 4, 3, hair);
                else { Rect(c, x - 2, by - 9, 4, 1, hair); Px(c, x - 2, by - 8, hair); }
                Px(c, x - 3, by - 8, ink); Px(c, x + 2, by - 8, ink); Px(c, x - 1, by - 10, ink); Px(c, x, by - 10, ink);
                if (arms) { Rect(c, x - 4, by - 12, 1, 6, skin); Rect(c, x + 3, by - 12, 1, 6, skin); }
            }
        }

        // ------------------------------------------------------------------ ring

        static void Ring(PixelCanvas back, PixelCanvas front, Style st, int tier)
        {
            float cx = Balance.PixelRingCenterX;
            float by = Balance.PixelRingBackY, fy = Balance.PixelRingFrontY;
            float bl = PixelLayout.MatBackLeft, br = PixelLayout.MatBackRight, fl = PixelLayout.MatFrontLeft, fr = PixelLayout.MatFrontRight;
            int sk = Balance.PixelRingSkirt;

            // Shadow on the floor around the ring.
            Poly(back, new Rgba(0, 0, 0, 70), fl - 6, fy + sk + 3, fr + 6, fy + sk + 3, fr + 2, fy + 2, fl - 2, fy + 2);
            // Side skirts (visible because the sides recede) and the front skirt.
            Poly(back, st.Skirt.Shade(0.7f), fl, fy, bl, by, bl, by + sk * 0.75f, fl, fy + sk);
            Poly(back, st.Skirt.Shade(0.7f), fr, fy, br, by, br, by + sk * 0.75f, fr, fy + sk);
            Poly(back, st.Skirt, fl, fy, fr, fy, fr, fy + sk, fl, fy + sk);
            Rect(back, (int)fl, (int)fy + sk - 4, (int)(fr - fl), 4, st.Skirt.Shade(0.8f));
            Rect(back, (int)fl, (int)fy + 1, (int)(fr - fl), 2, st.SkirtTrim);
            if (tier >= 1)
            {
                // Promotion logo panel on the skirt.
                int lw = tier == 3 ? 72 : 52;
                Rect(back, (int)cx - lw / 2, (int)fy + 7, lw, 11, st.SkirtTrim);
                Rect(back, (int)cx - lw / 2 + 2, (int)fy + 9, lw - 4, 7, st.Skirt.Shade(0.6f));
                for (int x = (int)cx - lw / 2 + 5; x < cx + lw / 2 - 5; x += 4) Rect(back, x, (int)fy + 11, 2, 3, st.SkirtTrim);
            }
            else
            {
                for (int x = (int)fl + 4; x < fr - 4; x += 12) Rect(back, x, (int)fy + 6, 6, sk - 12, Rgba.Hex(0x264E90));
            }
            // Mat with an apron edge band and a darker outline.
            Poly(back, Ink, fl - 1, fy + 1, fr + 1, fy + 1, br + 1, by - 1, bl - 1, by - 1);
            Poly(back, st.MatEdge, fl, fy, fr, fy, br, by, bl, by);
            int ins = Balance.PixelApronInset;
            float ihb = Balance.PixelRingBackHalf - ins, ihf = Balance.PixelRingFrontHalf - ins;
            Poly(back, st.Mat, cx - ihf, fy - ins / 2f, cx + ihf, fy - ins / 2f, cx + ihb, by + ins / 2f, cx - ihb, by + ins / 2f);
            // Subtle mat texture: a few dithered seams + center logo.
            for (int y = (int)by + 12; y < fy - 6; y += 22)
                for (int x = (int)(cx - PixelLayout.MatHalfAt(y) + 10); x < cx + PixelLayout.MatHalfAt(y) - 10; x += 2) Px(back, x, y, st.Mat.Shade(0.93f));
            if (tier >= 2)
            {
                var logo = tier == 3 ? Rgba.Hex(0xE8D0D4) : Rgba.Hex(0xB0BAD4);
                back.FillEllipse(cx + Mx, (by + fy) / 2f + 4 + My, 30, 14, logo);
                back.FillEllipse(cx + Mx, (by + fy) / 2f + 4 + My, 24, 10, st.Mat);
            }

            // Posts: 0 BL, 1 BR (back layer), 2 FL, 3 FR (front layer). Ropes between post tops.
            var ropeH = Balance.PixelRopeHeights;
            int[] px = new int[4], py = new int[4];
            for (int i = 0; i < 4; i++) PixelLayout.PostBase(i, out px[i], out py[i]);
            void Rope(PixelCanvas c, int a, int b)
            {
                foreach (int rh in ropeH)
                {
                    Ln(c, px[a], py[a] - rh, px[b], py[b] - rh, st.Rope);
                    Ln(c, px[a], py[a] - rh + 1, px[b], py[b] - rh + 1, st.RopeShade);
                }
            }
            void Post(PixelCanvas c, int i)
            {
                int ph = Balance.PixelPostHeight;
                Rect(c, px[i] - 2, py[i] - ph, 5, ph + 1, Ink);
                Rect(c, px[i] - 1, py[i] - ph + 1, 3, ph - 1, st.Post);
                Rect(c, px[i] + 1, py[i] - ph + 1, 1, ph - 1, st.Post.Shade(0.75f));
                foreach (int rh in ropeH)
                {
                    Rect(c, px[i] - 3, py[i] - rh - 2, 7, 5, Ink);
                    Rect(c, px[i] - 2, py[i] - rh - 1, 5, 3, st.Pad);
                    Px(c, px[i] - 2, py[i] - rh - 1, st.Pad.Lighten(0.3f));
                }
            }
            Rope(back, 0, 1);
            Post(back, 0); Post(back, 1);
            Rope(front, 0, 2); Rope(front, 1, 3); Rope(front, 2, 3);
            Post(front, 2); Post(front, 3);
            // Ring steps at the front-left corner (floor level).
            Rect(back, (int)fl - 12, (int)fy + sk - 12, 12, 12, Ink);
            Rect(back, (int)fl - 11, (int)fy + sk - 11, 10, 4, st.Post.Shade(0.8f));
            Rect(back, (int)fl - 11, (int)fy + sk - 6, 10, 5, st.Post.Shade(0.65f));
        }
    }
}
