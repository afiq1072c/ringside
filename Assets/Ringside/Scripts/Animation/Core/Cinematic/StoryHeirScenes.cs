using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>The pictures of the later careers' own story (Career/Story/StoryHeirs): the new wrestler and the one in the chair.</summary>
    public static partial class StoryScenes
    {
        static CineActor Trainer(CineScene s, CineCast k) { var a = s.Add(k.Star); a.Outfit = PixelOutfit.Tracksuit; return a; }

        static Dictionary<string, Action<CineScene, CineCast>> HeirShots => new Dictionary<string, Action<CineScene, CineCast>>
        {
            ["heir_loss"] = (s, k) =>
            {
                s.SetName = "dark:LockerRoom"; s.Bench = (206, (int)F);
                var p = s.Add(k.Player); p.Face = PixelFace.Hurt; p.At(0f, 220f, F, PixelCutsceneArt.ActSit);
                Trainer(s, k).At(0f, 440f, F, "walk", true).At(2.2f, 330f, F, "idle", true);
            },
            ["heir_belt"] = (s, k) =>
            {
                s.SetName = "LockerRoom";
                s.Add(k.Player).At(0f, 184f, F, PixelCutsceneArt.ActHelpUp);
                Trainer(s, k).At(0f, 322f, F, "idle", true);
                s.Front = (c, t) => StoryArt.HeldBelt(c, 250, 158, t);
            },
            ["heir_compared"] = (s, k) =>
            {
                s.SetName = "Corridor";
                s.Behind = (c, t) => { StoryArt.Poster(c, 58, 92, k.Star); StoryArt.Poster(c, 424, 92, k.Star); };
                Trainer(s, k).At(0f, 84f, 246f, "idle").At(4.2f, 84f, 246f, "idle.down");
                s.Add(k.Player).At(0f, 208f, F, "idle");
                var press = s.Add(new PixelLook { Skin = Rgba.Hex(0xB07C58), Hair = Rgba.Hex(0x2A2028), Trunks = Rgba.Hex(0x4A5A78), Boots = Rgba.Hex(0x2A2420), Head = PixelHead.LongHair, Body = PixelBody.Standard });
                press.Outfit = PixelOutfit.Suit; press.At(0f, 338f, F, PixelCutsceneArt.ActHelpUp, true);
                s.Front = (c, t) => StoryArt.Microphone(c, 272, 152);
            },
            ["heir_break"] = (s, k) =>
            {
                s.SetName = "Gym";
                s.Add(k.Player).At(0f, 170f, F, "ready").At(4.6f, 170f, F, "idle").At(5.4f, 170f, F, PixelCutsceneArt.ActStare);
                Trainer(s, k).At(0f, 312f, F, PixelCutsceneArt.ActPoint, true).At(4.8f, 312f, F, "idle", true).At(9.2f, 312f, F, "walk").At(12.6f, 540f, F, "idle");
            },
            // Two seats in the last row, the ring a long way off.
            ["heir_back"] = (s, k) =>
            {
                var hair = HairFromBehind(k.Player); var gear = k.Player.Trunks;
                EmptyHouse(s, "ringside_empty", new[] { -16, 48, 112, 368, 432, 496 }, false, c => { });
                var row = s.Front; PixelCanvas alone = null, both = null;
                s.Front = (c, t) =>
                {
                    row(c, t);
                    if (alone == null)
                    {
                        alone = new PixelCanvas(c.Width, c.Height); both = new PixelCanvas(c.Width, c.Height);
                        foreach (var q in new[] { alone, both })
                        {
                            if (q == alone) StoryArt.Chair(q, 176, StoryCrowd.RowY); else StoryArt.SeatedBack(q, 176, StoryCrowd.RowY, gear, hair);
                            StoryArt.SeatedBack(q, 304, StoryCrowd.RowY, Rgba.Hex(0x5C5648), Rgba.Hex(0x3A3428)); StoryArt.HatFromBehind(q, 304, StoryCrowd.RowY - 138);
                            StoryArt.Chair(q, 240, StoryCrowd.RowY);
                        }
                    }
                    c.Draw(t < 1.9f ? alone : both, 0, 0);
                };
            },
            // The curtain of the Grand Dome, and what stands beside it.
            ["heir_boots"] = (s, k) => BootRow(s, k, 1),
            ["heir_row"] = (s, k) => BootRow(s, k, 6),
            ["heir_trainer"] = (s, k) =>
            {
                PixelCanvas child = null; var hair = HairFromBehind(k.Star);
                FrontRow(s, "ringside", "small", Pair, i => i % 3 == 1 ? FanMood.Cheer : FanMood.Sit, c =>
                {
                    if (child == null) { var big = new PixelCanvas(110, 190) { OriginX = 55, OriginY = 180 }; StoryArt.SeatedBack(big, 55, 180, Rgba.Hex(0x3C78B8), Rgba.Hex(0x2A2028)); child = StoryArt.Shrink(big, 0.74f); }
                    StoryArt.SeatedBack(c, 176, StoryCrowd.RowY, k.Star.Trunks, hair); StoryArt.Boots(c, 240, StoryCrowd.RowY + 1);
                    c.Draw(child, 304 - child.OriginX, StoryCrowd.RowY - child.OriginY);
                });
                var p = s.Add(k.Player); p.NoShadow = true; p.At(0f, 240f, StoryArt.RingFeet, "idle.down").At(2.6f, 240f, StoryArt.RingFeet, PixelCutsceneArt.ActWave);
            },
            ["heir_wall"] = (s, k) =>
            {
                s.SetName = "Gym";
                s.Behind = (c, t) =>
                {
                    int n = Math.Min(5, k.Retired.Count), first = k.Retired.Count - n; // the last five, and the nail
                    int step = n > 4 ? 50 : 56, x = 306 - step * n;
                    StoryArt.Board(c, x - 34, 36, 306 + 34 - (x - 34), 76);
                    for (int i = 0; i < n; i++) StoryArt.Portrait(c, x + i * step, 77, k.Retired[first + i]);
                    int nail = x + n * step; c.FillRect(nail - 22, 49, 45, 54, new Rgba(255, 236, 200, 34), true); c.FillRect(nail - 2, 53, 6, 6, Rgba.Hex(0x140E1C)); c.FillRect(nail - 1, 54, 4, 3, Rgba.Hex(0xF0F0F8));
                };
                var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 186f, F, "idle.up").At(8f, 186f, F, "idle");
                Trainer(s, k).At(0f, 318f, F, "idle", true);
            },
            ["heir_watched"] = (s, k) =>
            {
                s.SetName = "Gym";
                s.Add(k.Player).At(0f, 180f, F, "idle");
                Trainer(s, k).At(0f, 306f, F, "idle", true);
            },
        };

        static void BootRow(CineScene s, CineCast k, int most)
        {
            s.SetName = "Corridor"; s.Fx = CineFx.Spotlight;
            int n = Math.Min(most, k.Retired.Count), first = k.Retired.Count - n;
            s.Add(k.Player).At(0f, 62f, 250f, "idle");
            Trainer(s, k).At(0f, 420f, 250f, "idle", true);
            s.Front = (c, t) =>
            {
                int step = n > 4 ? 40 : 50, wide = Math.Max(110, (n + 1) * step + 10), x = 240 - (n - 1) * step / 2 - (n > 1 ? step / 2 : 0);
                StoryArt.Crate(c, 240, 262, wide, 30);
                for (int i = 0; i < n; i++) StoryArt.Boots(c, x + i * step, 233, 1, k.Retired[first + i].Boots); // a gap at the end, when there is a row
            };
        }
    }

    public static partial class StoryArt
    {
        /// <summary>A championship belt held out between two people.</summary>
        public static void HeldBelt(PixelCanvas c, int x, int y, float t)
        {
            var leather = Rgba.Hex(0x3A2430); var gold = Rgba.Hex(0xF5C842);
            c.FillPolygon(new[] { x - 46f, x + 46f, x + 40f, x - 40f }, new[] { y - 9f, y - 9f, y + 12f, y + 12f }, Ink);
            c.FillPolygon(new[] { x - 43f, x + 43f, x + 38f, x - 38f }, new[] { y - 7f, y - 7f, y + 10f, y + 10f }, leather);
            foreach (int s in new[] { -30, 30 }) { c.FillEllipse(x + s, y + 1, 9, 9, Ink); c.FillEllipse(x + s, y + 1, 7, 7, gold.Shade(0.75f)); c.FillEllipse(x + s, y, 5, 5, gold); }
            c.FillEllipse(x, y + 1, 20, 17, Ink); c.FillEllipse(x, y + 1, 18, 15, gold.Shade(0.7f)); c.FillEllipse(x, y, 16, 13, gold); c.FillEllipse(x, y, 10, 8, gold.Shade(0.82f));
            c.FillRect(x - 3, y - 3, 7, 7, Rgba.Hex(0xE0383C)); c.FillRect(x - 2, y - 3, 2, 2, Rgba.White);
            float g = t % 3.4f; if (g < 0.5f) { int q = x - 14 + (int)(g * 56); c.Line(q, y - 9, q - 5, y + 9, new Rgba(255, 255, 255, 170), true); c.Line(q + 1, y - 9, q - 4, y + 9, new Rgba(255, 255, 255, 170), true); }
        }

        public static void Microphone(PixelCanvas c, int x, int y)
        {
            for (int i = 0; i < 5; i++) c.Line(x + 6, y - 2 + i, x + 30, y + 6 + i, i == 0 || i == 4 ? Ink : Rgba.Hex(0x3A3A48));
            c.FillEllipse(x, y, 8, 8, Ink); c.FillEllipse(x, y, 6, 6, Rgba.Hex(0x8A8C98)); c.FillRect(x - 3, y - 3, 3, 3, Rgba.Hex(0xD8DAE4));
        }

        /// <summary>A wooden board on a wall, to hang things on.</summary>
        public static void Board(PixelCanvas c, int x, int y, int w, int h)
        {
            var wood = Rgba.Hex(0x5C4030);
            Block(c, x, y, w, h, wood); for (int i = 1; i < 4; i++) c.FillRect(x, y + i * h / 4, w, 1, wood.Shade(0.72f)); c.FillRect(x, y, w, 2, wood.Lighten(0.2f));
        }

        /// <summary>A photograph in a frame: head and shoulders.</summary>
        public static void Portrait(PixelCanvas c, int x, int y, PixelLook who)
        {
            Block(c, x - 22, y - 27, 44, 54, Rgba.Hex(0xA87C3C)); c.FillRect(x - 18, y - 23, 36, 46, Rgba.Hex(0x5A6C80));
            Bust(c, x, y + 23, who, 1f);
            c.FillPolygon(new[] { x - 18f, x - 6f, x - 18f }, new[] { y - 23f, y - 23f, y - 5f }, new Rgba(255, 255, 255, 50), true);
            c.Line(x - 9, y - 27, x, y - 34, Ink); c.Line(x + 9, y - 27, x, y - 34, Ink);
        }

        /// <summary>A show poster with a big face and a small name.</summary>
        public static void Poster(PixelCanvas c, int x, int y, PixelLook who)
        {
            Block(c, x - 25, y - 36, 50, 76, Rgba.Hex(0xE8DCC0)); c.FillRect(x - 22, y - 33, 44, 9, KiteRed); // THE NEXT
            for (int i = 0; i < 6; i++) c.FillRect(x - 18 + i * 6, y - 31, 4, 5, Rgba.Hex(0xF8F0E0));
            c.FillRect(x - 22, y - 23, 44, 44, Rgba.Hex(0x8A7A6A)); Bust(c, x, y + 21, who, 1f);
            c.FillRect(x - 20, y + 24, 40, 6, Ink); c.FillRect(x - 9, y + 34, 18, 2, Rgba.Hex(0x7A7060));
        }

        static void Bust(PixelCanvas c, int x, int bottom, PixelLook who, float k)
        {
            var hair = who.Head == PixelHead.Bald ? who.Skin : who.Head == PixelHead.Mask ? who.Trunks : who.Hair; var face = who.Head == PixelHead.Mask ? who.Trunks : who.Skin;
            c.FillPolygon(new[] { x - 16f, x - 9f, x + 9f, x + 16f, x + 16f, x - 16f }, new[] { bottom - 8f, bottom - 14f, bottom - 14f, bottom - 8f, bottom, bottom }, who.Trunks);
            c.FillRect(x - 3, bottom - 17, 7, 5, who.Skin.Shade(0.8f));
            c.FillEllipse(x, bottom - 24, 10, 12, Ink); c.FillEllipse(x, bottom - 24, 8, 10, face); c.FillEllipse(x, bottom - 30, 8, 5, hair);
            if (who.Head == PixelHead.LongHair) { c.FillRect(x - 10, bottom - 29, 3, 14, hair); c.FillRect(x + 8, bottom - 29, 3, 14, hair); }
            c.FillRect(x - 4, bottom - 24, 2, 2, Ink); c.FillRect(x + 3, bottom - 24, 2, 2, Ink); c.FillRect(x - 2, bottom - 18, 5, 1, face.Shade(0.55f));
        }

        /// <summary>A flat cap on somebody seen from behind.</summary>
        public static void HatFromBehind(PixelCanvas c, int x, int y)
        {
            var felt = Rgba.Hex(0x6E5A3C);
            c.FillEllipse(x, y - 4, 27, 6, Ink); c.FillEllipse(x, y - 5, 25, 4, felt.Shade(0.8f));
            c.FillPolygon(new[] { x - 15f, x + 15f, x + 13f, x - 13f }, new[] { y - 5f, y - 5f, y - 25f, y - 25f }, Ink);
            c.FillPolygon(new[] { x - 13f, x + 13f, x + 11f, x - 11f }, new[] { y - 7f, y - 7f, y - 23f, y - 23f }, felt); c.FillRect(x - 13, y - 11, 26, 4, Rgba.Hex(0x2A2028));
        }
    }
}
