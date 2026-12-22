using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class BookerTests
    {
        static CareerManager Run(int seed, int weeks, List<CareerLogEntry> log)
        {
            var o = CareerTestUtil.Options(seed);
            o.QualityOverride = null;
            var cm = CareerManager.NewCareer(o);
            cm.OnLog += log.Add;
            for (int i = 0; i < weeks; i++) cm.QuickWeek();
            return cm;
        }

        [Test]
        public void TheMiddleOfACareer_IsNeverFlatForLong_AndSmallEventsDoNotRepeat()
        {
            double total = 0;
            const int careers = 16;
            for (int seed = 1; seed <= careers; seed++)
            {
                var log = new List<CareerLogEntry>();
                var cm = Run(seed, 80, log);
                var big = log.Where(e => e.Type == "TITLE_WIN" || e.Type == "TITLE_LOSS" || e.Type == "TITLE_VACATED" || e.Type == "TIER_UP" || e.Type == "TIER_DOWN"
                                         || e.Type == "FALL_CHOICE" || e.Type == "TOURNAMENT" || e.Type == "TOURNAMENT_WIN" || e.Type == "BOOKER" || e.Type == "GRUDGE"
                                         || e.Type == "INJURY" || e.Type == "STABLE" || e.Type == "EARNED_SHOT" || e.Type == "TITLE_DEFENSE" || e.Type == "GOAL_DONE")
                             .Select(e => e.Week).Where(w => w >= 30).ToList();
                int prev = 30, worst = 0;
                foreach (var w in big.Concat(new[] { 80 })) { if (w - prev > worst) worst = w - prev; prev = w; }
                total += worst;
                Assert.That(log.Count(e => e.Type == "EVENT" && e.Detail.StartsWith("A Hand Extended")), Is.LessThanOrEqualTo(Balance.HandshakeLifetime));
                foreach (var t in cm.Save.Tallies.Where(t => t.Key.StartsWith("flavor.")))
                    Assert.That(t.Count, Is.LessThanOrEqualTo(Balance.FlavorLifetime), t.Key);
            }
            Assert.That(total / careers, Is.LessThanOrEqualTo(10), "average longest quiet stretch, weeks 30 to 80");
        }

        [Test]
        public void NoTwoWrestlersShareAPartOfTheirName()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                var cm = Run(seed, 250, new List<CareerLogEntry>());
                var generated = cm.World.Roster.Where(n => string.IsNullOrEmpty(n.TemplateId)).ToList();
                var firsts = generated.Select(n => n.Name.Substring(0, n.Name.IndexOf('"')).Trim()).ToList();
                var nicks = generated.Select(n => n.Name.Split('"')[1]).ToList();
                var lasts = generated.Select(n => n.Name.Substring(n.Name.LastIndexOf('"') + 1).Trim()).ToList();
                Assert.That(firsts, Is.Unique);
                Assert.That(nicks, Is.Unique);
                Assert.That(lasts, Is.Unique);
                var me = cm.Player.Name.Split(' ');
                Assert.That(firsts, Does.Not.Contain(me[0]));
                Assert.That(lasts, Does.Not.Contain(me[me.Length - 1]));
            }
        }

        [Test]
        public void ContenderSeriesAreBestOfThree()
        {
            var log = new List<CareerLogEntry>();
            for (int seed = 1; seed <= 12; seed++) Run(seed, 200, log);
            Assert.That(log.Any(e => e.Type == "BOOKER" && e.Detail.StartsWith("Contender series won")), Is.True);
            Assert.That(log.Any(e => e.Type == "MATCH" && e.Detail.Contains(Balance.LabelSeries + ", match 4")), Is.False);
        }
    }
}
