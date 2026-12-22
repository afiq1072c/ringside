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
        public void Blood_OnABakedSprite_FollowsTheAtlasHead_NotTheSkeleton()
        {
            // A 40x40 baked frame of solid skin whose only head pixels sit in the bottom-right corner.
            const string manifest = @"{ ""atlases"": { ""short"": ""s"", ""long"": ""s"" },
              ""frames"": { ""a.0"": [0, 0, 40, 40, 20, 39] }, ""sprites"": { ""down"": [ {""frame"": ""a.0"", ""hold"": 0} ] } }";
            var atlas = new PixelMotionAtlas { Width = 40, Height = 40, Rgba = new byte[40 * 40 * 4] };
            for (int y = 0; y < 40; y++)
                for (int x = 0; x < 40; x++)
                {
                    int o = (y * 40 + x) * 4;
                    atlas.Rgba[o] = 2; atlas.Rgba[o + 3] = 255;
                    if (x >= 28 && y >= 28) atlas.Rgba[o + 1] = PixelMotionLibrary.FlagHead;
                }
            try
            {
                PixelMotionLibrary.Active = PixelMotionLibrary.Load(manifest, _ => atlas);
                var src = PixelMotionLibrary.Active.Paint(Look, PoseNames.Down);
                var b = PixelHardcorePainter.Bloodied(src, PoseNames.Down, 2, Look);
                int changed = 0;
                for (int i = 0; i < src.Pixels.Length; i++)
                    if (!b.Pixels[i].Equals(src.Pixels[i]))
                    {
                        changed++;
                        Assert.That(i % 40 >= 28 && i / 40 >= 28, Is.True, "blood off the head at " + i % 40 + "," + i / 40);
                    }
                Assert.That(changed, Is.GreaterThan(5));
            }
            finally { PixelMotionLibrary.Active = null; }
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
