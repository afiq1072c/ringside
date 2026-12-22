using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The things that tell one venue from another in the life-size cutscenes: the back yard's house and string lights,
    /// the hall's brickwork and hoop, the studio's rig and cameras, the stadium's stands and fireworks, and the
    /// entrance stage. All drawn in code, deterministic, no real places or brands.
    /// </summary>
    public static class PixelCineDressing
    {
        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        const int W = PixelLargeScenery.Width, H = PixelLargeScenery.Height, Floor = PixelLargeScenery.FloorY;

        /// <summary>Behind the crowd of <see cref="PixelArenaPainter.CloseRing"/>, one dressing per career tier.</summary>
        public static void Venue(PixelCanvas c, int tier, Random rng)
        {
            switch (tier)
            {
                case 0: Backyard(c, rng); break;
                case 1: Hall(c, rng); break;
                case 2: Studio(c, rng); break;
                default: Stadium(c, rng); break;
            }
        }

        static void Block(PixelCanvas c, int x, int y, int w, int h, Rgba col)
        {
            c.FillRect(x, y, w, h, Ink);
            c.FillRect(x + 2, y + 2, w - 4, h - 4, col);
            c.FillRect(x + 2, y + 2, w - 4, 2, col.Lighten(0.14f));
        }

        static void Backyard(PixelCanvas c, Random rng)
        {
            for (int y = 0; y < Floor; y++) // dusk
                c.FillRect(0, y, W, 1, Rgba.Hex(0x2A2E5A).Mix(Rgba.Hex(0xE08A58), Math.Min(1f, y / 110f)));
            // the neighbour's roofline and the house with the kitchen light on
            c.FillPolygon(new[] { 0f, 62f, 130f, 130f, 0f }, new[] { 66f, 34f, 66f, 120f, 120f }, Rgba.Hex(0x241E36));
            c.FillPolygon(new[] { 282f, 372f, 470f }, new[] { 52f, 10f, 52f }, Rgba.Hex(0x2A2030));
            Block(c, 294, 50, 164, 80, Rgba.Hex(0x6A6478));
            foreach (int x in new[] { 310, 356, 414 })
            {
                Block(c, x, 62, 30, 28, Rgba.Hex(0xFFD884));
                c.FillRect(x + 14, 62, 2, 28, Ink); c.FillRect(x, 75, 30, 2, Ink);
            }
            foreach (var (tx, ty, r) in new[] { (168, 56, 34), (196, 68, 26), (22, 70, 30), (472, 44, 30) }) // trees
            {
                c.FillEllipse(tx, ty, r + 2, r * 0.8f + 2, Ink); c.FillEllipse(tx, ty, r, r * 0.8f, Rgba.Hex(0x24403A));
                c.FillEllipse(tx - r / 4, ty - r / 4, r / 2, r / 3, Rgba.Hex(0x34564A));
            }
            for (int x = 0; x < W; x += 22) // the fence
            {
                c.FillRect(x, 96, 20, Floor - 96, Ink);
                c.FillRect(x + 1, 98, 18, Floor - 98, Rgba.Hex(0x7A4E34));
                c.FillRect(x + 13, 98, 6, Floor - 98, Rgba.Hex(0x5E3A28));
            }
            for (int strand = 0; strand < 2; strand++) // string lights
            {
                int y0 = 8 + strand * 24, px = 0, py = y0;
                for (int x = 0; x <= W; x += 8)
                {
                    int y = y0 + (int)(16 * Math.Sin(Math.PI * ((x + strand * 80) % 160) / 160.0));
                    c.Line(px, py, x, y, Ink);
                    if (x % 32 == 16)
                    {
                        c.FillEllipse(x, y + 4, 8, 8, new Rgba(255, 214, 120, 46), true);
                        c.FillRect(x - 2, y + 2, 4, 5, Rgba.Hex(0xFFE9A8));
                    }
                    px = x; py = y;
                }
            }
        }

        static void Hall(PixelCanvas c, Random rng)
        {
            var mortar = new Rgba(20, 14, 28, 60);
            for (int y = 58, row = 0; y < Floor; y += 13, row++) // painted block wall
            {
                c.FillRect(0, y, W, 2, mortar, true);
                for (int x = (row % 2) * 17; x < W; x += 34) c.FillRect(x, y, 2, 13, mortar, true);
            }
            c.FillRect(0, 22, W, 7, Ink); c.FillRect(0, 24, W, 3, Rgba.Hex(0x6A4A38)); // roof beam
            for (int x = 0; x < W; x += 80) { c.Line(x, 24, x + 40, 2, Rgba.Hex(0x4A342A)); c.Line(x + 80, 24, x + 40, 2, Rgba.Hex(0x4A342A)); }
            // the old stage with its curtain
            Block(c, 92, 40, 132, 82, Rgba.Hex(0x2A2030));
            for (int x = 98; x < 218; x += 14) { c.FillRect(x, 46, 10, 70, Rgba.Hex(0x5A2432)); c.FillRect(x, 46, 3, 70, Rgba.Hex(0x441A26)); }
            // the basketball hoop
            Block(c, 340, 34, 56, 36, Rgba.Hex(0xD8D4C8));
            c.FillRect(358, 50, 20, 14, Ink); c.FillRect(360, 52, 16, 10, Rgba.Hex(0xD8D4C8));
            c.FillRect(356, 68, 24, 4, Rgba.Hex(0xD0602C));
            for (int i = 0; i <= 4; i++) c.Line(358 + i * 5, 72, 361 + i * 3 + (i > 2 ? 1 : 0), 86, Rgba.Hex(0xE8E4D8));
            // double doors
            Block(c, 420, 62, 46, 90, Rgba.Hex(0x6A4A38));
            c.FillRect(442, 64, 2, 86, Ink); c.FillRect(434, 108, 5, 4, Rgba.Hex(0xF5C842)); c.FillRect(447, 108, 5, 4, Rgba.Hex(0xF5C842));
        }

        static void Truss(PixelCanvas c, int y)
        {
            var steel = Rgba.Hex(0x6A6878);
            c.FillRect(0, y, W, 3, steel); c.FillRect(0, y + 14, W, 3, steel);
            for (int x = 0; x < W; x += 16) { c.Line(x, y + 2, x + 8, y + 15, steel); c.Line(x + 8, y + 15, x + 16, y + 2, steel); }
        }

        static void Beam(PixelCanvas c, int x, int toX, int fromY, Rgba tint)
        {
            c.FillPolygon(new[] { x - 6f, x + 6f, toX + 34f, toX - 34f }, new[] { fromY, fromY, 150f, 150f }, tint, true);
            c.FillRect(x - 9, fromY - 10, 18, 12, Ink); c.FillRect(x - 6, fromY - 8, 12, 8, Rgba.Hex(0x34323E));
            c.FillRect(x - 5, fromY, 10, 3, new Rgba(tint.R, tint.G, tint.B));
        }

        /// <summary>A studio camera on its pedestal with the operator behind it, facing the ring.</summary>
        static void Camera(PixelCanvas c, int x, int face)
        {
            c.FillEllipse(x - face * 24, 92, 10, 12, Ink); c.FillEllipse(x - face * 24, 92, 8, 10, Rgba.Hex(0x8A5C44));
            c.FillRect(x - face * 24 - 10, 82, 20, 6, Rgba.Hex(0x24222C)); // headset and cap
            c.FillRect(x - face * 24 - 14, 102, 28, 50, Ink); c.FillRect(x - face * 24 - 12, 104, 24, 46, Rgba.Hex(0x30303C));
            Block(c, x - 18, 84, 36, 22, Rgba.Hex(0x4A4A58));
            Block(c, x + (face > 0 ? 16 : -30), 88, 14, 14, Rgba.Hex(0x24222C));
            c.FillRect(x - 3, 106, 6, 46, Ink); c.FillRect(x - face * 10 - 3, 78, 6, 6, Rgba.Hex(0xE0383C));
        }

        static void Studio(PixelCanvas c, Random rng)
        {
            // the big screen and its two light columns
            Block(c, 160, 26, 160, 60, Rgba.Hex(0x1C2C64));
            for (int i = 0; i < 9; i++) c.FillRect(172 + i * 16, 74 - (i * 13 % 34), 9, (i * 13 % 34) + 6, Rgba.Hex(0x3C6CF0));
            c.FillRect(164, 30, 152, 3, new Rgba(255, 255, 255, 60), true);
            foreach (int x in new[] { 138, 328 }) { c.FillRect(x, 20, 14, 130, Ink); c.FillRect(x + 4, 22, 6, 126, Rgba.Hex(0x7AE0FF)); }
            Truss(c, 0);
            Beam(c, 40, 120, 22, new Rgba(120, 180, 255, 30));
            Beam(c, 110, 190, 22, new Rgba(255, 240, 200, 24));
            Beam(c, 370, 290, 22, new Rgba(255, 240, 200, 24));
            Beam(c, 440, 360, 22, new Rgba(120, 180, 255, 30));
        }

        /// <summary>Rows of far-off heads, the upper deck of a big room.</summary>
        static void Deck(PixelCanvas c, Random rng, int top, int bottom, Rgba back)
        {
            c.FillRect(0, top, W, bottom - top, back);
            for (int y = top + 3, row = 0; y < bottom - 3; y += 7, row++)
                for (int x = (row % 2) * 4; x < W; x += 8)
                {
                    var head = PixelArenaPainter.CrowdShirt(rng.Next(64)).Shade(0.34f + 0.2f * (row % 3) / 2f);
                    c.FillRect(x + 1, y, 4, 5, head);
                    if (rng.Next(46) == 0) c.FillRect(x + 2, y - 1, 2, 2, Rgba.White); // a phone light
                }
        }

        static void Firework(PixelCanvas c, int x, int y, int r, Rgba col)
        {
            c.FillEllipse(x, y, r, r, new Rgba(col.R, col.G, col.B, 30), true);
            for (int i = 0; i < 16; i++)
            {
                double a = i * Math.PI / 8;
                for (int k = 5; k <= r; k += 4)
                {
                    int px = x + (int)Math.Round(Math.Cos(a) * k), py = y + (int)Math.Round(Math.Sin(a) * k + k * k * 0.006);
                    c.FillRect(px, py, 2, 2, k > r - 8 ? Rgba.White : col);
                }
            }
        }

        static void Stadium(PixelCanvas c, Random rng)
        {
            for (int y = 0; y < 44; y++) c.FillRect(0, y, W, 1, Rgba.Hex(0x0C0C22).Mix(Rgba.Hex(0x2A2A52), y / 44f));
            Firework(c, 66, 24, 24, Rgba.Hex(0xF5C842));
            Firework(c, 168, 16, 17, Rgba.Hex(0x7AE0FF));
            Firework(c, 318, 20, 21, Rgba.Hex(0xE8689A));
            Firework(c, 424, 26, 23, Rgba.Hex(0xF5C842));
            c.FillRect(0, 44, W, 8, Ink); // the roof edge and its floodlights
            for (int x = 10; x < W; x += 30) c.FillRect(x, 46, 12, 4, Rgba.Hex(0xFFF2C0));
            Deck(c, rng, 52, 100, Rgba.Hex(0x14122A));
            Block(c, 186, 30, 108, 56, Rgba.Hex(0x3A2450)); // the titantron
            for (int i = 0; i < 5; i++) c.FillPolygon(new[] { 240f, 196f + i * 18, 208f + i * 18 }, new[] { 82f, 36f, 36f }, new Rgba(245, 200, 66, 90), true);
            c.FillRect(0, 100, W, 6, Ink); c.FillRect(0, 101, W, 2, Rgba.Hex(0x6A6488));
        }

        /// <summary>Behind the training ring: beams, a heavy bag, stacked mats and a loaded bar.</summary>
        public static void TrainingHall(PixelCanvas c)
        {
            var beam = Rgba.Hex(0x6A4428);
            foreach (int x in new[] { 0, 190, 382 }) { c.FillRect(x, 0, 11, 150, Ink); c.FillRect(x + 2, 0, 7, 150, beam); }
            c.FillRect(0, 0, W, 8, Ink); c.FillRect(0, 0, W, 6, beam);
            c.FillRect(0, 88, W, 62, Rgba.Hex(0x8A5C38));
            for (int x = 0; x < W; x += 20) c.FillRect(x, 90, 2, 60, Rgba.Hex(0x6E462A));
            c.FillRect(0, 88, W, 4, Ink);
            c.Line(158, 8, 158, 40, Ink); // the bag
            Block(c, 143, 40, 30, 70, Rgba.Hex(0x7E2C26)); c.FillRect(145, 58, 26, 4, Ink);
            for (int i = 0; i < 5; i++) Block(c, 26, 134 - i * 12, 84 - (i % 2) * 6, 13, i % 2 == 0 ? Rgba.Hex(0x2E4A78) : Rgba.Hex(0x3A5C90));
            c.FillRect(392, 112, 74, 6, Ink); c.FillRect(393, 113, 72, 3, Rgba.Hex(0xC0C0CC));
            foreach (int x in new[] { 398, 408, 450, 460 }) { c.FillEllipse(x, 115, 6, 17, Ink); c.FillEllipse(x, 115, 3, 14, Rgba.Hex(0x3C3A48)); }
            Block(c, 214, 40, 40, 30, Rgba.Hex(0xE8E4D8)); // the week's card pinned up
            for (int y = 48; y < 66; y += 6) c.FillRect(220, y, 28, 2, Rgba.Hex(0x6E6A78));
        }

        /// <summary>The bits that make the gym look used: brickwork, a clock, posters, a ring corner and plates.</summary>
        public static void GymClutter(PixelCanvas c)
        {
            var mortar = new Rgba(20, 14, 28, 50);
            for (int y = 8, row = 0; y < Floor; y += 11, row++)
                for (int x = (row % 2) * 13; x < W; x += 26) c.FillRect(x, y, 2, 11, mortar, true);
            foreach (int x in new[] { 298 })
            {
                Block(c, x, 18, 34, 46, Rgba.Hex(0x9A3428));
                c.FillEllipse(x + 17, 34, 9, 10, Rgba.Hex(0xE8D8B0)); c.FillRect(x + 5, 48, 24, 4, Rgba.Hex(0xE8D8B0)); c.FillRect(x + 9, 55, 16, 2, Rgba.Hex(0xE8D8B0));
            }
            c.FillEllipse(166, 34, 12, 12, Ink); c.FillEllipse(166, 34, 10, 10, Rgba.Hex(0xF4F1EA)); c.Line(166, 34, 166, 27, Ink); c.Line(166, 34, 171, 37, Ink);
            // the corner of a ring at the right edge
            c.FillRect(422, 168, 58, 22, Ink); c.FillRect(424, 170, 56, 20, Rgba.Hex(0x24305A)); c.FillRect(424, 170, 56, 4, Rgba.Hex(0xD8D4C8));
            Block(c, 424, 86, 11, 86, Rgba.Hex(0x9A9AA8));
            foreach (int y in new[] { 100, 122, 144 }) { c.FillRect(434, y, 46, 5, Ink); c.FillRect(434, y + 1, 46, 3, Rgba.Hex(0xC03830)); }
        }

        /// <summary>Loose plates, kettlebells and a chalk bucket along the gym floor.</summary>
        public static void GymFloor(PixelCanvas c)
        {
            foreach (var (x, y) in new[] { (38, 226), (60, 232), (452, 240) })
            {
                c.FillEllipse(x, y, 17, 8, Ink); c.FillEllipse(x, y, 14, 6, Rgba.Hex(0x3C3A48)); c.FillEllipse(x, y, 4, 2, Rgba.Hex(0x8A8694));
            }
            foreach (int x in new[] { 376, 398 })
            {
                c.FillEllipse(x, 206, 10, 9, Ink); c.FillEllipse(x, 206, 7.5f, 6.5f, Rgba.Hex(0x34323E));
                c.FillRect(x - 6, 192, 12, 3, Ink); c.FillRect(x - 6, 192, 3, 9, Ink); c.FillRect(x + 3, 192, 3, 9, Ink);
            }
            Block(c, 100, 196, 22, 22, Rgba.Hex(0x8A8694)); c.FillRect(103, 198, 16, 4, Rgba.Hex(0xF4F1EA));
        }

        /// <summary>Dims the room around the two places the wrestlers stand and lays a cone and a pool of light on each.</summary>
        public static void StageLight(PixelCanvas c)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float edge = Math.Max(0f, Math.Abs(x - W / 2) - 110) / 130f;
                    float dark = y < Floor ? 0.3f + 0.3f * edge : 0.08f + 0.42f * edge;
                    c.Blend(x, y, new Rgba(6, 4, 18, (byte)(255 * dark)));
                }
            foreach (int x in new[] { 130, 350 })
            {
                c.FillPolygon(new[] { x - 10f, x + 10f, x + 62f, x - 62f }, new[] { 0f, 0f, 236f, 236f }, new Rgba(255, 240, 205, 22), true);
                c.FillPolygon(new[] { x - 6f, x + 6f, x + 34f, x - 34f }, new[] { 0f, 0f, 236f, 236f }, new Rgba(255, 240, 205, 16), true);
                c.FillEllipse(x, 248, 74, 17, new Rgba(255, 244, 214, 58), true);
            }
        }

        /// <summary>A copy of a sprite with light caught along its top and far edges.</summary>
        public static PixelCanvas Rim(PixelCanvas sprite, Rgba light)
        {
            var c = new PixelCanvas(sprite.Width, sprite.Height) { OriginX = sprite.OriginX, OriginY = sprite.OriginY };
            Array.Copy(sprite.Pixels, c.Pixels, c.Pixels.Length);
            bool Open(int x, int y) => x < 0 || y < 0 || x >= sprite.Width || y >= sprite.Height || sprite.Pixels[y * sprite.Width + x].A == 0;
            for (int y = 0; y < sprite.Height; y++)
                for (int x = 0; x < sprite.Width; x++)
                {
                    var p = sprite.Pixels[y * sprite.Width + x];
                    if (p.A == 0 || p.Equals(PixelWrestlerPainter.OutlineColor)) continue;
                    bool top = Open(x, y - 4), side = Open(x + 3, y);
                    if (top || side) c.Pixels[y * sprite.Width + x] = p.Mix(light, top ? 0.55f : 0.35f);
                }
            return c;
        }

        /// <summary>The studio's cameras stand in front of its crowd.</summary>
        public static void Foreground(PixelCanvas c, int tier)
        {
            if (tier != 2) return;
            Camera(c, 82, 1);
            Camera(c, 398, -1);
        }

        /// <summary>The entrance stage: a lit set behind, the house on both sides and the ramp running down to the camera.</summary>
        public static PixelCanvas Entrance(int seed = 5)
        {
            var c = new PixelCanvas(W, H);
            var rng = new Random(seed);
            for (int y = 0; y < Floor; y++) c.FillRect(0, y, W, 1, Rgba.Hex(0x0E0A1C).Mix(Rgba.Hex(0x241C3A), y / (float)Floor));
            Deck(c, rng, 66, Floor, Rgba.Hex(0x141028));
            foreach (int y in new[] { 98, 134 }) { c.FillRect(0, y, W, 5, Ink); c.FillRect(0, y + 1, W, 2, Rgba.Hex(0x5A547A)); }
            Truss(c, 0);
            Beam(c, 60, 150, 22, new Rgba(180, 120, 255, 36));
            Beam(c, 134, 200, 22, new Rgba(120, 200, 255, 30));
            Beam(c, 346, 280, 22, new Rgba(120, 200, 255, 30));
            Beam(c, 420, 330, 22, new Rgba(180, 120, 255, 36));
            // the set: a doorway of light in a steel frame with the curtain drawn back
            Block(c, 146, 34, 188, Floor - 34, Rgba.Hex(0x2A2632));
            for (int y = 42; y < Floor; y++) c.FillRect(160, y, 160, 1, Rgba.Hex(0x3A2450).Mix(Rgba.Hex(0xFFE9A8), (y - 42) / (float)(Floor - 42)));
            var red = Rgba.Hex(0x8C1C2C);
            foreach (var (from, to) in new[] { (160, 204), (276, 320) })
                for (int x = from; x < to; x += 11)
                {
                    c.FillRect(x, 42, 11, Floor - 42, red);
                    c.FillRect(x, 42, 3, Floor - 42, red.Shade(0.65f)); c.FillRect(x + 6, 42, 2, Floor - 42, red.Lighten(0.18f));
                }
            for (int x = 152; x < 330; x += 14) c.FillRect(x, 37, 5, 4, Rgba.Hex(0xFFF2C0));
            // the guard rails and the ramp
            c.FillRect(0, Floor, W, H - Floor, Rgba.Hex(0x1A1622));
            c.FillPolygon(new[] { 150f, 330f, 440f, 40f }, new[] { (float)Floor, Floor, H, H }, Rgba.Hex(0x3A3648));
            c.FillEllipse(240, Floor + 24, 100, 26, new Rgba(255, 233, 168, 44), true);
            foreach (int side in new[] { -1, 1 })
            {
                c.Line(240 + side * 90, Floor, 240 + side * 200, H, Rgba.Hex(0xF5C842));
                for (int i = 0; i < 6; i++)
                {
                    float k = i / 5f;
                    int x = 240 + side * (int)(94 + k * 100), y = Floor + (int)(k * 82);
                    c.FillRect(x - 3, y, 6, 4, Rgba.Hex(0xFFF2C0));
                }
            }
            foreach (int x in new[] { 34, 446 }) Block(c, x - 14, 208, 28, 16, Rgba.Hex(0x34323E)); // pyro pots
            return c;
        }

        /// <summary>Dresses the backstage corridor: the curtain to the arena at its end, the crew and their chairs.</summary>
        public static void Corridor(PixelCanvas c)
        {
            Block(c, 176, 22, 128, Floor - 22, Rgba.Hex(0x2E2A34));
            for (int y = 30; y < Floor; y++) c.FillRect(184, y, 112, 1, Rgba.Hex(0x9CC8FF).Mix(Rgba.White, (y - 30) / (float)(Floor - 30)));
            foreach (var (from, to) in new[] { (184, 216), (264, 296) })
                for (int x = from; x < to; x += 8) { c.FillRect(x, 30, 8, Floor - 30, Rgba.Hex(0x34406A)); c.FillRect(x, 30, 3, Floor - 30, Rgba.Hex(0x262E50)); }
            c.FillPolygon(new[] { 216f, 264f, 340f, 140f }, new[] { (float)Floor, Floor, H, H }, new Rgba(200, 225, 255, 34), true);
            foreach (var (x, skin) in new[] { (146, 0x8A5C44), (332, 0xD8A078) }) // crew
            {
                c.FillRect(x - 17, 92, 34, 54, Ink); c.FillRect(x - 15, 94, 30, 50, Rgba.Hex(0x24222C));
                c.FillEllipse(x, 80, 12, 14, Ink); c.FillEllipse(x, 81, 10, 12, Rgba.Hex(skin));
                c.FillRect(x - 11, 67, 22, 8, Ink); c.FillRect(x - 13, 76, 4, 10, Ink);
                c.FillRect(x - 15, 112, 30, 7, Rgba.Hex(skin).Shade(0.85f)); // folded arms
                c.FillRect(x - 13, 144, 11, Floor + 4 - 144, Ink); c.FillRect(x + 2, 144, 11, Floor + 4 - 144, Ink);
            }
            foreach (int x in new[] { 46, 420 }) // folding chairs
            {
                var steel = Rgba.Hex(0x9A9AA8);
                Block(c, x, 140, 30, 24, Rgba.Hex(0x5A5A68)); Block(c, x - 2, 172, 36, 7, Rgba.Hex(0x5A5A68));
                c.Line(x, 164, x + 30, 202, steel); c.Line(x + 30, 164, x, 202, steel);
            }
        }
    }
}
