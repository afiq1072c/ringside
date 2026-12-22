using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The pictures on the pre-match screen (the Tale of the Tape): a fight poster on a 320x180 canvas, shown at 6x on
    /// a 1920x1080 stage. The venue is printed in each corner's colour, the two sides stand life-size and cut off at
    /// the hips, and a measuring tape hangs from a video screen between them to carry the numbers. Pure C#; the texts and controls are
    /// laid over it by TaleOfTheTapeScreen with the measures in <see cref="FightPosterLayout"/>.
    /// </summary>
    public static class FightPosterArt
    {
        public const int Width = 320, Height = 180;
        /// <summary>Rows of picture above the panel with the texts.</summary>
        public const int StageHeight = 117;
        /// <summary>One side's picture: wide enough for two partners, reaching a little into the middle.</summary>
        public const int CornerWidth = 150;
        public const int TapeCanvasWidth = 96;
        /// <summary>
        /// Extra backdrop around the 320x180 poster, so that wide and tall windows show venue instead of bars: enough
        /// for any shape from about 6:5 to 8:3.
        /// </summary>
        public const int BleedX = 80, BleedTop = 34, BleedBottom = 56;
        /// <summary>The tape itself, and where it comes out from under the video screen.</summary>
        public const int TapeWidth = 28, TapeTop = ScreenTop + ScreenHeight + CaptionHeight;

        static readonly Rgba Ink = Rgba.Hex(0x140E1C), Paper = Rgba.Hex(0xFFF7EB);
        static readonly Rgba[] RedPrint = { Rgba.Hex(0x22060F), Rgba.Hex(0x5E1018), Rgba.Hex(0xA32222), Rgba.Hex(0xD8492E) };
        static readonly Rgba[] BluePrint = { Rgba.Hex(0x070B26), Rgba.Hex(0x12265E), Rgba.Hex(0x1F4AA0), Rgba.Hex(0x3C86D0) };
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>The middle strip leans: its left edge at row y (the right edge is <see cref="StripWidth"/> further).</summary>
        static int StripLeft(int y) => 122 - y * 16 / Height;
        const int StripWidth = 84;

        /// <summary>
        /// The venue in four flat inks a side, red for the left corner and blue for the right, split by a torn dark strip.
        /// The poster's own 320x180 starts at (<see cref="BleedX"/>, <see cref="BleedTop"/>).
        /// </summary>
        public static PixelCanvas Backdrop(int tier, ArenaVenue venue)
        {
            var src = PixelArenaPainter.CloseRing(Math.Max(0, Math.Min(3, tier)), venue);
            var c = new PixelCanvas(Width + BleedX * 2, BleedTop + Height + BleedBottom);
            // Stretch each picture over the inks it has: a dark arena and a bright yard should both read.
            const int ox = BleedX, oy = BleedTop;
            var lumas = new List<int>(Width * StageHeight);
            for (int y = 0; y < StageHeight; y++) for (int x = 0; x < Width; x++) lumas.Add(src.Get(x + ox, y + oy).Luma);
            lumas.Sort();
            int lo = lumas[lumas.Count / 20], hi = Math.Max(lo + 1, lumas[lumas.Count * 19 / 20]);
            for (int y = -BleedTop; y < Height + BleedBottom; y++)
            {
                int tornL = StripLeft(y) + Tear(y, 1), tornR = StripLeft(y) + StripWidth + Tear(y, 2);
                for (int x = -BleedX; x < Width + BleedX; x++)
                {
                    if (x >= tornL && x < tornR) { c.Set(x + ox, y + oy, x < tornL + 2 || x >= tornR - 2 ? Paper : Ink); continue; }
                    var inks = x < tornL ? RedPrint : BluePrint;
                    float k = (src.Get(x + ox, Math.Min(y, StageHeight) + oy).Luma - lo) / (float)(hi - lo) * 2.6f;
                    int step = (int)Math.Floor(k + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f);
                    c.Set(x + ox, y + oy, inks[Math.Max(0, Math.Min(3, step))]);
                }
            }
            return c;
        }

        /// <summary>A ragged paper edge, two pixels either way.</summary>
        static int Tear(int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(y / 2 * 374761393 + seed * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (int)((h >> 16) % 4) - 2;
            }
        }

        /// <summary>
        /// One side of the poster, facing the middle: the wrestler, or two partners with the second a step behind.
        /// <paramref name="right"/> mirrors it for the blue corner.
        /// </summary>
        public static PixelCanvas Corner(IList<PixelLook> team, Stakes stakes, bool right)
        {
            var c = new PixelCanvas(CornerWidth, StageHeight);
            bool tag = team.Count > 1;
            if (tag) Stand(c, team[1], stakes, 34, 194, true);
            Stand(c, team[0], stakes, tag ? 88 : 72, 201, false);
            if (!right) return c;
            var m = new PixelCanvas(c.Width, c.Height);
            m.Draw(c, 0, 0, true);
            return m;
        }

        static void Stand(PixelCanvas c, PixelLook look, Stakes stakes, int x, int feetY, bool behind)
        {
            string pose = PoseFor(look.Archetype, stakes);
            var sp = PixelLargePainter.Paint(look, pose);
            if (sp == null) // the large frames are missing: the match sprite at whole-number scale
            {
                var small = PixelWrestlerPainter.Paint(look, "ready");
                sp = small.Upscale(4);
                sp.OriginX = small.OriginX * 4; sp.OriginY = small.OriginY * 4;
            }
            sp = Rim(sp);
            // A raised fist may cross the torn edge but never cover the numbers.
            sp.OpaqueBounds(out _, out _, out var reach, out _);
            x -= Math.Max(0, x - sp.OriginX + reach - Reach);
            if (behind)
                for (int i = 0; i < sp.Pixels.Length; i++)
                    if (sp.Pixels[i].A != 0) sp.Pixels[i] = sp.Pixels[i].Shade(0.74f);
            c.Draw(sp, x - sp.OriginX, feetY - sp.OriginY);
        }

        /// <summary>How far into the middle a corner's picture may come, in canvas columns.</summary>
        public const int Reach = 121;

        /// <summary>Light from the ring on the top and front edges, thinner than the cutscenes' because this is a closer shot.</summary>
        static PixelCanvas Rim(PixelCanvas s)
        {
            var c = new PixelCanvas(s.Width, s.Height) { OriginX = s.OriginX, OriginY = s.OriginY };
            var light = Rgba.Hex(0xFFE7B8);
            for (int y = 0; y < s.Height; y++)
                for (int x = 0; x < s.Width; x++)
                {
                    var p = s.Get(x, y);
                    bool lit = p.A != 0 && !p.Equals(PixelWrestlerPainter.OutlineColor) && (s.Get(x, y - 2).A == 0 || s.Get(x + 2, y).A == 0);
                    c.Pixels[y * s.Width + x] = lit ? p.Mix(light, 0.42f) : p;
                }
            return c;
        }

        /// <summary>A stare-down when it matters; otherwise each style stands its own way.</summary>
        public static string PoseFor(Archetype a, Stakes stakes)
        {
            if (stakes == Stakes.Title || stakes == Stakes.Grudge) return PixelCutsceneArt.ActStare;
            return a == Archetype.Showman ? "flex" : a == Archetype.Powerhouse ? PixelCutsceneArt.ActStare : "ready";
        }

        /// <summary>
        /// The middle: a video screen for the signature moves (the picture itself is live, see <see cref="SignatureReel"/>)
        /// with a caption bar under it, and the marked yellow tape hanging from it. The frame is gold in a title match and
        /// wrapped in barbed wire in a hardcore match.
        /// </summary>
        public static PixelCanvas Tape(Stakes stakes, MatchStipulation rules)
        {
            var c = new PixelCanvas(TapeCanvasWidth, StageHeight);
            const int mid = TapeCanvasWidth / 2, left = mid - TapeWidth / 2;
            var tape = Rgba.Hex(0xF7CB3E); var edge = Rgba.Hex(0xB9821C);
            c.FillRect(left - 1, TapeTop, TapeWidth + 2, StageHeight, Ink);
            c.FillRect(left, TapeTop, TapeWidth, StageHeight, tape);
            c.FillRect(left, TapeTop, 1, StageHeight, tape.Lighten(0.5f));
            c.FillRect(left + TapeWidth - 1, TapeTop, 1, StageHeight, edge);
            for (int y = TapeTop + 1, i = 0; y < StageHeight; y += 2, i++)
            {
                int len = i % 6 == 0 ? 4 : i % 3 == 0 ? 2 : 1;
                c.FillRect(left, y, len, 1, Ink); c.FillRect(left + TapeWidth - len, y, len, 1, Ink);
            }
            var rim = stakes == Stakes.Title ? Rgba.Hex(0xE0A92E) : Rgba.Hex(0x8F8AA0);
            int x0 = mid - ScreenWidth / 2 - 2, w = ScreenWidth + 4, h = ScreenHeight + CaptionHeight + 4;
            c.FillRect(x0 - 1, ScreenTop - 3, w + 2, h + 2, Ink);
            c.FillRect(x0, ScreenTop - 2, w, h, rim);
            c.FillRect(x0, ScreenTop - 2, w, 1, rim.Lighten(0.5f));
            c.FillRect(x0, ScreenTop + h - 3, w, 1, rim.Shade(0.6f));
            c.FillRect(x0 + 1, ScreenTop - 1, w - 2, h - 2, Ink);
            if (rules == MatchStipulation.Hardcore)
                for (int y = ScreenTop - 1, i = 0; y < ScreenTop + h - 3; y++, i++)
                    foreach (int x in new[] { x0, x0 + w - 1 })
                    {
                        c.Set(x + (i % 4 < 2 ? 0 : 1) - (x == x0 ? 1 : 0), y, Paper);
                        if (i % 7 == 3) c.FillRect(x - 1, y, 3, 1, Paper);
                    }
            return c;
        }

        /// <summary>The video screen's picture (one canvas pixel here is two of the clip's) and the caption bar under it.</summary>
        public const int ScreenTop = 25, ScreenWidth = SignatureReel.Width / 2, ScreenHeight = SignatureReel.Height / 2, CaptionHeight = 7;
    }

    /// <summary>Where the texts and controls go on the 1920x1080 stage, and how big the words are. Shared with the offline preview.</summary>
    public static class FightPosterLayout
    {
        public const int StageWidth = 1920, StageHeight = 1080, Pixel = 6;
        public const int Margin = 48;
        /// <summary>Where the backdrop reaches past the stage, and its whole size there.</summary>
        public const int BleedX = FightPosterArt.BleedX * Pixel, BleedTop = FightPosterArt.BleedTop * Pixel,
            BackWidth = StageWidth + BleedX * 2, BackHeight = BleedTop + StageHeight + FightPosterArt.BleedBottom * Pixel;
        /// <summary>Top of the text panel (the bottom of the picture).</summary>
        public const int PanelTop = FightPosterArt.StageHeight * Pixel;
        /// <summary>The five numbers along the tape.</summary>
        public const int RowTop = 472, RowHeight = 46, TapeSide = 116;
        /// <summary>The video screen's picture and its caption.</summary>
        public const int ScreenW = FightPosterArt.ScreenWidth * Pixel, ScreenH = FightPosterArt.ScreenHeight * Pixel, ScreenX = (StageWidth - ScreenW) / 2,
            ScreenY = FightPosterArt.ScreenTop * Pixel, CaptionY = ScreenY + ScreenH, CaptionH = FightPosterArt.CaptionHeight * Pixel;
        public const int NameWidth = 640, NameBottom = PanelTop - 8;
        public const int InfoTop = PanelTop + 16, OddsTop = 822, OddsHeight = 44;
        public const int PlanTop = 916, PlanHeight = 112, PlanWidth = 278, PlanGap = 10, BellWidth = 372;

        /// <summary>
        /// A side's name in at most two lines: partners get one each, a long single name breaks at the space nearest
        /// its middle.
        /// </summary>
        public static List<string> NameLines(IList<string> names)
        {
            var lines = new List<string>();
            if (names.Count > 1)
            {
                for (int i = 0; i < names.Count; i++) lines.Add((i > 0 ? "& " : "") + names[i].Trim().ToUpperInvariant());
                return lines;
            }
            string n = names[0].Trim().ToUpperInvariant();
            int cut = -1;
            if (n.Length > 13)
                for (int i = 1; i < n.Length - 1; i++)
                    if (n[i] == ' ' && (cut < 0 || Math.Abs(i - n.Length / 2) < Math.Abs(cut - n.Length / 2))) cut = i;
            if (cut < 0) lines.Add(n);
            else { lines.Add(n.Substring(0, cut).TrimEnd()); lines.Add(n.Substring(cut + 1).TrimStart()); }
            return lines;
        }

        /// <summary>The largest size at which the longest line still fits <see cref="NameWidth"/> (the display face is about 0.42 wide per letter).</summary>
        public static int NameSize(IList<string> lines)
        {
            int longest = 1;
            foreach (var l in lines) longest = Math.Max(longest, l.Length);
            int most = lines.Count == 1 ? 124 : 88;
            return Math.Max(34, Math.Min(most, (int)(NameWidth / (longest * 0.44f))));
        }

        /// <summary>The headline: what kind of match this is, in one line.</summary>
        public static string Headline(MatchConfig cfg, string billing)
        {
            string stakes = billing ?? (cfg.Stakes == Stakes.Title ? "TITLE MATCH" : cfg.Stakes == Stakes.Grudge ? "GRUDGE MATCH"
                : cfg.Stakes == Stakes.TournamentEarly ? "TOURNAMENT MATCH" : cfg.Stakes == Stakes.TournamentLate ? "TOURNAMENT, LATE ROUND"
                : cfg.Stipulation != MatchStipulation.Standard ? "MATCH" : cfg.IsTag ? "TAG TEAM MATCH" : "SINGLES MATCH");
            switch (cfg.Stipulation)
            {
                case MatchStipulation.TwoOutOfThreeFalls: return stakes == "MATCH" ? "2 OUT OF 3 FALLS" : "2 OUT OF 3 FALLS " + stakes;
                case MatchStipulation.Hardcore: return "HARDCORE " + stakes;
                case MatchStipulation.IronMan: return "IRON MAN " + stakes;
                default: return stakes;
            }
        }

        /// <summary>The building, and the size of the promotion when the name doesn't already say it.</summary>
        public static string Place(MatchConfig cfg)
        {
            string[] tiers = { "Backyard", "Regional indies", "Mid-size promotion", "Big promotion" };
            string tier = tiers[Math.Max(0, Math.Min(3, cfg.Tier))];
            if (string.IsNullOrEmpty(cfg.ArenaName)) return tier;
            if (cfg.Venue != ArenaVenue.ByTier || cfg.ArenaName.IndexOf(tier, StringComparison.OrdinalIgnoreCase) >= 0) return cfg.ArenaName;
            return cfg.ArenaName + ", " + char.ToLowerInvariant(tier[0]) + tier.Substring(1);
        }

        /// <summary>The rules in a sentence, or "" for an ordinary match.</summary>
        public static string Rules(MatchStipulation s)
        {
            switch (s)
            {
                case MatchStipulation.TwoOutOfThreeFalls: return "First to win two falls.";
                case MatchStipulation.Hardcore: return "No disqualification. Chairs and tables are legal.";
                case MatchStipulation.IronMan: return "Most falls when time runs out wins.";
                default: return "";
            }
        }

        /// <summary>The five tape rows: label and each side's number (the average of a team).</summary>
        public static List<(string label, int a, int b)> Rows(MatchConfig cfg)
        {
            int Avg(List<WrestlerSnapshot> t, Func<WrestlerSnapshot, int> f)
            {
                double s = 0; foreach (var w in t) s += f(w);
                return (int)Math.Round(s / Math.Max(1, t.Count), MidpointRounding.AwayFromZero);
            }
            (string, int, int) R(string label, Func<WrestlerSnapshot, int> f) => (label, Avg(cfg.TeamA, f), Avg(cfg.TeamB, f));
            return new List<(string label, int a, int b)>
            {
                R("POWER", w => w.Power), R("SPEED", w => w.Speed), R("TOUGHNESS", w => w.Toughness),
                R("CHARISMA", w => w.Charisma), R("STAMINA", w => w.Stamina),
            };
        }
    }
}
