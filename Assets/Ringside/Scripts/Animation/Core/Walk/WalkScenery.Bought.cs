using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    /// <summary>The big things a purse buys, standing in the rooms from then on, whatever level the company is.</summary>
    public static partial class WalkScenery
    {
        static readonly Rgba Gold = Rgba.Hex(0xF0C040);

        /// <summary>The new power rack: black and red steel, a loaded bar on the hooks, coloured plates on the pegs.</summary>
        static void PowerRack(PixelCanvas c, int x)
        {
            Poly(c, Ink, x - 62, 226, x + 62, 226, x + 76, 265, x - 76, 265);
            Poly(c, Rgba.Hex(0x24222C), x - 60, 228, x + 60, 228, x + 73, 263, x - 73, 263);
            Poly(c, Rgba.Hex(0x8E2A32), x - 34, 228, x + 34, 228, x + 41, 263, x - 41, 263);
            Poly(c, Rgba.Hex(0xC23A40), x - 30, 231, x + 30, 231, x + 36, 260, x - 36, 260);
            c.FillRect(x - 76, 265, 152, 3, Ink);
            var steel = Rgba.Hex(0x3A3C48);
            Shadow(c, x, 222, 74);
            foreach (int back in new[] { x - 40, x + 33 }) c.FillRect(back, 30, 7, 180, steel.Shade(0.6f));
            foreach (int f in new[] { -1, 1 }) // plates on the back pegs
                for (int i = 0; i < 2; i++) Plate(c, x + f * 37, 168 + i * 34, 15 - i * 2, i == 0 ? Rgba.Hex(0x2E6AB8) : Gold.Shade(0.9f));
            foreach (int px in new[] { x - 59, x + 47 })
            {
                Box(c, px, 24, 12, 198, steel);
                c.FillRect(px + 2, 26, 2, 194, Rgba.Hex(0xD23A42));
                for (int y = 40; y < 212; y += 8) c.FillRect(px + 6, y, 3, 3, Ink);
                Box(c, px - 6, 216, 24, 10, steel.Shade(0.8f));
            }
            Box(c, x - 59, 22, 118, 14, Rgba.Hex(0xD23A42));
            for (int i = -2; i <= 2; i++) c.FillRect(x + i * 14 - 3, 27, 7, 3, Paper); // the maker's mark: just bars
            Box(c, x - 50, 44, 100, 6, Steel);
            // the bar, on its hooks behind whoever is lifting
            foreach (int f in new[] { -1, 1 }) Box(c, x + f * 53 - 7, 102, 14, 12, Rgba.Hex(0xD23A42));
            Box(c, x - 88, 98, 176, 6, Steel.Lighten(0.2f));
            foreach (int f in new[] { -1, 1 })
            {
                Box(c, x + f * 70 - 4, 78, 8, 46, Rgba.Hex(0xD23A42));
                Box(c, x + f * 78 - 4, 83, 8, 36, Rgba.Hex(0x2E6AB8));
            }
        }

        /// <summary>A sign in glass tubing, its light on the wall behind.</summary>
        static void Neon(PixelCanvas c, int cx, int y, string text)
        {
            int w = TextWidth(text) * 2;
            var tube = Rgba.Hex(0xFF5A6A);
            for (int i = 3; i >= 1; i--) c.FillEllipse(cx, y + 9, w * 0.5f + 8 + i * 9, 12 + i * 5, new Rgba(255, 70, 100, 20), true);
            Box(c, cx - w / 2 - 9, y - 5, w + 18, 28, Rgba.Hex(0x221A2A));
            int x = cx - w / 2;
            foreach (char ch in text)
            {
                var g = Font[ch]; int gw = g.Length / 7;
                for (int i = 0; i < gw * 7; i++)
                    if (g[i] == '#') { c.FillRect(x + i % gw * 2, y + 2 + i / gw * 2, 2, 2, tube); c.Set(x + i % gw * 2, y + 2 + i / gw * 2, Rgba.Hex(0xFFE0E0)); }
                x += (gw + 1) * 2;
            }
        }

        /// <summary>A steel tub of ice water with its chiller, a mat and a towel.</summary>
        static void IceBath(PixelCanvas c, int x)
        {
            var water = Rgba.Hex(0x6AC4E0); var ice = Rgba.Hex(0xDDF4FA);
            c.FillEllipse(x, 150, 50, 30, new Rgba(130, 220, 255, 26), true);
            Shadow(c, x, 214, 46, 6);
            Poly(c, Ink, x - 42, 150, x + 42, 150, x + 36, 214, x - 36, 214);
            Poly(c, Steel, x - 39, 153, x + 39, 153, x + 34, 211, x - 34, 211);
            Poly(c, Steel.Lighten(0.3f), x - 33, 156, x - 26, 156, x - 23, 209, x - 29, 209);
            Poly(c, Steel.Shade(0.75f), x + 26, 156, x + 37, 156, x + 32, 210, x + 22, 210);
            foreach (int y in new[] { 172, 196 }) c.FillRect(x - 37 + (y - 150) / 10, y, 74 - (y - 150) / 5, 3, Steel.Shade(0.65f));
            c.FillEllipse(x, 150, 43, 10, Ink); c.FillEllipse(x, 150, 40, 8, Steel.Lighten(0.2f)); c.FillEllipse(x, 151, 36, 6, water);
            foreach (var (dx, dy, w) in new[] { (-28, 144, 12), (-13, 147, 14), (4, 143, 13), (18, 147, 12), (-4, 150, 10) })
            {
                Box(c, x + dx, dy, w, 9, ice); c.FillRect(x + dx + 2, dy + 2, w - 5, 2, Rgba.White);
            }
            Towel(c, x + 22, 148, 34, Rgba.Hex(0x2E6AB8)); // over the rim
            // cold air rolling over the edge
            foreach (var (dx, y, r) in new[] { (-40, 158, 12), (-22, 140, 14), (8, 136, 16), (34, 142, 11) })
                c.FillEllipse(x + dx, y, r, r / 3f, new Rgba(225, 245, 255, 46), true);
        }

        /// <summary>The robe: gold, quilted, trimmed in white, far too good for the hook it hangs on.</summary>
        static void Robe(PixelCanvas c, int x, int y)
        {
            var gold = Rgba.Hex(0xE0A82E);
            c.FillEllipse(x + 14, y + 28, 24, 36, new Rgba(255, 220, 110, 30), true);
            Poly(c, Ink, x + 7, y - 3, x + 21, y - 3, x + 29, y + 9, x + 32, y + 42, x + 24, y + 43, x + 27, y + 64, x + 1, y + 64, x + 4, y + 43, x - 4, y + 42, x - 1, y + 9);
            Poly(c, gold, x + 8, y - 1, x + 20, y - 1, x + 27, y + 10, x + 30, y + 40, x + 22, y + 41, x + 25, y + 62, x + 3, y + 62, x + 6, y + 41, x - 2, y + 40, x + 1, y + 10);
            Poly(c, Paper, x + 9, y - 1, x + 13, y - 1, x + 15, y + 61, x + 11, y + 61); Poly(c, Paper, x + 15, y - 1, x + 19, y - 1, x + 18, y + 61, x + 15, y + 61);
            c.FillRect(x + 3, y + 58, 22, 4, Paper); c.FillRect(x - 2, y + 36, 7, 4, Paper); c.FillRect(x + 23, y + 36, 7, 4, Paper);
            c.FillRect(x + 6, y + 30, 16, 3, Red); // the sash
            for (int sy = y + 6; sy < y + 56; sy += 6)
                for (int sx = x + 4 + (sy / 6 & 1) * 3; sx < x + 26; sx += 6)
                    if (sx < x + 9 || sx > x + 19) c.Set(sx, sy, Rgba.Hex(0xFFF4C0));
        }

        /// <summary>The entrance: two towers of lamps by the way out, and smoke along the floor.</summary>
        static void EntranceLights(PixelCanvas c, int x)
        {
            foreach (var (tx, dir) in new[] { (x - 96, 1), (x + 80, -1) })
            {
                Poly(c, new Rgba(255, 214, 110, 26), tx, 40, tx, 70, tx + dir * 150, H, tx + dir * 40, H);
                Poly(c, new Rgba(255, 214, 110, 26), tx, 90, tx, 116, tx + dir * 96, H, tx + dir * 10, H);
                Shadow(c, tx, 216, 20);
                Box(c, tx - 7, 26, 14, 188, Iron.Lighten(0.1f));
                for (int y = 34; y < 200; y += 14) { c.Line(tx - 5, y, tx + 4, y + 12, Steel.Shade(0.6f)); c.Line(tx + 4, y, tx - 5, y + 12, Steel.Shade(0.6f)); }
                Box(c, tx - 14, 208, 28, 8, Iron.Lighten(0.2f));
                for (int i = 0; i < 5; i++)
                {
                    int y = 38 + i * 32;
                    c.FillEllipse(tx, y, 17, 15, new Rgba(255, 220, 120, 50), true);
                    Oval(c, tx, y, 8, 8, i % 2 == 0 ? Rgba.Hex(0xFFE9A8) : Rgba.Hex(0xFF9A5A)); c.FillEllipse(tx - 1, y - 1, 4, 4, Rgba.White);
                }
            }
            Box(c, x - 134, 206, 26, 16, Rgba.Hex(0x2A2832)); c.FillRect(x - 112, 210, 6, 6, Steel); // the smoke machine
            foreach (var (dx, y, r) in new[] { (-92, 212, 26), (-60, 222, 38), (-20, 216, 44), (24, 224, 46), (64, 214, 34), (-104, 226, 22), (0, 236, 58) })
            {
                c.FillEllipse(x + dx, y, r, r / 3.4f, new Rgba(236, 226, 250, 40), true);
                c.FillEllipse(x + dx - 4, y - 3, r * 0.6f, r / 5.5f, new Rgba(250, 244, 255, 44), true);
            }
        }
    }
}
