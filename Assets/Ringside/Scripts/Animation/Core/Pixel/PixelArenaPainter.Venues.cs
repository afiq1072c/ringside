using System;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The two buildings of the Young Lion path: the promotion's training dojo and an unnamed hall on the overseas tour.
    /// Same layout as the small hall (ring, entrance at the left, front rail); only the room around it differs.
    /// No real places, flags or promotions.
    /// </summary>
    public static partial class PixelArenaPainter
    {
        static Style VenueStyle(ArenaVenue venue) => venue == ArenaVenue.Dojo
            ? new Style
            {
                WallTop = Rgba.Hex(0xD9CFB6), WallBottom = Rgba.Hex(0xCDBF9E), Floor = Rgba.Hex(0x9A6E40), FloorAlt = Rgba.Hex(0x7E5730),
                Mat = Rgba.Hex(0xD6D0BE), MatEdge = Rgba.Hex(0xA8A292), Skirt = Rgba.Hex(0x1E1C24), SkirtTrim = Rgba.Hex(0xC8C2B0),
                Rope = Rgba.Hex(0x34303C), RopeShade = Rgba.Hex(0x1A1820), Post = Rgba.Hex(0x8A8A96), Pad = Rgba.Hex(0x26242E),
                Ramp = Rgba.Hex(0x9CA864), RampEdge = Rgba.Hex(0x2E3A28), Curtain = Rgba.Hex(0x6E4A2C), CurtainShade = Rgba.Hex(0x4A301C),
                Rail = Rgba.Hex(0x8A5E36), CrowdDensity = 0.3f, CrowdDark = 1f, CrowdRows = 1,
            }
            : new Style
            {
                WallTop = Rgba.Hex(0x6E342C), WallBottom = Rgba.Hex(0x8C463A), Floor = Rgba.Hex(0x4A3428), FloorAlt = Rgba.Hex(0x38261E),
                Mat = Rgba.Hex(0xA8B0C0), MatEdge = Rgba.Hex(0x808898), Skirt = Rgba.Hex(0x1E4636), SkirtTrim = Rgba.Hex(0xE8DCB8),
                Rope = Rgba.Hex(0xE8E4D8), RopeShade = Rgba.Hex(0x9C9888), Post = Rgba.Hex(0x6E6458), Pad = Rgba.Hex(0x1E4636),
                Ramp = Rgba.Hex(0x3A2A24), RampEdge = Rgba.Hex(0x241A16), Curtain = Rgba.Hex(0x1E4636), CurtainShade = Rgba.Hex(0x12291F),
                Rail = Rgba.Hex(0x6E5A46), CrowdDensity = 0.75f, CrowdDark = 0.65f, CrowdRows = 4,
            };

        static void PaintVenueRoom(PixelArenaLayers L, Style st, ArenaVenue venue, int seed)
        {
            var c = L.Background;
            int top = -My, wallEnd = 98, right = Balance.PixelRefWidth + Mx;
            Gradient(c, top, wallEnd, st.WallTop, st.WallBottom);
            if (venue == ArenaVenue.Dojo) DojoWall(c, right);
            else BrickWall(c, st, wallEnd, right);

            // Plank floor: long boards with staggered end joints.
            for (int y = wallEnd; y < Balance.PixelRefHeight + My; y++)
            {
                int row = (y - wallEnd) / 7;
                bool seam = (y - wallEnd) % 7 == 6;
                for (int x = -Mx; x < right; x++)
                    Px(c, x, y, seam || (x + Mx + row * 23) % 64 == 0 ? st.FloorAlt : st.Floor);
            }
            Rect(c, -Mx, 96, right + Mx, 4, st.Rail); Rect(c, -Mx, 99, right + Mx, 1, st.Rail.Shade(0.6f));

            if (venue == ArenaVenue.Dojo) { DojoEntrance(c, st); DojoCrowd(L.Crowd, seed); }
            else { Stage(c, st, 1); Balcony(L.Crowd, seed, right); CrowdLayer(L.Crowd, st, 1, seed); }
        }

        /// <summary>Plaster over wood panelling, paper windows, hanging scrolls and the rack of name boards.</summary>
        static void DojoWall(PixelCanvas c, int right)
        {
            var wood = Rgba.Hex(0x7A5230); var dark = Rgba.Hex(0x55371F); var paper = Rgba.Hex(0xF4EEDC);
            // Beams and posts.
            Rect(c, -Mx, 18, right + Mx, 5, dark); Rect(c, -Mx, 74, right + Mx, 4, dark);
            for (int x = -Mx + 8; x < right; x += 96) Rect(c, x, 18, 5, 80, dark);
            // Wood panelling under the middle beam.
            Rect(c, -Mx, 78, right + Mx, 18, wood);
            for (int x = -Mx; x < right; x += 12) Rect(c, x, 78, 1, 18, dark);
            // Paper windows (light through wooden lattice).
            foreach (int wx in new[] { -80, 112, 208, 400, 496 })
            {
                Rect(c, wx - 1, 32, 62, 40, dark); Rect(c, wx + 1, 34, 58, 36, paper);
                for (int x = wx + 10; x < wx + 58; x += 10) Rect(c, x, 34, 1, 36, wood);
                for (int y = 43; y < 69; y += 9) Rect(c, wx + 1, y, 58, 1, wood);
            }
            // Two hanging scrolls with brush strokes (no lettering).
            foreach (int sx in new[] { 184, 372 })
            {
                Rect(c, sx - 1, 30, 16, 44, Rgba.Hex(0x8C2C28)); Rect(c, sx + 1, 33, 12, 38, paper);
                Rect(c, sx - 2, 29, 18, 2, dark); Rect(c, sx - 2, 73, 18, 2, dark);
                for (int k = 0; k < 3; k++)
                {
                    int y = 37 + k * 11;
                    Rect(c, sx + 4, y, 6, 2, Ink); Rect(c, sx + 6, y, 2, 8, Ink); Ln(c, sx + 6, y + 4, sx + 3, y + 7, Ink); Px(c, sx + 9, y + 6, Ink);
                }
            }
            // Name boards in a rack, in the middle of the wall.
            Rect(c, 278, 38, 86, 34, dark);
            for (int r = 0; r < 2; r++)
                for (int x = 281; x < 360; x += 7)
                {
                    Rect(c, x, 41 + r * 16, 5, 12, Rgba.Hex(0xD8B478)); Rect(c, x + 2, 43 + r * 16, 1, 7 - ((x + r) % 3), Ink);
                }
        }

        /// <summary>A sliding wooden door and a strip of straw mats down to ringside: no stage, no curtain.</summary>
        static void DojoEntrance(PixelCanvas c, Style st)
        {
            int cx = Balance.PixelCurtainX, cy = Balance.PixelCurtainY;
            int bx = Balance.PixelRampBottomX, by = Balance.PixelRampBottomY;
            Poly(c, st.RampEdge, cx - 15, cy, cx + 15, cy, bx + 16, by + 4, bx - 16, by + 4);
            Poly(c, st.Ramp, cx - 13, cy, cx + 13, cy, bx + 14, by + 2, bx - 14, by + 2);
            for (int y = cy + 22; y < by; y += 26) { float t = (y - cy) / (float)(by - cy); int x = (int)(cx + (bx - cx) * t); Rect(c, x - 14, y, 28, 1, st.RampEdge); }
            Rect(c, cx - 27, cy - 50, 54, 50, st.CurtainShade);
            Rect(c, cx - 24, cy - 47, 48, 47, Ink); // the open doorway
            foreach (int px in new[] { cx - 24, cx + 10 }) // the two leaves, slid apart
            {
                Rect(c, px, cy - 47, 14, 47, st.Curtain); Rect(c, px + 2, cy - 44, 10, 26, Rgba.Hex(0xE8E2CE));
                Rect(c, px + 6, cy - 44, 1, 26, st.Curtain); Rect(c, px + 2, cy - 31, 10, 1, st.Curtain);
            }
        }

        /// <summary>A few trainees in matching black track suits: a row along the back wall and a few seen from behind out front.</summary>
        static void DojoCrowd(PixelCanvas[] frames, int seed)
        {
            var rng = new Random(seed * 31 + 7);
            var suit = Rgba.Hex(0x23212C);
            int right = Balance.PixelRefWidth + Mx;
            for (int x = -Mx + 10; x < right - 8; x += 13)
            {
                if (x > Balance.PixelCurtainX - 40 && x < Balance.PixelCurtainX + 40) continue;
                if (rng.NextDouble() > 0.55) continue;
                int fx = x + rng.Next(-1, 2);
                Fan(frames, fx, 93, 1f, rng, 1, false, suit);
                foreach (var f in frames) Rect(f, fx - 4, 93, 8, 3, suit); // kneeling legs
            }
            for (int x = -Mx + 16; x < right - 12; x += 34)
            {
                if (rng.NextDouble() > 0.6) continue;
                int fx = x + rng.Next(-3, 4), fy = Balance.PixelFrontBarricadeY + 22;
                Fan(frames, fx, fy, 0.9f, rng, 1, true, suit);
                foreach (var f in frames) Rect(f, fx - 3, fy - 3, 6, 1, Rgba.Hex(0xE8E8E8));
            }
        }

        /// <summary>An old brick hall: courses of brick, tall arched windows with the evening outside, iron roof ties.</summary>
        static void BrickWall(PixelCanvas c, Style st, int wallEnd, int right)
        {
            var mortar = st.WallTop.Shade(0.72f);
            for (int y = -My; y < wallEnd; y += 5)
            {
                Ln(c, -Mx, y, right, y, mortar);
                for (int x = -Mx + (((y + My) / 5) % 2) * 6; x < right; x += 12) Ln(c, x, y, x, y + 4, mortar);
            }
            var stone = Rgba.Hex(0xC8B896); var glass = Rgba.Hex(0x2C3A68);
            for (int wx = -60; wx < right - 20; wx += 92)
            {
                if (Math.Abs(wx + 13 - Balance.PixelCurtainX) < 46) continue;
                c.FillEllipse(wx + 13 + Mx, 32 + My, 15, 12, stone); Rect(c, wx - 2, 32, 30, 24, stone);
                c.FillEllipse(wx + 13 + Mx, 32 + My, 13, 10, glass); Rect(c, wx, 32, 26, 22, glass);
                Rect(c, wx + 12, 23, 2, 31, stone); Rect(c, wx, 38, 26, 1, stone); Rect(c, wx, 47, 26, 1, stone);
                Px(c, wx + 6, 28, Rgba.White); Px(c, wx + 20, 42, Rgba.Hex(0xFFE9A8));
            }
            // Iron roof tie.
            var iron = Rgba.Hex(0x22202A);
            Rect(c, -Mx, -8, right + Mx, 3, iron);
            for (int x = -Mx; x < right; x += 40) { Ln(c, x, -5, x + 20, -18, iron); Ln(c, x + 20, -18, x + 40, -5, iron); }
        }

        /// <summary>People leaning over an iron balcony rail above the back rows.</summary>
        static void Balcony(PixelCanvas[] frames, int seed, int right)
        {
            var rng = new Random(seed * 17 + 3);
            var iron = Rgba.Hex(0x22202A);
            int from = Balance.PixelCurtainX + 48;
            for (int x = from; x < right - 4; x += 9)
                if (rng.NextDouble() < 0.6) Fan(frames, x + rng.Next(-1, 2), 58, 0.6f, rng, 1, false);
            foreach (var f in frames)
            {
                Rect(f, from - 6, 53, right - from + 6, 2, Rgba.Hex(0x8A7458));
                for (int x = from - 6; x < right; x += 5) Rect(f, x, 55, 1, 5, iron);
                Rect(f, from - 6, 60, right - from + 6, 2, Rgba.Hex(0x3A2A24));
            }
        }

        static void DressVenue(PixelArenaLayers L, ArenaVenue venue, int seed)
        {
            var rng = new Random(seed * 7 + 11);
            var bg = L.Background; var lights = L.Lights;
            int right = Balance.PixelRefWidth + Mx;
            if (venue == ArenaVenue.Dojo)
            {
                // Two hanging lamps, a heavy bag, a dumbbell rack, a barbell and the coach at ringside.
                foreach (int lx in new[] { 180, 300 })
                {
                    Rect(bg, lx, -My, 1, My + 46, Ink); Poly(bg, Rgba.Hex(0x34303C), lx - 7, 51, lx + 8, 51, lx + 3, 45, lx - 2, 45);
                    Rect(bg, lx - 4, 51, 9, 2, Rgba.Hex(0xFFF2B0));
                    lights.FillEllipse(lx + Mx, 56 + My, 26, 10, new Rgba(255, 236, 190, 24));
                }
                var leather = Rgba.Hex(0x7A2C24);
                Ln(bg, 452, 60, 452, 118, Ink);
                Rect(bg, 444, 118, 17, 44, Ink); Rect(bg, 445, 119, 15, 42, leather); Rect(bg, 447, 119, 2, 42, leather.Lighten(0.25f));
                Rect(bg, 445, 130, 15, 2, leather.Shade(0.6f)); Rect(bg, 445, 150, 15, 2, leather.Shade(0.6f));
                var steel = Rgba.Hex(0x8A8A98); var iron = Rgba.Hex(0x2A2A34);
                Rect(bg, -74, 150, 46, 2, steel); Rect(bg, -74, 164, 46, 2, steel); Rect(bg, -73, 150, 2, 24, steel); Rect(bg, -31, 150, 2, 24, steel);
                for (int x = -68; x < -32; x += 12)
                    foreach (int y in new[] { 146, 160 }) { Rect(bg, x, y, 3, 5, iron); Rect(bg, x + 3, y + 2, 3, 1, steel); Rect(bg, x + 6, y, 3, 5, iron); }
                Rect(bg, 442, 222, 50, 2, steel);
                foreach (int x in new[] { 444, 484 }) { bg.FillEllipse(x + Mx + 0.5f, 223 + My, 4, 9, iron); bg.FillEllipse(x + Mx + 0.5f, 223 + My, 1.5f, 3, steel); }
                Announcer(L.Crowd, 392, 236, Rgba.Hex(0x3A3A48));
                Timekeeper(bg, L.Crowd, 92, 240, rng, 1);
                return;
            }
            // Overseas: strings of pennants, warm hanging lamps, a painted (blank) promotion banner, merch table.
            var colours = new[] { Rgba.Hex(0xE8C83A), Rgba.Hex(0xE8E8E8), Rgba.Hex(0x3AB060), Rgba.Hex(0xE8843A), Rgba.Hex(0x48B8C8) };
            for (int x = -Mx; x < right; x += 9)
            {
                int y = 42 + (int)(Math.Sin((x + Mx) % 144 / 144.0 * Math.PI) * 9);
                Ln(bg, x, y, x + 9, 42 + (int)(Math.Sin((x + 9 + Mx) % 144 / 144.0 * Math.PI) * 9), Ink);
                var col = colours[rng.Next(colours.Length)];
                Poly(bg, col, x + 1, y + 1, x + 7, y + 1, x + 4, y + 8);
            }
            foreach (int lx in new[] { 150, 240, 330 })
            {
                Rect(bg, lx, -My, 1, My + 44, Ink); Rect(bg, lx - 3, 44, 7, 6, Rgba.Hex(0xFFD27A)); Rect(bg, lx - 4, 43, 9, 2, Ink);
                lights.FillEllipse(lx + Mx, 50 + My, 24, 12, new Rgba(255, 196, 110, 28));
                lights.FillPolygon(new[] { lx - 4f + Mx, lx + 4f + Mx, lx + 40f + Mx, lx - 40f + Mx }, new[] { 50f + My, 50f + My, 176f + My, 176f + My }, new Rgba(255, 200, 130, 10));
            }
            lights.FillEllipse(240 + Mx, 150 + My, 140, 48, new Rgba(255, 214, 150, 16));
            Rect(bg, -Mx, 150, 24, 3, Rgba.Hex(0x9C6A3A)); Rect(bg, -Mx + 3, 153, 2, 12, Rgba.Hex(0x6E4824)); Rect(bg, -Mx + 18, 153, 2, 12, Rgba.Hex(0x6E4824));
            for (int s = 0; s < 2; s++) Rect(bg, -Mx + 2 + s * 11, 143, 8, 7, Shirts[(s + seed) & 7]);
            Announcer(L.Crowd, 392, 236, Rgba.Hex(0x3A1A1E));
            Timekeeper(bg, L.Crowd, 92, 240, rng, 1);
        }
    }
}
