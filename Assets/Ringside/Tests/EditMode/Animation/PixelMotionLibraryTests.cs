using NUnit.Framework;
using Ringside.Animation;
using Ringside.Animation.Pixel;

namespace Ringside.Tests.Animation
{
    /// <summary>Baked (Blender) frames: manifest parsing, sub-frames, locked pairs, palette swap, procedural fallback.</summary>
    public class PixelMotionLibraryTests
    {
        const string Manifest = @"{ ""atlases"": { ""short"": ""s"", ""long"": ""l"" },
          ""frames"": { ""a.0"": [0, 0, 2, 2, 1, 1], ""a.1"": [2, 0, 2, 2, 1, 1], ""p.0"": [0, 2, 2, 2, 1, 1], ""p.0@d"": [2, 2, 2, 2, 0, 1] },
          ""sprites"": { ""get-up"": [ {""frame"": ""a.0"", ""hold"": 3}, {""frame"": ""a.1"", ""hold"": 0} ], ""lockup"": [ {""frame"": ""p.0"", ""hold"": 0} ] },
          ""pairs"": { ""p.0"": { ""def"": ""p.0@d"", ""dx"": 14, ""faces"": true, ""carried"": false } } }";

        static PixelMotionAtlas Atlas()
        {
            var a = new PixelMotionAtlas { Width = 4, Height = 4, Rgba = new byte[64] };
            for (int i = 0; i < 16; i++) { a.Rgba[i * 4] = 2; a.Rgba[i * 4 + 3] = 255; } // skin everywhere
            a.Rgba[0 * 4] = 9; a.Rgba[0 * 4 + 1] = PixelMotionLibrary.FlagHead;               // one hair pixel on the head
            return a;
        }

        [TearDown] public void Reset() => PixelMotionLibrary.Active = null;

        [Test]
        public void BakedFrames_StepSubFrames_LockPairs_AndPaletteSwap()
        {
            var lib = PixelMotionLibrary.Load(Manifest, n => n == "s" ? Atlas() : null);
            Assert.That(lib, Is.Not.Null);
            Assert.That(lib.Animate(PoseNames.GetUp, 0), Is.EqualTo("get-up"));
            Assert.That(lib.Animate(PoseNames.GetUp, 3), Is.EqualTo("get-up~1"), "next sub-frame after its hold");
            Assert.That(lib.Animate(PoseNames.Lockup, 50), Is.Null, "single frames have no sub-frames");
            Assert.That(lib.TryGetPair(PoseNames.Lockup, out var pair) && pair.Dx == 14 && pair.FacesAttacker && pair.DefenderInFront, Is.True);
            Assert.That(pair.Defender, Is.EqualTo("lockup@d"));

            var look = new PixelLook { Head = PixelHead.Bald };
            var c = lib.Paint(look, "get-up");
            var pal = PixelWrestlerPainter.Palette(look);
            Assert.That(c.Width == 2 && c.OriginX == 1 && c.OriginY == 1, Is.True);
            Assert.That(c.Pixels[0], Is.EqualTo(pal[2]), "bald: baked head hair becomes skin");
            Assert.That(lib.Paint(new PixelLook(), "get-up").Pixels[0], Is.EqualTo(PixelWrestlerPainter.Palette(new PixelLook())[9]));

            PixelMotionLibrary.Active = lib;
            Assert.That(PixelPoseMap.SpriteFor("get-up~1"), Is.EqualTo("get-up~1"));
            Assert.That(PixelWrestlerPainter.PaintAll(new PixelLook()).ContainsKey("lockup@d"), Is.True);
            Assert.That(PixelGrapplePairs.TryGet(PoseNames.Lockup, out var p2) && p2.Defender == "lockup@d", Is.True);
            PixelMotionLibrary.Active = null;
            Assert.That(PixelGrapplePairs.TryGet(PoseNames.Lockup, out var p3) && p3.Defender == PoseNames.Lockup, Is.True, "procedural again when off");
        }

        [Test]
        public void MissingOrBrokenAssets_FallBackToTheProceduralPainter()
        {
            Assert.That(PixelMotionLibrary.Load(Manifest, n => null), Is.Null, "no atlas");
            Assert.That(PixelMotionLibrary.Load("{ not json", n => Atlas()), Is.Null);
            Assert.That(PixelMotionLibrary.Load(null, n => Atlas()), Is.Null);
        }
    }
}
