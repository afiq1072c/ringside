using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Ringside.Career;
using Ringside.Sim;
using Ringside.Walk;

namespace Ringside.Tests.Career
{
    public class WalkTalksTests
    {
        static readonly WalkPlace[] Rooms = { WalkPlace.Gym, WalkPlace.LockerRoom };

        static CareerManager Reload(CareerManager c, bool interactive = false)
        {
            var o = CareerTestUtil.Options(c.Save.Seed);
            o.InteractiveMatches = interactive;
            return CareerManager.Load(CareerTestUtil.Clone(c.Save), o);
        }

        /// <summary>Every box that can be got to from this one.</summary>
        static List<WalkTalk> Walk(WalkTalk start)
        {
            var seen = new List<WalkTalk>();
            var open = new Stack<WalkTalk>();
            open.Push(start);
            while (open.Count > 0)
            {
                var t = open.Pop();
                if (t == null || seen.Contains(t)) continue;
                seen.Add(t);
                foreach (var ch in t.Choices) if (ch.Do == WalkDo.More) open.Push(ch.Next);
            }
            return seen;
        }

        /// <summary>The boxes behind every thing and person in the gym and locker room, keyed by who or what.</summary>
        static Dictionary<string, List<WalkTalk>> Everything(CareerManager c)
        {
            var all = new Dictionary<string, List<WalkTalk>>();
            foreach (var place in Rooms)
            {
                foreach (var s in WalkRooms.Get(place).Spots)
                    if (s.Kind == WalkSpotKind.Weights || s.Kind == WalkSpotKind.Ropes || s.Kind == WalkSpotKind.Bench)
                        all[s.Kind.ToString()] = Walk(WalkTalks.For(c, s));
                foreach (var p in WalkTalks.People(c, place))
                    all.Add(p.Id, Walk(WalkTalks.For(c, new WalkSpot { Kind = p.Kind, PersonId = p.Id, X = p.X })));
            }
            return all;
        }

        static void CheckText(WalkTalk t)
        {
            var texts = new List<string> { t.Speaker, t.Text };
            Assert.That(t.Text, Is.Not.Empty);
            Assert.That(t.Text.Length, Is.LessThanOrEqualTo(WalkTalks.MaxText), t.Text);
            Assert.That(t.Choices, Is.Not.Empty, t.Text);
            Assert.That(t.Default, Is.InRange(0, t.Choices.Count - 1), t.Text);
            foreach (var c in t.Choices)
            {
                Assert.That(c.Label.Length, Is.InRange(1, WalkTalks.MaxLabel), c.Label);
                Assert.That(c.Detail.Length, Is.LessThanOrEqualTo(WalkTalks.MaxText), c.Detail);
                if (c.Do == WalkDo.More) Assert.That(c.Next, Is.Not.Null, c.Label);
                texts.Add(c.Label);
                texts.Add(c.Detail);
            }
            foreach (var s in texts)
            {
                Assert.That(s, Does.Not.Contain("{"), s);
                Assert.That(s, Does.Not.Contain("\u2014"), s);
            }
        }

        /// <summary>A line without its stage direction and score, so only the words count.</summary>
        static string Words(string text) => Regex.Replace(Regex.Replace(text, @" \([^)]*\)$", ""), @"\d+", "#");

        static string Snapshot(CareerManager c) => string.Join("\n",
            Rooms.SelectMany(r => WalkTalks.People(c, r)).Select(p => p.Id + p.X + p.Back + p.FacesRight + p.Pose + p.Alert)
            .Concat(Everything(c).SelectMany(kv => kv.Value.Select(t => kv.Key + t.Text + string.Join("|", t.Choices.Select(x => x.Label + x.Detail + x.Enabled))))));

