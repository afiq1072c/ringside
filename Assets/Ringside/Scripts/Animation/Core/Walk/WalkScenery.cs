using System;
using System.Collections.Generic;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    /// <summary>
    /// The four walkable rooms, painted in code to the scale of the life-size wrestlers: the back wall meets the
    /// floor at <see cref="Floor"/>, feet walk at <see cref="WalkRooms.FeetY"/>. Every thing that can be used stands
    /// where <see cref="WalkRooms"/> says it does. The wall behind faces (y 70..130) is kept quiet. One painting per
    /// room; the career tier only changes paint, light and how much kit there is. No real names or brands.
    /// </summary>
    public static partial class WalkScenery
    {
        const int H = WalkRooms.Height, Floor = PixelLargeScenery.FloorY, Feet = WalkRooms.FeetY;
        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        static readonly Rgba Steel = Rgba.Hex(0x9A9AA8), Iron = Rgba.Hex(0x34323E), Wood = Rgba.Hex(0xA8743E);
        static readonly Rgba Paper = Rgba.Hex(0xD8D0BC), Lamp = Rgba.Hex(0xFFE9A8), Red = Rgba.Hex(0xB0343A), Blue = Rgba.Hex(0x2E4A78);

        public static PixelCanvas Room(WalkPlace place, int tier, WalkKeepsakes own = default)
        {
            var room = WalkRooms.Get(place);
            var c = new PixelCanvas(room.Width, H);
            var s = new Style(tier);
            switch (place)
            {
                case WalkPlace.Gym: Gym(c, room, s, own); break;
                case WalkPlace.LockerRoom: LockerRoom(c, room, s, own); break;
                case WalkPlace.Office: Office(c, room, s, own); break;
                default: if (tier <= 0) Yard(c, room, s, own); else Corridor(c, room, s, own); break;
            }
            return c;
        }

        /// <summary>Kit lying right at the front, in near-black silhouette; nothing reaches above the shins.</summary>
        public static PixelCanvas Foreground(WalkPlace place, int tier)
        {
            var c = new PixelCanvas(WalkRooms.Get(place).Width, H);
            var dark = Rgba.Hex(0x191422); var rim = Rgba.Hex(0x3A3450);
            void Slab(int x, int y, int w) { c.FillRect(x, y + 2, w, H - y, dark); c.FillRect(x + 2, y, w - 4, 2, rim); }
            void Dumbbell(int x, int y)
            {
                Slab(x, y, 12); Slab(x + 40, y, 12);
                c.FillRect(x + 12, y + 7, 28, 5, dark); c.FillRect(x + 12, y + 7, 28, 1, rim);
            }
            void Plate(int x) // one lying flat
            {
                c.FillEllipse(x, 266, 30, 9, rim); c.FillEllipse(x, 267.5f, 30, 9, dark);
                c.FillEllipse(x, 265, 9, 3, rim); c.FillEllipse(x, 265.5f, 7, 2, dark);
            }
            void Bag(int x, int w)
            {
                c.FillEllipse(x + w / 2, 261, w / 4, 8, rim); c.FillEllipse(x + w / 2, 262, w / 4 - 3, 6, Rgba.Clear); // the handle
                Slab(x, 261, w);
                c.FillRect(x + 8, 266, w - 16, 1, rim);
            }
            void Cable(int x)
            {
                foreach (var (rx, ry) in new[] { (30, 9), (21, 6), (12, 4) }) { c.FillEllipse(x, 267, rx, ry, rim); c.FillEllipse(x, 268, rx - 2, ry - 1, dark); }
            }
            if (place == WalkPlace.Gym) { Plate(42); Dumbbell(300, 256); Bag(852, 70); Plate(1006); }
            else if (place == WalkPlace.LockerRoom) { Bag(14, 66); Dumbbell(560, 258); Bag(886, 76); Slab(1216, 262, 50); Cable(1430); }
            else if (place == WalkPlace.Office) { Slab(0, 260, 40); Slab(342, 262, 48); Slab(648, 258, 64); Slab(660, 254, 40); }
            else if (tier <= 0)
            {
                // long grass, a football, a watering can
                var rng = new Random(9);
                for (int i = 0; i < c.Width / 9; i++)
                {
                    int x = rng.Next(c.Width), h = 5 + rng.Next(9);
                    if (x % 420 > 200) continue; // in clumps
                    for (int k = -2; k <= 2; k++) c.Line(x + k * 2, H - 1, x + k * 3, H - h + Math.Abs(k) * 2, k == 0 ? rim : dark);
                }
                c.FillEllipse(470, 262, 11, 9, rim); c.FillEllipse(470, 263, 10, 8, dark);
                Slab(1140, 254, 34); c.Line(1174, 262, 1190, 250, rim); c.Line(1174, 263, 1190, 251, dark);
            }
            else { Slab(0, 254, 56); Slab(8, 258, 40); Cable(440); Slab(752, 257, 80); Slab(760, 263, 64); Cable(1190); }
            return c;
        }

        // ------------------------------------------------------------------ tiers

        sealed class Style
        {
            public readonly int Tier;
            /// <summary>Home is the garage and the basement of the first months.</summary>
            public readonly bool Home, Shabby, Fine;
            public readonly Rgba Stripe;
            public Style(int tier)
            {
                Tier = tier;
                Home = tier <= 0; Shabby = tier <= 1; Fine = tier >= 3;
                Stripe = tier >= 4 ? Rgba.Hex(0xD8A830) : Rgba.Hex(0x2D7FC8);
            }
            /// <summary>A wall colour as this company keeps it: dingy, plain or freshly painted.</summary>
            public Rgba Wall(Rgba c) => Shabby ? c.Mix(Rgba.Hex(0x4A3A30), 0.22f) : Fine ? c.Lighten(0.09f) : c;
        }

        // ------------------------------------------------------------------ pieces

        /// <summary>A thing with a 2 px ink outline, lit along the top and shaded down the right side.</summary>
        static void Box(PixelCanvas c, int x, int y, int w, int h, Rgba col)
        {
            c.FillRect(x, y, w, h, Ink);
            c.FillRect(x + 2, y + 2, w - 4, h - 4, col);
            if (w > 8 && h > 8)
            {
                c.FillRect(x + 2, y + 2, w - 4, 2, col.Lighten(0.16f));
                c.FillRect(x + w - 2 - Math.Max(2, Math.Min(6, w / 8)), y + 4, Math.Max(2, Math.Min(6, w / 8)), h - 6, col.Shade(0.78f));
            }
        }

        static void Oval(PixelCanvas c, int x, int y, float rx, float ry, Rgba col)
        {
            c.FillEllipse(x, y, rx + 2, ry + 2, Ink);
            c.FillEllipse(x, y, rx, ry, col);
        }

        static void Poly(PixelCanvas c, Rgba col, params int[] xy)
        {
            int n = xy.Length / 2;
            var xs = new float[n]; var ys = new float[n];
            for (int i = 0; i < n; i++) { xs[i] = xy[i * 2]; ys[i] = xy[i * 2 + 1]; }
            c.FillPolygon(xs, ys, col, col.A < 255);
        }

        static void Thick(PixelCanvas c, int x0, int y0, int x1, int y1, int w, Rgba col)
        {
            for (int i = 0; i < w; i++)
                if (Math.Abs(x1 - x0) > Math.Abs(y1 - y0)) c.Line(x0, y0 + i, x1, y1 + i, col);
                else c.Line(x0 + i, y0, x1 + i, y1, col);
        }

        static void Shadow(PixelCanvas c, int x, int y, int rx, int ry = 5) => c.FillEllipse(x, y, rx, ry, new Rgba(8, 6, 16, 90), true);

        /// <summary>Three hard rings of light round a lamp.</summary>
        static void Glow(PixelCanvas c, int x, int y, int r, Rgba col)
        {
            for (int i = 3; i >= 1; i--) c.FillEllipse(x, y, r * i / 3f, r * i / 4f, col.WithAlpha(18), true);
        }

        /// <summary>Contact shade where the wall meets the floor, and under the ceiling.</summary>
        static void Ambient(PixelCanvas c)
        {
            var dim = new Rgba(10, 6, 22, 46);
            c.FillRect(0, 0, c.Width, 8, dim, true);
            c.FillRect(0, 0, c.Width, 3, dim, true);
            c.FillRect(0, Floor - 4, c.Width, 4, dim, true);
            c.FillRect(0, Floor, c.Width, 2, Ink);
            c.FillRect(0, Floor + 2, c.Width, 5, dim, true);
        }

        /// <summary>A crack in old plaster or concrete, wandering down from a point.</summary>
        static void Crack(PixelCanvas c, Random rng, int x, int y, int steps)
        {
            var col = new Rgba(18, 12, 24, 150);
            for (int i = 0; i < steps; i++)
            {
                int nx = x + rng.Next(-5, 6), ny = y + rng.Next(3, 8);
                c.Line(x, y, nx, ny, col, true);
                if (rng.Next(4) == 0) c.Line(nx, ny, nx + rng.Next(-8, 9), ny + rng.Next(1, 5), col, true);
                x = nx; y = ny;
            }
        }

        /// <summary>A patch where the paint has come away.</summary>
        static void Peel(PixelCanvas c, int x, int y, int w, Rgba under)
        {
            Poly(c, under, x, y, x + w * 5 / 8, y - 3, x + w, y + 4, x + w - 5, y + 9, x + w / 2, y + 8, x + w / 4, y + 13, x + 3, y + 6);
            c.Line(x, y, x + w * 5 / 8, y - 3, Ink.WithAlpha(120), true);
            c.Line(x + w * 5 / 8, y - 3, x + w, y + 4, Ink.WithAlpha(120), true);
        }

        /// <summary>A bulb on a flex (shabby) or an enamel shade (everybody else).</summary>
        static void Pendant(PixelCanvas c, int x, int drop, Style s)
        {
            c.FillRect(x, 0, 2, drop, Ink);
            if (!s.Shabby)
            {
                Poly(c, Ink, x - 6, drop, x + 8, drop, x + 14, drop + 10, x - 12, drop + 10);
                Poly(c, Iron.Lighten(0.2f), x - 4, drop + 2, x + 6, drop + 2, x + 10, drop + 8, x - 8, drop + 8);
                drop += 7;
            }
            Glow(c, x + 1, drop + 5, 30, Lamp);
            Oval(c, x + 1, drop + 5, 3, 4, Lamp);
        }

        /// <summary>A fluorescent fitting; <paramref name="sag"/> drops its right end.</summary>
        static void Tube(PixelCanvas c, int x, int y, int sag = 0)
        {
            c.FillRect(x + 6, 0, 2, y, Ink); c.FillRect(x + 46, 0, 2, y + sag, Ink);
            Poly(c, Ink, x, y, x + 54, y + sag, x + 54, y + sag + 10, x, y + 10);
            Poly(c, Rgba.Hex(0xECF6EE), x + 2, y + 4, x + 52, y + 4 + sag, x + 52, y + 8 + sag, x + 2, y + 8);
            c.FillEllipse(x + 27, y + 10 + sag / 2, 40, 12, new Rgba(235, 250, 240, 22), true);
        }

        /// <summary>A blank printed sheet: a picture block and bars for the words.</summary>
        static void Poster(PixelCanvas c, int x, int y, Rgba ground, Style s)
        {
            Box(c, x, y, 30, 42, ground);
            Oval(c, x + 15, y + 15, 6, 7, ground.Lighten(0.45f));
            c.FillRect(x + 6, y + 27, 18, 4, Paper); c.FillRect(x + 9, y + 34, 12, 2, Paper.Shade(0.8f));
            if (s.Shabby) Poly(c, Paper.Shade(0.6f), x + 30, y + 42, x + 19, y + 42, x + 30, y + 30); // a corner curling off
        }

        static void Towel(PixelCanvas c, int x, int y, int h, Rgba col)
        {
            Box(c, x, y, 16, h, col);
            c.FillRect(x + 2, y + h - 9, 12, 2, col.Shade(0.6f));
            c.FillRect(x + 6, y + 4, 2, h - 14, col.Shade(0.86f));
        }

        /// <summary>A pair of tall boots standing side by side, toes to the right.</summary>
        static void Boots(PixelCanvas c, int x, int y, Rgba col)
        {
            for (int i = 0; i < 2; i++, x += 15)
            {
                Box(c, x, y - 26, 11, 26, col);
                Box(c, x + 2, y - 9, 16, 9, col);
                for (int ly = y - 22; ly < y - 9; ly += 4) c.FillRect(x + 6, ly, 3, 2, Paper);
            }
        }

        // ------------------------------------------------------------------ letters

        static readonly Dictionary<char, string> Font = new Dictionary<char, string>
        {
            ['A'] = ".###.#...##...#######...##...##...#", ['C'] = ".###.#...##....#....#....#...#.###.",
            ['D'] = "####.#...##...##...##...##...#####.", ['E'] = "######....#....####.#....#....#####",
            ['F'] = "######....#....####.#....#....#....",
            ['G'] = ".###.#...##....#.####...##...#.###.", ['H'] = "#...##...##...#######...##...##...#",
            ['I'] = "###..#...#...#...#...#..###..", ['K'] = "#...##..#.#.#..##...#.#..#..#.#...#",
            ['L'] = "#....#....#....#....#....#....#####", ['M'] = "#...###.###.#.##...##...##...##...#",
            ['N'] = "#...###..##.#.##..###...##...##...#", ['O'] = ".###.#...##...##...##...##...#.###.",
            ['R'] = "####.#...##...#####.#.#..#..#.#...#", ['S'] = ".#####....#.....###.....#....#####.",
            ['T'] = "#####..#....#....#....#....#....#..", ['Y'] = "#...##...#.#.#...#....#....#....#..",
            ['>'] = ".#.....#.....#.....#...#...#...#...", ['\''] = "#.#.......", [' '] = "...............",
            ['B'] = "####.#...##...#####.#...##...#####.", ['J'] = "..###...#....#....#....#.#..#..##..",
            ['P'] = "####.#...##...#####.#....#....#....", ['Q'] = ".###.#...##...##...##.#.##..#..##.#",
            ['U'] = "#...##...##...##...##...##...#.###.", ['V'] = "#...##...##...##...##...#.#.#...#..",
            ['W'] = "#...##...##...##.#.##.#.###.###...#", ['X'] = "#...##...#.#.#...#...#.#.#...##...#",
            ['Z'] = "#####....#...#...#...#...#....#####", ['-'] = ".........###.........",
            ['.'] = "......#",
        };

        /// <summary>Width of a lettered line; each glyph is 7 rows high and as wide as its pattern.</summary>
        static int TextWidth(string text)
        {
            int w = -1;
            foreach (char ch in text) w += Font[ch].Length / 7 + 1;
            return w;
        }

        static void Text(PixelCanvas c, int x, int y, string text, Rgba col)
        {
            foreach (char ch in text)
            {
                var g = Font[ch];
                int w = g.Length / 7;
                for (int i = 0; i < w * 7; i++) if (g[i] == '#') c.Set(x + i % w, y + i / w, col);
                x += w + 1;
            }
        }

        /// <summary>A lettered plate centred on <paramref name="cx"/>.</summary>
        static void Sign(PixelCanvas c, int cx, int y, string text, Rgba plate, Rgba ink)
        {
            int w = TextWidth(text) + 12;
            Box(c, cx - w / 2, y, w, 15, plate);
            Text(c, cx - w / 2 + 6, y + 4, text, ink);
        }
    }
}
