using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ringside.Sim;
using Ringside.Sim.Commentary;

namespace Ringside.Tests
{
    /// <summary>
    /// The match layout (docs/match_structure_research.md): lock-up on tick 1, chain wrestling, shine, cut-off,
    /// heat with hope spots, fire-up comeback, rationed and escalating near-falls, the finisher's rule of three,
    /// body-part targeting and the Tier 3 (NJPW) beats.
    /// </summary>
    public class MatchStructureTests
    {
        static MatchConfig Singles(int i, int? tier = null)
        {
            var a = WrestlerSnapshot.Uniform("A", 40 + (i * 37) % 51, (Archetype)(i % 4));
            var b = WrestlerSnapshot.Uniform("B", 40 + (i * 53) % 51, (Archetype)((i / 4) % 4));
            if (i % 9 == 0) a.Traits.Add(Trait.IronWill);
            if (i % 11 == 0) b.Traits.Add(Trait.RingGeneral);
            var c = MatchConfig.Singles(a, b, tier ?? i % 4, 120000 + i, (Stakes)(i % 5));
            c.RivalryMeter = i % 6 == 0 ? 80 : 0;
            c.CareerMomentFlag = i % 13 == 0;
            return c;
        }

        static MatchConfig Tag(int i)
        {
            var c = MatchConfig.Tag(WrestlerSnapshot.Uniform("A1", 55 + i % 20, Archetype.Technician), WrestlerSnapshot.Uniform("A2", 60, Archetype.HighFlyer),
                                    WrestlerSnapshot.Uniform("B1", 60, Archetype.Powerhouse), WrestlerSnapshot.Uniform("B2", 50 + i % 25, Archetype.Showman), i % 4, 140000 + i);
            c.FinishChoice[1] = i % 3 == 0 ? TagFinishChoice.DoubleTeam : TagFinishChoice.OwnFinisher;
            return c;
        }

        static IEnumerable<MatchConfig> Mixed(int n)
        {
            for (int i = 0; i < n; i++) yield return i % 5 == 4 ? Tag(i) : Singles(i);
        }

        static bool IsEnd(MatchEvent e) => e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission;

        // ------------------------------------------------------------------ opening

