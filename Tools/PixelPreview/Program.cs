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
            Directory.CreateDirectory(outDir);
            Sheet(Path.Combine(outDir, "sprites.png"));
            Tiers(outDir);
            if (args.Length < 2 || args[1] != "outside-only") Clip(outDir);
            OutsideClip(outDir);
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
