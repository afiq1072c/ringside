using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>The places a cutscene can happen outside the ring.</summary>
    public enum CutsceneSet { LockerRoom, Curtain, Gym, Dojo, Airport, CarPark }

    /// <summary>
    /// Art for cutscenes acted by the match wrestlers: full-screen backdrops (480x270, opaque, the floor starting at
    /// <see cref="FloorY"/>, nobody painted in) and the few props the acting poses need. Acting poses are baked sprite
    /// names (the Act* constants) painted with <see cref="PixelWrestlerPainter.Paint"/>; they face right, flip for left.
    /// Feet go between <see cref="FloorY"/> and FloorY + 15. No real places, brands or flags.
    /// </summary>
    public static class PixelCutsceneArt
    {
        public const string ActProud = "act-proud", ActKneel = "act-kneel", ActHelpedUp = "act-helped-up", ActHelpUp = "act-help-up",
            ActStare = "act-stare", ActCarry = "act-carry", ActWave = "act-wave", ActPoint = "act-point", ActBow = "act-bow",
            ActSit = "act-sit", ActBeltUp = "act-belt-up";

        public static readonly string[] Poses = { ActProud, ActKneel, ActHelpedUp, ActHelpUp, ActStare, ActCarry, ActWave, ActPoint, ActBow, ActSit, ActBeltUp };

        public const int Width = 480, Height = 270, FloorY = 200;

        /// <summary>Height of the bench seat above the sitter's feet.</summary>
        public const int BenchSeat = 11;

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

        // ------------------------------------------------------------------ props

        /// <summary>A wooden changing bench. Origin = the middle of its seat on the floor; draw behind the sitter.</summary>
        public static PixelCanvas Bench()
        {
            var c = new PixelCanvas(44, BenchSeat + 2) { OriginX = 22, OriginY = BenchSeat + 1 };
            var wood = Rgba.Hex(0xA8743E);
            c.FillRect(0, 0, 44, 5, Ink); c.FillRect(1, 1, 42, 3, wood); c.FillRect(1, 1, 42, 1, wood.Lighten(0.25f));
            foreach (int x in new[] { 4, 36 }) { c.FillRect(x, 5, 4, BenchSeat - 3, Ink); c.FillRect(x + 1, 5, 2, BenchSeat - 4, wood.Shade(0.6f)); }
            return c;
        }

        /// <summary>A kit bag slung on the back. Origin = its centre; for <see cref="ActCarry"/> draw it behind the
        /// wrestler at feet + (-7, -30) screen px (mirror the x when flipped).</summary>
        public static PixelCanvas Bag()
        {
            var c = new PixelCanvas(20, 16) { OriginX = 10, OriginY = 8 };
            var cloth = Rgba.Hex(0x2E4A78);
            c.FillEllipse(10, 8, 9.5f, 7.5f, Ink); c.FillEllipse(10, 8, 8.5f, 6.5f, cloth);
            c.FillRect(3, 6, 14, 2, cloth.Lighten(0.2f)); c.FillRect(12, 2, 2, 12, Rgba.Hex(0xD8D2C0));
            return c;
        }

        /// <summary>A championship belt seen from the front. Origin = the centre plate.</summary>
        public static PixelCanvas Belt()
        {
            var c = new PixelCanvas(28, 11) { OriginX = 14, OriginY = 5 };
            var strap = Rgba.Hex(0x22202A); var gold = Rgba.Hex(0xF5C842);
            c.FillRect(0, 3, 28, 5, Ink); c.FillRect(1, 4, 26, 3, strap);
            c.FillEllipse(14, 5.5f, 7, 5.5f, Ink); c.FillEllipse(14, 5.5f, 6, 4.5f, gold);
            c.FillEllipse(14, 5.5f, 3, 2.5f, gold.Shade(0.7f)); c.Set(13, 4, Rgba.White);
            foreach (int x in new[] { 3, 21 }) { c.FillRect(x, 3, 4, 5, Ink); c.FillRect(x + 1, 4, 2, 3, gold); }
            return c;
        }

        /// <summary>The highest point of a painted pose, in its canvas: the raised hand of <see cref="ActBeltUp"/>,
        /// where the belt goes.</summary>
        public static void TopPoint(PixelCanvas sprite, out int x, out int y)
        {
            for (y = 0; y < sprite.Height; y++)
            {
                int sum = 0, n = 0;
                for (int i = 0; i < sprite.Width; i++) if (sprite.Get(i, y).A != 0) { sum += i; n++; }
                if (n > 0) { x = sum / n; return; }
            }
            x = sprite.OriginX; y = 0;
        }

        // ------------------------------------------------------------------ backdrops

        static void Planks(PixelCanvas c, Rgba wood)
        {
            c.FillRect(0, FloorY, Width, Height - FloorY, wood);
            var seam = wood.Shade(0.78f);
            for (int y = FloorY + 8, row = 0; y < Height; y += 9, row++)
            {
                c.FillRect(0, y, Width, 1, seam);
                for (int x = (row * 37) % 80; x < Width; x += 80) c.FillRect(x, y - 8, 1, 8, seam);
            }
        }

        static void Tiles(PixelCanvas c, Rgba a, Rgba b)
        {
            for (int y = FloorY; y < Height; y += 10)
                for (int x = 0; x < Width; x += 16)
                    c.FillRect(x, y, 16, 10, ((x / 16 + (y - FloorY) / 10) & 1) == 0 ? a : b);
        }

        /// <summary>A thing with an ink outline.</summary>
        static void Box(PixelCanvas c, int x, int y, int w, int h, Rgba col)
        {
            c.FillRect(x, y, w, h, Ink); c.FillRect(x + 1, y + 1, w - 2, h - 2, col);
        }

        static void LockerRoom(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x6E7A78));
            c.FillRect(0, 56, Width, 2, Rgba.Hex(0x586462));
            var steel = Rgba.Hex(0x3E6A72);
            for (int x = 6, i = 0; x < Width - 30; x += 34, i++)
            {
                if (x > 200 && x < 270) continue; // the door
                Box(c, x, 74, 32, FloorY - 74, i == 2 ? steel.Shade(0.7f) : steel);
                for (int y = 82; y < 100; y += 4) c.FillRect(x + 8, y, 16, 1, steel.Shade(0.55f));
                c.FillRect(x + 25, 136, 3, 8, Rgba.Hex(0xC8C8D0));
            }
            Box(c, 212, 70, 58, FloorY - 70, Rgba.Hex(0x5C4636)); c.FillRect(258, 138, 4, 4, Rgba.Hex(0xF5C842));
            foreach (int lx in new[] { 80, 380 }) { c.FillRect(lx, 14, 40, 5, Rgba.Hex(0xF2FFF6)); c.FillEllipse(lx + 20, 22, 46, 14, new Rgba(235, 255, 245, 30), true); }
            Box(c, 300, 20, 70, 34, Rgba.Hex(0xE8E4D8)); // the card for the night, unreadable on purpose
            for (int y = 28; y < 50; y += 6) c.FillRect(308, y, 54 - (y % 4) * 6, 2, Rgba.Hex(0x8A8490));
            Tiles(c, Rgba.Hex(0x8C8478), Rgba.Hex(0x7A7268));
        }

        static void CurtainSet(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x1A1622));
            var red = Rgba.Hex(0x8C1C2C);
            for (int x = 150; x < 330; x += 12)
            {
                c.FillRect(x, 20, 12, FloorY - 20, red);
                c.FillRect(x, 20, 4, FloorY - 20, red.Shade(0.65f)); c.FillRect(x + 7, 20, 2, FloorY - 20, red.Lighten(0.18f));
            }
            c.FillRect(238, 40, 4, FloorY - 40, Rgba.Hex(0xFFE9A8)); // the arena through the split
            c.FillEllipse(240, FloorY + 8, 40, 10, new Rgba(255, 233, 168, 40), true);
            Box(c, 144, 10, 192, 14, Rgba.Hex(0x2A2632));
            var pipe = Rgba.Hex(0x4A4656);
            foreach (int x in new[] { 40, 70, 410, 440 }) c.FillRect(x, 0, 5, FloorY, pipe);
            for (int y = 24; y < FloorY; y += 34) { c.FillRect(40, y, 35, 3, pipe); c.FillRect(410, y, 35, 3, pipe); }
            foreach (int x in new[] { 90, 352 }) // flight cases
            {
                Box(c, x, 158, 40, 42, Rgba.Hex(0x2E2C38)); c.FillRect(x + 2, 170, 36, 2, Rgba.Hex(0x9A9AA8)); c.FillRect(x + 17, 166, 6, 10, Rgba.Hex(0x9A9AA8));
            }
            c.FillRect(0, FloorY, Width, Height - FloorY, Rgba.Hex(0x26222E));
            for (int x = 20; x < Width; x += 60) c.FillRect(x, FloorY + 34, 30, 3, Rgba.Hex(0xE8C83A)); // floor tape
        }

        static void Gym(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x7C746C));
            for (int y = 6; y < FloorY; y += 12) c.FillRect(0, y, Width, 1, Rgba.Hex(0x6C655E));
            for (int x = 30; x < 460; x += 110) // high windows
            {
                Box(c, x, 22, 62, 40, Rgba.Hex(0xBFE0F0)); c.FillRect(x + 30, 22, 2, 40, Ink); c.FillRect(x, 41, 62, 2, Ink);
            }
            Box(c, 36, 120, 90, 6, Rgba.Hex(0x9A9AA8)); // squat rack
            foreach (int x in new[] { 40, 116 }) c.FillRect(x, 96, 5, FloorY - 96, Rgba.Hex(0x4A4A58));
            foreach (int x in new[] { 30, 122 }) { c.FillEllipse(x, 123, 8, 18, Ink); c.FillEllipse(x, 123, 5, 14, Rgba.Hex(0x34323E)); }
            for (int r = 0; r < 2; r++) // dumbbells
            {
                c.FillRect(188, 162 + r * 20, 104, 3, Rgba.Hex(0x9A9AA8));
                for (int x = 194; x < 286; x += 22) { c.FillRect(x, 154 + r * 20, 5, 9, Ink); c.FillRect(x + 5, 157 + r * 20, 6, 3, Rgba.Hex(0xC8C8D0)); c.FillRect(x + 11, 154 + r * 20, 5, 9, Ink); }
            }
            c.FillRect(190, 162, 3, 38, Ink); c.FillRect(288, 162, 3, 38, Ink);
            foreach (int x in new[] { 362, 424 }) // heavy bags
            {
                c.Line(x, 0, x, 92, Ink);
                Box(c, x - 13, 92, 27, 74, Rgba.Hex(0x7A2C24)); c.FillRect(x - 9, 96, 4, 66, Rgba.Hex(0x9C463A)); c.FillRect(x - 12, 112, 25, 3, Ink);
            }
            Tiles(c, Rgba.Hex(0x3C3A44), Rgba.Hex(0x34323C));
        }

        static void Dojo(PixelCanvas c)
        {
            var dark = Rgba.Hex(0x55371F); var wood = Rgba.Hex(0x7A5230); var paper = Rgba.Hex(0xF4EEDC);
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0xD6CBB0));
            c.FillRect(0, 24, Width, 7, dark);
            for (int x = 8; x < Width; x += 116) c.FillRect(x, 24, 7, FloorY - 24, dark);
            foreach (int x in new[] { 24, 140, 372 }) // paper screens
            {
                Box(c, x, 48, 92, 112, paper);
                for (int i = x + 15; i < x + 90; i += 15) c.FillRect(i, 49, 1, 110, wood);
                for (int y = 66; y < 158; y += 18) c.FillRect(x + 1, y, 90, 1, wood);
            }
            Box(c, 278, 44, 26, 100, Rgba.Hex(0x8C2C28)); c.FillRect(282, 50, 18, 88, paper); // scroll: brush strokes, no lettering
            for (int y = 58; y < 128; y += 24) { c.FillRect(286, y, 10, 3, Ink); c.FillRect(290, y, 3, 16, Ink); c.Line(290, y + 8, 285, y + 15, Ink); c.Line(292, y + 9, 297, y + 15, Ink); }
            c.FillRect(0, 164, Width, FloorY - 164, wood);
            for (int x = 0; x < Width; x += 18) c.FillRect(x, 164, 1, FloorY - 164, dark);
            Planks(c, Rgba.Hex(0x9A6E40));
        }

        static void Airport(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0xC8CCD4));
            // The window wall: evening sky, the apron and a plane.
            c.FillRect(0, 30, Width, 130, Rgba.Hex(0xF2B878)); c.FillRect(0, 30, Width, 46, Rgba.Hex(0x8CA8D8)); c.FillRect(0, 76, Width, 30, Rgba.Hex(0xD8B8B0));
            c.FillRect(0, 130, Width, 30, Rgba.Hex(0x6C6A74));
            var hull = Rgba.Hex(0xF2F2F6);
            c.FillEllipse(286, 112, 92, 17, Ink); c.FillEllipse(286, 112, 90, 15, hull);
            c.FillPolygon(new[] { 340f, 372f, 384f, 366f }, new[] { 106f, 66f, 66f, 108f }, Rgba.Hex(0x2D6FD0));
            c.FillPolygon(new[] { 262f, 306f, 252f, 236f }, new[] { 114f, 114f, 146f, 144f }, hull.Shade(0.8f));
            for (int x = 220; x < 350; x += 9) c.FillRect(x, 107, 4, 4, Rgba.Hex(0x2C3A68));
            c.FillEllipse(250, 144, 10, 6, Ink);
            var frame = Rgba.Hex(0x4A4E5A);
            for (int x = 0; x < Width; x += 80) c.FillRect(x, 30, 4, 130, frame);
            c.FillRect(0, 28, Width, 4, frame); c.FillRect(0, 158, Width, 5, frame);
            Box(c, 24, 6, 110, 20, Rgba.Hex(0x141A2C)); // departures board
            for (int y = 10; y < 22; y += 4) { c.FillRect(30, y, 56, 2, Rgba.Hex(0xF5C842)); c.FillRect(96, y, 30, 2, Rgba.Hex(0x7FD0F5)); }
            for (int x = 34; x < 190; x += 30) // gate seats
            {
                Box(c, x, 170, 24, 18, Rgba.Hex(0x2D5FA8)); c.FillRect(x + 3, 188, 3, 12, Ink); c.FillRect(x + 18, 188, 3, 12, Ink);
            }
            Tiles(c, Rgba.Hex(0xB0B4BC), Rgba.Hex(0xA4A8B2));
        }

        static void CarPark(PixelCanvas c)
        {
            c.FillRect(0, 0, Width, FloorY, Rgba.Hex(0x10142A));
            var rng = new Random(7);
            for (int i = 0; i < 70; i++) c.Set(rng.Next(Width), rng.Next(90), Rgba.Hex(0x9CA8D8));
            c.FillEllipse(400, 36, 13, 13, Rgba.Hex(0xE8ECF8)); c.FillEllipse(406, 32, 11, 11, Rgba.Hex(0x10142A));
            for (int x = 0; x < Width;) // the town
            {
                int w = 24 + rng.Next(30), h = 30 + rng.Next(50);
                c.FillRect(x, 150 - h, w, h, Rgba.Hex(0x1C2140));
                for (int wy = 150 - h + 5; wy < 146; wy += 9)
                    for (int wx = x + 4; wx < x + w - 4; wx += 8)
                        if (rng.Next(4) == 0) c.FillRect(wx, wy, 3, 3, Rgba.Hex(0xF2D27A));
                x += w + 2;
            }
            c.FillRect(0, 150, Width, 50, Rgba.Hex(0x23222E));
            foreach (int x in new[] { 20, 356 }) // parked cars
            {
                var paint = x < 100 ? Rgba.Hex(0x8C2C3A) : Rgba.Hex(0x3C6A8C);
                c.FillEllipse(x + 52, 166, 34, 18, Ink); c.FillEllipse(x + 52, 167, 31, 16, paint);
                c.FillEllipse(x + 52, 166, 22, 10, Rgba.Hex(0x2C3A58));
                Box(c, x, 168, 104, 24, paint);
                foreach (int wx in new[] { x + 20, x + 84 }) { c.FillEllipse(wx, 192, 11, 9, Ink); c.FillEllipse(wx, 192, 5, 4, Rgba.Hex(0x9A9AA8)); }
                c.FillRect(x + 100, 174, 4, 6, Rgba.Hex(0xF2E6A0));
            }
            c.FillRect(236, 40, 4, FloorY - 40, Rgba.Hex(0x4A4A5A)); c.FillRect(228, 36, 20, 6, Ink); // the lamp
            c.FillRect(231, 40, 14, 3, Rgba.Hex(0xFFE9A8));
            c.FillRect(0, FloorY, Width, Height - FloorY, Rgba.Hex(0x2E2C38));
            for (int x = 60; x < Width; x += 120) c.Line(x, FloorY + 4, x - 24, Height - 1, Rgba.Hex(0x9A9AA8));
            c.FillPolygon(new[] { 232f, 244f, 340f, 136f }, new[] { 44f, 44f, 250f, 250f }, new Rgba(255, 233, 168, 26), true);
        }
    }
}
