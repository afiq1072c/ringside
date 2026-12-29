using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;
using Ringside.Tests.Career;

namespace Ringside.Tests.Sim
{
    public class PlayerChoiceTests
    {
        /// <summary>An opponent who lives on speed: the right call is the leg, striking him is the wrong one.</summary>
        static MatchConfig SpeedyOpponent(GamePlan plan, int seed = 1)
        {
            var me = WrestlerSnapshot.Uniform("Me", 50);
            var him = WrestlerSnapshot.Uniform("Him", 50, Archetype.HighFlyer);
            him.Speed = 66; him.Toughness = 62; him.Stamina = 46; him.Power = 40;
            var c = MatchConfig.Singles(me, him, 1, seed);
            c.PlanA = plan;
            return c;
        }

        [Test]
        public void Fit_ReadsTheOpponentsWeakness()
        {
            var c = SpeedyOpponent(GamePlan.None);
            Assert.That(GamePlans.Fit(GamePlan.WorkLeg, c.TeamA, c.TeamB), Is.GreaterThan(0.5));
            Assert.That(GamePlans.Fit(GamePlan.StrikeFirst, c.TeamA, c.TeamB), Is.LessThan(-0.5));
            Assert.That(GamePlans.Fit(GamePlan.None, c.TeamA, c.TeamB), Is.EqualTo(0));
        }

        [Test]
        public void TheRightPlanBeatsNoPlan_AndTheWrongOneLoses()
        {
            double none = MonteCarloOdds.WinRateA(SpeedyOpponent(GamePlan.None), 2000);
            Assert.That(MonteCarloOdds.WinRateA(SpeedyOpponent(GamePlan.WorkLeg), 2000), Is.GreaterThan(none + 0.02));
            Assert.That(MonteCarloOdds.WinRateA(SpeedyOpponent(GamePlan.StrikeFirst), 2000), Is.LessThan(none - 0.02));
        }

        [Test]
        public void Scouting_DescribesTheOpponent_WithoutNamingAPlan()
        {
            var c = SpeedyOpponent(GamePlan.None);
            Assert.That(GamePlans.Best(c.TeamA, c.TeamB), Is.EqualTo(GamePlan.WorkLeg));
            Assert.That(GamePlans.Scouting(c), Does.StartWith(CornerTalk.Hole(GamePlan.WorkLeg, c)));
            foreach (string s in CornerTalk.AllLines(c.TeamB))
                foreach (var p in GamePlans.All) Assert.That(s.ToLowerInvariant(), Does.Not.Contain(GamePlans.Name(p).ToLowerInvariant()));
        }

        static MatchConfig Even(int matches, int gap = 0, int wear = 0)
        {
            var c = MatchConfig.Singles(WrestlerSnapshot.Uniform("Me", 50), WrestlerSnapshot.Uniform("Him", 50 + gap), 1, 7);
            c.CareerMatches = matches; c.OwnWear = wear;
            return c;
        }

        static string[] Heard(int gap, int wear) => Enumerable.Range(1, 12).Select(i => GamePlans.Scouting(Even(i, gap, wear))).ToArray();

        [Test]
        public void WithNoHole_TheCornerStillGivesAReasonToChoose_AndTurnsItsWords()
        {
            var level = Heard(0, 0); var ahead = Heard(-6, 0); var sore = Heard(0, 80);
            foreach (var set in new[] { level, ahead, sore })
            {
                Assert.That(set.Distinct().Count(), Is.GreaterThanOrEqualTo(5));
                for (int i = 1; i < set.Length; i++) Assert.That(set[i], Is.Not.EqualTo(set[i - 1]));
            }
            Assert.That(level.Intersect(ahead), Is.Empty, "level and better are different nights");
            Assert.That(level.Intersect(sore), Is.Empty, "a sore body comes first");
        }

        [Test]
        public void TheCorner_OnlyCallsYouTheFavourite_WhenTheRealOddsDo()
        {
            foreach (int gap in new[] { -20, -10, -6, -3, 0, 3, 8, 20 })
            {
                var c = Even(1, gap);
                double odds = MonteCarloOdds.Booked(c);
                foreach (string s in Heard(gap, 0))
                {
                    if (s.Contains("favourite") || s.Contains("You're better") || s.Contains("can't match you") || s.Contains("should beat"))
                        Assert.That(odds, Is.GreaterThan(Balance.OddsFavourite), gap + ": " + s);
                    if (s.Contains("underdog") || s.Contains("smart money") || s.Contains("Long odds"))
                        Assert.That(odds, Is.LessThan(Balance.OddsUnderdog), gap + ": " + s);
                }
            }
        }

        [Test]
        public void ASoreBody_IsNotSentIntoALongNight_AgainstGreatLungs()
        {
            var c = Even(3, 0, 80);
            c.TeamB[0].Stamina = 62; c.TeamB[0].Power = 38;
            Assert.That(GamePlans.Best(c.TeamA, c.TeamB), Is.EqualTo(GamePlan.None));
            Assert.That(Heard(0, 80), Does.Not.Contain(CornerTalk.Scouting(c)));
            Assert.That(Heard(0, 80).Any(s => CornerTalk.Scouting(c).StartsWith(s)), Is.False);
        }

