using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Animation.Pixel;

namespace Ringside.Tests.Animation
{
    /// <summary>The pixel referee: his sprites, where he stands, the pin count's beat and bounds, the dodge, the outside count.</summary>
    public class RefereeTests
    {
        static readonly float Feet = Balance.PixelFeetY;

        static RefereeBrain Brain(float x = 240, float y = 144)
        {
            var r = new RefereeBrain();
            r.Place(x, y);
            return r;
        }

        static void Bodies(RefereeBrain r, float ax, float bx, float y = -1, int liftA = 0)
        {
            if (y < 0) y = Feet;
            r.SetBody(0, true, ax, y, liftA);
            r.SetBody(2, true, bx, y);
            r.SetBody(1, false, 0, 0);
            r.SetBody(3, false, 0, 0);
        }

        [Test]
        public void EverySprite_Paints_WithStripesAndFingers()
        {
            var set = PixelRefereePoses.PaintAll();
            foreach (var n in PixelRefereePoses.Names)
                Assert.That(set[n].Pixels.Count(p => p.A > 0), Is.GreaterThan(60), n);
            var idle = set[PixelRefereePoses.Idle].Pixels;
            var stripe = Rgba.Hex(0x2A2733);
            Assert.That(idle.Count(p => p.Equals(stripe)), Is.GreaterThan(4), "dark shirt stripes");
            Assert.That(idle.Count(p => p.Equals(Rgba.Hex(0xF4F1EA))), Is.GreaterThan(8), "white shirt");
            // Every count from 1 to 9 looks different (fingers).
            var counts = Enumerable.Range(1, 9).Select(k => set[PixelRefereePoses.CountSprite(k)].Pixels).ToList();
            for (int i = 0; i < counts.Count; i++)
                for (int j = i + 1; j < counts.Count; j++)
                    Assert.That(counts[i].SequenceEqual(counts[j]), Is.False, "count " + (i + 1) + " vs " + (j + 1));
            Assert.That(PixelRefereePoses.Directed(PixelRefereePoses.Idle, PixelDepth.Down), Is.EqualTo(PixelRefereePoses.Idle + ".down"));
            Assert.That(PixelRefereePoses.Directed(PixelRefereePoses.Kneel, PixelDepth.Down), Is.EqualTo(PixelRefereePoses.Kneel));
        }

        [Test]
        public void WrestlerSprites_AreUnchangedByTheRefereeLook()
        {
            var look = new PixelLook();
            Assert.That(PixelWrestlerPainter.Paint(look, "idle").Pixels.Contains(Rgba.Hex(0x2A2733)), Is.False);
        }

        [TestCase(200f, 240f)]
        [TestCase(140f, 170f)]
        [TestCase(310f, 340f)]
        [TestCase(230f, 300f)]
        public void Watching_HeStandsClearOfTheWrestlers_InsideTheRopes(float ax, float bx)
        {
            var r = Brain(ax + 5, Feet); // starts on top of a wrestler
            for (int f = 0; f < 400; f++) { Bodies(r, ax, bx); r.Tick(); }
            Assert.That(r.Blocked(r.X, r.Y), Is.False, $"ref at {r.X},{r.Y}");
            float x = r.X, y = r.Y;
            RefereeBrain.ClampInRing(ref x, ref y);
            Assert.That(x, Is.EqualTo(r.X).Within(0.01f));
            Assert.That(y, Is.EqualTo(r.Y).Within(0.01f));
            Assert.That(r.Mode, Is.EqualTo(RefMode.Watch));
        }

        [Test]
        public void Watching_HeDoesNotJitter_WhenTheActionBarelyMoves()
        {
            var r = Brain(300, 144);
            for (int f = 0; f < 300; f++) { Bodies(r, 200, 230); r.Tick(); }
            float x = r.X, y = r.Y;
            for (int f = 0; f < 300; f++) { Bodies(r, 200 + (f / 30 % 2) * 4, 230 - (f / 30 % 2) * 3); r.Tick(); }
            Assert.That(r.X, Is.EqualTo(x).Within(0.01f));
            Assert.That(r.Y, Is.EqualTo(y).Within(0.01f));
        }

