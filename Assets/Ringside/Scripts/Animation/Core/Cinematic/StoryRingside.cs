using Ringside.Career;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The story in an ordinary match: somebody in the front row, the red boots with them (gone while the two
    /// are not speaking), and more red kites in the crowd the further the story goes. Drawn once per match as two
    /// layers the size of the arena's own.
    /// </summary>
    public static class StoryRingside
    {
        /// <summary>Where the seat is, in screen px: the front row on the far side, right of the ring, behind the rail. Nobody
        /// can land there, and the camera's ordinary view holds it.</summary>
        public const int ChairX = 376, ChairY = 97;

        static readonly Rgba Ink = Rgba.Hex(0x140E1C), Red = StoryArt.KiteRed;
        const int Mx = Balance.PixelArenaMarginX, My = Balance.PixelArenaMarginY;

        static void R(PixelCanvas c, int x, int y, int w, int h, Rgba k) => c.FillRect(x + Mx, y + My, w, h, k);

        /// <summary>Whoever is in the seat, the people either side, and the boots hung over the rail by their laces (in the
        /// back yard, where there is no rail, standing on the grass beside a garden chair).</summary>
        public static PixelCanvas Seat(StoryCorner s, int tier, int width, int height)
        {
            var c = new PixelCanvas(width, height);
            int x = ChairX, y = ChairY; bool yard = tier <= 0;
            if (yard) { y = 121; Person(c, x + 26, y - 3, Rgba.Hex(0x6A8C4A), Rgba.Hex(0x5A3E28), true, 0.9f); }
            else { Person(c, x - 13, y, Rgba.Hex(0x4A5C7C), Rgba.Hex(0x2C2420), false, 0.72f); Person(c, x + 14, y, Rgba.Hex(0x6A5A44), Rgba.Hex(0x5A3E28), false, 0.72f); }
            if (s.Empty) Seat(c, x, y, yard);
            else Person(c, x, y, s.Retired ? Red : Rgba.Hex(0x5A606E), s.Retired ? Rgba.Hex(0x4A3626) : Rgba.Hex(0xB4B0AC), yard, 1f);
            if (!s.Boots) return c;
            int bx = x + (yard ? 10 : -4), by = yard ? y : y + 8;
            if (!yard) { R(c, bx + 1, y - 1, 6, 1, Rgba.White); R(c, bx + 1, y - 1, 1, 3, Rgba.White); R(c, bx + 6, y - 1, 1, 3, Rgba.White); }
            for (int i = 0; i < 2; i++)
            {
                int q = bx + i * 5; var col = i == 0 ? Red.Shade(0.82f) : Red;
                R(c, q - 1, by - 8, 5, 9, Ink); R(c, q - 1, by - 3, 6, 4, Ink);
                R(c, q, by - 7, 3, 6, col); R(c, q, by - 2, 4, 2, col); R(c, q + 1, by - 6, 1, 1, Rgba.White); R(c, q + 1, by - 4, 1, 1, Rgba.White);
            }
            return c;
        }

        /// <summary>The chair with nobody in it, and a light on it: behind the rail only its back shows.</summary>
        static void Seat(PixelCanvas c, int x, int y, bool garden)
        {
            var plastic = Rgba.Hex(garden ? 0xE8E6EC : 0x4A5C8A);
            if (garden) { c.FillEllipse(x + Mx + 0.5f, y + My, 9, 2.5f, new Rgba(0, 0, 0, 70), true); R(c, x - 6, y - 6, 2, 6, plastic.Shade(0.8f)); R(c, x + 5, y - 6, 2, 6, plastic.Shade(0.8f)); }
            else y += 4;
            R(c, x - 7, y - 16, 15, garden ? 11 : 12, Ink); R(c, x - 6, y - 15, 13, garden ? 9 : 11, plastic); R(c, x - 6, y - 15, 13, 2, plastic.Lighten(0.3f)); R(c, x - 5, y - 8, 11, 1, plastic.Shade(0.6f));
        }

        /// <summary>Somebody seated and facing us, the face in shadow. Behind a rail only the top half shows.</summary>
        static void Person(PixelCanvas c, int x, int y, Rgba coat, Rgba hair, bool chair, float light)
        {
            coat = coat.Shade(light); hair = hair.Shade(light); var face = Rgba.Hex(0x8A6450).Shade(light);
            if (chair)
            {
                var plastic = Rgba.Hex(0xE8E6EC);
                c.FillEllipse(x + Mx + 0.5f, y + My, 9, 2.5f, new Rgba(0, 0, 0, 70), true);
                R(c, x - 7, y - 16, 15, 11, Ink); R(c, x - 6, y - 15, 13, 9, plastic);
                R(c, x - 6, y - 6, 2, 6, plastic.Shade(0.8f)); R(c, x + 5, y - 6, 2, 6, plastic.Shade(0.8f));
                R(c, x - 4, y - 7, 4, 7, Ink); R(c, x + 1, y - 7, 4, 7, Ink); R(c, x - 3, y - 7, 2, 6, Rgba.Hex(0x34344A)); R(c, x + 2, y - 7, 2, 6, Rgba.Hex(0x34344A));
                y -= 6;
            }
            R(c, x - 6, y - 10, 13, 10, Ink); R(c, x - 5, y - 11, 11, 2, Ink);
            R(c, x - 5, y - 9, 11, 9, coat); R(c, x - 4, y - 10, 9, 1, coat.Lighten(0.15f)); R(c, x, y - 9, 1, 9, coat.Shade(0.6f)); R(c, x + 4, y - 8, 2, 8, coat.Shade(0.78f));
            R(c, x - 4, y - 19, 9, 9, Ink); R(c, x - 3, y - 18, 7, 7, face); R(c, x - 3, y - 18, 7, 3, hair); R(c, x - 3, y - 15, 1, 2, hair); R(c, x + 3, y - 15, 1, 2, hair);
            R(c, x - 2, y - 14, 1, 1, Ink); R(c, x + 2, y - 14, 1, 1, Ink);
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
