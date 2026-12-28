using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    public static partial class WalkScenery
    {
        /// <summary>
        /// Backstage at the first company: somebody's back yard at dusk. Out of the kitchen door, along the siding with
        /// the poster taped to it, past the fence and the shed, to a bed sheet on the washing line with the ring's
        /// lamps behind it.
        /// </summary>
        static void Yard(PixelCanvas c, WalkRoom room, Style s, WalkKeepsakes own)
        {
            var rng = new Random(47);
            int poster = 0, sheet = 0;
            foreach (var p in room.Spots)
                if (p.Kind == WalkSpotKind.Poster) poster = p.X;
                else if (p.Kind == WalkSpotKind.Curtain) sheet = p.X;
            const int House = 432;

            Dusk(c, House, rng);
            YardFence(c, House, rng);
            Lawn(c, rng);
            Siding(c, House);
            KitchenDoor(c, room.EntryX - 24);
            KitchenWindow(c, 178, 52);
            FightPoster(c, poster, s);
            KitchenWindow(c, 386, 52);
            HoseReel(c, 386, 134);
            Cooler(c, 178);

            LawnChair(c, 482, Rgba.Hex(0x3C8A5C)); LawnChair(c, 566, Rgba.Hex(0x3C6CA8));
            Bin(c, 702, Rgba.Hex(0x4A5A50)); Bin(c, 738, Rgba.Hex(0x5A5462));
            Shed(c, 780);
            Sign(c, 706, 112, "RING >", Rgba.Hex(0xA8743E), Paper); // painted on a plank
            Bikes(c, 1000);
            SoundTable(c, sheet - 210);
            BedSheet(c, sheet);
            Bulbs(c, House - 8, sheet - 96, 22, 26); Bulbs(c, House - 8, sheet - 96, 44, 18);
            YardSpill(c, sheet);
            if (own.Entrance) EntranceLights(c, sheet);
        }

        static void Dusk(PixelCanvas c, int from, Random rng)
        {
            for (int y = 0; y < Floor; y++)
                c.FillRect(from, y, c.Width - from, 1, Rgba.Hex(0x262A54).Mix(Rgba.Hex(0xD87E54), Math.Min(1f, y / 6 * 6 / 118f)));
            for (int i = 0; i < 26; i++) c.Set(from + rng.Next(c.Width - from), rng.Next(40), Rgba.Hex(0xE8E0D0));
            // the neighbours' roofs, and trees between them
            foreach (var (x, y, w) in new[] { (560, 58, 150), (850, 50, 180), (1120, 62, 150) })
            {
                Poly(c, Rgba.Hex(0x241E36), x - 12, y + 26, x + w / 2, y - 8, x + w + 12, y + 26, x + w + 12, 130, x - 12, 130);
                foreach (int wx in new[] { x + 24, x + w - 44 }) { c.FillRect(wx, y + 32, 18, 14, Rgba.Hex(0xE8B060)); c.FillRect(wx + 8, y + 32, 2, 14, Rgba.Hex(0x241E36)); }
            }
            foreach (var (x, y, r) in new[] { (474, 66, 38), (516, 80, 26), (752, 70, 34), (1064, 74, 30), (1096, 62, 26), (1300, 60, 40) })
            {
                Oval(c, x, y, r, r * 0.8f, Rgba.Hex(0x223A38));
                c.FillEllipse(x - r / 4, y - r / 4, r / 2, r / 3, Rgba.Hex(0x305048));
            }
        }

        static void YardFence(PixelCanvas c, int from, Random rng)
        {
            const int Top = 92;
            for (int x = from; x < c.Width; x += 22)
            {
                var board = Rgba.Hex(0x7A5038).Mix(Rgba.Hex(0x5E3E30), rng.Next(5) * 0.12f);
                int top = Top + rng.Next(3);
                c.FillRect(x, top, 22, Floor - top, Ink);
                Poly(c, board, x + 1, top + 5, x + 5, top + 1, x + 16, top + 1, x + 20, top + 5, x + 20, Floor, x + 1, Floor);
                c.FillRect(x + 15, top + 4, 5, Floor - top - 4, board.Shade(0.78f));
                c.FillRect(x + 3, top + 4, 2, Floor - top - 4, board.Lighten(0.08f));
                foreach (int ny in new[] { 112, 166 }) c.FillRect(x + 9, ny, 2, 2, Ink);
                if (rng.Next(4) == 0) c.FillEllipse(x + 9, 130 + rng.Next(24), 3, 4, board.Shade(0.6f)); // a knot
            }
        }

        static void Lawn(PixelCanvas c, Random rng)
        {
            var grass = Rgba.Hex(0x34523A); var dirt = Rgba.Hex(0x5E4A38);
            c.FillRect(0, Floor, c.Width, H - Floor, grass);
            c.FillRect(0, Floor, c.Width, 6, grass.Shade(0.62f));
            // the path everybody has worn to the ring
            for (int x = 0; x < c.Width; x += 4)
            {
                int top = 226 + (int)Math.Round(3 * Math.Sin(x / 61.0)), bottom = 259 + (int)Math.Round(3 * Math.Sin(x / 47.0 + 2));
                c.FillRect(x, top - 2, 4, 2, dirt.Shade(0.7f)); c.FillRect(x, top, 4, bottom - top, dirt); c.FillRect(x, bottom, 4, 2, grass.Shade(0.7f));
            }
            for (int i = 0; i < c.Width * 2; i++)
            {
                int x = rng.Next(c.Width), y = Floor + 6 + rng.Next(H - Floor - 8);
                bool path = y > 222 && y < 262;
                if (path) { if (rng.Next(6) == 0) c.FillRect(x, y, 3, 1, rng.Next(2) == 0 ? dirt.Lighten(0.1f) : dirt.Shade(0.8f)); }
                else c.FillRect(x, y, 1, 2 + rng.Next(3), rng.Next(3) == 0 ? grass.Lighten(0.14f) : grass.Shade(0.78f));
            }
            for (int i = 0; i < 70; i++) // long grass under the fence and the wall
            {
                int x = rng.Next(c.Width), h = 4 + rng.Next(7);
                c.Line(x, Floor + 3, x + rng.Next(-2, 3), Floor + 3 - h, grass.Lighten(0.1f)); c.Line(x + 2, Floor + 3, x + 4, Floor + 5 - h, grass);
            }
        }

        static void Siding(PixelCanvas c, int to)
        {
            var wall = Rgba.Hex(0x8E94A0);
            c.FillRect(0, 0, to, Floor + 2, wall);
            for (int y = 0; y < Floor - 12; y += 12) { c.FillRect(0, y + 9, to, 3, wall.Shade(0.72f)); c.FillRect(0, y, to, 1, wall.Lighten(0.12f)); }
            c.FillRect(0, 0, to, 12, wall.Shade(0.55f)); // under the eaves
            Box(c, -4, Floor - 16, to + 4, 20, Rgba.Hex(0x6A6268)); // the footing
            Box(c, to - 12, -4, 14, Floor + 6, Paper.Shade(0.86f)); // corner board
            Box(c, to - 30, -4, 9, Floor + 2, Rgba.Hex(0xB8B4AC)); // downpipe
            foreach (int y in new[] { 40, 130 }) Box(c, to - 32, y, 13, 6, Rgba.Hex(0x9A968E));
        }

        static void KitchenDoor(PixelCanvas c, int x)
        {
            Glow(c, x + 50, 44, 40, Lamp);
            Box(c, x + 45, 34, 10, 16, Iron); c.FillRect(x + 47, 40, 6, 8, Lamp); // porch lamp
            Box(c, x - 40, 24, 80, Floor - 22, Paper.Shade(0.8f));
            Box(c, x - 34, 30, 68, Floor - 30, Rgba.Hex(0x2E5E58));
            Box(c, x - 26, 40, 52, 62, Rgba.Hex(0xFFD884)); // the kitchen light through the pane
            c.FillRect(x - 1, 42, 2, 58, Ink); c.FillRect(x - 24, 70, 48, 2, Ink);
            Poly(c, Rgba.Hex(0xD8584A), x - 24, 42, x - 4, 42, x - 24, 66); Poly(c, Rgba.Hex(0xD8584A), x + 24, 42, x + 4, 42, x + 24, 66); // curtains
            Box(c, x - 26, 112, 52, 56, Rgba.Hex(0x264E4A));
            Box(c, x + 22, 106, 8, 8, Lamp.Shade(0.8f));
            Box(c, x - 46, Floor - 6, 92, 14, Rgba.Hex(0x7A747C)); // the step
        }

        static void KitchenWindow(PixelCanvas c, int x, int y)
        {
            Box(c, x - 26, y - 4, 52, 54, Paper.Shade(0.86f));
            Box(c, x - 21, y, 42, 44, Rgba.Hex(0xFFD884));
            c.FillRect(x - 1, y + 2, 2, 40, Ink); c.FillRect(x - 19, y + 20, 38, 2, Ink);
            Poly(c, Rgba.Hex(0xE8E0D0), x - 19, y + 2, x - 6, y + 2, x - 19, y + 24); Poly(c, Rgba.Hex(0xE8E0D0), x + 19, y + 2, x + 6, y + 2, x + 19, y + 24);
            Box(c, x - 29, y + 47, 58, 7, Paper.Shade(0.72f));
        }

        static void HoseReel(PixelCanvas c, int x, int y)
        {
            var hose = Rgba.Hex(0x3E8A54);
            foreach (int r in new[] { 17, 12, 7 }) { c.FillEllipse(x, y, r + 2, r + 2, Ink); c.FillEllipse(x, y, r, r, hose); c.FillEllipse(x, y, r - 2, r - 2, hose.Shade(0.7f)); }
            Box(c, x - 4, y - 4, 8, 8, Steel);
            Thick(c, x + 15, y + 6, x + 19, Floor + 4, 3, hose); Thick(c, x + 19, Floor + 4, x + 58, Floor + 10, 3, hose.Shade(0.8f));
        }

        static void Cooler(PixelCanvas c, int x)
        {
            Shadow(c, x, 212, 36);
            Box(c, x - 30, 174, 60, 38, Rgba.Hex(0x2E6EA8)); Box(c, x - 32, 164, 64, 13, Paper);
            Box(c, x - 10, 184, 20, 5, Paper.Shade(0.8f));
            foreach (int bx in new[] { x - 24, x - 12 }) { Box(c, bx, 146, 9, 19, Rgba.Hex(0x9ACCE0)); c.FillRect(bx + 2, 154, 5, 4, Paper); c.FillRect(bx + 3, 143, 3, 4, Red); }
        }

        static void LawnChair(PixelCanvas c, int x, Rgba web)
        {
            Shadow(c, x, 213, 26);
            Thick(c, x - 20, 211, x + 16, 176, 3, Steel); Thick(c, x + 18, 211, x - 18, 176, 3, Steel.Shade(0.8f));
            Box(c, x - 20, 126, 40, 46, Steel);
            for (int i = 0; i < 4; i++) c.FillRect(x - 17 + i * 9, 129, 7, 40, web);
            for (int i = 0; i < 4; i++) c.FillRect(x - 17, 131 + i * 10, 34, 5, i % 2 == 0 ? web.Lighten(0.25f) : web.Shade(0.8f));
            Box(c, x - 22, 170, 44, 9, web.Shade(0.9f));
        }

        static void Bin(PixelCanvas c, int x, Rgba col)
        {
            Shadow(c, x, 212, 20);
            Poly(c, Ink, x - 17, 150, x + 17, 150, x + 14, 213, x - 14, 213); Poly(c, col, x - 15, 152, x + 15, 152, x + 12, 211, x - 12, 211);
            foreach (int k in new[] { -8, 0, 8 }) c.FillRect(x + k, 156, 2, 52, col.Shade(0.76f));
            Box(c, x - 19, 143, 38, 9, col.Lighten(0.12f)); Box(c, x - 6, 138, 12, 6, col);
        }

        static void Shed(PixelCanvas c, int x)
        {
            var wood = Rgba.Hex(0x8A3A34);
            Box(c, x, 62, 150, Floor - 56, wood);
            for (int k = x + 12; k < x + 148; k += 12) c.FillRect(k, 64, 2, Floor - 62, wood.Shade(0.76f));
            Poly(c, Ink, x - 14, 66, x + 75, 22, x + 164, 66); Poly(c, Rgba.Hex(0x4A4450), x - 8, 64, x + 75, 25, x + 158, 64);
            Poly(c, wood.Shade(0.86f), x + 14, 64, x + 75, 35, x + 136, 64);
            foreach (int d in new[] { x + 34, x + 76 }) // two doors with white crossbars
            {
                Box(c, d, 84, 42, Floor - 80, wood.Lighten(0.06f));
                c.FillRect(d + 3, 87, 36, 4, Paper); c.FillRect(d + 3, Floor - 4, 36, 4, Paper);
                Thick(c, d + 4, 91, d + 34, Floor - 5, 4, Paper);
            }
            Box(c, x + 70, 132, 12, 8, Steel);
            // a rake leaning on it
            Thick(c, x + 142, Floor + 6, x + 132, 84, 3, Wood); for (int k = 0; k < 6; k++) c.FillRect(x + 121 + k * 4, 78, 2, 8, Ink); c.FillRect(x + 121, 77, 23, 3, Ink);
        }

        static void Bikes(PixelCanvas c, int x)
        {
            Shadow(c, x + 4, 212, 48);
            foreach (int wx in new[] { x - 28, x + 34 })
            {
                for (int a = 0; a < 48; a++)
                {
                    double t = a * Math.PI / 24;
                    c.FillRect(wx + (int)Math.Round(20 * Math.Cos(t)) - 1, 190 + (int)Math.Round(20 * Math.Sin(t)) - 1, 3, 3, Ink);
                }
                for (int a = 0; a < 4; a++) c.Line(wx - (int)(17 * Math.Cos(a * 0.78)), 190 - (int)(17 * Math.Sin(a * 0.78)), wx + (int)(17 * Math.Cos(a * 0.78)), 190 + (int)(17 * Math.Sin(a * 0.78)), Steel);
            }
            var paint = Rgba.Hex(0xE0A030);
            Thick(c, x - 28, 190, x - 10, 158, 3, paint); Thick(c, x - 10, 158, x + 24, 160, 3, paint); Thick(c, x + 24, 160, x + 2, 191, 3, paint);
            Thick(c, x - 10, 158, x + 2, 191, 3, paint.Shade(0.8f)); Thick(c, x + 34, 190, x + 22, 148, 3, paint); Thick(c, x - 28, 190, x + 2, 191, 3, paint.Shade(0.8f));
            Box(c, x - 20, 150, 19, 6, Ink); Thick(c, x + 16, 147, x + 30, 145, 3, Ink);
        }

        /// <summary>The whole production: a folding table, a tape deck with its speakers, the bell and a clipboard.</summary>
        static void SoundTable(PixelCanvas c, int x)
        {
            Shadow(c, x, 216, 66);
            foreach (int lx in new[] { x - 54, x + 50 }) { Thick(c, lx, 166, lx - 6, 214, 3, Steel.Shade(0.8f)); Thick(c, lx, 166, lx + 8, 214, 3, Steel); }
            Box(c, x - 64, 156, 128, 10, Paper);
            Box(c, x - 48, 116, 66, 40, Rgba.Hex(0x3A3846));
            foreach (int sx in new[] { x - 34, x + 4 }) { Oval(c, sx, 138, 10, 10, Rgba.Hex(0x565466)); c.FillEllipse(sx, 138, 4, 4, Ink); }
            Box(c, x - 26, 120, 22, 10, Rgba.Hex(0x8AD0C0)); c.FillRect(x - 40, 110, 50, 3, Ink); c.FillRect(x - 40, 110, 3, 7, Ink); c.FillRect(x + 7, 110, 3, 7, Ink);
            Box(c, x + 26, 150, 32, 6, Wood); // the bell on its board, and the hammer
            Oval(c, x + 38, 139, 10, 10, Steel.Lighten(0.15f)); c.FillEllipse(x + 38, 139, 6, 6, Steel.Shade(0.85f)); c.FillRect(x + 36, 137, 4, 4, Ink);
            Thick(c, x + 54, 149, x + 50, 134, 2, Wood.Shade(0.7f)); Box(c, x + 46, 129, 9, 7, Iron);
            // an orange lead running off to the lamps
            for (int k = x + 30; k < x + 190; k += 6) Thick(c, k, 206 + (int)(3 * Math.Sin(k / 19.0)), k + 6, 206 + (int)(3 * Math.Sin((k + 6) / 19.0)), 2, Rgba.Hex(0xE07830));
        }

        /// <summary>The entrance: two flowered sheets pegged on the washing line, with the lamps and the neighbours behind.</summary>
        static void BedSheet(PixelCanvas c, int x)
        {
            int from = x - 92, to = c.Width;
            var night = Rgba.Hex(0x2C2648);
            // what shows through the gap
            c.FillRect(x - 34, 30, 68, Floor - 26, night);
            Poly(c, Rgba.Hex(0xB86A3A), x - 24, 30, x + 24, 30, x + 34, Floor + 4, x - 34, Floor + 4);
            Poly(c, Rgba.Hex(0xF0B45C), x - 14, 30, x + 14, 30, x + 25, Floor + 4, x - 25, Floor + 4);
            Poly(c, Rgba.Hex(0xFFE6A8), x - 5, 30, x + 5, 30, x + 13, Floor + 4, x - 13, Floor + 4);
            foreach (var (hx, hy, col) in new[] { (-22, 168, 0x6A3A38), (-9, 163, 0x4A2C40), (6, 166, 0x6A3A38), (20, 162, 0x4A2C40) }) // heads over the lawn chairs
            {
                c.FillEllipse(x + hx, hy, 5, 6, Rgba.Hex(col)); c.FillRect(x + hx - 8, hy + 7, 16, Floor - hy - 3, Rgba.Hex(col));
            }
            foreach (int f in new[] { -1, 1 })
            {
                int inner = x + f * 24, outer = f < 0 ? from : to + 20;
                var cloth = Rgba.Hex(0xC8C4D8);
                Poly(c, Ink, inner - f * 2, 28, outer, 24, outer, Floor + 9, x + f * 36, Floor + 5, x + f * 40, 120);
                Poly(c, cloth, inner, 30, outer - f * 2, 26, outer - f * 2, Floor + 6, x + f * 39, Floor + 3, x + f * 43, 120);
                int lo = Math.Min(x + f * 46, outer - f * 2), hi = Math.Max(x + f * 46, outer - f * 2);
                for (int fx = lo + 6; fx < hi - 3; fx += 15) { c.FillRect(fx, 30, 4, Floor - 26, cloth.Shade(0.84f)); c.FillRect(fx + 5, 30, 2, Floor - 26, cloth.Lighten(0.2f)); }
                int n = 0;
                for (int fy = 46; fy < Floor - 6; fy += 26, n++)
                    for (int fx = lo + 8 + n % 2 * 11; fx < hi - 6; fx += 24) // faded flowers
                    {
                        foreach (var (dx, dy) in new[] { (-3, 0), (3, 0), (0, -3), (0, 3) }) c.FillRect(fx + dx - 1, fy + dy - 1, 3, 3, Rgba.Hex(0xC87890));
                        c.FillRect(fx - 1, fy - 1, 3, 3, Rgba.Hex(0xE8C860));
                    }
                c.Line(x + f * 25, 32, x + f * 43, 120, Rgba.Hex(0xFFD890)); c.Line(x + f * 43, 120, x + f * 39, Floor + 2, Rgba.Hex(0xFFD890));
            }
            // the line, its post and the pegs
            Box(c, from - 10, 6, 8, Floor + 4, Wood.Shade(0.7f)); Box(c, from - 24, 14, 36, 7, Wood.Shade(0.8f));
            c.FillRect(from - 4, 25, to - from + 4, 2, Ink);
            for (int k = from + 6; k < to; k += 22) if (Math.Abs(k - x) > 22) Box(c, k, 20, 6, 11, Wood.Lighten(0.2f));
            // a work lamp on a pole behind it
            Glow(c, x, 24, 60, Lamp); Box(c, x - 13, 6, 26, 14, Iron); c.FillRect(x - 10, 14, 20, 4, Rgba.Hex(0xFFF6D8));
        }

        static void Bulbs(PixelCanvas c, int from, int to, int y0, int sag)
        {
            int px = from, py = y0;
            for (int x = from; x <= to; x += 6)
            {
                int y = y0 + (int)(sag * Math.Sin(Math.PI * ((x - from) % 200) / 200.0));
                c.Line(px, py, x, y, Ink);
                if ((x - from) % 30 == 12)
                {
                    c.FillEllipse(x, y + 4, 10, 10, new Rgba(255, 214, 120, 40), true);
                    c.FillRect(x - 2, y + 1, 5, 7, Ink); c.FillRect(x - 1, y + 2, 3, 5, Lamp);
                }
                px = x; py = y;
            }
        }

        /// <summary>Warm light from the ring over the lawn, stronger towards the sheet.</summary>
        static void YardSpill(PixelCanvas c, int x)
        {
            var warm = new Rgba(255, 196, 110, 16);
            foreach (int reach in new[] { 330, 230, 150 }) Poly(c, warm, x - reach, Floor, c.Width, Floor, c.Width, H, x - reach - 40, H);
            Poly(c, warm.WithAlpha(46), x - 24, Floor + 4, x + 24, Floor + 4, x + 62, H, x - 74, H);
            Poly(c, warm.WithAlpha(64), x - 11, Floor + 4, x + 11, Floor + 4, x + 26, H, x - 36, H);
        }

        // ------------------------------------------------------------------ tonight's poster

        public const int PosterTop = 46;

        /// <summary>Tonight's poster: both wrestlers from the chest up in their own colours, gold round it for a title.
        /// It hangs with its top at <see cref="PosterTop"/>, centred on the poster's spot. Null while the large frames are not loaded.</summary>
        public static PixelCanvas NightPoster(PixelLook me, PixelLook them, bool title)
        {
            var a = PixelLargePainter.Paint(me, "idle"); var b = PixelLargePainter.Paint(them, "act-stare");
            if (a == null || b == null) return null;
            const int W = 86, Tall = 104, Mid = W / 2, Low = 78;
            var c = new PixelCanvas(W, Tall);
            Box(c, 0, 0, W, Tall, title ? Rgba.Hex(0xE8B838) : Wood.Shade(0.55f));
            c.FillRect(4, 4, W - 8, Tall - 8, Ink);
            c.FillRect(5, 5, Mid - 5, Low - 5, Rgba.Hex(0x7E2430)); c.FillRect(Mid, 5, Mid - 5, Low - 5, Rgba.Hex(0x243C7E));
            for (int i = 0; i < 4; i++)
            {
                Poly(c, new Rgba(255, 220, 180, 30), Mid, 66, 5, 6 + i * 18, 5, 15 + i * 18);
                Poly(c, new Rgba(190, 220, 255, 30), Mid, 66, W - 6, 6 + i * 18, W - 6, 15 + i * 18);
            }
            Bust(c, b, Mid + 19, true, Mid + 1, W - 6, Low);
            Bust(c, a, Mid - 19, false, 5, Mid - 1, Low);
            Poly(c, Rgba.Hex(0xF5C842), Mid + 3, 5, Mid - 4, 38, Mid + 1, 36, Mid - 3, Low - 1, Mid + 5, 30, Mid, 32, Mid + 7, 5);
            c.FillRect(5, Low, W - 10, Tall - Low - 5, title ? Ink : Paper);
            string line = title ? "TITLE MATCH" : "TONIGHT";
            Text(c, Mid - TextWidth(line) / 2, Low + 4, line, title ? Rgba.Hex(0xF5C842) : Red);
            c.FillRect(Mid - 24, Low + 15, 48, 2, title ? Rgba.Hex(0xB8882C) : Ink);
            return c;
        }

        /// <summary>A sprite from the top of the head down to the poster's lettering, kept inside its half.</summary>
        static void Bust(PixelCanvas c, PixelCanvas body, int cx, bool flip, int left, int right, int low)
        {
            body.OpaqueBounds(out _, out int top, out _, out _);
            int sum = 0, n = 0;
            for (int y = top; y < top + 14; y++)
                for (int x = 0; x < body.Width; x++) if (body.Get(x, y).A != 0) { sum += x; n++; }
            int head = n == 0 ? body.OriginX : sum / n;
            for (int y = 12; y < low; y++)
                for (int x = left; x <= right; x++)
                {
                    var p = body.Get(head + (flip ? cx - x : x - cx), top + y - 12);
                    if (p.A != 0) c.Set(x, y, p);
                }
        }
    }
}