        [TestCase(PinCountEnd.Three, 3, false)]
        [TestCase(PinCountEnd.KickoutAtOne, 1, true)]
        [TestCase(PinCountEnd.KickoutAtTwo, 2, true)]
        [TestCase(PinCountEnd.KickoutAtTwoNine, 2, true)]
        public void PinCount_SlapsOnTheBeat_AndAlwaysEnds(PinCountEnd end, int final, bool kickout)
        {
            var r = Brain(320, 144);
            r.BeginCount(200, Feet, -1);
            var pc = new PinCount(r, end, 27);
            var shownAt = new List<int>();
            int frames = 0, last = 0;
            while (!pc.Done && frames < 1000)
            {
                Bodies(r, 186, 200);
                r.Tick(); pc.Tick(); frames++;
                if (pc.Shown != last) { Assert.That(pc.Shown, Is.EqualTo(last + 1), "never skips a number"); last = pc.Shown; shownAt.Add(frames); Assert.That(r.Slaps, Is.EqualTo(pc.Shown), "the banner follows his hand"); }
            }
            Assert.That(pc.Done, Is.True);
            Assert.That(frames, Is.LessThanOrEqualTo(pc.MaxFrames));
            Assert.That(pc.Shown, Is.EqualTo(final));
            Assert.That(pc.KickedOut, Is.EqualTo(kickout));
            for (int i = 1; i < shownAt.Count; i++) Assert.That(shownAt[i] - shownAt[i - 1], Is.EqualTo(27), "one count per beat");
            if (end == PinCountEnd.KickoutAtTwoNine) Assert.That(r.Slaps, Is.EqualTo(2), "the third slap never lands on a 2.9");
            if (kickout)
            {
                Assert.That(r.Mode, Is.EqualTo(RefMode.Signal));
                Assert.That(r.Sprite, Is.EqualTo(PixelRefereePoses.Two).Or.EqualTo(PixelRefereePoses.SlapNear));
                for (int f = 0; f < Balance.PixelRefSignalFrames + Balance.PixelRefSlapHoldFrames + 2; f++) { Bodies(r, 186, 200); r.Tick(); }
                Assert.That(r.Mode, Is.EqualTo(RefMode.Watch), "back to watching after the signal");
            }
        }

        [Test]
        public void PinCount_Ends_EvenIfTheRefereeIsFrozen()
        {
            var r = Brain(400, 120);
            r.BeginCount(160, Feet, 1);
            var pc = new PinCount(r, PinCountEnd.Three, 27);
            int frames = 0;
            while (!pc.Done && frames < 1000) { pc.Tick(); frames++; } // the referee never ticks
            Assert.That(pc.Done, Is.True);
            Assert.That(frames, Is.LessThanOrEqualTo(pc.MaxFrames));
            Assert.That(pc.Shown, Is.EqualTo(3));
        }

        [Test]
        public void PinCount_WithoutACover_EndsAtOnce()
        {
            var r = Brain();
            var pc = new PinCount(r, PinCountEnd.KickoutAtTwo, 27); // never told to count
            for (int f = 0; f < 5 && !pc.Done; f++) { r.Tick(); pc.Tick(); }
            Assert.That(pc.Done, Is.True);
            Assert.That(pc.Shown, Is.EqualTo(2));
        }

        [Test]
        public void Cover_HeGetsDownByTheShoulders()
        {
            var r = Brain(320, 144);
            r.BeginCount(200, Feet, -1); // facing left: the head lies to the right of the feet
            for (int f = 0; f < 120 && !r.ReadyToCount; f++) { Bodies(r, 186, 200); r.Tick(); }
            Assert.That(r.ReadyToCount, Is.True);
            Assert.That(r.X, Is.GreaterThan(200f + Balance.PixelRefCoverHeadPx));
            Assert.That(r.Facing, Is.EqualTo(-1), "faces the pinned man");
            Assert.That(r.Sprite, Is.EqualTo(PixelRefereePoses.Kneel));
        }

        [Test]
        public void AHold_HeGetsDownBehindTheirHeads_NotOnTopOfThem_AndGoesAlong()
        {
            foreach (int side in new[] { -1, 1 })
            {
                var r = Brain(240, 144);
                r.CheckHold(240, Feet, side);
                for (int f = 0; f < 120; f++) { Bodies(r, 240 - side * 5, 240); r.FollowHold(240, Feet, side); r.Tick(); }
                Assert.That((r.X - 240) * side, Is.GreaterThan(45f), "a body width clear of the face");
                Assert.That(r.Y, Is.LessThan(Feet - 10f), "behind them");
                float x = 240;
                for (int f = 0; f < 200; f++) { x += side * 0.4f; Bodies(r, x - side * 5, x); r.FollowHold(x, Feet, side); r.Tick(); }
                Assert.That(r.Mode, Is.EqualTo(RefMode.Check));
                Assert.That(r.Y, Is.LessThan(Feet - 10f), "still behind them at the ropes");
            }
        }

