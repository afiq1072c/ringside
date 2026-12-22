using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Tests.Animation
{
    /// <summary>The video screen on the pre-match screen: every signature animation plays, lands and stays in the picture.</summary>
    public class SignatureReelTests
    {
        static readonly string[] Anims =
        {
            SignatureMoves.AnimSlam, SignatureMoves.AnimPowerbomb, SignatureMoves.AnimSpinebuster, SignatureMoves.AnimSuplex, SignatureMoves.AnimSubmission, SignatureMoves.AnimSpringboard,
            SignatureMoves.AnimMoonsault, SignatureMoves.AnimCrossbody, SignatureMoves.AnimDropkick, SignatureMoves.AnimLariat, SignatureMoves.AnimSuperkick, SignatureMoves.AnimElbow,
        };
        static readonly AnimationDatabase Db = AnimationDatabase.Default();
        static readonly PixelArenaLayers Arena = PixelArenaPainter.Paint(1, 7);

        static SignatureShot Shot(string anim, bool right) => new SignatureShot
        { Attacker = new PixelLook { Archetype = Archetype.Powerhouse }, Defender = new PixelLook { Archetype = Archetype.HighFlyer }, Sequence = anim, Wrestler = "A", MoveName = "B", Right = right };

        [Test]
        public void EverySignatureLandsAndTheAttackerStaysInThePicture([ValueSource(nameof(Anims))] string anim, [Values] bool right)
        {
            var clip = new SignatureClip(Shot(anim, right), Db);
            int landedInView = 0;
            while (!clip.Done)
            {
                clip.Step();
                Assert.That(clip.AttackerX - clip.CameraX, Is.InRange(0f, clip.ViewWidth), anim + " frame " + clip.Frame);
                if (clip.Frame == clip.ImpactFrame && clip.DefenderX > clip.CameraX && clip.DefenderX < clip.CameraX + clip.ViewWidth) landedInView++;
            }
            Assert.AreEqual(1, landedInView, "the move lands once, on a man in the picture");
            Assert.Less(clip.Frame, 420, "short enough to watch before the bell");
        }

        [Test]
        public void ThePictureIsFullAndMoves()
        {
            foreach (var anim in new[] { SignatureMoves.AnimSlam, SignatureMoves.AnimMoonsault })
            {
                var clip = new SignatureClip(Shot(anim, false), Db);
                var a = new PixelCanvas(SignatureClip.Width, SignatureClip.Height); var b = new PixelCanvas(SignatureClip.Width, SignatureClip.Height);
                clip.Render(a, Arena);
                while (clip.ImpactFrame < 0) clip.Step();
                clip.Render(b, Arena);
                Assert.AreEqual(b.Width * b.Height, b.CountOpaque());
                CollectionAssert.AreNotEqual(a.Pixels, b.Pixels);
            }
        }

        static MatchConfig Tag()
        {
            WrestlerSnapshot W(string n, string signature) { var w = WrestlerSnapshot.Uniform(n, 50); w.SignatureName = signature; return w; }
            return new MatchConfig { TeamA = { W("A1", "Big Slam"), W("A2", "Moon Lariat") }, TeamB = { W("B1", "B Superkick"), W("B2", "B Suplex") } };
        }

        [Test]
        public void TheReelTakesTheWrestlersInTurnAndStartsAgain()
        {
            var looks = new List<PixelLook> { new PixelLook(), new PixelLook() };
            var reel = new SignatureReel(SignatureReel.ShotsFor(Tag(), looks, looks), Db, Stakes.Standard, MatchStipulation.Standard);
            Assert.IsNull(reel.Shot, "the card comes first");
            var seen = new List<string>();
            for (int f = 0; f < 4000 && seen.Count < 5; f++)
            {
                int before = reel.Current;
                reel.Step();
                if (reel.Current != before) seen.Add(reel.Shot.Wrestler + " " + reel.Shot.MoveName + " " + reel.Shot.Sequence);
            }
            CollectionAssert.AreEqual(new[] { "A1 Big Slam Slam", "B1 B Superkick Superkick", "A2 Moon Lariat Lariat", "B2 B Suplex Suplex", "A1 Big Slam Slam" }, seen);
        }

        [Test]
        public void StillsShowTheMoveLanding()
        {
            var looks = new List<PixelLook> { new PixelLook(), new PixelLook() };
            var reel = new SignatureReel(SignatureReel.ShotsFor(Tag(), looks, looks), Db, Stakes.Standard, MatchStipulation.Standard);
            reel.NextStill();
            Assert.AreEqual("A1", reel.Shot.Wrestler);
            Assert.GreaterOrEqual(reel.Clip.ImpactFrame, 0);
            Assert.IsFalse(reel.Clip.Done);
        }

        [Test]
        public void TheCardNeedsNoArena()
        {
            foreach (var s in new[] { Stakes.Standard, Stakes.Title })
                foreach (MatchStipulation r in System.Enum.GetValues(typeof(MatchStipulation)))
                {
                    var looks = new List<PixelLook> { new PixelLook(), new PixelLook() };
                    var c = new PixelCanvas(SignatureReel.Width, SignatureReel.Height);
                    new SignatureReel(SignatureReel.ShotsFor(Tag(), looks, looks), Db, s, r).Render(c, () => throw new System.InvalidOperationException("painted the arena for a card"));
                    Assert.AreEqual(c.Width * c.Height, c.CountOpaque());
                }
        }
    }
}
