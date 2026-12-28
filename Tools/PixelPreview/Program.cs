using System;
using System.IO;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace PixelPreview
{
    static class Program
    {
        static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : "output";
            MovesPreview.UseMotionAssets(); // every mode draws what the game draws, or stops
            Directory.CreateDirectory(outDir);
            if (args.Length > 1 && args[1] == "walk") { WalkPreview.Run(outDir); return 0; }
            if (args.Length > 1 && args[1] == "portraits") { PortraitPreview.Run(outDir); return 0; }
            if (args.Length > 1 && args[1] == "storyart") { StoryPreview.Art(outDir); return 0; }
            if (args.Length > 1 && args[1] == "storyarena") { StoryPreview.Arenas(outDir); return 0; }
            if (args.Length > 1 && args[1] == "storybeats") { StoryPreview.Beats(outDir, args.Length > 2 ? args[2] : "all"); return 0; }
            if (args.Length > 2 && args[1] == "storyshots") { StoryPreview.Shots(outDir, args[2]); return 0; }
            if (args.Length > 2 && args[1] == "storyfilm") { StoryPreview.Film(outDir, args[2], args.Length <= 3 || args[3] != "lost"); return 0; }
            if (args.Length > 1 && args[1] == "poster") { PosterPreview.Run(outDir, args.Length > 2 && args[2] == "film"); return 0; }
            if (args.Length > 1 && args[1] == "signature") { MovesPreview.UseMotionAssets(); SignaturePreview.Run(outDir, Looks); return 0; }
            if (args.Length > 1 && args[1] == "cine") { CinePreview.Run(outDir, args.Length > 2 ? args[2] : null); return 0; }
            if (args.Length > 1 && args[1] == "walkart") { WalkArtPreview.Run(outDir); return 0; }
            if (args.Length > 1 && args[1] == "blender") return BlenderMix(outDir, args.Length > 2 ? args[2] : null);
            if (args.Length > 1 && args[1] == "anims")
            {
                string media = args.Length > 2 ? args[2] : null;
                string only = args.Length > 3 ? args[3] : null;
                string G(string n) => media == null ? null : Path.Combine(media, n + ".gif");
                if (only == null || only == "directions") MovesPreview.SaveGif(MovesPreview.Directions(Looks), Path.Combine(outDir, "directions"), G("anim_directions"));
                if (only == null || only == "exit") MovesPreview.SaveGif(MovesPreview.RingExit(Looks), Path.Combine(outDir, "exit"), G("anim_ring_exit"));
                if (only == null || only == "whip") MovesPreview.SaveGif(MovesPreview.IrishWhip(Looks), Path.Combine(outDir, "whip"), G("anim_irish_whip"));
                if (only == null || only == "toprope") MovesPreview.SaveGif(MovesPreview.TopRope(Looks), Path.Combine(outDir, "toprope"), G("anim_top_rope"));
                if (only == "seq")
                {
                    MovesPreview.SaveGif(MovesPreview.SeqRecipe1(Looks), Path.Combine(outDir, "seq_recipe1"), G("seq_recipe1"));
                    MovesPreview.SaveGif(MovesPreview.SeqMirror(Looks), Path.Combine(outDir, "seq_mirror"), G("seq_mirror"));
                    MovesPreview.SaveGif(MovesPreview.SeqCounterChain(Looks), Path.Combine(outDir, "seq_counter_chain"), G("seq_counter_chain"));
                    return 0;
                }
                if (only == null || only == "moves")
                {
                    var names = new System.Collections.Generic.List<string>(Ringside.Animation.ExtraMoves.Names);
                    if (args.Length > 4) names = new System.Collections.Generic.List<string>(args[4].Split(','));
                    MovesPreview.MovesSheet(Looks, Path.Combine(outDir, "moves"), names);
                }
                return 0;
            }
            if (args.Length > 1 && args[1] == "referee")
            {
                string media = args.Length > 2 ? args[2] : null;
                string only = args.Length > 3 ? args[3] : null;
                if (only == null || only == "sheet") RefPreview.Sheet(Path.Combine(outDir, "referee_sheet.png"));
                string G(string n) => media == null ? null : Path.Combine(media, n + ".gif");
                if (only == null || only == "pin") MovesPreview.SaveGif(RefPreview.PinCount(Looks), Path.Combine(outDir, "ref_pin"), G("ref_pin_count"));
                if (only == null || only == "outside") MovesPreview.SaveGif(RefPreview.OutsideCount(Looks), Path.Combine(outDir, "ref_outside"), G("ref_outside_count"));
                return 0;
            }
            if (args.Length > 1 && args[1] == "readable")
            {
                ReadablePreview.Run(Looks, Path.Combine(outDir, "readable"), args.Length > 2 ? args[2].Split(',') : null);
                return 0;
            }
            if (args.Length > 1 && args[1] == "flow")
            {
                string media = args.Length > 2 ? args[2] : null;
                string only = args.Length > 3 ? args[3] : null;
                string G(string n) => media == null ? null : Path.Combine(media, n + ".gif");
                if (only == null || only == "chain") MovesPreview.SaveGif(FlowPreview.Chain(Looks), Path.Combine(outDir, "flow_chain"), G("flow_chain"));
                if (only == null || only == "corner") MovesPreview.SaveGif(FlowPreview.Corner(Looks), Path.Combine(outDir, "flow_corner"), G("flow_corner"));
                if (only == null || only == "superplex") MovesPreview.SaveGif(FlowPreview.Superplex(Looks), Path.Combine(outDir, "flow_superplex"), G("flow_superplex"));
                return 0;
            }
            if (args.Length > 2 && args[1] == "pick")
            {
                var pick = new System.Collections.Generic.List<string>(args[2].Split(','));
                for (int i = 0; i < 2; i++) MovesPreview.Sheet(Path.Combine(outDir, "pick" + i + ".png"), pick, Looks[i], 8, 3);
                return 0;
            }
            if (args.Length > 1 && args[1] == "extras")
            {
                var names = new System.Collections.Generic.List<string>();
                for (int i = 40; i < PixelPoseMap.SpriteNames.Length; i++) names.Add(PixelPoseMap.SpriteNames[i]);
                for (int i = 0; i < Looks.Length; i++) MovesPreview.Sheet(Path.Combine(outDir, "extras" + i + ".png"), names, Looks[i]);
                return 0;
            }
            Sheet(Path.Combine(outDir, "sprites.png"));
            if (args.Length > 1 && args[1] == "sheet-only") return 0;
            Tiers(outDir);
            if (args.Length < 2 || args[1] != "outside-only") Clip(outDir);
            if (args.Length < 2 || args[1] != "tag-only") OutsideClip(outDir);
            TagClip(outDir);
            return 0;
        }

        static PixelLook[] Looks => new[]
        {
            new PixelLook { Archetype = Archetype.Powerhouse, Head = PixelHead.Bald, Trunks = Rgba.Hex(0x1F1F29), Boots = Rgba.Hex(0xD92E33), Skin = Rgba.Hex(0xC99466) },
            new PixelLook { Archetype = Archetype.Technician, Head = PixelHead.ShortHair, Trunks = Rgba.Hex(0x2961E6), Boots = Rgba.Hex(0xF2F2F2), Hair = Rgba.Hex(0x3B2412) },
            new PixelLook { Archetype = Archetype.HighFlyer, Head = PixelHead.Mask, Trunks = Rgba.Hex(0x1AB359), Boots = Rgba.Hex(0xF2D933), Tights = true },
            new PixelLook { Archetype = Archetype.Showman, Head = PixelHead.LongHair, Trunks = Rgba.Hex(0x9433CC), Boots = Rgba.Hex(0xF28C1A), Hair = Rgba.Hex(0xE6C766), Skin = Rgba.Hex(0x9E6B47) },
        };

        static void Tiers(string outDir)
        {
            var looks = Looks;
            for (int t = 0; t < 4; t++)
            {
                var sc = new Scene { Arena = PixelArenaPainter.Paint(t, 7) };
                float fy = Ringside.Balance.PixelFeetY;
                sc.Actors.Add(new Scene.Actor { Sprite = PixelWrestlerPainter.Paint(looks[t], "strike"), Sx = 226, Sy = fy, Shadow = true, Order = 1 });
                sc.Actors.Add(new Scene.Actor { Sprite = PixelWrestlerPainter.Paint(looks[(t + 1) % 4], "hit-react"), Sx = 252, Sy = fy, Flip = true, Shadow = true });
                sc.Actors.Add(new Scene.Actor { Sprite = PixelWrestlerPainter.Paint(looks[(t + 2) % 4], "walk-a"), Sx = 64, Sy = 120, Shadow = true });
                Png.Save(sc.Render().Upscale(2), Path.Combine(outDir, "tier" + t + ".png"));
            }
        }

        /// <summary>The preview clip: entrance walk (tier 3), strike exchange, grapple -> slam with hit-stop, cover + pin.</summary>
        static void Clip(string outDir)
        {
            var looks = Looks;
            var frames = new System.Collections.Generic.List<PixelCanvas>();
            var labels = new System.Collections.Generic.List<string>();

            // 1) Entrance walk, sampled from the real EntranceTimeline.
            {
                var m = new MatchPreview { Arena = PixelArenaPainter.Paint(3, 7) };
                var a = m.Add(looks[1], 0, 1); var b = m.Add(looks[0], 0, -1);
                var tl = EntranceTimeline.Build(0, false);
                m.Titan = looks[0].Trunks;
                int start = tl.TeamStart[1], end = tl.EndOf(1, 0);
                int startB = tl.TeamStart[0];
                int[] ranges = { start, start + 130, start + 150, end - 20, startB + 40, startB + 200 };
                for (int r = 0; r < ranges.Length; r += 2)
                    for (int f = ranges[r]; f < ranges[r + 1]; f += 2)
                    {
                        foreach (var (w, team) in new[] { (a, 0), (b, 1) })
                        {
                            var s = tl.Sample(f, team, 0);
                            w.Visible = s.Visible; w.Override = s.Sprite; w.Facing = s.Facing; w.HomePx = s.Sx; w.FeetY = s.Sy; w.Core.RootX = 0;
                        }
                        if (team1Focus(tl, f, out var fx, out var fy)) frames.Add(m.Render(new Vector2Focus(fx, fy))); else frames.Add(m.Render(new Vector2Focus(240, 134)));
                        labels.Add("entrance");
                    }
                bool team1Focus(EntranceTimeline t, int f, out float x, out float y)
                {
                    for (int team = 0; team < 2; team++)
                    {
                        int tm = t.Order[1 - team];
                        var s = t.Sample(f, tm, 0);
                        if (s.Visible && !s.Done) { x = s.Sx; y = s.Sy - Ringside.Balance.PixelCameraFeetBias; return true; }
                    }
                    x = 240; y = 134; return false;
                }
            }

            // 2) Strike exchange + 3) grapple -> slam + 4) cover and pin (tier 2).
            {
                var m = new MatchPreview { Arena = PixelArenaPainter.Paint(2, 9) };
                var a = m.Add(looks[1], 226, 1); var b = m.Add(looks[0], 254, -1);
                m.Step(20);
                // The match opens with a lock-up (circle, step in, collar-and-elbow, jockey, shove), then strikes.
                m.Go(a, OutsideChoreo.Circle(226, Ringside.Balance.PixelFeetY, -1, 1, 240));
                m.Go(b, OutsideChoreo.Circle(254, Ringside.Balance.PixelFeetY, 1, -1, 240));
                m.Settle(); a.Facing = 1; b.Facing = -1;
                m.Exchange(a, b, "Grapple", true); m.Settle(); m.Step(6);
                a.HomePx = a.FeetPx; a.Core.RootX = 0; b.HomePx = b.FeetPx; b.Core.RootX = 0;
                m.Exchange(a, b, "Punch", false); m.Step(40);
                m.Exchange(b, a, "Clothesline", false); m.Step(60);
                a.HomePx = a.FeetPx; a.Core.RootX = 0; a.Facing = 1; b.HomePx = 254; b.Facing = -1; m.Step(10);
                m.Exchange(a, b, "Kick", false); m.Step(44);
                b.HomePx = Math.Max(b.HomePx, a.FeetPx + 26); m.Step(10);
                // Grapple -> slam: the defender is locked to the attacker's paired frames.
                m.Exchange(b, a, "Slam", true); m.Step(40);
                // Cover and pin.
                b.HomePx = b.FeetPx; b.Core.RootX = 0;
                b.HomePx = a.FeetPx + 17; b.Facing = -1;
                a.Core.BlendTo(Ringside.Animation.PoseNames.Down, 1); // the pinned man stays down for the count
                b.Core.Play(m.Db.Moves.Move("Cover")); m.Step(70);
                foreach (var f in m.Frames) { frames.Add(f); labels.Add("match"); }
            }
            var dir = Path.Combine(outDir, "clip");
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            for (int i = 0; i < frames.Count; i++) Png.Save(frames[i], Path.Combine(dir, $"f{i:0000}.png"));
            Console.WriteLine("wrote " + frames.Count + " clip frames to " + dir);
        }

        static void SaveFrames(System.Collections.Generic.List<PixelCanvas> frames, string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            for (int i = 0; i < frames.Count; i++) Png.Save(frames[i], Path.Combine(dir, $"f{i:0000}.png"));
            Console.WriteLine("wrote " + frames.Count + " frames to " + dir);
        }

        /// <summary>
        /// Outside-the-ring preview (big arena): lock-up, clothesline, roll-out under the bottom rope, plancha over
        /// the top rope, floor strikes, barricade whip (rail rattles), both up on the apron, apron suplex, climb back in.
        /// The ref count overlay ticks up at the top; the follow camera frames both wrestlers.
        /// </summary>
        static void OutsideClip(string outDir)
        {
            var looks = Looks;
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(3, 7) };
            m.Titan = looks[2].Trunks;
            float ring = Ringside.Balance.PixelFeetY, floor = Ringside.Balance.PixelFloorY, apronY = Ringside.Balance.PixelApronFeetY;
            var a = m.Add(looks[2], 212, 1); var b = m.Add(looks[0], 268, -1);
            m.Step(16);

            // Lock-up: back off a step while circling in depth, step in, collar-and-elbow tie-up, jockey, shove.
            m.Go(a, OutsideChoreo.Circle(212, ring, -1, 1, 240));
            m.Go(b, OutsideChoreo.Circle(268, ring, 1, -1, 240));
            m.Settle();
            a.Facing = 1; b.Facing = -1;
            m.Exchange(a, b, "Grapple", true, landed: true);
            m.Settle(); m.Step(8);

            // Clothesline, and the big man rolls out under the bottom rope.
            a.HomePx = a.FeetPx; a.Facing = b.HomePx >= a.HomePx ? 1 : -1; b.Facing = -a.Facing;
            b.HomePx = a.HomePx + a.Facing * 26;
            m.Exchange(a, b, "Clothesline", false);
            m.Step(40);
            b.Core.SetPose(Ringside.Animation.PoseNames.Idle);
            m.Go(b, OutsideChoreo.RollOut(b.FeetPx, ring));
            m.RefCount = 1;
            m.Settle(); m.Step(10);
            m.RefCount = 2;

            // Plancha over the top rope onto the floor.
            int dir = b.FeetPx >= a.FeetPx ? 1 : -1; a.Facing = dir; b.Facing = -dir;
            var plancha = m.Db.Moves.Move("Plancha");
            m.Exchange(a, b, "Plancha", false);
            m.Go(a, OutsideChoreo.Dive(a.FeetPx, ring, b.FeetPx - dir * 8, plancha.HitFrame));
            m.Settle(); m.Step(6);
            m.RefCount = 3;

            // Back to their feet on the floor, trading strikes.
            m.Go(a, OutsideChoreo.Regroup(a.FeetPx, a.FeetY, b.FeetPx - dir * 24)); m.Settle();
            a.Facing = dir; b.Facing = -dir;
            m.Exchange(a, b, "Floor Strike", false); m.Settle();
            m.RefCount = 4;
            b.HomePx = b.FeetPx; b.Core.RootX = 0;
            m.Exchange(b, a, "Floor Strike", false); m.Settle();
            m.RefCount = 5;

            // Barricade whip: the big man sends the flyer into the guard rail.
            a.HomePx = a.FeetPx; a.Core.RootX = 0; b.HomePx = b.FeetPx; b.Core.RootX = 0;
            int wdir = a.FeetPx >= b.FeetPx ? 1 : -1; b.Facing = wdir; a.Facing = -wdir;
            var whip = m.Db.Moves.Move("Barricade Whip");
            int lunge = (int)Math.Round(whip.Keys[0].Lunge * Ringside.Balance.PixelMotionScale * Ringside.Balance.PixelPPU);
            m.Exchange(b, a, "Barricade Whip", true);
            m.Go(a, OutsideChoreo.WhipIntoBarricade(b.FeetPx + wdir * (Ringside.Balance.PixelLockupDx + lunge), floor, wdir, whip.HitFrame, whip.Keys[0].Frames));
            m.Settle();
            m.RefCount = 6;
            m.Go(a, OutsideChoreo.Regroup(a.FeetPx, a.FeetY, b.FeetPx + wdir * 24)); m.Settle();
            m.RefCount = 7;

            // Both up on the apron, the apron suplex, then back in through the ropes.
            float lo = Math.Min(a.FeetPx, b.FeetPx), hi = Math.Max(a.FeetPx, b.FeetPx);
            float mid = OutsideChoreo.ClampApronX((lo + hi) / 2f), gap = Ringside.Balance.PixelExchangeSpacing * Ringside.Balance.PixelPPU;
            var left = a.FeetPx <= b.FeetPx ? a : b; var right = left == a ? b : a;
            m.Go(left, new PixelPath(left.FeetPx, floor).To(OutsideChoreo.ClampApronX(mid - gap / 2), apronY, Ringside.Balance.PixelApronClimbFrames, PixelPoseMap.Hop, Ringside.Balance.PixelHopArcPx + 4));
            m.Go(right, new PixelPath(right.FeetPx, floor, 6).To(OutsideChoreo.ClampApronX(mid + gap / 2), apronY, Ringside.Balance.PixelApronClimbFrames, PixelPoseMap.Hop, Ringside.Balance.PixelHopArcPx + 4));
            m.Settle(); left.Facing = 1; right.Facing = -1;
            m.Exchange(b, a, "Apron Suplex", true);
            m.Settle(70);
            m.RefCount = 8;
            m.Settle(60);
            float rx1 = 228, rx2 = rx1 + gap;
            m.Go(b, OutsideChoreo.Return(b.FeetPx, apronY, true, b == left ? rx1 : rx2, 0));
            m.Go(a, OutsideChoreo.Return(a.FeetPx, apronY, true, a == left ? rx1 : rx2, Ringside.Balance.PixelReturnLagFrames));
            m.Settle();
            m.RefCount = 0;
            a.Facing = a.FeetPx < b.FeetPx ? 1 : -1; b.Facing = -a.Facing;
            m.Step(40);
            SaveFrames(m.Frames, Path.Combine(outDir, "outside"));
        }

        /// <summary>
        /// Tag match preview (TV studio): both teams enter together (partners end on their corner apron), the
        /// opening lock-up, heat on one team's man with his partner reaching for the tag, the hand-slap hot tag,
        /// the fresh man clearing house (clothesline, strike, slam), the other partner running in and getting
        /// dumped to the floor, then the finisher and the pin with the partner clapping on the apron.
        /// </summary>
        static void TagClip(string outDir)
        {
            var looks = Looks;
            const float Ring = Ringside.Balance.PixelFeetY;
            float gap = Ringside.Balance.PixelExchangeSpacing * Ringside.Balance.PixelPPU;
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(2, 9) };
            var a1 = m.Add(looks[1], 0, 1); var a2 = m.Add(looks[2], 0, 1);
            var b1 = m.Add(looks[0], 0, -1); var b2 = m.Add(looks[3], 0, -1);
            var slots = new[] { (a1, 0, 0), (a2, 0, 1), (b1, 1, 0), (b2, 1, 1) };
            var frames = new System.Collections.Generic.List<PixelCanvas>();

            // 1) Entrances: opponents first, then the player's team; partners step out to their corner apron.
            var tl = EntranceTimeline.Build(0, true);
            void EntranceRange(int from, int to, int step)
            {
                for (int f = from; f < to; f += step)
                {
                    float fx = 240, fy = Ring - Ringside.Balance.PixelCameraFeetBias; int newest = -1;
                    foreach (var (w, team, mem) in slots)
                    {
                        var smp = tl.Sample(f, team, mem);
                        w.Visible = smp.Visible; w.Override = smp.Sprite; w.Facing = smp.Facing; w.HomePx = smp.Sx; w.FeetY = smp.Sy; w.Core.RootX = 0;
                        if (smp.Visible && !smp.Done && mem == 0 && tl.TeamStart[team] >= newest) { newest = tl.TeamStart[team]; fx = smp.Sx; fy = smp.Sy - Ringside.Balance.PixelCameraFeetBias; }
                    }
                    frames.Add(m.Render(new Vector2Focus(fx, fy)));
                }
            }
            EntranceRange(tl.TeamStart[1] + 30, System.Math.Max(tl.EndOf(1, 0), tl.EndOf(1, 1)), 4);
            EntranceRange(tl.TeamStart[0] + 30, tl.TotalFrames, 4);

            // Into the match: legal men in their corners, partners on the apron.
            foreach (var (w, team, mem) in slots)
            {
                w.Visible = true; w.Override = null; w.Core.RootX = 0;
                w.HomePx = EntranceTimeline.FinalX(team, mem); w.FeetY = EntranceTimeline.FinalY(team, mem); w.Facing = EntranceTimeline.CenterFacing(team);
                w.Partner = mem == 1;
            }
            void Norm(MatchPreview.W w) { w.HomePx = w.FeetPx; w.Core.RootX = 0; }
            void Face(MatchPreview.W x, MatchPreview.W y) { Norm(x); Norm(y); x.Facing = y.HomePx >= x.HomePx ? 1 : -1; y.Facing = -x.Facing; }
            void Close(MatchPreview.W x, MatchPreview.W y) { Face(x, y); y.HomePx = x.HomePx + x.Facing * gap; }
            int Frames(float from, float to, float speed) => System.Math.Max(4, (int)System.Math.Ceiling(System.Math.Abs(to - from) / speed));

            m.Go(a1, new PixelPath(a1.HomePx, Ring).To(206, Ring, 30, PixelPath.Walk));
            m.Go(b1, new PixelPath(b1.HomePx, Ring).To(274, Ring, 30, PixelPath.Walk));
            m.Settle();

            // 2) The opening lock-up; the big man wins the jockeying and shoves him off.
            m.Go(a1, OutsideChoreo.Circle(206, Ring, -1, 1, 240));
            m.Go(b1, OutsideChoreo.Circle(274, Ring, 1, -1, 240));
            m.Settle(); a1.Facing = 1; b1.Facing = -1;
            m.Exchange(b1, a1, "Grapple", true, landed: true);
            m.Settle(); m.Step(6);

            // 3) Heat: the big man beats down the technician; his partner reaches for the tag, theirs claps.
            a2.Mood = 1; b2.Mood = 2;
            Close(b1, a1); m.Exchange(b1, a1, "Punch", false); m.Settle();
            Close(b1, a1); m.Exchange(b1, a1, "Kick", false); m.Settle();
            Close(b1, a1); m.Exchange(b1, a1, "Clothesline", false); m.Step(50);
            b2.Mood = 0;

            // 4) He crawls to his corner... the hand slap... HOT TAG.
            Norm(a1); Norm(b1);
            float spotA = EntranceTimeline.TagSpotX(0), spotY = Ringside.Balance.PixelTagSpotY;
            a1.Core.SetPose(Ringside.Animation.PoseNames.Idle);
            m.Go(a1, new PixelPath(a1.HomePx, a1.FeetY).To(spotA, spotY, Frames(a1.HomePx, spotA, Ringside.Balance.PixelTagCrawlPxPerFrame), Ringside.Animation.PoseNames.Stagger));
            m.Go(b1, new PixelPath(b1.HomePx, Ring).To(System.Math.Max(spotA + 60, 200), Ring, 50, PixelPath.Walk));
            m.Settle();
            a1.Facing = -1; b1.Facing = -1;
            var tagMove = m.Db.Moves.Move("Tag");
            a1.Core.Play(tagMove);
            m.Step(tagMove.HitFrame);
            m.SpawnFx(PixelFxKind.Spark, (a1.FeetPx + a2.FeetPx) / 2f, a1.FeetY - 30);
            m.Step(6);
            a2.Partner = false; a2.Mood = 0;
            m.Go(a2, new PixelPath(a2.HomePx, a2.FeetY).To(spotA + 6, spotY, Ringside.Balance.PixelHotTagClimbInFrames, PixelPoseMap.Hop, 12));
            m.Go(a1, new PixelPath(spotA, spotY).To(EntranceTimeline.PartnerX(0), Ringside.Balance.PixelPartnerY, Ringside.Balance.PixelTagStepOutFrames, PixelPoseMap.Hop, 6));
            m.Settle(40);
            a1.Partner = true; a1.Mood = 2;

            // 5) The fresh man clears house: running clothesline, a strike, then a locked slam.
            a2.Facing = 1; Norm(b1); b1.Facing = -1;
            float stop = b1.HomePx - gap;
            m.Go(a2, new PixelPath(a2.HomePx, a2.FeetY).To(stop, Ring, Frames(a2.HomePx, stop, Ringside.Balance.PixelHotTagRunPxPerFrame), PixelPath.Walk));
            m.Settle(); a2.FeetY = Ring;
            Close(a2, b1); m.Exchange(a2, b1, "Clothesline", false); m.Settle();
            Close(a2, b1); m.Exchange(a2, b1, "Dropkick", false); m.Settle();
            Close(a2, b1); m.Exchange(a2, b1, "Slam", true); m.Step(24);

            // 6) The other partner runs in to save... and gets dumped to the floor.
            b2.Partner = false; b2.Mood = 0;
            float spotB = EntranceTimeline.TagSpotX(1);
            b2.Facing = -1;
            float meet = a2.FeetPx + gap;
            m.Go(b2, new PixelPath(b2.HomePx, b2.FeetY).To(spotB - 6, spotY, Ringside.Balance.PixelHotTagClimbInFrames, PixelPoseMap.Hop, 12)
                                                    .To(meet + 4, Ring, Frames(spotB, meet, Ringside.Balance.PixelHotTagRunPxPerFrame), PixelPath.Walk));
            m.Settle(60);
            Norm(a2); a2.Facing = 1; b2.Facing = -1; b2.HomePx = a2.HomePx + gap; b2.FeetY = Ring;
            m.Exchange(a2, b2, "Clothesline", false); m.Step(30);
            b2.Core.SetPose(Ringside.Animation.PoseNames.Idle);
            m.Go(b2, OutsideChoreo.RollOut(b2.FeetPx, Ring));
            m.Settle(90);

            // 7) The finisher and the pin; the partner claps on the apron, the other one watches from the floor.
            Norm(b1);
            Close(a2, b1);
            m.Exchange(a2, b1, "Finisher", true);
            m.Step(m.Db.Moves.Move("Finisher").HitFrame + 30);
            Norm(a2); Norm(b1);
            b1.Core.BlendTo(Ringside.Animation.PoseNames.Down, 1);
            a2.HomePx = b1.HomePx - a2.Facing * 17;
            a2.Core.Play(m.Db.Moves.Move("Cover"));
            a1.Mood = 2;
            for (int n = 1; n <= 3; n++) { m.RefCount = n; m.Step(36); }
            m.RefCount = 0;
            a2.Core.Play(m.Db.Moves.Move("Celebrate"));
            m.Step(70);

            frames.AddRange(m.Frames);
            SaveFrames(frames, Path.Combine(outDir, "tag"));
        }

        /// <summary>
        /// The Blender-motion mix: the same match moment (walk in, lock-up, punch, kick, body slam, get-up) rendered
        /// with the procedural sprites only (blender_before/) and with the baked Blender frames (blender_after/), plus
        /// a sheet of every covered sprite, procedural vs baked, for the 4 preview looks (blender_sprites.png).
        /// <paramref name="assetDir"/> = Assets/Ringside/Resources/Ringside/PixelSprites (default: found from here).
        /// </summary>
        static int BlenderMix(string outDir, string assetDir)
        {
            assetDir ??= FindUp("Assets/Ringside/Resources/Ringside/PixelSprites");
            var errors = new System.Collections.Generic.List<string>();
            var lib = assetDir == null ? null : PixelMotionLibrary.Load(File.ReadAllText(Path.Combine(assetDir, "pixel_motion.json")), name =>
            {
                string p = Path.Combine(assetDir, name + ".png");
                if (!File.Exists(p)) return null;
                var rgba = Png.Load(p, out int w, out int h);
                return new PixelMotionAtlas { Width = w, Height = h, Rgba = rgba };
            }, errors);
            foreach (var e in errors) Console.WriteLine(e);
            if (lib == null) { Console.WriteLine("no pixel motion assets in " + assetDir); return 1; }
            PixelMotionLibrary.Active = null;
            SaveFrames(MixMoment(), Path.Combine(outDir, "blender_before"));
            PixelMotionLibrary.Active = lib;
            SaveFrames(MixMoment(), Path.Combine(outDir, "blender_after"));

            // Sprite sheet: rows = looks; each covered sprite as procedural | baked.
            var names = new System.Collections.Generic.List<string>(lib.BaseSprites);
            int cw = 72, ch = 80, n = names.Count;
            var sheet = new PixelCanvas(n * cw * 2, Looks.Length * ch);
            sheet.Clear(Rgba.Hex(0x6E7FA0));
            for (int r = 0; r < Looks.Length; r++)
                for (int i = 0; i < n; i++)
                {
                    PixelMotionLibrary.Active = null;
                    var before = PixelWrestlerPainter.Paint(Looks[r], names[i]);
                    PixelMotionLibrary.Active = lib;
                    var after = PixelWrestlerPainter.Paint(Looks[r], names[i]);
                    foreach (var (c, k) in new[] { (before, 0), (after, 1) })
                    {
                        int fx = (i * 2 + k) * cw + cw / 2, fy = r * ch + ch - 8;
                        sheet.Draw(c, fx - c.OriginX, fy - c.OriginY - 1);
                    }
                }
            Png.Save(sheet, Path.Combine(outDir, "blender_sprites.png"));
            File.WriteAllLines(Path.Combine(outDir, "blender_sprites.txt"), names);
            Console.WriteLine("wrote blender_sprites.png (" + string.Join(", ", names) + ")");
            return 0;
        }

        static string FindUp(string rel)
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, rel))) return Path.Combine(d.FullName, rel);
            return null;
        }

        /// <summary>Walk in from both sides, collar-and-elbow lock-up, punch, kick, body slam, get-up.</summary>
        static System.Collections.Generic.List<PixelCanvas> MixMoment()
        {
            var looks = Looks;
            const float Ring = Ringside.Balance.PixelFeetY;
            float gap = Ringside.Balance.PixelExchangeSpacing * Ringside.Balance.PixelPPU;
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(2, 9) };
            var a = m.Add(looks[1], 170, 1); var b = m.Add(looks[3], 310, -1);
            m.Step(6);
            m.Go(a, new PixelPath(170, Ring).To(240 - gap / 2, Ring, 54, PixelPath.Walk));
            m.Go(b, new PixelPath(310, Ring).To(240 + gap / 2, Ring, 54, PixelPath.Walk));
            m.Settle(); a.Facing = 1; b.Facing = -1;
            void Close(MatchPreview.W x, MatchPreview.W y)
            {
                x.HomePx = x.FeetPx; x.Core.RootX = 0; y.HomePx = y.FeetPx; y.Core.RootX = 0;
                x.Facing = y.HomePx >= x.HomePx ? 1 : -1; y.Facing = -x.Facing; y.HomePx = x.HomePx + x.Facing * gap;
            }
            m.Exchange(a, b, "Grapple", true, landed: true); m.Settle(); m.Step(6);
            Close(a, b); m.Exchange(a, b, "Punch", false); m.Settle(); m.Step(4);
            Close(a, b); m.Exchange(a, b, "Kick", false); m.Settle(); m.Step(4);
            Close(a, b); m.Exchange(a, b, "Slam", true); m.Settle(); m.Step(20);
            return m.Frames;
        }

        static void Sheet(string path)
        {
            var looks = new[]
            {
                new PixelLook { Archetype = Archetype.Powerhouse, Head = PixelHead.Bald, Trunks = Rgba.Hex(0x1F1F29), Boots = Rgba.Hex(0xD92E33), Skin = Rgba.Hex(0xC99466) },
                new PixelLook { Archetype = Archetype.Technician, Head = PixelHead.ShortHair, Trunks = Rgba.Hex(0x2961E6), Boots = Rgba.Hex(0xF2F2F2), Hair = Rgba.Hex(0x3B2412) },
                new PixelLook { Archetype = Archetype.HighFlyer, Head = PixelHead.Mask, Trunks = Rgba.Hex(0x1AB359), Boots = Rgba.Hex(0xF2D933), Tights = true },
                new PixelLook { Archetype = Archetype.Showman, Head = PixelHead.LongHair, Trunks = Rgba.Hex(0x9433CC), Boots = Rgba.Hex(0xF28C1A), Hair = Rgba.Hex(0xE6C766), Skin = Rgba.Hex(0x9E6B47) },
            };
            int n = PixelPoseMap.SpriteNames.Length, cell = Ringside.Balance.PixelCell;
            var sheet = new PixelCanvas(n * cell, looks.Length * cell);
            sheet.Clear(Rgba.Hex(0x6E7FA0));
            for (int r = 0; r < looks.Length; r++)
                for (int i = 0; i < n; i++)
                {
                    var spr = PixelWrestlerPainter.Paint(looks[r], PixelPoseMap.SpriteNames[i]);
                    sheet.Draw(PixelWrestlerPainter.Shadow(), i * cell + 32 - 11, r * cell + 57);
                    sheet.Draw(spr, i * cell, r * cell);
                }
            Png.Save(sheet.Upscale(3), path);
            Console.WriteLine("wrote " + path);
        }
    }
}
