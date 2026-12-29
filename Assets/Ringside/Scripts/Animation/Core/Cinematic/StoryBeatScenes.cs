using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>The pictures of the short scenes between the chapters (Career/Story/StoryBeats): one each.</summary>
    public static partial class StoryScenes
    {
        static readonly Rgba DutchCoat = Rgba.Hex(0x6E5236), DutchHair = Rgba.Hex(0x8C8680), Cash = Rgba.Hex(0x9AB888), Paper = Rgba.Hex(0xECE6D6);
        static PixelLook DutchLook => new PixelLook { Skin = Rgba.Hex(0xD8A484), Hair = DutchHair, Trunks = DutchCoat, Boots = Rgba.Hex(0x2A2420), Head = PixelHead.ShortHair, Body = PixelBody.Heavy };

        static StoryScenes()
        {
            foreach (var kv in BeatShots) Shots.Add(kv.Key, kv.Value);
            foreach (var kv in HeirShots) Shots.Add(kv.Key, kv.Value);
        }

        static Dictionary<string, Action<CineScene, CineCast>> BeatShots => new Dictionary<string, Action<CineScene, CineCast>>
        {
            // ---------------------------------------------------------------- the dojo
            ["beat_mop"] = (s, k) =>
            {
                s.SetName = "Dojo";
                s.Add(k.Player).At(0f, 196f, F, PixelCutsceneArt.ActHelpUp);
                Older(s).At(0f, 392f, 254f, "idle", true);
                s.Front = (c, t) =>
                {
                    int x = 284 + (int)(13 * Sin(t * 2.2f)); // the head of the mop goes back and forth on the mat
                    for (int i = -1; i <= 2; i++) c.Line(240 + i, 146, x + i, 246, i == -1 || i == 2 ? Rgba.Hex(0x140E1C) : Rgba.Hex(0xB08A5A));
                    c.FillEllipse(x + 2, 248, 17, 6, Rgba.Hex(0x140E1C)); c.FillEllipse(x + 2, 247, 15, 4, Rgba.Hex(0xD8D4C8));
                    c.FillEllipse(262, 252, 60, 5, new Rgba(220, 236, 255, 40), true);
                    StoryArt.Bucket(c, 120, 256);
                };
            },
            ["beat_dojo_name"] = (s, k) =>
            {
                s.SetName = "Dojo";
                s.Add(k.Player).At(0f, 196f, F, "ready").At(3.4f, 196f, F, "idle");
                var old = s.Add(new PixelLook { Skin = Rgba.Hex(0xD0A080), Hair = Rgba.Hex(0xD8D4CC), Trunks = Rgba.Hex(0x3A4A58), Boots = Rgba.Hex(0xE8E4DC), Head = PixelHead.ShortHair, Body = PixelBody.Standard });
                old.Outfit = PixelOutfit.Tracksuit; old.At(0f, 304f, F, PixelCutsceneArt.ActPoint, true).At(2.8f, 304f, F, "idle", true);
                Older(s).At(0f, 66f, 252f, "idle");
            },
            ["beat_dojo_night"] = (s, k) =>
            {
                s.SetName = "dark:dojo_late"; s.Bench = (206, (int)F);
                var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 220f, F, PixelCutsceneArt.ActSit);
                Older(s).At(0f, 330f, 254f, "idle", true);
                s.Behind = (c, t) => c.FillPolygon(new[] { 150f, 250f, 340f, 120f }, new[] { 0f, 0f, 264f, 264f }, new Rgba(180, 206, 255, 34), true); // the moon through a high window
            },

            // ---------------------------------------------------------------- the road
            ["beat_van"] = (s, k) => VanShot(s, k, true, false),
            ["beat_van_two"] = (s, k) => VanShot(s, k, false, false),
            ["beat_van_kid"] = (s, k) => VanShot(s, k, false, true),
            ["beat_pay"] = (s, k) =>
            {
                s.SetName = "LockerRoom";
                s.Add(k.Player).At(0f, 196f, F, "idle").At(0.8f, 196f, F, PixelCutsceneArt.ActHelpUp);
                Older(s).At(0f, 312f, F, "idle", true);
                s.Front = (c, t) => { if (t > 0.9f) for (int i = 0; i < 3; i++) StoryArt.Note(c, 236 + i * 3, 166 - i * 3, 20, 10, Cash); };
            },
            ["beat_tape"] = (s, k) =>
            {
                s.SetName = "black";
                var film = StoryArt.Tape(Theo(k));
                var gear = k.Player.Trunks; var hair = HairFromBehind(k.Player);
                PixelCanvas front = null;
                s.Front = (c, t) =>
                {
                    StoryArt.Television(c, film, t);
                    if (front == null)
                    {
                        front = new PixelCanvas(c.Width, c.Height);
                        StoryArt.SeatedBack(front, 168, 284, MyCoat, MyHair); StoryArt.SeatedBack(front, 322, 284, gear, hair);
                        StoryArt.Recolour(front, p => p.Shade(0.42f).Mix(Rgba.Hex(0x223048), 0.25f));
                    }
                    c.Draw(front, 0, 0);
                };
            },

            // ---------------------------------------------------------------- the back yards
            ["beat_programme"] = (s, k) =>
            {
                s.SetName = "Backyard";
                var p = s.Add(k.Player); p.At(0f, 176f, F, "idle");
                Older(s).At(0f, 82f, 254f, "idle");
                var fan = s.Add(new PixelLook { Skin = Rgba.Hex(0xC89878), Hair = Rgba.Hex(0xC8C4BC), Trunks = Rgba.Hex(0x4E6A58), Boots = Rgba.Hex(0x3A3028), Head = PixelHead.ShortHair, Body = PixelBody.Standard });
                fan.Outfit = PixelOutfit.Tracksuit; fan.At(0f, 306f, F, PixelCutsceneArt.ActHelpUp, true);
                s.Front = (c, t) => { StoryArt.Note(c, 244, 126, 24, 32, Paper);
                    c.FillPolygon(new[] { 256f, 263f, 256f, 249f }, new[] { 129f, 137f, 148f, 137f }, StoryArt.KiteRed); c.Line(249, 154, 257, 152, Rgba.Hex(0x3A3A58)); };
            },
            ["beat_back_row"] = (s, k) =>
            {
                s.SetName = "Backyard"; s.Fx = CineFx.Rain;
                PixelCanvas small = null, watch = null; bool[] rope = null;
                s.Behind = (c, t) =>
                {
                    // He stands with the crowd, on the far side of the ropes: smaller, and the ropes run in front of him.
                    const int X = 356, Feet = 184, Apron = 158, X0 = 300, W = 110;
                    if (small == null)
                    {
                        small = StoryArt.Shrink(StoryFigures.Crane(Crane, "idle", 0), 0.7f); watch = StoryArt.Shrink(StoryFigures.Crane(Crane, StoryFigures.Watch, 60), 0.7f);
                        rope = new bool[W * Apron];
                        bool Green(int x, int y) { if (y < 0) return false; var q = c.Get(x, y); return q.G > q.R * 1.8f && q.G > q.B * 1.8f; }
                        for (int y = 0; y < Apron; y++) for (int x = 0; x < W; x++) rope[y * W + x] = Green(X0 + x, y) || Green(X0 + x, y - 1) || Green(X0 + x, y + 1);
                    }
                    var him = t % 9f > 4.6f ? watch : small;
                    for (int y = 0; y < him.Height; y++)
                        for (int x = 0; x < him.Width; x++)
                        {
                            var q = him.Get(x, y); int px = X + him.OriginX - x, py = Feet - him.OriginY + y; // turned to face the ring
                            if (q.A > 0 && py >= 0 && py < Apron && px >= X0 && px < X0 + W && !rope[py * W + px - X0]) c.Set(px, py, q);
                        }
                };
                var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 150f, F, "idle");
                Older(s).At(0f, 74f, 254f, "idle");
            },
            ["beat_boots_on"] = (s, k) =>
            {
                s.SetName = "LockerRoom"; s.Bench = (330, (int)F);
                var his = Dad(k.Player); his.Trunks = k.Player.Trunks; his.Boots = StoryArt.KiteRed;
                s.Add(his).At(0f, 214f, F, "idle.down").At(6f, 214f, F, "idle");
                Older(s).At(0f, 440f, 254f, "walk", true).At(5.4f, 356f, 254f, "idle", true);
            },

            // ---------------------------------------------------------------- Crane takes something
            ["beat_new_boots"] = (s, k) =>
            {
                s.SetName = "LockerRoom"; s.Bench = (156, (int)F);
                s.Add(k.Player).At(0f, 170f, F, PixelCutsceneArt.ActSit);
                Older(s).At(0f, 392f, 254f, "idle", true);
                var black = new PixelCanvas(90, 60); StoryArt.Boots(black, 42, 56);
                StoryArt.Recolour(black, p => p.R > p.G * 1.6f ? Rgba.Hex(0x1C1A24).Mix(Rgba.Hex(0x6A6C80), p.R / 420f) : p);
                s.Front = (c, t) =>
                {
                    StoryArt.Boots(c, 96, 253); // his, by the bench
                    StoryArt.BootBox(c, 276, 254); c.Draw(black, 234, 184);
                    float g = (t % 4f) - 1.2f; if (g > 0f && g < 0.4f) c.FillRect(268, 196, 9, 1, Rgba.White); // new leather
                };
            },
            ["beat_bought"] = (s, k) =>
            {
                s.SetName = "ringside_empty";
                s.Behind = (c, t) => { StoryArt.NearRopes(c, false); StoryCrowd.Rail(c, false); StoryCrowd.EmptyRow(c, new[] { -16, 48, 432, 496 }, false); };
                s.Add(k.Player).At(0f, 160f, 258f, "idle");
                Suit(s.Add(Crane), false).At(0f, 330f, 258f, "idle", true).At(6.8f, 330f, 258f, StoryFigures.Watch, true);
            },
            ["beat_signed"] = (s, k) =>
            {
                s.SetName = "Corridor";
                s.Add(k.Player).At(0f, 120f, F, PixelCutsceneArt.ActStare);
                Suit(s.Add(Crane), false).At(0f, 392f, 242f, "idle", true);
                var o = s.Add(k.Other); o.Outfit = PixelOutfit.Tracksuit; o.At(0f, 262f, F, PixelCutsceneArt.ActCarry, true).At(9.5f, 262f, F, PixelCutsceneArt.ActCarry).At(12f, 330f, F, PixelCutsceneArt.ActCarry);
            },
            ["beat_dutch"] = (s, k) => { DutchShot(s, k); s.Fx = CineFx.Rain; },
            ["beat_dutch_back"] = DutchShot,
            ["beat_grant_phone"] = (s, k) =>
            {
                s.SetName = "Corridor"; s.Bench = (310, (int)F);
                var g = s.Add(k.Rival); g.Face = PixelFace.Hurt; g.Outfit = PixelOutfit.Tracksuit; g.At(0f, 296f, F, PixelCutsceneArt.ActSit, true);
                var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 30f, F, "walk").At(2.6f, 176f, F, "idle");
                Older(s).At(0f, -30f, 252f, "walk").At(2.8f, 92f, 252f, "idle");
            },
            ["beat_ward"] = (s, k) =>
            {
                s.SetName = "ward";
                Suit(s.Add(Crane), false).At(0f, 402f, 244f, "idle", true).At(5f, 402f, 244f, StoryFigures.Watch, true).At(8f, 402f, 244f, "idle", true);
                s.Behind = (c, t) =>
                {
                    StoryArt.Bed(c, k.Other, false);
                    int beat = (int)(t * 60f) % 66; // the green line
                    for (int x = 0; x < 34; x++) { int y = x == 14 ? -6 : x == 15 ? 5 : x == 16 ? -3 : 0; c.FillRect(105 + x, 81 + y, 1, 2, Rgba.Hex(0x58E08A).Shade((x * 2 <= beat && beat - x * 2 < 40) ? 1f : 0.35f)); }
                };
                var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.Face = PixelFace.Hurt; p.At(0f, 54f, 262f, "idle");
                s.Front = (c, t) => { };
            },
            ["beat_contract"] = (s, k) =>
            {
                s.SetName = "LockerRoom";
                s.Add(k.Player).At(0f, 150f, F, "idle").At(1f, 150f, F, PixelCutsceneArt.ActStare);
                Suit(s.Add(Crane), false).At(0f, 330f, F, "idle", true);
                Older(s).At(0f, 54f, 254f, "idle");
                s.Front = (c, t) =>
                {
                    StoryArt.Table(c, 246, 262, 116);
                    StoryArt.Note(c, 226, 205, 42, 9, Paper); for (int i = 0; i < 3; i++) c.FillRect(232, 208 + i * 2, 24 - i * 5, 1, Rgba.Hex(0x7A7668));
                    c.Line(272, 211, 284, 207, Rgba.Hex(0x140E1C)); c.Line(272, 212, 284, 208, Rgba.Hex(0xC8A040)); // his pen
                };
            },
            ["beat_best_seat"] = (s, k) =>
            {
                s.SetName = "ringside_empty";
                s.Behind = (c, t) => { StoryArt.NearRopes(c, false); StoryCrowd.Rail(c, false); };
                Suit(s.Add(Crane), false).At(0f, 316f, 260f, "idle", true);
                PixelCanvas row = null;
                s.Front = (c, t) =>
                {
                    if (row == null) { row = new PixelCanvas(c.Width, c.Height); StoryCrowd.EmptyRow(row, new[] { -16, 48, 112, 432, 496 }, false); StoryArt.Recolour(row, q => q.Shade(0.62f)); StoryArt.SeatedBack(row, 226, StoryCrowd.RowY, MyCoat, MyHair); StoryArt.Boots(row, 166, StoryCrowd.RowY); }
                    c.Draw(row, 0, 0);
                };
            },

            // ---------------------------------------------------------------- the two of us
            ["beat_letter"] = (s, k) =>
            {
                s.SetName = "hotel";
                Older(s).At(0f, 240f, F, "idle", true).At(1.2f, 240f, F, StoryFigures.Kneel, true);
                s.Front = (c, t) => { StoryArt.Note(c, 176, 240, 24, 12, Paper); c.Line(177, 241, 187, 247, Rgba.Hex(0xA8A290)); c.Line(198, 241, 188, 247, Rgba.Hex(0xA8A290)); };
            },
            ["beat_wrist"] = (s, k) =>
            {
                s.SetName = "LockerRoom"; s.Bench = (266, (int)F);
                var p = s.Add(k.Player); p.At(0f, 254f, F, PixelCutsceneArt.ActSit, true);
                Older(s).At(0f, 166f, 252f, StoryFigures.Kneel);
                s.Front = (c, t) =>
                {
                    int turn = (int)(t * 1.4f) % 4; // the roll goes round
                    c.FillEllipse(205 + (turn == 1 ? 3 : turn == 3 ? -3 : 0), 195 + (turn == 0 ? -3 : turn == 2 ? 3 : 0), 5, 5, Rgba.Hex(0x140E1C)); c.FillEllipse(205 + (turn == 1 ? 3 : turn == 3 ? -3 : 0), 195 + (turn == 0 ? -3 : turn == 2 ? 3 : 0), 4, 4, Rgba.Hex(0xF0ECE2));
                };
            },
            ["beat_dive"] = (s, k) =>
            {
                s.SetName = "Gym";
                s.Behind = (c, t) => StoryArt.Crate(c, 316, 252, 84, 36);
                s.Add(k.Player).At(0f, 316f, 218f, "idle", true);
                Older(s).At(0f, 176f, 254f, "idle");
            },
            ["beat_small_kite"] = (s, k) =>
            {
                PixelCanvas child = null;
                FrontRow(s, "ringside", "small", Pair, i => i % 3 == 1 ? FanMood.Cheer : FanMood.Sit, c =>
                {
                    if (child == null) { var big = new PixelCanvas(110, 190) { OriginX = 55, OriginY = 180 }; StoryArt.SeatedBack(big, 55, 180, Rgba.Hex(0xD8A03C), Rgba.Hex(0x5A3A1E)); child = StoryArt.Shrink(big, 0.74f); }
                    StoryArt.SeatedBack(c, 176, StoryCrowd.RowY, MyCoat, MyHair);
                    c.Draw(child, 304 - child.OriginX, StoryCrowd.RowY - child.OriginY);
                });
                var row = s.Front;
                s.Front = (c, t) =>
                {
                    row(c, t);
                    float y = 104 + 6 * Sin(t * 2.1f); // on a stick, waved
                    for (int i = 0; i < 2; i++) c.Line(322 + i, 196, 338 + i, (int)y + 12, Rgba.Hex(0xC8A878));
                    StoryArt.Kite(c, 338, y, 15, 0.2f + 0.2f * Sin(t * 2.1f), t, false);
                };
            },
            ["beat_date"] = (s, k) =>
            {
                s.SetName = "hill";
                var p = s.Add(Dad(k.Player)); p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 270f, F, "idle.up");
                Older(s).At(0f, 190f, 250f, "idle");
            },
            ["beat_bump"] = (s, k) =>
            {
                s.SetName = "Gym";
                s.Add(k.Player).At(0f, 156f, F, "idle").At(5.2f, 156f, F, PixelCutsceneArt.ActKneel);
                var me = Shape(s.Add(new PixelLook { Body = PixelBody.Heavy })); me.At(0f, 300f, 250f, "idle", true).At(1.4f, 300f, 250f, "down", true);
            },
            ["beat_when_to_stop"] = (s, k) =>
            {
                s.SetName = "dark:LockerRoom"; s.Bench = (246, (int)F);
                var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 260f, F, PixelCutsceneArt.ActSit);
                Older(s).At(0f, 104f, 254f, "idle");
                s.Front = (c, t) => StoryArt.Boots(c, 346, 252);
            },
            ["beat_sunday"] = (s, k) =>
            {
                s.SetName = "kitchen";
                s.Front = (c, t) => StoryArt.Phone(c, 262, 96, t > 0.4f && t < 3.2f && (t - 0.4f) % 2.1f < 1.2f, t);
            },
            ["beat_new_kid"] = (s, k) =>
            {
                s.SetName = "Gym";
                s.Add(k.Player).At(0f, 150f, F, "idle");
                Older(s).At(0f, 60f, 254f, "idle");
                var n = s.Add(new PixelLook { Skin = Rgba.Hex(0xA06A48), Hair = Rgba.Hex(0x1E1A20), Trunks = Rgba.Hex(0x5A8C6A), Boots = Rgba.Hex(0xD8D4CC), Head = PixelHead.ShortHair, Body = PixelBody.Light });
                n.Outfit = PixelOutfit.Tracksuit; n.At(0f, 440f, F, PixelCutsceneArt.ActCarry, true).At(2.4f, 300f, F, PixelCutsceneArt.ActCarry, true);
            },
        };

        /// <summary>From the back seat: the road coming at us in the headlights, and the backs of the heads in front.</summary>
        static void VanShot(CineScene s, CineCast k, bool dutch, bool dusk)
        {
            s.SetName = "black";
            var gear = k.Player.Trunks; var hair = HairFromBehind(k.Player);
            PixelCanvas inside = null;
            s.Front = (c, t) =>
            {
                StoryArt.RoadAhead(c, t, dusk);
                if (inside == null)
                {
                    inside = new PixelCanvas(c.Width, c.Height);
                    StoryArt.VanInside(inside);
                    // whoever drives sits on the left
                    StoryArt.CarSeat(inside, 128, dutch ? DutchCoat : MyCoat, dutch ? DutchHair : MyHair, dutch ? 1.12f : 1f);
                    StoryArt.CarSeat(inside, 352, dutch ? MyCoat : gear, dutch ? MyHair : hair, 1f);
                    if (dutch) StoryArt.LeaningIn(inside, 240, gear, hair);
                }
                int bump = (int)(t * 2.3f) % 5 == 0 ? 1 : 0;
                c.Draw(inside, 0, bump);
                StoryArt.Kite(c, 240 + 3 * Sin(t * 2.4f), 62 + bump, 6, 0.3f * Sin(t * 2.4f), t, false); // it hangs from the mirror
                // a street lamp goes over, and its light with it
                float p = t % 2.6f / 2.6f; if (p > 0.55f) { float q = (p - 0.55f) / 0.45f; c.FillRect(0, (int)(120 + 150 * q), c.Width, 26, new Rgba(255, 220, 160, (byte)(30 * (1f - q))), true); }
            };
        }

        /// <summary>Dutch beside the van at the side of the road.</summary>
        static void DutchShot(CineScene s, CineCast k)
        {
            s.SetName = "roadside";
            var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 158f, F, "idle");
            Older(s).At(0f, 82f, 254f, "idle");
            var d = s.Add(DutchLook); d.Outfit = PixelOutfit.Tracksuit; d.At(0f, 306f, F, "idle", true);
        }
    }

    public static partial class StoryArt
    {
        // ------------------------------------------------------------------ small things

        /// <summary>A sheet of something: a banknote, a letter, a contract.</summary>
        public static void Note(PixelCanvas c, int x, int y, int w, int h, Rgba col)
        {
            c.FillRect(x - 1, y - 1, w + 2, h + 2, Ink); c.FillRect(x, y, w, h, col); c.FillRect(x, y + h - 1, w, 1, col.Shade(0.75f));
        }

        public static void Bucket(PixelCanvas c, int x, int y)
        {
            var tin = Rgba.Hex(0x7C8A98);
            c.FillPolygon(new[] { x - 17f, x + 17f, x + 13f, x - 13f }, new[] { y - 30f, y - 30f, y + 1f, y + 1f }, Ink);
            c.FillPolygon(new[] { x - 15f, x + 15f, x + 11f, x - 11f }, new[] { y - 28f, y - 28f, y - 1f, y - 1f }, tin);
            c.FillRect(x - 13, y - 26, 4, 24, tin.Lighten(0.25f)); c.FillEllipse(x, y - 29, 15, 4, Ink); c.FillEllipse(x, y - 29, 13, 3, Rgba.Hex(0x9AB4C4));
        }

        public static void BootBox(PixelCanvas c, int x, int y)
        {
            Block(c, x - 44, y - 16, 88, 18, Rgba.Hex(0x23222C)); c.FillRect(x - 12, y - 9, 24, 3, Rgba.Hex(0xC8A24A));
            c.FillPolygon(new[] { x - 40f, x - 22f, x - 14f, x - 34f }, new[] { y - 15f, y - 15f, y - 25f, y - 23f }, Rgba.Hex(0xF0ECE4)); // tissue paper
            c.FillPolygon(new[] { x + 38f, x + 20f, x + 14f, x + 34f }, new[] { y - 15f, y - 15f, y - 24f, y - 26f }, Rgba.Hex(0xDCD8D0));
        }

        public static void Table(PixelCanvas c, int x, int y, int w)
        {
            var wood = Rgba.Hex(0x6A5040);
            Block(c, x - w / 2 + 6, y - 42, 8, 42, wood.Shade(0.7f)); Block(c, x + w / 2 - 14, y - 42, 8, 42, wood.Shade(0.7f));
            Block(c, x - w / 2, y - 52, w, 12, wood);
        }

        /// <summary>A plywood box to jump from.</summary>
        public static void Crate(PixelCanvas c, int x, int y, int w, int h)
        {
            var wood = Rgba.Hex(0xA07C50);
            c.FillEllipse(x, y, w / 2 + 6, 6, new Rgba(0, 0, 0, 90), true);
            Block(c, x - w / 2, y - h, w, h, wood); c.FillRect(x - w / 2 + 2, y - h / 2, w - 4, 2, wood.Shade(0.7f));
            for (int i = 0; i < 6; i++) c.FillRect(x - w / 2 + 6 + i * (w - 14) / 5, y - h + 5, 2, 2, wood.Shade(0.6f));
        }

        /// <summary>The door of a hotel room, with the light on behind it.</summary>
        public static void HotelDoor(PixelCanvas c, int x, int y)
        {
            Block(c, x - 46, y - 190, 104, 192, Rgba.Hex(0x2C2434)); Block(c, x - 38, y - 182, 88, 184, Rgba.Hex(0x3C2E34));
            Block(c, x - 26, y - 168, 64, 66, Rgba.Hex(0x35282E)); Block(c, x - 26, y - 90, 64, 70, Rgba.Hex(0x35282E));
            c.FillEllipse(x + 40, y - 92, 4, 4, Ink); c.FillEllipse(x + 40, y - 93, 3, 3, Rgba.Hex(0xA08850));
            c.FillRect(x - 36, y - 2, 84, 3, Rgba.Hex(0xFFD890));
            c.FillPolygon(new[] { x - 36f, x + 48f, x + 86f, x - 60f }, new[] { y + 1f, y + 1f, y + 26f, y + 26f }, new Rgba(255, 216, 144, 60), true);
        }

        /// <summary>The corridor of a cheap hotel at night: two doors, one with its light on.</summary>
        static PixelCanvas Hotel()
        {
            var c = new PixelCanvas(W, H);
            c.FillRect(0, 0, W, 226, Rgba.Hex(0x231F30)); for (int x = 4; x < W; x += 18) c.FillRect(x, 0, 6, 150, Rgba.Hex(0x282438));
            c.FillRect(0, 150, W, 4, Rgba.Hex(0x3A3040)); c.FillRect(0, 154, W, 72, Rgba.Hex(0x1C1826)); c.FillRect(0, 220, W, 6, Rgba.Hex(0x30283A));
            c.FillRect(0, 226, W, 44, Rgba.Hex(0x2A1A26)); for (int x = 0; x < W; x += 30) { c.FillRect(x + 6, 240, 12, 2, Rgba.Hex(0x3E2834)); c.FillRect(x + 20, 256, 12, 2, Rgba.Hex(0x3E2834)); }
            HotelDoor(c, 116, 226);
            var dark = Rgba.Hex(0x2C2434); Block(c, 330, 36, 104, 192, Rgba.Hex(0x221C2A)); Block(c, 338, 44, 88, 182, dark); Block(c, 350, 58, 64, 66, dark.Shade(0.8f)); Block(c, 350, 136, 64, 70, dark.Shade(0.8f)); c.FillEllipse(344, 134, 3, 3, Rgba.Hex(0x7A6840));
            c.FillEllipse(250, 70, 46, 46, new Rgba(255, 214, 150, 26), true); c.FillEllipse(250, 70, 26, 26, new Rgba(255, 214, 150, 40), true); // a lamp on the wall
            c.FillPolygon(new[] { 242f, 258f, 264f, 236f }, new[] { 54f, 54f, 74f, 74f }, Rgba.Hex(0xE8C890)); c.FillRect(248, 74, 4, 12, Rgba.Hex(0x7A6840));
            return c;
        }

        // ------------------------------------------------------------------ the van

        public static void RoadAhead(PixelCanvas c, float t, bool dusk)
        {
            var top = Rgba.Hex(dusk ? 0x3A3A66 : 0x080A16); var low = Rgba.Hex(dusk ? 0xE8946A : 0x1C2440);
            for (int y = 0; y < 112; y++) { float k = (float)Math.Floor(y / 8f) / 13f; c.FillRect(0, y, W, 1, top.Mix(low, k * k)); }
            var land = Rgba.Hex(dusk ? 0x2A2438 : 0x0A0C16); c.FillRect(0, 112, W, H - 112, land);
            for (int x = 0; x < W; x += 9) { int h = 4 + (x * 7919 % 13); c.FillRect(x, 112 - h, 9, h, land); }
            c.FillPolygon(new[] { 236f, 244f, 560f, -80f }, new[] { 112f, 112f, 270f, 270f }, Rgba.Hex(dusk ? 0x3C384A : 0x1A1C28));
            c.FillPolygon(new[] { 226f, 254f, 470f, 10f }, new[] { 118f, 118f, 270f, 270f }, new Rgba(255, 236, 190, (byte)(dusk ? 14 : 34)), true); // the headlights
            float D(float z) => 112f + 158f / z; // how far down the road
            for (int i = 0; i < 9; i++)
            {
                float z = i * 1.6f + 1f - t * 5.2f % 1.6f; if (z < 1f) z += 0.01f;
                float y0 = D(z + 0.6f), y1 = D(Math.Max(0.8f, z)), w0 = 7f / (z + 0.6f), w1 = 7f / Math.Max(0.8f, z);
                c.FillPolygon(new[] { 240 - w0, 240 + w0, 240 + w1, 240 - w1 }, new[] { y0, y0, y1, y1 }, Rgba.Hex(0xD8CC98).Shade(z > 7 ? 0.5f : 0.85f));
            }
            for (int i = 0; i < 4; i++) // lamps on the right
            {
                float z = i * 3f + 1f - t * 5.2f % 3f; if (z < 0.6f) continue;
                int x = (int)(240 + 190 / z), y = (int)(112 - 96 / z), foot = (int)D(z * 1.3f), w = Math.Max(1, (int)(4 / z));
                c.FillRect(x, y, w, foot - y, Rgba.Hex(0x30303E)); c.FillRect(x - w * 5, y, w * 5, w, Rgba.Hex(0x30303E));
                c.FillEllipse(x - w * 5, y + w, 14 / z + 2, 12 / z + 2, new Rgba(255, 220, 150, 50), true); c.FillRect(x - w * 6, y, w * 3, Math.Max(1, w), Rgba.Hex(0xFFE8B0));
            }
        }

        /// <summary>Everything between us and the windscreen.</summary>
        public static void VanInside(PixelCanvas c)
        {
            var trim = Rgba.Hex(0x221E2A); var dash = Rgba.Hex(0x2E2834);
            c.FillRect(0, 0, W, 30, trim); c.FillRect(0, 28, W, 4, Ink);
            c.FillPolygon(new[] { 0f, 30f, 8f, 0f }, new[] { 30f, 30f, 170f, 170f }, trim); c.FillPolygon(new[] { 480f, 450f, 472f, 480f }, new[] { 30f, 30f, 170f, 170f }, trim);
            c.FillPolygon(new[] { 0f, 480f, 480f, 0f }, new[] { 168f, 168f, 270f, 270f }, Ink); c.FillPolygon(new[] { 0f, 480f, 480f, 0f }, new[] { 171f, 171f, 270f, 270f }, dash); c.FillRect(0, 171, W, 3, dash.Lighten(0.18f));
            Block(c, 206, 36, 68, 18, trim); c.FillRect(210, 40, 60, 10, Rgba.Hex(0x3A4660)); c.FillRect(238, 26, 4, 12, Ink); // the mirror
            Block(c, 208, 184, 64, 24, Rgba.Hex(0x18161E)); c.FillRect(214, 190, 34, 8, Rgba.Hex(0x3C8A5A)); c.FillRect(216, 192, 14, 4, Rgba.Hex(0x9CF0B4)); c.FillEllipse(260, 195, 4, 4, Rgba.Hex(0x6A6472)); // the radio
            for (int a = 0; a < 90; a++) { double r = a * Math.PI / 45; c.FillRect(128 + (int)(52 * Math.Cos(r)), 196 + (int)(40 * Math.Sin(r)), 5, 5, Rgba.Hex(0x141218)); } // the wheel
        }

        /// <summary>Somebody in a front seat, from behind: the head over the headrest, a shoulder on each side.</summary>
        public static void CarSeat(PixelCanvas c, int x, Rgba coat, Rgba hair, float k)
        {
            int half = (int)(56 * k);
            c.FillPolygon(new[] { x - half + 16f, x + half - 16f, x + half + 0f, x + half + 4f, x - half - 4f, x - half + 0f }, new[] { 166f, 166f, 186f, 270f, 270f, 186f }, Ink);
            c.FillPolygon(new[] { x - half + 18f, x + half - 18f, x + half - 3f, x + half + 1f, x - half - 1f, x - half + 3f }, new[] { 169f, 169f, 188f, 270f, 270f, 188f }, coat.Shade(0.62f));
            c.FillEllipse(x, 136, 24 * k, 30 * k, Ink); c.FillEllipse(x, 136, 22 * k, 28 * k, hair.Shade(0.6f));
            c.FillEllipse(x - 5, 124, 13 * k, 12 * k, hair.Shade(0.74f));
            var seat = Rgba.Hex(0x35303E);
            Block(c, x - 26, 156, 52, 30, seat); c.FillRect(x - 10, 184, 4, 10, Ink); c.FillRect(x + 6, 184, 4, 10, Ink);
            Block(c, x - 48, 192, 96, 90, seat); c.FillRect(x - 1, 198, 2, 72, seat.Shade(0.7f));
        }

        /// <summary>Somebody in the middle of the back seat, leaning in between the two in front.</summary>
        public static void LeaningIn(PixelCanvas c, int x, Rgba coat, Rgba hair)
        {
            c.FillPolygon(new[] { x - 26f, x + 26f, x + 58f, x + 62f, x - 62f, x - 58f }, new[] { 214f, 214f, 232f, 270f, 270f, 232f }, Ink);
            c.FillPolygon(new[] { x - 24f, x + 24f, x + 55f, x + 59f, x - 59f, x - 55f }, new[] { 217f, 217f, 234f, 270f, 270f, 234f }, coat.Shade(0.7f));
            c.FillEllipse(x, 184, 27, 34, Ink); c.FillEllipse(x, 184, 25, 32, hair.Shade(0.68f)); c.FillEllipse(x - 6, 170, 14, 13, hair.Shade(0.84f));
        }

        /// <summary>A lay-by on a wet night, and the van.</summary>
        static PixelCanvas Roadside()
        {
            var c = Copy(CineStage.PlaceSet(CinePlace.Road));
            var body = Rgba.Hex(0x8C9298); int x = 236, y = 236;
            c.FillEllipse(x + 124, y + 2, 140, 9, new Rgba(0, 0, 0, 110), true);
            c.FillPolygon(new[] { x + 0f, x + 14f, x + 44f, x + 260f, x + 260f, x + 0f }, new[] { 172f, 164f, 92f, 88f, 226f, 226f }, Ink);
            c.FillPolygon(new[] { x + 3f, x + 16f, x + 46f, x + 260f, x + 260f, x + 3f }, new[] { 174f, 167f, 95f, 91f, 223f, 223f }, body);
            c.FillPolygon(new[] { x + 24f, x + 50f, x + 84f, x + 84f }, new[] { 160f, 102f, 102f, 160f }, Ink); c.FillPolygon(new[] { x + 28f, x + 52f, x + 81f, x + 81f }, new[] { 157f, 105f, 105f, 157f }, Rgba.Hex(0x2A3A50));
            c.FillRect(x + 90, 96, 3, 126, body.Shade(0.6f)); c.FillRect(x + 3, 184, 257, 5, KiteRed.Shade(0.7f)); // the old stripe
            c.FillRect(x + 72, 172, 12, 3, Ink); c.FillEllipse(x + 6, 192, 7, 9, Rgba.Hex(0xFFECC0)); c.FillEllipse(x - 6, 194, 30, 20, new Rgba(255, 236, 192, 40), true);
            c.FillPolygon(new[] { x + 0f, x + 0f, x - 130f, x - 130f }, new[] { 186f, 200f, 244f, 206f }, new Rgba(255, 236, 192, 26), true);
            c.FillRect(x - 4, 216, 264, 8, Rgba.Hex(0x3A3E46));
            foreach (int w in new[] { x + 52, x + 206 }) { c.FillEllipse(w, 222, 23, 23, Ink); c.FillEllipse(w, 222, 19, 19, Rgba.Hex(0x26242C)); c.FillEllipse(w, 222, 9, 9, Rgba.Hex(0x9A9CA4)); }
            return c;
        }

        // ------------------------------------------------------------------ the old tape

        /// <summary>One frame of the tape: Theo in a small hall.</summary>
        public static PixelCanvas Tape(PixelLook theo)
        {
            var c = Copy(Set("grey:IndieHall"));
            var a = PixelLargePainter.Paint(theo, "hands-up", 0, PixelFace.Happy, PixelOutfit.Gear);
            if (a != null) { a = Copy(a); Recolour(a, GreyKeepRed); c.Draw(a, 230 - a.OriginX, 262 - a.OriginY); }
            return c;
        }

        public static void Television(PixelCanvas c, PixelCanvas film, float t)
        {
            c.FillRect(0, 0, W, H, Rgba.Hex(0x0E0D18));
            c.FillEllipse(240, 110, 260, 170, new Rgba(120, 160, 220, 12), true); c.FillEllipse(240, 110, 190, 130, new Rgba(120, 160, 220, 14), true);
            c.FillRect(0, 196, W, 74, Rgba.Hex(0x0A0912)); Block(c, 120, 176, 240, 34, Rgba.Hex(0x2A2028));
            Block(c, 134, 20, 212, 160, Rgba.Hex(0x24222C)); c.FillRect(146, 32, 172, 132, Ink);
            for (int i = 0; i < 3; i++) c.FillEllipse(332, 50 + i * 20, 5, 5, Rgba.Hex(0x5A5664));
            int tick = (int)(t * 12f), roll = tick % 37 == 0 ? 3 : 0;
            for (int y = 0; y < 126; y++)
            {
                int tear = (y + tick * 3) % 126 is int b && b < 5 ? 3 - b : 0; // a band of bad tracking wanders up
                for (int x = 0; x < 166; x++)
                {
                    var p = film.Get(Math.Max(0, Math.Min(W - 1, 74 + (x + tear) * 2)), Math.Max(0, Math.Min(H - 1, 18 + (y + roll) * 2)));
                    int n = ((x * 7919 + y * 104729 + tick * 31337) >> 3) % 19;
                    c.Set(149 + x, 35 + y, (y % 3 == 2 ? p.Shade(0.74f) : p).Lighten(n == 0 ? 0.2f : 0.04f));
                }
            }
            c.FillPolygon(new[] { 149f, 200f, 176f, 149f }, new[] { 35f, 35f, 96f, 110f }, new Rgba(255, 255, 255, 12), true);
        }

        // ------------------------------------------------------------------ the hospital

        static PixelCanvas Ward()
        {
            var c = new PixelCanvas(W, H);
            c.FillRect(0, 0, W, 206, Rgba.Hex(0x54686E)); c.FillRect(0, 128, W, 78, Rgba.Hex(0x43585E)); c.FillRect(0, 126, W, 4, Rgba.Hex(0x2E3E44));
            c.FillRect(0, 206, W, 64, Rgba.Hex(0x343E48)); for (int x = -40; x < W; x += 56) c.Line(x + 40, 206, x, 270, Rgba.Hex(0x2C353E)); c.FillRect(0, 204, W, 3, Rgba.Hex(0x263038));
            Block(c, 216, 18, 96, 92, Rgba.Hex(0x93A2A2)); c.FillRect(222, 24, 84, 80, Rgba.Hex(0x0E1626)); // night outside
            var rng = new Random(9); for (int i = 0; i < 16; i++) c.FillRect(226 + rng.Next(76), 70 + rng.Next(30), 2, 2, Rgba.Hex(0xC8A860));
            c.FillRect(262, 24, 4, 80, Rgba.Hex(0x93A2A2));
            for (int i = 0; i < 9; i++) c.FillRect(332 + i * 9, 10, 8, 170, Rgba.Hex(i % 2 == 0 ? 0x7E9A98 : 0x6C8886)); // a curtain round the next bed
            c.FillRect(326, 8, 92, 4, Ink);
            Block(c, 98, 64, 50, 38, Rgba.Hex(0x9AA6A8)); c.FillRect(103, 69, 40, 26, Rgba.Hex(0x0C1C1A)); c.FillRect(121, 102, 5, 104, Rgba.Hex(0x7A8688)); // the monitor
            c.FillRect(178, 40, 3, 166, Rgba.Hex(0x8C989A)); c.FillRect(170, 40, 19, 3, Rgba.Hex(0x8C989A)); Block(c, 166, 46, 16, 26, Rgba.Hex(0xC4D8DC)); c.Line(174, 72, 196, 160, Rgba.Hex(0xA8C0C4));
            c.FillPolygon(new[] { 150f, 270f, 360f, 90f }, new[] { 0f, 0f, 262f, 262f }, new Rgba(230, 255, 246, 18), true);
            return c;
        }

        /// <summary>The bed, and whoever is in it: a face on the pillow, one leg up in a sling.</summary>
        public static void Bed(PixelCanvas c, PixelLook look, bool grey)
        {
            var steel = Rgba.Hex(0xA8B4B8); var sheet = Rgba.Hex(0xD4DCDC); var blanket = Rgba.Hex(0x7C98A4);
            c.FillEllipse(236, 252, 130, 8, new Rgba(0, 0, 0, 90), true);
            Block(c, 116, 148, 9, 104, steel); Block(c, 344, 166, 9, 86, steel); Block(c, 118, 214, 232, 9, steel.Shade(0.7f));
            Block(c, 122, 186, 226, 30, sheet);
            c.FillPolygon(new[] { 124f, 180f, 186f, 124f }, new[] { 164f, 170f, 190f, 192f }, Ink); c.FillPolygon(new[] { 126f, 178f, 183f, 126f }, new[] { 167f, 172f, 188f, 190f }, Rgba.Hex(0xEEF2F0)); // the pillow
            // the head, asleep, face up
            var hair = look.Head == PixelHead.Bald ? look.Skin.Shade(0.86f) : look.Head == PixelHead.Mask ? look.Boots : look.Hair;
            c.FillEllipse(160, 162, 20, 16, Ink); c.FillEllipse(160, 162, 18, 14, look.Skin); c.FillEllipse(149, 163, 9, 13, hair);
            c.FillRect(158, 146, 5, 7, Ink); c.FillRect(159, 148, 4, 6, look.Skin); // the nose
            c.FillRect(156, 154, 2, 5, Ink); c.FillRect(170, 153, 2, 5, look.Skin.Shade(0.5f)); c.FillEllipse(157, 167, 3, 4, look.Skin.Shade(0.7f)); // an eye shut, the mouth, an ear
            c.FillPolygon(new[] { 147f, 154f, 150f, 143f }, new[] { 148f, 147f, 177f, 175f }, Rgba.Hex(0xEDEFEA)); c.Line(154, 148, 150, 176, Rgba.Hex(0xA4ACA8)); // a bandage round the head
            // the body under the blanket
            c.FillPolygon(new[] { 180f, 206f, 262f, 348f, 348f, 180f }, new[] { 172f, 160f, 166f, 180f, 214f, 214f }, Ink);
            c.FillPolygon(new[] { 182f, 207f, 262f, 346f, 346f, 182f }, new[] { 175f, 163f, 169f, 183f, 212f, 212f }, blanket);
            c.FillPolygon(new[] { 182f, 207f, 214f, 190f }, new[] { 175f, 163f, 165f, 180f }, sheet);
            for (int i = 0; i < 5; i++) c.Line(222 + i * 24, 172 + i * 3, 214 + i * 24, 210, blanket.Shade(0.8f));
            // the leg in its sling
            c.FillRect(300, 60, 4, 108, steel); c.FillRect(252, 58, 52, 4, steel); c.Line(286, 62, 286, 132, Rgba.Hex(0xC8D0D0));
            c.FillPolygon(new[] { 244f, 306f, 312f, 252f }, new[] { 166f, 126f, 142f, 184f }, Ink); c.FillPolygon(new[] { 247f, 304f, 309f, 253f }, new[] { 167f, 129f, 141f, 181f }, Rgba.Hex(0xF0F0EA));
            c.FillRect(302, 120, 14, 20, Ink); c.FillRect(304, 122, 10, 16, Rgba.Hex(0xF0F0EA));
        }
    }
}
