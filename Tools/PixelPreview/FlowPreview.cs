using System;
using System.Collections.Generic;
using Ringside;
using Ringside.Animation;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>
    /// Flow previews: whole exchanges played link after link the way MatchDirector.Sequences plays them (held holds, the corner
    /// whip / strikes / splash staged into the turnbuckle, the superplex), with the short gaps the pacing gives between links.
    /// </summary>
    static class FlowPreview
    {
        static float Ring => Balance.PixelFeetY;
        const int Gap = 14; // frames between mid-exchange links (the 0.1 s heartbeat plus the shortened beat)

        static (MatchPreview m, MatchPreview.W a, MatchPreview.W b) Pair(PixelLook[] looks, int arena, int la, int lb, float ax = 214, float bx = 254)
        {
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(arena % 4, arena) };
            var a = m.Add(looks[la], ax, 1); var b = m.Add(looks[lb], bx, -1);
            m.Step(10);
            return (m, a, b);
        }

        /// <summary>Headlock (held), whip, rope-run lariat cut off by a drop toe hold, dropkick: no release and reset between links.</summary>
        public static List<PixelCanvas> Chain(PixelLook[] looks)
        {
            var (m, a, b) = Pair(looks, 5, 0, 1);
            m.PlayLink(a, b, "Lock-Up", true, false, sustain: true); m.Step(40);
            m.PlayLink(a, b, "Side Headlock", true, false, sustain: true); m.Step(46);
            m.PlayLink(a, b, "Irish Whip"); m.Until(a); m.Step(2);
            m.RunIn(a, b, "Lariat");
            m.Interrupt(a, b, "Lariat");
            m.PlayLink(b, a, "Drop Toe Hold"); m.Settle(150);
            m.PlayLink(b, a, "Dropkick"); m.Settle(200); m.Step(20);
            // and a second chain: wristlock held, arm wringer reversed
            m.Release(a); m.Release(b);
            a.Core.SetPose(PoseNames.Idle); b.Core.SetPose(PoseNames.Idle);
            m.Go(a, new PixelPath(a.FeetPx, a.FeetY).To(214, Ring, 20, PixelPath.Walk).Face(1));
            m.Go(b, new PixelPath(b.FeetPx, b.FeetY).To(254, Ring, 20, PixelPath.Walk).Face(-1));
            m.Settle(60); m.Step(6);
            m.PlayLink(a, b, "Wristlock", true, false, sustain: true); m.Step(40);
            m.PlayLink(a, b, "Arm Wringer", true, false, sustain: true); m.Step(40);
            m.PlayLink(a, b, "Waistlock", true, false, sustain: true); m.Step(40);
            m.PlayLink(a, b, "German Suplex"); m.Settle(200); m.Step(20);
            return m.Frames;
        }

        // ---------------------------------------------------------------- the corner (mirrors MatchDirector.Sequences)

        static void CornerSend(MatchPreview m, MatchPreview.W a, MatchPreview.W b)
        {
            m.Release(a); m.Release(b);
            int dir = b.FeetPx >= a.FeetPx ? 1 : -1;
            var plan = MoveChoreo.CornerSend(a.FeetPx, a.FeetY, b.FeetPx, dir);
            a.Facing = dir; b.Facing = -dir;
            m.Go(a, plan.AtkSetup); m.Go(b, plan.DefSetup);
            b.Core.SetPose(plan.DefPose);
            m.Step(plan.ImpactAt);
            m.SpawnFx(PixelFxKind.Dust, b.FeetPx, b.FeetY - 2); m.SpawnFx(PixelFxKind.BigSpark, b.FeetPx, b.FeetY - 26);
            m.Step(plan.ExchangeAt - plan.ImpactAt);
        }

        /// <summary>One corner link: approach (or back off to charge), the exchange, then the follow-up paths. <paramref name="stays"/> = the link leaves him in the corner.</summary>
        static void CornerLink(MatchPreview m, MatchPreview.W a, MatchPreview.W b, string move, bool stays)
        {
            m.Release(a); m.Release(b);
            float vx = b.FeetPx, vy = b.FeetY;
            MoveChoreo.InCorner(vx, vy, out int corner);
            b.Core.SetPose(PixelPosesExtra.CornerHit);
            bool charge = move == "Corner Splash" || move == "Corner Clothesline";
            m.Go(a, charge ? MoveChoreo.CornerBackOff(a.FeetPx, a.FeetY, vx, vy) : MoveChoreo.CornerApproach(a.FeetPx, a.FeetY, vx, vy));
            m.Settle(120);
            m.Release(b);
            var seq = m.Db.Moves.Move(move);
            int dir = vx >= a.FeetPx ? 1 : -1;
            a.Facing = dir; b.Facing = -dir;
            m.Exchange(a, b, move, false, true);
            if (charge) m.Go(a, MoveChoreo.CornerCharge(seq, a.FeetPx, a.FeetY, vx, vy));
            int hit = seq.HitFrame + Balance.HitStopFramesHeavy;
            if (stays)
            {
                var pin = new PixelPath(vx, vy, hit + 14).Hold(Balance.PixelCornerHoldFrames, PixelPosesExtra.CornerHit).Face(MoveChoreo.InwardOf(corner));
                MoveChoreo.AppendStaggerOut(pin, corner, vx, vy);
                m.Go(b, pin);
            }
            else
            {
                var sell = m.Db.Moves.Sell(seq.Sell);
                m.Go(b, MoveChoreo.CornerExit(vx, vy, corner, hit + (sell != null ? sell.TotalFrames : 30)));
                // the attacker walks out once his move is over (the preview starts that path late)
                m.Step(seq.TotalFrames);
                m.Go(a, MoveChoreo.WalkOut(a.FeetPx, a.FeetY, corner, 0, 26));
            }
        }

        /// <summary>Corner whip, two chops, then a splash: the man is staged into the turnbuckle and staggers out.</summary>
        public static List<PixelCanvas> Corner(PixelLook[] looks)
        {
            var (m, a, b) = Pair(looks, 2, 0, 1, 196, 240);
            m.PlayLink(a, b, "Irish Whip"); m.Until(a); m.Step(2);   // the opener the corner whip follows (a lock-up chain)
            m.Settle(80); m.Step(4);
            a.HomePx = a.FeetPx; b.HomePx = b.FeetPx;
            CornerSend(m, a, b); m.Step(Gap);
            CornerLink(m, a, b, "Corner Chops", true); m.Until(a); m.Step(Gap);
            CornerLink(m, a, b, "Corner Chops", true); m.Until(a); m.Step(Gap);
            CornerLink(m, a, b, "Corner Splash", false); m.Settle(260); m.Step(24);
            return m.Frames;
        }

        /// <summary>Corner whip, chops, then the superplex: sat on the top turnbuckle, the climb, the lift and the crash.</summary>
        public static List<PixelCanvas> Superplex(PixelLook[] looks)
        {
            var (m, a, b) = Pair(looks, 6, 0, 3, 190, 236);
            CornerSend(m, a, b); m.Step(Gap);
            CornerLink(m, a, b, "Corner Chops", true); m.Until(a); m.Step(Gap);
            m.Release(a); m.Release(b);
            m.PlayMove(a, b, "Superplex", true);
            m.Settle(400); m.Step(30);
            return m.Frames;
        }
    }
}
