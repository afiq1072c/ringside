using Ringside.Career;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The story in an ordinary match: somebody in the chair at ringside, the red boots beside them (gone while the two
    /// are not speaking), and more red kites in the crowd the further the story goes. Drawn once per match as two
    /// layers the size of the arena's own.
    /// </summary>
    public static class StoryRingside
    {
        /// <summary>Where the chair stands, in screen px: on the floor in front of the ring, left of the middle.</summary>
        public const int ChairX = 188, ChairY = 237;

        static readonly Rgba Ink = Rgba.Hex(0x140E1C), Red = StoryArt.KiteRed;
        const int Mx = Balance.PixelArenaMarginX, My = Balance.PixelArenaMarginY;

        static void R(PixelCanvas c, int x, int y, int w, int h, Rgba k) => c.FillRect(x + Mx, y + My, w, h, k);

        /// <summary>The chair, whoever is in it, and the boots.</summary>
        public static PixelCanvas Seat(StoryCorner s, int width, int height)
        {
            var c = new PixelCanvas(width, height);
            int x = ChairX, y = ChairY;
            c.FillEllipse(x + Mx + 0.5f, y + My, 10, 2.5f, new Rgba(0, 0, 0, 90), true);
            var steel = Rgba.Hex(0xA8A49C); var pad = Rgba.Hex(0x3A4A6A);
            R(c, x - 6, y - 9, 2, 9, steel); R(c, x + 5, y - 9, 2, 9, steel); R(c, x - 6, y - 4, 13, 1, steel.Shade(0.7f));
            var coat = s.Retired ? Red : Rgba.Hex(0x4C515C); var hair = s.Retired ? Rgba.Hex(0x4A3626) : Rgba.Hex(0x8A8684);
            // coat, bent shoulders, head
            R(c, x - 8, y - 22, 17, 14, Ink); R(c, x - 6, y - 24, 13, 3, Ink);
            R(c, x - 7, y - 21, 15, 12, coat); R(c, x - 5, y - 23, 11, 2, coat.Lighten(0.12f)); R(c, x + 5, y - 20, 3, 11, coat.Shade(0.78f));
            R(c, x - 4, y - 32, 9, 9, Ink); R(c, x - 3, y - 31, 7, 7, hair); R(c, x + 2, y - 30, 2, 6, hair.Shade(0.75f)); R(c, x - 2, y - 24, 5, 1, Rgba.Hex(0xC8987A));
            // the chair's back over the coat
            R(c, x - 6, y - 17, 13, 7, Ink); R(c, x - 5, y - 16, 11, 5, pad); R(c, x - 5, y - 16, 11, 1, pad.Lighten(0.25f));
            if (s.Boots)
                for (int i = 0; i < 2; i++)
                {
                    int bx = x + 12 + i * 6; var col = i == 0 ? Red.Shade(0.82f) : Red;
                    R(c, bx - 1, y - 9, 5, 10, Ink); R(c, bx - 1, y - 3, 7, 4, Ink);
                    R(c, bx, y - 8, 3, 7, col); R(c, bx, y - 2, 5, 2, col); R(c, bx + 1, y - 7, 1, 1, Rgba.White); R(c, bx + 1, y - 5, 1, 1, Rgba.White);
                }
            return c;
        }

        /// <summary>Kites held up in the crowd: x and y of each, for a hall and for the bigger buildings.</summary>
        static readonly int[] Spots = { 318, 62, 158, 72, 372, 80, 236, 60, 418, 64, 284, 78, 120, 60, 344, 70, 196, 80, 446, 78 };

        /// <summary>Red paper kites held up over the crowd, or null when there are none to draw (a back yard has no crowd to speak of).</summary>
        public static PixelCanvas Kites(StoryCorner s, int tier, int width, int height)
        {
            if (s.Kites <= 0 || tier <= 0) return null;
            var c = new PixelCanvas(width, height);
            int low = tier == 1 ? 4 : 0;
            for (int i = 0; i < s.Kites && i * 2 + 1 < Spots.Length; i++)
            {
                int x = Spots[i * 2] + Mx, y = Spots[i * 2 + 1] + My + low;
                R(c, x - Mx, y - My + 5, 1, 7, Rgba.Hex(0xE8D8B8)); // the stick
                for (int r = -6; r <= 6; r++)
                {
                    int half = r < -2 ? 6 + r : (6 - r) * 4 / 8; // a kite: short above, long below
                    c.FillRect(x - half - 1, y + r, half * 2 + 3, 1, Ink);
                }
                for (int r = -5; r <= 5; r++)
                {
                    int half = r < -2 ? 5 + r : (5 - r) * 3 / 7;
                    c.FillRect(x - half, y + r, half, 1, Red.Shade(0.8f)); c.FillRect(x, y + r, half + 1, 1, Red);
                }
            }
            return c;
        }
    }
}
