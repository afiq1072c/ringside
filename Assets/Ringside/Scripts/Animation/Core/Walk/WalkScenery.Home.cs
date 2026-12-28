using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    /// <summary>
    /// Where a career starts: somebody's garage with a home-made ring in it, and the basement under the house where
    /// everybody gets changed. The furniture that can be used stands exactly where the later rooms have it.
    /// </summary>
    public static partial class WalkScenery
    {
        static readonly Rgba Ply = Rgba.Hex(0x96744E), Tape = Rgba.Hex(0x8A8A90), Rust = Rgba.Hex(0x7A4A34);

        // ------------------------------------------------------------------ the garage

        /// <summary>Boards on studs up to the rafters, with a block footing along the bottom.</summary>
        static void GarageWall(PixelCanvas c, Random rng)
        {
            var board = Rgba.Hex(0x6E6258);
            c.FillRect(0, 0, c.Width, Floor, board);
            for (int y = 0, row = 0; y < 150; y += 15, row++)
            {
                for (int x = -rng.Next(90); x < c.Width; x += 110 + rng.Next(70))
                {
                    if (rng.Next(3) == 0) c.FillRect(x, y, 90, 15, board.Shade(0.95f));
                    c.FillRect(x, y, 2, 15, board.Shade(0.72f));
                    c.Set(x + 5, y + 7, Ink); c.Set(x - 4, y + 7, Ink);
                }
                c.FillRect(0, y, c.Width, 2, board.Shade(0.76f));
            }
            for (int x = 20; x < c.Width; x += 164) // the studs
            {
                c.FillRect(x, 0, 12, 152, Ink); c.FillRect(x + 2, 0, 8, 152, board.Shade(0.68f)); c.FillRect(x + 2, 0, 2, 152, board.Shade(0.82f));
            }
            var block = Rgba.Hex(0x5C5A60);
            c.FillRect(0, 150, c.Width, Floor - 150, block);
            c.FillRect(0, 148, c.Width, 3, Ink); c.FillRect(0, 151, c.Width, 2, block.Lighten(0.2f));
            for (int y = 151, row = 0; y < Floor; y += 20, row++)
            {
                c.FillRect(0, y + 18, c.Width, 2, block.Shade(0.8f));
                for (int x = row % 2 * 22; x < c.Width; x += 44) c.FillRect(x, y, 2, 20, block.Shade(0.8f));
            }
            // the rafters
            var beam = Rgba.Hex(0x54403A);
            c.FillRect(0, 0, c.Width, 9, beam); c.FillRect(0, 9, c.Width, 2, Ink);
            for (int x = 60; x < c.Width; x += 82) { Box(c, x, -4, 14, 24, beam.Lighten(0.08f)); }
        }

        static void GarageFloor(PixelCanvas c)
        {
            var slab = Rgba.Hex(0x57545A);
            c.FillRect(0, Floor, c.Width, H - Floor, slab);
            c.FillRect(0, Floor, c.Width, 2, slab.Shade(0.7f));
            c.FillRect(0, 230, c.Width, 2, slab.Shade(0.84f));
            for (int x = 150; x < c.Width; x += 230) c.Line(x, Floor, x - 34, H, slab.Shade(0.8f));
            foreach (var (x, y, r) in new[] { (276, 246, 26), (760, 250, 34), (838, 212, 16) })
            {
                c.FillEllipse(x, y, r, r / 4, slab.Shade(0.72f)); c.FillEllipse(x + 4, y, r / 2, r / 8, slab.Shade(0.6f)); // oil
            }
        }

        /// <summary>The up-and-over door behind the ring, with a row of small panes and the evening outside.</summary>
        static void GarageDoor(PixelCanvas c, int x)
        {
            const int Half = 112, Top = 22;
            var paint = Rgba.Hex(0x7C8288);
            Box(c, x - Half - 8, Top - 8, 2 * Half + 16, Floor - Top + 8, Rgba.Hex(0x4A3E3C));
            for (int i = 0; i < 5; i++)
            {
                int y = Top + i * 34, h = Math.Min(34, Floor - y);
                Box(c, x - Half, y, 2 * Half, h, paint.Shade(1f - i * 0.05f));
                for (int k = 0; k < 4; k++)
                {
                    int px = x - Half + 8 + k * 54;
                    if (i == 0)
                    {
                        Box(c, px, y + 6, 46, 21, Rgba.Hex(0xC08A78));
                        c.FillRect(px + 2, y + 18, 42, 7, Rgba.Hex(0x8A5A70)); c.FillRect(px + 22, y + 8, 2, 17, Ink);
                    }
                    else { c.FillRect(px, y + 7, 46, 2, paint.Shade(0.7f)); c.FillRect(px, y + 7, 2, 20, paint.Shade(0.7f)); c.FillRect(px, y + 26, 46, 2, paint.Lighten(0.12f)); }
                }
            }
            Box(c, x - 14, Top + 76, 28, 7, Iron.Lighten(0.2f)); // the handle
            c.FillRect(x - Half - 2, 12, 5, 12, Steel.Shade(0.6f)); c.FillRect(x + Half - 3, 12, 5, 12, Steel.Shade(0.6f));
        }

        /// <summary>A ring made of what was in the garage: fence posts, hose-wrapped rope and boards over old mattresses.</summary>
        static void HomeRing(PixelCanvas c, int x)
        {
            const int Half = 122, Deck = 190;
            var post = Rgba.Hex(0x8A6A48); var rope = Rgba.Hex(0xA89468);
            Shadow(c, x, 224, Half + 14, 8);
            foreach (int px in new[] { x - Half + 26, x + Half - 35 }) Box(c, px, 96, 9, Deck - 102, post.Shade(0.6f));
            foreach (int y in new[] { 112, 134, 156 }) { c.FillRect(x - Half + 32, y, 2 * Half - 64, 3, rope.Shade(0.55f)); }
            var sheet = Rgba.Hex(0x9A968C);
            Poly(c, Ink, x - Half + 24, Deck - 14, x + Half - 24, Deck - 14, x + Half + 6, Deck + 2, x - Half - 6, Deck + 2);
            Poly(c, sheet, x - Half + 26, Deck - 12, x + Half - 26, Deck - 12, x + Half + 2, Deck, x - Half - 2, Deck);
            Poly(c, sheet.Shade(0.86f), x - 20, Deck - 12, x + 24, Deck - 12, x + 34, Deck, x - 26, Deck);
            // boards along the front, two mattresses showing under them
            for (int i = 0; i < 4; i++)
            {
                int px = x - Half - 6 + i * 64, w = Math.Min(64, x + Half + 6 - px);
                Box(c, px, Deck, w, 13, i % 2 == 0 ? Ply : Ply.Shade(0.88f));
                c.FillRect(px + 6, Deck + 6, w - 20, 1, Ply.Shade(0.7f));
            }
            foreach (var (mx, col) in new[] { (x - Half, Rgba.Hex(0x7E8EA0)), (x + 2, Rgba.Hex(0xA08A86)) })
            {
                Box(c, mx, Deck + 12, Half - 2, 21, col);
                for (int sx = mx + 10; sx < mx + Half - 10; sx += 14) c.FillRect(sx, Deck + 15, 4, 15, col.Shade(0.84f));
            }
            foreach (int px in new[] { x - Half - 8, x + Half - 5 })
            {
                Box(c, px, 100, 13, Deck - 72, post);
                c.FillRect(px + 5, 108, 1, Deck - 90, post.Shade(0.75f));
            }
            for (int i = 0; i < 3; i++)
            {
                int y = 113 + i * 25;
                Thick(c, x - Half + 4, y, x, y + 3, 4, Ink); Thick(c, x, y + 3, x + Half - 4, y, 4, Ink);
                Thick(c, x - Half + 4, y + 1, x, y + 4, 2, i == 1 ? Red : rope); Thick(c, x, y + 4, x + Half - 4, y + 1, 2, i == 1 ? Red : rope);
                foreach (int px in new[] { x - Half - 10, x + Half - 7 }) { Box(c, px, y - 5, 17, 15, i == 1 ? Red.Shade(0.8f) : Tape); c.FillRect(px + 2, y + 2, 13, 1, Ink); } // cushions, taped on
            }
            // a milk crate to climb in by
            Box(c, x + Half - 46, 206, 36, 20, Rgba.Hex(0x3E6A8A));
            for (int gx = 0; gx < 3; gx++) c.FillRect(x + Half - 41 + gx * 10, 211, 6, 9, Rgba.Hex(0x203848));
        }

        /// <summary>Tools hung over their own painted outlines.</summary>
        static void Pegboard(PixelCanvas c, int x, int y)
        {
            var board = Rgba.Hex(0x8C7458);
            Box(c, x, y, 78, 50, board);
            for (int py = y + 6; py < y + 46; py += 6) for (int px = x + 6; px < x + 74; px += 6) c.Set(px, py, board.Shade(0.6f));
            Box(c, x + 8, y + 8, 6, 32, Ply.Lighten(0.1f)); Box(c, x + 4, y + 6, 15, 8, Steel); // hammer
            Thick(c, x + 28, y + 12, x + 28, y + 40, 4, Steel.Shade(0.8f)); Oval(c, x + 29, y + 11, 4, 4, Steel); c.FillRect(x + 28, y + 8, 3, 4, board); // spanner
            Poly(c, Ink, x + 40, y + 14, x + 72, y + 22, x + 72, y + 34, x + 40, y + 20);
            Poly(c, Steel, x + 42, y + 16, x + 66, y + 23, x + 66, y + 30, x + 42, y + 19);
            Box(c, x + 62, y + 20, 11, 16, Rust); // saw
        }

        /// <summary>Paint tins and a jar of screws on a bracket shelf.</summary>
        static void TinShelf(PixelCanvas c, int x, int y, int w)
        {
            Box(c, x, y, w, 6, Ply.Shade(0.8f));
            var cols = new[] { Rgba.Hex(0x7A8A90), Rust, Rgba.Hex(0x4E6A5A), Rgba.Hex(0x8A7A50) };
            for (int i = 0, px = x + 4; px < x + w - 14; i++, px += 18)
            {
                Box(c, px, y - 17, 15, 18, cols[i % 4]);
                c.FillRect(px + 2, y - 11, 11, 5, Paper.Shade(0.8f));
            }
        }

        // ------------------------------------------------------------------ the basement

        /// <summary>Old wood panelling under bare concrete, with the pipes along the top.</summary>
        static void BasementWall(PixelCanvas c, Random rng)
        {
            var bare = Rgba.Hex(0x67666A); var panel = Rgba.Hex(0x655046);
            c.FillRect(0, 0, c.Width, Floor, bare);
            for (int i = 0; i < 60; i++) c.FillRect(rng.Next(c.Width), rng.Next(34), 10 + rng.Next(24), 2, bare.Shade(0.93f));
            c.FillRect(0, 38, c.Width, Floor - 38, panel);
            for (int x = 0; x < c.Width; x += 26)
            {
                if (rng.Next(3) == 0) c.FillRect(x, 38, 26, Floor - 38, panel.Shade(0.94f));
                c.FillRect(x, 38, 2, Floor - 38, panel.Shade(0.68f)); c.FillRect(x + 2, 38, 1, Floor - 38, panel.Lighten(0.08f));
            }
            Box(c, -4, 34, c.Width + 8, 8, panel.Shade(0.75f));
            Box(c, -4, Floor - 10, c.Width + 8, 12, panel.Shade(0.6f));
            foreach (var (y, col) in new[] { (12, Rgba.Hex(0x8A5A40)), (21, Steel.Shade(0.7f)) })
            {
                c.FillRect(0, y - 1, c.Width, 7, Ink); c.FillRect(0, y, c.Width, 5, col); c.FillRect(0, y, c.Width, 1, col.Lighten(0.3f));
                for (int x = 70 + y * 3; x < c.Width; x += 190) Box(c, x, y - 3, 9, 11, col.Shade(0.8f));
            }
        }

        static void BasementFloor(PixelCanvas c, int bench)
        {
            var slab = Rgba.Hex(0x605A5A);
            c.FillRect(0, Floor, c.Width, H - Floor, slab);
            c.FillRect(0, Floor, c.Width, 2, slab.Shade(0.7f));
            for (int x = 90; x < c.Width; x += 260) c.Line(x, Floor, x - 34, H, slab.Shade(0.84f));
            foreach (var (x, y) in new[] { (560, 226), (920, 220), (1230, 246) }) c.FillEllipse(x, y, 34, 6, slab.Shade(0.86f)); // damp
            // two rag rugs
            foreach (var (x, rx) in new[] { (bench, 108), (690, 96) })
            {
                var rings = new[] { Rgba.Hex(0x5A3038), Rgba.Hex(0x8A6A50), Rgba.Hex(0x3E4E62), Rgba.Hex(0x7A3A3E) };
                c.FillEllipse(x, 246, rx + 2, 18, Ink);
                for (int i = 0; i < 4; i++) c.FillEllipse(x, 246, rx * (4 - i) / 4f, 16f * (4 - i) / 4f, rings[i]);
            }
        }

        /// <summary>A slit of a window up at ground level, grass against the glass.</summary>
        static void CellarWindow(PixelCanvas c, int x)
        {
            Box(c, x - 30, 40, 60, 24, Paper.Shade(0.6f));
            Box(c, x - 26, 43, 52, 18, Rgba.Hex(0xB88A7C));
            c.FillRect(x - 1, 45, 2, 14, Ink);
            for (int i = -23; i < 23; i += 3) c.Line(x + i, 58, x + i + 1, 53 - (i * i & 3), Rgba.Hex(0x3A5A3E));
        }

        /// <summary>The washing machine and the drier, gear hung to dry on a line over them.</summary>
        static void Laundry(PixelCanvas c, int from, int to)
        {
            int mid = (from + to) / 2;
            Shadow(c, mid, 200, (to - from) / 2 + 6, 5);
            foreach (var (x, drier) in new[] { (from + 6, false), (from + 82, true) })
            {
                var white = drier ? Rgba.Hex(0xA8A69E) : Rgba.Hex(0xB4B8BA);
                Box(c, x, 120, 70, 80, white);
                Box(c, x + 4, 124, 62, 14, white.Shade(0.78f));
                Oval(c, x + 12, 131, 3, 3, Ink); Oval(c, x + 22, 131, 3, 3, Steel); Box(c, x + 42, 127, 20, 8, Rgba.Hex(0x3A4450));
                Oval(c, x + 35, 168, 20, 20, Steel); Oval(c, x + 35, 168, 14, 14, drier ? Rgba.Hex(0x2A2832) : Rgba.Hex(0x3E5E78));
                if (!drier) c.FillEllipse(x + 32, 172, 8, 5, Red.Shade(0.8f));
            }
            Box(c, from + 160, 158, 38, 42, Rgba.Hex(0x8A7A5A)); // the basket
            for (int y = 166; y < 196; y += 7) c.FillRect(from + 162, y, 34, 2, Rgba.Hex(0x5E5240));
            Poly(c, Paper.Shade(0.8f), from + 164, 158, from + 172, 148, from + 184, 151, from + 194, 158);
            Box(c, from + 20, 104, 14, 17, Rgba.Hex(0x3E7A8A)); Box(c, from + 98, 110, 26, 11, Paper.Shade(0.85f)); // powder, folded towels
            // the line
            Thick(c, from - 4, 46, mid, 50, 1, Paper); Thick(c, mid, 50, to + 4, 46, 1, Paper);
            foreach (var (x, col, w) in new[] { (from + 8, Rgba.Hex(0x3A4E72), 20), (from + 150, Rgba.Hex(0x5A3A5E), 22) })
            {
                Poly(c, Ink, x - 2, 47, x + w + 2, 47, x + w + 2, 62, x + w - 1, 74, x + w / 2 + 1, 62, x + w / 2 - 1, 62, x + 1, 74, x - 2, 62);
                Poly(c, col, x, 49, x + w, 49, x + w, 61, x + w - 2, 71, x + w / 2, 58, x + 2, 71, x, 61); // trunks
            }
        }

        /// <summary>Steel shelving with the household's boxes on it, a wrestler's bag among them.</summary>
        static void BoxShelves(PixelCanvas c, int from, int to)
        {
            Shadow(c, (from + to) / 2, 200, (to - from) / 2 + 6, 5);
            var card = Rgba.Hex(0x7E6448);
            c.FillRect(from + 6, 48, to - from - 12, 148, Rgba.Hex(0x3C322E));
            int[] shelves = { 92, 142, 192 };
            for (int r = 0; r < 3; r++)
            {
                int y = shelves[r];
                for (int i = 0, x = from + 10; x < to - 40; i++)
                {
                    int w = 34 + (i * 13 + r * 17) % 20, h = 22 + (i * 11 + r * 7) % 14;
                    if ((i + r) % 4 == 3) // a sports bag
                    {
                        Poly(c, Ink, x, y, x, y - 12, x + 8, y - 20, x + w - 8, y - 20, x + w, y - 12, x + w, y);
                        Poly(c, r == 1 ? Red.Shade(0.75f) : Blue, x + 2, y - 1, x + 2, y - 11, x + 9, y - 18, x + w - 9, y - 18, x + w - 2, y - 11, x + w - 2, y - 1);
                    }
                    else
                    {
                        Box(c, x, y - h, w, h, card.Shade(0.86f + (i + r) % 3 * 0.07f));
                        c.FillRect(x + 2, y - h + 7, w - 4, 3, card.Lighten(0.2f)); c.FillRect(x + 6, y - 11, 12, 5, Paper.Shade(0.75f));
                    }
                    x += w + 4;
                }
                Box(c, from, y, to - from, 6, Steel.Shade(0.6f));
            }
            foreach (int x in new[] { from, to - 7 }) Box(c, x, 44, 7, 156, Steel.Shade(0.6f));
        }

        /// <summary>The boiler, with its pipe up into the ceiling.</summary>
        static void Boiler(PixelCanvas c, int x)
        {
            Shadow(c, x, 204, 30);
            Box(c, x - 5, 18, 11, 60, Rgba.Hex(0x8A5A40));
            Box(c, x - 23, 72, 46, 128, Rgba.Hex(0x7C8480));
            foreach (int y in new[] { 86, 186 }) c.FillRect(x - 21, y, 42, 3, Ink);
            Oval(c, x, 106, 8, 8, Paper); c.Line(x, 106, x + 5, 101, Red);
            Box(c, x - 13, 148, 26, 22, Iron); c.FillRect(x - 9, 153, 18, 11, Rgba.Hex(0xD8742E)); c.FillRect(x - 6, 157, 11, 7, Rgba.Hex(0xF5C842));
            c.FillEllipse(x, 160, 38, 26, new Rgba(255, 150, 70, 22), true);
        }
    }
}
