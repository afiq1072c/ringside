using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Career;
using Ringside.Sim;
using Ringside.Sim.Commentary;
using Ringside.Tests.Career;
using Ringside.World;

namespace Ringside.Tests
{
    /// <summary>Named per-wrestler signature moves (SignatureMoves) and the on-screen match pacing / speed bar (MatchPacing).</summary>
    public class SignatureAndPacingTests
    {
        // ================================================================== signatures

        [Test]
        public void EveryPresetWrestler_HasOwnSignature_NotTheirFinisher()
        {
            var templates = PresetWrestlers.Opponents.Concat(new[] { PresetWrestlers.Rival }).ToList();
            var names = new HashSet<string>();
            foreach (var t in templates)
            {
                var n = WorldState.FromTemplate(t, 0, "backyard", false);
                Assert.That(n.Signature, Is.Not.Empty, t.Name);
                Assert.That(n.Signature, Is.Not.EqualTo(t.Finisher).IgnoreCase, t.Name);
                Assert.That(names.Add(n.Signature), Is.True, "duplicate signature " + n.Signature);
                Assert.That(n.ToSnapshot().SignatureName, Is.EqualTo(n.Signature));
            }
        }

        [Test]
        public void Defaults_AreStable_ArchetypeFlavoured_AndUseTheName()
        {
            string a = SignatureMoves.DefaultName("Big Sal", Archetype.Powerhouse);
            Assert.That(SignatureMoves.DefaultName("Big Sal", Archetype.Powerhouse), Is.EqualTo(a), "same name, same default");
            Assert.That(a, Does.Contain("Sal"));
            Assert.That(SignatureMoves.DefaultName("Kenji \"The Blade\" Arata", Archetype.Technician), Does.Contain("Arata").Or.Contain("Blade"));
            Assert.That(SignatureMoves.DefaultName("Big Sal", Archetype.Powerhouse, a), Is.Not.EqualTo(a), "never the finisher's name");
            // Generated wrestlers all get one.
            var rng = new Random(5);
            for (int i = 0; i < 200; i++)
            {
                var t = PresetWrestlers.Generate(rng, i % 4);
                var n = WorldState.FromTemplate(t, i % 4, "x", false);
                Assert.That(n.Signature, Is.Not.Empty);
                Assert.That(n.Signature, Is.Not.EqualTo(n.Finisher).IgnoreCase);
            }
        }

        [Test]
        public void EverySignatureAnimation_ResolvesToARealSequence()
        {
            var lib = MoveLibrary.FromJson(DefaultAnimationData.Moves);
            var anims = new HashSet<string>();
            foreach (Archetype arch in Enum.GetValues(typeof(Archetype)))
            {
                anims.Add(SignatureMoves.DefaultAnim(arch));
                foreach (var s in SignatureMoves.Suggestions("Test Name", arch)) anims.Add(SignatureMoves.AnimFor(s, arch));
            }
            anims.Add(SignatureMoves.AnimFor("Something Odd", Archetype.Showman));
            foreach (var anim in anims)
                Assert.That(lib.HasMove(anim) || lib.HasMove(MoveCatalog.FallbackSequence(anim)), Is.True, anim + " has no sequence or fallback");
            Assert.That(SignatureMoves.AnimFor("Arata Lock", Archetype.Technician), Is.EqualTo(SignatureMoves.AnimSubmission));
            Assert.That(SignatureMoves.AnimFor("Reyes Springboard", Archetype.HighFlyer), Is.EqualTo(SignatureMoves.AnimSpringboard));
            Assert.That(SignatureMoves.AnimFor("Sal-Slam", Archetype.Powerhouse), Is.EqualTo(SignatureMoves.AnimSlam));
        }

