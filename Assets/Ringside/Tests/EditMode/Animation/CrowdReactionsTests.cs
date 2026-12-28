using NUnit.Framework;
using Ringside.Animation.Pixel;

namespace Ringside.Tests.Animation
{
    /// <summary>The pixel crowd's mood: pops cheer, near-falls hold hands up, ovations stand, and the painted frames differ per mood.</summary>
    public class CrowdReactionsTests
    {
        /// <summary>The story's last fight: with the house lights down the canvas is dim, brightest under the lamp, and nothing off the ring is touched.</summary>
        [Test]
        public void InADarkHallTheMatIsDim_AndBrightestInTheMiddle()
        {
            var L = PixelArenaPainter.Paint(3, 7);
            var shade = PixelArenaPainter.RingShade(L);
            int At(int x, int y) => shade.Pixels[(y + Ringside.Balance.PixelArenaMarginY) * shade.Width + x + Ringside.Balance.PixelArenaMarginX].A;
            int mid = (Ringside.Balance.PixelRingBackY + Ringside.Balance.PixelRingFrontY) / 2, cx = Ringside.Balance.PixelRingCenterX;
            Assert.That(At(cx, mid), Is.InRange(70, 120));
            Assert.That(At(cx + Ringside.Balance.PixelRingBackHalf - 12, mid), Is.GreaterThan(At(cx, mid) + 40));
            for (int i = 0; i < shade.Pixels.Length; i++)
                if (L.RingBack.Pixels[i].A == 0) Assert.That(shade.Pixels[i].A, Is.EqualTo(0));
        }

        [Test]
        public void QuietCrowd_StaysCalm_ThenPopsCheerAndSettle()
        {
            var c = new CrowdReactions();
            c.Tick(0.1f, 0.3f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Calm));
            c.Pop(1f);
            c.Tick(0.1f, 0.3f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Cheer));
            c.Tick(5f, 0.3f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Calm), "the pop wears off");
        }

        [Test]
        public void NearFall_KeepsHandsUp_UntilSettled()
        {
            var c = new CrowdReactions();
            c.HandsUp(6f);
            c.Tick(3f, 0.3f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Cheer));
            c.Settle();
            c.Tick(0.1f, 0.3f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Calm));
        }

        [Test]
        public void Ovation_StandsAndOutranksCheering()
        {
            var c = new CrowdReactions();
            c.Pop(1f); c.Ovation(2f);
            c.Tick(1f, 0.3f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Stand));
            c.Tick(3f, 0.3f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Calm));
        }

        [Test]
        public void HotCrowd_CheersAtOnce_AndStandsWhenItStaysHot()
        {
            var c = new CrowdReactions();
            c.Tick(0.1f, 0.8f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Cheer));
            for (int i = 0; i < 40; i++) c.Tick(0.2f, 0.95f);
            Assert.That(c.Mood, Is.EqualTo(CrowdMood.Stand), "8 s at a roaring level");
            c.Tick(3f, 0.2f);
            Assert.That(c.Mood, Is.Not.EqualTo(CrowdMood.Stand), "sits back down when it cools");
        }

        [Test]
        public void FrameIndex_And_SwapSpeed_FollowTheMood()
        {
            Assert.That(CrowdReactions.FrameIndex(CrowdMood.Calm, 1), Is.EqualTo(1));
            Assert.That(CrowdReactions.FrameIndex(CrowdMood.Cheer, 0), Is.EqualTo(2));
            Assert.That(CrowdReactions.FrameIndex(CrowdMood.Stand, 1), Is.EqualTo(5));
            Assert.That(CrowdReactions.SwapSeconds(CrowdMood.Stand, 1f), Is.LessThan(CrowdReactions.SwapSeconds(CrowdMood.Calm, 1f)));
        }

        [Test]
        public void PaintedMoods_DifferPerTier_AndStandingFansAreTaller()
        {
            for (int t = 0; t < 4; t++)
            {
                var l = PixelArenaPainter.Paint(t, 5);
                Assert.That(l.Crowd.Length, Is.EqualTo(PixelArenaPainter.CrowdFrameCount));
                int calm = l.Crowd[0].CountOpaque(), cheer = l.Crowd[2].CountOpaque(), stand = l.Crowd[4].CountOpaque();
                Assert.That(cheer, Is.GreaterThan(calm), "tier " + t + ": raised arms add pixels");
                Assert.That(stand, Is.GreaterThan(cheer), "tier " + t + ": standing fans add more");
            }
            Assert.That(PixelArenaPainter.Paint(3, 5).Crowd[0].CountOpaque(), Is.GreaterThan(PixelArenaPainter.Paint(0, 5).Crowd[0].CountOpaque()), "a packed arena draws more fans than a backyard");
        }
    }
}
