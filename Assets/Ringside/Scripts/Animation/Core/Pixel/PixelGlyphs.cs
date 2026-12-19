using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// A tiny 5x7 pixel font (digits, '!', '.', space and the letters of the ref's calls) painted with a
    /// 1 px dark outline and a drop shadow, for in-world pixel overlays such as the ref count ("3!", "8!").
    /// </summary>
    public static class PixelGlyphs
    {
        public const int GlyphW = 5, GlyphH = 7;

        static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
            ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
            ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "..#.." },
            [' '] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." },
        };

        public static bool Has(char c) => Font.ContainsKey(c);

        /// <summary>Paint <paramref name="text"/> at <paramref name="scale"/> with an outline (canvas fits it exactly).</summary>
        public static PixelCanvas Paint(string text, int scale, Rgba fill, Rgba outline)
        {
            text = text ?? "";
            scale = Math.Max(1, scale);
            int n = Math.Max(1, text.Length);
            int w = n * (GlyphW + 1) * scale - scale + 4, h = GlyphH * scale + 4;
            var mask = new bool[w, h];
            for (int i = 0; i < text.Length; i++)
            {
                if (!Font.TryGetValue(text[i], out var rows)) continue;
                int ox = 2 + i * (GlyphW + 1) * scale;
                for (int gy = 0; gy < GlyphH; gy++)
                    for (int gx = 0; gx < GlyphW; gx++)
                        if (rows[gy][gx] == '#')
                            for (int sy = 0; sy < scale; sy++)
                                for (int sx = 0; sx < scale; sx++) mask[ox + gx * scale + sx, 2 + gy * scale + sy] = true;
            }
            var c = new PixelCanvas(w, h);
            // Drop shadow (down-right), then the outline ring, then the fill with a lighter top half.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (mask[x, y]) continue;
                    bool near = false, shadow = x > 0 && y > 0 && mask[x - 1, y - 1];
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1 && !near; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < w && ny < h && mask[nx, ny]) near = true;
                        }
                    if (near || shadow) c.Set(x, y, outline);
                }
            var top = fill.Lighten(0.35f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (mask[x, y]) c.Set(x, y, y < 2 + GlyphH * scale / 2 ? top : fill);
            return c;
        }
    }
}
