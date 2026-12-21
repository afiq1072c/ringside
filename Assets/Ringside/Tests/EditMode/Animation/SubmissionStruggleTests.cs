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
    }
}