        [Test]
        public void EveryCornerLine_IsFilledIn_ForOneAndForATeam()
        {
            var tag = MatchConfig.Tag(WrestlerSnapshot.Uniform("Me", 50), WrestlerSnapshot.Uniform("Pal", 50), WrestlerSnapshot.Uniform("Ann", 50), WrestlerSnapshot.Uniform("Bo", 50), 1, 1);
            foreach (var them in new[] { Even(1).TeamB, tag.TeamB })
                foreach (string s in CornerTalk.AllLines(them))
                {
                    Assert.That(s.IndexOfAny(new[] { '{', '}', '[', ']', '|' }), Is.EqualTo(-1), s);
                    Assert.That(s, Does.Match("^[A-Z].*[.]$"));
                    Assert.That(s.Length, Is.LessThanOrEqualTo(85), s);
                }
        }

        [Test]
        public void Debrief_SaysHowTheReadWent()
        {
            Assert.That(GamePlans.Debrief(SpeedyOpponent(GamePlan.WorkLeg)), Does.Contain("good read"));
            Assert.That(GamePlans.Debrief(SpeedyOpponent(GamePlan.StrikeFirst)), Does.Contain("wrong read"));
            Assert.That(GamePlans.Debrief(SpeedyOpponent(GamePlan.None)), Does.Contain("without a plan"));
        }

        [Test]
        public void PlansTradeStars()
        {
            var plain = SpeedyOpponent(GamePlan.None);
            var result = new MatchSimulator(plain).RunToEnd();
            double Stars(GamePlan p) => Ringside.Quality.MatchQualityScorer.Score(SpeedyOpponent(p), result, 50).Stars;
            Assert.That(Stars(GamePlan.GoForBroke), Is.GreaterThan(Stars(GamePlan.None)));
            Assert.That(Stars(GamePlan.WearDown), Is.LessThan(Stars(GamePlan.None)));
        }

        [Test]
        public void ThePlanIsAnnouncedOnce_AndCalledAtMostOnce()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var events = new MatchSimulator(SpeedyOpponent(GamePlan.WorkLeg, seed)).RunToEnd().Events
                    .Where(e => e.Type == MatchEventType.GamePlan).ToList();
                Assert.That(events.Count(e => e.Detail == "start"), Is.EqualTo(1));
                Assert.That(events.Count, Is.LessThanOrEqualTo(2));
                Assert.That(events.Any(e => e.Detail == "backfires"), Is.False);
            }
        }

        [Test]
        public void FavoriteMovesComeUpMoreOften()
        {
            int Count(bool favored)
            {
                int n = 0;
                for (int seed = 1; seed <= 40; seed++)
                {
                    var c = SpeedyOpponent(GamePlan.None, seed);
                    if (favored) c.TeamA[0].Favorites = new System.Collections.Generic.List<string> { "Dropkick" };
                    n += new MatchSimulator(c).RunToEnd().Events.Count(e => e.Type == MatchEventType.Move && e.Actor == 0 && e.MoveName == "Dropkick");
                }
                return n;
            }
            Assert.That(Count(true), Is.GreaterThan(Count(false) * 1.4));
        }

        [Test]
        public void EveryOfferedFavorite_ChangesSomeMatch()
        {
            foreach (Archetype arch in System.Enum.GetValues(typeof(Archetype)))
                foreach (var move in Moveset.Pickable)
                {
                    if (!Moveset.Offered(move, arch)) continue;
                    bool changed = false;
                    for (int seed = 1; seed <= 200 && !changed; seed++)
                    {
                        string Run(bool favored)
                        {
                            var c = SpeedyOpponent(GamePlan.None, seed);
                            c.TeamA[0].Archetype = arch;
                            if (favored) c.TeamA[0].Favorites = new System.Collections.Generic.List<string> { move.Name };
                            return string.Join(",", new MatchSimulator(c).RunToEnd().Events.Select(e => e.Tick + ":" + e.MoveName));
                        }
                        changed = Run(true) != Run(false);
                    }
                    Assert.That(changed, Is.True, arch + " " + move.Name + " does nothing");
                }
        }

        [Test]
        public void Favorites_AreCappedAndSurviveASave()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(3));
            Assert.That(cm.ToggleFavorite("Moonsault"), Is.True);
            Assert.That(cm.ToggleFavorite("DDT"), Is.True);
            Assert.That(cm.ToggleFavorite("Slam"), Is.True);
            Assert.That(cm.ToggleFavorite("Punch"), Is.False);
            var loaded = CareerManager.Load(CareerTestUtil.Clone(cm.Save));
            Assert.That(loaded.PlayerSnapshot().Favorites, Is.EquivalentTo(new[] { "Moonsault", "DDT", "Slam" }));
        }

        [Test]
        public void Forecast_NamesTheRealOpponent_AndChangesNothing()
        {
            var o = CareerTestUtil.Options(11);
            o.InteractiveMatches = true;
            var cm = CareerManager.NewCareer(o);
            cm.Train(StatType.Power); // the first week is the tutorial match
            cm.SimulatePendingMatch();
            string before = CareerTestUtil.Json.Serialize(cm.Save);
            var f = cm.ForecastTraining(CareerTestUtil.Json);
            Assert.That(f, Is.Not.Null);
            Assert.That(CareerTestUtil.Json.Serialize(cm.Save), Is.EqualTo(before));
            cm.Train(StatType.Speed);
            Assert.That(cm.PendingMatch.OpponentName, Is.EqualTo(f.OpponentName));
        }
    }
}
