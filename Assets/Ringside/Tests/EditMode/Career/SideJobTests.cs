using System;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    public class SideJobTests
    {
        [Test]
        public void TheSpotShow_IsOnlyOnTheDeskNowAndThen()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                var cm = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                int last = -100, shown = 0, weeks = 150;
                for (int w = 0; w < weeks; w++)
                {
                    cm.QuickWeek();
                    var spot = cm.Offers.FirstOrDefault(o => o.IsSafetyNet);
                    if (spot == null || spot.CreatedWeek == last) continue;
                    Assert.That(spot.CreatedWeek - last, Is.GreaterThanOrEqualTo(Balance.SpotShowGapWeeks), "seed " + seed);
                    last = spot.CreatedWeek;
                    shown++;
                }
                Assert.That(shown, Is.LessThanOrEqualTo(weeks / Balance.SpotShowGapWeeks + 1));
            }
        }

        [Test]
        public void TheCardShownForTheWeek_IsTheMatchThatWeekBooks()
        {
            int compared = 0, differ = 0;
            string where = "";
            for (int seed = 1; seed <= 10; seed++)
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                var cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 110; w++)
                {
                    if (cm.PendingFall != null) { cm.QuickWeek(); if (cm.PendingMatch != null) cm.SimulatePendingMatch(); continue; }
                    while (cm.PendingFall == null && cm.Events.Count > 0) cm.ResolveEvent(cm.Events[0].Id, 0);
                    if (cm.PendingMatch != null) { cm.SimulatePendingMatch(); continue; }
                    if (cm.PendingFall != null) continue;
                    var card = cm.CardThisWeek();
                    if (cm.IsInjured) { Assert.That(card, Is.Null); cm.Rehab(); continue; }
                    if (w % 2 == 0) cm.Presence(); else cm.Train((StatType)(w / 2 % 5));
                    var pm = cm.PendingMatch;
                    compared++;
                    bool same = card == null ? pm == null : pm != null && card.Label == (pm.IsShowdown ? "" : pm.Label) && card.OpponentName == (pm.IsShowdown ? "" : pm.OpponentName)
                        && card.IsTitle == pm.IsTitleMatch && card.IsTag == pm.IsTag && card.IsTournament == pm.IsTournament;
                    if (!same) { differ++; where += " s" + seed + "w" + cm.Week + (w % 2 == 0 ? "P " : "T ") + (card == null ? "none" : card.Label + "/" + card.OpponentName) + "->" + (pm == null ? "none" : pm.Label + "/" + pm.OpponentName) + ";"; }
                    if (pm != null) cm.SimulatePendingMatch();
                }
            }
            TestContext.Progress.WriteLine("CARD " + differ + " of " + compared + where);
            Assert.That(compared, Is.GreaterThan(500));
            Assert.That(differ, Is.EqualTo(0), where);
        }

        [Test]
        public void TheCard_ChangesNothing_AndSurvivesALoadOfALongCareer()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(5));
            for (int w = 0; w < 200; w++) cm.QuickWeek();
            while (cm.PendingFall != null || cm.IsInjured) cm.QuickWeek();
            int week = cm.Week, log = cm.Save.History.Count, matches = cm.Save.MatchHistory.Count, money = cm.Player.Money;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var card = cm.CardThisWeek();
            TestContext.Progress.WriteLine("CARDMS " + timer.ElapsedMilliseconds);
            Assert.That(new[] { cm.Week, cm.Save.History.Count, cm.Save.MatchHistory.Count, cm.Player.Money }, Is.EqualTo(new[] { week, log, matches, money }));
            var again = CareerManager.Load(cm.Save, CareerTestUtil.Options(5)).CardThisWeek();
            Assert.That(again?.OpponentName, Is.EqualTo(card?.OpponentName));
        }
    }
}
