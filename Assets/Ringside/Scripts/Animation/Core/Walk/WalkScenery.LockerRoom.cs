using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    public static partial class WalkScenery
    {
        /// <summary>Painted block, your own locker, the bench, rows of steel lockers, the TV, the physio's table, the
        /// calendar, the office door and the way out to the ring.</summary>
        static void LockerRoom(PixelCanvas c, WalkRoom room, Style s, WalkKeepsakes own)
        {
            var rng = new Random(23);
            int gym = 0, locker = 0, bench = 0, tv = 0, physio = 0, calendar = 0, office = 0;
            foreach (var p in room.Spots)
                switch (p.Kind)
                {
                    case WalkSpotKind.Door: if (p.To == WalkPlace.Office) office = p.X; else gym = p.X; break;
                    case WalkSpotKind.Locker: locker = p.X; break;
                    case WalkSpotKind.Bench: bench = p.X; break;
                    case WalkSpotKind.Tv: tv = p.X; break;
                    case WalkSpotKind.Physio: physio = p.X; break;
                    case WalkSpotKind.Calendar: calendar = p.X; break;
                }
            int[] stand = room.Standing;

            if (s.Home) { BasementWall(c, rng); BasementFloor(c, bench); }
            else { BlockWall(c, s.Wall(Rgba.Hex(0x7A8A80)), s, rng); TileFloor(c, s); }
            Ambient(c);
            if (s.Shabby && !s.Home)
                foreach (var (x, y) in new[] { (136, 9), (408, 40), (940, 66), (1345, 9) }) Crack(c, rng, x, y, 8);

            // ---- the bench corner: a rail of hooks over the seat
            Box(c, bench - 76, 40, 150, 8, Wood.Shade(0.7f));
            for (int x = bench - 64; x < bench + 66; x += 24) { c.FillRect(x, 48, 3, 7, Ink); c.FillRect(x, 54, 7, 3, Ink); }
            Jacket(c, bench - 66, 52, s.Fine ? s.Stripe.Shade(0.8f) : Rgba.Hex(0x6A3440));
            Towel(c, bench + 34, 54, 58, Paper);
            if (!s.Shabby) Box(c, bench - 30, 24, 40, 16, Blue); // a bag up on the rail

            // ---- the lockers, in two banks with the mirror between them
            int mirror = (stand[1] + stand[2]) / 2 - 25;
            if (s.Home)
            {
                Laundry(c, stand[0] - 32, mirror - 40);
                BoxShelves(c, mirror + 40, stand[2] + 118);
                if (!own.IceBath) Boiler(c, stand[2] + 156);
                CellarWindow(c, calendar - 104);
            }
            else
            {
                LockerBank(c, stand[0] - 32, mirror - 40, s, 3);
                LockerBank(c, mirror + 40, stand[2] + 128, s, 5);
            }
            BulbMirror(c, mirror, s);
            BootRack(c, mirror, s);
            OwnLocker(c, locker, s, own);
            if (own.IceBath) IceBath(c, stand[2] + 172);

            // ---- the TV and the physio's side (the physio stands right of the spot, so the table keeps left)
            WallTv(c, tv, s);
            Cabinet(c, physio - 76, 56);
            Chart(c, physio + 100, 62);
            PhysioTable(c, physio - 34, s);

            // ---- the calendar, the office and the way out
            WallCalendar(c, calendar, s);
            OfficeDoor(c, office, s);
            RingDoors(c, c.Width - 112, s);

            Doorway(c, gym, "GYM", Rgba.Hex(0x3E5A66), s);
            Bench(c, bench, s);

            // ---- the lights, kept clear of the TV and the calendar
            c.FillRect(0, 9, c.Width, 1, Ink);
            Tube(c, bench - 26, 10);
            Tube(c, stand[0] + 40, 8);
            Tube(c, stand[2] + 20, 10, s.Fine ? 0 : 9); // the one nobody has fixed
            if (s.Shabby) Pendant(c, physio - 26, 14, s); else Tube(c, physio - 40, 10);
            Tube(c, calendar - 98, 10);
            if (s.Fine) { Tube(c, stand[1] - 22, 8); Tube(c, gym + 46, 10); }
        }

        /// <summary>The player's own: wider, painted red, stood open with a photo taped inside the door.</summary>
        static void OwnLocker(PixelCanvas c, int x, Style s, WalkKeepsakes own)
        {
            const int Half = 33, Top = 20, Bottom = 200;
            var paint = s.Shabby ? Rgba.Hex(0x8A4038) : s.Fine ? Rgba.Hex(0xB8323C) : Rgba.Hex(0x9C343A);
            var gold = Rgba.Hex(0xD8A830);
            Shadow(c, x - 8, Bottom + 1, Half + 34, 5);
            Box(c, x - Half - 3, Top - 7, 2 * Half + 6, 10, paint.Lighten(0.1f));
            Box(c, x - Half, Top, 2 * Half, Bottom - Top, paint);
            var inside = Rgba.Hex(0x2C2434);
            c.FillRect(x - Half + 6, 42, 2 * Half - 12, Bottom - 48, Ink);
            c.FillRect(x - Half + 8, 44, 2 * Half - 16, Bottom - 52, inside);
            c.FillEllipse(x, 50, Half - 8, 20, new Rgba(255, 226, 150, 34), true);
            // the name plate
            Box(c, x - 22, 24, 44, 14, gold);
            Poly(c, Ink, x - 14, 27, x - 12, 30, x - 9, 30, x - 11, 32, x - 10, 35, x - 14, 33, x - 18, 35, x - 17, 32, x - 19, 30, x - 16, 30);
            c.FillRect(x - 5, 29, 22, 2, Ink); c.FillRect(x - 5, 33, 15, 2, Ink);
            // shelf, a folded towel and a tin on it; the ring jacket below
            c.FillRect(x - Half + 8, 68, 2 * Half - 16, 4, paint.Shade(0.8f));
            Box(c, x - 20, 56, 24, 13, Paper); c.FillRect(x - 18, 62, 20, 2, Red);
            Box(c, x + 8, 54, 13, 15, gold.Shade(0.8f));
            if (own.Entrance) Robe(c, x - 18, 76); else Jacket(c, x - 18, 76, s.Stripe.Shade(s.Shabby ? 0.65f : 0.95f));
            Towel(c, x + 13, 76, 50, Paper.Shade(0.9f));
            // the belts of a champion
            if (own.Champion) LockerBelt(c, x, own.TagChampion ? 141 : 147, s, Rgba.Hex(0x1C1826));
            if (own.TagChampion) LockerBelt(c, x, own.Champion ? 158 : 147, s, Rgba.Hex(0x7E2A34));
            // the red boots on their own step
            c.FillRect(x - Half + 8, Bottom - 9, 2 * Half - 16, 3, paint.Shade(0.8f));
            Boots(c, x - 15, Bottom - 9, Rgba.Hex(0xE03038));
            // the door, swung right out, with the photo
            int d = x - Half;
            Poly(c, Ink, d - 34, Top - 4, d + 2, Top, d + 2, Bottom, d - 34, Bottom + 8);
            Poly(c, paint.Lighten(0.14f), d - 32, Top - 1, d, Top + 2, d, Bottom - 2, d - 32, Bottom + 5);
            for (int y = Top + 14; y < Top + 34; y += 6) c.FillRect(d - 26, y, 20, 2, paint.Shade(0.6f));
            Box(c, d - 29, 80, 26, 32, Paper);
            c.FillRect(d - 26, 83, 20, 21, Rgba.Hex(0x6AA8D8)); c.FillRect(d - 26, 98, 20, 6, Rgba.Hex(0x4A8A58));
            Oval(c, d - 20, 92, 2.5f, 3, Rgba.Hex(0xE0A882)); c.FillRect(d - 23, 97, 7, 7, Red);
            Oval(c, d - 11, 94, 2, 2.5f, Rgba.Hex(0xE0A882)); c.FillRect(d - 13, 98, 5, 6, Ink);
            c.FillRect(d - 21, 77, 10, 6, new Rgba(196, 176, 120, 230), true);
            if (s.Shabby) { c.Line(d - 26, 150, d - 10, 166, paint.Shade(0.6f)); c.Line(x + 26, 110, x + 30, 140, paint.Shade(0.6f)); }
            // what the career has added to the door: a ticket from the first night, a page from the paper, one more picture
            if (own.Pictures >= 1) { Box(c, d - 27, 60, 21, 13, Rgba.Hex(0xD8A050)); c.FillRect(d - 23, 64, 13, 2, Ink); c.FillRect(d - 23, 68, 8, 1, Ink); }
            if (own.Pictures >= 2)
            {
                Box(c, d - 28, 117, 24, 30, Paper.Shade(0.9f));
                c.FillRect(d - 25, 120, 18, 3, Ink); c.FillRect(d - 25, 126, 9, 10, Rgba.Hex(0x6A6670));
                foreach (int ly in new[] { 126, 129, 132, 135, 139, 142 }) c.FillRect(ly < 137 ? d - 14 : d - 25, ly, ly < 137 ? 7 : 18, 1, Rgba.Hex(0x6A6670));
            }
            if (own.Pictures >= 3)
            {
                Box(c, d - 29, 152, 26, 24, Paper); c.FillRect(d - 26, 155, 20, 16, Rgba.Hex(0x3A2E52)); // both arms up under the lights
                Oval(c, d - 16, 162, 2, 2, Rgba.Hex(0xE0A882)); c.FillRect(d - 18, 165, 5, 6, Red);
                c.Line(d - 18, 166, d - 22, 158, Rgba.Hex(0xE0A882)); c.Line(d - 14, 166, d - 10, 158, Rgba.Hex(0xE0A882));
            }
            if (own.Injured) Crutches(c, x + Half + 5, Bottom + 6);
        }

        /// <summary>A belt over a hook in the narrow locker: the plate in front, both ends hanging.</summary>
        static void LockerBelt(PixelCanvas c, int x, int y, Style s, Rgba strap)
        {
            var gold = s.Home ? Rgba.Hex(0xB8B4A8) : Rgba.Hex(0xF0C040);
            Poly(c, Ink, x - 24, y + 7, x - 24, y - 5, x - 8, y - 8, x + 8, y - 8, x + 24, y - 5, x + 24, y + 7, x + 8, y + 8, x - 8, y + 8);
            Poly(c, strap, x - 22, y + 5, x - 22, y - 3, x - 8, y - 6, x + 8, y - 6, x + 22, y - 3, x + 22, y + 5, x + 8, y + 6, x - 8, y + 6);
            foreach (int dx in new[] { -17, 17 }) Oval(c, x + dx, y + 1, 2, 3, gold.Shade(0.85f));
            Oval(c, x, y, 10, 8, gold);
            c.FillEllipse(x, y, 5, 4, gold.Shade(0.7f)); c.FillEllipse(x, y, 2, 2, Red);
            c.FillRect(x - 6, y - 6, 5, 2, gold.Lighten(0.5f));
            c.FillEllipse(x, y, 26, 16, new Rgba(255, 226, 150, 26), true);
        }

        /// <summary>A pair of crutches leant on the end of the locker.</summary>
        static void Crutches(PixelCanvas c, int x, int foot)
        {
            foreach (var (dx, lean) in new[] { (7, 0), (0, -3) })
            {
                int px = x + dx, top = foot - 106;
                Thick(c, px + lean - 3, top + 4, px, foot - 34, 4, Ink); Thick(c, px + lean + 5, top + 4, px + 2, foot - 34, 4, Ink);
                c.Line(px + lean - 2, top + 4, px + 1, foot - 34, Wood.Lighten(0.2f)); c.Line(px + lean + 6, top + 4, px + 3, foot - 34, Wood.Lighten(0.2f));
                Box(c, px + lean - 6, top, 16, 7, Paper); // the pad
                Box(c, px + lean - 3, top + 38, 11, 5, Paper);
                Box(c, px - 1, foot - 36, 6, 36, Wood); c.FillRect(px - 1, foot - 4, 6, 5, Ink);
            }
        }

        /// <summary>A fat old television on a wall shelf, up out of everybody's way, with the wrestling on.</summary>
        static void WallTv(PixelCanvas c, int x, Style s)
        {
            var shell = s.Shabby ? Rgba.Hex(0x5A4A48) : s.Fine ? Rgba.Hex(0x4A4C5E) : Rgba.Hex(0x3E3C4A);
            c.FillEllipse(x, 34, 56, 36, new Rgba(120, 190, 255, 24), true);
            // the bracket
            foreach (int f in new[] { -1, 1 })
            {
                Thick(c, x + f * 28, 62, x + f * 8, 80, 3, Ink);
                c.FillRect(x + f * 8 - 2, 62, 4, 22, Ink);
            }
            Box(c, x - 40, 58, 80, 7, Iron.Lighten(0.2f));
            // the set, with its aerial
            Thick(c, x - 4, 12, x - 20, 1, 2, Ink); Thick(c, x + 2, 12, x + 16, 1, 2, Ink);
            Box(c, x - 36, 9, 72, 50, shell);
            c.FillRect(x - 31, 14, 49, 39, Ink);
            Screen(c, x - 29, 16, 45, 35, 1);
            Poly(c, new Rgba(235, 250, 255, 46), x - 25, 17, x - 14, 17, x - 28, 38, x - 28, 26);
            if (s.Shabby) for (int y = 20; y < 50; y += 7) c.FillRect(x - 29, y, 45, 1, new Rgba(220, 220, 230, 70), true);
            Oval(c, x + 26, 21, 4, 4, Steel); Oval(c, x + 26, 33, 4, 4, Steel);
            for (int y = 42; y < 53; y += 4) c.FillRect(x + 21, y, 11, 2, Ink);
        }

        /// <summary>A wall calendar: a month of days with the gone ones crossed off and one ringed.</summary>
        static void WallCalendar(PixelCanvas c, int x, Style s)
        {
            const int W = 74, Top = 9;
            int l = x - W / 2;
            Box(c, l, Top, W, 50, s.Shabby ? Paper.Shade(0.92f) : Paper.Lighten(0.2f));
            c.FillRect(l + 2, Top + 2, W - 4, 10, Red);
            c.FillRect(x - 14, Top + 5, 28, 3, Paper);
            foreach (int rx in new[] { l + 10, l + W - 14 }) { c.FillRect(rx, Top - 4, 4, 9, Ink); c.FillRect(rx + 1, Top - 3, 2, 6, Steel); }
            for (int i = 0; i < 28; i++)
            {
                int dx = l + 3 + i % 7 * 10, dy = Top + 14 + i / 7 * 9;
                c.FillRect(dx, dy, 9, 8, Ink.WithAlpha(46), true);
                c.FillRect(dx + 1, dy + 1, 7, 6, Paper.Lighten(0.25f));
                if (i < 17) { c.Line(dx + 1, dy + 1, dx + 7, dy + 6, Red); c.Line(dx + 7, dy + 1, dx + 1, dy + 6, Red); }
                else c.FillRect(dx + 3, dy + 3, 3, 2, Iron);
            }
            int bx = l + 3 + 5 * 10, by = Top + 14 + 2 * 9; // the next show, ringed
            foreach (var (rx, ry, rw, rh) in new[] { (bx - 1, by - 1, 11, 2), (bx - 1, by + 7, 11, 2), (bx - 1, by - 1, 2, 10), (bx + 8, by - 1, 2, 10) })
                c.FillRect(rx, ry, rw, rh, Blue);
        }

        /// <summary>The promoter's door: frosted glass with a light on behind it, and the word over it.</summary>
        static void OfficeDoor(PixelCanvas c, int x, Style s)
        {
            var wood = s.Shabby ? Rgba.Hex(0x5E5048) : s.Fine ? Rgba.Hex(0x6E2E30) : Rgba.Hex(0x4A3A52);
            Box(c, x - 40, 2, 80, Floor - 2, Rgba.Hex(0x2E2A34));
            Box(c, x - 34, 8, 68, Floor - 8, wood);
            Sign(c, x, 24, "OFFICE", s.Fine ? Rgba.Hex(0xE8C860) : Paper, Ink);
            var glass = Rgba.Hex(0xE4D8A8);
            Box(c, x - 24, 46, 48, 70, glass);
            for (int y = 50; y < 112; y += 6)
                for (int gx = x - 20 + (y / 6 & 1) * 3; gx < x + 20; gx += 6) c.FillRect(gx, y, 2, 2, glass.Lighten(0.45f));
            c.FillEllipse(x + 4, 94, 13, 20, new Rgba(120, 96, 80, 70), true); // somebody's chair, through the glass
            if (s.Shabby) { c.Line(x - 20, 60, x + 2, 84, Ink.WithAlpha(150), true); c.Line(x + 2, 84, x - 4, 104, Ink.WithAlpha(150), true); }
            Box(c, x + 19, 120, 11, 8, Rgba.Hex(0xD8B048));
            c.FillRect(x - 24, 130, 48, 44, wood.Shade(0.82f)); c.FillRect(x - 24, 172, 48, 2, wood.Lighten(0.14f));
            Box(c, x - 32, 178, 64, 12, Steel.Shade(0.7f));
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
            foreach (var (x, y, w) in new[] { (128, 112, 22), (392, 152, 26), (936, 30, 28), (962, 150, 30), (1238, 140, 26), (1330, 108, 22) })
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
            if (s.Shabby) foreach (var (x, yy) in new[] { (152, 254), (576, 204), (960, 228), (1344, 254) }) Poly(c, Ink.WithAlpha(110), x, yy, x + 20, yy + 3, x + 6, yy + 9);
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