        [Test]
        public void SignatureName_ChangesOnlyTheEventDetail_NotTheMatch()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var a1 = WrestlerSnapshot.Uniform("Big Sal", 70, Archetype.Powerhouse);
                var b1 = WrestlerSnapshot.Uniform("Kid Comet", 60, Archetype.HighFlyer);
                var a2 = WrestlerSnapshot.Uniform("Big Sal", 70, Archetype.Powerhouse); a2.SignatureName = "Custom Crusher";
                var b2 = WrestlerSnapshot.Uniform("Kid Comet", 60, Archetype.HighFlyer); b2.SignatureName = "Comet Springboard";
                var r1 = new MatchSimulator(MatchConfig.Singles(a1, b1, seed % 4, seed)).RunToEnd();
                var r2 = new MatchSimulator(MatchConfig.Singles(a2, b2, seed % 4, seed)).RunToEnd();
                Assert.That(r2.Events.Count, Is.EqualTo(r1.Events.Count), "seed " + seed);
                Assert.That(r2.WinningTeam, Is.EqualTo(r1.WinningTeam));
                for (int i = 0; i < r1.Events.Count; i++)
                {
                    var e1 = r1.Events[i]; var e2 = r2.Events[i];
                    Assert.That(e2.Type, Is.EqualTo(e1.Type)); Assert.That(e2.MoveName, Is.EqualTo(e1.MoveName)); Assert.That(e2.Value, Is.EqualTo(e1.Value));
                    if (e1.Type != MatchEventType.Signature) continue;
                    Assert.That(e1.Detail, Is.EqualTo(SignatureMoves.DefaultName(e1.Actor < 2 ? "Big Sal" : "Kid Comet", e1.Actor < 2 ? Archetype.Powerhouse : Archetype.HighFlyer, "Finisher")));
                    Assert.That(e2.Detail, Is.EqualTo(e1.Actor < 2 ? "Custom Crusher" : "Comet Springboard"));
                }
            }
        }

        [Test]
        public void Commentary_CallsTheNamedSignature()
        {
            var a = WrestlerSnapshot.Uniform("Big Sal", 70, Archetype.Powerhouse); a.SignatureName = "Sal-Slam";
            var cfg = MatchConfig.Singles(a, WrestlerSnapshot.Uniform("Kid Comet", 60, Archetype.HighFlyer), 2, 1);
            var bank = new CommentaryBank(3);
            var ctx = new MatchCommentaryContext { Config = cfg, Crowd = 60 };
            bool named = false;
            for (int k = 0; k < 30; k++)
            {
                string line = bank.ForEvent(new MatchEvent { Type = MatchEventType.Signature, Actor = 0, Target = 2, MoveName = "Slam", Detail = "Sal-Slam", Tick = k * 40 }, ctx);
                Assert.That(line, Does.Not.Contain("{"));
                if (line.Contains("Sal-Slam")) named = true;
            }
            Assert.That(named, Is.True, "the signature's own name is called");
        }

        [Test]
        public void Career_PlayerPicksOrDefaultsSignature_AndOldSavesGetOne()
        {
            var o = CareerTestUtil.Options(77); o.SignatureName = "  Kid Cutter ";
            var cm = CareerManager.NewCareer(o);
            Assert.That(cm.Player.SignatureName, Is.EqualTo("Kid Cutter"));
            Assert.That(cm.PlayerSnapshot().SignatureName, Is.EqualTo("Kid Cutter"));

            var plain = CareerManager.NewCareer(CareerTestUtil.Options(77));
            Assert.That(plain.Player.SignatureName, Is.EqualTo(SignatureMoves.DefaultName(plain.Player.Name, plain.Player.Archetype, plain.Player.FinisherName)));
            // Same RNG streams with or without a typed signature: the careers match.
            Assert.That(plain.Player.FinisherName, Is.EqualTo(cm.Player.FinisherName));
            Assert.That(plain.Save.World.Roster.Select(n => n.Name), Is.EqualTo(cm.Save.World.Roster.Select(n => n.Name)));

            // A save from before signatures: fields blank. Loading fills them from the archetype.
            var old = CareerTestUtil.Clone(plain.Save);
            old.Player.SignatureName = "";
            foreach (var n in old.World.Roster) n.Signature = "";
            var loaded = CareerManager.Load(CareerTestUtil.Clone(old));
            Assert.That(loaded.Player.SignatureName, Is.EqualTo(plain.Player.SignatureName));
            foreach (var n in loaded.Save.World.Roster)
                Assert.That(n.Signature, Is.EqualTo(SignatureMoves.DefaultName(n.Name, n.Archetype, n.Finisher)), n.Name);
            // Round trip keeps it.
            Assert.That(CareerTestUtil.Clone(cm.Save).Player.SignatureName, Is.EqualTo("Kid Cutter"));
        }

        // ================================================================== pacing and speed

        [TestCase(true, 340.0, 410.0)]   // big matches (title, grudge, tournament): about 6:15 (375 s)
        [TestCase(false, 203.0, 247.0)]  // normal matches: about 3:45 (225 s)
        public void MatchLength_AtOneX_AndOnTheClock(bool title, double lo, double hi)
        {
            var rng = new Random(3);
            double scale = MatchPacing.ScaleFor(title);
            double watch = 0, clock = 0; int n = 0;
            for (int tier = 0; tier < 4; tier++)
                for (int i = 0; i < 60; i++, n++)
                {
                    int b = Balance.OpponentStatBase[tier];
                    var a = WrestlerSnapshot.Uniform("A", b + rng.Next(-6, 7), (Archetype)rng.Next(4));
                    var d = WrestlerSnapshot.Uniform("B", b + rng.Next(-6, 7), (Archetype)rng.Next(4));
                    var r = new MatchSimulator(MatchConfig.Singles(a, d, tier, 400 + n)).RunToEnd();
                    watch += MatchPacing.EstimateMatchSeconds(r, scale).after;
                    clock += MatchPacing.ClockSeconds(r.Ticks, scale);
                }
            TestContext.WriteLine($"title={title}: watch {watch / n:0} s, clock {clock / n:0} s");
            Assert.That(watch / n, Is.InRange(lo, hi), "average 1x watch time");
            Assert.That(clock / n, Is.InRange(lo, hi), "average clock at the bell");
        }

        [TestCase(true, 475.0, 575.0)]   // big tag matches: about 8:45 (525 s)
        [TestCase(false, 340.0, 410.0)]  // normal tag matches: about 6:15 (375 s)
        public void TagMatchLength_AtOneX_AndOnTheClock(bool big, double lo, double hi)
        {
            var rng = new Random(5);
            double watch = 0, clock = 0; int n = 0;
            for (int tier = 0; tier < 4; tier++)
                for (int i = 0; i < 40; i++, n++)
                {
                    int b = Balance.OpponentStatBase[tier];
                    WrestlerSnapshot W(string id) => WrestlerSnapshot.Uniform(id, b + rng.Next(-6, 7), (Archetype)rng.Next(4));
                    var cfg = MatchConfig.Tag(W("A1"), W("A2"), W("B1"), W("B2"), tier, 900 + n);
                    double scale = MatchPacing.ScaleFor(big, cfg);
                    var r = new MatchSimulator(cfg).RunToEnd();
                    watch += MatchPacing.EstimateMatchSeconds(r, scale).after;
                    clock += MatchPacing.ClockSeconds(r.Ticks, MatchPacing.ClockScaleFor(big, cfg));
                }
            TestContext.WriteLine($"tag big={big}: watch {watch / n:0} s, clock {clock / n:0} s");
            Assert.That(watch / n, Is.InRange(lo, hi), "average 1x watch time");
            Assert.That(clock / n, Is.InRange(lo, hi), "average clock at the bell");
        }

        [Test]
        public void Pacer_HoldsLongerOnRestHolds_AndPaysBackOverruns()
        {
            var hold = new List<MatchEvent> { new MatchEvent { Type = MatchEventType.Interaction, MoveName = MoveCatalog.Grapple.Name, Hit = true } };
            var punch = new List<MatchEvent> { new MatchEvent { Type = MatchEventType.Interaction, MoveName = MoveCatalog.Punch.Name, Hit = true } };
            Assert.That(MatchPacing.BeatSeconds(hold), Is.GreaterThan(MatchPacing.BeatSeconds(punch)));

            var p = new MatchPacer();
            Assert.That(p.HoldAfter(punch, 0), Is.EqualTo(Balance.BeatStrike).Within(1e-9));
            double h = p.HoldAfter(punch, 6.0); // a long pin-style sequence overran the beat
            Assert.That(h, Is.EqualTo(Balance.BeatMinHold).Within(1e-9));
            Assert.That(p.Debt, Is.GreaterThan(0));
            double total = 0;
            for (int i = 0; i < 40 && p.Debt > 1e-9; i++) total += p.HoldAfter(hold, 0);
            Assert.That(p.Debt, Is.EqualTo(0).Within(1e-9), "debt is paid back");
        }

        [Test]
        public void SpeedSetting_NormalizesOldValues_AndMapsKeys()
        {
            Assert.That(MatchSpeeds.Options, Is.EqualTo(new[] { 1f, 2f, 3f }));
            Assert.That(MatchSpeeds.Normalize(0f), Is.EqualTo(Balance.DefaultMatchSpeed), "old Auto");
            Assert.That(MatchSpeeds.Normalize(4f), Is.EqualTo(3f), "old 4x");
            Assert.That(MatchSpeeds.Normalize(2f), Is.EqualTo(2f));
            Assert.That(MatchSpeeds.Normalize(1f), Is.EqualTo(1f));
            Assert.That(MatchSpeeds.Normalize(float.NaN), Is.EqualTo(Balance.DefaultMatchSpeed));
            Assert.That(MatchSpeeds.FromDigit(1), Is.EqualTo(1f));
            Assert.That(MatchSpeeds.FromDigit(3), Is.EqualTo(3f));
            Assert.That(MatchSpeeds.FromDigit(4), Is.EqualTo(0f));
            Assert.That(MatchSpeeds.Label(2f), Is.EqualTo("2x"));
            Assert.That(MatchPacing.FormatClock(421), Is.EqualTo("7:01"));
        }
    }
}
