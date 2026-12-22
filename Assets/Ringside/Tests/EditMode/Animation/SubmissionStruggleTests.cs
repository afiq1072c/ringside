using System.Linq;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Animation.Pixel;

namespace Ringside.Tests
{
    public class SubmissionStruggleTests
    {
        static readonly string[] Holds = { "Armbar", "Boston Crab", "Sharpshooter", "Sleeper", "Crossface" };

        [Test]
        public void EveryStruggleFrame_HasASprite_AndPairsTheDefendersMatchingFrame()
        {
            foreach (var h in PixelPosesExtra.HoldBases)
                foreach (var suffix in PixelPosesExtra.HoldSuffixes)
                {
                    Assert.That(PixelPoses.Has(h + suffix), Is.True, h + suffix);
                    Assert.That(PixelGrapplePairs.TryGet(h + suffix, out var p), Is.True, h + suffix);
                    Assert.That(p.Defender, Does.EndWith(suffix));
                    Assert.That(PixelPoses.Has(p.Defender), Is.True, p.Defender);
                }
        }

        [Test]
        public void AHeldFinish_ReachesFadesAndTaps_OverExactlyTheAskedLength()
        {
            var lib = new MoveLibrary();
            ExtraMoves.AddMissing(lib);
            foreach (var name in Holds)
                foreach (int frames in new[] { 84, 150 })
                {
                    var keys = ExtraMoves.Held(lib.Move(name), frames).Keys;
                    int hit = keys.FindIndex(k => k.IsHit);
                    var held = keys.Skip(hit + 1).ToList();
                    Assert.That(held.Sum(k => k.Frames), Is.EqualTo(frames), name);
                    foreach (var suffix in PixelPosesExtra.HoldSuffixes)
                        Assert.That(held.Any(k => k.PoseName.EndsWith(suffix)), Is.True, name + " " + suffix);
                    Assert.That(held.Last().PoseName, Does.Contain(PixelPosesExtra.TapSuffix), name + " ends on the tap");
                }
        }

        [Test]
        public void TheStruggle_NeverRunsPastItsFrames_SoTheTapShowsInTime()
        {
            var lib = new MoveLibrary();
            ExtraMoves.AddMissing(lib);
            foreach (var name in Holds)
                foreach (int frames in new[] { 84, 150, 151 })
                    foreach (bool release in new[] { true, false })
                    {
                        var hold = lib.Move(name);
                        var keys = ExtraMoves.StruggleHold(hold, frames, release).Keys;
                        var held = keys.Skip(keys.FindIndex(k => k.IsHit) + 1).ToList();
                        int beat = (int)System.Math.Round(Ringside.Balance.SubmissionTapBeatSeconds * Ringside.Balance.AnimFramesPerSecond);
                        // release: get-off keys (6 + 1); tap: the tap beat
                        Assert.That(held.Sum(k => k.Frames), Is.EqualTo(frames + (release ? 7 : beat)), name);
                    }
        }

        [Test]
        public void ANearEscape_ReachesForTheRopes_IsDraggedBack_ThenFades()
        {
            var lib = new MoveLibrary();
            ExtraMoves.AddMissing(lib);
            int frames = (int)(Ringside.Balance.SubmissionHoldMainEventSeconds * Ringside.Balance.AnimFramesPerSecond);
            foreach (var name in Holds)
            {
                var keys = ExtraMoves.StruggleHold(lib.Move(name), frames, release: false, nearEscape: true).Keys;
                var held = keys.Skip(keys.FindIndex(k => k.IsHit) + 1).ToList();
                int At(float part) { int f = (int)(part * frames), i = 0; while (f >= held[i].Frames) f -= held[i++].Frames; return i; }
                string mid = held[At((Ringside.Balance.SubmissionRopesAt + Ringside.Balance.SubmissionDraggedFrom) / 2f)].PoseName;
                Assert.That(mid, Does.EndWith(PixelPosesExtra.ReachSuffix), name + " at the ropes");
                Assert.That(held.Skip(At(Ringside.Balance.SubmissionDraggedBy)).Any(k => k.PoseName.EndsWith(PixelPosesExtra.ReachSuffix)), Is.False, name + " reaches once");
                Assert.That(held.Skip(At(0.8f)).Any(k => k.PoseName.EndsWith(PixelPosesExtra.FadeSuffix)), Is.True, name + " fades");
            }
        }

        [Test]
        public void ATitleSubmission_LastsSevenToNineSeconds()
        {
            double units = Ringside.Balance.SubmissionLeadSeconds + Ringside.Balance.SubmissionHoldMainEventSeconds + Ringside.Balance.SubmissionTapBeatSeconds;
            Assert.That(units / Ringside.Balance.PlayRate1x, Is.InRange(7.0, 9.0));
        }

        [TestCase("Ankle Lock", "Sharpshooter")]
        [TestCase("Cross Armbreaker", "Armbar")]
        [TestCase("Boston Crab", "Boston Crab")]
        [TestCase("Crossface", "Crossface")]
        [TestCase("Atlas Driver", null)]
        public void AHold_IsShownAsWhatItsNameSays(string finisher, string hold) => Assert.That(ExtraMoves.HoldNamed(finisher), Is.EqualTo(hold));
    }
}
