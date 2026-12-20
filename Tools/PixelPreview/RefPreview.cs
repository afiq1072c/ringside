using System;
using System.Collections.Generic;
using System.IO;
using Ringside;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>The referee: his sprite sheet, the pin count (dive, cover, kick-out, a three and the hand raise) and the outside count.</summary>
    static partial class RefPreview
    {
        public static void Sheet(string path)
        {
            var names = new List<string>(PixelRefereePoses.Names);
            var look = PixelRefereePoses.Look();
            int perRow = 12, cw = 64, ch = 66, rows = (names.Count + perRow - 1) / perRow;
            var sheet = new PixelCanvas(perRow * cw, rows * ch);
            sheet.Clear(Rgba.Hex(0x6E7FA0));
            for (int i = 0; i < names.Count; i++)
            {
                int cx = (i % perRow) * cw, cy = (i / perRow) * ch;
                sheet.FillRect(cx, cy + 60, cw, 1, Rgba.Hex(0x5A6A8A));
                var spr = PixelWrestlerPainter.Paint(look, names[i]);
                sheet.Draw(PixelWrestlerPainter.Shadow(), cx + 32 - 11, cy + 57);
                sheet.Draw(spr, cx + 32 - spr.OriginX, cy + Balance.PixelCellFootRow - spr.OriginY);
            }
            Png.Save(sheet.Upscale(3), path);
            File.WriteAllLines(Path.ChangeExtension(path, ".txt"), names);
            Console.WriteLine("wrote " + path);
        }
    }
}
namespace PixelPreview
{
    using Ringside.Animation;

    static partial class RefPreview
    {
        static readonly float Ring = Balance.PixelFeetY;

        /// <summary>Like the director's CoverSequence + RefereeCount: the ref gets down, the attacker lies across, the count runs.</summary>
        static void Cover(MatchPreview m, MatchPreview.W atk, MatchPreview.W def, PinCountEnd end)
        {
            for (int i = 0; i < 200 && (atk.Path != null || atk.Core.IsPlaying || def.Path != null); i++) m.Step(1);
            def.HomePx = def.FeetPx; def.Core.RootX = 0;
            def.Core.BlendTo(PoseNames.Down, 8);
            m.Ref.BeginCount(def.FeetPx, def.FeetY, def.Facing);
            atk.HomePx = atk.FeetPx; atk.Core.RootX = 0;
            int side = atk.FeetPx <= def.FeetPx ? -1 : 1;
            float to = def.FeetPx + side * Balance.PixelCoverOffset * Balance.PixelPPU;
            atk.Core.SetPose(PoseNames.Idle);
            m.Go(atk, new PixelPath(atk.FeetPx, atk.FeetY).To(to, def.FeetY, Math.Max(6, (int)(Math.Abs(to - atk.FeetPx) / 1.2f)), PixelPath.Walk));
            for (int i = 0; i < 60 && atk.Path != null; i++) m.Step(1);
            atk.Facing = -side; atk.HomePx = atk.FeetPx;
            atk.Core.Play(m.Db.Moves.Move("Cover"));
            m.Count = new PinCount(m.Ref, end, (int)Math.Round(Balance.PinCountStepSeconds * 60));
            for (int i = 0; i < 400 && !m.Count.Done; i++) m.Step(1);
            if (m.Count.KickedOut)
            {
                m.Banner = "2"; // the HUD shows KICKOUT! (no letters in the preview font)
                atk.Core.Play(m.Db.Moves.Sell(SellNames.Light));
                atk.KnockLeft = -atk.Facing * Balance.KnockbackMedium * Balance.PixelKnockbackScale * Balance.PixelPPU; atk.KnockFrames = Balance.KnockbackFrames;
                def.Core.Play(new MoveSequence { Name = "kickout" }.Add(PoseNames.HitReact, 4, EaseType.EaseOut).Add(PoseNames.GetUp, 10, EaseType.EaseOut).Add(PoseNames.Idle, 12, EaseType.EaseInOut));
            }
            m.Count = null;
        }

