using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// Art for hardcore matches: blood on a wrestler and on the mat, a steel chair and a wooden table. Pure painting:
    /// when anything appears, and whether blood is shown at all, is the caller's business.
    /// </summary>
    public static class PixelHardcorePainter
    {
        /// <summary>Blood levels for <see cref="Bloodied"/>: 1 = cut brow, 2 = running down the face, 3 = crimson mask and chest.</summary>
        public const int MaxBlood = 3;
        public const int StainVariants = 3;

        static readonly Rgba Ink = PixelWrestlerPainter.OutlineColor;
        static readonly Rgba Blood = Rgba.Hex(0xC4121C), BloodDark = Rgba.Hex(0x7E0A14);
        static readonly Rgba Steel = Rgba.Hex(0xAEB6C2), SteelDark = Rgba.Hex(0x6C7482), SteelLight = Rgba.Hex(0xE4E9F0);
        static readonly Rgba Vinyl = Rgba.Hex(0x2E3450), VinylLight = Rgba.Hex(0x55608A);
        static readonly Rgba Wood = Rgba.Hex(0xB57A42), WoodDark = Rgba.Hex(0x7A4E28), WoodLight = Rgba.Hex(0xD9A066);

        /// <summary>
        /// A copy of a wrestler sprite with blood on it. It only recolours pixels the sprite already has around the head
        /// (and, at level 3, down the chest), so it never floats and flips with the sprite. <paramref name="sprite"/> is
        /// the name the canvas was painted or baked for; pass the wrestler's <paramref name="look"/> too so a baked sprite
        /// is read from the right body. Level 0 returns <paramref name="src"/> itself.
        /// </summary>
        public static PixelCanvas Bloodied(PixelCanvas src, string sprite, int level, PixelLook look = null)
        {
            if (src == null || level <= 0) return src;
            level = Math.Min(level, MaxBlood);
            var o = new PixelCanvas(src.Width, src.Height) { OriginX = src.OriginX, OriginY = src.OriginY };
            Array.Copy(src.Pixels, o.Pixels, src.Pixels.Length);
            // Baked frames do not follow the procedural skeletons, so their head comes from the atlas itself.
            int hx, hy, nx, ny;
            var motion = PixelMotionLibrary.Active;
            if (motion != null && motion.TryGetHeadAndChest(look, sprite, out hx, out hy, out int tx, out int ty))
            {
                nx = (hx + tx) / 2; ny = (hy + ty) / 2;
            }
            else
            {
                var pose = PixelPoses.Get(sprite);
                hx = src.OriginX + (int)Math.Round(pose.Head.X); hy = src.OriginY - (int)Math.Round(pose.Head.Y);
                nx = src.OriginX + (int)Math.Round(pose.Neck.X); ny = src.OriginY - (int)Math.Round(pose.Neck.Y);
            }

            // The cut on the brow, then streams down the face; deeper levels are wider and longer.
            Dab(o, hx + 1, hy - 3, Blood); Dab(o, hx + 2, hy - 3, BloodDark); Dab(o, hx + 2, hy - 2, Blood);
            if (level >= 2)
            {
                for (int y = -2; y <= 3; y++) Dab(o, hx + 2, hy + y, Blood);
                Dab(o, hx, hy - 3, Blood); Dab(o, hx, hy - 2, BloodDark); Dab(o, hx + 3, hy - 1, BloodDark);
            }
            if (level >= 3)
            {
                for (int y = -2; y <= 2; y++)
                    for (int x = -1; x <= 4; x++)
                        if (((x * 7 + y * 5) & 7) < 5) Dab(o, hx + x, hy + y, ((x + y) & 1) == 0 ? Blood : BloodDark);
                for (int i = 0; i < 9; i++) Dab(o, nx + 1 + (i % 3 == 2 ? 1 : 0), ny + i, i < 5 ? Blood : BloodDark);
                for (int i = 2; i < 7; i++) Dab(o, nx - 2, ny + i, BloodDark);
            }
            return o;
        }

        static void Dab(PixelCanvas c, int x, int y, Rgba col)
        {
            var p = c.Get(x, y);
            if (p.A != 0 && !p.Equals(Ink)) c.Set(x, y, p.Mix(col, 0.9f));
        }

        /// <summary>
        /// The chair in the swinger's hands for <paramref name="sprite"/> (null when that sprite holds none). Draw it over
        /// the wrestler with its origin at feet + (dx, dy) screen px; for a wrestler facing left, flip it and negate dx.
        /// </summary>
        public static PixelCanvas ChairInHands(string sprite, out int dx, out int dy, bool dented = false)
        {
            bool windup = sprite == PixelPosesExtra.ChairWindup, swing = sprite == PixelPosesExtra.ChairSwing;
            dx = dy = 0;
            if (!windup && !swing) return null;
            var hands = PixelPoses.Get(sprite).HaF;
            dx = (int)Math.Round(hands.X); dy = -(int)Math.Round(hands.Y);
            var up = ChairFolded(dented);
            if (windup) return up;
            // Turned a quarter turn: the frame runs forward from the grip.
            var flat = new PixelCanvas(up.Height, up.Width) { OriginX = up.Height - 1 - up.OriginY, OriginY = up.OriginX };
            for (int y = 0; y < up.Height; y++)
                for (int x = 0; x < up.Width; x++)
                    flat.Set(up.Height - 1 - y, x, up.Get(x, y));
            return flat;
        }

        /// <summary>A splatter for the mat (flattened by the ring's perspective); draw centred, under the wrestlers.</summary>
        public static PixelCanvas Stain(int variant)
        {
            var c = new PixelCanvas(20, 9) { OriginX = 10, OriginY = 4 };
            var rng = new Random(31 + (variant % StainVariants));
            var body = Blood.WithAlpha(190);
            c.FillEllipse(10, 4.5f, 4f + rng.Next(2), 2f, body);
            for (int i = 0; i < 9; i++)
            {
                int x = rng.Next(1, 19), y = rng.Next(1, 8);
                c.Set(x, y, body);
                if (i < 3) c.Set(x + 1, y, BloodDark.WithAlpha(190));
            }
            return c;
        }

        /// <summary>A folding chair standing on the mat, seen from the side. Origin: the floor under its middle.</summary>
        public static PixelCanvas ChairOpen()
        {
            var c = new PixelCanvas(18, 24) { OriginX = 9, OriginY = 22 };
            Bar(c, 3, 1, 5, 21); Bar(c, 5, 13, 13, 22); Bar(c, 13, 12, 6, 22);     // back post, crossed legs
            Plate(c, 2, 2, 5, 6);                                                    // back rest
            Plate(c, 4, 11, 12, 3);                                                  // seat
            return c;
        }

        /// <summary>The chair folded flat for swinging. Origin: the hand grip at the foot of the frame.</summary>
        public static PixelCanvas ChairFolded(bool dented = false)
        {
            var c = new PixelCanvas(13, 26) { OriginX = 6, OriginY = 23 };
            Bar(c, 2, 3, 2, 23); Bar(c, 10, 3, 10, 23); Bar(c, 2, 23, 10, 23);
            // Padded back rest (rounded on top) and the folded-up seat: two solid pads, so it cannot pass for a ladder.
            Plate(c, 1, 2, 11, 7); Plate(c, 2, 0, 9, 4);
            c.FillRect(2, 2, 9, 2, Steel); c.FillRect(3, 3, 7, 4, Vinyl); c.FillRect(3, 3, 7, 1, VinylLight);
            Plate(c, 0, 11, 13, 9);
            c.FillRect(2, 13, 9, 5, Vinyl); c.FillRect(2, 13, 9, 1, VinylLight);
            if (dented)
            {
                c.FillEllipse(6, 15, 2.5f, 2f, SteelDark);
                c.Line(4, 13, 8, 17, Ink); c.Set(5, 14, SteelLight);
            }
            return c;
        }

        /// <summary>A wooden table set up in the ring. Origin: the floor under its middle.</summary>
        public static PixelCanvas Table()
        {
            var c = new PixelCanvas(48, 22) { OriginX = 24, OriginY = 20 };
            Leg(c, 7, 8, 5, 20); Leg(c, 40, 8, 42, 20); Leg(c, 13, 8, 14, 17); Leg(c, 34, 8, 33, 17);
            c.FillPolygon(new float[] { 5, 43, 47, 1 }, new float[] { 2, 2, 7, 7 }, WoodLight);
            c.FillRect(1, 7, 46, 3, Wood);
            c.Line(5, 2, 42, 2, Ink); c.Line(1, 7, 5, 2, Ink); c.Line(42, 2, 46, 7, Ink);
            c.Line(1, 7, 46, 7, WoodDark); c.Line(1, 10, 46, 10, Ink); c.Line(0, 7, 0, 9, Ink); c.Line(47, 7, 47, 9, Ink);
            c.Line(12, 4, 36, 4, Wood);
            return c;
        }

        /// <summary>The same table snapped in the middle, halves fallen in toward the break, with splinters.</summary>
        public static PixelCanvas TableBroken()
        {
            var c = new PixelCanvas(56, 20) { OriginX = 28, OriginY = 18 };
            Half(c, new float[] { 3, 25, 22, 1 }, new float[] { 6, 13, 17, 10 });
            Half(c, new float[] { 53, 31, 34, 55 }, new float[] { 6, 13, 17, 10 });
            Leg(c, 8, 11, 4, 18); Leg(c, 48, 11, 52, 18);
            foreach (var s in new[] { (26, 17, 29, 14), (29, 18, 34, 17), (21, 18, 24, 16), (27, 11, 28, 8), (33, 12, 36, 9) })
            { c.Line(s.Item1, s.Item2, s.Item3, s.Item4, WoodLight); c.Set(s.Item3, s.Item4, WoodDark); }
            return c;
        }

        static void Half(PixelCanvas c, float[] xs, float[] ys)
        {
            c.FillPolygon(xs, ys, Wood);
            for (int i = 0; i < xs.Length; i++)
            {
                int j = (i + 1) % xs.Length;
                c.Line((int)xs[i], (int)ys[i], (int)xs[j], (int)ys[j], Ink);
            }
            c.Line((int)xs[0], (int)ys[0] + 1, (int)xs[1], (int)ys[1] + 1, WoodLight);
        }

        static void Leg(PixelCanvas c, int x0, int y0, int x1, int y1)
        {
            c.Line(x0 - 1, y0, x1 - 1, y1, Ink); c.Line(x0, y0, x1, y1, SteelDark); c.Line(x0 + 1, y0, x1 + 1, y1, Ink);
        }

        static void Bar(PixelCanvas c, int x0, int y0, int x1, int y1)
        {
            c.Line(x0 - 1, y0, x1 - 1, y1, Ink); c.Line(x0 + 1, y0, x1 + 1, y1, Ink); c.Line(x0, y0, x1, y1, Steel);
        }

        static void Plate(PixelCanvas c, int x, int y, int w, int h)
        {
            c.FillRect(x, y, w, h, Ink);
            c.FillRect(x + 1, y + 1, w - 2, Math.Max(1, h - 2), Steel);
            c.FillRect(x + 1, y + 1, w - 2, 1, SteelLight);
        }
    }
}
