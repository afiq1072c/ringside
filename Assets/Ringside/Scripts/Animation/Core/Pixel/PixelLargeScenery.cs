using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// Backdrops and props drawn to the size of the large cutscene wrestlers (<see cref="PixelLargePainter"/>):
    /// about 92 px to a metre, the back wall meeting the floor at <see cref="FloorY"/>, feet at
    /// <see cref="PixelLargePainter.FeetY"/>. Full screen (480x270), opaque, nobody painted in. A door is taller than
    /// a wrestler, a locker about as tall, a bench at knee height. No real places, brands or flags.
    /// </summary>
    public static class PixelLargeScenery
    {
        public const int Width = 480, Height = 270, FloorY = 190;

        /// <summary>Height of the bench seat above the sitter's feet.</summary>
        public const int BenchSeat = 42;

        static readonly Rgba Ink = Rgba.Hex(0x140E1C);

        public static PixelCanvas Backdrop(CutsceneSet set)
        {
            var c = new PixelCanvas(Width, Height);
            switch (set)
            {
                case CutsceneSet.LockerRoom: LockerRoom(c); break;
                case CutsceneSet.Curtain: CurtainSet(c); break;
                case CutsceneSet.Gym: Gym(c); break;
                case CutsceneSet.Dojo: Dojo(c); break;
                case CutsceneSet.Airport: Airport(c); break;
                default: CarPark(c); break;
            }
            return c;
        }

        /// <summary>The backstage corridor: block wall, doors, pipes and flight cases.</summary>
        public static PixelCanvas Corridor()
        {
            var c = new PixelCanvas(Width, Height);
            var wall = Rgba.Hex(0x565E6E); var mortar = Rgba.Hex(0x454C5A);
            c.FillRect(0, 0, Width, FloorY, wall);
            for (int y = 0, row = 0; y < FloorY; y += 19, row++)
            {
                c.FillRect(0, y, Width, 2, mortar);
                for (int x = (row % 2) * 24; x < Width; x += 48) c.FillRect(x, y, 2, 19, mortar);
            }
            c.FillRect(0, 10, Width, 9, Ink); c.FillRect(0, 12, Width, 5, Rgba.Hex(0x8A8A98)); // the pipe run
            foreach (int x in new[] { 30, 356 }) // doors
            {
                Box(c, x - 4, 18, 98, FloorY - 18, Rgba.Hex(0x2E2A34));
                Box(c, x, 22, 90, FloorY - 22, Rgba.Hex(0x6A4A38));
                Box(c, x + 24, 42, 42, 30, Rgba.Hex(0x9CC0D0));
                c.FillRect(x + 72, 112, 10, 6, Rgba.Hex(0xF5C842));
            }
            FlightCase(c, 170, 100, 96); FlightCase(c, 274, 126, 70);
            foreach (int lx in new[] { 200, 300 }) { c.FillRect(lx, 24, 44, 7, Rgba.Hex(0xF2FFF6)); c.FillEllipse(lx + 22, 36, 56, 22, new Rgba(235, 255, 245, 26), true); }
            Planks(c, Rgba.Hex(0x3A3844));
            PixelCineDressing.Corridor(c);
            return c;
        }

        // ------------------------------------------------------------------ props

        /// <summary>A changing bench. Origin = the middle of its seat on the floor line of the sitter's feet; put it a
        /// little behind the sitter's feet (about 14 px against the way they face) and draw it before them.</summary>
        public static PixelCanvas Bench()
        {
            var c = new PixelCanvas(128, BenchSeat + 3) { OriginX = 64, OriginY = BenchSeat + 2 };
            var wood = Rgba.Hex(0xA8743E);
            foreach (int x in new[] { 12, 104 }) { Box(c, x, 10, 12, BenchSeat - 7, wood.Shade(0.6f)); }
            Box(c, 16, 26, 96, 7, wood.Shade(0.7f));
            Box(c, 0, 0, 128, 13, wood); c.FillRect(2, 2, 124, 3, wood.Lighten(0.25f)); c.FillRect(2, 9, 124, 2, wood.Shade(0.8f));
            return c;
        }

        /// <summary>A kit bag slung over the shoulder. Origin = its centre; for <see cref="PixelCutsceneArt.ActCarry"/> draw
        /// it behind the wrestler at feet + (-24, -108) (mirror the x when flipped).</summary>
        public static PixelCanvas Bag()
        {
            var c = new PixelCanvas(58, 44) { OriginX = 29, OriginY = 22 };
            var cloth = Rgba.Hex(0x2E4A78);
            c.FillEllipse(29, 23, 28, 20, Ink); c.FillEllipse(29, 23, 26, 18, cloth);
            c.FillEllipse(29, 17, 22, 9, cloth.Lighten(0.12f));
            c.FillRect(8, 22, 42, 3, Ink); for (int x = 10; x < 50; x += 5) c.FillRect(x, 23, 2, 1, Rgba.Hex(0xD8D2C0));
            c.FillRect(36, 5, 6, 36, Rgba.Hex(0xD8D2C0)); c.FillRect(36, 5, 1, 36, Ink); c.FillRect(41, 5, 1, 36, Ink);
            return c;
        }

        /// <summary>A championship belt seen from the front. Origin = the centre plate. For
        /// <see cref="PixelCutsceneArt.ActBeltUp"/> put it at <see cref="PixelCutsceneArt.TopPoint"/> of the painted pose.</summary>
        public static PixelCanvas Belt()
        {
            var c = new PixelCanvas(68, 30) { OriginX = 34, OriginY = 15 };
            var strap = Rgba.Hex(0x2A2632); var gold = Rgba.Hex(0xF5C842);
            Box(c, 0, 8, 68, 14, strap);
            c.FillEllipse(34, 15, 17, 15, Ink); c.FillEllipse(34, 15, 15, 13, gold);
            c.FillEllipse(34, 15, 10, 8, gold.Shade(0.72f)); c.FillEllipse(34, 15, 6, 5, gold.Lighten(0.25f));
            c.FillRect(29, 7, 5, 2, Rgba.White);
            foreach (int x in new[] { 6, 51 }) { Box(c, x, 7, 11, 16, gold); c.FillRect(x + 3, 11, 5, 8, gold.Shade(0.72f)); }
            return c;
        }

        // ------------------------------------------------------------------ pieces

        /// <summary>A thing with a 2 px ink outline, lit along the top and shaded down one side.</summary>
        static void Box(PixelCanvas c, int x, int y, int w, int h, Rgba col)
        {
            c.FillRect(x, y, w, h, Ink);
            c.FillRect(x + 2, y + 2, w - 4, h - 4, col);
            if (w > 12 && h > 12)
            {
                c.FillRect(x + 2, y + 2, w - 4, 2, col.Lighten(0.14f));
                c.FillRect(x + w - 6, y + 4, 4, h - 6, col.Shade(0.8f));
            }
        }

        static void Planks(PixelCanvas c, Rgba wood)
        {
            c.FillRect(0, FloorY, Width, Height - FloorY, wood);
            c.FillRect(0, FloorY, Width, 3, wood.Shade(0.6f));
            var seam = wood.Shade(0.8f);
            for (int y = FloorY + 14, row = 0; y < Height + 20; y += 18 + row * 4, row++)
            {
                c.FillRect(0, y, Width, 2, seam);
                for (int x = (row * 97) % 170; x < Width; x += 170) c.FillRect(x, y - 18 - (row - 1) * 4, 2, 18 + (row - 1) * 4, seam);
            }
        }

        static void Tiles(PixelCanvas c, Rgba a, Rgba b)
        {
            for (int y = FloorY, row = 0; y < Height; y += 20 + row * 6, row++)
                for (int x = 0, i = 0; x < Width; x += 48, i++)
                    c.FillRect(x, y, 48, 20 + row * 6, ((i + row) & 1) == 0 ? a : b);
            c.FillRect(0, FloorY, Width, 3, b.Shade(0.6f));
        }

        static void FlightCase(PixelCanvas c, int x, int y, int w)
        {
            int h = FloorY + 8 - y;
            Box(c, x, y, w, h, Rgba.Hex(0x2E2C38));
            var metal = Rgba.Hex(0x9A9AA8);
            c.FillRect(x + 2, y + h / 3, w - 4, 3, metal);
            c.FillRect(x + w / 2 - 6, y + h / 3 - 5, 12, 14, metal);
            foreach (int cx in new[] { x + 2, x + w - 10 }) { c.FillRect(cx, y + 2, 8, 8, metal); c.FillRect(cx, y + h - 10, 8, 8, metal); }
        }

        // ------------------------------------------------------------------ rooms

        static void LockerRoom(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x6E7A78));
            c.FillRect(0, 12, Width, 4, Rgba.Hex(0x586462));
            var steel = Rgba.Hex(0x3E6A72);
            for (int i = 0; i < 8; i++) // full-height lockers either side of the door
            {
                int x = i < 4 ? 6 + i * 44 : 302 + (i - 4) * 44;
                Box(c, x, 22, 44, FloorY - 22, i == 1 || i == 6 ? steel.Shade(0.82f) : steel);
                for (int y = 34; y < 62; y += 7) c.FillRect(x + 10, y, 22, 3, steel.Shade(0.55f));
                c.FillRect(x + 32, 104, 5, 16, Rgba.Hex(0xC8C8D0));
                c.FillRect(x + 12, 72, 18, 9, Rgba.Hex(0xE8E4D8));
            }
            Box(c, 192, 4, 100, FloorY - 4, Rgba.Hex(0x2E2A34));
            Box(c, 198, 10, 88, FloorY - 10, Rgba.Hex(0x6A4A38));
            Box(c, 220, 30, 44, 34, Rgba.Hex(0x9CC0D0));
            c.FillRect(268, 108, 10, 7, Rgba.Hex(0xF5C842));
            Tiles(c, Rgba.Hex(0x8C8478), Rgba.Hex(0x7A7268));
        }

        static void CurtainSet(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x1A1622));
            var red = Rgba.Hex(0x8C1C2C);
            for (int x = 96; x < 384; x += 24)
            {
                c.FillRect(x, 8, 24, FloorY - 8, red);
                c.FillRect(x, 8, 7, FloorY - 8, red.Shade(0.65f)); c.FillRect(x + 14, 8, 4, FloorY - 8, red.Lighten(0.18f));
            }
            c.FillRect(236, 14, 8, FloorY - 14, Rgba.Hex(0xFFE9A8)); // the arena through the split
            Box(c, 88, 0, 304, 16, Rgba.Hex(0x2A2632));
            var pipe = Rgba.Hex(0x4A4656);
            foreach (int x in new[] { 12, 66, 404, 458 }) c.FillRect(x, 0, 10, FloorY, pipe);
            for (int y = 20; y < FloorY; y += 56) { c.FillRect(12, y, 64, 6, pipe); c.FillRect(404, y, 64, 6, pipe); }
            c.FillRect(0, FloorY, Width, Height - FloorY, Rgba.Hex(0x26222E));
            c.FillEllipse(240, FloorY + 14, 74, 20, new Rgba(255, 233, 168, 40), true);
            for (int x = 20; x < Width; x += 110) c.FillRect(x, FloorY + 62, 56, 6, Rgba.Hex(0xE8C83A)); // floor tape
        }

        static void Gym(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x7C746C));
            for (int y = 8; y < FloorY; y += 11) c.FillRect(0, y, Width, 2, Rgba.Hex(0x6C655E));
            PixelCineDressing.GymClutter(c);
            foreach (int x in new[] { 18, 180 }) // high windows
            {
                Box(c, x, 8, 112, 60, Rgba.Hex(0xBFE0F0)); c.FillRect(x + 54, 8, 3, 60, Ink); c.FillRect(x, 37, 112, 3, Ink);
            }
            var iron = Rgba.Hex(0x34323E);
            foreach (int x in new[] { 24, 140 }) Box(c, x, 30, 12, FloorY - 22, Rgba.Hex(0x4A4A58)); // squat rack
            Box(c, 10, 78, 156, 8, Rgba.Hex(0x9A9AA8));
            foreach (int x in new[] { 14, 162 }) { c.FillEllipse(x, 82, 13, 34, Ink); c.FillEllipse(x, 82, 9, 30, iron); }
            foreach (int y in new[] { 122, 158 }) // dumbbell rack
            {
                Box(c, 180, y + 18, 150, 8, Rgba.Hex(0x9A9AA8));
                for (int x = 188; x < 310; x += 42) { Box(c, x, y, 12, 20, iron); c.FillRect(x + 12, y + 8, 12, 5, Rgba.Hex(0xC8C8D0)); Box(c, x + 24, y, 12, 20, iron); }
            }
            foreach (int x in new[] { 186, 318 }) c.FillRect(x, 130, 6, FloorY - 122, Ink);
            foreach (int x in new[] { 368, 438 }) // heavy bags
            {
                c.Line(x - 14, 0, x, 30, Ink); c.Line(x + 14, 0, x, 30, Ink);
                Box(c, x - 24, 30, 48, 140, Rgba.Hex(0x7A2C24)); c.FillRect(x - 16, 36, 7, 128, Rgba.Hex(0x9C463A)); c.FillRect(x - 22, 66, 44, 5, Ink);
            }
            Tiles(c, Rgba.Hex(0x3C3A44), Rgba.Hex(0x34323C));
            PixelCineDressing.GymFloor(c);
        }

        static void Dojo(PixelCanvas c)
        {
            var dark = Rgba.Hex(0x55371F); var wood = Rgba.Hex(0x7A5230); var paper = Rgba.Hex(0xF4EEDC);
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0xD6CBB0));
            c.FillRect(0, 0, Width, 12, dark);
            foreach (int x in new[] { 14, 130, 326 }) // sliding paper doors, taller than a wrestler
            {
                Box(c, x - 4, 12, 114, FloorY - 12, dark);
                Box(c, x, 16, 106, FloorY - 20, paper);
                for (int i = x + 26; i < x + 104; i += 26) c.FillRect(i, 18, 2, FloorY - 24, wood);
                for (int y = 46; y < 150; y += 34) c.FillRect(x + 2, y, 102, 2, wood);
                Box(c, x + 2, 150, 102, FloorY - 156, wood);
            }
            Box(c, 260, 26, 46, 140, Rgba.Hex(0x8C2C28)); c.FillRect(266, 36, 34, 120, paper); // scroll: brush strokes, no lettering
            for (int y = 48; y < 140; y += 44) { c.FillRect(272, y, 22, 5, Ink); c.FillRect(280, y, 5, 32, Ink); c.Line(280, y + 16, 270, y + 30, Ink); c.Line(284, y + 18, 296, y + 30, Ink); }
            Box(c, 446, 40, 34, 120, wood); // name boards
            for (int y = 48; y < 150; y += 22) Box(c, 450, y, 26, 16, Rgba.Hex(0xD8B478));
            Planks(c, Rgba.Hex(0x9A6E40));
        }

        static void Airport(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0xC8CCD4));
            // The window wall: evening sky, the apron and a distant plane.
            c.FillRect(0, 34, Width, 134, Rgba.Hex(0xF2B878)); c.FillRect(0, 34, Width, 48, Rgba.Hex(0x8CA8D8)); c.FillRect(0, 82, Width, 30, Rgba.Hex(0xD8B8B0));
            c.FillRect(0, 130, Width, 38, Rgba.Hex(0x6C6A74));
            var hull = Rgba.Hex(0xF2F2F6);
            c.FillEllipse(300, 108, 120, 22, Ink); c.FillEllipse(300, 108, 117, 19, hull);
            c.FillPolygon(new[] { 372f, 414f, 430f, 406f }, new[] { 102f, 48f, 48f, 104f }, Rgba.Hex(0x2D6FD0));
            c.FillPolygon(new[] { 268f, 326f, 258f, 236f }, new[] { 112f, 112f, 150f, 148f }, hull.Shade(0.8f));
            for (int x = 214; x < 390; x += 13) c.FillRect(x, 101, 6, 6, Rgba.Hex(0x2C3A68));
            var frame = Rgba.Hex(0x4A4E5A);
            for (int x = 0; x < Width; x += 120) c.FillRect(x, 34, 8, 134, frame);
            c.FillRect(0, 30, Width, 7, frame); c.FillRect(0, 164, Width, 8, frame);
            Box(c, 14, 2, 160, 28, Rgba.Hex(0x141A2C)); // departures board
            for (int y = 8; y < 26; y += 7) { c.FillRect(22, y, 84, 3, Rgba.Hex(0xF5C842)); c.FillRect(122, y, 42, 3, Rgba.Hex(0x7FD0F5)); }
            for (int x = 12; x < 190; x += 58) // gate seats
            {
                Box(c, x, 108, 50, 46, Rgba.Hex(0x2D5FA8)); Box(c, x - 2, 152, 54, 14, Rgba.Hex(0x24508C));
                c.FillRect(x + 6, 166, 6, 28, Ink); c.FillRect(x + 38, 166, 6, 28, Ink);
            }
            Tiles(c, Rgba.Hex(0xB0B4BC), Rgba.Hex(0xA4A8B2));
        }

        static void CarPark(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x10142A));
            var rng = new Random(7);
            for (int i = 0; i < 60; i++) c.Set(rng.Next(Width), rng.Next(60), Rgba.Hex(0x9CA8D8));
            c.FillEllipse(430, 24, 14, 14, Rgba.Hex(0xE8ECF8)); c.FillEllipse(437, 20, 12, 12, Rgba.Hex(0x10142A));
            for (int x = 0; x < Width;) // the town behind
            {
                int w = 40 + rng.Next(40), h = 40 + rng.Next(60);
                c.FillRect(x, 120 - h, w, h + 70, Rgba.Hex(0x1C2140));
                for (int wy = 126 - h; wy < 90; wy += 14)
                    for (int wx = x + 6; wx < x + w - 8; wx += 13)
                        if (rng.Next(4) == 0) c.FillRect(wx, wy, 5, 6, Rgba.Hex(0xF2D27A));
                x += w + 3;
            }
            Car(c, -130, Rgba.Hex(0x8C2C3A)); Car(c, 300, Rgba.Hex(0x3C6A8C)); // life-size, so only part of each fits
            c.FillRect(236, 8, 8, FloorY - 8, Rgba.Hex(0x4A4A5A)); c.FillRect(218, 2, 44, 12, Ink); // the lamp
            c.FillRect(224, 10, 32, 5, Rgba.Hex(0xFFE9A8));
            c.FillRect(0, FloorY, Width, Height - FloorY, Rgba.Hex(0x2E2C38));
            for (int x = 90; x < Width; x += 220) c.FillPolygon(new[] { x + 0f, x + 8f, x - 38f, x - 48f }, new[] { FloorY + 6f, FloorY + 6f, Height, Height }, Rgba.Hex(0x9A9AA8));
            c.FillPolygon(new[] { 224f, 256f, 350f, 130f }, new[] { 14f, 14f, 270f, 270f }, new Rgba(255, 233, 168, 24), true);
        }

        /// <summary>A saloon side on: 4.3 m long and about chest high.</summary>
        static void Car(PixelCanvas c, int x, Rgba paint)
        {
            c.FillPolygon(new[] { x + 70f, x + 130f, x + 270f, x + 334f }, new[] { 118f, 62f, 62f, 118f }, Ink);
            c.FillPolygon(new[] { x + 76f, x + 133f, x + 267f, x + 326f }, new[] { 118f, 66f, 66f, 118f }, paint);
            c.FillPolygon(new[] { x + 92f, x + 138f, x + 192f, x + 192f }, new[] { 114f, 74f, 74f, 114f }, Rgba.Hex(0x2C3A58));
            c.FillPolygon(new[] { x + 204f, x + 204f, x + 262f, x + 308f }, new[] { 114f, 74f, 74f, 114f }, Rgba.Hex(0x2C3A58));
            Box(c, x, 114, 390, 66, paint);
            c.FillRect(x + 2, 146, 386, 3, paint.Shade(0.6f));
            c.FillRect(x + 196, 118, 2, 58, Ink); c.FillRect(x + 176, 126, 14, 5, Ink);
            c.FillRect(x + 376, 128, 12, 14, Rgba.Hex(0xF2E6A0)); c.FillRect(x + 2, 128, 10, 14, Rgba.Hex(0xE04848));
            foreach (int wx in new[] { x + 78, x + 312 })
            {
                c.FillEllipse(wx, 176, 36, 30, Ink); c.FillEllipse(wx, 176, 30, 25, Rgba.Hex(0x22202A));
                c.FillEllipse(wx, 176, 17, 14, Rgba.Hex(0x9A9AA8)); c.FillEllipse(wx, 176, 6, 5, Ink);
            }
        }
    }
}
