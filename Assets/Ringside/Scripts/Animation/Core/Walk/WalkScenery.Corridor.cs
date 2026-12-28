using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    public static partial class WalkScenery
    {
        /// <summary>
        /// The walk to the ring: cinder block and pipes, flight cases and cables, the fight poster, the gorilla position
        /// with its monitors, and the black curtain with the arena's colours coming round it.
        /// </summary>
        static void Corridor(PixelCanvas c, WalkRoom room, Style s, WalkKeepsakes own)
        {
            var rng = new Random(31);
            int poster = 0, curtain = 0;
            foreach (var p in room.Spots)
                if (p.Kind == WalkSpotKind.Poster) poster = p.X;
                else if (p.Kind == WalkSpotKind.Curtain) curtain = p.X;

            CinderWall(c, s, rng);
            ConcreteFloor(c, s);
            Ambient(c);
            Pipes(c, curtain - 90, s);
            if (s.Shabby)
                foreach (var (x, y) in new[] { (150, 48), (420, 48), (668, 48), (965, 90) }) Crack(c, rng, x, y, 10);

            SideDoor(c, room.EntryX - 24, s);
            FlightCase(c, 168, 140, 60, 72); FlightCase(c, 180, 100, 46, 40);
            FightPoster(c, poster, s);
            FuseBox(c, poster + 96, 76);
            Extinguisher(c, poster + 140);
            NoticeBoard(c, 544, 66, s);
            Chair(c, 470, s); Chair(c, 586, s);
            Poster(c, 726, 80, Rgba.Hex(0x4A3A6A), s);
            Stencil(c, 652, 60); // clear of the prompts over the two who stand here
            FlightCase(c, 650, 154, 86, 58); FlightCase(c, 664, 104, 56, 50);
            LightStand(c, 764);
            RollerDoor(c, 786, s);
            FlightCase(c, 958, 164, 56, 48);
            Gorilla(c, curtain - 290, s);
            Curtain(c, curtain, s);
            Cables(c, curtain);

            foreach (int x in s.Fine ? new[] { 120, 370, 540, 720, 920, 1080 } : new[] { 120, 440, 760, 1040 })
                if (s.Shabby) Pendant(c, x + 26, 30, s); else Tube(c, x, 32);
            ArenaSpill(c, curtain, s);
            if (own.Entrance) EntranceLights(c, curtain);
        }

        static void CinderWall(PixelCanvas c, Style s, Random rng)
        {
            var wall = s.Wall(Rgba.Hex(0x686E7C));
            var mortar = wall.Shade(0.82f);
            c.FillRect(0, 0, c.Width, Floor, wall);
            for (int y = 0, row = 0; y < Floor; y += 19, row++)
            {
                for (int x = -(row % 2) * 22; x < c.Width; x += 44)
                {
                    int odd = rng.Next(10);
                    if (odd < 2) c.FillRect(x + 2, y + 2, 42, 17, odd == 0 ? wall.Shade(0.94f) : wall.Lighten(0.04f));
                    c.FillRect(x, y, 2, 19, mortar);
                }
                c.FillRect(0, y, c.Width, 2, mortar);
            }
            // a scuffed, darker foot to the wall, or the company's band
            c.FillRect(0, 152, c.Width, Floor - 152, wall.Shade(0.8f));
            c.FillRect(0, 152, c.Width, 2, mortar.Shade(0.8f));
            if (s.Fine) { c.FillRect(0, 140, c.Width, 9, s.Stripe); c.FillRect(0, 149, c.Width, 3, s.Stripe.Shade(0.6f)); }
            if (s.Shabby)
                foreach (var (x, y, w) in new[] { (206, 56, 30), (398, 160, 26), (566, 128, 24), (746, 40, 32), (1010, 140, 24) })
                    Peel(c, x, y, w, Rgba.Hex(0x8A8078));
        }

        static void ConcreteFloor(PixelCanvas c, Style s)
        {
            var floor = s.Shabby ? Rgba.Hex(0x4A444A) : s.Fine ? Rgba.Hex(0x4E5062) : Rgba.Hex(0x4A4854);
            c.FillRect(0, Floor, c.Width, H - Floor, floor);
            c.FillRect(0, 226, c.Width, H - 226, floor.Shade(0.92f));
            for (int x = 90; x < c.Width; x += 180) c.Line(x, Floor, x - 30, H, floor.Shade(0.75f));
            c.FillRect(0, 226, c.Width, 1, floor.Shade(0.75f));
            for (int x = 30; x < c.Width - 300; x += 74) c.FillRect(x, 258, 40, 4, Rgba.Hex(0xC8A830).Mix(floor, s.Shabby ? 0.55f : 0.2f)); // the walk line
            if (s.Shabby) foreach (var (x, y) in new[] { (130, 244), (470, 212), (840, 250) }) c.FillEllipse(x, y, 26, 5, floor.Shade(0.82f));
        }

        static void Pipes(PixelCanvas c, int end, Style s)
        {
            var pipe = s.Shabby ? Rgba.Hex(0x7A6258) : Rgba.Hex(0x8A8A98);
            foreach (var (y, h, col) in new[] { (9, 9, pipe), (22, 6, s.Fine ? s.Stripe : Rgba.Hex(0x8A4438)) })
            {
                c.FillRect(0, y, end, h + 2, Ink); c.FillRect(0, y + 1, end, h - 1, col);
                c.FillRect(0, y + 1, end, 2, col.Lighten(0.22f));
                for (int x = 56; x < end; x += 128) { c.FillRect(x, y - 2, 8, h + 6, Ink); c.FillRect(x + 2, y - 1, 4, h + 4, col.Shade(0.75f)); }
            }
            // a duct turning down the wall
            foreach (int x in new[] { 472, 1008 })
            {
                Box(c, x, 9, 14, 143, pipe.Shade(0.85f));
                for (int y = 40; y < 140; y += 44) Box(c, x - 2, y, 18, 7, pipe);
            }
        }

        static void SideDoor(PixelCanvas c, int x, Style s)
        {
            Box(c, x - 40, 34, 80, Floor - 34, Rgba.Hex(0x2E2A34));
            var paint = s.Shabby ? Rgba.Hex(0x5A5048) : Rgba.Hex(0x4E5E70);
            Box(c, x - 34, 40, 68, Floor - 40, paint);
            Box(c, x - 16, 58, 32, 26, Lamp.Shade(0.8f)); c.FillRect(x - 1, 60, 2, 22, Ink);
            c.FillRect(x + 20, 116, 9, 5, Steel);
            Box(c, x - 32, 176, 64, 14, Steel.Shade(0.65f));
        }

        static void FlightCase(PixelCanvas c, int x, int y, int w, int h)
        {
            Shadow(c, x + w / 2, y + h, w / 2 + 6, 4);
            var body = Rgba.Hex(0x302E3A); var metal = Rgba.Hex(0x8A8A9A);
            Box(c, x, y, w, h, body);
            c.FillRect(x + 2, y + 2, w - 4, 3, metal); c.FillRect(x + 2, y + h - 5, w - 4, 3, metal.Shade(0.7f));
            c.FillRect(x + 2, y + h / 3, w - 4, 2, metal.Shade(0.8f));
            foreach (int cx in new[] { x + 2, x + w - 9 }) { c.FillRect(cx, y + 2, 7, 7, metal); c.FillRect(cx, y + h - 9, 7, 7, metal); }
            Box(c, x + w / 2 - 6, y + h / 3 - 4, 12, 10, metal);
            c.FillRect(x + 12, y + h * 2 / 3 - 2, w / 3, 8, Paper.Shade(0.8f)); // a shipping label
        }

        /// <summary>Two fighters squared up, in flat colour: the night's poster, under its own lamp.</summary>
        static void FightPoster(PixelCanvas c, int x, Style s)
        {
            int l = x - 40;
            Glow(c, x, 46, 56, Lamp);
            Box(c, x - 18, 36, 36, 8, Iron);
            Box(c, l - 3, 46, 86, 104, Wood.Shade(0.55f));
            // each in their own corner's colour, split by a bolt
            c.FillRect(l, 49, 40, 75, Rgba.Hex(0x7E2430)); c.FillRect(x, 49, 40, 75, Rgba.Hex(0x243C7E));
            for (int i = 0; i < 4; i++)
            {
                Poly(c, new Rgba(255, 220, 180, 26), x, 112, l, 49 + i * 18, l, 58 + i * 18);
                Poly(c, new Rgba(190, 220, 255, 26), x, 112, l + 80, 49 + i * 18, l + 80, 58 + i * 18);
            }
            Fighter(c, l + 19, 1, Rgba.Hex(0xD8A078), Rgba.Hex(0x3A2414), Rgba.Hex(0xE04038));
            Fighter(c, l + 61, -1, Rgba.Hex(0x9A6242), Ink, Rgba.Hex(0x40A0E8));
            Poly(c, Rgba.Hex(0xF5C842), x + 3, 50, x - 5, 82, x + 1, 80, x - 4, 112, x + 7, 72, x + 1, 74, x + 8, 50);
            c.FillRect(l, 124, 80, 23, Paper);
            c.FillRect(l + 8, 129, 64, 6, Ink); c.FillRect(l + 18, 139, 44, 3, Red);
            foreach (int tx in new[] { l - 6, l + 74 }) c.FillRect(tx, 44, 12, 6, new Rgba(196, 176, 120, 230), true);
            if (s.Shabby) Poly(c, Rgba.Hex(0x8A8078), l + 80, 147, l + 62, 147, l + 80, 128);
        }

        /// <summary>Head and shoulders in profile with a fist up, facing <paramref name="f"/>.</summary>
        static void Fighter(PixelCanvas c, int x, int f, Rgba skin, Rgba hair, Rgba gear)
        {
            var shade = skin.Shade(0.72f);
            Poly(c, Ink, x - 19, 124, x - 19, 102, x - 11, 92, x + 11, 92, x + 19, 102, x + 14, 124);
            Poly(c, skin, x - 17, 124, x - 17, 103, x - 10, 94, x + 10, 94, x + 17, 103, x + 12, 124);
            Poly(c, shade, x - 17 * f, 124, x - 17 * f, 103, x - 10 * f, 94, x - 8 * f, 124);
            c.FillRect(x - 10, 116, 20, 8, gear);
            Box(c, x - 5, 84, 10, 12, shade); // neck
            Oval(c, x + f, 77, 8, 10, skin);
            c.FillRect(x + f * 9 - 1, 77, 3, 4, skin); // nose
            c.FillEllipse(x - f, 70, 9, 6, hair); c.FillRect(x - f * 8 - 2, 70, 5, 13, hair);
            c.FillRect(x + f * 4 - 1, 74, 4, 2, Ink); c.FillRect(x + f * 4 - 1, 83, 4, 2, Ink);
            Thick(c, x + 4 * f, 114, x + 15 * f, 103, 7, shade);
            Oval(c, x + 16 * f, 98, 5, 6, skin);
            c.FillRect(x + 16 * f - 3, 102, 7, 3, gear); // wrist tape
        }

        static void FuseBox(PixelCanvas c, int x, int y)
        {
            c.FillRect(x + 12, 28, 3, y - 28, Ink); c.FillRect(x + 22, 28, 3, y - 28, Ink);
            Box(c, x, y, 38, 46, Rgba.Hex(0x7A8078));
            Poly(c, Rgba.Hex(0xE8C83A), x + 19, y + 10, x + 28, y + 27, x + 10, y + 27);
            c.FillRect(x + 18, y + 16, 2, 6, Ink); c.FillRect(x + 18, y + 24, 2, 2, Ink);
            c.FillRect(x + 6, y + 34, 26, 2, Ink);
        }

        static void NoticeBoard(PixelCanvas c, int x, int y, Style s)
        {
            Box(c, x - 38, y, 76, 50, Wood.Shade(0.6f));
            c.FillRect(x - 33, y + 5, 66, 40, Rgba.Hex(0x8A6E4E));
            foreach (var (dx, dy, w, h) in new[] { (-28, 9, 18, 24), (-6, 7, 20, 16), (18, 12, 12, 28), (-4, 27, 16, 14) })
            {
                if (s.Shabby && dx == 18) continue;
                c.FillRect(x + dx, y + dy, w, h, Paper.Shade(0.92f));
                for (int ly = y + dy + 4; ly < y + dy + h - 2; ly += 4) c.FillRect(x + dx + 2, ly, w - 5, 1, Rgba.Hex(0x6E6A78));
                c.FillRect(x + dx + w / 2 - 1, y + dy, 3, 3, Red);
            }
        }

        static void Chair(PixelCanvas c, int x, Style s)
        {
            var steel = s.Shabby ? Rgba.Hex(0x6A5A58) : Steel.Shade(0.8f);
            Shadow(c, x, 214, 20);
            Thick(c, x - 13, 172, x + 11, 214, 3, Ink); Thick(c, x + 11, 172, x - 13, 214, 3, Ink);
            Box(c, x - 16, 132, 6, 42, steel); Box(c, x - 16, 134, 22, 20, steel);
            Box(c, x - 16, 169, 34, 8, steel);
        }

        /// <summary>The way, painted straight on the blocks.</summary>
        static void Stencil(PixelCanvas c, int cx, int y)
        {
            const string label = "TO THE RING >";
            int w = TextWidth(label);
            c.FillRect(cx - w / 2 - 6, y - 5, w + 12, 17, Rgba.Hex(0x2E2C3A));
            Text(c, cx - w / 2, y, label, Rgba.Hex(0xE8C83A));
        }

        static void Extinguisher(PixelCanvas c, int x)
        {
            Box(c, x - 8, 134, 16, 40, Red);
            c.FillRect(x - 5, 138, 3, 32, Red.Lighten(0.3f)); c.FillRect(x - 8, 148, 16, 9, Paper);
            Box(c, x - 5, 126, 10, 10, Iron); Thick(c, x + 4, 129, x + 11, 148, 2, Ink);
        }

        static void LightStand(PixelCanvas c, int x)
        {
            Thick(c, x, 58, x, 204, 3, Ink);
            Thick(c, x, 188, x - 16, 212, 3, Ink); Thick(c, x, 188, x + 16, 212, 3, Ink);
            Box(c, x - 14, 44, 28, 20, Iron); c.FillRect(x - 10, 60, 20, 3, Iron.Lighten(0.3f));
        }

        /// <summary>The loading shutter, half way along.</summary>
        static void RollerDoor(PixelCanvas c, int x, Style s)
        {
            Box(c, x, 36, 82, Floor - 36, Rgba.Hex(0x3A3844));
            var slat = s.Shabby ? Rgba.Hex(0x6E625C) : Rgba.Hex(0x767A88);
            for (int y = 44; y < Floor - 4; y += 10) { c.FillRect(x + 5, y, 72, 8, slat); c.FillRect(x + 5, y + 6, 72, 2, slat.Shade(0.7f)); }
            Box(c, x - 4, 34, 90, 12, slat.Shade(0.75f));
            c.FillRect(x + 34, Floor - 14, 14, 5, Ink);
            for (int i = 0; i < 6; i++) { Poly(c, Rgba.Hex(0xC8A830), x - 6, 62 + i * 22, x, 56 + i * 22, x, 66 + i * 22, x - 6, 72 + i * 22); }
        }

        /// <summary>The table just behind the curtain: monitors, headsets, a running order and a stool.</summary>
        static void Gorilla(PixelCanvas c, int x, Style s)
        {
            // black drape behind the desk
            Box(c, x - 26, 44, 172, Floor - 44, Rgba.Hex(0x221E2C));
            for (int fx = x - 16; fx < x + 140; fx += 18) { c.FillRect(fx, 48, 6, Floor - 50, Rgba.Hex(0x18141F)); c.FillRect(fx + 9, 48, 2, Floor - 50, Rgba.Hex(0x302A3C)); }
            Box(c, x - 30, 38, 180, 8, Steel.Shade(0.7f));
            Shadow(c, x + 60, 232, 86);
            foreach (int px in new[] { x - 6, x + 116 }) Box(c, px, 162, 8, 70, Iron.Lighten(0.15f));
            Box(c, x - 14, 186, 148, 6, Iron);
            // cloth front and table top
            Box(c, x - 16, 152, 152, 11, s.Shabby ? Wood.Shade(0.65f) : Iron.Lighten(0.25f));
            int screens = s.Shabby ? 2 : 3;
            for (int i = 0; i < screens; i++)
            {
                int mx = x - 8 + i * 46, my = i == 1 ? 108 : 116;
                if (i == 1 && !s.Shabby) { Box(c, mx + 3, my - 38, 36, 28, Iron); Screen(c, mx + 6, my - 35, 30, 22, 2); }
                Box(c, mx, my, 42, 32, Iron);
                Screen(c, mx + 3, my + 3, 36, 26, i);
                c.FillRect(mx + 18, my + 32, 6, 153 - my - 32, Ink);
                c.FillEllipse(mx + 21, my + 16, 34, 26, new Rgba(120, 190, 255, 18), true);
            }
            // headsets and the running order
            foreach (int hx in new[] { x + 6, x + 92 })
            {
                c.FillEllipse(hx + 8, 149, 10, 8, Ink); c.FillEllipse(hx + 8, 151, 6, 5, s.Shabby ? Wood.Shade(0.65f) : Iron.Lighten(0.25f));
                Box(c, hx - 4, 145, 8, 9, Red); Box(c, hx + 12, 145, 8, 9, Red);
            }
            Box(c, x + 48, 147, 26, 7, Paper);
            // stool
            Thick(c, x + 46, 202, x + 42, 236, 3, Ink); Thick(c, x + 66, 202, x + 70, 236, 3, Ink);
            Box(c, x + 40, 196, 34, 9, Rgba.Hex(0x8A3A30));
        }

        static void Screen(PixelCanvas c, int x, int y, int w, int h, int shot)
        {
            c.FillRect(x, y, w, h, Rgba.Hex(0x1C2C64));
            if (shot == 2) { for (int i = 0; i < 6; i++) c.FillRect(x + 3 + i * 4, y + h - 4 - (i * 7 % 13), 3, 2 + (i * 7 % 13), Rgba.Hex(0x7AE0FF)); return; }
            // a tiny ring seen from the hard camera
            Poly(c, Rgba.Hex(0xC8D8F0), x + 8, y + h - 12, x + w - 8, y + h - 12, x + w - 3, y + h - 4, x + 3, y + h - 4);
            c.FillRect(x + 4, y + h - 15, w - 8, 1, Red); c.FillRect(x + 4, y + h - 12, w - 8, 1, Red);
            foreach (var (dx, col) in new[] { (w / 2 - 6, Red), (w / 2 + 3, Rgba.Hex(0xE8B030)) }) { c.FillRect(x + dx, y + h - 17, 3, 9, col); c.FillRect(x + dx, y + h - 20, 3, 3, Rgba.Hex(0xE8B890)); }
            if (shot == 1) c.FillRect(x + 2, y + 2, 7, 3, Red);
        }

        /// <summary>Black drape to the roof, parted where the wrestler goes through.</summary>
        static void Curtain(PixelCanvas c, int x, Style s)
        {
            int from = x - 86, to = c.Width;
            var cloth = Rgba.Hex(0x1C1826);
            c.FillRect(from - 2, 0, to - from + 2, Floor + 8, Ink);
            c.FillRect(from, 0, to - from, Floor + 6, cloth);
            for (int fx = from + 4; fx < to; fx += 17)
            {
                c.FillRect(fx, 14, 6, Floor - 8, Rgba.Hex(0x110D18));
                c.FillRect(fx + 9, 14, 3, Floor - 8, Rgba.Hex(0x2E2840));
            }
            // the parting: light from the hall
            Poly(c, Rgba.Hex(0x5A2A78), x - 22, 14, x + 22, 14, x + 40, Floor + 6, x - 40, Floor + 6);
            Poly(c, Rgba.Hex(0xC84898), x - 13, 14, x + 13, 14, x + 28, Floor + 6, x - 28, Floor + 6);
            Poly(c, Rgba.Hex(0xFFD0A0), x - 4, 14, x + 4, 14, x + 13, Floor + 6, x - 13, Floor + 6);
            var far = new[] { Rgba.Hex(0x8A3A80), Rgba.Hex(0x5E2868), Rgba.Hex(0x3A1C48) };
            for (int row = 0; row < 3; row++) // the back rows, far off
            {
                int top = 160 + row * 11;
                c.FillRect(x - 25 - row * 3, top + 7, 50 + row * 6, row == 2 ? Floor + 6 - top - 7 : 6, far[row]);
                for (int hx = -22 - row * 3 + (row & 1) * 3; hx <= 21 + row * 3; hx += 7)
                    c.FillEllipse(x + hx, top + 5 + (hx & 3), 2.5f + row * 0.5f, 3 + row * 0.5f, far[row]);
            }
            foreach (var (lx, ly, col) in new[] { (-5, 44, 0x7AE0FF), (6, 66, 0xFFF2C0), (-2, 30, 0xFFF2C0) })
                { c.FillEllipse(x + lx, ly, 6, 6, Rgba.Hex(col).WithAlpha(80), true); c.FillRect(x + lx - 1, ly - 1, 3, 3, Rgba.Hex(col)); }
            // the two edges drawn back
            foreach (int f in new[] { -1, 1 })
            {
                Poly(c, Ink, x + f * 22, 12, x + f * 38, 12, x + f * 58, 130, x + f * 46, Floor + 6, x + f * 34, Floor + 6, x + f * 41, 132);
                Poly(c, cloth.Lighten(0.04f), x + f * 24, 12, x + f * 36, 12, x + f * 56, 130, x + f * 45, Floor + 4, x + f * 38, Floor + 4, x + f * 44, 130);
                c.Line(x + f * 23, 14, x + f * 42, 132, Rgba.Hex(0xE878B8));
                c.Line(x + f * 42, 132, x + f * 35, Floor + 4, Rgba.Hex(0xE878B8));
            }
            // pelmet and its rail
            Box(c, from - 6, 0, to - from + 6, 14, Iron);
            for (int lx = from + 6; lx < to; lx += 20) c.FillRect(lx, 9, 4, 3, s.Fine ? s.Stripe.Lighten(0.3f) : Lamp);
        }

        static void Cables(PixelCanvas c, int curtain)
        {
            var tape = Rgba.Hex(0x7E7A80);
            foreach (var (y, from, phase, col) in new[] { (206, 190, 0.0, Ink), (214, 560, 2.0, Rgba.Hex(0x3A2430)) })
            {
                int py = y;
                for (int x = from; x < curtain - 8; x += 8)
                {
                    int ny = y + (int)Math.Round(4 * Math.Sin(x / 57.0 + phase));
                    Thick(c, x, py, x + 8, ny, 3, col);
                    py = ny;
                }
                for (int x = from + 60; x < curtain - 30; x += 150)
                {
                    int ty = y + (int)Math.Round(4 * Math.Sin(x / 57.0 + phase));
                    c.FillRect(x, ty - 1, 7, 5, tape); c.FillRect(x, ty + 3, 7, 1, tape.Shade(0.7f));
                }
            }
        }

        /// <summary>The arena's colours coming under and round the curtain, stronger in steps over the last 350 px.</summary>
        static void ArenaSpill(PixelCanvas c, int x, Style s)
        {
            var pink = new Rgba(232, 72, 168, 18); var blue = new Rgba(64, 140, 255, 18); var gold = new Rgba(255, 200, 120, 20);
            // washes, each one shorter than the last so they pile up toward the light
            foreach (var (reach, col) in new[] { (350, blue), (260, pink), (170, blue), (100, pink) })
            {
                Poly(c, col, x - reach, Floor, c.Width, Floor, c.Width, H, x - reach - 40, H);
                Poly(c, col.WithAlpha(10), x - reach + 40, 14, x - 86, 14, x - 86, Floor, x - reach, Floor);
            }
            // beams fanning out of the parting
            Poly(c, pink.WithAlpha(34), x - 10, 30, x - 2, 30, x - 190, H, x - 260, H);
            Poly(c, blue.WithAlpha(34), x - 8, 60, x - 2, 66, x - 320, H, x - 372, H);
            Poly(c, blue.WithAlpha(30), x + 4, 40, x + 10, 40, x + 100, 250, x + 66, 262);
            Poly(c, gold.WithAlpha(46), x - 18, Floor + 6, x + 18, Floor + 6, x + 52, H, x - 62, H);
            Poly(c, gold.WithAlpha(70), x - 9, Floor + 6, x + 9, Floor + 6, x + 22, H, x - 30, H);
            if (s.Fine) Poly(c, gold.WithAlpha(22), x - 6, 20, x + 2, 20, x - 120, H, x - 160, H);
        }
    }
}