        [Test]
        public void SixtyWeeks_EverythingIsReachable_AndAccepted()
        {
            var kinds = new HashSet<CareerEventKind>();
            int offersSeen = 0, eventsSeen = 0, wrestlerEvents = 0;
            for (int seed = 1; seed <= 4; seed++)
            {
                var o = CareerTestUtil.Options(seed, stars: 3.5);
                var c = CareerManager.NewCareer(o);
                var said = new Dictionary<string, string>();
                for (int week = 0; week < 60; week++)
                {
                    foreach (var s in c.StoryAfterWeek()) c.MarkStory(s);
                    var beat = c.StoryBeatNow();
                    if (beat != null) c.MarkBeat(beat, beat.Answers.Length == 0 ? -1 : 0);
                    if (c.PendingFall != null) { c.QuickWeek(); continue; }

                    var people = Rooms.SelectMany(r => WalkTalks.People(c, r)).ToList();
                    Assert.That(people.Select(p => p.Id), Is.Unique, "seed " + seed + " week " + week);
                    Assert.That(people.Select(p => p.Name), Is.Unique);
                    Assert.That(people.Count(p => p.Place == WalkPlace.LockerRoom && p.Kind == WalkSpotKind.Person), Is.InRange(3, 4));
                    var all = Everything(c);
                    foreach (var t in all.Values.SelectMany(x => x)) CheckText(t);

                    var choices = all.SelectMany(kv => kv.Value.SelectMany(t => t.Choices).Select(x => (who: kv.Key, choice: x))).ToList();
                    foreach (var e in c.Events)
                    {
                        kinds.Add(e.Kind);
                        eventsSeen++;
                        for (int i = 0; i < e.Options.Count; i++)
                        {
                            var owners = choices.Where(x => x.choice.Do == WalkDo.Act && x.choice.Action.EventId == e.Id && x.choice.Action.OptionIndex == i).ToList();
                            Assert.That(owners.Count, Is.EqualTo(1), e.Kind + " option " + i);
                            Assert.That(owners[0].choice.Enabled, Is.True);
                            var owner = people.Single(p => p.Id == owners[0].who);
                            Assert.That(owner.Alert, Is.True);
                            Assert.That(owner.Place, Is.EqualTo(WalkPlace.LockerRoom));
                            if (i == 0 && owner.Kind == WalkSpotKind.Person) wrestlerEvents++;
                        }
                        Assert.That(WalkTalks.RoomAlert(c, WalkPlace.LockerRoom), Is.True);
                    }
                    if (!c.IsYoungLion && !c.IsOnExcursion)
                        foreach (var offer in c.Offers)
                        {
                            offersSeen++;
                            var about = choices.Where(x => x.choice.Do == WalkDo.Act && x.choice.Action.OfferId == offer.Id).Select(x => x.choice.Action.Type);
                            Assert.That(about, Is.EquivalentTo(new[] { CareerActionType.AcceptOffer, CareerActionType.DeclineOffer }), offer.Headline);
                        }

                    // nobody repeats last week's words
                    var now = new Dictionary<string, string>();
                    foreach (var p in people)
                    {
                        var chat = all[p.Id].FirstOrDefault(t => t.Choices.Count == 1 && t.Choices[0].Label == "See you");
                        if (p.Kind == WalkSpotKind.Person) now[p.Id] = Words(chat.Text);
                        else if (p.Id == "sparring") now[p.Id] = Words(all[p.Id][0].Text);
                    }
                    foreach (var kv in now)
                        if (said.TryGetValue(kv.Key, out var before)) Assert.That(kv.Value, Is.Not.EqualTo(before), "seed " + seed + " week " + week + " " + kv.Key);
                    said = now;

                    if (week % 7 == seed % 7)
                    {
                        Assert.That(Snapshot(Reload(c)), Is.EqualTo(Snapshot(c)), "same week, same room");
                        foreach (var x in choices.Where(x => x.choice.Enabled))
                        {
                            var copy = Reload(c);
                            if (x.choice.Do == WalkDo.Act) Assert.DoesNotThrow(() => copy.Perform(x.choice.Action), x.choice.Label);
                            else if (x.choice.Do == WalkDo.HireCoach) Assert.That(copy.HireCoach(), Is.True);
                            else if (x.choice.Do == WalkDo.HirePhysio) Assert.That(copy.HirePhysio(), Is.True);
                        }
                    }

                    // play on: answer some things face to face, leave some waiting, let the manager do the rest
                    var answer = choices.FirstOrDefault(x => x.choice.Do == WalkDo.Act && x.choice.Action.Type == CareerActionType.ResolveEvent);
                    if (answer.choice != null && week % 3 == 0) c.Perform(answer.choice.Action);
                    else c.QuickWeek();
                }
            }
            var show = CareerManager.NewCareer(CareerTestUtil.Options(2));
            for (int i = 0; i < 25; i++) show.QuickWeek();
            foreach (var kv in Everything(show))
                foreach (var t in kv.Value) TestContext.WriteLine(kv.Key + " | " + t.Speaker + ": " + t.Text + "  [" + string.Join(" / ", t.Choices.Select(x => x.Label + " (" + x.Detail + ")" + (x.Enabled ? "" : " off"))) + "]");
            TestContext.WriteLine("events " + eventsSeen + " (from wrestlers " + wrestlerEvents + "), offers " + offersSeen + ", kinds " + string.Join(", ", kinds));
            Assert.That(offersSeen, Is.GreaterThan(20));
            Assert.That(eventsSeen, Is.GreaterThan(20));
            Assert.That(wrestlerEvents, Is.GreaterThan(3), "wrestlers bring their own business");
        }