        [Test]
        public void Tick1_IsALockUp_ForEverySeed()
        {
            foreach (var cfg in Mixed(1000).Concat(Enumerable.Range(0, 50).Select(i => { var c = Singles(i, 0); c.Tutorial = true; return c; })))
            {
                var r = new MatchSimulator(cfg).RunToEnd();
                var first = r.Events.First(e => e.Type == MatchEventType.Move);
                Assert.That(first.Tick, Is.EqualTo(1), $"seed {cfg.Seed}");
                Assert.That(first.MoveName, Is.EqualTo(MoveCatalog.LockUp.Name), $"seed {cfg.Seed}");
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void PunchShare_InTheFirst15PercentOfTicks_IsUnder10Percent(int tier)
        {
            int moves = 0, punches = 0;
            for (int i = 0; i < 1000; i++)
            {
                var r = new MatchSimulator(Singles(i, tier)).RunToEnd();
                int last = (int)(r.Ticks * 0.15);
                foreach (var e in r.Events.Where(e => e.Type == MatchEventType.Move && e.Tick <= last))
                {
                    moves++;
                    if (e.MoveName == MoveCatalog.Punch.Name) punches++;
                }
            }
            double share = punches / (double)moves;
            TestContext.WriteLine($"T{tier}: punches {share:P1} of {moves} early moves");
            Assert.That(share, Is.LessThan(0.10));
        }

        [Test]
        public void FeelingOut_IsChainWrestling_ChainsEndInACleanBreakOrStandoff_CountsFollowTheTierStyle()
        {
            for (int i = 0; i < 400; i++)
            {
                var cfg = Singles(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                var style = Balance.TierStyles[cfg.Tier];
                Assert.That(r.Chains, Is.InRange(1, style.ChainsMax), $"seed {cfg.Seed}");
                // Every lock-up but a possibly cut-short last one is followed by a Clean Break or Standoff before the next lock-up.
                var chainMoves = r.Events.Where(e => e.Type == MatchEventType.Move && MoveCatalog.ByName(e.MoveName)?.Kind == MoveKind.Chain).ToList();
                int lockups = chainMoves.Count(e => e.MoveName == MoveCatalog.LockUp.Name);
                int ends = chainMoves.Count(e => e.MoveName == MoveCatalog.CleanBreak.Name || e.MoveName == MoveCatalog.Standoff.Name);
                Assert.That(lockups, Is.EqualTo(r.Chains));
                Assert.That(ends, Is.EqualTo(lockups), $"seed {cfg.Seed}: every chain ends in a break or standoff");
                // No big moves before the first chain ends.
                int firstEnd = chainMoves.First(e => e.MoveName == MoveCatalog.CleanBreak.Name || e.MoveName == MoveCatalog.Standoff.Name).Tick;
                Assert.That(r.Events.Any(e => e.Type == MatchEventType.Move && e.Tick <= firstEnd && (MoveCatalog.ByName(e.MoveName)?.IsBig ?? false)), Is.False);
            }
        }

        // ------------------------------------------------------------------ near-falls

        [Test]
        public void NearFalls_StayUnderTheBillingCap_AndCarryEscalatingCounts()
        {
            var valid = new HashSet<string> { Balance.CountOne, Balance.CountTwo, Balance.CountClose };
            int close = 0, two = 0;
            foreach (var cfg in Mixed(1500))
            {
                var r = new MatchSimulator(cfg).RunToEnd();
                int cap = MatchBillingRules.NearFallCap(cfg);
                Assert.That(r.NearFallCap, Is.EqualTo(cap));
                var nfs = r.Events.Where(e => e.Type == MatchEventType.NearFall).ToList();
                Assert.That(nfs.Count, Is.LessThanOrEqualTo(cap), $"seed {cfg.Seed} ({r.Billing}, T{cfg.Tier})");
                foreach (var nf in nfs)
                {
                    Assert.That(valid.Contains(nf.Detail), Is.True, nf.ToString());
                    var ko = r.Events.First(e => e.Type == MatchEventType.Kickout && e.Index > nf.Index);
                    Assert.That(ko.Detail == nf.Detail || ko.Detail == "ropes", Is.True, ko.ToString());
                    if (nf.Detail == Balance.CountClose) close++;
                    if (nf.Detail == Balance.CountTwo) two++;
                }
                // A 2.9 never comes before the match's first clear two-count or finisher kickout.
                var firstClose = nfs.FirstOrDefault(e => e.Detail == Balance.CountClose && e.Value < 1);
                if (firstClose != null) Assert.That(nfs.Any(e => e.Index < firstClose.Index && e.Detail != Balance.CountOne), Is.True, $"seed {cfg.Seed}");
                // No near-falls in the opening (feeling out + shine).
                var heat = r.Events.FirstOrDefault(e => e.Type == MatchEventType.CutOff);
                if (heat != null) Assert.That(nfs.All(e => e.Tick >= heat.Tick), Is.True, $"seed {cfg.Seed}");
            }
            Assert.That(close, Is.GreaterThan(0)); Assert.That(two, Is.GreaterThan(0));
        }

        [Test]
        public void AMainEvent_HasTwoNearFallsInItsLastStretch()
        {
            // (it does not wait for them past the target length plus NearFallOwedOverrunTicks)
            int n = 0, enough = 0;
            foreach (var m in Mixed(1500))
            {
                if (m.Stipulation != MatchStipulation.Standard) continue;
                m.Stakes = Stakes.Title;
                var r = new MatchSimulator(m).RunToEnd();
                n++;
                int from = r.Ticks - 80;
                if (r.Events.Count(e => e.Type == MatchEventType.NearFall && e.Tick >= from) >= Balance.MainEventLateNearFalls) enough++;
            }
            Assert.That(n, Is.GreaterThan(500));
            Assert.That(enough / (double)n, Is.GreaterThan(0.9));
        }

        [Test]
        public void AFailedFinisher_IsFollowedByAnExchange_BeforeTheNextOne()
        {
            foreach (var cfg in Mixed(1000))
            {
                var r = new MatchSimulator(cfg).RunToEnd();
                int failed = -1000;
                foreach (var e in r.Events)
                {
                    if (e.Type != MatchEventType.Move || e.MoveName != MoveCatalog.FinisherMoveId) continue;
                    if (!(r.ForcedFinish && e.Tick >= r.Ticks - 1)) Assert.That(e.Tick - failed, Is.GreaterThanOrEqualTo(Balance.FinisherBreatherTicks), $"seed {cfg.Seed} tick {e.Tick}");
                    failed = e.Tick;
                }
            }
        }

        [Test]
        public void Billing_IsInferredFromStakesTierRivalryAndMoment()
        {
            var a = WrestlerSnapshot.Uniform("A", 60); var b = WrestlerSnapshot.Uniform("B", 60);
            Assert.That(MatchBillingRules.Infer(MatchConfig.Singles(a, b, 2, 1, Stakes.Title)), Is.EqualTo(MatchBilling.MainEvent));
            Assert.That(MatchBillingRules.Infer(MatchConfig.Singles(a, b, 2, 1, Stakes.Grudge)), Is.EqualTo(MatchBilling.MainEvent));
            Assert.That(MatchBillingRules.Infer(MatchConfig.Singles(a, b, 2, 1)), Is.EqualTo(MatchBilling.Standard));
            Assert.That(MatchBillingRules.Infer(MatchConfig.Singles(a, b, 0, 1)), Is.EqualTo(MatchBilling.Opener));
            var hot = MatchConfig.Singles(a, b, 1, 1); hot.RivalryMeter = 90;
            Assert.That(MatchBillingRules.Infer(hot), Is.EqualTo(MatchBilling.MainEvent));
            // Caps: openers <= 2, standard <= 3, main events <= 5; the backyard stays at 1 for a standard match.
            Assert.That(MatchBillingRules.NearFallCap(MatchConfig.Singles(a, b, 0, 1)), Is.EqualTo(1));
            Assert.That(MatchBillingRules.NearFallCap(MatchConfig.Singles(a, b, 3, 1, Stakes.Title)), Is.EqualTo(5));
            Assert.That(MatchBillingRules.NearFallCap(MatchConfig.Singles(a, b, 2, 1)), Is.EqualTo(3));
        }

        // ------------------------------------------------------------------ finisher: rule of three

        [Test]
        public void TheFirstFinisher_WinsAboutAThirdOfTheTime_OtherwiseItIsATeaseOrCountered()
        {
            int won = 0, teased = 0; const int n = 1500;
            foreach (var cfg in Mixed(n))
            {
                cfg.CleanFinish = true;
                var r = new MatchSimulator(cfg).RunToEnd();
                var attempts = r.Events.Where(e => e.Type == MatchEventType.Move && e.MoveName == MoveCatalog.FinisherMoveId).ToList();
                int teases = r.Events.Count(e => e.Type == MatchEventType.FinisherTease);
                Assert.That(teases, Is.LessThanOrEqualTo(1));
                if (teases == 1)
                {
                    teased++;
                    Assert.That(attempts[0].Hit, Is.False, $"seed {cfg.Seed}: a tease never lands");
                    Assert.That(r.Events.Any(e => e.Type == MatchEventType.FinisherTease && e.Tick == attempts[0].Tick), Is.True);
                    Assert.That(r.Events.Any(e => IsEnd(e) && e.Tick == attempts[0].Tick), Is.False);
                }
                else if (attempts.Count == 1 && !r.SurpriseFinish)
                {
                    won++;
                    Assert.That(attempts[0].Hit, Is.True);
                    Assert.That(r.Ticks, Is.GreaterThanOrEqualTo(Balance.MinMatchTicks), $"seed {cfg.Seed}: never early");
                }
            }
            Assert.That(won / (double)n, Is.InRange(0.25, 0.40));
            Assert.That(teased / (double)n, Is.InRange(0.5, 0.65));
        }

        [Test]
        public void WinningFinisher_ComesStraightOutOfAReversalCutOffOrCounter()
        {
            int checkedN = 0;
            foreach (var cfg in Mixed(1000))
            {
                cfg.CleanFinish = true;
                var r = new MatchSimulator(cfg).RunToEnd();
                if (r.ForcedFinish) continue;
                int team = r.WinningTeam, t = r.Ticks;
                bool turned = r.Events.Any(e => e.Tick >= t - Balance.FinishAfterTurnTicks && e.Tick <= t && e.Actor >= 0 && (
                    (MatchSimulator.TeamOf(e.Actor) == team && (e.Type == MatchEventType.Counter || e.Type == MatchEventType.Reversal || e.Type == MatchEventType.CutOff
                        || e.Type == MatchEventType.FireUp || e.Type == MatchEventType.FightingSpirit || e.Type == MatchEventType.HopeSpot
                        || e.Type == MatchEventType.StrikeExchange && e.Detail == "won"))
                    || (e.Type == MatchEventType.FinisherTease && MatchSimulator.TeamOf(e.Target) == team)
                    || (e.Type == MatchEventType.Kickout && MatchSimulator.TeamOf(e.Actor) == team && e.Value >= 1)));
                Assert.That(turned, Is.True, $"seed {cfg.Seed}: the finish came out of nowhere");
                checkedN++;
            }
            Assert.That(checkedN, Is.GreaterThan(950));
        }

        [Test]
        public void Tier3_ProtectedFinisher_NobodyKicksOutOfIt()
        {
            for (int i = 0; i < 500; i++)
            {
                var r = new MatchSimulator(Singles(i, 3)).RunToEnd();
                Assert.That(r.Events.Any(e => e.Type == MatchEventType.Kickout && e.Value >= 1), Is.False, $"seed {120000 + i}");
            }
        }

        // ------------------------------------------------------------------ shine, heat, hope spots, comeback

        [Test]
        public void Layout_CutOffThenHopeSpotsThenFireUpThenStretch_InOrder()
        {
            int hope = 0, n = 0;
            for (int i = 0; i < 600; i++)
            {
                var cfg = Singles(i);
                var sim = new MatchSimulator(cfg);
                var r = sim.RunToEnd();
                var cut = r.Events.Where(e => e.Type == MatchEventType.CutOff).ToList();
                var fire = r.Events.Where(e => e.Type == MatchEventType.FireUp).ToList();
                Assert.That(cut.Count, Is.GreaterThanOrEqualTo(1), $"seed {cfg.Seed}");
                Assert.That(fire.Count, Is.EqualTo(1), $"seed {cfg.Seed}: exactly one fire-up");
                var shineCut = cut[0];
                Assert.That(shineCut.Detail, Is.EqualTo("shine").Or.EqualTo("strike exchange"));
                Assert.That(shineCut.BodyPart, Is.Not.EqualTo(BodyPart.None), "the cut-off picks the target");
                // The heat side never loses control before the comeback window: full flip only at ~60%.
                Assert.That(fire[0].Tick, Is.GreaterThanOrEqualTo((int)(sim.TargetTicks * Balance.ComebackStartFraction)), $"seed {cfg.Seed}: full flip before the comeback window");
                Assert.That(MatchSimulator.TeamOf(fire[0].Actor), Is.Not.EqualTo(MatchSimulator.TeamOf(shineCut.Actor)), "the heat's victim fires up");
                foreach (var h in r.Events.Where(e => e.Type == MatchEventType.HopeSpot))
                {
                    hope++;
                    Assert.That(h.Tick, Is.GreaterThan(shineCut.Tick)); Assert.That(h.Tick, Is.LessThan(fire[0].Tick));
                    Assert.That(h.Value, Is.InRange(Balance.HopeSpotMinTicks, Balance.HopeSpotMaxTicks));
                    // Every hope spot is cut off (or becomes the fire-up).
                    var next = r.Events.FirstOrDefault(e => e.Index > h.Index && (e.Type == MatchEventType.CutOff || e.Type == MatchEventType.FireUp || e.Type == MatchEventType.HopeSpot));
                    Assert.That(next, Is.Not.Null);
                    Assert.That(next.Type, Is.Not.EqualTo(MatchEventType.HopeSpot), $"seed {cfg.Seed}: hope spot never cut off");
                    if (next.Type == MatchEventType.CutOff) Assert.That(next.Detail, Is.EqualTo("hope spot"));
                }
                Assert.That(r.HopeSpots, Is.LessThanOrEqualTo(Balance.TierStyles[cfg.Tier].MaxHopeSpots));
                n++;
            }
            Assert.That(hope / (double)n, Is.GreaterThan(1.5), "hope spots happen");
        }

        [Test]
        public void Comeback_NoRestHolds_NoCoverBeforeItsSignature()
        {
            int peaks = 0;
            for (int i = 0; i < 600; i++)
            {
                var cfg = Singles(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                var fire = r.Events.First(e => e.Type == MatchEventType.FireUp);
                var end = r.Events.FirstOrDefault(e => e.Type == MatchEventType.CutOff && e.Detail == "comeback" && e.Index > fire.Index);
                int endIdx = end?.Index ?? int.MaxValue;
                int side = MatchSimulator.TeamOf(fire.Actor);
                var window = r.Events.Where(e => e.Index > fire.Index && e.Index < endIdx && e.Tick < r.Ticks).ToList();
                foreach (var e in window.Where(e => e.Type == MatchEventType.Move && e.Actor >= 0 && MatchSimulator.TeamOf(e.Actor) == side))
                {
                    var mv = MoveCatalog.ByName(e.MoveName);
                    Assert.That(mv?.Kind, Is.Not.EqualTo(MoveKind.RestHold), $"seed {cfg.Seed}: a rest hold in the comeback");
                }
                // The fire-up flurry: the comeback side's first attacks are strikes.
                var firstAttack = window.FirstOrDefault(e => e.Type == MatchEventType.Move && MatchSimulator.TeamOf(e.Actor) == side && e.MoveName != MoveCatalog.FinisherMoveId && MoveCatalog.ByName(e.MoveName) != null);
                if (firstAttack != null) Assert.That(MoveCatalog.ByName(firstAttack.MoveName).Kind, Is.EqualTo(MoveKind.Strike), $"seed {cfg.Seed}");
                // Any cover in the comeback comes on the comeback side's signature.
                foreach (var nf in window.Where(e => e.Type == MatchEventType.NearFall))
                {
                    Assert.That(MatchSimulator.TeamOf(nf.Actor), Is.EqualTo(side), $"seed {cfg.Seed}");
                    var w = nf.Actor < 2 ? cfg.TeamA[0] : cfg.TeamB[0];
                    Assert.That(nf.MoveName, Is.EqualTo(MoveCatalog.Signature(w.Archetype).Name), $"seed {cfg.Seed}: a cover before the comeback's signature");
                    peaks++;
                }
            }
            Assert.That(peaks, Is.GreaterThan(0));
        }

        // ------------------------------------------------------------------ body part

        [Test]
        public void BodyPart_PickedAtTheCutOff_WorkedInTheHeat_ExposedOnEvents()
        {
            int worked = 0, sold = 0;
            for (int i = 0; i < 300; i++)
            {
                var cfg = Singles(i);
                var r = new MatchSimulator(cfg).RunToEnd();
                var cut = r.Events.First(e => e.Type == MatchEventType.CutOff);
                var part = cut.BodyPart;
                var tagged = r.Events.Where(e => e.Type == MatchEventType.Interaction && e.BodyPart != BodyPart.None).ToList();
                Assert.That(tagged.All(e => e.BodyPart == part && MatchSimulator.TeamOf(e.Actor) == MatchSimulator.TeamOf(cut.Actor) && e.Index > cut.Index), Is.True);
                if (tagged.Count > 0) worked++;
                if (r.Events.Any(e => e.Type == MatchEventType.FireUp && e.BodyPart == part)) sold++;
            }
            Assert.That(worked, Is.GreaterThan(250));
            Assert.That(sold, Is.GreaterThan(200));
        }

        // ------------------------------------------------------------------ tier 3

        [Test]
        public void Tier3_StrikeExchanges_ThreeToSevenForearms_FightingSpiritOncePerWrestler_TechnicianSubmissions()
        {
            int exchanges = 0, spirits = 0, subs = 0;
            for (int i = 0; i < 400; i++)
            {
                var cfg = Singles(i, 3);
                var r = new MatchSimulator(cfg).RunToEnd();
                foreach (var start in r.Events.Where(e => e.Type == MatchEventType.StrikeExchange && e.Detail == "start"))
                {
                    var won = r.Events.FirstOrDefault(e => e.Type == MatchEventType.StrikeExchange && e.Detail == "won" && e.Index > start.Index);
                    if (won == null) continue; // the match ended mid-exchange (never in practice: no finishers inside one)
                    exchanges++;
                    var forearms = r.Events.Where(e => e.Type == MatchEventType.Move && e.Index > start.Index && e.Index < won.Index && e.MoveName == MoveCatalog.Forearm.Name).ToList();
                    Assert.That(forearms.Count, Is.InRange(Balance.StrikeExchangeMin, Balance.StrikeExchangeMax), $"seed {cfg.Seed}");
                    Assert.That((int)won.Value, Is.EqualTo(forearms.Count));
                    for (int k = 1; k < forearms.Count; k++) Assert.That(forearms[k].Actor, Is.Not.EqualTo(forearms[k - 1].Actor), "they alternate");
                }
                var fs = r.Events.Where(e => e.Type == MatchEventType.FightingSpirit).ToList();
                Assert.That(fs.Select(e => e.Actor).Distinct().Count(), Is.EqualTo(fs.Count), "once per wrestler");
                spirits += fs.Count;
                if (r.FinishType == FinishType.Submission) subs++;
            }
            Assert.That(exchanges, Is.GreaterThan(600), "two exchanges per Tier 3 match");
            Assert.That(spirits, Is.GreaterThan(0));
            Assert.That(subs, Is.GreaterThan(0));
            // Lower tiers have none of it.
            for (int i = 0; i < 100; i++)
            {
                var r = new MatchSimulator(Singles(i, i % 3)).RunToEnd();
                Assert.That(r.Events.Any(e => e.Type == MatchEventType.StrikeExchange || e.Type == MatchEventType.FightingSpirit), Is.False);
            }
        }

        // ------------------------------------------------------------------ determinism

        [Test]
        public void Determinism_StructureEventsAndBodyParts_Reproduce()
        {
            string Log(MatchResult r)
            {
                var sb = new StringBuilder();
                foreach (var e in r.Events) sb.AppendLine(e.ToString());
                return sb.ToString();
            }
            foreach (var cfg in Mixed(40))
            {
                var a = new MatchSimulator(cfg).RunToEnd();
                var b = new MatchSimulator(cfg.WithSeed(cfg.Seed)).RunToEnd();
                Assert.That(Log(b), Is.EqualTo(Log(a)));
                Assert.That(a.Events.Any(e => MatchEventTypes.IsStructure(e.Type)), Is.True);
            }
        }

        // ------------------------------------------------------------------ commentary, crowd, highlights

        [Test]
        public void Commentary_EveryStructureEventGetsALine_AndAPriority()
        {
            var cfg = Singles(3, 3);
            var bank = new CommentaryBank(7);
            var ctx = new MatchCommentaryContext { Config = cfg, Crowd = 70 };
            var evs = new[]
            {
                new MatchEvent { Type = MatchEventType.CutOff, Actor = 0, Target = 2, Detail = "shine", BodyPart = BodyPart.Arm },
                new MatchEvent { Type = MatchEventType.CutOff, Actor = 0, Target = 2, Detail = "hope spot" },
                new MatchEvent { Type = MatchEventType.CutOff, Actor = 0, Target = 2, Detail = "comeback" },
                new MatchEvent { Type = MatchEventType.HopeSpot, Actor = 2, Target = 0, Value = 2 },
                new MatchEvent { Type = MatchEventType.FireUp, Actor = 2, Target = 0, BodyPart = BodyPart.Arm },
                new MatchEvent { Type = MatchEventType.FinisherTease, Actor = 0, Target = 2, MoveName = "Hero Driver", Detail = "escaped" },
                new MatchEvent { Type = MatchEventType.StrikeExchange, Actor = 0, Target = 2, Detail = "start" },
                new MatchEvent { Type = MatchEventType.StrikeExchange, Actor = 0, Target = 2, Detail = "won", Value = 5 },
                new MatchEvent { Type = MatchEventType.FightingSpirit, Actor = 2, Target = 0, MoveName = "Slam" },
                new MatchEvent { Type = MatchEventType.NearFall, Actor = 2, Target = 0, MoveName = "Arm Drag", Detail = "1" },
                new MatchEvent { Type = MatchEventType.Kickout, Actor = 0, Target = 2, Detail = "1" },
                new MatchEvent { Type = MatchEventType.Kickout, Actor = 0, Target = 2, Detail = "2.9" },
                new MatchEvent { Type = MatchEventType.Move, Tick = 1, Actor = 0, Target = 2, MoveName = "Lock-Up", Hit = true },
            };
            foreach (var e in evs)
                for (int k = 0; k < 6; k++)
                {
                    string l = bank.ForEvent(e, ctx);
                    Assert.That(l, Is.Not.Empty, e.ToString());
                    Assert.That(l, Does.Not.Contain("{").And.Not.Contain("}"), l);
                }
            foreach (MatchEventType t in Enum.GetValues(typeof(MatchEventType)))
                if (MatchEventTypes.IsStructure(t)) Assert.That(CommentaryBank.Priority(t), Is.GreaterThan(40), t.ToString());
            Assert.That(CommentaryBank.Priority(MatchEventType.FinisherTease), Is.GreaterThan(CommentaryBank.Priority(MatchEventType.HopeSpot)));
        }

        [Test]
        public void Crowd_ApplaudsTheLockUp_PopsOnTheFireUp_LoudestOnA29()
        {
            double lockupDelta = 0, fireDelta = 0, closeCrowd = 0, twoCrowd = 0; int n = 0, nClose = 0, nTwo = 0;
            for (int i = 0; i < 300; i++)
            {
                var cfg = Singles(i, 2);
                var r = new MatchSimulator(cfg).RunToEnd();
                var c = r.CrowdSeries;
                // Tick 1 (lock-up) vs what the formula gives with no pop (volatility of one small move).
                lockupDelta += c[0] - CrowdIntensityModel.Compute(cfg.Tier, 0.2, 0, cfg.RivalryMeter / 100.0);
                var fire = r.Events.First(e => e.Type == MatchEventType.FireUp);
                fireDelta += c[fire.Tick - 1] - c[Math.Max(0, fire.Tick - 3)];
                foreach (var nf in r.Events.Where(e => e.Type == MatchEventType.NearFall && e.Value < 1))
                {
                    if (nf.Detail == Balance.CountClose) { closeCrowd += c[nf.Tick - 1]; nClose++; }
                    else if (nf.Detail == Balance.CountTwo) { twoCrowd += c[nf.Tick - 1]; nTwo++; }
                }
                n++;
            }
            TestContext.WriteLine($"lock-up +{lockupDelta / n:0.0}, fire-up +{fireDelta / n:0.0}, crowd at 2.9 {closeCrowd / nClose:0.0} vs 2 {twoCrowd / nTwo:0.0}");
            Assert.That(lockupDelta / n, Is.GreaterThan(0));
            Assert.That(fireDelta / n, Is.GreaterThan(3));
            Assert.That(closeCrowd / nClose, Is.GreaterThan(twoCrowd / nTwo));
        }

        [Test]
        public void Highlights_29BeatsATwo_TeasesAndFireUpsMakeTheReel()
        {
            int teaseIn = 0, n = 300;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(Singles(i, 2)).RunToEnd();
                var ranked = HighlightSelector.Rank(r);
                var nfs = ranked.Where(c => c.Category == HighlightSelector.Category.NearFall && r.Events[c.EventIndex].Type == MatchEventType.NearFall).ToList();
                int lastClose = nfs.FindLastIndex(c => r.Events[c.EventIndex].Detail == Balance.CountClose);
                int firstTwo = nfs.FindIndex(c => r.Events[c.EventIndex].Detail == Balance.CountTwo);
                if (lastClose >= 0 && firstTwo >= 0) Assert.That(lastClose, Is.LessThan(firstTwo), "every 2.9 outranks every clear two");
                var reel = HighlightSelector.Select(r);
                if (reel.Any(ix => r.Events.Any(e => e.Type == MatchEventType.FinisherTease && e.Tick == r.Events[ix].Tick))) teaseIn++;
            }
            Assert.That(teaseIn, Is.GreaterThan(n / 2), "the finisher tease usually makes the reel");
        }
    }
}
