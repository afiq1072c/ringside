using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class StakesTests
    {
        static CareerManager Play(int seed, bool careless, int weeks)
        {
            var o = CareerTestUtil.Options(seed);
            o.QualityOverride = null;
            var cm = CareerManager.NewCareer(o);
            for (int i = 0; i < weeks; i++)
            {
                if (!careless || cm.PendingFall != null) { cm.QuickWeek(); continue; }
                // Never trains, never rests: takes whatever is offered.
                var offer = cm.GetAvailableActions().FirstOrDefault(a => a.Type == CareerActionType.AcceptOffer);
                if (offer != null) cm.Perform(offer); else cm.Presence();
            }
            return cm;
        }

        [Test]
        public void CarelessPlayCosts_AndCarefulPlayStillGetsThere()
        {
            const int careers = 16;
            int carefulTop = 0, carelessTop = 0, sentDown = 0;
            for (int seed = 1; seed <= careers; seed++)
            {
                var careful = Play(seed, false, 200);
                var careless = Play(seed, true, 200);
                if (careful.Player.HighestTier == Balance.MaxTier) carefulTop++;
                if (careless.Player.HighestTier == Balance.MaxTier) carelessTop++;
                sentDown += careless.Save.History.Count(e => e.Detail.Contains("Go and win somewhere smaller"));
                Assert.That(careless.GetAvailableActions(), Is.Not.Empty, "never a dead end");
            }
            TestContext.WriteLine($"reached the top: careful {carefulTop}, careless {carelessTop} of {careers}; sent down {sentDown}");
            Assert.That(carefulTop, Is.GreaterThanOrEqualTo(careers * 3 / 4));
            Assert.That(carelessTop, Is.LessThanOrEqualTo(careers / 2));
            Assert.That(sentDown, Is.GreaterThan(0));
        }

        [Test]
        public void ASeasonGoalWithADeadlineRunsFromTheFirstWeek()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(3));
            Assert.That(cm.Season.Active, Is.True);
            Assert.That(cm.SeasonTask(), Is.Not.Empty);
            Assert.That(cm.SeasonWeeksLeft, Is.EqualTo(Balance.SeasonWeeks));
            for (int i = 0; i < 100; i++)
            {
                cm.QuickWeek();
                if (cm.Season.Active) Assert.That(cm.SeasonWeeksLeft, Is.InRange(1, Balance.SeasonWeeks));
            }
            Assert.That(cm.Season.Met + cm.Season.Missed, Is.GreaterThan(3));
        }
        /// <summary>Twelve straight losses on the record at level 2, then one more week with a match in it.</summary>
        static CareerManager AfterALosingRun(int seed, int popularity, out int tier)
        {
            tier = 0;
            var cm = Play(seed, false, 0);
            for (int i = 0; i < 150 && cm.Player.Tier < 2; i++) cm.QuickWeek();
            if (cm.Player.Tier < 2 || cm.PendingFall != null) return null;
            var s = cm.Save;
            tier = cm.Player.Tier;
            s.CurrentTitleId = ""; s.CurrentTagTitleId = "";
            s.LastSentDownWeek = -1000; s.LastChance = false;
            s.Player.TierPopularity[tier] = popularity;
            s.Player.WeekEnteredTier = 0;
            for (int i = 0; i < Balance.FormMatches; i++)
                s.MatchHistory.Add(new MatchRecord { Week = s.Week, Tier = tier, PlayerName = s.Player.Name, Won = false });
            int n = s.MatchHistory.Count;
            for (int i = 0; i < 6 && s.MatchHistory.Count == n; i++) cm.QuickWeek();
            return s.MatchHistory.Count > n ? cm : null;
        }

        [Test]
        public void APopularWrestlerInBadForm_GetsOneLastMatch_NotTheSack()
        {
            int popular = 0, unpopular = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var cm = AfterALosingRun(seed, 90, out int tier);
                if (cm != null && cm.Player.Tier == tier && cm.OnLastChance)
                {
                    popular++;
                    int n = cm.Save.MatchHistory.Count;
                    for (int i = 0; i < 8 && cm.OnLastChance; i++) cm.QuickWeek();
                    if (cm.Save.MatchHistory.Count > n && cm.Save.MatchHistory[n].Won) Assert.That(cm.Player.Tier, Is.EqualTo(tier), "seed " + seed);
                }
                var other = AfterALosingRun(seed, 30, out int t2);
                if (other != null && other.Player.Tier < t2) unpopular++;
            }
            Assert.That(popular, Is.GreaterThan(5));
            Assert.That(unpopular, Is.GreaterThan(5));
        }

        [Test]
        public void ThePopular_AreNeverFiredWithoutTheirLastMatch()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var cm = Play(seed, false, 0);
                for (int w = 0; w < 200; w++)
                {
                    int tier = cm.Player.Tier;
                    bool warned = cm.OnLastChance, popular = cm.Player.TierPopularity[tier] >= Balance.FormPopularSafe + 10;
                    int logged = cm.Save.History.Count(e => e.Detail.Contains("Go and win somewhere smaller"));
                    cm.QuickWeek();
                    if (cm.Save.History.Count(e => e.Detail.Contains("Go and win somewhere smaller")) > logged && popular)
                        Assert.That(warned, Is.True, "seed " + seed + " week " + cm.Week);
                }
            }
        }
    }
}
