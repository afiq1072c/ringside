using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    public static partial class WalkScenery
    {
        /// <summary>
        /// The promoter's office: the door back, the trophy case, posters and files, the desk under its window. A
        /// converted storeroom on the way up; green walls, red carpet and dark wood at the top.
        /// </summary>
        static void Office(PixelCanvas c, WalkRoom room, Style s, WalkKeepsakes own)
        {
            var rng = new Random(47);
            int door = 0, trophies = 0, promoter = 0;
            foreach (var p in room.Spots)
                switch (p.Kind)
                {
                    case WalkSpotKind.Door: door = p.X; break;
                    case WalkSpotKind.Trophies: trophies = p.X; break;
                    case WalkSpotKind.Promoter: promoter = p.X; break;
                }
            int desk = promoter + 164; // the promoter stands 90 right of the spot, the desk beyond them

            if (s.Shabby)
            {
                BlockWall(c, Rgba.Hex(0x66727A), s, rng);
                StoreroomFloor(c);
            }
            else
            {
                OfficeWall(c, s);
                Carpet(c, s);
            }
            Ambient(c);
            if (s.Shabby)
                foreach (var (x, y) in new[] { (168, 9), (452, 40), (668, 30) }) Crack(c, rng, x, y, 9);

            // ---- the wall
            OfficeWindow(c, desk, s);
            if (s.Shabby)
            {
                StoreShelf(c, promoter - 98, s);
                Mop(c, trophies - 100);
            }
            else
            {
                EventPoster(c, trophies - 114, 70, Rgba.Hex(0x7E2430), Rgba.Hex(0x243C7E), s);
                EventPoster(c, promoter - 96, 46, Rgba.Hex(0x4A2A6E), Rgba.Hex(0xB86A20), s);
                EventPoster(c, promoter - 52, 46, Rgba.Hex(0x1E5A58), Rgba.Hex(0x8C2C32), s);
            }

            // ---- what stands on the floor
            TrophyCase(c, trophies, s, own);
            FilingCabinet(c, promoter - 92, s);
            DeskAndChair(c, desk, s);
            if (s.Fine) PotPlant(c, desk + 62);
            Doorway(c, door, "LOCKER ROOM", Rgba.Hex(0x3E5A66), s);

            // ---- the lights
            if (s.Shabby) { c.FillRect(0, 7, c.Width, 3, Ink); c.FillRect(0, 8, c.Width, 1, Steel.Shade(0.6f)); Pendant(c, promoter - 6, 22, s); Pendant(c, door + 86, 14, s); }
            else { Pendant(c, door + 86, 14, s); Pendant(c, promoter + 36, 14, s); }
        }

        static void OfficeWall(PixelCanvas c, Style s)
        {
            var wall = s.Fine ? Rgba.Hex(0x2F6450) : Rgba.Hex(0x45647C);
            c.FillRect(0, 0, c.Width, Floor, wall);
            for (int x = 10; x < c.Width; x += 26) c.FillRect(x, 0, 9, 138, wall.Lighten(0.035f)); // paper in stripes
            var panel = s.Fine ? Rgba.Hex(0x5E2C2A) : wall.Shade(0.7f);
            c.FillRect(0, 138, c.Width, Floor - 138, panel);
            c.FillRect(0, 136, c.Width, 2, Ink); c.FillRect(0, 138, c.Width, 4, panel.Lighten(0.2f));
            for (int x = 6; x < c.Width; x += 46)
            {
                c.FillRect(x, 148, 36, 34, panel.Shade(0.8f));
                c.FillRect(x + 2, 150, 34, 32, panel);
                c.FillRect(x + 2, 180, 34, 2, panel.Lighten(0.16f));
            }
            var rail = s.Fine ? Rgba.Hex(0xC8A040) : s.Stripe;
            c.FillRect(0, 131, c.Width, 4, rail); c.FillRect(0, 135, c.Width, 1, rail.Shade(0.6f));
            c.FillRect(0, 0, c.Width, 6, panel.Shade(0.8f)); c.FillRect(0, 6, c.Width, 2, Ink);
        }

        static void Carpet(PixelCanvas c, Style s)
        {
            var pile = s.Fine ? Rgba.Hex(0x7A2C38) : Rgba.Hex(0x4A4E66);
            c.FillRect(0, Floor, c.Width, H - Floor, pile);
            for (int y = Floor + 4; y < H; y += 4)
                for (int x = (y / 4 & 1) * 4; x < c.Width; x += 8) c.FillRect(x, y, 2, 1, pile.Shade(0.85f));
            var edge = s.Fine ? Rgba.Hex(0xC8A040) : pile.Lighten(0.16f);
            foreach (int y in new[] { 200, 260 }) { c.FillRect(0, y, c.Width, 2, edge); c.FillRect(0, y + 4, c.Width, 1, edge.Shade(0.75f)); }
        }

        static void StoreroomFloor(PixelCanvas c)
        {
            var floor = Rgba.Hex(0x57545C);
            c.FillRect(0, Floor, c.Width, H - Floor, floor);
            c.FillRect(0, 226, c.Width, H - 226, floor.Shade(0.92f));
            for (int x = 70; x < c.Width; x += 170) c.Line(x, Floor, x - 30, H, floor.Shade(0.75f));
            foreach (var (x, y) in new[] { (124, 240), (380, 208), (500, 256) }) c.FillEllipse(x, y, 24, 5, floor.Shade(0.82f));
        }

        /// <summary>The window behind the desk: the town outside, and a blind.</summary>
        static void OfficeWindow(PixelCanvas c, int x, Style s)
        {
            int w = s.Shabby ? 60 : s.Fine ? 104 : 88, top = s.Shabby ? 38 : 26, high = s.Shabby ? 56 : 96, l = x - w / 2;
            Box(c, l - 6, top - 6, w + 12, high + 12, s.Fine ? Rgba.Hex(0x6E3A30) : Rgba.Hex(0x4A3C40));
            c.FillRect(l, top, w, high, Ink);
            var sky = s.Fine ? Rgba.Hex(0x1E2858) : s.Shabby ? Rgba.Hex(0xB8B0A0) : Rgba.Hex(0xE08858);
            c.FillRect(l + 2, top + 2, w - 4, high - 4, sky);
            if (!s.Shabby)
            {
                var roofs = s.Fine ? Rgba.Hex(0x10142C) : Rgba.Hex(0x4A2C4E);
                for (int bx = l + 4, i = 0; bx < l + w - 8; bx += 15, i++)
                {
                    int bh = 18 + i * 23 % 34;
                    c.FillRect(bx, top + high - 2 - bh, Math.Min(13, l + w - 2 - bx), bh, roofs);
                    for (int wy = top + high - bh + 2; wy < top + high - 8; wy += 7)
                        if ((wy + i) % 3 != 0) c.FillRect(bx + 3 + (wy & 1) * 4, wy, 3, 3, Lamp);
                }
            }
            // the blind, half down; a slat or two gone in the storeroom
            var slat = s.Fine ? Rgba.Hex(0xE8E0C8) : Paper.Shade(0.85f);
            int down = s.Fine ? 30 : 38;
            for (int y = top + 2, i = 0; y < top + down; y += 6, i++)
            {
                if (s.Shabby && i == 4) { Thick(c, l + 2, y, l + w - 14, y + 12, 3, slat); continue; }
                c.FillRect(l + 2, y, w - 4, 4, slat); c.FillRect(l + 2, y + 3, w - 4, 1, slat.Shade(0.7f));
            }
            c.FillRect(x - 1, top + 2, 2, high - 4, Ink);
            c.FillRect(l - 10, top + high + 5, w + 20, 5, Ink); c.FillRect(l - 8, top + high + 6, w + 16, 2, Paper.Shade(0.75f));
            if (s.Fine) // curtains tied back
                foreach (int f in new[] { -1, 1 })
                {
                    int e = x + f * (w / 2 + 5);
                    Poly(c, Ink, e - 9, top - 9, e + 9, top - 9, e + 6, top + 56, e + 11, top + high + 4, e - 11, top + high + 4, e - 6, top + 56);
                    Poly(c, Rgba.Hex(0x8C2C32), e - 7, top - 7, e + 7, top - 7, e + 4, top + 56, e + 9, top + high + 2, e - 9, top + high + 2, e - 4, top + 56);
                    c.FillRect(e - 6, top + 54, 12, 4, Rgba.Hex(0xE8C860));
                }
        }

        /// <summary>A framed show poster: two figures squared up and bars where the words would be.</summary>
        static void EventPoster(PixelCanvas c, int x, int y, Rgba left, Rgba right, Style s)
        {
            Box(c, x, y, 40, 58, s.Fine ? Rgba.Hex(0xC8A040) : Iron);
            c.FillRect(x + 4, y + 4, 32, 50, Ink);
            c.FillRect(x + 5, y + 5, 15, 34, left); c.FillRect(x + 20, y + 5, 15, 34, right);
            foreach (int fx in new[] { x + 12, x + 28 })
            {
                Poly(c, Ink, fx - 7, y + 39, fx - 7, y + 27, fx - 3, y + 23, fx + 3, y + 23, fx + 7, y + 27, fx + 7, y + 39);
                Oval(c, fx, y + 18, 3, 4, Rgba.Hex(0xD8A078));
            }
            Poly(c, Rgba.Hex(0xF5C842), x + 21, y + 6, x + 17, y + 22, x + 20, y + 21, x + 17, y + 36, x + 24, y + 17, x + 21, y + 18, x + 25, y + 6);
            c.FillRect(x + 5, y + 40, 30, 13, Paper);
            c.FillRect(x + 8, y + 43, 24, 4, Ink); c.FillRect(x + 12, y + 49, 16, 2, Red);
        }

        /// <summary>A glass case, empty on the first day; it holds only what this wrestler has really won.</summary>
        static void TrophyCase(PixelCanvas c, int x, Style s, WalkKeepsakes own)
        {
            const int Half = 62, Top = 36, Bottom = 214;
            var frame = s.Shabby ? Rgba.Hex(0x6A5448) : s.Fine ? Rgba.Hex(0x7A3A2A) : Rgba.Hex(0x6E7286);
            var gold = Rgba.Hex(0xE8BC48); var silver = Rgba.Hex(0xC8CCD8);
            Shadow(c, x, Bottom + 2, Half + 10, 6);
            Box(c, x - Half - 5, Top - 8, 2 * Half + 10, 12, frame);
            Box(c, x - Half, Top, 2 * Half, Bottom - Top, frame);
            var back = s.Shabby ? Rgba.Hex(0x343440) : s.Fine ? Rgba.Hex(0x24305C) : Rgba.Hex(0x2A3450);
            c.FillRect(x - Half + 6, Top + 6, 2 * Half - 12, 136, Ink);
            c.FillRect(x - Half + 8, Top + 8, 2 * Half - 16, 132, back);
            if (!s.Shabby) c.FillEllipse(x, Top + 12, Half - 10, 14, new Rgba(255, 236, 170, 46), true);
            // the cupboard underneath
            foreach (int dx in new[] { -Half + 7, 3 }) { Box(c, x + dx, 182, Half - 10, 26, frame.Shade(0.85f)); c.FillRect(x + dx + (dx < 0 ? Half - 18 : 5), 192, 3, 7, gold); }
            const int Shelf1 = 82, Shelf2 = 130, Shelf3 = 174;
            foreach (int y in new[] { Shelf1, Shelf2, Shelf3 }) { c.FillRect(x - Half + 8, y, 2 * Half - 16, 5, Ink); c.FillRect(x - Half + 8, y + 1, 2 * Half - 16, 2, s.Shabby ? Wood.Shade(0.7f) : new Rgba(196, 232, 244, 255)); }

            if (own.SecondBelt > 0) { ShownBelt(c, x, Shelf1 - 29, own.SecondBelt, own.SecondIsTag); ShownBelt(c, x, Shelf1 - 11, own.Belt, own.BeltIsTag); }
            else if (own.Belt > 0) ShownBelt(c, x, Shelf1 - 16, own.Belt, own.BeltIsTag);
            var cups = new[] { (0, 38, gold), (-38, 28, silver), (38, 32, gold), (-19, 22, silver), (20, 24, gold) };
            for (int i = Math.Min(own.Cups, cups.Length) - 1; i >= 0; i--) Cup(c, x + cups[i].Item1, Shelf2, cups[i].Item2, cups[i].Item3);
            if (own.HundredMatches) Medal(c, x - 38, Shelf3);
            if (own.FiveStars) StarPlaque(c, x, Shelf3);
            if (own.OldFriend) FramedPicture(c, x + 38, Shelf3);
            if (own.EmptyCase) // dust, and cobwebs in the corners
            {
                for (int i = 1; i <= 3; i++) c.Line(x + Half - 9, Top + 8 + i * 7, x + Half - 9 - i * 7, Top + 8, new Rgba(220, 220, 230, 90), true);
                foreach (int y in new[] { Shelf1, Shelf2, Shelf3 }) c.FillRect(x - 40, y - 1, 80, 1, new Rgba(220, 220, 230, 70), true);
                Box(c, x - 14, Shelf1 - 12, 28, 12, Paper.Shade(0.85f)); c.FillRect(x - 9, Shelf1 - 7, 18, 2, Ink); // a card waiting for something to stand by it
            }
            // the glass
            var shine = new Rgba(235, 250, 255, 30);
            Poly(c, shine, x - 44, Top + 8, x - 26, Top + 8, x - Half + 8, 112, x - Half + 8, 74);
            Poly(c, shine, x + 34, Top + 8, x + 40, Top + 8, x - 6, 176, x - 12, 176);
            c.FillRect(x - 1, Top + 6, 2, 136, frame.Lighten(0.2f));
            if (s.Shabby) { c.Line(x + 20, Top + 8, x + 32, 76, Paper); c.Line(x + 32, 76, x + 52, 96, Paper); }
        }

        /// <summary>A two-handled cup standing on a shelf at <paramref name="y"/>.</summary>
        static void Cup(PixelCanvas c, int x, int y, int h, Rgba col)
        {
            int w = h / 3 + 2, top = y - h, bowl = h / 2;
            foreach (int f in new[] { -1, 1 })
            {
                Thick(c, x + f * (w + 4), top + 3, x + f * (w + 4), top + bowl - 4, 2, col.Shade(0.8f));
                c.FillRect(x + Math.Min(f * w, f * (w + 5)), top + 2, 6, 2, col.Shade(0.8f));
                c.FillRect(x + Math.Min(f * (w - 3), f * (w + 5)), top + bowl - 4, 9, 2, col.Shade(0.8f));
            }
            Poly(c, Ink, x - w - 2, top - 2, x + w + 2, top - 2, x + 4, top + bowl + 2, x - 4, top + bowl + 2);
            Poly(c, col, x - w, top, x + w, top, x + 3, top + bowl, x - 3, top + bowl);
            c.FillRect(x - w + 3, top + 2, 3, bowl - 6, col.Lighten(0.45f));
            c.FillRect(x - 2, top + bowl, 4, h - bowl - 5, col.Shade(0.7f));
            Box(c, x - w + 1, y - 6, 2 * w - 2, 7, col.Shade(0.6f));
        }

        static void Belt(PixelCanvas c, int x, int y, Rgba metal, Rgba strap)
        {
            Poly(c, Ink, x - 36, y - 5, x - 14, y - 8, x + 14, y - 8, x + 36, y - 5, x + 36, y + 8, x + 14, y + 11, x - 14, y + 11, x - 36, y + 8);
            Poly(c, strap, x - 34, y - 3, x - 14, y - 6, x + 14, y - 6, x + 34, y - 3, x + 34, y + 6, x + 14, y + 9, x - 14, y + 9, x - 34, y + 6);
            foreach (int dx in new[] { -23, 23 }) Oval(c, x + dx, y + 2, 4, 5, metal.Shade(0.85f));
            Oval(c, x, y + 1, 13, 11, metal);
            c.FillEllipse(x, y + 1, 7, 6, metal.Shade(0.7f));
            c.FillEllipse(x, y + 1, 3, 3, Red);
            c.FillRect(x - 8, y - 6, 6, 2, metal.Lighten(0.5f));
        }

        /// <summary>A belt as good as its company: tin from the yard, silver, then gold.</summary>
        static void ShownBelt(PixelCanvas c, int x, int y, int level, bool tag) => Belt(c, x, y,
            level <= 1 ? Tape.Lighten(0.12f) : level == 2 ? Rgba.Hex(0xC8CCD8) : Rgba.Hex(0xE8BC48),
            tag ? Rgba.Hex(0x8C2C32) : level <= 1 ? Rgba.Hex(0x5A3A30) : Rgba.Hex(0x1C1826));

        /// <summary>The five-star match: one gold star on a dark board.</summary>
        static void StarPlaque(PixelCanvas c, int x, int y)
        {
            Box(c, x - 15, y - 34, 30, 34, Rgba.Hex(0x5A2A34));
            var g = Rgba.Hex(0xF5C842);
            Poly(c, g, x, y - 31, x + 3, y - 22, x + 12, y - 22, x + 5, y - 16, x + 8, y - 7, x, y - 12, x - 8, y - 7, x - 5, y - 16, x - 12, y - 22, x - 3, y - 22);
            c.FillRect(x - 9, y - 5, 18, 2, Paper);
        }

        /// <summary>The wrestler who came before, in a silver frame.</summary>
        static void FramedPicture(PixelCanvas c, int x, int y)
        {
            Box(c, x - 14, y - 36, 28, 36, Rgba.Hex(0xB8BCC8));
            c.FillRect(x - 10, y - 32, 20, 28, Rgba.Hex(0x8A7A68));
            Oval(c, x, y - 22, 4, 5, Rgba.Hex(0xC8A88C)); Poly(c, Rgba.Hex(0x4A3E3A), x - 9, y - 4, x - 7, y - 13, x + 7, y - 13, x + 9, y - 4);
        }

        static void Medal(PixelCanvas c, int x, int y)
        {
            Box(c, x - 14, y - 30, 28, 30, Wood.Shade(0.6f));
            c.Line(x - 7, y - 26, x, y - 14, Blue.Lighten(0.3f)); c.Line(x + 7, y - 26, x, y - 14, Red);
            Oval(c, x, y - 11, 5, 5, Rgba.Hex(0xE8BC48));
        }

        static void FilingCabinet(PixelCanvas c, int x, Style s)
        {
            var steel = s.Shabby ? Rgba.Hex(0x5E6E62) : s.Fine ? Rgba.Hex(0x3A4450) : Rgba.Hex(0x8A8E9C);
            Shadow(c, x, 214, 30);
            Box(c, x - 22, 114, 44, 100, steel);
            for (int i = 0; i < 3; i++)
            {
                int y = 120 + i * 30;
                Box(c, x - 18, y, 36, 28, steel.Lighten(0.06f));
                c.FillRect(x - 7, y + 7, 14, 6, Paper); c.FillRect(x - 6, y + 18, 12, 3, Ink);
            }
            if (s.Shabby)
            {
                c.Line(x - 14, 196, x + 4, 204, steel.Shade(0.55f));
            }
            else
            {
                Box(c, x - 16, 107, 30, 8, Paper); c.FillRect(x - 14, 110, 26, 1, Iron);
                Box(c, x - 6, 100, 18, 8, Red.Shade(0.85f));
            }
        }

        /// <summary>The promoter's chair, desk, lamp, telephone and paperwork.</summary>
        static void DeskAndChair(PixelCanvas c, int x, Style s)
        {
            Shadow(c, x, 232, 60, 7);
            var leather = s.Fine ? Rgba.Hex(0x3A2430) : Rgba.Hex(0x34323E);
            if (s.Shabby) { foreach (int px in new[] { x + 8, x + 27 }) Box(c, px, 134, 5, 34, Steel.Shade(0.65f)); Box(c, x + 6, 124, 28, 18, Steel.Shade(0.75f)); }
            else
            {
                Box(c, x + 2, s.Fine ? 106 : 118, 36, s.Fine ? 62 : 50, leather);
                if (s.Fine) for (int by = 116; by < 150; by += 12) for (int bx = x + 10; bx < x + 34; bx += 9) c.FillRect(bx, by, 2, 2, Rgba.Hex(0xC8A040));
            }
            var wood = s.Shabby ? Wood.Shade(0.72f) : s.Fine ? Rgba.Hex(0x7A3A2A) : Wood.Shade(0.85f);
            if (s.Shabby)
            {
                // a folding table with a crate under it
                Thick(c, x - 38, 168, x - 22, 230, 3, Ink); Thick(c, x - 22, 168, x - 38, 230, 3, Ink);
                Thick(c, x + 20, 168, x + 36, 230, 3, Ink); Thick(c, x + 36, 168, x + 20, 230, 3, Ink);
                Box(c, x - 14, 204, 30, 26, Rgba.Hex(0x9A7A4A)); c.FillRect(x - 10, 214, 22, 2, Ink);
                Box(c, x - 50, 159, 100, 10, wood);
            }
            else
            {
                Box(c, x - 46, 166, 92, 64, wood);
                foreach (int dx in new[] { -40, 14 })
                    for (int y = 172; y < 224; y += 18) { c.FillRect(x + dx, y, 26, 14, wood.Shade(0.8f)); c.FillRect(x + dx + 8, y + 4, 10, 3, s.Fine ? Rgba.Hex(0xE8C860) : Steel); }
                c.FillRect(x - 10, 174, 20, 48, wood.Shade(0.9f));
                Box(c, x - 52, 158, 104, 10, wood.Lighten(0.1f));
            }
            // lamp
            var shade = s.Shabby ? Iron.Lighten(0.2f) : s.Fine ? Rgba.Hex(0x2E8A62) : Red;
            Glow(c, x - 34, 146, 30, Lamp);
            Box(c, x - 42, 154, 16, 5, Rgba.Hex(0xC8A040));
            Thick(c, x - 35, 138, x - 35, 154, 3, Ink);
            Poly(c, Ink, x - 44, 130, x - 24, 130, x - 18, 145, x - 50, 145);
            Poly(c, shade, x - 42, 132, x - 26, 132, x - 21, 143, x - 47, 143);
            c.FillRect(x - 45, 143, 22, 2, Lamp);
            // telephone
            Box(c, x - 14, 148, 24, 11, s.Fine ? Rgba.Hex(0x8C2C32) : Iron);
            Box(c, x - 17, 143, 30, 7, s.Fine ? Rgba.Hex(0x8C2C32) : Iron);
            c.FillRect(x - 6, 152, 8, 4, Paper);
            // papers and a mug
            Box(c, x + 16, 151, 26, 8, Paper); c.FillRect(x + 19, 154, 18, 1, Iron);
            Poly(c, Paper.Shade(0.88f), x + 18, 149, x + 38, 147, x + 40, 151, x + 20, 152);
            Box(c, x + 42, 147, 9, 12, s.Fine ? Paper : Blue.Lighten(0.2f));
        }

        /// <summary>What was here before the desk: racking with taped-up cartons.</summary>
        static void StoreShelf(PixelCanvas c, int x, Style s)
        {
            var card = Rgba.Hex(0x9A7A4A);
            foreach (int px in new[] { x - 4, x + 76 }) Box(c, px, 24, 6, 84, Steel.Shade(0.6f));
            foreach (int y in new[] { 64, 102 }) Box(c, x - 8, y, 94, 7, Steel.Shade(0.75f));
            foreach (var (dx, y, w, h) in new[] { (2, 64, 30, 28), (36, 64, 34, 20), (6, 102, 24, 22), (32, 102, 40, 30) })
            {
                Box(c, x + dx, y - h, w, h, card);
                c.FillRect(x + dx + w / 2 - 3, y - h + 2, 6, h - 4, Paper.Shade(0.75f));
            }
        }

        static void Mop(PixelCanvas c, int x)
        {
            Shadow(c, x + 4, 216, 22);
            Thick(c, x - 6, 76, x + 2, 196, 3, Wood.Shade(0.8f));
            Box(c, x - 10, 192, 28, 24, Rgba.Hex(0xC8A830));
            c.FillRect(x - 8, 196, 24, 2, Ink);
            foreach (int dx in new[] { -6, 0, 6, 12 }) c.FillRect(x + dx, 184, 3, 10, Paper.Shade(0.8f));
        }

        static void PotPlant(PixelCanvas c, int x)
        {
            Shadow(c, x, 224, 18);
            var leaf = Rgba.Hex(0x3A9A50);
            foreach (var (dx, dy) in new[] { (-8, 172), (8, 166), (0, 150), (-6, 188), (7, 186) }) Oval(c, x + dx, dy, 8, 13, dy % 4 == 0 ? leaf : leaf.Shade(0.8f));
            Poly(c, Ink, x - 14, 196, x + 14, 196, x + 10, 224, x - 10, 224);
            Poly(c, Rgba.Hex(0xC8A040), x - 12, 198, x + 12, 198, x + 8, 222, x - 8, 222);
        }
    }
}
