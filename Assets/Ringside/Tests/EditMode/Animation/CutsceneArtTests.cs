using NUnit.Framework;
using Ringside.Animation.Pixel;

namespace Ringside.Tests.Animation
{
    public class CutsceneArtTests
    {
        [Test]
        public void EveryBackdrop_IsFullScreen_Opaque_AndDifferent()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (CutsceneSet set in System.Enum.GetValues(typeof(CutsceneSet)))
            {
                var c = PixelCutsceneArt.Backdrop(set);
                Assert.That(c.Width, Is.EqualTo(480));
                Assert.That(c.Height, Is.EqualTo(270));
                Assert.That(c.CountOpaque(), Is.EqualTo(480 * 270), set.ToString());
                var key = new System.Text.StringBuilder();
                for (int i = 0; i < c.Pixels.Length; i += 977) key.Append(c.Pixels[i].R).Append(',').Append(c.Pixels[i].G).Append(';');
                Assert.That(seen.Add(key.ToString()), Is.True, set + " looks like another set");
            }
        }

        [Test]
        public void Props_Paint_AndTheTopPointIsTheHighestPixel()
        {
            foreach (var p in new[] { PixelCutsceneArt.Bench(), PixelCutsceneArt.Bag(), PixelCutsceneArt.Belt() })
                Assert.That(p.CountOpaque(), Is.GreaterThan(50));
            var c = new PixelCanvas(8, 8);
            c.Set(5, 2, Rgba.White); c.Set(1, 6, Rgba.White);
            PixelCutsceneArt.TopPoint(c, out int x, out int y);
            Assert.That(x, Is.EqualTo(5));
            Assert.That(y, Is.EqualTo(2));
        }
    }
}
