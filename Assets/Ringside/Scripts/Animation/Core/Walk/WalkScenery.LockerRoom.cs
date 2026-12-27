using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    public static partial class WalkScenery
    {
        /// <summary>Painted block, rows of steel lockers, the bench, the physio's table, the promoter's corner and the way out.</summary>
        static void LockerRoom(PixelCanvas c, WalkRoom room, Style s)
        {
            var rng = new Random(23);
            int door = 0, bench = 0, physio = 0, promoter = 0;
            foreach (var p in room.Spots)
                switch (p.Kind)
                {
                    case WalkSpotKind.Door: door = p.X; break;
                    case WalkSpotKind.Bench: bench = p.X; break;
                    case WalkSpotKind.Physio: physio = p.X; break;
                    case WalkSpotKind.Promoter: promoter = p.X; break;
                }
            int[] stand = room.Standing;

            BlockWall(c, s.Wall(Rgba.Hex(0x7A8A80)), s, rng);
            TileFloor(c, s);
            Ambient(c);
            if (s.Shabby)
                foreach (var (x, y) in new[] { (148, 9), (300, 40), (862, 9), (968, 60) }) Crack(c, rng, x, y, 8);

            // ---- the bench corner: a rail of hooks over the seat
            Box(c, bench - 76, 40, 150, 8, Wood.Shade(0.7f));
            for (int x = bench - 64; x < bench + 66; x += 24) { c.FillRect(x, 48, 3, 7, Ink); c.FillRect(x, 54, 7, 3, Ink); }
            Jacket(c, bench - 66, 52, s.Fine ? s.Stripe.Shade(0.8f) : Rgba.Hex(0x6A3440));
            Towel(c, bench + 34, 54, 58, Paper);
            if (!s.Shabby) Box(c, bench - 30, 24, 40, 16, Blue); // a bag up on the rail

            // ---- the lockers, in two banks with the mirror between them
            int mirror = (stand[1] + stand[2]) / 2;
            LockerBank(c, stand[0] - 62, mirror - 40, s, 3);
            LockerBank(c, mirror + 40, stand[3] + 56, s, 5);
            BulbMirror(c, mirror, s);
            BootRack(c, mirror, s);

            // ---- the physio's side
            Cabinet(c, physio - 66, 54);
            Chart(c, physio + 14, 60);
            PhysioTable(c, physio, s);

            // ---- the promoter's corner and the way out
            CardOnWall(c, promoter - 34, 44, s);
            FoldingTable(c, promoter - 6, s);
            RingDoors(c, c.Width - 98, s);

            Doorway(c, door, "GYM", Rgba.Hex(0x3E5A66), s);
            Bench(c, bench, s);

            // ---- the lights
            c.FillRect(0, 9, c.Width, 1, Ink);
            Tube(c, bench - 26, 10);
            Tube(c, stand[0] + 40, 8);
            Tube(c, stand[2] + 20, 10, s.Fine ? 0 : 9); // the one nobody has fixed
            Tube(c, physio - 28, 10);
            if (s.Shabby) Pendant(c, promoter - 74, 14, s); else Tube(c, promoter - 66, 10);
            if (s.Fine) { Tube(c, stand[1] - 22, 8); Tube(c, stand[3] + 36, 8); }
        }

        static void BlockWall(PixelCanvas c, Rgba wall, Style s, Random rng)
        {
            var mortar = wall.Shade(0.86f);
            c.FillRect(0, 0, c.Width, Floor, wall);
            for (int y = 0, row = 0; y < Floor; y += 19, row++)
            {
                for (int x = -(row % 2) * 24; x < c.Width; x += 48)
                {
                    int odd = rng.Next(12);
                    if (odd < 2) c.FillRect(x + 2, y + 2, 46, 17, odd == 0 ? wall.Shade(0.96f) : wall.Lighten(0.04f));
                    c.FillRect(x, y, 2, 19, mortar);
                }
                c.FillRect(0, y, c.Width, 2, mortar);
            }
            var low = wall.Shade(0.72f);
            c.FillRect(0, 140, c.Width, Floor - 140, low);
            c.FillRect(0, 138, c.Width, 2, Ink); c.FillRect(0, 140, c.Width, 3, low.Lighten(0.18f));
            if (s.Fine) { c.FillRect(0, 128, c.Width, 8, s.Stripe); c.FillRect(0, 136, c.Width, 2, s.Stripe.Shade(0.65f)); }
            if (!s.Shabby) return;
            foreach (var (x, y, w) in new[] { (132, 100, 26), (290, 158, 34), (830, 30, 30), (965, 150, 30), (1070, 122, 22) })
                Peel(c, x, y, w, Rgba.Hex(0xA89C88));
        }

        static void TileFloor(PixelCanvas c, Style s)
        {
            var a = s.Shabby ? Rgba.Hex(0x6E6054) : s.Fine ? Rgba.Hex(0x8A8A94) : Rgba.Hex(0x827A72);
            var b = a.Shade(0.93f);
            int y = Floor;
            for (int row = 0; y < H; row++)
            {
                int h = 14 + row * 6;
                for (int x = 0, i = 0; x < c.Width; x += 48, i++) c.FillRect(x, y, 48, h, ((i + row) & 1) == 0 ? a : b);
                c.FillRect(0, y, c.Width, 1, a.Shade(0.72f));
                y += h;
            }
            if (s.Shabby) foreach (var (x, yy) in new[] { (192, 254), (576, 204), (960, 228), (1104, 254) }) Poly(c, Ink.WithAlpha(110), x, yy, x + 20, yy + 3, x + 6, yy + 9);
        }

        static void LockerBank(PixelCanvas c, int from, int to, Style s, int seed)
        {
            var rng = new Random(seed);
            var steel = s.Shabby ? Rgba.Hex(0x57686A) : s.Fine ? Rgba.Hex(0x35688A) : Rgba.Hex(0x406870);
            const int W = 34, Top = 22, Bottom = 196;
            int n = (to - from) / W;
            Shadow(c, (from + to) / 2, Bottom + 1, (to - from) / 2 + 8, 4);
            c.FillRect(from - 2, Top - 6, n * W + 4, 7, Ink); c.FillRect(from, Top - 4, n * W, 3, steel.Lighten(0.2f));
            for (int i = 0; i < n; i++)
            {
                int x = from + i * W;
                if (i % 4 == 1) { OpenLocker(c, x, Top, W, Bottom - Top, steel, s, rng.Next(3)); continue; }
                var col = s.Shabby && rng.Next(3) == 0 ? steel.Mix(Rgba.Hex(0x7A5640), 0.35f) : steel;
                Box(c, x, Top, W, Bottom - Top, col);
                for (int y = Top + 12; y < Top + 36; y += 6) c.FillRect(x + 8, y, 18, 2, col.Shade(0.55f));
                c.FillRect(x + 25, 122, 3, 12, Steel);
                c.FillRect(x + 10, 62, 14, 7, Paper.Shade(0.85f));
                c.FillRect(x + 2, Bottom - 24, W - 4, 2, col.Shade(0.7f));
                if (s.Shabby && rng.Next(3) == 0) c.Line(x + 6, 140, x + 22, 158, col.Shade(0.6f));
            }
        }

        static void OpenLocker(PixelCanvas c, int x, int y, int w, int h, Rgba steel, Style s, int what)
        {
            Box(c, x, y, w, h, steel.Shade(0.42f));
            c.FillRect(x + 4, y + 30, w - 8, 4, steel); // the shelf
            Box(c, x + 8, y + 16, 16, 14, what == 0 ? Red : what == 1 ? Blue : Paper.Shade(0.8f)); // something folded on it
            if (what == 0) Jacket(c, x + 4, y + 38, Rgba.Hex(0x4A3A5A));
            else if (what == 1) Towel(c, x + 9, y + 36, 66, Paper.Shade(0.85f));
            else
                foreach (int ky in new[] { y + 46, y + 72 }) { Oval(c, x + 17, ky, 8, 10, Iron.Lighten(0.1f)); c.FillRect(x + 12, ky - 2, 10, 4, Red); }
            Boots(c, x + 3, y + h - 4, what == 1 ? Red : Rgba.Hex(0x3A2E30));
            // the door swung out
            Poly(c, Ink, x - 12, y - 2, x + 2, y, x + 2, y + h, x - 12, y + h + 4);
            Poly(c, steel.Lighten(0.1f), x - 10, y + 1, x, y + 2, x, y + h - 2, x - 10, y + h + 1);
        }

        static void Jacket(PixelCanvas c, int x, int y, Rgba col)
        {
            Poly(c, Ink, x + 8, y - 2, x + 20, y - 2, x + 28, y + 10, x + 30, y + 46, x + 22, y + 46, x + 22, y + 56, x + 4, y + 56, x + 4, y + 46, x - 3, y + 46, x, y + 10);
            Poly(c, col, x + 9, y, x + 19, y, x + 26, y + 11, x + 28, y + 44, x + 21, y + 44, x + 20, y + 54, x + 6, y + 54, x + 5, y + 44, x - 1, y + 44, x + 2, y + 11);
            c.FillRect(x + 13, y + 6, 2, 48, col.Shade(0.6f));
            c.Line(x + 6, y + 14, x + 5, y + 43, Ink); c.Line(x + 21, y + 14, x + 21, y + 43, Ink);
        }

        static void BulbMirror(PixelCanvas c, int x, Style s)
        {
            Box(c, x - 30, 46, 60, 88, Wood.Shade(0.65f));
            c.FillRect(x - 22, 54, 44, 72, Ink);
            c.FillRect(x - 20, 56, 40, 68, Rgba.Hex(0x6E8A98));
            Poly(c, new Rgba(235, 250, 255, 40), x - 8, 56, x + 4, 56, x - 20, 100, x - 20, 76);
            int i = 0;
            foreach (var (bx, by) in new[] { (-26, 58), (-26, 80), (-26, 102), (-26, 124), (26, 58), (26, 80), (26, 102), (26, 124), (-9, 50), (9, 50) })
            {
                bool dead = s.Shabby && i++ % 3 == 1;
                if (!dead) c.FillEllipse(x + bx, by, 7, 7, new Rgba(255, 226, 150, 46), true);
                Oval(c, x + bx, by, 2.5f, 2.5f, dead ? Iron.Lighten(0.2f) : Lamp);
            }
            Box(c, x - 34, 134, 68, 8, Wood);
            Box(c, x - 22, 122, 8, 13, Blue.Lighten(0.2f)); Box(c, x + 12, 126, 12, 9, Red);
        }

        static void BootRack(PixelCanvas c, int x, Style s)
        {
            Shadow(c, x, 208, 40);
            foreach (int px in new[] { x - 37, x + 32 }) Box(c, px, 150, 6, 58, Wood.Shade(0.55f));
            Boots(c, x - 31, 176, Rgba.Hex(0x3A2E30));
            if (!s.Shabby) Boots(c, x + 3, 176, Paper.Shade(0.85f));
            Boots(c, x - 27, 203, Blue);
            Boots(c, x + 1, 203, Rgba.Hex(0x8A6A30));
            Box(c, x - 37, 176, 75, 6, Wood); Box(c, x - 37, 202, 75, 6, Wood);
        }

        static void Bench(PixelCanvas c, int x, Style s)
        {
            int seat = Feet - PixelLargeScenery.BenchSeat;
            var wood = s.Shabby ? Wood.Shade(0.72f) : Wood;
            Shadow(c, x, 240, 74);
            foreach (int px in new[] { x - 54, x + 42 }) { Box(c, px, seat + 8, 12, 240 - seat - 8, Iron.Lighten(0.2f)); Box(c, px - 5, 234, 22, 7, Iron.Lighten(0.2f)); }
            Box(c, x - 50, seat + 20, 100, 6, Iron.Lighten(0.12f));
            Box(c, x - 66, seat, 132, 12, wood);
            c.FillRect(x - 64, seat + 2, 128, 3, wood.Lighten(0.25f)); c.FillRect(x - 64, seat + 6, 128, 1, wood.Shade(0.7f));
            // a folded towel at one end, a water bottle, the other pair of boots underneath
            Box(c, x + 36, seat - 9, 28, 11, Paper); c.FillRect(x + 38, seat - 4, 24, 2, s.Fine ? s.Stripe : Red);
            Box(c, x - 60, seat - 14, 9, 16, Rgba.Hex(0x6AA8C8)); c.FillRect(x - 58, seat - 17, 5, 4, Ink);
            Boots(c, x + 10, 238, Red);
        }

        static void Cabinet(PixelCanvas c, int x, int y)
        {
            Box(c, x, y, 46, 44, Paper);
            c.FillRect(x + 22, y + 3, 2, 38, Paper.Shade(0.65f));
            var green = Rgba.Hex(0x3A9A64);
            c.FillRect(x + 8, y + 18, 16, 6, green); c.FillRect(x + 13, y + 13, 6, 16, green);
        }

        static void Chart(PixelCanvas c, int x, int y)
        {
            Box(c, x, y, 34, 56, Paper.Shade(0.9f));
            var line = Rgba.Hex(0x7A6E78);
            c.FillEllipse(x + 17, y + 11, 4, 5, line);
            c.FillRect(x + 13, y + 17, 8, 18, line); c.Line(x + 12, y + 18, x + 7, y + 32, line); c.Line(x + 21, y + 18, x + 26, y + 32, line);
            c.Line(x + 14, y + 35, x + 11, y + 50, line); c.Line(x + 19, y + 35, x + 22, y + 50, line);
            foreach (var (dx, dy) in new[] { (12, 20), (22, 36) }) c.FillEllipse(x + dx, y + dy, 3, 3, Red);
        }

        static void PhysioTable(PixelCanvas c, int x, Style s)
        {
            Shadow(c, x, 232, 70);
            foreach (int px in new[] { x - 52, x + 42 }) Box(c, px, 164, 10, 68, Steel.Shade(0.75f));
            Thick(c, x - 44, 168, x + 40, 208, 3, Steel.Shade(0.55f)); Thick(c, x + 40, 168, x - 44, 208, 3, Steel.Shade(0.55f));
            var vinyl = s.Shabby ? Rgba.Hex(0x5A4438) : s.Fine ? s.Stripe.Shade(0.7f) : Rgba.Hex(0x3A4A70);
            Box(c, x - 60, 153, 120, 15, vinyl);
            Box(c, x - 58, 143, 26, 12, Paper); // the pillow
            if (s.Shabby) Box(c, x - 4, 156, 24, 8, Rgba.Hex(0x8A8A90));
            // the tape kit: an open case and rolls
            Box(c, x + 24, 139, 30, 15, Red.Shade(0.85f)); c.FillRect(x + 34, 136, 10, 4, Ink);
            foreach (var (dx, dy) in new[] { (8, 149), (18, 149), (13, 141) }) { Oval(c, x + dx, dy, 4, 4, Paper); c.FillEllipse(x + dx, dy, 1.5f, 1.5f, Ink); }
            // an ice bucket below
            Box(c, x - 18, 208, 28, 22, Steel); foreach (int dx in new[] { -14, -6, 2 }) Box(c, x + dx, 201, 9, 9, Rgba.Hex(0xC0E4F0));
        }

        static void CardOnWall(PixelCanvas c, int x, int y, Style s)
        {
            int w = TextWidth("TONIGHT'S CARD") + 12;
            Box(c, x - w / 2, y, w, 62, Paper);
            Text(c, x - w / 2 + 6, y + 6, "TONIGHT'S CARD", Ink);
            c.FillRect(x - w / 2 + 6, y + 16, w - 12, 2, Red);
            for (int i = 0; i < 4; i++)
            {
                int ly = y + 24 + i * 9;
                c.FillRect(x - w / 2 + 8, ly, 24 - (i * 5 % 9), 3, Rgba.Hex(0x6E6A78));
                c.FillRect(x - 2, ly + 1, 4, 1, Ink);
                c.FillRect(x + 12, ly, 20 + (i * 7 % 11), 3, Rgba.Hex(0x6E6A78));
            }
            foreach (int tx in new[] { x - w / 2 - 4, x + w / 2 - 8 }) c.FillRect(tx, y - 3, 12, 6, new Rgba(196, 176, 120, 230), true);
        }

        /// <summary>The promoter's folding table: clipboard, cash tin, a phone and a mug.</summary>
        static void FoldingTable(PixelCanvas c, int x, Style s)
        {
            Shadow(c, x, 230, 52);
            Thick(c, x - 34, 160, x - 18, 230, 3, Ink); Thick(c, x - 18, 160, x - 34, 230, 3, Ink);
            Thick(c, x + 16, 160, x + 32, 230, 3, Ink); Thick(c, x + 32, 160, x + 16, 230, 3, Ink);
            if (s.Fine) Box(c, x - 46, 155, 92, 34, s.Stripe.Shade(0.6f)); // a cloth on it
            Box(c, x - 48, 152, 96, 9, s.Shabby ? Wood.Shade(0.7f) : Steel);
            Box(c, x - 36, 143, 24, 11, Wood); c.FillRect(x - 32, 145, 16, 5, Paper); c.FillRect(x - 27, 141, 6, 4, Steel);
            Box(c, x + 2, 140, 22, 14, s.Fine ? Iron : Rgba.Hex(0x3A6A50));
            Box(c, x + 30, 142, 10, 12, Red); c.FillRect(x + 39, 145, 4, 6, Ink);
        }

        static void RingDoors(PixelCanvas c, int x, Style s)
        {
            Box(c, x - 4, 4, 96, Floor - 4, Rgba.Hex(0x2E2A34));
            var paint = s.Shabby ? Rgba.Hex(0x6E3E38) : Rgba.Hex(0x8C2C32);
            foreach (int dx in new[] { 2, 44 })
            {
                Box(c, x + dx, 24, 42, Floor - 24, paint);
                Oval(c, x + dx + 21, 60, 9, 11, Rgba.Hex(0x3A3450));
                c.FillRect(x + dx + 8, 104, 26, 7, Steel); // push bar
                Box(c, x + dx + 2, 172, 38, 18, Steel.Shade(0.7f));
            }
            Sign(c, x + 44, 8, "TO THE RING", Lamp, Ink);
            c.FillEllipse(x + 44, 15, 50, 18, new Rgba(255, 233, 168, 24), true);
            c.FillRect(x + 43, 26, 2, Floor - 28, Lamp.WithAlpha(190), true); // the arena lights through the gap
            Poly(c, new Rgba(255, 233, 168, 40), x + 40, Floor + 2, x + 48, Floor + 2, x + 66, 250, x + 16, 250);
        }
    }
}
