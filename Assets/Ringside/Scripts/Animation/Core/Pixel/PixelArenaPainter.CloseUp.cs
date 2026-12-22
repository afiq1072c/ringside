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
        public static PixelCanvas CloseRing(int tier, ArenaVenue venue = ArenaVenue.ByTier, int seed = 1)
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

            // The crowd, seated in rows behind the guard rail, darker the bigger the room.
            int rows = venue == ArenaVenue.Dojo ? 1 : Math.Min(3, Math.Max(1, st.CrowdRows / 2));
            for (int r = rows - 1; r >= 0; r--)
            {
                int y = 132 - r * 34;
                float dim = st.CrowdDark * (1f - r * 0.18f) * 0.85f;
                for (int x = 8 + (r % 2) * 20; x < w; x += 40)
                {
                    if (rng.NextDouble() > Math.Min(1f, st.CrowdDensity + 0.1f)) continue;
                    var shirt = Shirts[rng.Next(Shirts.Length)].Shade(dim); var skin = Skins[rng.Next(Skins.Length)].Shade(dim);
                    var hair = Hairs[rng.Next(Hairs.Length)].Shade(dim);
                    int px = x + rng.Next(-5, 6), py = y + rng.Next(-4, 5);
                    c.FillEllipse(px, py + 26, 19, 20, Ink); c.FillEllipse(px, py + 26, 17, 18, shirt);
                    c.FillEllipse(px, py, 11, 13, Ink); c.FillEllipse(px, py + 1, 9, 11, skin);
                    c.FillEllipse(px, py - 6, 10, 6, hair);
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
    }
}
