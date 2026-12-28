using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    /// <summary>Infinite career, no-spiral floors, offers, contracts, determinism, interactive matches.</summary>
    public class CareerLoopTests
    {
        [Test]
        public void InfiniteCareer_500Weeks_NeverDeadEnds()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(777));
            for (int w = 0; w < 500; w++)
            {
                var actions = cm.GetAvailableActions();
                Assert.That(actions.Count, Is.GreaterThanOrEqualTo(1), "week " + cm.Week + ": the player always has a next move");
                if (cm.PendingFall == null)
                    Assert.That(actions.Any(a => a.Type == CareerActionType.Rest), "rest is always on the safety-net list");
                int week = cm.Week;
                cm.QuickWeek();
                Assert.That(cm.Week, Is.GreaterThan(week), "the calendar always rolls");
            }
            Assert.That(cm.Week, Is.GreaterThanOrEqualTo(500));
            Assert.That(cm.Save.MatchHistory.Count, Is.GreaterThan(250));
            Assert.That(cm.Player.HighestTier, Is.EqualTo(3).Or.GreaterThan(0));
        }

        [Test]
        public void NoSpirals_FloorsHold_Over10000Weeks()
        {
            // Harsh difficulty and a sim that makes the player lose 80% of matches: floors must still hold.
            var o = CareerTestUtil.Options(31337, 2.0, Difficulty.Harsh);
            var rng = new Random(9);
            o.SimOverride = cfg => CareerTestUtil.Result(cfg, rng.NextDouble() < 0.2);
            var cm = CareerManager.NewCareer(o);
            int maxStreakNatural = 0;
            for (int w = 0; w < 10000; w++)
            {
                cm.QuickWeek();
                var p = cm.Player;
                Assert.That(p.Confidence, Is.GreaterThanOrEqualTo(Balance.ConfidenceFloor), "confidence floor");
                Assert.That(p.TierPopularity[p.Tier], Is.GreaterThanOrEqualTo(Balance.PopularityFloor), "popularity floor");
                Assert.That(p.Prestige, Is.GreaterThanOrEqualTo(Balance.PrestigeFloor), "prestige floor");
                Assert.That(p.Tier, Is.InRange(0, 3));
                Assert.That(cm.GetAvailableActions().Count, Is.GreaterThanOrEqualTo(1));
                maxStreakNatural = Math.Max(maxStreakNatural, p.LosingStreak);
            }
            Assert.That(maxStreakNatural, Is.GreaterThan(Balance.CareerStreakBreakerAt), "the forced-loss sim should have produced streaks");
        }

        [Test]
        public void NoSpirals_RealSim_Harsh_10000Weeks()
        {
            // The longest run in 10,000 weeks is a matter of luck in any one career, so four of them: usually short, never endless.
            var longest = new List<int>();
            foreach (int seed in new[] { 4040, 4057, 4074, 4091 })
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed, 2.5, Difficulty.Harsh));
                int maxLosing = 0;
                for (int w = 0; w < 10000; w++)
                {
                    cm.QuickWeek();
                    var p = cm.Player;
                    Assert.That(p.Confidence, Is.GreaterThanOrEqualTo(Balance.ConfidenceFloor));
                    Assert.That(p.TierPopularity[p.Tier], Is.GreaterThanOrEqualTo(Balance.PopularityFloor));
                    Assert.That(p.Prestige, Is.GreaterThanOrEqualTo(Balance.PrestigeFloor));
                    maxLosing = Math.Max(maxLosing, p.LosingStreak);
                }
                TestContext.WriteLine($"10,000 weeks: {cm.Save.MatchHistory.Count} matches, longest losing streak {maxLosing}, generations {cm.Save.Generation + 1}, falls {cm.Save.FallCycleCount}");
                longest.Add(maxLosing);
                Assert.That(maxLosing, Is.LessThanOrEqualTo(Balance.CareerStreakBreakerAt + 12), "the career streak-breaker keeps losing runs short");
            }
            Assert.That(longest.Average(), Is.LessThanOrEqualTo(Balance.CareerStreakBreakerAt + 8), "and they are usually shorter than that");
        }

        [Test]
        public void StreakBreaker_SoftensOpponents_AfterLosingRun()
        {
            var o = CareerTestUtil.Options(5150, 2.5, Difficulty.Harsh);
            int losses = 0;
            o.SimOverride = cfg => CareerTestUtil.Result(cfg, losses++ >= 6); // six straight losses, then normal
            var cm = CareerManager.NewCareer(o);
            var npcStat = new System.Collections.Generic.List<(double oppAvg, double npcAvg, int streak)>();
            for (int w = 0; w < 12; w++)
            {
                int streak = cm.Player.LosingStreak;
                var r = cm.QuickWeek();
                if (r.Match == null) continue;
                var opp = r.Match.Config.TeamB[0];
                var npc = cm.World.Npc(r.Match.OpponentId);
                if (npc != null && !r.Match.Tutorial && r.Match.Config.TeamB.Count == 1)
                    npcStat.Add((opp.StatAverage, npc.StatAverage(), streak));
            }
            var softened = npcStat.Where(x => x.streak >= Balance.CareerStreakBreakerAt).ToList();
            Assert.That(softened, Is.Not.Empty);
            foreach (var s in softened) Assert.That(s.oppAvg, Is.LessThan(s.npcAvg), "opponent softened during a losing run");
        }

        [Test]
        public void Offers_Max3_Expire1to2Weeks_SafetyNetOnlyWhenZero()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(2468));
            int safetyNets = 0;
            for (int w = 0; w < 500; w++)
            {
                int played = cm.Week;
                cm.QuickWeek();
                Assert.That(cm.Offers.Count, Is.LessThanOrEqualTo(Balance.MaxConcurrentOffers));
                foreach (var o in cm.Offers)
                {
                    int life = o.ExpiresWeek - o.CreatedWeek;
                    if (!o.Earned) Assert.That(life, Is.InRange(Balance.OfferExpiryMinWeeks, Balance.OfferExpiryMaxWeeks), o.Headline);
                    Assert.That(o.Description + o.Headline, Does.Not.Contain("%"), "offers never show odds");
                }
                var fresh = cm.Offers.Where(o => o.CreatedWeek == played).ToList();
                if (fresh.Any(o => o.IsSafetyNet))
                {
                    safetyNets++;
                    Assert.That(cm.Offers.Count, Is.EqualTo(1), "safety net fires ONLY when zero offers exist");
                }
                // The spot show is a side job: it fills an empty desk only when one has not been on it lately,
                // and never for a wrestler of the top two levels.
                if (fresh.Any(o => o.IsSafetyNet)) Assert.That(cm.Player.Tier, Is.LessThanOrEqualTo(Balance.SpotShowMaxPlayerTier));
                if (cm.Player.Tier <= Balance.SpotShowMaxPlayerTier && !cm.IsInjured && cm.PendingFall == null && cm.Week - 1 - cm.Save.LastSpotShowWeek >= Balance.SpotShowGapWeeks)
                    Assert.That(cm.Offers.Count, Is.GreaterThanOrEqualTo(1), "zero offers, none lately -> safety net");
                // No two pending contract offers from the same promotion.
                var dup = cm.Offers.Where(o => o.Kind == OfferKind.Contract).GroupBy(o => o.PromotionId).Any(g => g.Count() > 1);
                Assert.That(dup, Is.False);
            }
            Assert.That(safetyNets, Is.GreaterThan(0));
        }

        [Test]
        public void IndieSpot_BringsTheOpponentTheOfferNamed()
        {
            int taken = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                var cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 80; w++)
                {
                    var offer = cm.PendingMatch != null || cm.PendingFall != null || cm.IsInjured ? null : cm.Offers.FirstOrDefault(x => x.IsSafetyNet);
                    if (offer == null) { cm.QuickWeek(); continue; }
                    cm.AcceptOffer(offer.Id);
                    var pm = cm.PendingMatch;
                    if (pm == null || pm.OfferId != offer.Id) continue;
                    var named = cm.Save.World.Npc(offer.OpponentId);
                    if (named == null || named.InjuredWeeks > 0) continue;
                    Assert.That(pm.OpponentName, Is.EqualTo(offer.OpponentName));
                    taken++;
                }
            }
            Assert.That(taken, Is.GreaterThan(5));
        }

        [Test]
        public void WinningAContenderMatch_EarnsATitleShot()
        {
            int won = 0, earned = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                for (int w = 0; w < 300; w++)
                {
                    int matches = cm.Save.MatchHistory.Count;
                    string home = cm.Save.HomePromotionId;
                    cm.QuickWeek();
                    if (cm.Save.MatchHistory.Count == matches) continue;
                    var m = cm.Save.MatchHistory[cm.Save.MatchHistory.Count - 1];
                    if (m.Label != Balance.LabelContender || !m.Won || cm.Save.HomePromotionId != home) continue;
                    won++;
                    if (cm.Offers.Any(o => o.Earned && o.Booking == BookingKind.TitleShot)) earned++;
                }
            }
            Assert.That(won, Is.GreaterThan(0));
            Assert.That(earned, Is.EqualTo(won));
        }

        static CareerManager AtTier1(int seed)
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
            CareerTestUtil.RunUntil(cm, c => c.Player.Tier == 1 && c.Save.Contract.Active, 300);
            Assert.That(cm.Save.Contract.Active, Is.True);
            return cm;
        }

        [Test]
        public void Contract_Expiry_ReOffersWhenPerforming()
        {
            var cm = AtTier1(1357);
            var c = cm.Save.Contract;
            c.WeeksRemaining = 1;
            cm.Player.TierPopularity[1] = 50;
            cm.Save.Offers.Clear();
            cm.Rest();
            var re = cm.Offers.FirstOrDefault(o => o.IsReSign);
            Assert.That(re, Is.Not.Null, "performing: the promotion re-offers");
            Assert.That(re.PromotionId, Is.EqualTo(c.PromotionId));
            cm.AcceptOffer(re.Id);
            Assert.That(cm.Save.Contract.Active && cm.Save.Contract.WeeksRemaining > 0);
            Assert.That(cm.Player.Tier, Is.EqualTo(1));
        }

        [Test]
        public void Contract_Expiry_ReleasesWhenNotPerforming_SoftFall()
        {
            var cm = AtTier1(1357);
            cm.Save.Contract.WeeksRemaining = 1;
            cm.Save.Contract.WinsUnderContract = 0;
            cm.Player.TierPopularity[1] = 5;
            int falls = cm.Save.FallCycleCount;
            cm.Rest();
            Assert.That(CareerTestUtil.HasLog(cm, "RELEASE"));
            Assert.That(cm.Player.Tier, Is.EqualTo(0), "release = soft fall one tier");
            Assert.That(cm.Save.FallCycleCount, Is.EqualTo(falls), "a release is not a full Fall");
            Assert.That(cm.GetAvailableActions().Count, Is.GreaterThan(0));
        }

        [Test]
        public void Contract_EarlyBreak_PrestigeHitAndCooldown()
        {
            var cm = AtTier1(1357);
            var c = cm.Save.Contract;
            c.WeeksRemaining = 8;
            string old = c.PromotionId;
            var other = PresetWrestlers.PromotionsAt(1).First(p => p.Id != old);
            cm.Save.Offers.Clear();
            cm.Save.Offers.Add(new Offer { Id = "x1", Kind = OfferKind.Contract, PromotionId = other.Id, PromotionName = other.Name, Tier = 1, ContractWeeks = 10, CreatedWeek = cm.Week, ExpiresWeek = cm.Week + 2, Headline = "test" });
            cm.Player.Injury.WeeksRemaining = 3; // no match this week: isolate the prestige change
            double before = cm.Player.Prestige;
            cm.AcceptOffer("x1");
            Assert.That(cm.Player.Prestige, Is.EqualTo(Math.Max(0, before - Balance.ContractBreakPrestigeHit)).Within(1e-9));
            Assert.That(cm.Save.Cooldowns.Any(x => x.PromotionId == old && x.UntilWeek > cm.Week));
            Assert.That(cm.Save.HomePromotionId, Is.EqualTo(other.Id));
            // No offers from the jilted promotion during the cooldown.
            for (int w = 0; w < Balance.ContractBreakCooldownWeeks - 2; w++)
            {
                cm.QuickWeek();
                Assert.That(cm.Offers.Any(o => o.Kind == OfferKind.Contract && o.PromotionId == old && !o.IsReSign), Is.False);
            }
        }

        [Test]
        public void SameSeedSameActions_SameCareer()
        {
            string Run()
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(8080));
                for (int w = 0; w < 120; w++) cm.QuickWeek();
                return CareerTestUtil.Json.Serialize(cm.Save);
            }
            Assert.That(Run(), Is.EqualTo(Run()));
        }

        [Test]
        public void SaveLoad_ContinuesIdentically()
        {
            var a = CareerManager.NewCareer(CareerTestUtil.Options(6060));
            for (int w = 0; w < 60; w++) a.QuickWeek();
            var b = CareerManager.Load(CareerTestUtil.Clone(a.Save), CareerTestUtil.Options(6060));
            for (int w = 0; w < 60; w++) { a.QuickWeek(); b.QuickWeek(); }
            Assert.That(CareerTestUtil.Json.Serialize(b.Save), Is.EqualTo(CareerTestUtil.Json.Serialize(a.Save)));
        }

        [Test]
        public void InteractiveMatch_PausesWeek_UntilUiCompletesIt()
        {
            var o = CareerTestUtil.Options(4444);
            o.InteractiveMatches = true;
            var cm = CareerManager.NewCareer(o);
            var r = cm.Train(StatType.Power);
            Assert.That(r.AwaitingMatch, Is.True);
            var pm = cm.PendingMatch;
            Assert.That(pm, Is.Not.Null);
            Assert.That(pm.IsTutorialMatch, Is.True, "the first career match is the tutorial");
            Assert.That(cm.GetAvailableActions(), Is.Empty);
            int week = cm.Week;
            var result = new MatchSimulator(pm.Config).RunToEnd(); // the UI plays it visually
            var done = cm.CompleteMatch(result);
            Assert.That(cm.Week, Is.EqualTo(week + 1));
            Assert.That(done.Match, Is.Not.Null);
            Assert.That(done.Match.Seed, Is.EqualTo(pm.Config.Seed));
            Assert.That(done.Match.Tutorial, Is.True);
            Assert.That(cm.PendingMatch, Is.Null);
            // Replay = same config + seed.
            var replay = cm.BuildReplay(done.Match.Index).RunToEnd();
            Assert.That(replay.WinningTeam, Is.EqualTo(result.WinningTeam));
            Assert.That(replay.Ticks, Is.EqualTo(result.Ticks));
            // Second match is not the tutorial.
            cm.Train(StatType.Speed);
            if (cm.PendingMatch != null) Assert.That(cm.PendingMatch.IsTutorialMatch, Is.False);
        }

        [Test]
        public void SkipTime_CollectsWhatDidIMiss()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(1212));
            for (int w = 0; w < 10; w++) cm.QuickWeek();
            cm.ClearMissedEvents();
            int week = cm.Week;
            cm.SkipTime(4);
            Assert.That(cm.Week, Is.EqualTo(week + 4));
            Assert.That(cm.MissedEvents.Count, Is.GreaterThan(0));
        }

        [Test]
        public void TierIntro_ShownOncePerTier()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(3131));
            Assert.That(cm.PendingTierIntro, Is.Not.Null);
            Assert.That(cm.PendingTierIntro.Tier, Is.EqualTo(0));
            cm.AcknowledgeTierIntro();
            CareerTestUtil.RunUntil(cm, c => c.Player.Tier == 1, 300);
            Assert.That(cm.PendingTierIntro, Is.Not.Null);
            Assert.That(cm.PendingTierIntro.Tier, Is.EqualTo(1));
            Assert.That(cm.PendingTierIntro.WhyItMatters, Is.Not.Empty);
            Assert.That(CareerTestUtil.Logs(cm, "TIER_INTRO").Count(e => e.Detail.StartsWith(cm.PendingTierIntro.PromotionName)), Is.EqualTo(1));
        }

        [Test]
        public void Milestones_FireOnce()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5555, 5.0));
            CareerTestUtil.RunUntil(cm, c => c.Player.Matches >= 101, 400);
            Assert.That(cm.Milestones.Has(MilestoneType.HundredthMatch));
            Assert.That(cm.Milestones.Has(MilestoneType.FirstFiveStar));
            Assert.That(cm.Save.Milestones.Count(m => m.Type == MilestoneType.FirstFiveStar), Is.EqualTo(1));
            Assert.That(CareerTestUtil.HasLog(cm, "MILESTONE", "100th Match"));
        }
        [Test]
        public void NobodyGetsHurtEarly_AndOddFinishesDoNotComeInBunches()
        {
            int odd = 0, hurt = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                for (int i = 0; i < 60; i++)
                {
                    while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, 0);
                    cm.QuickWeek();
                }
                foreach (var e in CareerTestUtil.Logs(cm, "INJURY"))
                {
                    Assert.That(e.Week, Is.GreaterThan(Balance.InjuryFreeWeeks), "seed " + seed);
                    hurt++;
                }
                // Fresh bodies are never hurt twice close together.
                var ring = CareerTestUtil.Logs(cm, "INJURY").FindAll(e => e.Detail.StartsWith("Injured in the ring"));
                for (int i = 1; i < ring.Count; i++) Assert.That(ring[i].Week - ring[i - 1].Week, Is.GreaterThanOrEqualTo(Balance.InjuryGapWeeks), "seed " + seed);
                var finishes = cm.Save.MatchHistory.FindAll(m => m.Finish == FinishType.CountOut || m.Finish == FinishType.Disqualification);
                odd += finishes.Count;
                for (int i = 1; i < finishes.Count; i++)
                    Assert.That(finishes[i].Week - finishes[i - 1].Week, Is.GreaterThanOrEqualTo(Balance.IrregularGapWeeks), "seed " + seed);
                Assert.That(finishes.Select(m => m.OpponentId).Distinct().Count(), Is.EqualTo(finishes.Count), "seed " + seed);
            }
            Assert.That(odd, Is.GreaterThan(20), "still happens");
            Assert.That(hurt, Is.GreaterThan(0), "injuries still happen later");
        }
    }
}
