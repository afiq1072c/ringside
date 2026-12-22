using System;
using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Tests.Animation
{
    public class LargeCutsceneTests
    {
        [Test]
        public void LargeBackdropsAndRings_AreFullScreenAndOpaque()
        {
            var all = new List<PixelCanvas> { PixelLargeScenery.Corridor() };
            foreach (CutsceneSet set in Enum.GetValues(typeof(CutsceneSet))) all.Add(PixelLargeScenery.Backdrop(set));
            for (int tier = 0; tier <= 3; tier++) all.Add(PixelArenaPainter.CloseRing(tier));
            all.Add(PixelArenaPainter.CloseRing(1, ArenaVenue.Dojo));
            all.Add(PixelArenaPainter.CloseRing(1, ArenaVenue.Overseas));
            var seen = new HashSet<string>();
            foreach (var c in all)
            {
                Assert.That(c.Width, Is.EqualTo(480));
                Assert.That(c.Height, Is.EqualTo(270));
                Assert.That(c.CountOpaque(), Is.EqualTo(480 * 270));
                var key = new System.Text.StringBuilder();
                for (int i = 0; i < c.Pixels.Length; i += 977) key.Append(c.Pixels[i].R).Append(',').Append(c.Pixels[i].G).Append(';');
                Assert.That(seen.Add(key.ToString()), Is.True, "two backdrops look the same");
            }
        }

        [Test]
        public void LargeProps_Paint()
        {
            foreach (var p in new[] { PixelLargeScenery.Bench(), PixelLargeScenery.Bag(), PixelLargeScenery.Belt() })
                Assert.That(p.CountOpaque(), Is.GreaterThan(500));
        }

        [Test]
        public void WithoutTheLargeFrames_PaintReturnsNull()
        {
            var was = PixelLargePainter.Library;
            try { PixelLargePainter.Library = null; Assert.That(PixelLargePainter.Paint(new PixelLook(), "idle"), Is.Null); }
            finally { PixelLargePainter.Library = was; }
        }

        [Test]
        public void DrawnHeads_DifferByExpressionAndView()
        {
            var look = new PixelLook();
            var seen = new HashSet<string>();
            foreach (var face in new[] { PixelFace.Neutral, PixelFace.Angry, PixelFace.Hurt, PixelFace.Happy })
                foreach (var front in new[] { false, true })
                {
                    var art = PixelLargeHeads.Draw(look, face, front, false);
                    var key = new System.Text.StringBuilder().Append(art.GetLength(0)).Append('x');
                    foreach (var c in art) key.Append(c.R).Append(c.A);
                    Assert.That(seen.Add(key.ToString()), Is.True, face + (front ? " front" : " side"));
                }
        }

        [Test]
        public void PosesPickAnExpression()
        {
            Assert.That(PixelLargePainter.FaceFor("hit-react"), Is.EqualTo(PixelFace.Hurt));
            Assert.That(PixelLargePainter.FaceFor("act-stare"), Is.EqualTo(PixelFace.Angry));
            Assert.That(PixelLargePainter.FaceFor("celebrate-b"), Is.EqualTo(PixelFace.Happy));
            Assert.That(PixelLargePainter.FaceFor("idle.down"), Is.EqualTo(PixelFace.Neutral));
        }

        [Test]
        public void PoseAliases_ResolveToDrawnNames()
        {
            var was = PixelLargePainter.Library;
            try
            {
                PixelLargePainter.Library = null; // name mapping only
                var me = new PixelLook();
                var referee = new PixelLook { Referee = true };
                Assert.That(PixelLargePainter.Resolve(me, "punch"), Is.EqualTo("strike"));
                Assert.That(PixelLargePainter.Resolve(me, "walk", 10), Is.EqualTo("walk-b"));
                Assert.That(PixelLargePainter.Resolve(me, "kneel"), Is.EqualTo("act-kneel"));
                Assert.That(PixelLargePainter.Resolve(referee, "kneel"), Is.EqualTo("ref-kneel"));
                Assert.That(PixelLargePainter.Resolve(referee, "idle"), Is.EqualTo("ref-idle"));
                Assert.That(PixelLargePainter.Resolve(me, "ref-count-3"), Is.EqualTo("ref-kneel"));
            }
            finally { PixelLargePainter.Library = was; }
        }
    }
}
