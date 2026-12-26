using System;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// What is printed, spilt and worn into each venue's canvas. Everything is mixed only a little way from the mat's own
    /// colour, so wrestlers stay the loudest thing in the ring. Invented emblems only. Deterministic per seed.
    /// </summary>
    public static partial class PixelArenaPainter
    {
        static void MatDressing(PixelCanvas c, Style st, int tier, ArenaVenue venue, int seed)
        {
            float cx = Balance.PixelRingCenterX, by = Balance.PixelRingBackY, fy = Balance.PixelRingFrontY;
            int ins = Balance.PixelApronInset;
            float top = by + ins / 2f, bottom = fy - ins / 2f;
            float halfTop = Balance.PixelRingBackHalf - ins, halfBottom = Balance.PixelRingFrontHalf - ins;
            var rng = new Random(seed * 31 + tier * 7 + (int)venue * 101 + 5);

            // Blend one screen pixel of the mat towards a colour; anything off the mat is left alone.
            void Mark(int x, int y, Rgba col, float amount)
            {
                if (y < top + 1 || y >= bottom - 1) return;
                float half = halfTop + (halfBottom - halfTop) * (y - top) / (bottom - top);
                if (Math.Abs(x + 0.5f - cx) > half - 2) return;
                int i = (y + My) * c.Width + x + Mx;
                var p = c.Pixels[i];
                byte Mix(byte a, byte b) => (byte)(a + (b - a) * amount);
                c.Pixels[i] = new Rgba(Mix(p.R, col.R), Mix(p.G, col.G), Mix(p.B, col.B));
            }

            // A spill: a few overlapping flat ovals, blended once.
            void Stain(float x, float y, float r, Rgba col, float amount)
            {
                var hit = new System.Collections.Generic.HashSet<(int, int)>();
                for (int k = 0; k < 4; k++)
                {
                    float ox = x + (float)(rng.NextDouble() - 0.5) * r * 1.6f, oy = y + (float)(rng.NextDouble() - 0.5) * r * 0.7f;
                    float rx = r * (0.45f + (float)rng.NextDouble() * 0.5f), ry = rx * 0.45f;
                    for (int py = (int)(oy - ry); py <= oy + ry; py++)
                        for (int px = (int)(ox - rx); px <= ox + rx; px++)
                            if ((px - ox) * (px - ox) / (rx * rx) + (py - oy) * (py - oy) / (ry * ry) <= 1f) hit.Add((px, py));
                }
                foreach (var (px, py) in hit) Mark(px, py, col, amount);
            }

            // Somewhere on the mat, bunched towards the middle where the work happens.
            (int x, int y) Spot()
            {
                float v = (float)((rng.NextDouble() + rng.NextDouble()) / 2), u = (float)(rng.NextDouble() + rng.NextDouble() - 1);
                return ((int)(cx + u * (halfTop - 6)), (int)(top + 4 + v * (bottom - top - 8)));
            }

            // Spills sit off the emblem, or they muddy it.
            (int x, int y) Aside()
            {
                var (x, y) = Spot();
                return Math.Abs(x - cx) < 46 ? ((int)(x + (x < cx ? -48 : 48)), y) : (x, y);
            }

            void Scuffs(int count, Rgba col, float amount)
            {
                for (int k = 0; k < count; k++)
                {
                    var (x, y) = Spot();
                    int len = 2 + rng.Next(5), slope = rng.Next(3) - 1;
                    for (int i = 0; i < len; i++) Mark(x + i, y + (i > len / 2 ? slope : 0), col, amount);
                }
            }

            // An emblem is a test on (u, v), each -1..1 across an oval lying flat on the canvas. Some paint has flaked.
            float mid = (top + bottom) / 2f + 4;
            void Emblem(float rx, float ry, Func<float, float, bool> shape, Rgba col, float amount, float flaked)
            {
                for (int y = (int)(mid - ry); y <= mid + ry; y++)
                    for (int x = (int)(cx - rx); x <= cx + rx; x++)
                        if (shape((x + 0.5f - cx) / rx, (y + 0.5f - mid) / ry) && rng.NextDouble() >= flaked) Mark(x, y, col, amount);
            }
            float R(float u, float v) => (float)Math.Sqrt(u * u + v * v);
            bool Band(float u, float v, float inner, float outer) => R(u, v) >= inner && R(u, v) <= outer;
            bool Star(float u, float v)
            {
                double a = Math.Atan2(u, -v), seg = Math.PI * 2 / 5;
                double t = Math.Abs(((a % seg) + seg) % seg - seg / 2) / (seg / 2); // 1 at a point, 0 between two
                return R(u, v) <= 0.28 + 0.44 * t * t;
            }

            var ink = Rgba.Hex(0x140E1C);
            if (venue == ArenaVenue.Dojo)
            {
                // Old canvas panels laced together, one brush-painted circle left open, years of sweat.
                foreach (int lx in new[] { -54, 54 })
                    for (int y = (int)top + 3; y < bottom - 3; y += 3) { Mark((int)cx + lx, y, ink, 0.16f); Mark((int)cx + lx + 1, y + 1, ink, 0.1f); }
                Emblem(42, 21, (u, v) => Band(u, v, 0.74f, 0.98f) && !(u > 0.25f && v < -0.35f), ink, 0.24f, 0.18f);
                for (int k = 0; k < 7; k++) { var (x, y) = Aside(); Stain(x, y, 9 + rng.Next(8), Rgba.Hex(0x8A7440), 0.16f); }
                Scuffs(90, ink, 0.12f);
            }
            else if (venue != ArenaVenue.ByTier)
            {
                // The tour hall: a striped shield, tape over the tears.
                Emblem(30, 19, (u, v) => Math.Abs(u) <= (v < 0.1f ? 0.85f : 0.85f * (1f - v) / 0.9f) && v > -0.85f && v < 0.98f
                                        && ((int)((v + 1f) * 4f) % 2 == 0 || Math.Abs(u) > 0.62f), Rgba.Hex(0x1E4636), 0.44f, 0.06f);
                for (int k = 0; k < 4; k++) { var (x, y) = Spot(); for (int i = 0; i < 12; i++) { Mark(x + i, y, Rgba.Hex(0xE8DCB8), 0.5f); Mark(x + i, y + 1, Rgba.Hex(0xE8DCB8), 0.35f); } }
                for (int k = 0; k < 5; k++) { var (x, y) = Aside(); Stain(x, y, 7 + rng.Next(6), Rgba.Hex(0x4A3428), 0.16f); }
                Scuffs(65, ink, 0.13f);
            }
            else if (tier == 0)
            {
                // Backyard mattress canvas: a sprayed star, grass and mud trodden in, silver tape.
                var spray = Rgba.Hex(0xF2F2F6);
                Emblem(34, 18, (u, v) => Band(u, v, 0.84f, 1f) || Star(u, v), spray, 0.42f, 0.25f);
                for (int k = 0; k < 9; k++) { var (x, y) = Aside(); Stain(x, y, 6 + rng.Next(7), k < 5 ? Rgba.Hex(0x3C7A30) : Rgba.Hex(0x6E4A2C), k < 5 ? 0.3f : 0.34f); }
                for (int k = 0; k < 3; k++)
                {
                    var (x, y) = Spot();
                    for (int i = 0; i < 14; i++) for (int j = 0; j < 3; j++) Mark(x + i + j, y + j, Rgba.Hex(0xB4B4BC), 0.6f);
                }
                Scuffs(70, ink, 0.14f);
            }
            else if (tier == 1)
            {
                // Indie hall: a faded star in a double ring, coffee-brown stains nobody could lift.
                var paint = Rgba.Hex(0x9A2428);
                Emblem(40, 20, (u, v) => Band(u, v, 0.9f, 1f) || Band(u, v, 0.76f, 0.8f) || Star(u / 0.95f, v / 0.95f), paint, 0.32f, 0.18f);
                for (int k = 0; k < 6; k++) { var (x, y) = Aside(); Stain(x, y, 6 + rng.Next(8), k < 4 ? Rgba.Hex(0x8A6A50) : Rgba.Hex(0x7A2C24), 0.18f); }
                Scuffs(80, ink, 0.13f);
            }
            else if (tier == 2)
            {
                // TV studio: a crisp diamond with a bolt through it, only lightly used.
                var blue = Rgba.Hex(0x24409C);
                Emblem(48, 22, (u, v) =>
                {
                    float d = Math.Abs(u) + Math.Abs(v);
                    bool bolt = Math.Abs(v) <= 0.56f && Math.Abs(u - (v < 0 ? -v * 0.35f - 0.08f : -v * 0.35f + 0.08f)) <= 0.11f
                                || Math.Abs(v) <= 0.07f && Math.Abs(u) <= 0.17f;
                    return d >= 0.86f && d <= 1f || d >= 0.72f && d <= 0.77f || bolt;
                }, blue, 0.34f, 0f);
                for (int k = 0; k < 2; k++) { var (x, y) = Aside(); Stain(x, y, 6 + rng.Next(5), Rgba.Hex(0x5A6080), 0.12f); }
                Scuffs(40, ink, 0.1f);
            }
            else
            {
                // The big arena: a gold crown inside a wide ring, a new canvas with tonight's scuffs.
                var red = Rgba.Hex(0x9C1420); var gold = Rgba.Hex(0xC89A20);
                Emblem(58, 27, (u, v) => Band(u, v, 0.9f, 1f), red, 0.3f, 0f);
                Emblem(58, 27, (u, v) => Band(u, v, 0.8f, 0.85f), gold, 0.4f, 0f);
                Emblem(30, 15, (u, v) =>
                {
                    if (Math.Abs(u) > 0.82f) return false;
                    if (v >= 0.34f && v <= 0.66f) return true;                                   // band
                    float peak = -0.72f + 0.72f * Math.Min(Math.Min(Math.Abs(u), Math.Abs(u - 0.74f)), Math.Abs(u + 0.74f)) / 0.37f;
                    return v >= peak && v <= 0.22f;                                               // three points
                }, gold, 0.55f, 0f);
                Scuffs(30, ink, 0.09f);
            }
        }
    }
}
