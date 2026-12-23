using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Animation;
using Ringside.Sim;

namespace Ringside.Tests.Sim
{
    /// <summary>The four types fight differently, nobody wins more for it, and a match can end without the finisher.</summary>
    public class WrestlerStyleTests
    {
        static readonly Archetype[] Types = { Archetype.Powerhouse, Archetype.Technician, Archetype.HighFlyer, Archetype.Showman };

        static MatchConfig Match(int i, Archetype a, Archetype b, int tier, Stakes stakes = Stakes.Standard) =>
            MatchConfig.Singles(WrestlerSnapshot.Uniform("A" + i % 9, 60, a), WrestlerSnapshot.Uniform("B" + i % 7, 60, b), tier, 640000 + i, stakes);

        [Test]
        public void StyleData_NamesRealMovesAndSequences()
        {
            Assert.That(Balance.Styles.Length, Is.EqualTo(Types.Length));
            foreach (var s in Balance.Styles)
            {
                foreach (var move in s.Lean) { Assert.That(MoveCatalog.ByName(move.Key), Is.Not.Null, s.Name + ": " + move.Key); Assert.That(move.Value, Is.GreaterThanOrEqualTo(0)); }
                foreach (var r in s.Recipes) Assert.That(SequenceCatalog.Recipe(r.Key), Is.Not.Null, s.Name + ": sequence " + r.Key);
            }
        }

        [Test]
        public void EachType_HasItsOwnFavouriteMovesOnScreen_AndTheWhipLeadsForNobody()
        {
            var seen = Types.ToDictionary(t => t, t => new Dictionary<string, int>());
            for (int i = 0; i < 320; i++)
            {
                var cfg = Match(i, Types[i % 4], Types[i / 4 % 4], i / 16 % 4);
                var cut = FightCut.Build(cfg, t => MatchPacing.ClockSeconds(t, Balance.PaceScaleNormal));
                for (int t = 1; t <= cut.Ticks; t++)
                {
                    if (!cut.Shows(t)) continue;
                    foreach (var e in cut.EventsAt(t))
                    {
                        if (e.Type != MatchEventType.Move || e.Actor < 0 || e.MoveName == MoveCatalog.FinisherMoveId) continue;
                        var type = e.Actor < 2 ? Types[i % 4] : Types[i / 4 % 4];
                        string shown = MoveVariants.Pick(e.MoveName, type, t, e.Actor);
                        seen[type][shown] = seen[type].TryGetValue(shown, out int n) ? n + 1 : 1;
                    }
                }
            }
            var top = Types.ToDictionary(t => t, t => seen[t].OrderByDescending(m => m.Value).Take(5).Select(m => m.Key).ToList());
            foreach (var t in Types)
            {
                TestContext.WriteLine(t + ": " + string.Join(", ", top[t]));
                Assert.That(top[t][0], Is.Not.EqualTo(MoveCatalog.IrishWhip.Name), t.ToString());
                foreach (var other in Types) if (other != t) Assert.That(top[t].Intersect(top[other]).Count(), Is.LessThanOrEqualTo(2), t + " and " + other);
            }
        }

        [Test]
        public void NoType_WinsMoreThanItsShare_WithEqualStats()
        {
            foreach (var a in Types)
            {
                int won = 0; const int n = 1600;
                for (int i = 0; i < n; i++)
                {
                    bool swap = i % 2 == 1; var b = Types[i / 2 % 4]; int tier = i / 8 % 4;
                    var r = new MatchSimulator(swap ? Match(i, b, a, tier) : Match(i, a, b, tier)).RunToEnd();
                    if (r.WinningTeam == (swap ? 1 : 0)) won++;
                }
                TestContext.WriteLine($"{a}: {won * 100.0 / n:0.0}%");
                Assert.That(won / (double)n, Is.InRange(0.44, 0.56), a.ToString());
            }
        }

        [Test]
        public void PinFinishers_CanAlsoWinWithAHold_AtEveryLevel()
        {
            for (int tier = 0; tier < 4; tier++)
            {
                int tech = 0, others = 0; const int n = 400;
                for (int i = 0; i < n; i++)
                {
                    if (new MatchSimulator(Match(i, Archetype.Technician, Archetype.Technician, tier)).RunToEnd().FinishType == FinishType.Submission) tech++;
                    if (new MatchSimulator(Match(i, Archetype.Powerhouse, Archetype.Showman, tier)).RunToEnd().FinishType == FinishType.Submission) others++;
                }
                TestContext.WriteLine($"T{tier}: technicians {tech}, others {others} of {n}");
                Assert.That(tech, Is.GreaterThan(others));
                Assert.That(others, Is.InRange(1, n / 5), "now and then: their own finisher stays their finish");
            }
        }

        [Test]
        public void SurprisePins_ComeLate_AfterATease_AndSeldomInAMainEvent()
        {
            int standard = 0, title = 0; const int n = 1000;
            for (int i = 0; i < n; i++)
            {
                var r = new MatchSimulator(Match(i, Types[i % 4], Types[i / 4 % 4], i / 16 % 4)).RunToEnd();
                if (r.FinishType == FinishType.CountOut || r.FinishType == FinishType.Disqualification) continue;
                Assert.That(r.FinishName, Is.Not.Empty);
                bool finisher = r.Events.Any(e => e.Type == MatchEventType.Finisher && e.Tick == r.Ticks);
                Assert.That(finisher, Is.EqualTo(!r.SurpriseFinish), $"seed {i}");
                if (new MatchSimulator(Match(i, Types[i % 4], Types[i / 4 % 4], i / 16 % 4, Stakes.Title)).RunToEnd().SurpriseFinish) title++;
                if (!r.SurpriseFinish) continue;
                standard++;
                var pin = r.Events.Last(e => e.Type == MatchEventType.Pin);
                Assert.That(pin.Detail, Is.EqualTo(MatchSimulator.SurprisePin));
                Assert.That(MoveCatalog.ByName(pin.MoveName).IsBig, Is.True);
                Assert.That(r.FinishType, Is.EqualTo(FinishType.Pinfall));
                Assert.That(r.Ticks, Is.GreaterThanOrEqualTo(Balance.MinMatchTicks));
                Assert.That(r.Events.Any(e => e.Type == MatchEventType.Kickout && e.Tick == r.Ticks), Is.False, "nobody kicks out of the winning cover");
            }
            TestContext.WriteLine($"standard {standard}, title {title} of {n}");
            Assert.That(standard, Is.InRange(n * 4 / 100, n * 15 / 100));
            Assert.That(title, Is.LessThan(standard * 2 / 3));
        }

        [Test]
        public void MatchesEndByPinOrSubmission_UnlessCountedOutOrDisqualified()
        {
            for (int i = 0; i < 400; i++)
            {
                var r = new MatchSimulator(Match(i, Types[i % 4], Types[i / 4 % 4], i / 16 % 4)).RunToEnd();
                Assert.That(r.Events.Count(e => MatchEventTypes.IsFinish(e.Type)), Is.EqualTo(1));
                bool pinned = r.FinishType == FinishType.Pinfall || r.FinishType == FinishType.Submission;
                Assert.That(r.Events.Count(e => e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission), Is.EqualTo(pinned ? 1 : 0));
            }
        }
    }
}
