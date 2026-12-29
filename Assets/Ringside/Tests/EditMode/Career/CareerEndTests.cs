using System.Linq;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;
using Ringside.Walk;

namespace Ringside.Tests.Career
{
    public class CareerEndTests
    {
        [Test]
        public void TheFinalMatchIsBig_AndTheNextRookieLooksNew()
        {
            int finals = 0, told = 0, rivals = 0, rookies = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var o = CareerTestUtil.Options(seed);
                o.InteractiveMatches = true;
                o.EventPolicy = e => e.Kind == CareerEventKind.FinalMatchDecision ? 0 : e.SafeOptionIndex;
                var cm = CareerManager.NewCareer(o);
                for (int w = 0; w < 260; w++)
                {
                    if (cm.PendingMatch != null) { cm.SimulatePendingMatch(); continue; }
                    var start = cm.GetAvailableActions().FirstOrDefault(a => a.Type == CareerActionType.StartFinalRun);
                    if (w > 150 && start != null && cm.PendingFall == null) { cm.Perform(start); if (cm.PendingMatch != null) cm.SimulatePendingMatch(); continue; }
                    var look = cm.Player.Look;
                    int generation = cm.Save.Generation;
                    bool last = cm.Save.FinalRun.Active && cm.PendingFall == null && cm.Offers.Count == 0 && cm.Events.Count == 0 && cm.CardThisWeek() is { IsFinal: true };
                    if (last)
                    {
                        string said = WalkTalks.People(cm, WalkPlace.Office).Where(p => p.Id == "promoter")
                            .Select(p => WalkTalks.For(cm, new WalkSpot { Kind = p.Kind, PersonId = p.Id, X = p.X }).Text).First();
                        Assert.That(said, Does.Contain("the last match of your career"));
                        Assert.That(said, Does.Not.Contain("grudge"));
                        told++;
                    }
                    cm.QuickWeek();
                    var pm = cm.PendingMatch;
                    if (pm != null && pm.IsFinalMatch)
                    {
                        finals++;
                        foreach (var p in WalkTalks.ShowNightPeople(cm, pm))
                            Assert.That(WalkTalks.ShowNight(cm, pm, p.Id).Text, Does.Not.Contain("{").And.Not.Contain("grudge"));
                        Assert.That(pm.Config.Showdown, Is.True);
                        Assert.That(pm.Config.Stakes, Is.EqualTo(Stakes.Grudge).Or.EqualTo(Stakes.Title));
                        if (pm.OpponentId == cm.Save.Rival.NpcId || cm.Save.Rivalries.Any(r => r.OpponentId == pm.OpponentId)) rivals++;
                    }
                    if (cm.Save.Generation > generation)
                    {
                        rookies++;
                        Assert.That(cm.Player.Look, Is.Not.SameAs(look));
                        Assert.That(cm.Player.Look.Custom, Is.True);
                        if (look != null && look.Custom) Assert.That(cm.Player.Look.Primary, Is.Not.EqualTo(look.Primary));
                        Assert.That(cm.CanChangeLook, Is.True);
                        cm.SetLook(new LookChoice { Custom = true, Head = 2 });
                        Assert.That(cm.Player.Look.Head, Is.EqualTo(2));
                        break;
                    }
                }
            }
            Assert.That(finals, Is.GreaterThan(5));
            Assert.That(told, Is.GreaterThan(0), "told " + told);
            Assert.That(rivals, Is.GreaterThanOrEqualTo(finals - 1));
            Assert.That(rookies, Is.GreaterThan(5));
        }
    }
}
