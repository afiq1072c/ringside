using System;
using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Tests
{
    /// <summary>The cut of a match for the screen: fewer moves, nothing that matters left out, the same match and the same length.</summary>
    public class FightCutTests
    {
        static MatchConfig Match(int seed, bool tag = false, Stakes stakes = Stakes.Standard)
        {
            WrestlerSnapshot W(string n, int stat, Archetype a) { var w = WrestlerSnapshot.Uniform(n, stat); w.Archetype = a; return w; }
            var arch = (Archetype)(seed % 4);
            var c = tag ? MatchConfig.Tag(W("A", 60, arch), W("B", 62, Archetype.Showman), W("C", 61, Archetype.Technician), W("D", 60, Archetype.Powerhouse), 1, seed)
                        : MatchConfig.Singles(W("A", 60, arch), W("C", 61, Archetype.Technician), 1, seed);
            c.Stakes = stakes;
            return c;
        }

        static double Clock(int ticks) => MatchPacing.ClockSeconds(ticks, Balance.PaceScaleNormal);

        [Test]
        public void TheCutPlaysTheSameMatch()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var sim = new MatchSimulator(Match(seed, seed % 3 == 0));
                sim.RunToEnd();
                var cut = FightCut.Build(Match(seed, seed % 3 == 0), Clock);
                Assert.AreEqual(sim.CurrentTick, cut.Ticks, "seed " + seed);
                int events = 0;
                for (int t = 1; t <= cut.Ticks; t++) events += cut.EventsAt(t).Count;
                Assert.AreEqual(sim.Result.Events.Count, events, "seed " + seed);
            }
        }

        [Test]
        public void WhatTurnsTheMatchIsNeverLeftOut()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var cut = FightCut.Build(Match(seed, seed % 3 == 0), Clock);
                Assert.IsTrue(cut.Shows(1) && cut.Shows(cut.Ticks));
                for (int t = 1; t <= cut.Ticks; t++)
                    if (FightCut.MustShow(cut.EventsAt(t))) Assert.IsTrue(cut.Shows(t), $"seed {seed} tick {t}");
            }
        }

        [Test]
        public void FarFewerMovesAndFewerWhips()
        {
            int all = 0, shown = 0, whips = 0, shownWhips = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var cut = FightCut.Build(Match(seed), Clock);
                for (int t = 1; t <= cut.Ticks; t++)
                {
                    var main = FightCut.MainOf(cut.EventsAt(t));
                    if (main == null) continue;
                    all++; if (FightCut.IsWhip(main.MoveName)) whips++;
                    if (!cut.Shows(t)) continue;
                    shown++; if (FightCut.IsWhip(main.MoveName)) shownWhips++;
                }
            }
            Assert.Less(shown, all * 0.6);
            Assert.Less(shownWhips / (double)shown, whips / (double)all);
        }

        [Test]
        public void ThePacerSpendsExactlyTheClock()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var cut = FightCut.Build(Match(seed), Clock);
                double target = Clock(cut.Ticks) * Balance.PlayRate1x, spent = 0;
                var pacer = new FightPacer(cut, target);
                for (int t = 1; t <= cut.Ticks; t++)
                {
                    if (!cut.Shows(t)) continue;
                    double seq = MatchPacing.EstimatedSequenceSeconds(cut.EventsAt(t)) + 0.4;
                    spent += seq + pacer.HoldAfter(t, seq);
                }
                Assert.AreEqual(target, spent, target * 0.12, "seed " + seed);
            }
        }

        [Test]
        public void BigMovesGetMoreTimeThanALinkInAChain()
        {
            var big = new List<MatchEvent> { new MatchEvent { Type = MatchEventType.Interaction, MoveName = "Slam", Hit = true, To = RingPosition.Down } };
            var link = new List<MatchEvent> { new MatchEvent { Type = MatchEventType.Interaction, MoveName = MoveCatalog.IrishWhip.Name, Hit = true, Exchange = 3 } };
            Assert.Greater(FightPacer.Weight(big, MatchBeat.Heat), 3 * FightPacer.Weight(link, MatchBeat.Heat));
        }

        // ------------------------------------------------------------------ the camera

        [Test]
        public void TheCameraFillsAnyWindowAndNeverLeavesTheArena()
        {
            int artW = Balance.PixelRefWidth + 2 * Balance.PixelArenaMarginX, artH = Balance.PixelRefHeight + 2 * Balance.PixelArenaMarginY;
            foreach (var (w, h) in new[] { (1920, 1080), (1920, 850), (1280, 720), (2560, 1080), (3440, 1440), (1024, 768), (1366, 768), (3840, 2160), (1280, 800), (1283, 719) })
                foreach (FightShot shot in Enum.GetValues(typeof(FightShot)))
                    foreach (float fx in new[] { -200f, 240f, 700f })
                    {
                        var cam = new FightCamera();
                        cam.SnapTo(shot, fx, 150f, w, h);
                        for (int i = 0; i < 240; i++) cam.Update(fx, 150f, 40f, 0f, 1 / 60f, w, h);
                        string what = $"{w}x{h} {shot} focus {fx}";
                        Assert.LessOrEqual(Math.Abs(cam.X) + cam.ViewWidth / 2f, artW / 2f + 0.51f, what);
                        Assert.LessOrEqual(Math.Abs(cam.Y) + cam.ViewHeight / 2f, artH / 2f + 0.51f, what);
                        Assert.AreEqual(Math.Round(cam.X * cam.Scale), cam.X * cam.Scale, 0.01, what + ": on whole screen pixels");
                    }
        }

        [Test]
        public void WideShowsTheRingAndEachShotIsCloser()
        {
            foreach (var (w, h) in new[] { (1920, 1080), (1920, 850), (1280, 720), (2560, 1440) })
            {
                int wide = FightCamera.ScaleFor(FightShot.Wide, w, h), medium = FightCamera.ScaleFor(FightShot.Medium, w, h), close = FightCamera.ScaleFor(FightShot.Close, w, h);
                Assert.Greater(medium, wide); Assert.Greater(close, medium);
                Assert.GreaterOrEqual(w / wide, Balance.FightCameraMinWidth);
            }
        }

        [Test]
        public void APushNeverLosesOneOfTheMen()
        {
            var cam = new FightCamera();
            cam.SnapTo(FightShot.Wide, 240f, 150f, 1920, 1080);
            cam.Shot = FightShot.Close;
            for (int i = 0; i < 240; i++) cam.Update(240f, 150f, 190f, 10f, 1 / 60f, 1920, 1080);
            Assert.GreaterOrEqual(cam.ViewWidth, 190f + 2 * Balance.FightCameraRoomX);
        }

        // ------------------------------------------------------------------ words and sells

        [Test]
        public void TheBoothSaysWhatTheLabelSays()
        {
            Assert.AreEqual("a German suplex", MoveCaptions.Words("German Suplex"));
            Assert.AreEqual("an Irish whip", MoveCaptions.Words("Irish Whip"));
            Assert.AreEqual("a DDT", MoveCaptions.Words("DDT"));
            Assert.AreEqual("a body slam", MoveCaptions.Words("Slam"));
            Assert.IsNull(MoveCaptions.Words("Lock-Up"));
        }

        [Test]
        public void AKickedOutManStaysDownLongerTheCloserItWas()
        {
            Assert.Greater(GroundSell.KickedOut(Balance.KickoutDownClose).TotalFrames, GroundSell.KickedOut(Balance.KickoutDownTwo).TotalFrames + 30);
            Assert.Greater(GroundSell.Disbelief(Balance.KickoutDownClose).TotalFrames, 90);
        }
    }
}
