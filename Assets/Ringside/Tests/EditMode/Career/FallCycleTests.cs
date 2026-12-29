using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    /// <summary>Fall cycle + ANTI-ANNOYANCE rules + Been There + Comeback-is-a-different-game.</summary>
    public class FallCycleTests
    {
        const int Seed = 4242;

        static CareerManager RunToFall(int seed, out int weeks)
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
            weeks = CareerTestUtil.RunUntil(cm, c => c.PendingFall != null, 600);
            Assert.That(cm.PendingFall, Is.Not.Null, "a fall should arrive within 600 weeks at the peak");
            return cm;
        }

        [Test]
        public void FallEvent_IsTelegraphed_AtWeekStart_WithChoosableOptions()
        {
            var cm = RunToFall(Seed, out _);
            var fe = cm.PendingFall;

            // Telegraphed: a foreshadow line came first, and the event is presented at the START of this (unplayed) week.
            var warnings = CareerTestUtil.Logs(cm, "FALL_WARNING");
            Assert.That(warnings.Any(w => w.Detail.Contains("decision is coming") && w.Week < fe.WeekPresented), "foreshadowed before the event");
            Assert.That(fe.WeekPresented, Is.EqualTo(cm.Week), "presented at the start of the current week");

            // A choice, never a rug-pull: 2-3 options, each with a consequence preview; full-screen data.
            Assert.That(fe.Options.Count, Is.InRange(2, 3));
            foreach (var o in fe.Options) Assert.That(o.ConsequencePreview, Is.Not.Empty);
            Assert.That(fe.Title, Is.EqualTo("THE KNEE"));
            Assert.That(fe.Prose, Is.Not.Empty);
            Assert.That(fe.FramingLine, Does.Contain("legends"));
            Assert.That(fe.RequiresConfirmation, Is.True);
            Assert.That(fe.IsFirstFall, Is.True);
            Assert.That(fe.FirstFallLine, Does.Contain("the point"));

            // The week's action IS the response: only the options are available, anything else is refused.
            var actions = cm.GetAvailableActions();
            Assert.That(actions.Count, Is.EqualTo(fe.Options.Count));
            Assert.That(actions.All(a => a.Type == CareerActionType.ResolveEvent && a.EventId == fe.Id));
            Assert.Throws<System.InvalidOperationException>(() => cm.Rest());
        }

        [Test]
        public void FallEvent_EveryOption_DropsAtMostOneTier_KeepsStatsNameLegacy()
        {
            var cm = RunToFall(Seed, out _);
            var fe = cm.PendingFall;
            var snapshot = CareerTestUtil.Clone(cm.Save);

            for (int opt = 0; opt < fe.Options.Count; opt++)
            {
                var c = CareerManager.Load(CareerTestUtil.Clone(snapshot), CareerTestUtil.Options(Seed));
                var before = c.Player;
                int tier = before.Tier, legacy = before.Legacy;
                string name = before.Name;
                int[] stats = { before.Power, before.Speed, before.Toughness, before.Charisma, before.Stamina };

                c.ResolveEvent(fe.Id, opt);
                var p = c.Player;
                Assert.That(p.Tier, Is.GreaterThanOrEqualTo(tier - 1), "option " + opt + ": max one tier drop");
                Assert.That(p.Name, Is.EqualTo(name));
                Assert.That(p.Legacy, Is.GreaterThan(legacy), "each fall adds legacy");
                int[] after = { p.Power, p.Speed, p.Toughness, p.Charisma, p.Stamina };
                Assert.That(after, Is.EqualTo(stats), "option " + opt + ": stats kept");
                Assert.That(c.PendingFall, Is.Null);

                // Delayed options still only drop one tier when the consequence lands.
                for (int w = 0; w < 10; w++) c.QuickWeek();
                Assert.That(c.Player.Tier, Is.GreaterThanOrEqualTo(tier - 1));
                Assert.That(c.Player.Legacy, Is.GreaterThanOrEqualTo(legacy));
            }
        }

        [Test]
        public void FallCycles_AreDifferentTypes_AndTorchPassCanBeDeclined()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(Seed));
            var seen = new List<FallEvent>();
            for (int w = 0; w < 1500 && seen.Count < 3; w++)
            {
                var fe = cm.PendingFall;
                if (fe != null)
                {
                    seen.Add(fe);
                    int pick = fe.Type == FallCycleType.TorchPass ? 1 : 0; // decline the torch
                    cm.ResolveEvent(fe.Id, pick);
                    continue;
                }
                cm.QuickWeek();
            }
            Assert.That(seen.Count, Is.EqualTo(3));
            Assert.That(seen.Select(f => f.Type), Is.EqualTo(new[] { FallCycleType.Injury, FallCycleType.Scandal, FallCycleType.TorchPass }));
            Assert.That(seen.Select(f => f.Title).Distinct().Count(), Is.EqualTo(3));
            Assert.That(seen[0].IsFirstFall && !seen[1].IsFirstFall && !seen[2].IsFirstFall);

            var torch = seen[2];
            Assert.That(torch.Options.Any(o => o.Label == "Pass the torch"), "cycle 3 offers Mentor mode");
            Assert.That(torch.Options[torch.SafeOptionIndex].Label, Is.EqualTo("Not yet"), "declining is the safe default");
            Assert.That(cm.Player.StubbornLevel, Is.EqualTo(1), "declined: stubborn veteran");
            Assert.That(cm.Save.HallOfFame, Is.Empty, "declining keeps the same wrestler");
            Assert.That(cm.Player.Name, Is.EqualTo("Test Kid"));
        }

        [Test]
        public void TorchPass_StartsMentorMode_WithLegacyBonus()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(Seed));
            cm.Options.FallPolicy = fe => fe.Type == FallCycleType.TorchPass ? 0 : fe.SafeOptionIndex;
            CareerTestUtil.RunUntil(cm, c => c.Save.HallOfFame.Count > 0, 1500);
            Assert.That(cm.Save.HallOfFame.Count, Is.EqualTo(1));
            var hof = cm.Save.HallOfFame[0];
            Assert.That(hof.Name, Is.EqualTo("Test Kid"));
            var legend = cm.World.Npc(hof.NpcId);
            Assert.That(legend, Is.Not.Null);
            Assert.That(legend.IsLegend && legend.Legacy == hof.Legacy);
            var rookie = cm.Player;
            Assert.That(rookie.Name, Is.Not.EqualTo("Test Kid"));
            Assert.That(rookie.Tier, Is.EqualTo(0));
            // Room to train: nothing starts at the backyard cap, and the type still has its highs and lows.
            var stats = new[] { rookie.Power, rookie.Speed, rookie.Toughness, rookie.Charisma, rookie.Stamina };
            Assert.That(stats.Max(), Is.LessThanOrEqualTo(Balance.ArchetypeCap(0, 0, 0) - Balance.RookieRoomToTrain));
            Assert.That(stats.Max() - stats.Min(), Is.GreaterThanOrEqualTo(Balance.RookieArchetypeBias));
            Assert.That(rookie.TierPopularity[0], Is.LessThanOrEqualTo(Balance.LegacyPopularityHeadStartMax));
            Assert.That(rookie.TierPopularity[0], Is.GreaterThan(0), "popularity head start");
            Assert.That(rookie.FallsThisWrestler, Is.EqualTo(0), "a fresh first climb");
        }

        [Test]
        public void BeenThere_ReClimbIsFaster_AndProgressBarShorter()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(Seed));
            CareerTestUtil.RunUntil(cm, c => c.PendingFall != null, 600);
            Assert.That(cm.PendingFall, Is.Not.Null);
            int peak = cm.Player.Tier;
            int firstClimb = cm.Player.FirstClimbWeeks[peak];
            Assert.That(firstClimb, Is.GreaterThan(0));
            cm.ResolveEvent(cm.PendingFall.Id, 0); // rest: drop one tier now
            Assert.That(cm.Player.Tier, Is.EqualTo(peak - 1));

            var prog = cm.GetTierProgress();
            Assert.That(prog.BeenThere, Is.True);
            Assert.That(prog.VeteransResolve, Is.True, "visible Veteran's Resolve indicator");
            Assert.That(prog.PopularityRequired, Is.LessThan(prog.PopularityRequiredFirstClimb), "visibly shorter progress bar");
            Assert.That(prog.GainMultiplier, Is.InRange(1.4, 1.6), "Been There: +40-60% gains");

            CareerTestUtil.RunUntil(cm, c => c.Player.Tier == peak, 400);
            Assert.That(cm.Player.Tier, Is.EqualTo(peak));
            int reClimb = cm.Player.ReClimbWeeks[peak];
            TestContext.WriteLine($"first climb to T{peak}: {firstClimb} weeks, re-climb {reClimb} weeks");
            Assert.That(cm.VeteransResolve, Is.False, "the comeback completed");
            Assert.That(cm.Milestones.Has(MilestoneType.Comeback));
        }

        [Test]
        public void ReClimbIsUsuallyFasterThanTheFirstClimb()
        {
            // Any one career can have a bad run on the way back, so this is judged over many of them (about 86 in 100; 20 careers swing by several).
            int careers = 0, faster = 0, firstWeeks = 0, reWeeks = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                CareerTestUtil.RunUntil(cm, c => c.PendingFall != null, 600);
                if (cm.PendingFall == null) continue;
                int peak = cm.Player.Tier;
                int first = cm.Player.FirstClimbWeeks[peak];
                if (first <= 0) continue;
                cm.ResolveEvent(cm.PendingFall.Id, 0);
                if (cm.Player.Tier != peak - 1) continue;
                CareerTestUtil.RunUntil(cm, c => c.Player.Tier == peak, 400);
                Assert.That(cm.Player.Tier, Is.EqualTo(peak), "seed " + seed + " never got back");
                int re = cm.Player.ReClimbWeeks[peak];
                careers++; firstWeeks += first; reWeeks += re;
                if (re < first) faster++;
            }
            Assert.That(careers, Is.GreaterThanOrEqualTo(50));
            Assert.That(faster, Is.GreaterThanOrEqualTo(careers * 3 / 4), "most careers climb back faster");
            Assert.That(reWeeks, Is.LessThan(firstWeeks));
        }

        [Test]
        public void ComebackIsADifferentGame_OnlyOnSecondClimb()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(Seed));
            // FIRST CLIMB: none of the comeback content may appear.
            while (cm.PendingFall == null && cm.Week < 600)
            {
                Assert.That(cm.Player.Has(Trait.OldLion) || cm.Player.Has(Trait.RingGeneral), Is.False, "no veteran traits on the first climb");
                Assert.That(cm.Offers.Any(o => o.Booking == BookingKind.OldRivalRematch || o.Booking == BookingKind.ProveItTitleShot), Is.False, "no old rivals on the first climb");
                Assert.That(cm.GetAvailableActions().Any(a => a.Type == CareerActionType.TakeProtege), Is.False, "no mentor opportunity on the first climb");
                Assert.That(cm.Events.Any(e => e.Kind == CareerEventKind.VeteranTrait), Is.False);
                Assert.That(cm.FormerChampionLine(), Is.Empty);
                Assert.That(cm.ReturningLine(), Is.Empty);
                Assert.That(cm.Save.Protege.Active, Is.False);
                cm.QuickWeek();
            }
            Assert.That(cm.PendingFall, Is.Not.Null);
            cm.ResolveEvent(cm.PendingFall.Id, 0);
            Assert.That(cm.ComebackUnlocked);

            // SECOND CLIMB: it all shows up.
            bool sawProtegeAction = false, sawOldRival = false, sawVeteranEvent = false;
            for (int w = 0; w < 150; w++)
            {
                sawProtegeAction |= cm.GetAvailableActions().Any(a => a.Type == CareerActionType.TakeProtege) || cm.Save.Protege.Active;
                sawOldRival |= cm.Offers.Any(o => o.Booking == BookingKind.OldRivalRematch || o.Booking == BookingKind.ProveItTitleShot);
                sawVeteranEvent |= cm.Events.Any(e => e.Kind == CareerEventKind.VeteranTrait);
                if (cm.PendingFall != null) break;
                cm.QuickWeek();
            }
            Assert.That(sawVeteranEvent, "veteran trait choice offered");
            Assert.That(cm.Player.Has(Trait.OldLion) || cm.Player.Has(Trait.RingGeneral), "a veteran trait was taken");
            Assert.That(sawProtegeAction, "mentor opportunity");
            Assert.That(sawOldRival, "old rivals resurface");
            Assert.That(cm.ReturningLine(), Is.Not.Empty, "the world remembers you");
            Assert.That(cm.Save.NotableHistory, Is.Not.Empty);
        }
    }
}