        /// <summary>Dive off the top, cover, 1-2 kick-out (two fingers); a second dive, 1-2-3, the bell, the hand raise.</summary>
        public static List<PixelCanvas> PinCount(PixelLook[] looks)
        {
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(2, 9) };
            var a = m.Add(looks[2], 200, 1); var b = m.Add(looks[0], 240, -1);
            m.AddReferee(276, Ring - Balance.PixelRefBackPx, -1);
            m.Step(20);
            m.Exchange(a, b, "Punch", false); m.Step(40);
            // Top-rope splash.
            m.PlayMove(a, b, "Diving Splash", true);
            Cover(m, a, b, PinCountEnd.KickoutAtTwo);
            m.Settle(200); m.Step(50);
            a.HomePx = a.FeetPx; a.Core.RootX = 0; b.HomePx = b.FeetPx; b.Core.RootX = 0;
            a.Facing = b.FeetPx >= a.FeetPx ? 1 : -1; b.Facing = -a.Facing;
            m.Go(b, new PixelPath(b.FeetPx, b.FeetY).To(a.FeetPx + a.Facing * 30, Ring, 20, PixelPath.Walk).Face(-a.Facing));
            m.Go(a, new PixelPath(a.FeetPx, a.FeetY).To(a.FeetPx, Ring, 20, PixelPath.Walk).Face(a.Facing));
            m.Settle(); m.Step(10);
            // Whip, clothesline, then the moonsault and the three.
            m.PlayMove(a, b, "Whip Clothesline", true); m.Settle(300); m.Step(10);
            m.PlayMove(a, b, "Diving Crossbody", true);
            Cover(m, a, b, PinCountEnd.Three);
            m.Step(20);
            m.Ref.CallForBell();
            a.HomePx = a.FeetPx; a.Core.RootX = 0;
            a.Core.SetPose(PoseNames.Idle);
            m.Go(a, new PixelPath(a.FeetPx, a.FeetY).To(a.FeetPx - 6, Ring, 16, PixelPath.Walk));
            m.Step(50);
            a.Core.Play(m.Db.Moves.Move("Celebrate"));
            b.Core.SetPose(PoseNames.Down);
            m.Ref.RaiseHand(a.FeetPx, a.FeetY);
            m.Step(140);
            return m.Frames;
        }

        /// <summary>Roll-out, the follow, floor brawling; the ref leans on the ropes counting on his fingers; both slide back in.</summary>
        public static List<PixelCanvas> OutsideCount(PixelLook[] looks)
        {
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(3, 7) };
            m.Titan = looks[1].Trunks;
            float floor = Balance.PixelFloorY;
            var a = m.Add(looks[1], 214, 1); var b = m.Add(looks[3], 244, -1);
            m.AddReferee(280, Ring - Balance.PixelRefBackPx, -1);
            m.Step(16);
            m.Exchange(a, b, "Clothesline", false); m.Step(40);
            b.Core.SetPose(PoseNames.Idle);
            m.Go(b, OutsideChoreo.RollOut(b.FeetPx, Ring));
            m.Settle(); m.Step(10);
            int n = 0;
            void Count() { n++; m.RefCount = n; float x = (a.FeetY > Balance.PixelRingFrontY ? a.FeetPx : b.FeetPx); if (a.FeetY > Balance.PixelRingFrontY && b.FeetY > Balance.PixelRingFrontY) x = (a.FeetPx + b.FeetPx) / 2; m.Ref.OutsideCount(n, x); }
            Count(); m.Step(30);
            a.HomePx = a.FeetPx; a.Core.RootX = 0;
            m.Go(a, OutsideChoreo.ClimbOut(a.FeetPx, Ring, b.FeetPx - 26));
            m.Settle(); a.Facing = 1; b.Facing = -1; m.Step(10);
            Count(); m.Step(30);
            m.Exchange(a, b, "Floor Strike", false); m.Settle();
            Count(); m.Step(24);
            b.HomePx = b.FeetPx; b.Core.RootX = 0; a.HomePx = a.FeetPx; a.Core.RootX = 0;
            m.Exchange(b, a, "Floor Strike", false); m.Settle();
            Count(); m.Step(24);
            a.HomePx = a.FeetPx; a.Core.RootX = 0; b.HomePx = b.FeetPx; b.Core.RootX = 0;
            m.Exchange(a, b, "Floor Strike", false); m.Settle();
            Count(); m.Step(30);
            Count(); m.Step(40);
            Count(); m.Step(40);
            m.Go(a, OutsideChoreo.Return(a.FeetPx, floor, false, 222, 0));
            m.Go(b, OutsideChoreo.Return(b.FeetPx, floor, false, 250, Balance.PixelReturnLagFrames));
            m.Settle();
            m.RefCount = 0; m.Ref.Watch();
            a.Facing = 1; b.Facing = -1;
            m.Step(80);
            return m.Frames;
        }
    }
}
