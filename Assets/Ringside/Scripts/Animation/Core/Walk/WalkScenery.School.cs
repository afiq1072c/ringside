using System;
using Ringside.Animation;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    public static partial class WalkScenery
    {
        /// <summary>The player's own wrestling school: the wall by the coach has been knocked through, and behind it is a second
        /// hall. Step 1 has mats and students, step 2 a ring for them, step 3 the founder's name over the arch and a wall of graduates.</summary>
        static void School(PixelCanvas c, int coach, Style s, int step, string name)
        {
            const int W = 126, Top = 34, Back = 158; // Back: where the far hall's wall meets its floor
            int x = coach + 18, cx = x + W / 2;
            Box(c, x - 6, Top - 6, W + 12, Floor - Top + 8, Rgba.Hex(0x4A3C40)); // the raw edge of the wall, dressed in stone
            for (int y = Top; y < Floor; y += 16) { c.FillRect(x - 5, y, 5, 2, Ink); c.FillRect(x + W, y + 8, 5, 2, Ink); }

            // the hall behind, lighter than this one: it is new
            var wall = Rgba.Hex(0xB8B4AC); var low = s.Stripe.Mix(Rgba.Hex(0x3A4A60), 0.45f);
            c.FillRect(x, Top, W, Back - Top, wall);
            c.FillRect(x, 120, W, Back - 120, low); c.FillRect(x, 118, W, 2, Ink);
            c.FillRect(x, Back, W, Floor - Back, Rgba.Hex(0x7A6A5A)); c.FillRect(x, Back, W, 2, Ink);
            foreach (int lx in new[] { x + 14, x + 76 }) { c.FillRect(lx, Top + 5, 36, 4, Rgba.White); c.FillEllipse(lx + 18, Top + 10, 30, 12, new Rgba(255, 250, 225, 46), true); }

            if (step >= 3) // graduates, framed
                for (int i = 0; i < 6; i++)
                {
                    int px = x + 9 + i * 19;
                    Box(c, px, 62, 14, 18, Rgba.Hex(0xC8A040)); c.FillRect(px + 3, 65, 8, 12, Rgba.Hex(0x3A4660));
                    c.FillEllipse(px + 7, 69, 2.5f, 3, Rgba.Hex(new[] { 0xE8B890, 0x7A4A30, 0xF0C8A0, 0xB07850, 0xE0AC84, 0xD8A070 }[i])); c.FillRect(px + 4, 73, 6, 4, i % 2 == 0 ? Red : Blue.Lighten(0.2f));
                }

            if (step >= 2) SchoolRing(c, cx, s);
            else
            {
                Poly(c, Ink, cx - 52, 166, cx + 52, 166, cx + 60, 186, cx - 60, 186);
                Poly(c, Rgba.Hex(0x2F5C98), cx - 50, 168, cx + 50, 168, cx + 57, 184, cx - 57, 184);
            }
            var kit = Rgba.Hex(0x2E7A52); // the school's green
            if (step >= 2) { Student(c, cx - 14, 147, kit, 0, "lockup", true); Student(c, cx + 14, 147, Rgba.Hex(0xE8E4D8), 1, "lockup", false); }
            else { Student(c, cx - 15, 178, kit, 0, "ready", true); Student(c, cx + 15, 178, Rgba.Hex(0xE8E4D8), 1, "ready", false); }
            if (step >= 2) { Student(c, x + 14, 189, kit, 2, "idle", true); Student(c, x + W - 14, 189, kit, 3, "idle", false); }

            // the arch throws a little shade into its own opening
            c.FillRect(x, Top, W, 4, Ink.WithAlpha(110), true); c.FillRect(x, Top, 4, Floor - Top, Ink.WithAlpha(90), true);
            if (step < 3) { Sign(c, cx, 14, "WRESTLING SCHOOL", Rgba.Hex(0x2E7A52), Paper); return; }
            string over = SchoolName(name);
            int w = Math.Max(TextWidth(over), TextWidth("WRESTLING SCHOOL")) + 20;
            Box(c, cx - w / 2, 3, w, 27, Rgba.Hex(0x22301F));
            c.FillRect(cx - w / 2 + 2, 5, w - 4, 1, Rgba.Hex(0xE0B040)); c.FillRect(cx - w / 2 + 2, 27, w - 4, 1, Rgba.Hex(0xE0B040));
            Text(c, cx - TextWidth(over) / 2, 8, over, Rgba.Hex(0xFFE08A));
            Text(c, cx - TextWidth("WRESTLING SCHOOL") / 2, 18, "WRESTLING SCHOOL", Paper);
        }

        /// <summary>The founder's name as the sign can hold it, in the letters it has.</summary>
        static string SchoolName(string name)
        {
            name = (name ?? "").ToUpperInvariant();
            if (name.Length > 18) name = name.Substring(name.LastIndexOf(' ') + 1);
            var sb = new System.Text.StringBuilder();
            foreach (char ch in name) if (sb.Length < 18 && Font.ContainsKey(ch)) sb.Append(ch);
            return sb.ToString().Trim();
        }

        static void SchoolRing(PixelCanvas c, int cx, Style s)
        {
            const int Half = 46, Deck = 146;
            Box(c, cx - Half - 3, Deck, 2 * Half + 6, 24, Rgba.Hex(0x1E4A36));
            c.FillRect(cx - Half - 1, Deck + 1, 2 * Half + 2, 3, Rgba.Hex(0xD8DCE0));
            foreach (int px in new[] { cx - Half - 3, cx + Half - 2 }) Box(c, px, 100, 6, Deck - 98, Rgba.Hex(0x7E8294));
            foreach (int y in new[] { 107, 119, 131 }) { c.FillRect(cx - Half + 3, y, 2 * Half - 5, 2, Rgba.Hex(0xE8E4D8)); c.FillRect(cx - Half + 3, y + 2, 2 * Half - 5, 1, Ink); }
        }

        /// <summary>One small trainee, feet at (x, y).</summary>
        static void Student(PixelCanvas c, int x, int y, Rgba kit, int who, string pose, bool facesRight)
        {
            var skins = new[] { 0xE8B890, 0x8A5636, 0xF0C8A0, 0xC08A60 };
            var hair = new[] { 0x3A2414, 0x18141C, 0xB0502A, 0x4A3020 };
            var look = new PixelLook
            {
                Skin = Rgba.Hex(skins[who % 4]), Hair = Rgba.Hex(hair[who % 4]), Trunks = kit, Boots = Rgba.Hex(0x2A2632), Tights = who % 2 == 0, Singlet = who % 2 == 1,
                Archetype = who % 2 == 0 ? Ringside.Sim.Archetype.HighFlyer : Ringside.Sim.Archetype.Technician, Head = who % 4 == 1 ? PixelHead.LongHair : PixelHead.ShortHair,
            };
            var p = PixelWrestlerPainter.Paint(look, PixelPoseMap.SpriteFor(pose));
            c.Draw(p, x - (facesRight ? p.OriginX : p.Width - 1 - p.OriginX), y - p.OriginY, !facesRight);
        }
    }
}
