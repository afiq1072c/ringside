using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The shots of the story (Career/Story/StoryScript says what is said over them and for how long). Coordinates are
    /// the life-size stage's own: feet near y 248, 480 wide. The manager telling the story is never shown, only a
    /// shape: a silhouette, or the back of somebody in the ringside chair.
    /// </summary>
    public static partial class StoryScenes
    {
        public static readonly PixelLook Crane = new PixelLook
        {
            Skin = Rgba.Hex(0xE8C0A0), Hair = Rgba.Hex(0xB8B8C0), Trunks = Rgba.Hex(0x34323E), Boots = Rgba.Hex(0x18161E),
            Head = PixelHead.ShortHair, Body = PixelBody.Standard,
        };

        /// <summary>Theo Vance has his child's skin and hair, whatever the player picked.</summary>
        public static PixelLook Theo(CineCast cast)
        {
            var kid = cast?.Player ?? new PixelLook();
            return new PixelLook { Skin = kid.Skin, Hair = kid.Hair, Trunks = StoryArt.KiteRed, Boots = StoryArt.KiteRed, Tights = true, Head = PixelHead.ShortHair, Body = PixelBody.Standard };
        }

        static PixelLook Child(PixelLook parent, Rgba jacket) => new PixelLook
        { Skin = parent.Skin, Hair = parent.Hair, Trunks = jacket, Boots = Rgba.Hex(0xD8D8E0), Head = PixelHead.ShortHair, Body = PixelBody.Light };

        /// <summary>The same person in a red jacket.</summary>
        static PixelLook Dad(PixelLook l) => new PixelLook
        { Skin = l.Skin, Hair = l.Hair, Trunks = StoryArt.KiteRed, Boots = l.Boots, Head = l.Head, Archetype = l.Archetype, Body = l.Body };

        static readonly Rgba MyCoat = Rgba.Hex(0x3C4048), MyHair = Rgba.Hex(0x6A6664);
        const float F = PixelLargePainter.FeetY;

        static readonly Dictionary<string, Action<CineScene, CineCast>> Shots = new Dictionary<string, Action<CineScene, CineCast>>
        {
            // ---------------------------------------------------------------- the prologue
            ["story_hill"] = (s, k) => HillShot(s, k, true),
            ["story_hill_color"] = (s, k) => HillShot(s, k, false),
            ["story_kite"] = (s, k) =>
            {
                s.SetName = "grey:sky";
                s.Front = (c, t) => StoryArt.Kite(c, 250 + 16 * Sin(t * 0.7f), 116 + 9 * Sin(t * 1.1f), 40, 0.22f + 0.12f * Sin(t * 0.9f), t, true, 60, 290);
            },
            ["story_kite_color"] = (s, k) =>
            {
                s.SetName = "sky";
                s.Front = (c, t) => StoryArt.Kite(c, 250 + 16 * Sin(t * 0.7f), 116 + 9 * Sin(t * 1.1f), 40, 0.22f + 0.12f * Sin(t * 0.9f), t, true, 60, 290);
            },
            ["story_tag"] = (s, k) =>
            {
                s.SetName = "grey:IndieHall";
                Memory(s.Add(Theo(k))).At(0f, 270f, F, "idle.down").At(1.2f, 270f, F, "hands-up").At(5f, 270f, F, "hands-up");
                Shape(s.Add(new PixelLook { Body = PixelBody.Heavy })).At(0f, 128f, 240f, "idle");
            },
            ["story_promise"] = (s, k) =>
            {
                s.SetName = "grey:LockerRoom"; s.Bench = (236, (int)F);
                var th = Memory(s.Add(Theo(k))).At(0f, 250f, F, PixelCutsceneArt.ActSit); th.Face = PixelFace.Happy;
                Shape(s.Add(new PixelLook { Body = PixelBody.Heavy })).At(0f, 372f, 254f, "idle", true);
            },
            ["story_deal"] = (s, k) =>
            {
                s.SetName = "grey:Corridor";
                Suit(s.Add(Crane), true).At(0f, 420f, F, "walk", true).At(2.4f, 318f, F, "idle", true).At(3.6f, 318f, F, StoryFigures.Offer, true);
                Memory(s.Add(Theo(k))).At(0f, 214f, F, "idle").At(5f, 214f, F, PixelCutsceneArt.ActHelpUp);
                Shape(s.Add(new PixelLook { Body = PixelBody.Heavy })).At(0f, 74f, 236f, "idle");
            },
            ["story_phone_ring"] = (s, k) => PhoneShot(s, true),
            ["story_phone_quiet"] = (s, k) => PhoneShot(s, false),
            ["story_onemore"] = (s, k) => Tunnel(s, Theo(k), true, 0.9f),
            ["story_onemore_asked"] = (s, k) => Tunnel(s, Theo(k), true, 9f), // the same night, a minute earlier
            ["story_dome"] = (s, k) =>
            {
                s.SetName = "grey:dome";
                var small = PixelWrestlerPainter.Paint(Theo(k), "hands-up");
                StoryArt.Recolour(small, StoryArt.GreyKeepRed);
                s.Front = (c, t) => { c.FillEllipse(240, 178, 13f, 3f, new Rgba(0, 0, 0, 90), true); c.Draw(small, 240 - small.OriginX, 178 - small.OriginY); Flash(c, t); };
            },
            ["story_chair"] = (s, k) =>
            {
                // His boots in the ring over the heads of a front row on its feet, and one seat in it nobody is in front of.
                s.SetName = "grey:ringside";
                var a = Memory(s.Add(Theo(k))); a.NoShadow = true; a.Face = PixelFace.Hurt;
                a.At(0f, 120f, StoryArt.RingFeet, "idle").At(1f, 120f, StoryArt.RingFeet, "walk").At(3.6f, 236f, StoryArt.RingFeet, "stagger").At(5.6f, 236f, StoryArt.RingFeet, "stagger");
                s.Front = (c, t) =>
                {
                    StoryArt.NearRopes(c, true); StoryCrowd.Rail(c, true);
                    StoryCrowd.Row(c, "chair", Packed, (int)(t * 3.2f) % 2, i => FanMood.Cheer, true);
                    StoryArt.Chair(c, 240, StoryCrowd.RowY, false, true); StoryCrowd.ReservedCard(c, 240, StoryCrowd.RowY, true);
                    StoryCrowd.Behind(c, t, true, 34, 128, 356, 452);
                };
            },
            ["story_chair_after"] = (s, k) =>
            {
                // Nobody moves. Then, one after another, the hands go up to the faces.
                s.SetName = "grey:ringside";
                var a = Memory(s.Add(Theo(k))); a.NoShadow = true; a.Face = PixelFace.Hurt;
                a.At(0f, 232f, StoryArt.RingFeet, "down");
                s.Front = (c, t) =>
                {
                    StoryArt.NearRopes(c, true); StoryCrowd.Rail(c, true);
                    int n = Math.Max(0, Math.Min(Packed.Length, (int)((t - 1.5f) / 0.36f)));
                    StoryCrowd.Row(c, "after", Packed, n, i => i * 5 % Packed.Length < n && i % 4 != 1 ? FanMood.Covered : FanMood.Frozen, true);
                    StoryArt.Chair(c, 240, StoryCrowd.RowY, false, true); StoryCrowd.ReservedCard(c, 240, StoryCrowd.RowY, true);
                    StoryCrowd.Behind(c, t, false, 34, 128, 356, 452);
                };
            },
            ["story_string"] = (s, k) =>
            {
                s.SetName = "grey:sky";
                s.Front = (c, t) =>
                {
                    float f = Math.Max(0f, t - 1.2f);
                    StoryArt.Kite(c, 250 + f * 22f + 10 * Sin(f * 2.4f), 96 + 14f * f * f, 30, 0.22f + f * 0.9f, t, t < 1.2f, 60, 290);
                    if (f > 0f && f < 2f) // the string, let go
                        for (int i = 0; i < 22; i++) c.Line((int)(60 + i * 7), (int)(290 - i * 7 + f * f * 60 + 4 * Sin(i * 0.8f)), (int)(67 + i * 7), (int)(283 - i * 7 + f * f * 60 + 4 * Sin(i * 0.8f + 0.8f)), new Rgba(235, 238, 245, 150), true);
                };
            },
            ["story_black"] = (s, k) => s.SetName = "black",
            ["story_door_boots"] = (s, k) => Shots["story_door"](s, k),
            ["story_photo"] = (s, k) =>
            {
                // The two of us, in the frame by the door. Lightning crosses the glass.
                s.SetName = "grey:IndieHall";
                Shape(s.Add(new PixelLook { Body = PixelBody.Heavy })).At(0f, 196f, 240f, "idle");
                var th = Memory(s.Add(Theo(k))); th.Face = PixelFace.Happy; th.At(0f, 282f, 244f, "idle.down");
                s.Front = (c, t) =>
                {
                    Rgba wood = Rgba.Hex(0x3A2C2A), lit = Rgba.Hex(0x5A4640), wall = Rgba.Hex(0x15131C);
                    c.FillRect(0, 0, 90, 270, wall); c.FillRect(390, 0, 90, 270, wall); c.FillRect(0, 0, 480, 34, wall); c.FillRect(0, 252, 480, 18, wall);
                    c.FillRect(84, 28, 312, 12, wood); c.FillRect(84, 28, 312, 3, lit); c.FillRect(84, 246, 312, 12, wood); c.FillRect(84, 28, 12, 230, wood); c.FillRect(84, 28, 3, 230, lit); c.FillRect(384, 28, 12, 230, wood);
                    c.FillPolygon(new[] { 300f, 340f, 250f, 210f }, new[] { 40f, 40f, 246f, 246f }, new Rgba(220, 230, 250, 14), true);
                    Lightning(c, t - 1.5f);
                };
            },
            ["story_door"] = (s, k) =>
            {
                s.SetName = "door"; s.Fx = CineFx.None;
                var a = s.Add(new PixelLook { Boots = Rgba.Hex(0x101010), Trunks = Rgba.Hex(0x101010) }); a.Tint = StoryArt.Silhouette; a.TintName = "sil"; a.Outfit = PixelOutfit.Tracksuit;
                a.At(0f, 240f, 232f, "idle.down");
                s.Behind = (c, t) => { for (int i = 0; i < 46; i++) { int y = 22 + (int)((i * 37 + t * 210) % 180), x = 186 + i * 53 % 108; c.Line(x, y, x - 1, Math.Min(206, y + 6), new Rgba(220, 232, 250, 110), true); } };
                s.Front = (c, t) => { StoryArt.Boots(c, 284, 180); Lightning(c, t - 6.2f); }; // held by the laces
            },

            // Me, that night: only the edge of a face, beside a telephone that does not ring.
            ["story_never_rang"] = (s, k) =>
            {
                s.SetName = "close:grey:kitchen";
                s.Front = (c, t) =>
                {
                    StoryCloseUp.Prop(c, "phone", () => { var p = new PixelCanvas(90, 110); StoryArt.Phone(p, 48, 46, false, 0f); StoryArt.Recolour(p, StoryArt.Grey); return p; }, 262, 6);
                    StoryCloseUp.Draw(c, "me", shut => { var p = PixelLargePainter.Paint(new PixelLook { Body = PixelBody.Heavy }, "idle", 0, PixelFace.Neutral, PixelOutfit.Suit); if (p != null) { StoryArt.Recolour(p, StoryArt.Silhouette); StoryCloseUp.Solid(p, StoryArt.Silhouette(Rgba.White)); } return p; }, 128, 40, false, Rgba.Hex(0x9AA0B4), Rgba.Hex(0x0A0812), t, -1f, 0f);
                };
            },

            // A chapter's name on black, with the kite small above it.
            ["story_card"] = (s, k) => { s.SetName = "black"; s.Front = (c, t) => StoryArt.Kite(c, 240 + 3 * Sin(t * 1.3f), 74 + 2 * Sin(t * 1.9f), 13, 0.24f + 0.08f * Sin(t * 1.1f), t, false); },

            // ---------------------------------------------------------------- 1 the boots
            ["story_boots"] = (s, k) =>
            {
                s.SetName = "LockerRoom"; s.Bench = (206, (int)F);
                s.Add(k.Player).At(0f, 220f, F, PixelCutsceneArt.ActSit);
                s.Front = (c, t) => StoryArt.Boots(c, 300, 252);
            },
            ["story_curtain"] = (s, k) =>
            {
                s.SetName = "Backyard"; // the first ring, before anybody comes
                s.Add(k.Player).At(0f, 240f, 256f, "idle.up");
            },
            ["story_first_chair"] = (s, k) => FrontRow(s, "ringside_yard", "yard", Yard, i => i == 1 ? FanMood.Cheer : i == 3 ? FanMood.Stand : FanMood.Sit, c =>
            { StoryArt.SeatedBack(c, 240, StoryCrowd.RowY, MyCoat, MyHair); StoryArt.Boots(c, 304, StoryCrowd.RowY + 1); }, true),
            // ---------------------------------------------------------------- 2 learn to fall
            ["story_won"] = (s, k) => { s.SetName = "Backyard"; s.Add(k.Player).At(0f, 240f, F, PixelCutsceneArt.ActKneel); },
            ["story_lost"] = (s, k) => { s.SetName = "Backyard"; s.Add(k.Player).At(0f, 240f, F, "down").At(2.6f, 240f, F, PixelCutsceneArt.ActKneel); },
            ["story_hill_fall"] = (s, k) =>
            {
                s.SetName = "grey:hill";
                var th = Theo(k);
                var da = Memory(s.Add(Dad(th))); da.Outfit = PixelOutfit.Tracksuit;
                da.At(0f, 176f, F, PixelCutsceneArt.ActKneel).At(3.4f, 176f, F, PixelCutsceneArt.ActHelpUp);
                var c0 = s.Add(Child(th, Rgba.Hex(0x4C4E5C))); c0.Outfit = PixelOutfit.Tracksuit; c0.Scale = 0.6f; Memory(c0);
                c0.At(0f, 300f, F, "hands-up", true).At(1.2f, 300f, F, "down", true).At(3.8f, 292f, F, "idle", true);
            },
            ["story_again"] = (s, k) =>
            {
                s.SetName = "Gym";
                s.Add(k.Player).At(0f, 130f, F, "run").At(1.5f, 280f, F, "down").At(3.2f, 280f, F, PixelCutsceneArt.ActKneel).At(4.4f, 280f, F, "idle", true)
                    .At(5f, 280f, F, "run", true).At(6.6f, 130f, F, "idle");
            },

            // ---------------------------------------------------------------- 3 the man in the good suit
            ["story_crane_arrives"] = (s, k) =>
            {
                s.SetName = "Corridor";
                s.Add(k.Player).At(0f, 160f, F, PixelCutsceneArt.ActCarry).At(2f, 160f, F, "idle");
                Suit(s.Add(Crane), false).At(0f, 470f, F, "walk", true).At(2.6f, 300f, F, "idle", true);
                s.Front = (c, t) => StoryArt.Boots(c, 116, 252);
            },
            ["story_grant"] = (s, k) =>
            {
                s.SetName = "Corridor";
                s.Add(k.Player).At(0f, 104f, F, PixelCutsceneArt.ActStare);
                Suit(s.Add(Crane), false).At(0f, 366f, 244f, "idle", true);
                s.Add(k.Rival).At(0f, 420f, F, "walk", true).At(1.8f, 262f, F, "idle", true).At(3f, 262f, F, PixelCutsceneArt.ActProud, true);
            },
            ["story_crane_close"] = (s, k) => { s.SetName = "dark:Corridor"; Suit(s.Add(Crane), false).At(0f, 240f, F, "idle.down"); },

            // ---------------------------------------------------------------- 4 the empty chair
            ["story_studio"] = (s, k) =>
            {
                s.SetName = "TvStudio";
                s.Add(k.Player).At(0f, 170f, F, "idle");
                Suit(s.Add(Crane), false).At(0f, 460f, F, "walk", true).At(2f, 300f, F, "idle", true).At(3.4f, 300f, F, PixelCutsceneArt.ActPoint, true);
            },
            ["story_thank"] = (s, k) => Face(s, "close:LockerRoom", "thank", k.Player, PixelOutfit.Gear, 250, true, Rgba.Hex(0xBFD8E8), 2.2f),
            ["story_whose"] = (s, k) =>
            {
                s.SetName = "LockerRoom"; s.Bench = (246, (int)F);
                var p = s.Add(k.Player); p.Face = PixelFace.Hurt; p.At(0f, 260f, F, PixelCutsceneArt.ActSit);
                Older(s).At(0f, 92f, 254f, "idle");
            },
            ["story_turned"] = (s, k) => EmptyHouse(s, "dark:ringside_empty", Packed, true, c => StoryArt.Chair(c, 240, StoryCrowd.RowY, true)),
            // ---------------------------------------------------------------- 5 one more match
            ["story_hurt"] = (s, k) =>
            {
                s.SetName = "TvStudio";
                var p = s.Add(k.Player); p.Face = PixelFace.Hurt; p.At(0f, 220f, F, "down");
                s.Add(PixelRefereePoses.Look()).At(0f, 420f, 240f, "walk", true).At(1.4f, 340f, 242f, PixelRefereePoses.Kneel, true);
            },
            ["story_say_no"] = (s, k) =>
            {
                s.SetName = "LockerRoom"; s.Bench = (156, (int)F);
                var p = s.Add(k.Player); p.Face = PixelFace.Hurt; p.At(0f, 170f, F, PixelCutsceneArt.ActSit);
                Suit(s.Add(Crane), false).At(0f, 450f, F, "walk", true).At(1.8f, 330f, F, "idle", true).At(3f, 330f, F, StoryFigures.Watch, true).At(6.4f, 330f, F, "idle", true);
            },
            ["story_between"] = (s, k) =>
            {
                s.SetName = "LockerRoom"; s.Bench = (96, (int)F);
                var p = s.Add(k.Player); p.Face = PixelFace.Hurt; p.At(0f, 110f, F, PixelCutsceneArt.ActSit);
                Suit(s.Add(Crane), false).At(0f, 366f, F, "idle", true);
                Older(s).At(0f, 150f, 254f, "walk").At(1.6f, 250f, 254f, "idle");
            },
            ["story_turned_back"] = (s, k) => EmptyHouse(s, "ringside_empty", WithBoots, false, c => { StoryArt.Chair(c, 240, StoryCrowd.RowY); StoryArt.Boots(c, 304, StoryCrowd.RowY + 1); }),
            // ---------------------------------------------------------------- 6 the boy from Greenwich
            ["story_grant_tunnel"] = (s, k) => Tunnel(s, k.Rival, false, 10f),
            ["story_grant_walk"] = (s, k) =>
            {
                s.SetName = "Curtain";
                s.Add(k.Rival).At(0f, 270f, 256f, "walk.up").At(4f, 246f, 226f, "idle.up");
                s.Add(k.Player).At(0f, 92f, F, PixelCutsceneArt.ActStare);
            },

            // ---------------------------------------------------------------- 7 the phone call
            ["story_rain"] = (s, k) =>
            {
                s.SetName = "Road"; s.Fx = CineFx.Rain;
                var g = s.Add(k.Rival); g.Outfit = PixelOutfit.Tracksuit; g.Face = PixelFace.Hurt; g.At(0f, 440f, F, "walk", true).At(2.6f, 304f, F, "idle", true);
                Older(s).At(0f, 150f, F, "idle");
            },
            ["story_asked_close"] = (s, k) => { Face(s, "close:Road", "asked", k.Player, PixelOutfit.Tracksuit, 250, true, Rgba.Hex(0xFFE9A8), 1.8f); s.Fx = CineFx.Rain; },
            ["story_he_asked"] = (s, k) =>
            {
                s.SetName = "Road"; s.Fx = CineFx.Rain;
                var p = s.Add(k.Player); p.Outfit = PixelOutfit.Tracksuit; p.Face = PixelFace.Hurt; p.At(0f, 300f, F, "idle", true);
                Older(s).At(0f, 186f, F, "idle").At(1.5f, 186f, F, StoryFigures.Kneel);
            },
            // ---------------------------------------------------------------- the last night
            ["story_grant_ready"] = (s, k) =>
            {
                s.SetName = "Curtain"; s.Fx = CineFx.Spotlight;
                var g = s.Add(k.Rival); g.Face = PixelFace.Hurt; g.At(0f, 240f, F, "idle.down").At(2.4f, 240f, F, "stagger");
            },
            ["story_two_chairs"] = (s, k) => FrontRow(s, "ringside", "two", Pair, i => i % 3 == 1 ? FanMood.Stand : FanMood.Sit, c =>
            { StoryArt.SeatedBack(c, 176, StoryCrowd.RowY, MyCoat, MyHair); StoryArt.Chair(c, 304, StoryCrowd.RowY); StoryCrowd.ReservedCard(c, 304, StoryCrowd.RowY, false); StoryArt.Boots(c, 240, StoryCrowd.RowY); }),
            ["story_end_won"] = (s, k) =>
            {
                s.SetName = "BigArena"; s.Fx = CineFx.Flashes;
                s.Add(k.Player).At(0f, 152f, F, "idle").At(3f, 152f, F, "idle");
                var g = s.Add(k.Rival); g.Face = PixelFace.Hurt; g.At(0f, 330f, F, PixelCutsceneArt.ActKneel, true);
            },
            ["story_end_lost"] = (s, k) =>
            {
                s.SetName = "BigArena"; s.Fx = CineFx.Flashes;
                var p = s.Add(k.Player); p.Face = PixelFace.Hurt; p.At(0f, 140f, F, PixelCutsceneArt.ActKneel);
                var g = s.Add(k.Rival); g.Face = PixelFace.Hurt; g.At(0f, 326f, F, "stagger", true).At(2.4f, 326f, F, PixelCutsceneArt.ActKneel, true);
            },
            ["story_get_up"] = (s, k) =>
            {
                s.SetName = "BigArena";
                var g = s.Add(k.Rival); g.Face = PixelFace.Hurt; g.At(0f, 200f, F, PixelCutsceneArt.ActKneel);
                Suit(s.Add(Crane), false).At(0f, 460f, F, "walk", true).At(1.6f, 330f, F, "idle", true).At(2.6f, 330f, F, StoryFigures.Watch, true);
            },
            ["story_father"] = (s, k) => FrontRow(s, "ringside", "father", Pair, i => FanMood.Sit, c =>
            { StoryArt.SeatedBack(c, 176, StoryCrowd.RowY, MyCoat, MyHair); StoryArt.SeatedBack(c, 304, StoryCrowd.RowY, Rgba.Hex(0x5A4634), Rgba.Hex(0xB0A898)); StoryArt.Boots(c, 240, StoryCrowd.RowY); }),
            ["story_grant_close"] = (s, k) => Face(s, "close:BigArena", "grant", k.Rival, PixelOutfit.Gear, 214, false, Rgba.Hex(0xFFE2B0), 2.6f),
            ["story_no"] = (s, k) =>
            {
                s.SetName = "BigArena";
                Suit(s.Add(Crane), false).At(0f, 366f, F, "idle", true);
                s.Add(k.Rival).At(0f, 226f, F, PixelCutsceneArt.ActKneel).At(1f, 226f, F, "idle");
                s.Add(k.Player).At(0f, 40f, F, "walk").At(5f, 40f, F, "walk").At(6.2f, 130f, F, PixelCutsceneArt.ActStare);
            },
            ["story_crane_alone"] = (s, k) =>
            {
                s.SetName = "ringside_empty";
                s.Behind = (c, t) => { StoryArt.NearRopes(c, false); StoryCrowd.Rail(c, false); StoryCrowd.EmptyRow(c, Packed, false); StoryArt.Chair(c, 240, StoryCrowd.RowY); };
                Suit(s.Add(Crane), false).At(0f, 240f, 268f, StoryFigures.Call);
                s.Front = (c, t) =>
                {
                    int off = Math.Min(2, (int)(t / 1.4f)); // the lights go out one bank at a time
                    for (int i = 0; i < off; i++) c.FillRect(i % 2 == 0 ? i / 2 * 120 : 480 - (i / 2 + 1) * 120, 0, 120, 270, new Rgba(4, 3, 10, 205), true);
                };
            },
            ["story_crane_nobody"] = (s, k) =>
            {
                s.SetName = "close:ringside_empty";
                s.Front = (c, t) =>
                {
                    StoryCloseUp.Draw(c, "crane", shut => StoryFigures.Crane(Crane, shut ? StoryFigures.CallFrontShut : StoryFigures.CallFront, 0), 240, 34, false, Rgba.Hex(0xA8D8F0), Rgba.Hex(0x0A0812), t, -1f, 4.3f);
                    float dark = Math.Max(0f, Math.Min(1f, (t - 3.6f) / 0.25f)); // and the last bank, over him
                    if (dark > 0f) c.FillRect(0, 0, c.Width, c.Height, new Rgba(4, 3, 10, (byte)(178 * dark)), true);
                };
            },
            ["story_stayed"] = (s, k) =>
            {
                var gear = k.Player.Trunks; var hair = HairFromBehind(k.Player);
                EmptyHouse(s, "ringside_empty", Pair, false, c =>
                { StoryArt.SeatedBack(c, 176, StoryCrowd.RowY, MyCoat, MyHair); StoryArt.SeatedBack(c, 304, StoryCrowd.RowY, gear, hair); StoryArt.Boots(c, 240, StoryCrowd.RowY); });
            },
            // ---------------------------------------------------------------- afterwards
            ["story_lake"] = (s, k) =>
            {
                // Two chairs again. Father and son, a line each, nothing biting.
                s.SetName = "lake";
                var hair = HairFromBehind(k.Rival);
                s.Front = (c, t) =>
                {
                    StoryArt.SeatedBack(c, 184, StoryCrowd.RowY, Rgba.Hex(0xC8A850), hair); StoryArt.SeatedBack(c, 296, StoryCrowd.RowY, Rgba.Hex(0x5A4634), Rgba.Hex(0xB0A898));
                    Rod(c, 151, 196, 84, 104, 58, 166, t, 0f); Rod(c, 329, 196, 412, 98, 440, 158, t, 1.7f);
                    float j = t - 6.2f; // one jumps, well clear of both lines
                    if (j > 0f && j < 0.9f) { int x = 252 + (int)(j * 26), y = 162 - (int)(52 * j * (0.9f - j) / 0.2f * 0.4f); c.FillEllipse(x, y, 4, 2, Rgba.Hex(0xE8EEF4)); c.FillRect(x - 6, y - 1, 2, 3, Rgba.Hex(0xE8EEF4)); }
                    foreach (var (at, x) in new[] { (6.2f, 252), (7.1f, 275) }) { float r = t - at; if (r > 0f && r < 1.8f) { int w = (int)(4 + r * 16); var ring = new Rgba(255, 236, 214, (byte)(150 * (1f - r / 1.8f))); c.FillRect(x - w, 163, w * 2, 1, ring, true); c.FillRect(x - w / 2, 166, w, 1, ring, true); } }
                };
            },
            ["story_watch"] = (s, k) => EmptyHouse(s, "ringside_empty", Packed, true, c =>
            {
                StoryArt.Chair(c, 240, StoryCrowd.RowY);
                var gold = Rgba.Hex(0xD8B048); int x = 240, y = 256; // on the floor under it
                c.FillEllipse(x, y + 2, 34, 7, new Rgba(255, 246, 220, 46), true);
                c.FillRect(x - 17, y - 2, 34, 6, Rgba.Hex(0x140E1C)); c.FillRect(x - 16, y - 1, 32, 4, Rgba.Hex(0x4A3226));
                c.FillEllipse(x, y, 8, 7, Rgba.Hex(0x140E1C)); c.FillEllipse(x, y, 7, 6, gold); c.FillEllipse(x, y, 5, 4, Rgba.Hex(0xF4F0E4));
                c.Line(x, y, x, y - 3, Rgba.Hex(0x140E1C)); c.Line(x, y, x + 3, y + 1, Rgba.Hex(0x140E1C));
            }),
            ["story_friday"] = (s, k) =>
            {
                var p = s.Add(k.Player); p.NoShadow = true; p.At(0f, 96f, StoryArt.RingFeet, "walk").At(2.6f, 214f, StoryArt.RingFeet, "idle").At(4.4f, 214f, StoryArt.RingFeet, "hands-up");
                FrontRow(s, "ringside", "friday", WithBoots, i => i % 2 == 1 ? FanMood.Cheer : FanMood.Sit, c =>
                { StoryArt.SeatedBack(c, 240, StoryCrowd.RowY, MyCoat, MyHair); StoryArt.Boots(c, 304, StoryCrowd.RowY); });
            },
            // ---------------------------------------------------------------- the last bell of any career
            ["story_final_bell"] = (s, k) =>
            {
                s.SetName = "BigArena"; s.Fx = CineFx.Flashes | CineFx.Confetti;
                s.Add(k.Player).At(0f, 240f, F, "idle.down").At(3.6f, 240f, F, PixelCutsceneArt.ActWave).At(5.6f, 240f, F, PixelCutsceneArt.ActKneel);
            },
            ["story_boots_left"] = (s, k) =>
            {
                s.SetName = "dark:BigArena"; s.Fx = CineFx.Spotlight;
                var boots = k.Player.Boots;
                s.Front = (c, t) =>
                {
                    c.FillEllipse(240, 250, 58, 12, new Rgba(255, 246, 220, 60), true);
                    StoryArt.Boots(c, 240, 252, 1, boots);
                };
            },
            // ---------------------------------------------------------------- 10 the boots, again
            ["story_last_boots"] = (s, k) =>
            {
                // The building is empty: the pair that was just left there, and Theo's beside it.
                s.SetName = "dark:BigArena"; s.Fx = CineFx.Spotlight;
                var worn = k.Player.Boots;
                s.Front = (c, t) =>
                {
                    c.FillEllipse(240, 250, 84, 13, new Rgba(255, 246, 220, 60), true);
                    StoryArt.Boots(c, 210, 252, 1, worn); StoryArt.Boots(c, 268, 252);
                };
            },
            ["story_child"] = (s, k) =>
            {
                s.SetName = "Corridor";
                var p = s.Add(k.Player); p.Face = PixelFace.Happy; p.Outfit = PixelOutfit.Tracksuit; p.At(0f, 176f, F, "idle").At(3.4f, 176f, F, PixelCutsceneArt.ActKneel);
                var c0 = s.Add(Child(new PixelLook { Hair = Rgba.Hex(0x5A3A1E), Skin = Rgba.Hex(0xD8A070) }, Rgba.Hex(0x3C78B8))); c0.Outfit = PixelOutfit.Tracksuit; c0.Scale = 0.6f;
                c0.At(0f, 400f, F, "walk", true).At(1.6f, 292f, F, "idle", true);
            },
            ["story_new_chair"] = (s, k) =>
            {
                var kid = s.Add(new PixelLook { Trunks = Rgba.Hex(0x3C78B8), Boots = Rgba.Hex(0xF0F0F0), Hair = Rgba.Hex(0x5A3A1E), Skin = Rgba.Hex(0xD8A070) }); kid.NoShadow = true; kid.At(0f, 120f, StoryArt.RingFeet, "walk").At(3f, 270f, StoryArt.RingFeet, "idle");
                var gear = k.Player.Trunks; var hair = HairFromBehind(k.Player);
                FrontRow(s, "ringside_yard", "yard2", Yard, i => i % 2 == 1 ? FanMood.Cheer : FanMood.Sit, c =>
                { StoryArt.SeatedBack(c, 240, StoryCrowd.RowY, gear, hair); StoryArt.Boots(c, 304, StoryCrowd.RowY + 1); }, true);
            },
        };

        public static IEnumerable<string> Names => Shots.Keys;

        public static bool Has(string name) => name != null && Shots.ContainsKey(name);

        public static CineScene Build(string name, CineCast cast)
        {
            cast = cast ?? new CineCast();
            var s = new CineScene { Place = CinePlace.LockerRoom, Duration = 8f, Hero = 4f, Zoom = 1f, ExactFrame = true };
            Shots[name](s, cast);
            return s;
        }

        // ------------------------------------------------------------------ shared stagings

        /// <summary>Where the others in the front row stand: round one chair in the middle, round one with the boots beside it,
        /// round two with the boots between them, and the few who come to a back yard.</summary>
        static readonly int[] Packed = { -16, 48, 112, 176, 304, 368, 432, 496 }, WithBoots = { -16, 48, 112, 176, 368, 432, 496 }, Pair = { -16, 48, 112, 368, 432, 496 }, Yard = { 34, 112, 392, 456 };

        /// <summary>A chair of the story in a front row with people in it.</summary>
        static void FrontRow(CineScene s, string set, string name, int[] others, Func<int, FanMood> mood, Action<PixelCanvas> middle, bool garden = false)
        {
            s.SetName = set;
            s.Front = (c, t) =>
            {
                StoryArt.NearRopes(c, false); if (!garden) StoryCrowd.Rail(c, false);
                StoryCrowd.Row(c, name, others, (int)(t * 2.6f) % 2, mood, false, garden);
                middle(c);
                if (!garden) StoryCrowd.Behind(c, t, false, 20, 404, 470);
            };
        }

        /// <summary>The same row when everybody has gone home.</summary>
        static void EmptyHouse(CineScene s, string set, int[] others, bool dark, Action<PixelCanvas> middle)
        {
            s.SetName = set;
            PixelCanvas row = null;
            s.Front = (c, t) =>
            {
                if (row == null)
                {
                    row = new PixelCanvas(c.Width, c.Height); StoryArt.NearRopes(row, false); StoryCrowd.Rail(row, false); StoryCrowd.EmptyRow(row, others, false);
                    StoryArt.Recolour(row, k => k.Shade(0.62f)); // the light is on the one that matters
                    if (dark) StoryArt.Recolour(row, StoryArt.Dark);
                    middle(row);
                }
                c.Draw(row, 0, 0);
            };
        }

        /// <summary>A fishing rod from the hand to its tip, and the line down to a float that bobs.</summary>
        static void Rod(PixelCanvas c, int x0, int y0, int x1, int y1, int fx, int fy, float t, float phase)
        {
            int bob = (int)Math.Round(1.4f * Sin(t * 1.6f + phase));
            for (int i = 0; i < 2; i++) c.Line(x0, y0 + i, x1, y1 + i, Rgba.Hex(i == 0 ? 0xB08A5A : 0x140E1C));
            c.Line(x1, y1, fx, fy + bob, new Rgba(240, 240, 248, 150), true);
            c.FillRect(fx - 1, fy + bob, 4, 3, StoryArt.KiteRed); c.FillRect(fx - 1, fy + bob + 3, 4, 2, Rgba.White);
            c.FillRect(fx - 7, fy + 6, 16, 1, new Rgba(255, 236, 214, 90), true);
        }

        static Rgba HairFromBehind(PixelLook l) => l.Head == PixelHead.Bald ? l.Skin : l.Head == PixelHead.Mask ? l.Boots : l.Hair;

        /// <summary>One face, close, hurting quietly.</summary>
        static void Face(CineScene s, string set, string name, PixelLook look, PixelOutfit outfit, int x, bool flip, Rgba light, float tearAt)
        {
            s.SetName = set;
            s.Front = (c, t) => StoryCloseUp.Draw(c, name + look.Key, shut =>
            {
                var p = PixelLargePainter.Paint(look, "idle", 0, shut ? PixelFace.SadShut : PixelFace.Sad, outfit);
                if (p != null) { var pal = PixelWrestlerPainter.Palette(look); StoryCloseUp.Tidy(p, pal[2], pal[3]); }
                return p;
            }, x, 34, flip, light, Rgba.Hex(0x120E1E), t, look.Head == PixelHead.Mask ? -1f : tearAt);
        }

        static float Sin(float x) => (float)Math.Sin(x);

        static CineActor Memory(CineActor a) { a.Tint = StoryArt.GreyKeepRed; a.TintName = "mem"; return a; }

        /// <summary>The manager in the old days, a wrestler too: a dark shape in a coat, never a face.</summary>
        static CineActor Shape(CineActor a) { a.Tint = StoryArt.Silhouette; a.TintName = "me"; a.Outfit = PixelOutfit.Suit; return a; }

        /// <summary>The manager now.</summary>
        static CineActor Older(CineScene s)
        {
            var a = s.Add(new PixelLook { Head = PixelHead.ShortHair });
            a.Tint = StoryArt.Silhouette; a.TintName = "me"; a.Painter = StoryFigures.Manager; a.PainterName = "manager";
            return a;
        }

        static CineActor Suit(CineActor a, bool memory)
        {
            a.Painter = StoryFigures.Crane; a.PainterName = "crane";
            if (memory) { a.Tint = StoryArt.Grey; a.TintName = "grey"; }
            return a;
        }

        static void HillShot(CineScene s, CineCast k, bool memory)
        {
            s.SetName = memory ? "grey:hill" : "hill";
            var th = Theo(k);
            // Everyday clothes and a red jacket, both times: the second hill is the first one, handed on.
            if (memory) { var p = Memory(s.Add(Dad(th))); p.Outfit = PixelOutfit.Tracksuit; p.Face = PixelFace.Happy; p.At(0f, 128f, F, PixelCutsceneArt.ActKneel); }
            else { var p = s.Add(Dad(k.Player)); p.Outfit = PixelOutfit.Tracksuit; p.Face = PixelFace.Happy; p.At(0f, 128f, F, PixelCutsceneArt.ActKneel); }
            var kid = s.Add(Child(memory ? th : new PixelLook { Hair = Rgba.Hex(0x5A3A1E), Skin = Rgba.Hex(0xD8A070) }, memory ? Rgba.Hex(0x4C4E5C) : Rgba.Hex(0x3C78B8)));
            kid.Outfit = PixelOutfit.Tracksuit; kid.Scale = 0.6f; kid.Face = PixelFace.Happy;
            if (memory) Memory(kid);
            kid.At(0f, 218f, F, PixelCutsceneArt.ActHelpUp);
            s.Behind = (c, t) => StoryArt.Kite(c, 372 + 10 * Sin(t * 0.8f), 58 + 7 * Sin(t * 1.2f), 20, 0.3f + 0.12f * Sin(t), t, true, 244, 192);
        }

        static void PhoneShot(CineScene s, bool ringing)
        {
            s.SetName = "grey:kitchen";
            // Four rings, then it gives up.
            s.Front = (c, t) => StoryArt.Phone(c, 262, 96, ringing && t < 8.4f && t % 2.1f < 1.2f, t);
        }

        /// <summary>Behind the curtain: somebody hurt on one knee, and Crane standing over them.</summary>
        static void Tunnel(CineScene s, PixelLook hurt, bool memory, float watchAt)
        {
            s.SetName = memory ? "grey:Curtain" : "Curtain";
            var a = s.Add(hurt); a.Face = PixelFace.Hurt; if (memory) Memory(a);
            a.At(0f, 196f, F, PixelCutsceneArt.ActKneel);
            Suit(s.Add(Crane), memory).At(0f, 316f, F, "idle", true).At(watchAt, 316f, F, StoryFigures.Watch, true);
        }

        /// <summary>Two quick flickers, then gone.</summary>
        static void Lightning(PixelCanvas c, float t)
        {
            if (t < 0f || t > 0.7f) return;
            float a = t < 0.08f ? 0.34f : t < 0.16f ? 0.06f : 0.26f * (1f - (t - 0.16f) / 0.54f);
            c.FillRect(0, 0, c.Width, c.Height, new Rgba(206, 220, 255, (byte)(255 * a)), true);
        }

        static void Flash(PixelCanvas c, float t)
        {
            for (int i = 0; i < 5; i++)
            {
                int step = (int)(t * 6f) + i * 5; if (step % 4 != 0) continue;
                int x = 20 + step * 7919 % 440, y = 58 + step * 104729 % 70;
                c.FillRect(x - 2, y, 5, 1, Rgba.White); c.FillRect(x, y - 2, 1, 5, Rgba.White);
            }
        }
    }
}