        [Test]
        public void AFastBodyComingAtHim_MakesHimHop()
        {
            var r = Brain(240, 150);
            bool hopped = false;
            for (int f = 0; f < 60; f++)
            {
                r.SetBody(0, true, 150 + f * 2.5f, Feet); // running at him
                r.SetBody(2, true, 120, Feet);
                r.Tick();
                hopped |= r.Hopping;
            }
            Assert.That(hopped, Is.True);
        }

        [Test]
        public void AWalkingBody_DoesNotMakeHimHop()
        {
            var r = Brain(240, 150);
            for (int f = 0; f < 60; f++) { r.SetBody(0, true, 200 + f * 0.8f, Feet); r.SetBody(2, true, 120, Feet); r.Tick(); Assert.That(r.Hopping, Is.False); }
        }

        [Test]
        public void OutsideCount_HeLeansOnTheFrontRopes_AndCountsWithHisFingers()
        {
            var r = Brain(240, 144);
            r.OutsideCount(3, 300);
            for (int f = 0; f < 150; f++) { r.SetBody(0, false, 300, Balance.PixelFloorY); r.SetBody(2, false, 320, Balance.PixelFloorY); r.Tick(); if (f == 130) r.OutsideCount(4, 300); }
            Assert.That(r.Y, Is.EqualTo(Balance.PixelRefRopesY).Within(0.5f));
            Assert.That(r.X, Is.EqualTo(300f).Within(0.5f));
            Assert.That(r.Depth, Is.EqualTo(PixelDepth.Down));
            Assert.That(r.Sprite, Is.EqualTo(PixelRefereePoses.CountSprite(4)));
            Assert.That(r.WantsFraming, Is.True);
        }

        [Test]
        public void RaiseHand_HeStandsBesideTheWinner_AwayFromTheLoser()
        {
            var r = Brain(300, 144);
            for (int f = 0; f < 300; f++)
            {
                r.SetBody(0, true, 200, Feet); r.SetBody(2, true, 222, Feet); // winner at 200, loser on the mat at 222
                if (f == 1) r.RaiseHand(200, Feet);
                r.Tick();
            }
            Assert.That(r.Mode, Is.EqualTo(RefMode.Raise));
            Assert.That(r.X, Is.LessThan(200f), "the far side from the loser");
            Assert.That(r.Sprite, Is.EqualTo(PixelRefereePoses.Raise));
            Assert.That(r.Facing, Is.EqualTo(1));
        }

        [Test]
        public void Place_KeepsHimInsideTheRopes_AndResetsEverything()
        {
            var r = Brain();
            r.BeginCount(200, Feet, 1); r.Slap();
            r.Place(-50, 400);
            float x = r.X, y = r.Y;
            RefereeBrain.ClampInRing(ref x, ref y);
            Assert.That(r.X, Is.EqualTo(x)); Assert.That(r.Y, Is.EqualTo(y));
            Assert.That(r.Mode, Is.EqualTo(RefMode.Watch));
            Assert.That(r.Slapping, Is.False);
            Assert.That(r.Slaps, Is.EqualTo(0));
        }

        [Test]
        public void KeepInView_FramesHimWhileHeCounts()
        {
            var r = Brain(360, 186);
            float fx = 100, fy = 134;
            r.KeepInView(ref fx, ref fy);
            Assert.That(r.X - fx, Is.LessThanOrEqualTo(Balance.PixelRefWidth / 2f - Balance.PixelRefFrameMarginX + 0.01f));
            float gx = r.X, gy = 160;
            r.KeepInView(ref gx, ref gy);
            Assert.That(gx, Is.EqualTo(r.X), "already in view: unchanged");
        }

        [Test]
        public void NearFallDetail_PicksTheCount()
        {
            Assert.That(PinCount.ForNearFall(Balance.CountOne), Is.EqualTo(PinCountEnd.KickoutAtOne));
            Assert.That(PinCount.ForNearFall(Balance.CountTwo), Is.EqualTo(PinCountEnd.KickoutAtTwo));
            Assert.That(PinCount.ForNearFall(Balance.CountClose), Is.EqualTo(PinCountEnd.KickoutAtTwoNine));
            Assert.That(PinCount.ForNearFall(null), Is.EqualTo(PinCountEnd.KickoutAtTwo));
        }
    }
}
