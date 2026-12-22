using NUnit.Framework;
using Ringside.Animation;
using Ringside.Animation.Pixel;

namespace Ringside.Tests.Animation
{
    public class HardcoreArtTests
    {
        static readonly PixelLook Look = new PixelLook { Trunks = Rgba.Hex(0x2961E6), Boots = Rgba.Hex(0xF2F2F2), Hair = Rgba.Hex(0x3B2412) };

        [Test]
        public void Blood_GrowsWithTheLevel_AndNeverPaintsOutsideTheBody()
        {
            foreach (var sprite in new[] { PoseNames.Idle, PoseNames.Down, PoseNames.HitReact })
            {
                var src = PixelWrestlerPainter.Paint(Look, sprite);
                Assert.That(PixelHardcorePainter.Bloodied(src, sprite, 0), Is.SameAs(src));
                int last = 0;
                for (int level = 1; level <= PixelHardcorePainter.MaxBlood; level++)
                {
                    var b = PixelHardcorePainter.Bloodied(src, sprite, level);
                    int changed = 0;
                    for (int i = 0; i < src.Pixels.Length; i++)
                    {
                        Assert.That(b.Pixels[i].A, Is.EqualTo(src.Pixels[i].A), sprite);
                        if (!b.Pixels[i].Equals(src.Pixels[i])) changed++;
                    }
                    Assert.That(changed, Is.GreaterThan(last), sprite + " level " + level);
                    last = changed;
                }
            }
        }

        [Test]
        public void TheChairShot_HoldsTheChair_AndAWreckedSellExists()
        {
            var lib = new MoveLibrary();
            ExtraMoves.AddMissing(lib);
            Assert.That(lib.Move(ExtraMoves.ChairShot).Sell, Is.EqualTo(SellNames.Heavy));
            Assert.That(lib.Sell(ExtraMoves.SellWrecked), Is.Not.Null);
            foreach (var pose in new[] { PixelPosesExtra.ChairWindup, PixelPosesExtra.ChairSwing })
                Assert.That(PixelHardcorePainter.ChairInHands(pose, out _, out _).CountOpaque(), Is.GreaterThan(10), pose);
            Assert.That(PixelHardcorePainter.ChairInHands(PoseNames.Idle, out _, out _), Is.Null);
        }

        [Test]
        public void Weapons_AndStains_PaintSomething()
        {
            var all = new[]
            {
                PixelHardcorePainter.ChairOpen(), PixelHardcorePainter.ChairFolded(), PixelHardcorePainter.ChairFolded(true),
                PixelHardcorePainter.Table(), PixelHardcorePainter.TableBroken(), PixelHardcorePainter.Stain(0), PixelHardcorePainter.Stain(2),
            };
            foreach (var c in all) Assert.That(c.CountOpaque(), Is.GreaterThan(10));
        }
    }
}
