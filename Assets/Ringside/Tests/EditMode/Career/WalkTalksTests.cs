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
        static readonly WalkPlace[] Rooms = { WalkPlace.Gym, WalkPlace.LockerRoom, WalkPlace.Office };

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

        /// <summary>The boxes behind every thing and person in the gym, locker room and office, keyed by who or what.</summary>
        static Dictionary<string, List<WalkTalk>> Everything(CareerManager c)
        {
            var all = new Dictionary<string, List<WalkTalk>>();
            foreach (var place in Rooms)
            {
                foreach (var s in WalkRooms.Get(place).Spots)
                    if (s.Kind == WalkSpotKind.Weights || s.Kind == WalkSpotKind.Ropes || s.Kind == WalkSpotKind.Bench
                        || s.Kind == WalkSpotKind.Tv || s.Kind == WalkSpotKind.Calendar)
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
                            Assert.That(owner.Place, Is.EqualTo(owner.Id == "promoter" ? WalkPlace.Office : WalkPlace.LockerRoom));
                            Assert.That(WalkTalks.RoomAlert(c, owner.Place), Is.True);
                            if (i == 0 && owner.Kind == WalkSpotKind.Person) wrestlerEvents++;
                        }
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
                            else if (x.choice.Do == WalkDo.QuickWeek) Assert.DoesNotThrow(() => copy.QuickWeek(), x.choice.Label);
                            else if (x.choice.Do == WalkDo.SkipTime) Assert.DoesNotThrow(() => copy.SkipTime(x.choice.Weeks), x.choice.Label);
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
            Assert.That(bench.Choices.Select(x => x.Label), Is.EqualTo(c.NeedsRehab ? new[] { "Rest", "Rehab", "Get up" } : new[] { "Rest", "Get up" }));
        }

        // ------------------------------------------------------------------ the whole hub, on foot

        static void CheckBoxes(CareerManager c, string when)
        {
            var all = Everything(c);
            var said = new List<string>();
            foreach (var t in all.Values.SelectMany(x => x))
            {
                CheckText(t);
                Assert.That(t.Choices.Count, Is.LessThanOrEqualTo(6), when + ": " + t.Text);
                said.Add(t.Text);
                // an answer's preview is the career's own words, and a trait is given in per cent there
                said.AddRange(t.Choices.Where(x => x.Action?.Type != CareerActionType.ResolveEvent).Select(x => x.Label + " " + x.Detail));
            }

            Assert.That(WalkTalks.Goal(c).Length, Is.InRange(1, WalkTalks.MaxGoal), when + ": " + WalkTalks.Goal(c));
            Assert.That(WalkTalks.Warning(c).Length, Is.LessThanOrEqualTo(WalkTalks.MaxWarning));
            said.Add(WalkTalks.Goal(c));
            said.Add(WalkTalks.Warning(c));
            foreach (WalkPlace place in System.Enum.GetValues(typeof(WalkPlace)))
            {
                var tip = WalkTalks.Tip(c, place);
                if (c.Player.Matches >= WalkTalks.TipMatches) Assert.That(tip, Is.Null);
                else if (place != WalkPlace.Corridor) Assert.That(tip, Is.Not.Empty);
                if (tip != null) said.Add(tip);
            }
            foreach (var s in said)
            {
                Assert.That(s, Does.Not.Contain("\u2014"), when + ": " + s);
                Assert.That(s, Does.Not.Contain("%"), when + ": " + s);
            }

            // Nothing the menus could do is missing. A Fall has its own screen, which the game opens.
            var choices = all.Values.SelectMany(x => x).SelectMany(t => t.Choices).ToList();
            if (c.PendingFall != null)
            {
                Assert.That(choices.Where(x => x.Enabled && (x.Do == WalkDo.Act || x.Do == WalkDo.QuickWeek || x.Do == WalkDo.SkipTime)), Is.Empty, when);
                return;
            }
            foreach (var a in c.GetAvailableActions())
            {
                if (a.Type == CareerActionType.SkipTime)
                {
                    Assert.That(choices.Any(x => x.Do == WalkDo.SkipTime && x.Weeks == a.Weeks && x.Enabled), Is.True, when);
                    continue;
                }
                // The menus showed no offers to a Young Lion or on excursion either.
                if ((c.IsYoungLion || c.IsOnExcursion) && a.OfferId.Length > 0) continue;
                Assert.That(choices.Any(x => x.Do == WalkDo.Act && x.Action.Type == a.Type && x.Action.Stat == a.Stat && x.Action.OfferId == a.OfferId
                    && x.Action.EventId == a.EventId && x.Action.OptionIndex == a.OptionIndex), Is.True, when + ": no way to " + a.Label);
            }
            Assert.That(choices.Any(x => x.Do == WalkDo.QuickWeek && x.Enabled), Is.True, when);
            foreach (var page in new[] { WalkPage.Moves, WalkPage.World, WalkPage.History })
                Assert.That(choices.Any(x => x.Do == WalkDo.OpenPage && x.Page == page), Is.True, when + ": " + page);
        }

        [Test]
        public void EveryKindOfCareer_CanDoEverythingOnFoot()
        {
            var setups = new Dictionary<string, System.Action<CareerManager>>
            {
                ["normal"] = c => { },
                ["excursion"] = c => { c.Player.Tier = 2; c.Save.Excursion.Active = true; c.Save.Excursion.EndWeek = c.Week + 20; },
                ["injured"] = c => { c.Player.Injury.WeeksRemaining = 40; c.Player.Injury.Description = "Torn knee"; },
                ["broke and worn"] = c => { c.Player.Money = 0; c.Player.Wear = 90; },
                ["final run"] = c => { c.Player.Age = Balance.FinalRunMinAge; c.Player.FallsThisWrestler = 1; },
                ["top with everything"] = c =>
                {
                    c.Player.Tier = 3; c.Player.FallsThisWrestler = 1; c.Player.Money = 100000;
                    c.Save.Goal.Active = true; c.Save.Goal.Kind = "stable"; c.Save.Goal.Target = 8; c.Save.Goal.EndWeek = c.Week + 48;
                    c.Save.Protege.Active = true; c.Save.Protege.Name = "Bartholomew Featherstonehaugh";
                    c.Save.MarkedMan.Active = true; c.Save.MarkedMan.MatchesRemaining = 3;
                    c.Save.Tournament.Active = true; c.Save.Tournament.Name = "The Grand Dome Cup"; c.Save.Tournament.InFinal = true;
                },
            };
            var runs = setups.Keys.Concat(new[] { "young lion" });
            foreach (var run in runs)
            {
                var o = CareerTestUtil.Options(11, stars: 3.5);
                o.YoungLion = run == "young lion";
                var c = CareerManager.NewCareer(o);
                if (setups.TryGetValue(run, out var setup)) setup(c);
                for (int week = 0; week < 40; week++)
                {
                    CheckBoxes(c, run + ", week " + week);
                    c.QuickWeek();
                }
            }
        }

        [TestCase(Purchase.GymKit, WalkPlace.Gym)]
        [TestCase(Purchase.IceBath, WalkPlace.LockerRoom)]
        [TestCase(Purchase.Entrance, WalkPlace.Corridor)]
        public void BigThings_AreOfferedWhenTheMoneyIsNear_AndStandInTheRoomOnceBought(Purchase what, WalkPlace place)
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(3));
            int cost = c.PurchaseCost(what);
            string who = what == Purchase.GymKit ? "coach" : what == Purchase.IceBath ? "physio" : "promoter";
            WalkChoice Offered() => Everything(c)[who].SelectMany(t => t.Choices).FirstOrDefault(x => x.Do == WalkDo.Buy && x.Buys == what);

            c.Player.Money = cost / 3 - 10;
            Assert.That(Offered(), Is.Null);
            c.Player.Money = cost - 1;
            Assert.That(Offered().Enabled, Is.False);
            c.Player.Money = cost;
            Assert.That(Offered().Enabled, Is.True);
            CheckBoxes(c, what.ToString());

            int week = c.Week;
            Assert.That(c.Buy(what), Is.True);
            Assert.That(c.Week, Is.EqualTo(week));
            Assert.That(Offered(), Is.Null);
            var own = WalkTalks.Keepsakes(c);
            Assert.That(what == Purchase.GymKit ? own.GymKit : what == Purchase.IceBath ? own.IceBath : own.Entrance, Is.True);
            Assert.That(WalkScenery.Room(place, 1, own).Pixels.SequenceEqual(WalkScenery.Room(place, 1).Pixels), Is.False);
        }

        [Test]
        public void LettingAContractGo_IsAskedTwice_AndNeverOnTheSameKeyTwice()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(3));
            for (int w = 0; w < 400 && !c.Offers.Any(o => o.IsReSign); w++) c.QuickWeek();
            var offer = c.Offers.FirstOrDefault(o => o.IsReSign);
            Assert.That(offer, Is.Not.Null, "a contract comes up for renewal");
            CheckBoxes(c, "re-sign");

            bool Ends(WalkChoice x) => x.Action != null && x.Action.Type == CareerActionType.DeclineOffer && x.Action.OfferId == offer.Id;
            var boxes = Everything(c)["promoter"];
            var last = boxes.Single(t => t.Choices.Any(Ends));
            Assert.That(last.Text, Does.StartWith("Are you sure?"));
            int yes = last.Choices.FindIndex(Ends);
            Assert.That(last.Default, Is.Not.EqualTo(yes));
            foreach (var t in boxes)
                for (int i = 0; i < t.Choices.Count; i++)
                    if (t.Choices[i].Next == last) Assert.That(i, Is.Not.EqualTo(yes));

            offer.ExpiresWeek = c.Week + 1;
            Assert.That(WalkTalks.Warning(c), Does.Contain("re-sign"));
        }

        [Test]
        public void EveryStepOfTheSchool_ShowsInTheGym_WhateverTheFounderIsCalled()
        {
            var steps = Enumerable.Range(0, 4).Select(i => new WalkKeepsakes { School = i, SchoolName = "Jo-Beth Quizvexwax Jr." }).ToList();
            Assert.That(steps.Distinct().Count(), Is.EqualTo(4));
            Assert.That(steps[3].Equals(new WalkKeepsakes { School = 3, SchoolName = "Somebody Else" }), Is.False);
            var rooms = steps.Select(k => WalkScenery.Room(WalkPlace.Gym, 3, k).Pixels).ToList();
            for (int i = 1; i < 4; i++) Assert.That(rooms[i].SequenceEqual(rooms[i - 1]), Is.False, "step " + i);
            foreach (var name in new[] { null, "", "Éloïse Ångström 2", "ABCDEFGHIJKLMNOPQRSTUVWXYZABCDEF" })
                Assert.DoesNotThrow(() => WalkScenery.Room(WalkPlace.Gym, 0, new WalkKeepsakes { School = 3, SchoolName = name }));
        }

        [Test]
        public void TheCoachSellsTheSchool_StepByStep_AndItsGraduatesComeBy()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(3));
            WalkChoice Offered() => Everything(c)["coach"].SelectMany(t => t.Choices).FirstOrDefault(x => x.Do == WalkDo.BuySchool);
            c.Player.Money = 2000000;
            Assert.That(Offered(), Is.Null, "not before the top");
            c.Player.HighestTier = Balance.MaxTier;
            for (int step = 1; step <= CareerManager.SchoolSteps; step++)
            {
                Assert.That(Offered()?.Enabled, Is.True, "step " + step);
                CheckBoxes(c, "school " + step);
                Assert.That(c.BuySchool(), Is.True);
                Assert.That(WalkTalks.Keepsakes(c).School, Is.EqualTo(step));
                CheckText(WalkTalks.Paid(c, new WalkChoice { Do = WalkDo.BuySchool }, "The coach"));
            }
            Assert.That(Offered(), Is.Null);
            for (int w = 0; w < 60 && c.SchoolGraduates.Count == 0; w++) { c.Player.Money = 2000000; c.QuickWeek(); }
            Assert.That(c.SchoolGraduates, Is.Not.Empty);
            bool met = false;
            for (int w = 0; w < 30 && !met; w++)
            {
                met = WalkTalks.People(c, WalkPlace.LockerRoom).Any(p => c.SchoolGraduates.Contains(p.Name));
                CheckBoxes(c, "graduate");
                if (!met) { c.Player.Money = 2000000; c.QuickWeek(); }
            }
            Assert.That(met, Is.True);
        }

        [Test]
        public void ThePlayersOwnMatch_IsToldFirst_AndTheSideJobRaisesNoMark()
        {
            int cards = 0, jobs = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var c = CareerManager.NewCareer(CareerTestUtil.Options(seed));
                for (int w = 0; w < 60; w++, c.QuickWeek())
                {
                    if (c.PendingFall != null || c.IsYoungLion || c.IsOnExcursion || c.IsInjured) continue;
                    var all = Everything(c);
                    var card = c.CardThisWeek();
                    bool real = c.Offers.Any(o => !o.IsSafetyNet), asked = c.Events.Count > 0;
                    if (!real && !asked) Assert.That(WalkTalks.RoomAlert(c, WalkPlace.Office), Is.False, "no mark for the side job");
                    if (real) Assert.That(WalkTalks.RoomAlert(c, WalkPlace.Office), Is.True);
                    if (c.Offers.Any(o => o.IsSafetyNet)) { jobs++; Assert.That(c.Player.Tier, Is.LessThanOrEqualTo(Balance.SpotShowMaxPlayerTier)); }
                    Assert.That(c.GetAvailableActions().Any(a => a.Type == CareerActionType.Rehab), Is.EqualTo(c.NeedsRehab), "rehab is for the hurt");
                    if (card == null) continue;
                    cards++;
                    if (!real && !asked && card.OpponentName.Length > 0)
                        Assert.That(all["promoter"][0].Text, Does.Contain(card.OpponentName).And.Contain(card.PromotionName));
                    foreach (var x in all.Values.SelectMany(t => t).SelectMany(t => t.Choices).Where(x => x.Enabled && x.Action?.Type == CareerActionType.Train))
                        Assert.That(x.Detail, Does.Contain("Then your ").And.Contain(card.OpponentName + (card.IsTag && !card.OpponentName.Contains(" & ") ? " and partner" : "") + " this week."));
                }
            }
            Assert.That(cards, Is.GreaterThan(60));
            Assert.That(jobs, Is.GreaterThan(0));
        }

        [Test]
        public void WhoeverTakesTheMoney_SaysSomethingBack()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(3));
            var bought = new List<WalkChoice> { new WalkChoice { Do = WalkDo.HireCoach }, new WalkChoice { Do = WalkDo.HirePhysio } };
            foreach (Purchase p in System.Enum.GetValues(typeof(Purchase))) bought.Add(new WalkChoice { Do = WalkDo.Buy, Buys = p });
            foreach (var b in bought)
            {
                var t = WalkTalks.Paid(c, b, "The coach");
                Assert.That(t.Speaker, Is.EqualTo("The coach"));
                CheckText(t);
                foreach (var x in t.Choices.Where(x => x.Do == WalkDo.GoSee)) Assert.That(x.X, Is.InRange(60, 1500));
            }
        }

        [Test]
        public void Keepsakes_AreOnlyWhatThisWrestlerWon()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(3));
            var own = WalkTalks.Keepsakes(c);
            Assert.That(own.EmptyCase, Is.True);
            Assert.That(own.Equals(default(WalkKeepsakes)), Is.True);

            var s = c.Save;
            s.TitleReigns.Add(new TitleReign { TitleId = "a", Tier = 0, StartWeek = 10, EndWeek = 20 });
            s.TitleReigns.Add(new TitleReign { TitleId = "b", Tier = 2, StartWeek = 60, EndWeek = -1, IsTag = true });
            s.CurrentTagTitleId = "b";
            s.NotableHistory.Add("tournament:T1:The Copper Cup");
            s.NotableHistory.Add("title:something else");
            s.Player.Matches = 20; s.Player.Injury.WeeksRemaining = 3;
            own = WalkTalks.Keepsakes(c);
            Assert.That(own.Belt, Is.EqualTo(3)); Assert.That(own.BeltIsTag, Is.True);
            Assert.That(own.SecondBelt, Is.EqualTo(1)); Assert.That(own.SecondIsTag, Is.False);
            Assert.That(own.Cups, Is.EqualTo(1));
            Assert.That(own.TagChampion && !own.Champion && own.Injured && !own.EmptyCase, Is.True);
            Assert.That(own.Equals(default(WalkKeepsakes)), Is.False);

            // the next wrestler starts with an empty case but for the picture of the one before
            s.HallOfFame.Add(new HallOfFameEntry { RetiredWeek = 100 });
            s.Generation = 1; s.TitleReigns[1].EndWeek = 100; s.NotableHistory.Clear();
            own = WalkTalks.Keepsakes(c);
            Assert.That(own.Belt + own.SecondBelt + own.Cups, Is.EqualTo(0));
            Assert.That(own.OldFriend, Is.True);
        }

        [Test]
        public void Hud_WarnsBeforeAFall_AndAPendingFallStopsTheClock()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(3));
            Assert.That(WalkTalks.Warning(c), Is.Empty);
            Assert.That(WalkTalks.Tip(c, WalkPlace.Corridor), Is.EqualTo("Walk right, past the bed sheet, to the ring."));
            c.Save.Fall.Stage = FallStage.Foreshadowed;
            c.Save.Fall.ForeshadowLine = "Rumors are moving backstage \u2014 a reporter keeps calling.";
            Assert.That(WalkTalks.Warning(c), Is.EqualTo("Rumors are moving backstage, a reporter keeps calling."));
            c.Save.Fall.Stage = FallStage.Presented;
            var fall = new FallEvent { Id = "f1", Title = "THE KNEE" };
            fall.Options.Add(new EventOption { Label = "Rest", ConsequencePreview = "Rest." });
            c.Save.Fall.Presented.Add(fall);
            Assert.That(c.PendingFall, Is.Not.Null);
            CheckBoxes(c, "fall pending");
        }

        [Test]
        public void LockerAndTrophies_OpenTheirPageWithoutAWord()
        {
            var c = CareerManager.NewCareer(CareerTestUtil.Options(4));
            Assert.That(WalkTalks.For(c, WalkRooms.LockerRoom.Spots.Find(s => s.Kind == WalkSpotKind.Locker)), Is.Null);
            Assert.That(WalkTalks.For(c, WalkRooms.Office.Spots.Find(s => s.Kind == WalkSpotKind.Trophies)), Is.Null);
            var tape = WalkTalks.For(c, WalkRooms.LockerRoom.Spots.Find(s => s.Kind == WalkSpotKind.Tv)).Choices.Single(x => x.Do == WalkDo.WatchTape);
            Assert.That(tape.Enabled, Is.False);
            Assert.That(tape.Detail, Is.Not.Empty);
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
