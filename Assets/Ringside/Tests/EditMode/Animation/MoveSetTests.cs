using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Tests.Animation
{
    /// <summary>The extra move set: own sequences for every sim move, signatures, variants, set-ups, facing views, ropes.</summary>
    public class MoveSetTests
    {
        static AnimationDatabase Db => AnimationDatabase.Default();

        static IEnumerable<MoveDef> SimMoves => MoveCatalog.Everything.Concat(OutsideCatalog.All);

        [Test]
        public void EverySimMove_HasItsOwnSequence_NotAFallback()
        {
            var db = Db;
            foreach (var def in SimMoves)
            {
                Assert.That(db.Moves.HasMove(def.Name), Is.True, def.Name);
                Assert.That(db.Moves.Move(def.Name).Name, Is.EqualTo(def.Name), def.Name);
                Assert.That(db.Moves.Move(def.Name).HitFrame, Is.EqualTo(def.HitFrame), def.Name + " hit frame");
            }
        }

        [Test]
        public void SignatureAnimations_AllHaveSequences()
        {
            var db = Db;
            foreach (var n in new[] { SignatureMoves.AnimSlam, SignatureMoves.AnimPowerbomb, SignatureMoves.AnimSpinebuster, SignatureMoves.AnimSuplex,
                         SignatureMoves.AnimSubmission, SignatureMoves.AnimSpringboard, SignatureMoves.AnimMoonsault, SignatureMoves.AnimCrossbody,
                         SignatureMoves.AnimDropkick, SignatureMoves.AnimLariat, SignatureMoves.AnimSuperkick, SignatureMoves.AnimElbow })
                Assert.That(db.Moves.HasMove(n), Is.True, n);
            // A flying signature is self-contained: it climbs or springs before it flies.
            Assert.That(ExtraMoves.SetupFor(SignatureMoves.AnimMoonsault), Is.EqualTo(MoveSetup.TopRope));
            Assert.That(ExtraMoves.SetupFor(SignatureMoves.AnimCrossbody), Is.EqualTo(MoveSetup.TopRope));
            Assert.That(ExtraMoves.SetupFor(SignatureMoves.AnimSpringboard), Is.EqualTo(MoveSetup.Springboard));
            Assert.That(ExtraMoves.SetupFor(SignatureMoves.AnimElbow), Is.EqualTo(MoveSetup.Grounded));
        }

        [Test]
        public void ExtraSequences_HaveSpritesAHitAndKnownSells()
        {
            var db = Db;
            foreach (var name in ExtraMoves.Names)
            {
                var m = db.Moves.Move(name);
                Assert.That(m.HasHit, Is.True, name);
                Assert.That(m.Keys.Count(k => k.IsHit), Is.EqualTo(1), name + " lands once");
                Assert.That(m.Sell == SellNames.None || db.Moves.Sell(m.Sell) != null, Is.True, name + " sell " + m.Sell);
                foreach (var k in m.Keys)
                    Assert.That(PixelPoses.Has(k.PoseName) && PixelPoseMap.SpriteFor(k.PoseName) == k.PoseName, Is.True, name + "/" + k.PoseName);
            }
        }

        [Test]
        public void Variants_ResolveToSequences_AndPickDeterministically()
        {
            var db = Db;
            foreach (var v in Balance.PixelMoveVariants)
            {
                Assert.That(MoveCatalog.ByName(v.Sim), Is.Not.Null, v.Sim);
                Assert.That(db.Moves.HasMove(v.Seq), Is.True, v.Seq);
            }
            foreach (Archetype a in System.Enum.GetValues(typeof(Archetype)))
                foreach (var sim in new[] { "Punch", "Kick", "Clothesline", "Grapple", "Slam", "Dropkick", "Taunt" })
                {
                    var seen = new HashSet<string>();
                    for (int t = 0; t < 400; t++)
                    {
                        string p = MoveVariants.Pick(sim, a, t, t % 4);
                        Assert.That(p, Is.EqualTo(MoveVariants.Pick(sim, a, t, t % 4)), "same tick, same pick");
                        Assert.That(MoveVariants.Options(sim), Does.Contain(p));
                        seen.Add(p);
                    }
                    Assert.That(seen.Count, Is.GreaterThanOrEqualTo(4), a + " " + sim + " shows variety");
                    Assert.That(seen, Does.Contain(sim), "the move itself still shows");
                }
            Assert.That(MoveVariants.Pick("Plancha", Archetype.HighFlyer, 3, 0), Is.EqualTo("Plancha"), "no variants: the move itself");
        }

        [Test]
        public void FinisherNames_PickTheirAnimation_OrNone()
        {
            Assert.That(MoveVariants.FinisherAnim("Titan Powerbomb"), Is.EqualTo(SignatureMoves.AnimPowerbomb));
            Assert.That(MoveVariants.FinisherAnim("Arata Crossface"), Is.EqualTo(SignatureMoves.AnimSubmission));
            Assert.That(MoveVariants.FinisherAnim("The Reckoning"), Is.Null);
        }

        [Test]
        public void GrapplePairs_PointAtRealSprites()
        {
            foreach (var s in PixelGrapplePairs.AttackerSprites)
            {
                Assert.That(PixelPoses.Has(s), Is.True, s);
                Assert.That(PixelGrapplePairs.TryGet(s, out var p) || PixelMotionLibrary.Active != null, Is.True, s);
                if (PixelGrapplePairs.TryGet(s, out p)) Assert.That(PixelPoses.Has(p.Defender), Is.True, s + " -> " + p.Defender);
            }
            foreach (var n in new[] { "Powerbomb", "German Suplex", "Boston Crab", "Armbar", "Piledriver", "Sleeper" })
                Assert.That(PixelGrapplePairs.IsGrappleMove(Db.Moves.Move(n)), Is.True, n + " locks the defender");
        }

        [Test]
        public void IrishWhip_TheRunBackArrivesOnTheContactFrame()
        {
            var db = Db;
            var seq = db.Moves.Move("Whip Clothesline");
            float ax = 220, ay = Balance.PixelFeetY, dx = 250;
            var plan = MoveChoreo.Plan(MoveSetup.IrishWhip, seq, ax, ay, dx, ay, true, false);
            int contact = MoveChoreo.ContactFrame(seq);
            Assert.That(plan.DefSetup.TotalFrames, Is.EqualTo(plan.ExchangeAt + contact), "arrives as the clothesline lands");
            // He reaches the ropes (they flex) and comes back to the attacker.
            bool rebound = false;
            for (int f = 0; f < plan.DefSetup.TotalFrames; f++)
            {
                var s = plan.DefSetup.Sample(f);
                if (s.Rope != null && s.Sprite == PixelPosesExtra.Rebound) rebound = true;
            }
            Assert.That(rebound, Is.True);
            var end = plan.DefSetup.Sample(plan.DefSetup.TotalFrames);
            Assert.That(end.Done, Is.True);
            Assert.That(end.X - ax, Is.InRange(8, 40), "meets the attacker");
            Assert.That(end.Face, Is.EqualTo(-1), "running back toward him");
        }

        [Test]
        public void TopRope_ClimbsStaysUpThenLandsOnTheHitFrame()
        {
            var seq = Db.Moves.Move("Diving Elbow Drop");
            var plan = MoveChoreo.Plan(MoveSetup.TopRope, seq, 200, Balance.PixelFeetY, 240, Balance.PixelFeetY, true, ExtraMoves.TargetDown("Diving Elbow Drop"));
            Assert.That(plan.DefPose, Is.EqualTo(PoseNames.Down));
            // On top of the turnbuckle (lifted, ropes held) right up to the exchange.
            var top = plan.AtkSetup.Sample(plan.ExchangeAt);
            Assert.That(top.Done, Is.False);
            Assert.That(top.Lift, Is.EqualTo(Balance.PixelPerchLiftPx));
            // The flight: still up through the perch keys, on the mat on the hit frame, beside the victim.
            int perch = MoveChoreo.PerchFrames(seq);
            Assert.That(plan.AtkDuring.Sample(perch - 1).Lift, Is.EqualTo(Balance.PixelPerchLiftPx));
            var land = plan.AtkDuring.Sample(seq.HitFrame - 1);
            Assert.That(land.Lift, Is.EqualTo(0));
            var victim = plan.DefSetup.Sample(plan.DefSetup.TotalFrames);
            Assert.That(System.Math.Abs(land.X - victim.X), Is.LessThan(16));
            Assert.That(land.Y, Is.EqualTo(victim.Y));
        }

        [Test]
        public void MissedDive_TheVictimRollsAway()
        {
            var seq = Db.Moves.Move("Moonsault");
            var plan = MoveChoreo.Plan(MoveSetup.TopRope, seq, 280, Balance.PixelFeetY, 240, Balance.PixelFeetY, false, true);
            Assert.That(plan.DefDuring, Is.Not.Null);
            var start = plan.DefDuring.Sample(0); var end = plan.DefDuring.Sample(plan.DefDuring.TotalFrames);
            Assert.That(System.Math.Abs(end.X - start.X), Is.GreaterThanOrEqualTo(Balance.PixelDodgeRollPx - 1));
            bool crash = false;
            for (int f = seq.HitFrame; f < plan.AtkDuring.TotalFrames; f++) if (plan.AtkDuring.Sample(f).Sprite == PoseNames.Down) crash = true;
            Assert.That(crash, Is.True, "the flyer crashes on the mat");
        }

        [Test]
        public void EverySetup_StaysInsideTheRing()
        {
            var db = Db;
            foreach (var name in ExtraMoves.Names)
            {
                var setup = ExtraMoves.SetupFor(name);
                if (setup == MoveSetup.None) continue;
                foreach (var (ax, dx) in new[] { (200f, 240f), (280f, 240f), (160f, 200f), (330f, 300f) })
                {
                    var plan = MoveChoreo.Plan(setup, db.Moves.Move(name), ax, Balance.PixelFeetY, dx, Balance.PixelFeetY, true, ExtraMoves.TargetDown(name));
                    foreach (var p in new[] { plan.AtkSetup, plan.DefSetup, plan.AtkDuring, plan.DefDuring })
                    {
                        if (p == null) continue;
                        for (int f = 0; f <= p.TotalFrames; f++)
                        {
                            var s = p.Sample(f);
                            float half = PixelLayout.MatHalfAt(s.Y);
                            Assert.That(s.Y, Is.InRange(Balance.PixelRingBackY, Balance.PixelRingFrontY), name);
                            Assert.That(System.Math.Abs(s.X - Balance.PixelRingCenterX), Is.LessThanOrEqualTo(half), name + " x " + s.X + " at y " + s.Y);
                        }
                    }
                }
            }
        }

        [Test]
        public void FacingViews_ExistForWalkRunAndIdle_AndFollowTheDirection()
        {
            foreach (var b in PixelDirections.DirectionalBases)
            {
                Assert.That(PixelPoses.Has(PixelDirections.Directional(b, PixelDepth.Down)), Is.True, b + " down");
                Assert.That(PixelPoses.Has(PixelDirections.Directional(b, PixelDepth.Up)), Is.True, b + " up");
            }
            Assert.That(PixelDirections.Directional(PoseNames.Strike, PixelDepth.Side), Is.EqualTo(PoseNames.Strike));
            Assert.That(PixelDirections.Directional(PixelPosesExtra.Splash, PixelDepth.Down), Is.EqualTo(PixelPosesExtra.Splash), "no view: the profile sprite");
            Assert.That(PixelDirections.FromDirection(0, 20, PixelDepth.Side), Is.EqualTo(PixelDepth.Down));
            Assert.That(PixelDirections.FromDirection(0, -20, PixelDepth.Side), Is.EqualTo(PixelDepth.Up));
            Assert.That(PixelDirections.FromDirection(20, 2, PixelDepth.Down), Is.EqualTo(PixelDepth.Side));
            // Walking down the ramp toward the ring faces the camera.
            var path = new PixelPath(240, 120).To(240, 180, 30, PixelPath.Walk);
            Assert.That(path.Sample(10).Depth, Is.EqualTo(PixelDepth.Down));
        }

        [Test]
        public void Ropes_BendWhereTheyArePushed()
        {
            var L = PixelArenaPainter.Paint(2, 3);
            PixelArenaPainter.PaintRopes(L, null);
            var rest = new PixelCanvas(L.RopesFront.Width, L.RopesFront.Height);
            rest.Draw(L.RopesFront, 0, 0);
            PixelArenaPainter.PaintRopes(L, new List<RopeFlex> { new RopeFlex(RopeTouch.RollUnder(RopeSide.Front), Balance.PixelRingCenterX, 1f) });
            int diff = 0;
            for (int i = 0; i < rest.Pixels.Length; i++) if (!rest.Pixels[i].Equals(L.RopesFront.Pixels[i])) diff++;
            Assert.That(diff, Is.GreaterThan(10), "the bottom rope lifts as a body rolls under");
        }
    }
}
