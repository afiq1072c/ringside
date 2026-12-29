using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>Who is in the cutscenes right now: the player's wrestler as picked, The Rival, and one more.</summary>
    public sealed class CineCast
    {
        public PixelLook Player = new PixelLook();
        public PixelLook Rival = new PixelLook { Trunks = Rgba.Hex(0x6A3CC8), Boots = Rgba.Hex(0x1C1420), Head = PixelHead.LongHair };
        public PixelLook Other = new PixelLook { Trunks = Rgba.Hex(0x2D7FD0), Boots = Rgba.Hex(0xF4F1EA), Head = PixelHead.Bald };
        /// <summary>Everybody who has retired in this save, in order; the last one is in the ringside chair now.</summary>
        public List<PixelLook> Retired = new List<PixelLook> { new PixelLook { Trunks = Rgba.Hex(0x2E8C6A), Boots = Rgba.Hex(0xE0A030), Hair = Rgba.Hex(0x6A3A1E) } };
        public PixelLook Star => Retired[Retired.Count - 1];
    }

    /// <summary>
    /// Every cutscene by name, staged with a <see cref="CineCast"/>. The first names match the cinematic stills they
    /// replace (UI/Cinematics), so every screen that showed a still now shows the player's own wrestler.
    /// </summary>
    public static class CineScenes
    {
        /// <summary>Feet line in the ring, ring centre, and the two marks of a face-off.</summary>
        const float Mat = 158f, Mid = 240f, Left = 198f, Right = 282f;

        public static readonly string[] Names =
        {
            "walk_to_curtain", "intro_entrance", "title_arena", "train_weights", "train_ropes", "train_sparring",
            "tier0_backyard", "tier1_indie_hall", "tier2_tv_studio", "tier3_stadium", "the_fall", "title_win_raise", "title_win_kneel",
            "debut", "first_win", "graduation", "depart", "return_home", "rival_face_off", "contender", "title_loss",
            "injury", "comeback", "tier_down", "tournament", "signed", "farewell",
            "breakthrough", "breakthrough_dojo", "upset", "slump", "rival_ambush", "rival_ring", "injury_locker",
            "title_loss_alone", "tag_formed", "tag_split", "anniversary", "dream_announce", "marked", "mentor",
            "title_defense", "released", "cleared", "rival_taunt",
        };

        public static bool Has(string name) => Array.IndexOf(Names, name) >= 0 || StoryScenes.Has(name);

        public static CineScene Build(string name, CineCast cast)
        {
            cast = cast ?? new CineCast();
            if (StoryScenes.Has(name)) return StoryScenes.Build(name, cast);
            var me = cast.Player ?? new PixelLook();
            var foe = cast.Rival ?? me;
            var friend = cast.Other ?? me;
            var refLook = PixelRefereePoses.Look();
            var s = new CineScene();
            switch (name)
            {
                case "walk_to_curtain":
                    s.Place = CinePlace.Corridor; s.Duration = 5f; s.Hero = 3f;
                    s.Add(me).At(0f, Mid, 262f, "walk.up").At(3.6f, Mid, 196f, "walk.up").At(3.8f, Mid, 196f, "idle.up");
                    break;
                case "intro_entrance":
                    s.Place = CinePlace.Curtain; s.Duration = 5f; s.Hero = 3f; s.Fx = CineFx.Pyro;
                    s.Add(me).At(0f, Mid, 178f, "walk.down").At(1.8f, Mid, 222f, "walk.down").At(2f, Mid, 222f, "idle.down")
                        .At(2.6f, Mid, 222f, "hands-up").At(4f, Mid, 222f, "flex");
                    break;
                case "rival_taunt":
                    s.Place = CinePlace.Curtain; s.Duration = 6f; s.Hero = 3f; s.Fx = CineFx.Spotlight;
                    s.Add(foe).At(0f, Mid, 178f, "walk.down").At(1.8f, Mid, 222f, "walk.down").At(2f, Mid, 222f, "idle.down")
                        .At(2.6f, Mid, 222f, "point").At(4.2f, Mid, 222f, "taunt");
                    break;
                case "title_arena":
                    s.Place = CinePlace.BigArena; s.Duration = 8f; s.Crowd = 1; s.Fx = CineFx.Flashes;
                    s.Open = s.Duration; // the whole arena all the way through: it sits behind the title
                    s.Add(me).At(0f, 160f, Mat, "walk").At(2f, Left, Mat, "ready");
                    s.Add(foe).At(0f, 320f, Mat, "walk", true).At(2f, Right, Mat, "ready", true);
                    s.Add(refLook).At(0f, Mid, 132f, PixelRefereePoses.Watch);
                    break;
                case "train_weights":
                    s.Place = CinePlace.Gym; s.Duration = 6f;
                    var lifter = s.Add(me); lifter.Barbell = true;
                    for (int i = 0; i < 4; i++) lifter.At(i * 1.6f, Mid, 222f, "idle").At(i * 1.6f + 0.6f, Mid, 222f, "hands-up").At(i * 1.6f + 1.3f, Mid, 222f, "hands-up");
                    break;
                case "train_ropes":
                    s.Place = CinePlace.Dojo; s.Duration = 6f;
                    s.Add(me).At(0f, 150f, Mat, "run").At(1.1f, 334f, Mat, "rebound", true).At(1.35f, 334f, Mat, "run", true)
                        .At(2.45f, 146f, Mat, "rebound").At(2.7f, 146f, Mat, "run").At(3.8f, 334f, Mat, "rebound", true)
                        .At(4.05f, 334f, Mat, "run", true).At(5.1f, Mid, Mat, "flex", true);
                    s.Add(friend).At(0f, Mid, 130f, "idle");
                    break;
                case "train_sparring":
                    s.Place = CinePlace.Dojo; s.Duration = 6f;
                    var a = s.Add(me).At(0f, 214f, Mat, "ready");
                    var b = s.Add(friend).At(0f, 262f, Mat, "ready", true);
                    for (int i = 0; i < 4; i++)
                    {
                        float t = 0.4f + i * 1.3f;
                        bool mine = i % 2 == 0;
                        (mine ? a : b).At(t, mine ? 214f : 262f, Mat, "windup", !mine).At(t + 0.3f, mine ? 224f : 252f, Mat, "forearm", !mine).At(t + 0.7f, mine ? 214f : 262f, Mat, "ready", !mine);
                        (mine ? b : a).At(t + 0.3f, mine ? 262f : 214f, Mat, "hit-react", mine).At(t + 0.8f, mine ? 262f : 214f, Mat, "ready", mine);
                    }
                    break;
                case "tier0_backyard": FaceUp(s, CinePlace.Backyard, me, foe, refLook); break;
                case "tier1_indie_hall": FaceUp(s, CinePlace.IndieHall, me, foe, refLook); break;
                case "tier2_tv_studio": FaceUp(s, CinePlace.TvStudio, me, foe, refLook); break;
                case "tier3_stadium": FaceUp(s, CinePlace.BigArena, me, foe, refLook); s.Fx = CineFx.Flashes; break;
                case "the_fall":
                    s.Place = CinePlace.LockerRoom; s.Duration = 8f; s.Fx = CineFx.Spotlight;
                    s.Bench = ((int)Mid, 214);
                    s.Add(me).At(0f, Mid, 218f, PixelCutsceneArt.ActSit);
                    break;
                case "title_win_raise":
                    s.Place = CinePlace.BigArena; s.Duration = 8f; s.Crowd = 2; s.Fx = CineFx.Confetti | CineFx.Flashes;
                    s.Add(me).Belt().At(0f, 262f, 170f, "idle.down").At(0.8f, 262f, 170f, PixelCutsceneArt.ActBeltUp);
                    s.Add(refLook).At(0f, 346f, 150f, PixelRefereePoses.Idle, true);
                    s.Add(foe).At(0f, 160f, 150f, "down");
                    break;
                case "title_win_kneel":
                    s.Place = CinePlace.BigArena; s.Duration = 6f; s.Crowd = 2; s.Fx = CineFx.Confetti;
                    s.Add(me).Belt(1.2f).At(0f, 262f, 164f, PixelCutsceneArt.ActKneel);
                    s.Add(refLook).At(0f, 372f, 150f, PixelRefereePoses.Idle, true).At(1.2f, 326f, 146f, PixelRefereePoses.Idle, true);
                    s.Add(foe).At(0f, 164f, 150f, "down");
                    break;

                case "debut":
                    s.Place = CinePlace.Curtain; s.Duration = 5f; s.Hero = 3f; s.Fx = CineFx.Spotlight;
                    s.Add(me).At(0f, Mid, 178f, "walk.down").At(2.4f, Mid, 214f, "walk.down").At(2.6f, Mid, 214f, "idle.down").At(3.4f, Mid, 214f, PixelCutsceneArt.ActProud);
                    break;
                case "first_win":
                    s.Place = CinePlace.Backyard; s.Duration = 5f; s.Crowd = 2; s.Hero = 2f;
                    s.Add(me).At(0f, Mid, Mat, "kneel").At(1.2f, Mid, Mat, "idle.down").At(1.8f, Mid, Mat, "hands-up");
                    s.Add(refLook).At(0f, 312f, Mat, "walk", true).At(1.4f, 270f, Mat, PixelRefereePoses.Idle, true);
                    s.Add(foe).At(0f, 160f, 180f, "down");
                    break;
                case "graduation":
                    s.Place = CinePlace.Dojo; s.Duration = 6f; s.Crowd = 1; s.Hero = 4f;
                    s.Add(me).At(0f, Left, Mat, PixelCutsceneArt.ActBow).At(3f, Left, Mat, "idle").At(4f, Left, Mat, PixelCutsceneArt.ActProud);
                    s.Add(friend).At(0f, 330f, Mat, "walk", true).At(1.8f, 236f, Mat, "idle", true).At(2.4f, 236f, Mat, PixelCutsceneArt.ActPoint, true).At(3.4f, 236f, Mat, PixelCutsceneArt.ActBow, true);
                    s.Add(refLook).At(0f, 160f, 134f, PixelRefereePoses.Watch);
                    s.Add(foe).At(0f, 320f, 134f, "idle", true);
                    break;
                case "depart":
                    s.Place = CinePlace.Airport; s.Duration = 6f; s.Hero = 1.5f;
                    s.Add(me).At(0f, 140f, 224f, PixelCutsceneArt.ActCarry).At(1.6f, 140f, 224f, PixelCutsceneArt.ActCarry).At(5.4f, 500f, 224f, PixelCutsceneArt.ActCarry);
                    s.Add(friend).At(0f, 92f, 224f, "idle").At(1.6f, 92f, 224f, PixelCutsceneArt.ActWave);
                    break;
                case "return_home":
                    s.Place = CinePlace.Airport; s.Duration = 6f; s.Hero = 4f;
                    s.Add(me).At(0f, 500f, 224f, PixelCutsceneArt.ActCarry, true).At(3.2f, 258f, 224f, PixelCutsceneArt.ActCarry, true).At(4.2f, 258f, 224f, PixelCutsceneArt.ActProud, true);
                    s.Add(friend).At(0f, 180f, 224f, "idle").At(2.6f, 180f, 224f, "idle").At(3.4f, 214f, 224f, "walk").At(3.8f, 220f, 224f, PixelCutsceneArt.ActWave);
                    break;
                case "rival_face_off":
                    s.Place = CinePlace.Corridor; s.Duration = 7f; s.Hero = 4f;
                    s.Add(me).At(0f, 214f, 232f, PixelCutsceneArt.ActStare).At(3.8f, 214f, 232f, PixelCutsceneArt.ActStare).At(4f, 198f, 232f, "stagger").At(4.8f, 206f, 232f, "ready");
                    s.Add(foe).At(0f, 430f, 232f, "walk", true).At(2.4f, 252f, 232f, "idle", true).At(3f, 252f, 232f, "point", true)
                        .At(3.8f, 236f, 232f, "strike", true).At(4.6f, 252f, 232f, PixelCutsceneArt.ActStare, true);
                    break;
                case "contender":
                    s.Place = CinePlace.TvStudio; s.Duration = 6f; s.Crowd = 2; s.Fx = CineFx.Flashes; s.Hero = 3f;
                    s.Add(me).At(0f, Left, Mat, "hands-up").At(1.8f, Left, Mat, "idle").At(2.6f, 214f, Mat, "point");
                    s.Add(foe).Belt().At(0f, 340f, Mat, "walk", true).At(2.2f, 270f, Mat, "idle", true);
                    break;
                case "title_loss":
                    s.Place = CinePlace.BigArena; s.Duration = 7f; s.Crowd = 1; s.Hero = 4f;
                    s.Add(me).At(0f, 208f, 178f, "down").At(3f, 208f, 178f, PixelCutsceneArt.ActSit);
                    s.Add(foe).Belt().At(0f, 292f, 150f, "idle.down").At(1f, 292f, 150f, "hands-up").At(4f, 292f, 150f, "walk").At(7f, 372f, 150f, "idle");
                    s.Add(refLook).At(0f, 326f, 150f, PixelRefereePoses.Idle, true);
                    break;
                case "injury":
                    s.Place = CinePlace.IndieHall; s.Duration = 6f; s.Hero = 3f;
                    s.Add(me).At(0f, Mid, 172f, "down").At(3.4f, Mid, 172f, PixelCutsceneArt.ActHelpedUp, true);
                    s.Add(refLook).At(0f, 300f, 164f, "walk", true).At(1.2f, 270f, 168f, PixelRefereePoses.Kneel, true);
                    s.Add(friend).At(0f, 120f, 168f, "run").At(2.2f, 214f, 172f, "kneel").At(3.2f, 214f, 172f, PixelCutsceneArt.ActHelpUp);
                    break;
                case "comeback":
                    s.Place = CinePlace.Curtain; s.Duration = 6f; s.Hero = 4f; s.Fx = CineFx.Pyro | CineFx.Flashes;
                    s.Add(me).At(0f, Mid, 178f, "idle.down").At(1.4f, Mid, 178f, "walk.down").At(3.2f, Mid, 224f, "idle.down").At(3.8f, Mid, 224f, "hands-up").At(5f, Mid, 224f, "taunt");
                    break;
                case "tier_down":
                    s.Place = CinePlace.Road; s.Duration = 7f; s.Fx = CineFx.Rain; s.Hero = 2f;
                    s.Add(me).At(0f, 396f, 232f, "walk", true).At(5f, 150f, 232f, "hurt-back", true);
                    break;
                case "tournament":
                    s.Place = CinePlace.TvStudio; s.Duration = 6f; s.Crowd = 2; s.Fx = CineFx.Confetti; s.Hero = 2f;
                    s.Add(me).At(0f, Mid, Mat, "idle.down").At(0.6f, Mid, Mat, "hands-up").At(2.6f, Mid, Mat, "flex").At(4f, Mid, Mat, "hands-up");
                    s.Add(refLook).At(0f, 280f, Mat, PixelRefereePoses.Idle, true);
                    s.Add(foe).At(0f, 162f, 180f, "down");
                    break;
                case "signed":
                    s.Place = CinePlace.LockerRoom; s.Duration = 5f; s.Hero = 2f;
                    s.Bench = (176, 224);
                    s.Add(me).At(0f, 200f, 232f, "walk").At(1.2f, 222f, 232f, "idle").At(2.6f, 222f, 232f, PixelCutsceneArt.ActProud);
                    s.Add(refLook).At(0f, 268f, 232f, PixelRefereePoses.Idle, true);
                    break;
                case "farewell":
                    s.Place = CinePlace.BigArena; s.Duration = 9f; s.Crowd = 2; s.Fx = CineFx.Flashes | CineFx.Confetti; s.Hero = 4f;
                    s.Add(me).At(0f, Mid, 164f, "idle.down").At(2f, Mid, 164f, PixelCutsceneArt.ActWave).At(4f, Mid, 164f, PixelCutsceneArt.ActBow).At(7f, Mid, 164f, "idle.down").At(8f, Mid, 164f, PixelCutsceneArt.ActWave);
                    s.Add(foe).At(0f, 376f, 150f, "walk", true).At(3f, 300f, 150f, "idle", true).At(5f, 300f, 150f, "point", true);
                    s.Add(friend).At(0f, 104f, 150f, "walk").At(3f, 180f, 150f, "idle").At(4.4f, 180f, 150f, "hands-up");
                    break;
                case "breakthrough":
                    s.Place = CinePlace.Gym; s.Duration = 5f; s.Hero = 3f;
                    var bar = s.Add(me); bar.Barbell = true;
                    bar.At(0f, Mid, 222f, "idle").At(0.8f, Mid, 222f, "hit-react").At(1.6f, Mid, 222f, "hands-up").At(5f, Mid, 222f, "hands-up");
                    s.Add(friend).At(0f, 330f, 226f, "walk", true).At(1.4f, 298f, 226f, "idle", true).At(2.4f, 298f, 226f, PixelCutsceneArt.ActPoint, true);
                    break;
                case "breakthrough_dojo":
                    s.Place = CinePlace.Dojo; s.Duration = 5f; s.Hero = 3f;
                    s.Add(me).At(0f, 160f, Mat, "run").At(1.2f, 236f, Mat, "strike").At(1.8f, 236f, Mat, "idle").At(2.8f, 236f, Mat, PixelCutsceneArt.ActProud);
                    s.Add(friend).At(0f, 272f, Mat, "ready", true).At(1.25f, 272f, Mat, "hit-react", true).At(1.55f, 296f, Mat, "down", true);
                    break;
                case "upset":
                    s.Place = CinePlace.TvStudio; s.Duration = 6f; s.Crowd = 2; s.Fx = CineFx.Flashes; s.Hero = 3f;
                    s.Add(me).At(0f, Mid, Mat, PixelCutsceneArt.ActKneel).At(1.6f, Mid, Mat, "idle.down").At(2.4f, Mid, Mat, "hands-up").At(4.4f, Mid, Mat, PixelCutsceneArt.ActProud);
                    s.Add(refLook).At(0f, 282f, Mat, PixelRefereePoses.Idle, true);
                    s.Add(foe).At(0f, 164f, 180f, "down").At(3f, 164f, 180f, PixelCutsceneArt.ActSit);
                    break;
                case "slump":
                    s.Place = CinePlace.LockerRoom; s.Duration = 7f; s.Hero = 5f; s.Bench = ((int)Mid, 214);
                    s.Add(me).At(0f, Mid, 218f, PixelCutsceneArt.ActSit);
                    s.Add(friend).At(0f, 400f, 224f, "walk", true).At(2.8f, 284f, 224f, "idle", true).At(3.8f, 284f, 224f, PixelCutsceneArt.ActHelpUp, true);
                    break;
                case "rival_ambush":
                    s.Place = CinePlace.Corridor; s.Duration = 6f; s.Hero = 3.5f;
                    s.Add(me).At(0f, Mid, 250f, "walk.up").At(1.8f, Mid, 222f, "idle.up").At(2.1f, Mid, 222f, "stagger").At(2.5f, 236f, 224f, "down");
                    s.Add(foe).At(0f, 420f, 222f, "run", true).At(1.8f, 268f, 222f, "strike", true).At(2.6f, 268f, 222f, "idle", true)
                        .At(3.4f, 268f, 222f, PixelCutsceneArt.ActStare, true);
                    break;
                case "rival_ring":
                    s.Place = CinePlace.IndieHall; s.Duration = 6f; s.Crowd = 2; s.Hero = 3f;
                    s.Add(me).At(0f, 150f, Mat, "walk").At(2f, 222f, Mat, PixelCutsceneArt.ActStare).At(3.8f, 222f, Mat, "forearm").At(4.6f, 222f, Mat, "ready");
                    s.Add(foe).At(0f, 330f, Mat, "walk", true).At(2f, 256f, Mat, PixelCutsceneArt.ActStare, true).At(3.95f, 262f, Mat, "hit-react", true).At(4.6f, 258f, Mat, "forearm", true);
                    s.Add(refLook).At(0f, Mid, 132f, PixelRefereePoses.Watch).At(4f, Mid, Mat - 6f, PixelRefereePoses.Watch);
                    break;
                case "injury_locker":
                    s.Place = CinePlace.LockerRoom; s.Duration = 6f; s.Hero = 4f; s.Bench = (210, 214);
                    s.Add(me).At(0f, 210f, 218f, PixelCutsceneArt.ActSit);
                    s.Add(refLook).At(0f, 330f, 224f, "walk", true).At(1.8f, 262f, 224f, PixelRefereePoses.Idle, true).At(3f, 252f, 222f, PixelRefereePoses.Kneel, true);
                    break;
                case "title_loss_alone":
                    s.Place = CinePlace.LockerRoom; s.Duration = 6f; s.Hero = 3f; s.Fx = CineFx.Spotlight; s.Bench = ((int)Mid, 214);
                    s.Add(me).At(0f, 120f, 230f, "walk").At(2.2f, Mid, 222f, "idle.down").At(3.2f, Mid, 218f, PixelCutsceneArt.ActSit);
                    break;
                case "tag_formed":
                    s.Place = CinePlace.Gym; s.Duration = 5f; s.Hero = 3f;
                    s.Add(me).At(0f, 150f, 224f, "walk").At(1.6f, 222f, 224f, "idle").At(2.6f, 222f, 224f, PixelCutsceneArt.ActProud);
                    s.Add(friend).At(0f, 330f, 224f, "walk", true).At(1.6f, 258f, 224f, "idle", true).At(2.6f, 258f, 224f, PixelCutsceneArt.ActProud, true);
                    break;
                case "tag_split":
                    s.Place = CinePlace.TvStudio; s.Duration = 6f; s.Crowd = 2; s.Hero = 4f;
                    s.Add(me).At(0f, Mid, Mat, "hands-up").At(2.2f, Mid, Mat, "stagger").At(2.6f, 222f, Mat + 4f, "down");
                    s.Add(friend).At(0f, 278f, Mat - 6f, "hands-up", true).At(1.2f, 278f, Mat - 6f, "idle", true).At(1.9f, 268f, Mat, "strike", true)
                        .At(2.8f, 268f, Mat, "idle", true).At(3.6f, 264f, Mat, PixelCutsceneArt.ActStare, true);
                    break;
                case "anniversary":
                    s.Place = CinePlace.Curtain; s.Duration = 5f; s.Hero = 3f; s.Fx = CineFx.Confetti | CineFx.Spotlight;
                    s.Add(me).At(0f, Mid, 190f, "walk.down").At(1.4f, Mid, 218f, "idle.down").At(2f, Mid, 218f, PixelCutsceneArt.ActWave).At(3.8f, Mid, 218f, PixelCutsceneArt.ActBow);
                    break;
                case "dream_announce":
                    s.Place = CinePlace.BigArena; s.Duration = 7f; s.Crowd = 2; s.Fx = CineFx.Flashes; s.Hero = 4f;
                    s.Add(me).At(0f, 150f, Mat, "idle").At(1f, 150f, Mat, "walk").At(3f, 214f, Mat, PixelCutsceneArt.ActStare);
                    s.Add(foe).At(0f, 330f, Mat, "idle", true).At(1f, 330f, Mat, "walk", true).At(3f, 266f, Mat, PixelCutsceneArt.ActStare, true);
                    break;
                case "marked":
                    s.Place = CinePlace.Corridor; s.Duration = 6f; s.Hero = 4f;
                    s.Add(me).At(0f, Mid, 260f, "walk.up").At(2.4f, Mid, 228f, "idle.up");
                    s.Add(foe).At(0f, 168f, 214f, PixelCutsceneArt.ActStare);
                    s.Add(friend).At(0f, 312f, 214f, PixelCutsceneArt.ActStare, true);
                    break;
                case "mentor":
                    s.Place = CinePlace.Dojo; s.Duration = 6f; s.Hero = 3f;
                    s.Add(me).At(0f, 214f, Mat, "idle").At(2.2f, 214f, Mat, PixelCutsceneArt.ActPoint).At(3.6f, 214f, Mat, "idle");
                    s.Add(friend).At(0f, 340f, Mat, "walk", true).At(1.6f, 264f, Mat, PixelCutsceneArt.ActBow, true).At(4f, 264f, Mat, "ready", true);
                    break;
                case "title_defense":
                    s.Place = CinePlace.BigArena; s.Duration = 6f; s.Crowd = 2; s.Fx = CineFx.Flashes | CineFx.Pyro; s.Hero = 3f;
                    s.Add(me).Belt().At(0f, Mid, 164f, "idle.down").At(1.4f, Mid, 164f, PixelCutsceneArt.ActBeltUp);
                    s.Add(foe).At(0f, 318f, 176f, PixelCutsceneArt.ActSit, true);
                    s.Add(refLook).At(0f, 196f, 158f, PixelRefereePoses.Idle);
                    break;
                case "released":
                    s.Place = CinePlace.Road; s.Duration = 6f; s.Hero = 2f;
                    s.Add(me).At(0f, 180f, 226f, "idle").At(1.4f, 180f, 226f, PixelCutsceneArt.ActCarry).At(5.6f, 380f, 226f, PixelCutsceneArt.ActCarry);
                    break;
                case "cleared":
                    s.Place = CinePlace.Gym; s.Duration = 5f; s.Hero = 3.5f;
                    s.Add(me).At(0f, 110f, 224f, "run").At(1.6f, 330f, 224f, "idle", true).At(2.2f, 330f, 224f, "run", true)
                        .At(3.2f, Mid, 224f, "idle.down").At(3.8f, Mid, 224f, PixelCutsceneArt.ActProud);
                    break;
                default:
                    return null;
            }
            Frame(name, s);
            if (PixelLargePainter.Ready) Enlarge(name, s);
            return s;
        }

        /// <summary>The camera of each scene: wrestlers are small on the 480x270 stage, so push in on the action.</summary>
        static void Frame(string name, CineScene s)
        {
            switch (s.Place)
            {
                case CinePlace.Curtain: s.FocusV = 0.64f; s.Zoom = 1.35f; break;
                case CinePlace.Corridor: s.FocusV = 0.70f; s.Zoom = 1.4f; break;
                case CinePlace.LockerRoom:
                case CinePlace.Gym: s.FocusV = 0.72f; s.Zoom = 1.5f; break;
                case CinePlace.Airport:
                case CinePlace.Road: s.FocusV = 0.70f; s.Zoom = 1.15f; break;
                default: s.FocusV = 0.52f; s.Zoom = 1.45f; break;
            }
            if (name == "rival_ambush" || name == "slump" || name == "cleared") s.Zoom = 1.25f;
            if (name == "released" || name == "tier_down") s.Zoom = 1.35f;
            if (name == "rival_face_off") { s.FocusU = 0.52f; s.Zoom = 1.3f; }
            if (name == "farewell" || name == "train_ropes") s.Zoom = 1.2f;
        }

        /// <summary>
        /// Moves a scene's marks from the small stage to the life-size one: a wrestler stands about 170 px tall with
        /// their feet near y 248, so people spread out sideways and the floor's depth is squeezed.
        /// </summary>
        static void Enlarge(string name, CineScene s)
        {
            float spread = 1.8f, shift = 0f;
            switch (name)
            {
                case "depart":
                case "return_home": spread = 1.5f; shift = 50f; break;
                case "tier_down":
                case "released":
                case "train_ropes": spread = 1.2f; break;
                case "farewell":
                case "breakthrough_dojo":
                case "title_loss_alone":
                case "cleared": spread = 1.5f; break;
            }
            float baseY = s.Place <= CinePlace.Overseas ? Mat : 224f;
            foreach (var actor in s.Actors)
                for (int i = 0; i < actor.Keys.Count; i++)
                {
                    var k = actor.Keys[i];
                    k.X = Mid + (k.X - Mid) * spread + shift;
                    k.Y = Math.Max(230f, Math.Min(260f, PixelLargePainter.FeetY + (k.Y - baseY) * 0.5f));
                    // Someone lying down is as wide as a standing wrestler is tall: keep all of them on screen.
                    if (k.Pose == "down") k.X = Math.Max(125f, Math.Min(355f, k.X));
                    // Life-size, sitting without a bench reads as sitting on air: take a knee instead.
                    if (k.Pose == PixelCutsceneArt.ActSit && !s.Bench.HasValue) k.Pose = PixelCutsceneArt.ActKneel;
                    actor.Keys[i] = k;
                }
            if (s.Bench.HasValue)
            {
                // Behind the first actor's last mark when they sit on it, off to the side when they only pass it.
                var last = s.Actors[0].Keys[s.Actors[0].Keys.Count - 1];
                s.Bench = last.Pose == PixelCutsceneArt.ActSit
                    ? ((int)last.X - 14, (int)last.Y)
                    : ((int)(Mid + (s.Bench.Value.x - Mid) * spread), 236);
            }
            switch (name)
            {
                case "the_fall":
                case "slump":
                case "title_loss":
                case "title_loss_alone":
                case "injury":
                case "injury_locker":
                case "tier_down":
                case "released": s.Actors[0].Face = PixelFace.Hurt; break;
                case "return_home":
                case "anniversary":
                case "graduation":
                case "first_win": s.Actors[0].Face = PixelFace.Happy; break;
            }

            // The wrestlers already fill the frame: stay wide, and push in only for the quiet moments.
            bool close = name == "the_fall" || name == "slump" || name == "title_loss_alone" || name == "injury_locker" || name == "title_win_kneel";
            s.Zoom = close ? 1.2f : 1f;
            s.FocusU = 0.5f;
            s.FocusV = close ? 0.62f : 0.55f;
        }

        /// <summary>Two wrestlers walk in and square off with the referee behind them.</summary>
        static void FaceUp(CineScene s, CinePlace place, PixelLook me, PixelLook foe, PixelLook referee)
        {
            s.Place = place; s.Open = 1.8f; s.Duration = 8f + s.Open; s.Crowd = 1; s.Hero = 3f + s.Open;
            // Marks spread so nobody stands in front of anybody: the referee keeps to the side.
            s.Add(me).At(0f, 135f, Mat, "walk").At(1.8f, 176f, Mat, "ready").At(4f, 176f, Mat, "ready").At(4.3f, 210f, Mat, "lockup");
            s.Add(foe).At(0f, 320f, Mat, "walk", true).At(1.8f, 286f, Mat, "ready", true).At(4f, 286f, Mat, "ready", true).At(4.3f, 246f, Mat, "lockup", true);
            s.Add(referee).At(0f, 348f, 132f, PixelRefereePoses.Idle, true);
        }
    }
}
