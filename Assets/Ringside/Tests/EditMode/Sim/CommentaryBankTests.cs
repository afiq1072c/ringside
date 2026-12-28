using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Tests
{
    public class CommentaryBankTests
    {
        static MatchConfig Cfg(int tier, int rivalry = 0, bool tutorial = false)
        {
            var a = WrestlerSnapshot.Uniform("Hero", 60); a.FinisherName = "Hero Driver"; a.Traits.Add(Trait.ComebackKid);
            var b = WrestlerSnapshot.Uniform("Villain", 60, Archetype.Technician); b.FinisherName = "Villain Lock"; b.FinisherType = FinishType.Submission;
            var c = MatchConfig.Singles(a, b, tier, 4242);
            c.RivalryMeter = rivalry; c.Tutorial = tutorial;
            return c;
        }

        /// <summary>Runs a whole match the way MatchDirector will: ForEvent per event, TickColor when a tick had no line.</summary>
        static List<string> Feed(MatchConfig cfg, CommentaryBank bank, MatchCommentaryContext ctx, out MatchResult result, out int routineCalled, out int routineTotal)
        {
            var lines = new List<string>();
            var sim = new MatchSimulator(cfg);
            int called = 0, total = 0;
            var tickLines = new List<string>();
            sim.OnCrowdIntensity += c => ctx.Crowd = c;
            sim.OnEvent += e =>
            {
                string l = bank.ForEvent(e, ctx);
                if (e.Type == MatchEventType.Move && e.Hit && MoveCatalog.ByName(e.MoveName) is MoveDef d && !d.IsBig && d.Kind != MoveKind.Finisher)
                { total++; if (l.Length > 0) called++; }
                if (l.Length > 0) tickLines.Add(l);
            };
            while (!sim.IsOver)
            {
                tickLines.Clear();
                sim.Step();
                if (tickLines.Count == 0) tickLines.Add(bank.TickColor(sim, ctx));
                lines.AddRange(tickLines);
            }
            result = sim.Result; routineCalled = called; routineTotal = total;
            return lines;
        }

        [Test]
        public void EveryEventTypeAndCareerKey_HasFivePlusVariants()
        {
            var bank = new CommentaryBank();
            foreach (var k in CommentaryBank.EventKeys) Assert.That(bank.Composer.Count(k), Is.GreaterThanOrEqualTo(5), k);
            foreach (var k in CommentaryBank.CareerKeys) Assert.That(bank.Composer.Count(k), Is.GreaterThanOrEqualTo(5), k);
            foreach (var k in CommentaryBank.TutorialKeys) Assert.That(bank.Composer.Count(k), Is.GreaterThanOrEqualTo(3), k);
        }

        [Test]
        public void KeyEvents_AlwaysGetALine_NoUnfilledSlots()
        {
            var cfg = Cfg(2);
            var bank = new CommentaryBank(3);
            var ctx = new MatchCommentaryContext { Config = cfg, Crowd = 60 };
            var always = new[]
            {
                new MatchEvent { Type = MatchEventType.NearFall, Actor = 0, Target = 2, MoveName = "Slam" },
                new MatchEvent { Type = MatchEventType.Kickout, Actor = 2, Target = 0 },
                new MatchEvent { Type = MatchEventType.Kickout, Actor = 2, Target = 0, Value = 1 },
                new MatchEvent { Type = MatchEventType.Finisher, Actor = 0, Target = 2, MoveName = "Hero Driver" },
                new MatchEvent { Type = MatchEventType.Reversal, Actor = 2, Target = 0, MoveName = "Dropkick" },
                new MatchEvent { Type = MatchEventType.Reversal, Actor = 2, Target = 0, MoveName = "Hero Driver", Detail = "finisher countered" },
                new MatchEvent { Type = MatchEventType.Comeback, Actor = 2, Target = 0, Value = 24 },
                new MatchEvent { Type = MatchEventType.Signature, Actor = 0, Target = 2, MoveName = "Slam" },
                new MatchEvent { Type = MatchEventType.TraitFired, Actor = 0, Detail = "ComebackKid" },
                new MatchEvent { Type = MatchEventType.HotTag, Actor = 1, Target = 0, Value = 18 },
                new MatchEvent { Type = MatchEventType.DoubleTeam, Actor = 0, Target = 2 },
                new MatchEvent { Type = MatchEventType.PhaseChange, Detail = "FinishWindow" },
                new MatchEvent { Type = MatchEventType.Intervention, Actor = 0, Detail = "PepTalk" },
                new MatchEvent { Type = MatchEventType.Pin, Actor = 0, Target = 2, MoveName = "Hero Driver" },
                new MatchEvent { Type = MatchEventType.Submission, Actor = 2, Target = 0, MoveName = "Villain Lock" },
            };
            foreach (var e in always)
            {
                for (int k = 0; k < 6; k++)
                {
                    string line = bank.ForEvent(e, ctx);
                    Assert.That(line, Is.Not.Empty, e.Type + " " + e.Detail);
                    Assert.That(line, Does.Not.Contain("{"), line);
                    Assert.That(line, Does.Not.Contain("}"), line);
                }
            }
            // Big moves are called; the finisher name appears on the finisher line.
            Assert.That(bank.ForEvent(new MatchEvent { Type = MatchEventType.Finisher, Actor = 0, Target = 2, MoveName = "Hero Driver" }, ctx), Does.Contain("Hero Driver").IgnoreCase);
        }

        [Test]
        public void NoRepeat_SameEventSixTimes_GivesVariety()
        {
            var bank = new CommentaryBank(5);
            var ctx = new MatchCommentaryContext { Config = Cfg(1) };
            var e = new MatchEvent { Type = MatchEventType.Kickout, Actor = 2, Target = 0 };
            var lines = Enumerable.Range(0, 6).Select(_ => bank.ForEvent(e, ctx)).ToList();
            for (int i = 1; i < lines.Count; i++) Assert.That(lines[i], Is.Not.EqualTo(lines[i - 1]));
            Assert.That(lines.Distinct().Count(), Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void CrowdNoun_VariesByTier_BackyardIsTheNeighbors()
        {
            var backyard = new HashSet<string>(); var big = new HashSet<string>();
            for (int seed = 0; seed < 40; seed++)
            {
                var bank = new CommentaryBank(seed);
                for (int k = 0; k < 6; k++)
                {
                    backyard.Add(bank.ForEvent(new MatchEvent { Type = MatchEventType.HotTag, Actor = 1, Target = 0 }, new MatchCommentaryContext { Config = Cfg(0), Crowd = 15 }));
                    big.Add(bank.ForEvent(new MatchEvent { Type = MatchEventType.HotTag, Actor = 1, Target = 0 }, new MatchCommentaryContext { Config = Cfg(3), Crowd = 90 }));
                }
            }
            string all0 = string.Join("\n", backyard), all3 = string.Join("\n", big);
            Assert.That(all0.Contains("neighbors") || all0.Contains("trampoline"), Is.True);
            Assert.That(all0, Does.Not.Contain("Dome"));
            Assert.That(all3.Contains("Dome") || all3.Contains("forty thousand"), Is.True);
            Assert.That(all3, Does.Not.Contain("trampoline"));
        }

        [Test]
        public void CrowdHotLine_FiresWhenTheChannelCrossesTheThreshold()
        {
            var bank = new CommentaryBank(9);
            var ctx = new MatchCommentaryContext { Config = Cfg(3) };
            ctx.Crowd = 50;
            Assert.That(bank.ForEvent(new MatchEvent { Type = MatchEventType.CrowdIntensity, Tick = 10, Value = 50 }, ctx), Is.Empty);
            ctx.Crowd = 85;
            Assert.That(bank.ForEvent(new MatchEvent { Type = MatchEventType.CrowdIntensity, Tick = 11, Value = 85 }, ctx), Is.Not.Empty);
            Assert.That(bank.ForEvent(new MatchEvent { Type = MatchEventType.CrowdIntensity, Tick = 12, Value = 86 }, ctx), Is.Empty, "only on the crossing");
        }

        [Test]
        public void FullMatch_FeedNeverGoesDead_RoutineMovesMostlySilent_LossIsExplained()
        {
            var cfg = Cfg(2);
            cfg.CleanFinish = true; // the reason clause belongs to a pin or a submission
            var ctx = new MatchCommentaryContext { Config = cfg };
            var lines = Feed(cfg, new CommentaryBank(cfg.Seed), ctx, out var r, out int routineCalled, out int routineTotal);
            Assert.That(lines.Count, Is.GreaterThanOrEqualTo(r.Ticks));
            Assert.That(lines.All(l => !string.IsNullOrWhiteSpace(l)), Is.True);
            Assert.That(lines.All(l => !l.Contains("{")), Is.True);
            Assert.That(routineTotal, Is.GreaterThan(0));
            Assert.That(routineCalled / (double)routineTotal, Is.LessThan(0.2), "routine small moves are mostly left to color");
            // The final line explains the loss with a reason clause.
            string last = lines[lines.Count - 1];
            string winner = r.WinningTeam == 0 ? "Hero" : "Villain";
            Assert.That(last, Does.Contain(winner));
            var reasons = new[] { "nothing left", "fought all the way back", "big shots", "kicked out", "took everything out", "more left in the tank" };
            Assert.That(reasons.Any(x => last.Contains(x)), Is.True, last);
        }

        [Test]
        public void RivalryLines_OnlyWhenThereIsARivalry()
        {
            string[] rivalryMarkers = { "history", "bad blood", "no love lost", "hate", "rivalry", "simmering", "too well", "cannot stand" };
            var cfgR = Cfg(2, rivalry: 80); var ctxR = new MatchCommentaryContext { Config = cfgR };
            var withRivalry = Feed(cfgR, new CommentaryBank(1), ctxR, out _, out _, out _);
            var cfgN = Cfg(2); var ctxN = new MatchCommentaryContext { Config = cfgN };
            var without = Feed(cfgN, new CommentaryBank(1), ctxN, out _, out _, out _);
            Assert.That(withRivalry.Count(l => rivalryMarkers.Any(m => l.Contains(m))), Is.GreaterThan(3));
            Assert.That(without.Count(l => rivalryMarkers.Any(m => l.Contains(m))), Is.EqualTo(0));
        }

        [Test]
        public void ExtraSlots_BeenThereFormerChampionAndCustomLinesAppear()
        {
            var cfg = Cfg(2);
            var ctx = new MatchCommentaryContext { Config = cfg };
            ctx.ExtraSlots["beenThere"] = "true";
            ctx.ExtraSlots["formerChampion"] = "Regional Champion";
            var bank = new CommentaryBank(2);
            var lines = new List<string>();
            for (int i = 0; i < 30; i++)
            {
                lines.Add(bank.ForEvent(new MatchEvent { Type = MatchEventType.Kickout, Actor = 0, Target = 2, Value = i % 2 }, ctx));
                lines.Add(bank.ForEvent(new MatchEvent { Type = MatchEventType.PhaseChange, Detail = "FinishWindow" }, ctx));
            }
            string all = string.Join("\n", lines);
            Assert.That(all.Contains("been here before") || all.Contains("climb back") || all.Contains("way up") || all.Contains("Veteran's resolve") || all.Contains("twice"), Is.True);
            Assert.That(all, Does.Contain("Regional Champion"));

            // Presentation-supplied line text is used verbatim.
            var ctx2 = new MatchCommentaryContext { Config = cfg };
            ctx2.ExtraSlots["beenThereLine"] = "He's been here before, he knows how to climb back.";
            var bank2 = new CommentaryBank(3);
            var l2 = Enumerable.Range(0, 12).Select(_ => bank2.ForEvent(new MatchEvent { Type = MatchEventType.Kickout, Actor = 0, Target = 2, Value = 1 }, ctx2));
            Assert.That(l2.Any(l => l.Contains("He's been here before, he knows how to climb back.")), Is.True);
        }

        [Test]
        public void Tutorial_ExplainsMomentumNearFallsFinishers()
        {
            var cfg = Cfg(0, tutorial: true);
            var ctx = new MatchCommentaryContext { Config = cfg, Tutorial = true };
            var lines = Feed(cfg, new CommentaryBank(7), ctx, out var r, out _, out _);
            string all = string.Join("\n", lines);
            Assert.That(all, Does.Contain("momentum").IgnoreCase);
            Assert.That(all, Does.Contain("near-fall").IgnoreCase);
            Assert.That(all, Does.Contain("finisher").IgnoreCase);
            Assert.That(all, Does.Not.Contain("FIRE UP!"), "the corner buttons are gone");
            Assert.That(r.WinningTeam, Is.EqualTo(0));
        }

        [Test]
        public void CareerTemplates_FillSlots()
        {
            var bank = new CommentaryBank(4);
            var slots = new Dictionary<string, string> { { "wrestler", "Hero" }, { "opponent", "Villain" }, { "rival", "Villain" }, { "title", "Regional Champion" }, { "tier", "the indies" }, { "promotion", "Rust Belt Wrestling" }, { "stars", "4.5" } };
            foreach (var k in CommentaryBank.CareerKeys)
            {
                var seen = new HashSet<string>();
                for (int i = 0; i < 6; i++)
                {
                    string l = bank.ForCareer(k, slots);
                    Assert.That(l, Is.Not.Empty, k);
                    Assert.That(l, Does.Not.Contain("{"), l);
                    seen.Add(l);
                }
                Assert.That(seen.Count, Is.GreaterThanOrEqualTo(5), k);
            }
        }

        [Test]
        public void Deterministic_ForTheSameSeed()
        {
            var cfg = Cfg(1);
            var a = Feed(cfg, new CommentaryBank(11), new MatchCommentaryContext { Config = cfg }, out _, out _, out _);
            var b = Feed(cfg, new CommentaryBank(11), new MatchCommentaryContext { Config = cfg }, out _, out _, out _);
            Assert.That(b, Is.EqualTo(a));
        }
    }
}
