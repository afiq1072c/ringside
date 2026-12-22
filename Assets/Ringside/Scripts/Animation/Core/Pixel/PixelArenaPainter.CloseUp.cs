using System;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>"In the ring" backdrop for the large cutscene wrestlers, in each venue's own colours.</summary>
    public static partial class PixelArenaPainter
    {
        internal static Rgba CrowdShirt(int i) => Shirts[i % Shirts.Length];

        /// <summary>
        /// A close shot inside the ring (480x270, opaque): the crowd and the venue behind, the far turnbuckles and
        /// ropes to scale, and the mat from <see cref="PixelLargeScenery.FloorY"/> down. Nobody in the ring is painted
        /// in. Same colours as <see cref="Paint"/> gives this tier or venue. Deterministic per (tier, venue, seed).
        /// </summary>
        public static PixelCanvas CloseRing(int tier, ArenaVenue venue = ArenaVenue.ByTier, int seed = 1, bool empty = false)
        {
            if (venue != ArenaVenue.ByTier) tier = 1;
            var st = venue == ArenaVenue.ByTier ? StyleFor(tier) : VenueStyle(venue);
            const int w = PixelLargeScenery.Width, h = PixelLargeScenery.Height, floor = PixelLargeScenery.FloorY;
            var c = new PixelCanvas(w, h);
            var rng = new Random(seed * 31 + tier * 5 + (int)venue);

            for (int y = 0; y < floor; y++) c.FillRect(0, y, w, 1, st.WallTop.Mix(st.WallBottom, y / (float)floor));
            bool dressed = venue == ArenaVenue.ByTier;
            if (dressed) PixelCineDressing.Venue(c, tier, rng);
            else if (venue == ArenaVenue.Dojo)
                for (int x = 14; x < w; x += 96) // paper windows
                {
                    c.FillRect(x, 8, 72, 76, Ink); c.FillRect(x + 3, 11, 66, 70, Rgba.Hex(0xF4EEDC));
                    for (int i = x + 19; i < x + 66; i += 16) c.FillRect(i, 11, 2, 70, Rgba.Hex(0x7A5230));
                    for (int y = 28; y < 80; y += 18) c.FillRect(x + 3, y, 66, 2, Rgba.Hex(0x7A5230));
                }
            else
                foreach (int lx in new[] { 60, 180, 300, 420 })
                {
                    c.FillRect(lx - 16, 0, 32, 9, Ink); c.FillRect(lx - 11, 6, 22, 4, Rgba.Hex(0xFFF2C0));
                    c.FillPolygon(new[] { lx - 11f, lx + 11f, lx + 54f, lx - 54f }, new[] { 10f, 10f, 150f, 150f }, new Rgba(255, 240, 200, 16), true);
                }
            if (dressed && tier == 1)
                foreach (int lx in new[] { 60, 240, 420 }) // hanging lamps
                {
                    c.FillRect(lx - 1, 28, 2, 10, Ink); c.FillEllipse(lx, 42, 14, 7, Ink); c.FillRect(lx - 9, 44, 18, 4, Rgba.Hex(0xFFD884));
                    c.FillPolygon(new[] { lx - 10f, lx + 10f, lx + 56f, lx - 56f }, new[] { 48f, 48f, 150f, 150f }, new Rgba(255, 216, 132, 22), true);
                }

            if (venue == ArenaVenue.Dojo) PixelCineDressing.TrainingHall(c);

            // The crowd in rows behind the guard rail: each row back is smaller and dimmer, and some up front are on
            // their feet with their arms up.
            int rows = empty ? 0 : venue == ArenaVenue.Dojo ? 1 : Math.Min(3, Math.Max(2, st.CrowdRows / 2));
            for (int r = rows - 1; r >= 0; r--)
            {
                float size = 1f - r * 0.22f;
                int y = 134 - r * 27, gap = (int)(40 * size);
                float dim = st.CrowdDark * (1f - r * 0.27f) * 0.85f;
                for (int x = 8 + (r % 2) * 17; x < w; x += gap)
                {
                    if (rng.NextDouble() > Math.Min(1f, st.CrowdDensity + 0.1f)) continue;
                    var shirt = Shirts[rng.Next(Shirts.Length)].Shade(dim); var skin = Skins[rng.Next(Skins.Length)].Shade(dim);
                    var hair = Hairs[rng.Next(Hairs.Length)].Shade(dim);
                    int px = x + rng.Next(-4, 5), py = y + rng.Next(-3, 4);
                    bool cheer = r == 0 && venue != ArenaVenue.Dojo && rng.Next(5) == 0;
                    if (cheer)
                    {
                        py -= 8;
                        foreach (int side in new[] { -1, 1 })
                        {
                            c.FillPolygon(new[] { px + side * 9f, px + side * 16f, px + side * 26f, px + side * 20f }, new[] { py + 20f, py + 24f, py - 10f, py - 13f }, Ink);
                            c.FillPolygon(new[] { px + side * 11f, px + side * 15f, px + side * 24f, px + side * 21f }, new[] { py + 19f, py + 21f, py - 9f, py - 11f }, skin);
                            c.FillEllipse(px + side * 23, py - 13, 5, 5, Ink); c.FillEllipse(px + side * 23, py - 13, 3.5f, 3.5f, skin);
                        }
                    }
                    c.FillEllipse(px, py + 26 * size, 19 * size, 20 * size, Ink); c.FillEllipse(px, py + 26 * size, 17 * size, 18 * size, shirt);
                    c.FillEllipse(px, py, 11 * size, 13 * size, Ink); c.FillEllipse(px, py + 1, 9 * size, 11 * size, skin);
                    c.FillEllipse(px, py - 6 * size, 10 * size, 6 * size, hair);
                    if (cheer) c.FillEllipse(px, py + 5, 3, 3, Ink); // shouting
                }
            }
            if (dressed) PixelCineDressing.Foreground(c, tier);
            c.FillRect(0, 150, w, 9, Ink); c.FillRect(0, 152, w, 5, st.Rail);
            c.FillRect(0, 159, w, floor - 159, st.Skirt.Shade(0.55f));

            // Far ropes (roughly waist, chest and shoulder high on the far side) and the two far posts.
            foreach (int y in new[] { 92, 122, 152 })
            {
                c.FillRect(24, y, w - 48, 8, Ink); c.FillRect(24, y + 1, w - 48, 4, st.Rope); c.FillRect(24, y + 5, w - 48, 2, st.RopeShade);
            }
            foreach (int x in new[] { 16, w - 36 })
            {
                c.FillRect(x, 72, 20, floor - 72, Ink); c.FillRect(x + 3, 75, 14, floor - 75, st.Post); c.FillRect(x + 12, 75, 5, floor - 75, st.Post.Shade(0.65f));
                foreach (int y in new[] { 88, 118, 148 }) { c.FillRect(x - 6, y, 32, 17, Ink); c.FillRect(x - 3, y + 3, 26, 11, st.Pad); c.FillRect(x - 3, y + 3, 26, 3, st.Pad.Lighten(0.2f)); }
            }

            // The mat, with the canvas seams and a soft pool of light where the actors stand.
            c.FillRect(0, floor, w, h - floor, st.Mat);
            c.FillRect(0, floor, w, 4, st.MatEdge.Shade(0.7f)); c.FillRect(0, floor + 4, w, 3, st.MatEdge);
            c.FillRect(0, 222, w, 1, st.MatEdge); c.FillRect(0, 262, w, 2, st.MatEdge);
            c.FillEllipse(w / 2, 240, 170, 30, new Rgba(255, 255, 255, 30), true);
            return c;
        }

        /// <summary>
        /// The whole ring and room from the cheap seats (480x270): used for the title screen and to open each venue
        /// before the cut to the life-size wrestlers. <paramref name="inside"/> draws the people in the ring, their
        /// feet between <see cref="WideBackFeet"/> and <see cref="WideFrontFeet"/>; the front ropes go over them.
        /// </summary>
        public static PixelCanvas WideRing(int tier, Action<PixelCanvas> inside = null)
        {
            var st = StyleFor(tier);
            const int w = PixelLargeScenery.Width, h = PixelLargeScenery.Height;
            var c = new PixelCanvas(w, h);
            var rng = new Random(77 + tier);
            for (int y = 0; y < h; y++) c.FillRect(0, y, w, 1, st.WallTop.Mix(st.WallBottom, Math.Min(1f, y / 190f)));
            PixelCineDressing.Venue(c, tier, rng);
            var ground = tier == 0 ? Rgba.Hex(0x34503A) : st.Skirt.Shade(0.35f);
            c.FillRect(0, 108, w, h - 108, ground);

            void Head(int x, int y, float size, float dim)
            {
                var shirt = Shirts[rng.Next(Shirts.Length)].Shade(dim); var skin = Skins[rng.Next(Skins.Length)].Shade(dim);
                var hair = Hairs[rng.Next(Hairs.Length)].Shade(dim);
                c.FillEllipse(x, y + 9 * size, 8 * size, 8 * size, Ink); c.FillEllipse(x, y + 9 * size, 6.5f * size, 6.5f * size, shirt);
                c.FillEllipse(x, y, 4.5f * size, 5 * size, Ink); c.FillEllipse(x, y, 3.5f * size, 4 * size, skin);
                c.FillEllipse(x, y - 2 * size, 4 * size, 2.5f * size, hair);
            }
            void Row(int y, float size, float dim, int from, int to)
            {
                for (int x = from + rng.Next(8); x < to; x += (int)(15 * size))
                    if (rng.NextDouble() < Math.Min(1f, st.CrowdDensity + 0.15f)) Head(x, y + rng.Next(-2, 3), size, dim);
            }
            float light = st.CrowdDark;
            int rows = tier == 0 ? 1 : tier == 1 ? 3 : 5;
            for (int r = rows - 1; r >= 0; r--) Row(134 - r * 11, 0.9f - r * 0.1f, light * (0.85f - r * 0.12f), 0, w);
            for (int r = 0; r < (tier == 0 ? 1 : 4); r++) // both sides of the ring
            {
                Row(150 + r * 18, 0.95f + r * 0.1f, light * 0.8f, 0, 96 - r * 14);
                Row(150 + r * 18, 0.95f + r * 0.1f, light * 0.8f, 384 + r * 14, w);
            }

            if (tier >= 2) // the light falls on the ring and nowhere else
            {
                c.FillRect(0, 0, w, h, new Rgba(8, 6, 20, 80), true);
                foreach (int x in new[] { 110, 370 })
                    c.FillPolygon(new[] { x - 8f, x + 8f, 240 + (x - 240) * 0.2f + 110, 240 + (x - 240) * 0.2f - 110 }, new[] { 0f, 0f, 190f, 190f }, new Rgba(255, 240, 205, 22), true);
            }

            // Ring: far posts and ropes, the mat, whoever is in it, near posts and ropes, then the skirt.
            void Post(int x, int top, int foot)
            {
                c.FillRect(x - 3, top, 7, foot - top, Ink); c.FillRect(x - 1, top + 1, 3, foot - top - 1, st.Post);
                c.FillRect(x - 5, top + 2, 11, 6, Ink); c.FillRect(x - 3, top + 3, 7, 4, st.Pad);
            }
            void Rope(int x0, int y0, int x1, int y1)
            {
                c.Line(x0, y0 - 1, x1, y1 - 1, Ink); c.Line(x0, y0, x1, y1, st.Rope); c.Line(x0, y0 + 1, x1, y1 + 1, st.RopeShade); c.Line(x0, y0 + 2, x1, y1 + 2, Ink);
            }
            c.FillPolygon(new[] { 148f, 332f, 380f, 100f }, new[] { 138f, 138f, 196f, 196f }, st.Mat);
            c.FillEllipse(240, 167, 96, 21, new Rgba(255, 255, 255, 48), true);
            Post(148, 100, 140); Post(332, 100, 140);
            foreach (int k in new[] { 0, 1, 2 })
            {
                Rope(148, 108 + k * 10, 332, 108 + k * 10);
                Rope(148, 108 + k * 10, 100, 156 + k * 12);
                Rope(332, 108 + k * 10, 380, 156 + k * 12);
            }
            inside?.Invoke(c);
            foreach (int k in new[] { 0, 1, 2 }) Rope(100, 156 + k * 12, 380, 156 + k * 12);
            Post(100, 148, 198); Post(380, 148, 198);
            c.FillPolygon(new[] { 100f, 380f, 374f, 106f }, new[] { 196f, 196f, 228f, 228f }, st.Skirt);
            c.FillRect(100, 196, 281, 3, st.MatEdge);
            for (int x = 122; x < 374; x += 28) c.FillRect(x, 200, 2, 28, st.Skirt.Shade(0.75f));

            // The front rows, seen from behind.
            for (int r = 0; r < (tier == 0 ? 1 : 2); r++) Row(244 + r * 18, 1.5f + r * 0.4f, light * (0.5f - r * 0.12f), r * 9, w);
            return c;
        }

        public const int WideBackFeet = 160, WideFrontFeet = 184;
    }
}
