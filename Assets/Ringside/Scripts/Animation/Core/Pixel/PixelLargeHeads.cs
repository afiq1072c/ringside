using System;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// Hand-drawn heads for the large cutscene wrestlers, put over the rendered ball of a head: three views (side
    /// three-quarter facing right, front, back), five hairstyles, masks with real eye and mouth holes, four
    /// expressions, and a few face differences (jaw, brows, facial hair) picked from the wrestler's colours so two
    /// wrestlers do not share one face.
    /// Letters: k ink, s skin, l light skin, h shaded skin, H hair, g hair shine, d dark hair, w white, m mouth,
    /// r lip, u stubble, b mask, B mask shade, p mask shine, t mask trim.
    /// </summary>
    public static class PixelLargeHeads
    {
        /// <summary>Template column / row that sits on the middle of the rendered head.</summary>
        const int SideCx = 12, FrontCx = 11, Cy = 13;
        const int NeckRise = 4;

        // ------------------------------------------------------------------ bare heads

        static readonly string[] Side =
        {
            "........kkkkkkkk........",
            "......kksssssssskk......",
            ".....ksssssssssllsk.....",
            "....kssssssssssslllk....",
            "...kssssssssssssssllk...",
            "...ksssssssssssssssssk..",
            "..kssssssssssssssssssk..",
            "..kssssssssssssssssssk..",
            "..kssssssssssssssssssk..",
            "..kssssssssssssssssslk..",
            "..ksssssssssssssssssllk.",
            "..kssssssssssssssssssk..",
            "..ksskkksssssssssssssk..",
            "..kskssskssssssssssssk..",
            "..kskshskssssssssssshlk.",
            "..kskshskssssssssssshslk",
            "..khsshkssssssssssshhslk",
            "..khsskksssssssssssskhk.",
            "...khsssssssssssssssskk.",
            "...khssssssssssssssssk..",
            "....khsssssssssssssssk..",
            "....khhsssssssssssssk...",
            ".....khhsssssssssssllk..",
            "......khhhsssssssssssk..",
            ".......khhhhhhsssssk....",
            "........kkhhhhkkkkk.....",
            ".......khhhhhhhhsk......",
            ".......khhssssssssk.....",
            "......khhssssssssssk....",
        };

        static readonly string[] Front =
        {
            ".......kkkkkkkk.......",
            ".....kksssssssskk.....",
            "....ksssssllsssssk....",
            "...ksssssllllsssssk...",
            "..kssssssssssssssssk..",
            "..kssssssssssssssssk..",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            "kkssssssssssssssssssck",
            "kskssssssssssssssssksk",
            "kskssssssssshsssssskhk",
            "kskssssssssshsssssskhk",
            ".kksssssssshhhsssssskk",
            "..kssssssssssssssssk..",
            "..kssssssssssssssssk..",
            "..khsssssssssssssshk..",
            "..khsssssssssssssshk..",
            "...khsssssssssssshk...",
            "....khhsssssssshhk....",
            ".....khhhsssshhhk.....",
            "......kkhhhhhhkk......",
            ".......khhhhhhk.......",
            "......khhsssshhk......",
            "......khsssssshk......",
            "......khsssssshk......",
        };

        static readonly string[] Back =
        {
            ".......kkkkkkkk.......",
            ".....kksssssssskk.....",
            "....ksssssllsssssk....",
            "...ksssssllllsssssk...",
            "..kssssssssssssssssk..",
            "..kssssssssssssssssk..",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            ".kssssssssssssssssssk.",
            "kkssssssssssssssssssck",
            "kskssssssssssssssssksk",
            "kskssssssssssssssssksk",
            "kskssssssssssssssssksk",
            ".kksssssssssssssssskk.",
            "..kssssssssssssssssk..",
            "..kssssssssssssssssk..",
            "..khsssssssssssssshk..",
            "...khsssssssssssshk...",
            "....khhsssssssshhk....",
            ".....khhhsssshhhk.....",
            "......khhhhhhhhk......",
            "......khhsssshhk......",
            "......khsssssshk......",
            "......khsssssshk......",
            "......khsssssshk......",
            "......khsssssshk......",
        };

        // ------------------------------------------------------------------ hair (drawn over the bare head)

        static readonly string[] SideShort =
        {
            "........kkkkkkkk........",
            "......kkHHHHHHHHkk......",
            ".....kHHHHHHHgggHHk.....",
            "....kHHHHHHHHHHggHHk....",
            "...kHHHHHHHHHHHHHgHHk...",
            "...kHHHHHHHHHHdHHHHHHk..",
            "..kHHHHHHHHHdd.ddHHHHk..",
            "..kHHHHHHdddd....dd.dk..",
            "..kHHHHdd...............",
            "..kHHHd.................",
            "..kHHHdd................",
            "..kHHHHd................",
            "..kHHd...d..............",
            "..kHd....d..............",
            "..kHd...................",
            "..kdd...................",
            "...d....................",
        };

        static readonly string[] SideLong =
        {
            "........kkkkkkkk........",
            "......kkHHHHHHHHkk......",
            ".....kHHHHHHHgggHHk.....",
            "....kHHHHHHHHHHggHHk....",
            "...kHHHHHHHHHHHHHgHHk...",
            "..kHHHHHHHHHHHdHHHHHHk..",
            "..kHHHHHHHHHdd.ddHHHHk..",
            ".kHHHHHHHHddd.....dHHk..",
            ".kHHHHHHHd..........dk..",
            ".kHHHHHHd...............",
            ".kHHgHHHd...............",
            "kHHHgHHHd...............",
            "kHHgHHHHdd..............",
            "kHHgHHHHHd..............",
            "kHHgHHHHHd..............",
            "kHHHHHHHHd..............",
            "kHHHHgHHHd..............",
            "kHHHHgHHHd..............",
            "kHHHHgHHHd..............",
            "kHHHHHHHHd..............",
            "kHHgHHHHHd..............",
            "kHHgHHHHdk..............",
            "kHHgHHHHk...............",
            "kHHHHHHHk...............",
            "kHHHHHHHk...............",
            ".kHHHHHHk...............",
            ".kHHdHHdk...............",
            "..kdkHdk................",
            "...k.kk.................",
        };

        static readonly string[] FrontShort =
        {
            ".......kkkkkkkk.......",
            ".....kkHHHHHHHHkk.....",
            "....kHHHHHggHHHHHk....",
            "...kHHHHHggggHHHHHk...",
            "..kHHHHHHHHHHHHHHHHk..",
            "..kHHHHHHHHHHHHHHHHk..",
            ".kHHHHHdddddddHHHHHHk.",
            ".kHHHdd.......ddHHHHk.",
            ".kHHd............dHHk.",
            ".kHd..............dHk.",
            ".kHd..............dHk.",
            ".kd................dk.",
        };

        static readonly string[] FrontLong =
        {
            ".......kkkkkkkk.......",
            ".....kkHHHHHHHHkk.....",
            "....kHHHHHggHHHHHk....",
            "...kHHHHHggggHHHHHk...",
            "..kHHHHHHHHHHHHHHHHk..",
            ".kHHHHHHHHdHHHHHHHHHk.",
            ".kHHHHHHdd.ddHHHHHHHk.",
            "kHHHHHdd.....ddHHHHHHk",
            "kHHHHd.........ddHHHHk",
            "kHHHd............dHHHk",
            "kHgHd............dHgHk",
            "kHgHd............dHgHk",
            "kHgHd............dHgHk",
            "kHgHd............dHgHk",
            "kHHHd............dHHHk",
            "kHHHd............dHHHk",
            "kHgHd............dHgHk",
            "kHgHd............dHgHk",
            "kHHHd............dHHHk",
            "kHHHd............dHHHk",
            "kHHHHd..........dHHHHk",
            "kHgHHd..........dHHgHk",
            "kHgHHd..........dHHgHk",
            "kHHHHd..........dHHHHk",
            "kHHHk............kHHHk",
            ".kHk..............kHk.",
        };

        static readonly string[] BackShort =
        {
            ".......kkkkkkkk.......",
            ".....kkHHHHHHHHkk.....",
            "....kHHHHHggHHHHHk....",
            "...kHHHHHggggHHHHHk...",
            "..kHHHHHHHHHHHHHHHHk..",
            "..kHHHHHHHHHHHHHHHHk..",
            ".kHHHHHHHHHHHHHHHHHHk.",
            ".kHHHHHHHHHHHHHHHHHHk.",
            ".kHHHHHHHHdHHHHHHHHHk.",
            ".kHHHHHHHHdHHHHHHHHHk.",
            ".kHHHHHHHHHHHHHHHHHHk.",
            ".kHHHHHHHHHHHHHHHHHHk.",
            "..kHHHHHHHHHHHHHHHHk..",
            "..kHHHHHHHHHHHHHHHHk..",
            "..kdHHHHHHHHHHHHHHdk..",
            "..kddHHHHHHHHHHHHddk..",
            "...kdHHHHHHHHHHHHdk...",
            "....kddHHHHHHHHddk....",
            ".....kdddHHHHdddk.....",
        };

        static readonly string[] BackLong =
        {
            ".......kkkkkkkk.......",
            ".....kkHHHHHHHHkk.....",
            "....kHHHHHggHHHHHk....",
            "...kHHHHHggggHHHHHk...",
            "..kHHHHHHHHHHHHHHHHk..",
            ".kHHHHHHHHHHHHHHHHHHk.",
            ".kHHHHHHHHdHHHHHHHHHk.",
            "kHHHHHHHHHdHHHHHHHHHHk",
            "kHHgHHHHHHHHHHHHHHgHHk",
            "kHHgHHHHHHHHHHHHHHgHHk",
            "kHHgHHHHdHHHHdHHHHgHHk",
            "kHHgHHHHdHHHHdHHHHgHHk",
            "kHHHHHHHdHHHHdHHHHHHHk",
            "kHHHHHHHHHHHHHHHHHHHHk",
            "kHgHHHHHHHHHHHHHHHHgHk",
            "kHgHHHHHdHHHHdHHHHHgHk",
            "kHgHHHHHdHHHHdHHHHHgHk",
            "kHHHHHHHdHHHHdHHHHHHHk",
            "kHHHHHHHHHHHHHHHHHHHHk",
            "kHHgHHHHHHHHHHHHHHgHHk",
            "kHHgHHHHHHHHHHHHHHgHHk",
            "kHHgHHHdHHHHHHdHHHgHHk",
            "kHHHHHHdHHHHHHdHHHHHHk",
            ".kHHHHHdHHHHHHdHHHHHk.",
            ".kHHHHHHHHHHHHHHHHHHk.",
            "..kHHdHHHHdHHHHdHHHk..",
            "...kk.kdHk.kHdk.kkk...",
        };

        /// <summary>A crest; its bottom row sits on the top of the skull.</summary>
        static readonly string[] SideCrest =
        {
            "......kk.kk.kk..........",
            ".....kHHkHHkHHkk........",
            "....kHHHHHHgHHHHk.......",
            "...kHHHHHHggHHHHHkk.....",
            "..kHHHHHHHHgHHHHHHHk....",
            "..kHHHHHHHHHHHHHHHHHk...",
            "..kHHHddHHHHHHHHHddHk...",
            "..kHd......dddd....dd...",
            "..kd....................",
        };

        static readonly string[] FrontCrest =
        {
            ".........kkkk.........",
            "........kHggHk........",
            "........kHggHk........",
            ".......kHHggHHk.......",
            ".......kHHHHHHk.......",
            ".......kHHHHHHk.......",
            ".......kHHHHHHk.......",
            ".......kdHHHHdk.......",
            "........kddddk........",
        };

        // ------------------------------------------------------------------ entry

        /// <summary>
        /// Swap the rendered head in <paramref name="c"/> for a drawn one. <paramref name="flags"/> are the frame's
        /// atlas flags (same size as the canvas).
        /// </summary>
        public static void Replace(PixelCanvas c, byte[] flags, PixelLook look, PixelFace face, string shownName)
        {
            if (flags == null || flags.Length != c.Width * c.Height) return;
            int w = c.Width, h = c.Height;
            int x0 = w, x1 = -1, y0 = h, y1 = -1, tx = 0, tn = 0, hx = 0, hn = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int f = flags[y * w + x];
                    if (c.Pixels[y * w + x].A == 0) continue;
                    if ((f & PixelMotionLibrary.FlagHead) != 0)
                    {
                        x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                        hx += x; hn++;
                    }
                    else if ((f & PixelMotionLibrary.FlagTorso) != 0) { tx += x; tn++; }
                }
            if (hn < 40) return;

            // Flat on his back: the head lies on its side, on whichever end of the body it is.
            bool flat = shownName.StartsWith("down", StringComparison.Ordinal) || shownName == "thrown";
            int turn = flat ? (tn > 0 && hx / (float)hn > tx / (float)tn ? 1 : -1) : 0;

            bool front = shownName.EndsWith(".down", StringComparison.Ordinal);
            bool back = shownName.EndsWith(".up", StringComparison.Ordinal);
            var art = Draw(look, face, front, back);
            int cx = (x0 + x1) / 2 + (front || back || turn != 0 ? 0 : 1), cy = (y0 + y1) / 2;

            var ink = PixelWrestlerPainter.OutlineColor;
            var gone = new bool[w * h];
            for (int i = 0; i < gone.Length; i++)
                gone[i] = c.Pixels[i].A != 0 && (flags[i] & PixelMotionLibrary.FlagHead) != 0;
            // The head's own outline goes with it (ink that touches nothing else that stays).
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (gone[i] || c.Pixels[i].A == 0 || !c.Pixels[i].Equals(ink)) continue;
                    bool byHead = false, byBody = false;
                    for (int oy = -2; oy <= 2; oy++)
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int n = ny * w + nx;
                            if (c.Pixels[n].A == 0 || c.Pixels[n].Equals(ink)) continue;
                            if ((flags[n] & PixelMotionLibrary.FlagHead) != 0) byHead = true; else byBody = true;
                        }
                    if (byHead && !byBody) gone[i] = true;
                }
            for (int i = 0; i < gone.Length; i++) if (gone[i]) c.Pixels[i] = Rgba.Clear;
            if (turn == 0 && !front && !back) SmoothShoulder(c, x1 - 8, x1 + 16, y1 - 6, y1 + 10, ink);

            // The crest adds rows on top of the art, so the skull is measured from the bottom.
            int aw = art.GetLength(0), ah = art.GetLength(1), ax = (front || back ? FrontCx : SideCx) + (IsHeavy(look) ? front || back ? 2 : 3 : 1), ay = ah - Side.Length - 3 + Cy + 2;
            if (turn == 0) cy -= NeckRise; // lift the head off the shoulders so the neck shows
            for (int u = 0; u < aw; u++)
                for (int v = 0; v < ah; v++)
                {
                    var col = art[u, v];
                    if (col.A == 0) continue;
                    int rx = u - ax, ry = v - ay;
                    // Turned a quarter for a wrestler on his back or front, face up.
                    int px = turn == 0 ? cx + rx : turn < 0 ? cx + ry : cx - ry;
                    int py = turn == 0 ? cy + ry : cy - rx;
                    if (px < 0 || py < 0 || px >= w || py >= h) continue;
                    int i = py * w + px;
                    // Arms and hands in front of the face stay in front.
                    if (c.Pixels[i].A != 0 && (flags[i] & PixelMotionLibrary.FlagSleeve) != 0) continue;
                    c.Pixels[i] = col;
                }
            if (turn != 0) return;
            // Carry the neck down to the shoulders so no background shows between them.
            for (int u = 0; u < aw; u++)
            {
                var col = art[u, ah - 1];
                int px = cx + u - ax, py = cy + ah - ay;
                if (col.A == 0 || px < 0 || px >= w) continue;
                int gap = 0;
                while (gap < 9 && py + gap < h && c.Pixels[(py + gap) * w + px].A == 0) gap++;
                if (gap == 0 || gap >= 9 || py + gap >= h) continue;
                for (int k = 0; k < gap; k++) c.Pixels[(py + k) * w + px] = col;
            }
        }

        /// <summary>The far shoulder comes through behind the chin in the resting poses, broken into specks that read as a
        /// hand at the mouth. Ink that is not an edge there takes the colour of the skin or cloth beside it.</summary>
        static void SmoothShoulder(PixelCanvas c, int left, int right, int top, int bottom, Rgba ink)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                var was = (Rgba[])c.Pixels.Clone();
                Rgba At(int x, int y) => c.InBounds(x, y) ? was[y * c.Width + x] : Rgba.Clear;
                for (int y = Math.Max(1, top); y <= Math.Min(c.Height - 2, bottom); y++)
                    for (int x = Math.Max(1, left); x <= Math.Min(c.Width - 2, right); x++)
                    {
                        if (!At(x, y).Equals(ink)) continue;
                        if (At(x + 1, y).A == 0 || At(x - 1, y).A == 0 || At(x, y - 1).A == 0 || At(x, y + 1).A == 0) continue;
                        Rgba fill = Rgba.Clear;
                        foreach (var (ox, oy) in new[] { (0, 1), (1, 0), (-1, 0), (0, -1) })
                        {
                            var n = At(x + ox, y + oy);
                            if (!n.Equals(ink) && (fill.A == 0 || n.Luma < fill.Luma)) fill = n;
                        }
                        if (fill.A != 0) c.Set(x, y, fill);
                    }
            }
        }

        static bool IsHeavy(PixelLook look) => look != null && !look.Referee && look.BodyResolved == PixelBody.Heavy;

        // ------------------------------------------------------------------ drawing

        /// <summary>The finished head, [column, row].</summary>
        public static Rgba[,] Draw(PixelLook look, PixelFace face, bool front, bool back)
        {
            look = look ?? new PixelLook();
            bool mask = look.Head == PixelHead.Mask && !look.Referee;
            var bare = back ? Back : front ? Front : Side;
            int top = look.Head == PixelHead.Mohawk ? 5 : 0;
            int w = bare[0].Length, h = bare.Length + top;
            var g = new char[w, h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) g[x, y] = y < top ? '.' : bare[y - top][x];

            void Lay(string[] art, int atY)
            {
                for (int y = 0; y < art.Length; y++)
                    for (int x = 0; x < art[y].Length && x < w; x++)
                        if (art[y][x] != '.' && y + atY >= 0 && y + atY < h) g[x, y + atY] = art[y][x];
            }
            void Put(int x, int y, char k) { y += top; if (x >= 0 && x < w && y >= 0 && y < h && g[x, y] != '.') g[x, y] = k; }
            void Run(int x, int y, string s) { for (int i = 0; i < s.Length; i++) if (s[i] != ' ') Put(x + i, y, s[i]); }

            // Which face: the same wrestler always gets the same one.
            int seed = (look.Trunks.R * 7 + look.Boots.G * 13 + look.Hair.B * 5 + look.Skin.R * 3 + (int)look.Head * 11 + (int)look.Archetype * 17) & 0x7FFF;
            int jaw = look.Archetype == Archetype.Powerhouse ? 1 : seed % 3;       // 0 plain, 1 square, 2 lean
            bool heavyBrow = look.Archetype == Archetype.Powerhouse || (seed / 3) % 3 == 0;
            int whiskers = look.Referee || look.Head == PixelHead.LongHair && seed % 2 == 0 ? 0 : (seed / 9) % 4; // 0 none, 1 stubble, 2 goatee, 3 beard

            if (mask)
            {
                // The hood covers everything down to the neck.
                for (int y = 0; y < (back ? 23 : 25); y++)
                    for (int x = 0; x < w; x++)
                        g[x, y + top] = g[x, y + top] == 's' ? 'b' : g[x, y + top] == 'h' ? 'B' : g[x, y + top] == 'l' ? 'p' : g[x, y + top];
                if (back)
                {
                    for (int y = 4; y < 22; y++) Run(10, y, y % 3 == 0 ? "kk" : "tt"); // lacing
                }
                else if (front)
                {
                    Run(5, 1, "tttttttttttt");
                    for (int y = 2; y < 8; y++) Run(10, y, "tt");
                    Run(3, 9, "ttttttt  ttttttt"); Run(2, 10, "tsssssst  tsssssst"); Run(2, 11, "tsssssst  tsssssst");
                    Run(2, 12, "tsssssst  tsssssst"); Run(3, 13, "tsssstt    ttsssst"); Run(4, 14, "tttt        tttt");
                    Run(6, 18, "tttttttttt"); Run(6, 19, "tsssssssst"); Run(6, 20, "tsssssssst"); Run(6, 21, "tsssssssst"); Run(7, 22, "tttttttt");
                }
                else
                {
                    Run(6, 2, "ttttttt"); Run(4, 3, "tt"); Run(13, 3, "tttt");
                    for (int y = 4; y < 12; y++) Put(4 + (y - 4) / 3, y, 't');
                    Run(9, 9, "ttttttttt tt"); Run(9, 10, "tssssssst tsst"); Run(9, 11, "tssssssst tsst");
                    Run(9, 12, "tssssssst tsst"); Run(10, 13, "tssssttt tsst"); Run(11, 14, "tttt    tt");
                    Run(14, 18, "ttttttt"); Run(14, 19, "tsssssst"); Run(14, 20, "tsssssst"); Run(14, 21, "tssssstt"); Run(15, 22, "ttttt");
                }
            }
            else
            {
                switch (look.Head)
                {
                    case PixelHead.ShortHair: Lay(back ? BackShort : front ? FrontShort : SideShort, top); break;
                    case PixelHead.LongHair: Lay(back ? BackLong : front ? FrontLong : SideLong, top); break;
                    case PixelHead.Mohawk:
                        // Clipped sides, then the crest.
                        for (int y = 3; y < 12; y++)
                            for (int x = 1; x < w - 1; x++)
                                if (g[x, y + top] == 's' && (back || (front ? x < 5 || x > w - 6 : x < 8))) g[x, y + top] = 'u';
                        Lay(back || front ? FrontCrest : SideCrest, 0);
                        break;
                    default: // bald: a shine on the crown
                        Run(front || back ? 8 : 11, 2, "llll"); Run(front || back ? 9 : 13, 3, "ll");
                        break;
                }
                if (!back && jaw == 1) // square: the jaw carries further down and out
                {
                    if (front) { Run(2, 21, "kh"); Run(18, 21, "hk"); Run(3, 22, "kh"); Run(17, 22, "hk"); Run(5, 24, "kkkhhhhhhkkk"); }
                    else { Run(17, 23, "ssssk"); Run(14, 24, "ssssssk"); Run(14, 25, "kkkkkk"); }
                }
                else if (!back && jaw == 2) // lean: a hollow under the cheekbone
                {
                    if (front) { Run(4, 17, "h"); Run(5, 18, "h"); Run(17, 17, "h"); Run(16, 18, "h"); }
                    else { Run(10, 18, "h"); Run(11, 19, "hh"); Run(12, 20, "h"); }
                }
            }

            if (!back)
            {
                if (!mask && whiskers == 1) // stubble
                    for (int y = 18; y < 25; y++)
                        for (int x = front ? 3 : 9; x < (front ? w - 3 : w - 2); x++)
                            if (g[x, y + top] == 's' && (y >= 22 || y >= 19 && (!front && x >= 14 || front && (x < 6 || x > w - 7)))) g[x, y + top] = 'u';
                if (!mask && whiskers == 3) // beard
                    for (int y = 17; y < 26; y++)
                        for (int x = 0; x < w; x++)
                        {
                            bool jawline = front ? y >= 21 || x < 5 || x > w - 6 : y >= 22 && x >= 7 || x >= 9 && x <= 12;
                            if (jawline && (g[x, y + top] == 's' || g[x, y + top] == 'h' || g[x, y + top] == 'l'))
                                g[x, y + top] = y >= 24 || (x + 2 * y) % 5 == 0 ? 'd' : 'H';
                        }
                if (front) FrontFace(Run, face, heavyBrow, mask);
                else SideFace(Run, face, heavyBrow, mask);
                if (!mask && whiskers >= 2) // moustache; a goatee adds the chin
                {
                    Run(front ? 8 : 15, 19, front ? "dddddd" : "dddddd");
                    if (whiskers == 2) { Run(front ? 10 : 17, 23, "dd"); Run(front ? 9 : 16, 24, "dddd"); }
                }
            }

            // Life size next to a wrestler's shoulders: repeat a few rows and columns that run through plain skin or hair.
            // A heavyweight gets a few more, or the head looks tiny on those shoulders.
            bool big = IsHeavy(look);
            int[] cols = front || back
                ? big ? new[] { 2, 3, 10, 11, 18, 19 } : new[] { 2, 10, 19 }
                : big ? new[] { 3, 6, 8, 16, 17, 21 } : new[] { 3, 16, 21 };
            int[] rows = big ? new[] { top + 2, top + 4, top + 7, top + 16, top + 18, top + 23 } : new[] { top + 4, top + 7, top + 16 };
            var pal = PixelWrestlerPainter.Palette(look);
            var art2 = new Rgba[w + cols.Length, h + rows.Length];
            for (int y = 0, oy = 0; y < h; y++)
                for (int again = Array.IndexOf(rows, y) >= 0 ? 2 : 1; again > 0; again--, oy++)
                    for (int x = 0, ox = 0; x < w; x++)
                        for (int twice = Array.IndexOf(cols, x) >= 0 ? 2 : 1; twice > 0; twice--, ox++)
                            art2[ox, oy] = Colour(g[x, y], pal);
            return art2;
        }

        static Rgba Colour(char k, Rgba[] pal)
        {
            switch (k)
            {
                case 'k': return pal[1];
                case 's': return pal[2];
                case 'h': return pal[3];
                case 'u': return pal[2].Mix(pal[10], 0.28f);
                case 'l': return pal[4];
                case 'c': return pal[2];
                case 't': return pal[5];
                case 'b': return pal[7];
                case 'B': return pal[8];
                case 'p': return pal[13];
                case 'H': return pal[9];
                case 'd': return pal[10];
                case 'g': return pal[9].Lighten(0.22f);
                case 'w': return pal[11];
                case 'm': return Rgba.Hex(0x5A1E24);
                case 'r': return pal[2].Mix(Rgba.Hex(0xA8323C), 0.45f);
                default: return Rgba.Clear;
            }
        }

        /// <summary>Eyes, brows and mouth of the three-quarter head: the near eye on columns 10-14, the far eye on 18-20.</summary>
        static void SideFace(Action<int, int, string> run, PixelFace face, bool heavyBrow, bool mask)
        {
            if (!mask)
                switch (face)
                {
                    case PixelFace.Angry: // low at the nose
                        run(10, 9, "kk"); run(10, 10, "kkkk"); run(13, 11, "kkk"); run(18, 11, "kk"); run(19, 10, "kk");
                        if (heavyBrow) { run(10, 8, "kk"); run(12, 9, "kk"); }
                        break;
                    case PixelFace.Hurt: case PixelFace.Sad: case PixelFace.SadShut: // drawn up at the nose
                        run(10, 11, "kk"); run(11, 10, "kkk"); run(13, 9, "kk"); run(18, 9, "kk"); run(19, 10, "kk");
                        if (heavyBrow) run(12, 9, "kk");
                        break;
                    case PixelFace.Happy:
                        run(11, 8, "kkkk"); run(10, 9, "k"); run(18, 8, "kk"); run(20, 9, "k");
                        if (heavyBrow) { run(11, 9, "kkkk"); run(18, 9, "kk"); }
                        break;
                    default:
                        run(10, 10, "kkkkkk"); run(18, 10, "kkk");
                        if (heavyBrow) { run(10, 9, "kkkkk"); run(18, 9, "kk"); }
                        break;
                }
            switch (face)
            {
                case PixelFace.Hurt: // screwed shut
                    run(10, 12, "kk"); run(12, 13, "kkk"); run(10, 14, "kk"); run(19, 12, "k"); run(18, 13, "k"); run(19, 14, "k");
                    break;
                case PixelFace.SadShut: case PixelFace.Shut:
                    run(11, 12, "hhhh"); run(11, 13, "hhhh"); run(11, 14, "kkkk"); run(18, 13, "hh"); run(18, 14, "kk");
                    break;
                case PixelFace.Happy: // creased with the grin
                    run(11, 13, "kkk"); run(10, 14, "k   k"); run(18, 13, "kk"); run(17, 14, "k  k");
                    break;
                case PixelFace.Angry:
                    run(11, 12, "kkkk"); run(11, 13, "wkkw"); run(11, 14, "hhhh"); run(18, 12, "kk"); run(18, 13, "kk");
                    break;
                default:
                    run(11, 12, "kkkk"); run(11, 13, "wkkw"); run(11, 14, "wkkw"); run(12, 15, "hh");
                    run(18, 12, "kk"); run(18, 13, "wk"); run(18, 14, "wk");
                    break;
            }
            run(22, 17, "k"); // nostril
            switch (face)
            {
                case PixelFace.Angry: // gritted teeth
                    run(15, 20, "kkkkkk"); run(14, 21, "kwwkwwk"); run(14, 22, "kwkwwkk"); run(15, 23, "kkkkk");
                    break;
                case PixelFace.Hurt: // open in a shout
                    run(16, 20, "kkkk"); run(15, 21, "kmmmmk"); run(15, 22, "kmmrmk"); run(16, 23, "kkkk");
                    break;
                case PixelFace.Sad: case PixelFace.SadShut: // held shut, the corners down
                    run(16, 21, "kkkkk"); run(15, 22, "k"); run(21, 22, "k"); run(17, 23, "hhh");
                    break;
                case PixelFace.Happy: // a wide grin
                    run(14, 19, "k     k"); run(15, 20, "kkkkk"); run(15, 21, "kwwwk"); run(16, 22, "krk"); run(17, 23, "k");
                    break;
                default:
                    run(16, 21, "kkkkk"); run(17, 22, "rrr");
                    break;
            }
        }

        static void FrontFace(Action<int, int, string> run, PixelFace face, bool heavyBrow, bool mask)
        {
            if (!mask)
                switch (face)
                {
                    case PixelFace.Angry:
                        run(4, 9, "kk"); run(4, 10, "kkkk"); run(7, 11, "kkk"); run(16, 9, "kk"); run(14, 10, "kkkk"); run(12, 11, "kkk");
                        break;
                    case PixelFace.Hurt: case PixelFace.Sad: case PixelFace.SadShut:
                        run(4, 11, "kk"); run(5, 10, "kkk"); run(7, 9, "kk"); run(16, 11, "kk"); run(14, 10, "kkk"); run(13, 9, "kk");
                        break;
                    case PixelFace.Happy:
                        run(5, 8, "kkkk"); run(13, 8, "kkkk"); run(4, 9, "k"); run(17, 9, "k");
                        break;
                    default:
                        run(4, 10, "kkkkkk"); run(12, 10, "kkkkkk");
                        if (heavyBrow) { run(4, 9, "kkkkk"); run(13, 9, "kkkkk"); }
                        break;
                }
            foreach (int x in new[] { 5, 13 })
                switch (face)
                {
                    case PixelFace.Hurt: run(x, x < 11 ? 12 : 14, "kk"); run(x + 1, 13, "kk"); run(x, x < 11 ? 14 : 12, "kk"); break;
                    case PixelFace.SadShut: case PixelFace.Shut: run(x, 12, "hhhh"); run(x, 13, "hhhh"); run(x, 14, "kkkk"); break;
                    case PixelFace.Happy: run(x + 1, 12, "kk"); run(x, 13, "k  k"); break;
                    case PixelFace.Angry: run(x, 12, "kkkk"); run(x, 13, "wkkw"); run(x, 14, "hhhh"); break;
                    default: run(x, 12, "kkkk"); run(x, 13, "wkkw"); run(x, 14, "wkkw"); break;
                }
            run(9, 17, "h  h"); // nostrils
            switch (face)
            {
                case PixelFace.Angry: run(7, 19, "kkkkkkkk"); run(6, 20, "kwwkwwkwwk"); run(6, 21, "kwkwwkwwkk"); run(7, 22, "kkkkkkkk"); break;
                case PixelFace.Hurt: run(9, 19, "kkkk"); run(8, 20, "kmmmmk"); run(8, 21, "kmrrmk"); run(9, 22, "kkkk"); break;
                case PixelFace.Sad: case PixelFace.SadShut: run(8, 20, "kkkkkk"); run(7, 21, "k      k"); run(9, 22, "hhhh"); break;
                case PixelFace.Happy: run(6, 19, "k        k"); run(7, 20, "kkkkkkkk"); run(7, 21, "kwwwwwwk"); run(8, 22, "kkkkkk"); break;
                default: run(8, 20, "kkkkkk"); run(9, 21, "rrrr"); break;
            }
        }
    }
}