        [Test]
        public void EveryKindOfDecision_HasOnePersonToAsk_EvenWithLongWords()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(7));
            var mate = c.World.Available(c.Save.HomePromotionId).First(n => !n.IsRival);
            var kinds = (CareerEventKind[])System.Enum.GetValues(typeof(CareerEventKind));
            string longText = string.Join(" ", Enumerable.Repeat("The office wants an answer \u2014 and it wants it now.", 8));
            foreach (var kind in kinds)
            {
                var e = new CareerEvent { Id = "e" + (int)kind, Kind = kind, Title = "Something", Text = longText, SubjectId = (int)kind % 2 == 0 ? mate.Id : "", SafeOptionIndex = 1 };
                e.Options.Add(new EventOption { Label = "Go after " + mate.Name + " backstage", ConsequencePreview = longText });
                e.Options.Add(new EventOption { Label = "No", ConsequencePreview = "Nothing changes." });
                c.Save.Events.Add(e);
            }
            var all = Everything(c);
            foreach (var t in all.Values.SelectMany(x => x)) CheckText(t);
            var asked = all.Values.SelectMany(x => x).SelectMany(t => t.Choices)
                .Where(x => x.Do == WalkDo.Act && x.Action.Type == CareerActionType.ResolveEvent).Select(x => x.Action.EventId + ":" + x.Action.OptionIndex);
            Assert.That(asked, Is.EquivalentTo(c.Events.SelectMany(e => new[] { e.Id + ":0", e.Id + ":1" })));
        }

        [Test]
        public void TrainingPreview_IsWhatTheWeekDoes()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(5));
            c.Player.Tier = 1;
            c.Player.Money = 10000;
            foreach (StatType st in System.Enum.GetValues(typeof(StatType)))
                foreach (int below in new[] { 30, 5, 1 })
                {
                    var copy = Reload(c);
                    int cap = CareerManager.TrainCap(copy.Save, st);
                    copy.Player.SetStat(st, cap - below);
                    var choice = Everything(copy).Values.SelectMany(x => x).SelectMany(t => t.Choices)
                        .Single(x => x.Do == WalkDo.Act && x.Action.Type == CareerActionType.Train && x.Action.Stat == st);
                    int told = int.Parse(Regex.Match(choice.Detail, @"-> (\d+)").Groups[1].Value);
                    Assert.That(choice.Detail, Does.Contain("$" + Balance.TrainCost[1]).And.Contain("wear +" + Balance.TrainWear));
                    copy.Perform(choice.Action);
                    Assert.That(copy.Player.Stat(st), Is.EqualTo(told), st + " " + below + " below the cap");
                }
        }

        [Test]
        public void Training_SaysWhyNot()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(6));
            var weights = WalkRooms.Gym.Spots.Find(s => s.Kind == WalkSpotKind.Weights);
            c.Player.Tier = 2;
            c.Player.Money = 0;
            Assert.That(WalkTalks.For(c, weights).Choices[0].Detail, Does.Contain("smaller gain"));
            Assert.That(WalkTalks.For(c, weights).Choices[0].Enabled);
            c.Player.Money = 10000;
            c.Player.Power = CareerManager.TrainCap(c.Save, StatType.Power);
            Assert.That(WalkTalks.For(c, weights).Choices[0].Detail, Does.Contain("cap"));
            c.Player.Injury.WeeksRemaining = 3;
            var talk = WalkTalks.For(c, weights);
            Assert.That(talk.Choices.Where(x => x.Do == WalkDo.Act).All(x => !x.Enabled && x.Detail.StartsWith("Injured")), Is.True);
            var bench = WalkTalks.For(c, WalkRooms.LockerRoom.Spots.Find(s => s.Kind == WalkSpotKind.Bench));
            Assert.That(bench.Choices.Select(x => x.Label), Is.EqualTo(new[] { "Rest", "Rehab", "Get up" }));
        }

        [Test]
        public void ShowNight_TwoPeopleWithSomethingToSay()
        {
            int nights = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var o = CareerTestUtil.Options(seed, stars: 3.5);
                o.InteractiveMatches = true;
                var c = CareerManager.NewCareer(o);
                var said = new Dictionary<string, string>();
                int lastWeek = -9;
                for (int week = 0; week < 60; week++)
                {
                    c.QuickWeek(); // simulates a waiting match first
                    if (c.PendingMatch != null) continue;
                    if (c.PendingFall != null) continue;
                    var offer = c.Offers.FirstOrDefault(x => x.Kind == OfferKind.Booking);
                    if (offer == null || c.IsInjured) continue;
                    c.AcceptOffer(offer.Id);
                    var pm = c.PendingMatch;
                    if (pm == null) continue;
                    var plans = WalkTalks.Plans(pm);
                    if (pm.Config.Tutorial) Assert.That(plans, Is.Null);
                    else
                    {
                        CheckText(plans);
                        Assert.That(plans.Choices.Select(x => x.Label), Is.EqualTo(GamePlans.All.Select(GamePlans.Name)));
                    }
                    var people = WalkTalks.ShowNightPeople(c, pm);
                    Assert.That(people.Count, Is.EqualTo(2));
                    Assert.That(people.Select(p => p.Id), Is.Unique);
                    Assert.That(people.Select(p => p.Id), Does.Not.Contain(pm.OpponentId));
                    Assert.That(people.Select(p => p.X), Is.EqualTo(WalkRooms.Corridor.Standing));
                    var now = new Dictionary<string, string>();
                    foreach (var p in people)
                    {
                        var t = WalkTalks.ShowNight(c, pm, p.Id);
                        CheckText(t);
                        Assert.That(t.Choices.Single().Do, Is.EqualTo(WalkDo.Leave));
                        // the names change from night to night; the words must not come back the next week
                        now[p.Id] = t.Text.Replace(pm.OpponentName, "#").Replace(pm.ArenaName == "" ? "#" : pm.ArenaName, "#");
                        if (pm.Week == lastWeek + 1 && said.TryGetValue(p.Id, out var before)) Assert.That(now[p.Id], Is.Not.EqualTo(before));
                    }
                    said = now;
                    lastWeek = pm.Week;
                    nights++;
                }
            }
            Assert.That(nights, Is.GreaterThan(10));
        }
    }
}
