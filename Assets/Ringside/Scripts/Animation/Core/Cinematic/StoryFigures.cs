using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The two people of the story who are not wrestlers, painted by hand because the wrestlers' own model cannot be
    /// thin or old. Silas Crane: tall, narrow, upright, hands behind his back; nobody has ever thrown him. His one
    /// gesture is to look at his watch, and it comes with "one more match". The manager, fifteen years on: round
    /// shoulders, a belly, a long coat. Both face right (flip for left), feet on the origin, to the scale of
    /// <see cref="PixelLargePainter"/>.
    /// </summary>
    public static class StoryFigures
    {
        public const string Watch = "watch", Offer = "offer", Call = "call", CallFront = "call.front", CallFrontShut = "call.shut", Kneel = "kneel";

        const int W = 130, H = 200, Ox = 60, Oy = 192;
        static readonly Rgba Ink = PixelWrestlerPainter.OutlineColor;

        /// <summary>The frame a pose shows after being held a while: what a sprite cache needs to know.</summary>
        public static string Frame(string pose, long held)
        {
            if (pose == "walk") return "walk" + held / 11 % 4;
            if (pose == Watch) return held < 9 ? "watch0" : held < 18 ? "watch1" : held / 8 % 14 == 6 ? "watch3" : "watch2"; // up it comes, and now and then it glints
            return pose;
        }

        // ------------------------------------------------------------------ brushes

        static PixelCanvas New() => new PixelCanvas(W, H) { OriginX = Ox, OriginY = Oy };

        /// <summary>A limb from a to b, thick at one end and thin at the other. Feet are at y 0, up is negative.</summary>
        static void Limb(PixelCanvas c, float ax, float ay, float bx, float by, float ra, float rb, Rgba col, bool edge = true)
        {
            int n = (int)Math.Max(2, Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay)));
            for (int pass = edge ? 0 : 1; pass < 2; pass++)
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n, r = ra + (rb - ra) * k + (pass == 0 ? 1.2f : 0f);
                    c.FillEllipse(Ox + ax + (bx - ax) * k, Oy + ay + (by - ay) * k, r, r, pass == 0 ? Ink : col);
                }
        }

        static void Shape(PixelCanvas c, Rgba col, params float[] xy)
        {
            var xs = new float[xy.Length / 2]; var ys = new float[xs.Length];
            for (int i = 0; i < xs.Length; i++) { xs[i] = Ox + xy[i * 2]; ys[i] = Oy + xy[i * 2 + 1]; }
            c.FillPolygon(xs, ys, col);
        }

        static void Stroke(PixelCanvas c, Rgba col, params int[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2) c.Line(Ox + xy[i], Oy + xy[i + 1], Ox + xy[i + 2], Oy + xy[i + 3], col);
        }

        static void Head(PixelCanvas c, PixelLook look, PixelFace face, int x, int bottom, bool front, bool back)
        {
            var art = PixelLargeHeads.Draw(look, face, front, back);
            int w = art.GetLength(0), h = art.GetLength(1);
            for (int u = 0; u < w; u++)
                for (int v = 0; v < h; v++)
                    if (art[u, v].A != 0) c.Set(Ox + x - w / 2 + u, Oy + bottom - h + 1 + v, art[u, v]);
        }

        /// <summary>One dark line round the whole figure.</summary>
        static PixelCanvas Edge(PixelCanvas c)
        {
            var o = New();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = c.Get(x, y);
                    if (p.A == 0 && (c.Get(x - 1, y).A != 0 || c.Get(x + 1, y).A != 0 || c.Get(x, y - 1).A != 0 || c.Get(x, y + 1).A != 0)) p = Ink;
                    o.Set(x, y, p);
                }
            return o;
        }

        // ------------------------------------------------------------------ Silas Crane

        internal static readonly Rgba Cloth = Rgba.Hex(0x35333F), Lit = Rgba.Hex(0x545064), Fold = Rgba.Hex(0x24222C), Shoe = Rgba.Hex(0x18161E),
            Shirt = Rgba.Hex(0xE8E6EC), Tie = Rgba.Hex(0x9A1C28), Gold = Rgba.Hex(0xF2C64A);

        /// <summary>Crane in a pose: idle, walk, <see cref="Watch"/>, <see cref="Offer"/>, act-point, idle.down, idle.up, <see cref="Call"/>.</summary>
        public static PixelCanvas Crane(PixelLook look, string pose, long held)
        {
            string f = Frame(pose, held);
            if (f == "idle.down") return CraneFront(look);
            if (f == CallFront || f == CallFrontShut) return CraneFront(look, true, f == CallFrontShut ? PixelFace.Shut : PixelFace.Neutral);
            if (f == "idle.up" || f == Call) return CraneBack(look, f == Call);
            var c = New();
            var skin = look.Skin;
            // Legs: long, straight, close together.
            float nx = -5, fx = 6, nk = -5, fk = 7;
            bool lift = false;
            if (f == "walk0") { nx = -20; fx = 21; nk = -9; fk = 14; }
            else if (f == "walk1") { nx = -2; fx = 8; nk = 6; fk = 8; lift = true; }
            else if (f == "walk2") { nx = 21; fx = -20; nk = 14; fk = -8; }
            else if (f == "walk3") { nx = 7; fx = -3; nk = 7; fk = 6; }
            void Leg(float hip, float knee, float foot, float up, Rgba col)
            {
                Limb(c, hip, -88, knee, -46, 7.5f, 5.6f, col); Limb(c, knee, -46, foot, -8 - up, 5.6f, 4.6f, col, false);
                Shape(c, Shoe, foot - 6, -8 - up, foot + 5, -9 - up, foot + 14, -4 - up, foot + 15, -up, foot - 6, -up);
                Stroke(c, Lit, (int)foot + 3, -7 - (int)up, (int)foot + 10, -4 - (int)up);
            }
            Leg(5, fk, fx, f == "walk3" ? 5 : 0, Fold);
            Leg(-4, nk, nx, lift ? 5 : 0, Cloth);
            Stroke(c, Lit, -2, -72, (int)nk + 2, -46, (int)nx + 1, -14); // the crease

            bool reach = f == Offer || f == "act-point";
            if (reach) // the far arm, straight out, palm up or one finger
            {
                float hy = f == Offer ? -103 : -121, hx = f == Offer ? 40 : 43; // the offered hand is held low, to be come down to
                Limb(c, 11, -131, 24, hy + 5, 6, 5, Fold); Limb(c, 24, hy + 5, hx, hy, 5, 4, Fold, false);
                Limb(c, hx + 2, hy, hx + 4, hy, 3.4f, 3.4f, Shirt); Limb(c, hx + 7, hy, hx + 11, hy, 3.2f, 2.8f, skin);
                if (f == Offer) Limb(c, hx + 12, hy, hx + 17, hy - 1, 1.6f, 1.3f, skin); else Limb(c, hx + 12, hy - 1, hx + 21, hy - 2, 1.3f, 1f, skin);
            }
            // The jacket: square shoulders, nipped at the waist, a little skirt.
            Shape(c, Ink, -6, -145, -17, -140, -19, -118, -14, -101, -17, -72, 16, -72, 13, -101, 18, -122, 16, -139, 8, -145);
            Shape(c, Cloth, -6, -144, -16, -139, -18, -118, -13, -101, -16, -73, 15, -73, 12, -101, 17, -122, 15, -138, 8, -144);
            Shape(c, Fold, -16, -139, -18, -118, -13, -101, -16, -73, -9, -73, -8, -101, -12, -119, -11, -141);
            Shape(c, Shirt, 1, -146, 12, -145, 13, -133, 9, -109, 5, -122);
            Shape(c, Tie, 7, -143, 11, -143, 10, -137, 11, -124, 9, -112, 7, -124, 8, -137);
            Stroke(c, Lit, 0, -145, 0, -134, 4, -122, 8, -108, 9, -96); Stroke(c, Ink, 1, -145, 1, -134, 5, -122, 9, -108);
            Stroke(c, Lit, 13, -143, 15, -133, 11, -110); Stroke(c, Fold, 9, -106, 11, -74);
            c.FillRect(Ox + 8, Oy - 101, 2, 2, Gold); c.FillRect(Ox + 9, Oy - 91, 2, 2, Fold);
            Stroke(c, Shirt, -6, -125, -2, -126); Stroke(c, Tie, -5, -127, -3, -128); // the pocket square
            Stroke(c, Fold, -7, -90, 2, -91);

            if (f.StartsWith("watch", StringComparison.Ordinal))
            {
                float up = f == "watch0" ? 0.35f : f == "watch1" ? 0.75f : 1f;
                float ex = -14 + 4 * up, ey = -108 - 1 * up, wx = -10 + 27 * up, wy = -88 - 32 * up;
                Limb(c, -11, -132, ex, ey, 6.4f, 5.4f, Cloth); Limb(c, ex, ey, wx, wy, 5.4f, 4.4f, Cloth);
                Limb(c, wx + 2 * up, wy - 1, wx + 3 * up, wy - 1, 4f, 4f, Shirt);
                Limb(c, wx + 6 * up, wy - 1, wx + 11 * up, wy + 1, 3.6f, 3f, skin); Limb(c, wx + 11 * up, wy + 1, wx + 14 * up, wy + 4, 2f, 1.6f, skin, false);
                int gx = (int)(Ox + wx + 5 * up), gy = (int)(Oy + wy - 1);
                c.FillRect(gx - 2, gy - 4, 4, 9, Ink); c.FillRect(gx - 1, gy - 4, 3, 8, Gold); c.FillRect(gx, gy - 1, 2, 2, Rgba.White);
                if (f == "watch3") { c.FillRect(gx - 5, gy, 12, 1, Rgba.White); c.FillRect(gx, gy - 6, 1, 12, Rgba.White); }
                Stroke(c, Lit, -14, -131, (int)ex - 3, (int)ey);
            }
            else
            {
                // Hands behind his back.
                Limb(c, -11, -132, -20, -110, 6.4f, 5.2f, Cloth); Limb(c, -20, -110, -15, -93, 5.2f, 4.4f, Cloth, false);
                Limb(c, -15, -91, -16, -90, 3.8f, 3.8f, Shirt); Limb(c, -17, -87, -19, -85, 3.4f, 3f, skin);
                Stroke(c, Lit, -15, -132, -23, -112);
            }
            bool down = f == "watch1" || f == "watch2" || f == "watch3";
            Head(c, look, PixelFace.Neutral, down ? 7 : 5, down ? -141 : -143, false, false);
            Shape(c, Shirt, -3, -146, 9, -144, 12, -140, 5, -139, -3, -142); // the collar
            Stroke(c, Ink, -3, -141, 5, -138, 12, -139);
            return Edge(c);
        }

        static PixelCanvas CraneFront(PixelLook look, bool call = false, PixelFace face = PixelFace.Neutral)
        {
            var c = New();
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(c, s * 7, -86, s * 7, -10, 7.5f, 4.8f, Cloth); Stroke(c, Lit, s * 7, -72, s * 7, -12);
                Limb(c, s * 8, -4, s * 9, -3, 5.5f, 5f, Shoe);
                if (call && s > 0) continue;
                Limb(c, s * 19, -132, s * 24, -108, 6.2f, 5.2f, s < 0 ? Fold : Cloth); Limb(c, s * 24, -108, s * 17, -92, 5.2f, 4.4f, Fold, false);
            }
            Shape(c, Ink, -7, -146, -23, -139, -20, -118, -15, -101, -18, -72, 18, -72, 15, -101, 20, -118, 23, -139, 7, -146);
            Shape(c, Cloth, -7, -145, -22, -138, -19, -118, -14, -101, -17, -73, 17, -73, 14, -101, 19, -118, 22, -138, 7, -145);
            Shape(c, Fold, -22, -138, -19, -118, -14, -101, -17, -73, -11, -73, -9, -101, -14, -119, -16, -141);
            Shape(c, Shirt, -8, -146, 8, -146, 7, -130, 0, -106, -7, -130);
            Shape(c, Tie, -3, -143, 3, -143, 2, -137, 4, -122, 0, -110, -4, -122, -2, -137);
            Stroke(c, Tie.Shade(0.7f), -2, -137, 2, -137);
            for (int s = -1; s <= 1; s += 2)
            {
                Stroke(c, Lit, s * 9, -145, s * 14, -132, s * 9, -129, s, -104); Stroke(c, Ink, s * 8, -145, s * 8, -130, 0, -105);
                Stroke(c, Fold, s * 13, -86, s * 7, -87);
            }
            Stroke(c, Fold, 1, -104, 3, -74); c.FillRect(Ox - 1, Oy - 101, 2, 2, Gold); c.FillRect(Ox, Oy - 91, 2, 2, Fold);
            Stroke(c, Shirt, 10, -125, 15, -126); Stroke(c, Tie, 11, -127, 14, -128);
            Head(c, look, face, 0, -143, true, false);
            for (int s = -1; s <= 1; s += 2) { Shape(c, Shirt, s * 8, -147, s * 2, -141, s * 6, -138, s * 10, -143); Stroke(c, Ink, s * 2, -140, s * 6, -137, s * 10, -142); }
            if (call) // the telephone at his ear
            {
                Limb(c, 20, -131, 33, -116, 6.2f, 5.2f, Cloth); Limb(c, 33, -116, 22, -146, 5.2f, 4.2f, Cloth);
                Limb(c, 21, -149, 20, -150, 3.6f, 3.6f, Shirt); c.FillRect(Ox + 15, Oy - 171, 5, 20, Ink); c.FillRect(Ox + 16, Oy - 170, 2, 17, Rgba.Hex(0xA8D8F0));
                Limb(c, 19, -155, 18, -160, 3.4f, 3f, look.Skin);
            }
            return Edge(c);
        }

        static PixelCanvas CraneBack(PixelLook look, bool call)
        {
            var c = New();
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(c, s * 7, -86, s * 7, -10, 7.5f, 4.8f, Cloth); Stroke(c, Fold, s * 5, -70, s * 6, -12);
                Limb(c, s * 8, -4, s * 8, -3, 5f, 4.6f, Shoe);
            }
            Head(c, look, PixelFace.Neutral, 0, -143, false, true);
            Shape(c, Shirt, -7, -147, 7, -147, 8, -142, -8, -142);
            Shape(c, Cloth, -7, -144, -22, -138, -19, -118, -14, -101, -17, -73, 17, -73, 14, -101, 19, -118, 22, -138, 7, -144);
            Shape(c, Fold, 22, -138, 19, -118, 14, -101, 17, -73, 11, -73, 9, -101, 14, -119, 16, -141);
            Stroke(c, Fold, 0, -141, 0, -92); Stroke(c, Ink, 0, -91, 0, -73); Stroke(c, Lit, -18, -138, -8, -143);
            for (int s = -1; s <= 1; s += 2)
            {
                if (call && s > 0) // the telephone at his ear
                {
                    Limb(c, 19, -132, 30, -121, 6.2f, 5.2f, Cloth); Limb(c, 30, -121, 20, -148, 5.2f, 4.2f, Cloth);
                    Limb(c, 19, -151, 18, -152, 3.6f, 3.6f, Shirt); Limb(c, 17, -156, 16, -158, 3.6f, 3.2f, look.Skin);
                    c.FillRect(Ox + 13, Oy - 169, 4, 17, Ink); c.FillRect(Ox + 14, Oy - 168, 2, 14, Rgba.Hex(0xA8D8F0));
                    continue;
                }
                Limb(c, s * 19, -132, s * 24, -110, 6.2f, 5.2f, Cloth);
                if (call) { Limb(c, s * 24, -110, s * 22, -90, 5.2f, 4.2f, Cloth); Limb(c, s * 22, -84, s * 22, -82, 3.6f, 3f, look.Skin); continue; }
                Limb(c, s * 24, -110, s * 8, -93, 5.2f, 4.2f, Cloth); Limb(c, s * 6, -92, s * 5, -91, 3.8f, 3.8f, Shirt); Limb(c, s * 2, -89, s, -88, 3.6f, 3.4f, look.Skin);
            }
            return Edge(c);
        }

        // ------------------------------------------------------------------ the manager

        /// <summary>The manager as an old partner: idle, walk or <see cref="Kneel"/>. Only ever drawn as a shape against the light.</summary>
        public static PixelCanvas Manager(PixelLook look, string pose, long held)
        {
            string f = Frame(pose, held);
            var c = New();
            var coat = Rgba.Hex(0x3C4048);
            if (f == Kneel)
            {
                // Slowly down on one knee, a hand on the other.
                Limb(c, -8, -42, 22, -40, 9, 8, coat); Limb(c, 22, -40, 21, -8, 7, 5, coat); Shape(c, coat, 14, -8, 26, -9, 35, -4, 35, 0, 14, 0);
                Limb(c, -10, -36, -6, -8, 9, 7, coat); Limb(c, -6, -7, -32, -5, 6, 5, coat);
                Shape(c, coat, -4, -98, -18, -92, -25, -74, -24, -46, -34, -4, -2, -3, 6, -36, 20, -46, 19, -66, 14, -84, 8, -95);
                Limb(c, -8, -86, 4, -62, 8, 6.5f, coat); Limb(c, 4, -62, 20, -48, 6.5f, 5, coat);
                Head(c, look, PixelFace.Neutral, 11, -92, false, false);
                return Edge(c);
            }
            float nx = -6, fx = 7; // short steps
            if (f == "walk0") { nx = -14; fx = 14; } else if (f == "walk2") { nx = 14; fx = -13; } else if (f == "walk1" || f == "walk3") { nx = 2; fx = 5; }
            foreach (float x in new[] { fx, nx })
            {
                Limb(c, x * 0.6f, -60, x, -8, 9, 6.5f, coat);
                Shape(c, coat, x - 7, -9, x + 6, -10, x + 15, -4, x + 15, 0, x - 7, 0);
            }
            // Head forward, a round back, the belly in front, and the coat hanging off all of it down to the knee.
            Shape(c, coat, 1, -133, -10, -130, -20, -121, -25, -106, -25, -84, -23, -60, -26, -36, 20, -35, 21, -60, 25, -76, 23, -91, 17, -106, 15, -122, 10, -131);
            Limb(c, -10, -119, -17, -91, 8, 7, coat); Limb(c, -17, -91, -9, -68, 7, 5.5f, coat); Limb(c, -8, -64, -7, -61, 4.5f, 4.5f, coat);
            Head(c, look, PixelFace.Neutral, 11, -128, false, false);
            return Edge(c);
        }
    }
}
