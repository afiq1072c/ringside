using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>What a fan in the front row is doing, seen from behind.</summary>
    public enum FanMood { Sit, Stand, Cheer, Frozen, Covered }

    /// <summary>
    /// The front row at ringside, seen from just behind it: the backs of the people between us and the ring. The chair
    /// of the story is always one of these, so an empty one is a gap in a full row. Chairs stand at <see cref="RowY"/>.
    /// </summary>
    public static class StoryCrowd
    {
        public const int RowY = 264, Gap = 64;
        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        static readonly Rgba[] Clothes = { Rgba.Hex(0x3E5478), Rgba.Hex(0x6A5A3C), Rgba.Hex(0x4A6652), Rgba.Hex(0x5C4A6E), Rgba.Hex(0x7A6E60), Rgba.Hex(0x36606A), Rgba.Hex(0x54505C), Rgba.Hex(0x6E4E44) };
        static readonly Rgba[] Hair = { Rgba.Hex(0x2C2420), Rgba.Hex(0x5A3E28), Rgba.Hex(0x9A7A48), Rgba.Hex(0x1E1C24), Rgba.Hex(0x7C7874), Rgba.Hex(0x4A2E22) };
        static readonly Rgba[] Skin = { Rgba.Hex(0xE0B090), Rgba.Hex(0xB07850), Rgba.Hex(0x7A4E36), Rgba.Hex(0xD8A070) };

        static readonly Dictionary<string, PixelCanvas> _rows = new Dictionary<string, PixelCanvas>();

        static int Hash(int a, int b)
        {
            unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (int)((h ^ (h >> 16)) & 0x7FFFFFFF); }
        }

        /// <summary>
        /// The row, with chairs at <paramref name="at"/> (x) and a fan in each. <paramref name="mood"/> gives each fan's
        /// mood for a step of the scene; the drawn row is kept per <paramref name="step"/>, so keep the steps few.
        /// </summary>
        public static void Row(PixelCanvas c, string name, int[] at, int step, Func<int, FanMood> mood, bool grey, bool garden = false)
        {
            string key = name + step + (grey ? "g" : "");
            if (!_rows.TryGetValue(key, out var row))
            {
                if (_rows.Count > 14) _rows.Clear();
                row = new PixelCanvas(c.Width, c.Height);
                for (int i = 0; i < at.Length; i++) Fan(row, at[i], RowY, i + at[i], mood(i), step, garden);
                if (grey) StoryArt.Recolour(row, StoryArt.Grey);
                _rows[key] = row;
            }
            for (int i = 0; i < row.Pixels.Length; i++) if (row.Pixels[i].A == 255) c.Pixels[i] = row.Pixels[i]; else if (row.Pixels[i].A != 0) c.Blend(i % c.Width, i / c.Width, row.Pixels[i]);
        }

        /// <summary>The same row with nobody in it.</summary>
        public static void EmptyRow(PixelCanvas c, int[] at, bool dark)
        {
            foreach (int x in at) { StoryArt.Chair(c, x, RowY); }
            var paper = Rgba.Hex(0xB8B4AC); // what they left
            for (int i = 0; i < 7; i++) { int x = 20 + Hash(i, 5) % 440, y = 236 + Hash(i, 6) % 30; if (Math.Abs(x - 240) < 60) continue; c.FillRect(x, y, 5, 3, Ink); c.FillRect(x + 1, y, 3, 2, i % 2 == 0 ? paper : Rgba.Hex(0xA05A4A)); }
            if (dark) for (int i = 0; i < c.Pixels.Length; i++) c.Pixels[i] = StoryArt.Dark(c.Pixels[i]);
        }

        /// <summary>The rail between the front row and the ring.</summary>
        public static void Rail(PixelCanvas c, bool grey)
        {
            var steel = Rgba.Hex(0x7C7A88); if (grey) steel = StoryArt.Grey(steel);
            for (int x = 14; x < c.Width; x += 76) { c.FillRect(x - 1, 158, 7, 58, Ink); c.FillRect(x, 158, 5, 57, steel.Shade(0.7f)); }
            c.FillRect(0, 196, c.Width, 5, Ink); c.FillRect(0, 197, c.Width, 3, steel.Shade(0.6f));
            c.FillRect(0, 154, c.Width, 9, Ink); c.FillRect(0, 155, c.Width, 7, steel); c.FillRect(0, 155, c.Width, 2, steel.Lighten(0.3f));
        }

        /// <summary>Heads of the second row, dark, at the very bottom of the picture: we are standing among them.</summary>
        public static void Behind(PixelCanvas c, float t, bool lively, params int[] at)
        {
            var dark = Rgba.Hex(0x0C0A14);
            for (int i = 0; i < at.Length; i++)
            {
                int x = at[i], y = 262 + Hash(i, 3) % 8 - (lively && (int)(t * 2.4f + i * 0.37f) % 2 == 0 ? 2 : 0);
                c.FillEllipse(x, y - 14, 17, 20, dark); c.FillEllipse(x, y + 22, 44, 26, dark);
            }
        }

        /// <summary>The card on the back of the chair nobody came to.</summary>
        public static void ReservedCard(PixelCanvas c, int x, int y, bool grey)
        {
            var card = grey ? Rgba.Hex(0xE4E6F0) : Rgba.Hex(0xF4EEDC);
            c.FillRect(x - 21, y - 93, 43, 20, Ink); c.FillRect(x - 20, y - 92, 41, 18, card); c.FillRect(x - 20, y - 76, 41, 2, card.Shade(0.8f));
            // 3x5 letters: R E S E R V E D
            string[] glyphs = { "##.#.###.#.##.#", "####..##.#..###", "####..###..####", "####..##.#..###", "##.#.###.#.##.#", "#.##.##.##.#.#.", "####..##.#..###", "##.#.##.##.###." };
            for (int g = 0; g < 8; g++)
                for (int k = 0; k < 15; k++)
                    if (glyphs[g][k] == '#') c.FillRect(x - 16 + g * 4 + k % 3, y - 87 + k / 3, 1, 1, Rgba.Hex(0x2A2028));
            c.FillRect(x - 16, y - 80, 32, 1, Rgba.Hex(0x9A9488));
        }

        static void Limb(PixelCanvas c, float ax, float ay, float bx, float by, float r, Rgba col)
        {
            int n = (int)Math.Max(2, Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay)));
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i <= n; i++) { float k = i / (float)n; c.FillEllipse(ax + (bx - ax) * k, ay + (by - ay) * k, r + (pass == 0 ? 1.3f : 0f), r + (pass == 0 ? 1.3f : 0f), pass == 0 ? Ink : col); }
        }

        static void Fan(PixelCanvas c, int x, int y, int seed, FanMood mood, int step, bool garden)
        {
            // Dimmer than the chair the scene is about.
            var coat = Clothes[Hash(seed, 1) % Clothes.Length].Shade(0.78f); var hair = Hair[Hash(seed, 2) % Hair.Length].Shade(0.85f); var skin = Skin[Hash(seed, 3) % Skin.Length].Shade(0.75f);
            int style = Hash(seed, 4) % 5; // 0, 1 short, 2 long, 3 a cap, 4 thinning
            bool sit = mood == FanMood.Sit;
            int tall = Hash(seed, 7) % 12 - 5, up = mood == FanMood.Cheer && (step + seed) % 2 == 0 ? 3 : 0;
            int head = sit ? y - 132 - tall / 2 : y - 152 - tall - up, sh = head + 22, hip = sit ? y - 50 : y - 78 - up;
            var trousers = Rgba.Hex(0x2C2A38);
            if (!sit) { Limb(c, x - 9, hip, x - 10, y - 5, 8, trousers); Limb(c, x + 9, hip, x + 10, y - 5, 8, trousers); }
            else if (garden) GardenChair(c, x, y); else StoryArt.Chair(c, x, y);
            void Arm(int s)
            {
                float ax = x + s * 25, ay = sh + 9;
                switch (mood)
                {
                    case FanMood.Cheer:
                        bool one = Hash(seed, 9) % 3 == 0 && s < 0; // some have one fist up
                        if (one) goto default;
                        int w = (step + seed + (s > 0 ? 1 : 0)) % 2 * 4;
                        Limb(c, ax, ay, x + s * 31, head - 6, 6.5f, coat); Limb(c, x + s * 31, head - 6, x + s * (25 + w), head - 30, 5.5f, coat);
                        Limb(c, x + s * (25 + w), head - 36, x + s * (25 + w), head - 38, 4.5f, skin);
                        break;
                    case FanMood.Covered: // both hands to the face: from here, only the elbows
                        Limb(c, ax, ay, x + s * 32, sh + 22, 6.5f, coat); Limb(c, x + s * 32, sh + 22, x + s * 15, head + 8, 5.5f, coat);
                        break;
                    default:
                        Limb(c, ax, ay, x + s * 29, sh + 34, 6.5f, coat); if (!sit) { Limb(c, x + s * 29, sh + 34, x + s * 27, hip + 4, 5.5f, coat); Limb(c, x + s * 27, hip + 9, x + s * 27, hip + 10, 4f, skin); }
                        break;
                }
            }
            if (mood == FanMood.Covered) { Arm(-1); Arm(1); }
            void Body(float g, Rgba k) => c.FillPolygon(new[] { x - 10f - g, x + 10f + g, x + 27f + g, x + 26f + g, x + 22f + g, x - 22f - g, x - 26f - g, x - 27f - g }, new[] { sh - 6f - g, sh - 6f - g, sh + 5f - g, sh + 36f, hip + g, hip + g, sh + 36f, sh + 5f - g }, k);
            Body(1.5f, Ink); Body(0, coat);
            c.FillRect(x - 20, sh + 4, 40, 2, coat.Lighten(0.12f)); c.FillRect(x + 12, sh + 10, 8, Math.Max(4, hip - sh - 14), coat.Shade(0.85f));
            if (mood != FanMood.Covered) { Arm(-1); Arm(1); }
            // neck and head
            c.FillRect(x - 6, head + 10, 12, 9, Ink); c.FillRect(x - 5, head + 8, 10, 10, skin.Shade(0.85f));
            c.FillEllipse(x - 14, head + 2, 3.5f, 4.5f, Ink); c.FillEllipse(x + 14, head + 2, 3.5f, 4.5f, Ink); c.FillEllipse(x - 14, head + 2, 2, 3, skin); c.FillEllipse(x + 14, head + 2, 2, 3, skin);
            c.FillEllipse(x, head, 14.5f, 17, Ink); c.FillEllipse(x, head, 13, 15.5f, style == 4 ? skin : hair);
            if (style == 4) { c.FillEllipse(x, head + 6, 13, 7, hair); c.FillRect(x - 4, head - 9, 7, 2, skin.Lighten(0.15f)); }
            else c.FillRect(x - 7, head - 10, 9, 2, hair.Lighten(0.14f));
            if (style == 2) { c.FillRect(x - 15, head + 2, 30, 24, Ink); c.FillRect(x - 13, head, 26, 24, hair); c.FillRect(x + 6, head + 2, 6, 21, hair.Shade(0.8f)); c.FillRect(x - 5, head + 4, 2, 19, hair.Shade(0.8f)); }
            if (style == 3) { var cap = Clothes[Hash(seed, 6) % Clothes.Length]; c.FillEllipse(x, head - 5, 13.5f, 11, cap); c.FillRect(x - 13, head, 27, 4, cap.Shade(0.7f)); c.FillRect(x - 5, head + 1, 10, 4, skin); }
            // the chair they jumped up from, or the back they lean on
            if (!sit) { if (garden) GardenChair(c, x, y); else StoryArt.Chair(c, x, y); }
            else if (garden) GardenBack(c, x, y); else ChairBack(c, x, y);
        }

        static void ChairBack(PixelCanvas c, int x, int y)
        {
            var pad = Rgba.Hex(0x33405C);
            c.FillRect(x - 25, y - 96, 50, 28, Ink); c.FillRect(x - 23, y - 94, 46, 24, pad); c.FillRect(x - 21, y - 92, 42, 2, pad.Lighten(0.2f));
            for (int s = -1; s <= 1; s += 2) c.FillRect(x + s * 24 - 2, y - 96, 5, 50, Rgba.Hex(0x8C8882));
        }

        /// <summary>A white plastic garden chair from behind.</summary>
        public static void GardenChair(PixelCanvas c, int x, int y)
        {
            var w = Rgba.Hex(0xC8C6CC);
            c.FillEllipse(x, y - 1, 32, 6, new Rgba(0, 0, 0, 80), true);
            for (int s = -1; s <= 1; s += 2) { Limb(c, x + s * 20, y - 48, x + s * 25, y - 2, 2.6f, w.Shade(0.85f)); }
            c.FillRect(x - 26, y - 52, 52, 8, Ink); c.FillRect(x - 25, y - 51, 50, 6, w.Shade(0.9f));
            GardenBack(c, x, y);
        }

        static void GardenBack(PixelCanvas c, int x, int y)
        {
            var w = Rgba.Hex(0xD4D2D8);
            c.FillEllipse(x, y - 84, 27, 15, Ink); c.FillRect(x - 27, y - 84, 54, 34, Ink);
            c.FillEllipse(x, y - 84, 25, 13, w); c.FillRect(x - 25, y - 84, 50, 32, w);
            for (int i = -2; i <= 2; i++) c.FillRect(x + i * 9 - 1, y - 88, 3, 32, w.Shade(0.62f));
        }
    }
}
