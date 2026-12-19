using System.Linq;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Tests.Animation
{
    /// <summary>Pure logic of the pixel match presentation: pose -> sprite mapping, sprite painter, entrance timeline.</summary>
    public class PixelPresentationTests
    {
        [Test]
        public void EveryAnimationPose_MapsToItsOwnSprite()
        {
            var all = PoseNames.Required.Concat(new[] { PoseNames.Kick, PoseNames.Aerial, PoseNames.Stagger });
            foreach (var p in all)
            {
                Assert.That(PixelPoseMap.SpriteFor(p), Is.EqualTo(p), p);
                Assert.That(PixelPoses.Has(p), Is.True, "skeleton for " + p);
            }
        }

        [Test]
        public void UnknownOrMissingPose_ShowsIdle()
        {
            Assert.That(PixelPoseMap.SpriteFor(null), Is.EqualTo(PoseNames.Idle));
            Assert.That(PixelPoseMap.SpriteFor(""), Is.EqualTo(PoseNames.Idle));
            Assert.That(PixelPoseMap.SpriteFor("no-such-pose"), Is.EqualTo(PoseNames.Idle));
            Assert.That(PixelPoseMap.SpriteFor("STRIKE"), Is.EqualTo(PoseNames.Strike));
        }

        [Test]
        public void EveryMoveKeyframePose_HasASprite()
        {
            var db = AnimationDatabase.Default();
            foreach (var seq in db.Moves.Moves.Concat(db.Moves.Sells))
                foreach (var k in seq.Keys)
                    Assert.That(PixelPoses.Has(PixelPoseMap.SpriteFor(k.PoseName)) && PixelPoseMap.SpriteFor(k.PoseName) == k.PoseName.ToLowerInvariant(), Is.True, seq.Name + ": " + k.PoseName);
        }

        [Test]
        public void WalkCycle_AlternatesTwoFrames()
        {
            int step = Balance.PixelWalkStepFrames;
            Assert.That(PixelPoseMap.WalkFrame(0), Is.EqualTo(PixelPoseMap.WalkA));
            Assert.That(PixelPoseMap.WalkFrame(step), Is.EqualTo(PixelPoseMap.WalkB));
            Assert.That(PixelPoseMap.WalkFrame(step * 2), Is.EqualTo(PixelPoseMap.WalkA));
        }

        [Test]
        public void IdleSprite_IsFireProSized_WithFeetOnTheFootRow([Values] Archetype a)
        {
            var c = PixelWrestlerPainter.Paint(new PixelLook { Archetype = a }, PoseNames.Idle);
            Assert.That(c.Width, Is.EqualTo(Balance.PixelCell));
            c.OpaqueBounds(out _, out int minY, out _, out int maxY);
            int height = maxY - minY + 1;
            Assert.That(height, Is.InRange(Balance.PixelWrestlerHeight - 4, Balance.PixelWrestlerHeight + 5), a.ToString());
            Assert.That(maxY, Is.InRange(Balance.PixelCellFootRow, Balance.PixelCellFootRow + 1), "feet on the foot row");
        }

        [Test]
        public void EverySprite_PaintsWithADarkOutline()
        {
            foreach (var n in PixelPoseMap.SpriteNames)
            {
                var c = PixelWrestlerPainter.Paint(new PixelLook(), n);
                Assert.That(c.CountOpaque(), Is.GreaterThan(150), n);
                Assert.That(c.Pixels.Count(p => p.Equals(PixelWrestlerPainter.OutlineColor)), Is.GreaterThan(40), n + " outline");
            }
        }

        [Test]
        public void PaletteSwap_RecolorsTheSameSilhouette()
        {
            var a = PixelWrestlerPainter.Paint(new PixelLook { Trunks = Rgba.Hex(0xFF0000) }, PoseNames.Strike);
            var b = PixelWrestlerPainter.Paint(new PixelLook { Trunks = Rgba.Hex(0x0000FF) }, PoseNames.Strike);
            int sameShape = 0, differentColor = 0;
            for (int i = 0; i < a.Pixels.Length; i++)
            {
                if ((a.Pixels[i].A == 0) == (b.Pixels[i].A == 0)) sameShape++;
                if (!a.Pixels[i].Equals(b.Pixels[i])) differentColor++;
            }
            Assert.That(sameShape, Is.EqualTo(a.Pixels.Length));
            Assert.That(differentColor, Is.GreaterThan(20));
        }

        [Test]
        public void ArenaPaints_EveryTier()
        {
            for (int t = 0; t < 4; t++)
            {
                var l = PixelArenaPainter.Paint(t, 3);
                Assert.That(l.Width, Is.EqualTo(Balance.PixelRefWidth + 2 * Balance.PixelArenaMarginX));
                Assert.That(l.Background.CountOpaque(), Is.EqualTo(l.Width * l.Height), "background fills the frame");
                Assert.That(l.RingBack.CountOpaque(), Is.GreaterThan(10000));
                Assert.That(l.RingFront.CountOpaque(), Is.GreaterThan(300));
                Assert.That(l.Crowd.Length, Is.EqualTo(2));
            }
        }

        [Test]
        public void DisplayPoseName_FollowsSnapKeys()
        {
            var db = AnimationDatabase.Default();
            var core = new PoseAnimatorCore(db.For(Archetype.Powerhouse));
            Assert.That(core.DisplayPoseName, Is.EqualTo(PoseNames.Idle));
            var punch = db.Moves.Move("Punch");
            core.Play(punch);
            core.Advance();
            Assert.That(core.DisplayPoseName, Is.EqualTo(PoseNames.Windup));
            for (int i = 1; i < punch.HitFrame; i++) core.Advance();
            Assert.That(core.DisplayPoseName, Is.EqualTo(PoseNames.Strike), "contact pose on the hit frame");
            for (int i = 0; i < punch.TotalFrames; i++) core.Advance();
            Assert.That(core.DisplayPoseName, Is.EqualTo(PoseNames.Idle));
        }

        [Test]
        public void DisplayPoseName_SwitchesHalfwayThroughASmoothBlend()
        {
            var core = new PoseAnimatorCore(AnimationDatabase.Default().For(Archetype.Technician));
            core.BlendTo(PoseNames.Down, 10, EaseType.Linear);
            for (int i = 0; i < 4; i++) core.Advance();
            Assert.That(core.DisplayPoseName, Is.EqualTo(PoseNames.Idle));
            for (int i = 0; i < 2; i++) core.Advance();
            Assert.That(core.DisplayPoseName, Is.EqualTo(PoseNames.Down));
        }

        // ------------------------------------------------------------------ entrances

        [Test]
        public void Entrance_OpponentFirst_ThenPlayer_ThenBell([Values(0, 1)] int playerTeam)
        {
            var tl = EntranceTimeline.Build(playerTeam, false);
            int opp = 1 - playerTeam;
            Assert.That(tl.Order, Is.EqualTo(new[] { opp, playerTeam }));
            Assert.That(tl.TeamStart[opp], Is.EqualTo(0));
            Assert.That(tl.TeamStart[playerTeam], Is.EqualTo(tl.EndOf(opp, 0) + Balance.EntranceGapFrames));
            Assert.That(tl.BellFrame, Is.EqualTo(tl.EndOf(playerTeam, 0)));
            Assert.That(tl.TotalFrames, Is.EqualTo(tl.BellFrame + Balance.EntranceBellFrames));
        }

        [Test]
        public void Entrance_SinglesDuration_IsTheSumOfItsSteps()
        {
            var tl = EntranceTimeline.Build(0, false);
            int walk = EntranceTimeline.WalkFrames(EntranceTimeline.AisleLength, Balance.EntranceWalkPxPerFrame);
            int Ring(int team) => EntranceTimeline.WalkFrames(System.Math.Abs(EntranceTimeline.FinalX(team, 0) - Balance.PixelInsideStepX), Balance.EntranceRingWalkPxPerFrame);
            int Each(int team) => Balance.EntranceCurtainFrames + walk + Balance.EntranceClimbFrames + Ring(team) + Balance.EntranceCornerPoseFrames;
            Assert.That(tl.TotalFrames, Is.EqualTo(Each(1) + Balance.EntranceGapFrames + Each(0) + Balance.EntranceBellFrames));
            Assert.That(tl.Segments.Count, Is.EqualTo(10));
            // Sanity: a full singles entrance is 10-30 s at 1x (2x default speed halves it), and skippable.
            Assert.That(tl.TotalFrames / 60f, Is.InRange(10f, 30f));
        }

        [Test]
        public void Entrance_TagPartnersEnterTogether_PartnerEndsOnTheApron()
        {
            var tl = EntranceTimeline.Build(0, true);
            Assert.That(tl.Segments.Count, Is.EqualTo(20));
            for (int team = 0; team < 2; team++)
            {
                var lead = tl.Segments.First(s => s.Team == team && s.Member == 0);
                var partner = tl.Segments.First(s => s.Team == team && s.Member == 1);
                Assert.That(partner.Start - lead.Start, Is.EqualTo(Balance.EntrancePartnerLagFrames));
                var end = tl.Sample(tl.TotalFrames, team, 1);
                Assert.That(end.Sx, Is.EqualTo(EntranceTimeline.FinalX(team, 1)).Within(0.5f));
            }
            Assert.That(tl.TeamStart[0], Is.GreaterThan(System.Math.Max(tl.EndOf(1, 0), tl.EndOf(1, 1)) - 1), "player team starts after BOTH opponents finished");
        }

        [Test]
        public void EntranceSamples_StartAtTheCurtain_EndInTheCorner_UseRealSprites()
        {
            var tl = EntranceTimeline.Build(0, true);
            for (int team = 0; team < 2; team++)
            {
                Assert.That(tl.Sample(tl.TeamStart[team] - 1, team, 0).Visible, Is.False, "hidden before its entrance");
                var first = tl.Sample(tl.TeamStart[team], team, 0);
                Assert.That(first.Visible, Is.True);
                Assert.That(first.Sx, Is.EqualTo(Balance.PixelCurtainX));
                var last = tl.Sample(tl.TotalFrames, team, 0);
                Assert.That(last.Done, Is.True);
                Assert.That(last.Sx, Is.EqualTo(EntranceTimeline.FinalX(team, 0)));
                Assert.That(last.Sy, Is.EqualTo(Balance.PixelFeetY));
                Assert.That(last.Facing, Is.EqualTo(EntranceTimeline.CenterFacing(team)));
            }
            for (int f = 0; f <= tl.TotalFrames; f += 3)
                for (int team = 0; team < 2; team++)
                    for (int m = 0; m < 2; m++)
                    {
                        var s = tl.Sample(f, team, m);
                        Assert.That(PixelPoseMap.SpriteNames, Does.Contain(s.Sprite), $"frame {f} team {team}.{m}");
                        Assert.That(s.Sx, Is.EqualTo(System.Math.Round(s.Sx)), "whole pixels");
                    }
        }
    }
}
