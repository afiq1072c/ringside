using System;
using System.Collections.Generic;
using System.Globalization;
using Ringside.Animation.Pixel;
using Ringside.Career;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Walk
{
    /// <summary>
    /// The career as people standing in rooms and short conversations whose choices are the menus' own actions.
    /// It only reads and proposes: nothing here changes the career, and the same week always gives the same people and words.
    /// </summary>
    public static partial class WalkTalks
    {
        public const int MaxText = 160, MaxLabel = 28;
        const int Stream = 9; // its own numbers: the career's streams stay as they were

        const string Promoter = "promoter", Coach = "coach", Physio = "physio", Sparring = "sparring", Stagehand = "stagehand";

        // ------------------------------------------------------------------ who is where

        public static List<WalkPerson> People(CareerManager c, WalkPlace place)
        {
            var list = new List<WalkPerson>();
            var room = WalkRooms.Get(place);
            if (place == WalkPlace.Gym)
            {
                var mate = SparringPartner(c);
                if (mate != null)
                {
                    var p = Person(c, mate, place, SpotX(room, WalkSpotKind.Sparring));
                    p.Id = Sparring; p.Kind = WalkSpotKind.Sparring; p.Pose = "idle";
                    list.Add(p);
                }
                var coach = Staff(Coach, "The coach", place, WalkSpotKind.Coach, SpotX(room, WalkSpotKind.Coach), PixelOutfit.Tracksuit, Archetype.Technician);
                coach.OnTheLeft = coach.FacesRight = c.SchoolLevel > 0; // out of the way of the students
                list.Add(coach);
                var star = Veteran(c);
                if (star != null) list.Add(VeteranPerson(c, star));
            }
            else if (place == WalkPlace.LockerRoom)
            {
                var cast = Cast(c);
                for (int i = 0; i < cast.Count && i < room.Standing.Length; i++)
                {
                    var p = Person(c, cast[i], place, room.Standing[i]);
                    p.Alert = EventsFor(c, p.Id, cast).Count > 0;
                    list.Add(p);
                }
                var physio = Staff(Physio, "The physio", place, WalkSpotKind.Physio, SpotX(room, WalkSpotKind.Physio), PixelOutfit.Tracksuit, Archetype.HighFlyer);
                physio.Alert = EventsFor(c, Physio, cast).Count > 0;
                list.Add(physio);
            }
            else if (place == WalkPlace.Office)
            {
                var cast = Cast(c);
                var boss = Staff(Promoter, PromoterName(c), place, WalkSpotKind.Promoter, SpotX(room, WalkSpotKind.Promoter), PixelOutfit.Suit, Archetype.Showman);
                boss.Alert = EventsFor(c, Promoter, cast).Count > 0 || HasRealOffer(c);
                list.Add(boss);
            }
            return list;
        }


        static int SpotX(WalkRoom room, WalkSpotKind kind) => room.Spots.Find(s => s.Kind == kind)?.X ?? room.Standing[0];

        static WalkPerson Staff(string id, string name, WalkPlace place, WalkSpotKind kind, int x, PixelOutfit outfit, Archetype arch) =>
            new WalkPerson { Id = id, Name = name, Place = place, Kind = kind, X = x, Outfit = outfit, Archetype = arch };

        static WalkPerson Person(CareerManager c, NpcWrestler n, WalkPlace place, int x)
        {
            int h = Pick(c, c.Week, n.Id, 11);
            string flourish = n.Archetype == Archetype.Powerhouse ? "flex" : n.Archetype == Archetype.Technician ? "act-stare"
                : n.Archetype == Archetype.HighFlyer ? "act-point" : "act-proud";
            return new WalkPerson
            {
                Id = n.Id, Name = n.Name, Place = place, X = x, Archetype = n.Archetype,
                Back = 6 + h % 5, FacesRight = (h / 5) % 2 == 0, Pose = (h / 10) % 3 == 0 ? flourish : "idle",
            };
        }

        /// <summary>In the home company and fit to stand in the room.</summary>
        static bool Here(CareerManager c, NpcWrestler n) =>
            n != null && !n.Retired && !n.IsLegend && n.InjuredWeeks <= 0 && n.PromotionId == c.Save.HomePromotionId
            && !(c.Save.Partner.Active && c.Save.Partner.NpcId == n.Id && c.Save.Partner.InjuredWeeks > 0);

        /// <summary>The week's locker room: whoever has business with the player first, then others to fill it.</summary>
        static List<NpcWrestler> Cast(CareerManager c)
        {
            var s = c.Save;
            var cast = new List<NpcWrestler>();
            int room = WalkRooms.LockerRoom.Standing.Length;
            void Add(string id)
            {
                var n = s.World.Npc(id);
                if (cast.Count < room && Here(c, n) && !cast.Contains(n)) cast.Add(n);
            }
            foreach (var e in c.Events) Add(e.SubjectId);
            if (s.Feud != null && s.Feud.Active) Add(s.Feud.OpponentId);
            if (s.Partner.Active) Add(s.Partner.NpcId);
            if (!c.RivalWentHome) Add(s.Rival.NpcId);
            var grads = c.SchoolGraduates; // the newest one still around
            for (int i = grads.Count - 1, had = cast.Count; i >= 0 && cast.Count == had; i--) Add(s.World.Roster.Find(n => n.Name == grads[i])?.Id);
            var rest = s.World.Available(s.HomePromotionId);
            rest.RemoveAll(n => !Here(c, n) || cast.Contains(n) || n.Id == s.Rival.NpcId);
            rest.Sort((a, b) => Pick(c, c.Week, a.Id, 2).CompareTo(Pick(c, c.Week, b.Id, 2)));
            for (int i = 0; i < rest.Count && cast.Count < room; i++) Add(rest[i].Id);
            return cast;
        }

        static NpcWrestler SparringPartner(CareerManager c)
        {
            var cast = Cast(c);
            var pool = c.Save.World.Available(c.Save.HomePromotionId);
            pool.RemoveAll(n => !Here(c, n) || cast.Contains(n) || n.Id == c.Save.Rival.NpcId);
            return pool.Count == 0 ? null : pool[Pick(c, c.Week, "spar", 3) % pool.Count];
        }

        // ------------------------------------------------------------------ what the button opens

        public static WalkTalk For(CareerManager c, WalkSpot spot)
        {
            if (spot == null) return null;
            switch (spot.Kind)
            {
                case WalkSpotKind.Weights:
                    return Training(c, "", "Iron, chalk and a radio stuck between two stations.", StatType.Power, StatType.Toughness);
                case WalkSpotKind.Ropes:
                    return Training(c, "", "The practice ring. The ropes have opinions about your back.", StatType.Speed, StatType.Stamina);
                case WalkSpotKind.Sparring: return SparringTalk(c);
                case WalkSpotKind.Coach: return CoachTalk(c);
                case WalkSpotKind.Bench: return BenchTalk(c);
                case WalkSpotKind.Physio: return Chain(c, Physio, "The physio", PhysioTalk(c));
                case WalkSpotKind.Promoter: return Chain(c, Promoter, PromoterName(c), PromoterTalk(c));
                case WalkSpotKind.Tv: return TvTalk(c);
                case WalkSpotKind.Calendar: return CalendarTalk(c);
                case WalkSpotKind.Person:
                    var star = Veteran(c);
                    if (star != null && star.NpcId == spot.PersonId) return VeteranTalk(c, star);
                    var n = Cast(c).Find(x => x.Id == spot.PersonId);
                    if (n == null) return null;
                    var chat = new WalkTalk { Speaker = n.Name, Text = Greeting(c, n) };
                    chat.Add(Leave("See you"));
                    return Chain(c, n.Id, n.Name, chat);
                default: return null; // the locker and the trophy case open their page without a word
            }
        }

        // ------------------------------------------------------------------ pending decisions, face to face

        /// <summary>Who brings this to the player: the person it is about if they are in the room, else the staff.</summary>
        static string Owner(CareerEvent e, List<NpcWrestler> cast)
        {
            if (cast.Exists(n => n.Id == e.SubjectId)) return e.SubjectId;
            return e.Kind == CareerEventKind.VeteranTrait || e.Kind == CareerEventKind.FeudLesson ? Physio : Promoter;
        }

        static List<CareerEvent> EventsFor(CareerManager c, string personId, List<NpcWrestler> cast)
        {
            var l = new List<CareerEvent>();
            foreach (var e in c.Events) if (Owner(e, cast) == personId) l.Add(e);
            return l;
        }

        /// <summary>Every waiting decision one after another, then the person's everyday talk.</summary>
        static WalkTalk Chain(CareerManager c, string id, string speaker, WalkTalk everyday)
        {
            var events = EventsFor(c, id, Cast(c));
            var next = everyday;
            for (int i = events.Count - 1; i >= 0; i--)
            {
                string label = i < events.Count - 1 ? "Next matter" : id == Promoter && HasRealOffer(c) ? "About the bookings" : "Something else";
                next = EventTalk(c, speaker, events[i], new WalkChoice { Label = label, Do = WalkDo.More, Next = next });
            }
            return next;
        }

        static WalkTalk EventTalk(CareerManager c, string speaker, CareerEvent e, WalkChoice onward)
        {
            var subject = c.Save.World.Npc(e.SubjectId);
            // The career tells it in the third person, so a wrestler doesn't get to say it: it is what happens.
            if (subject != null && subject.Name == speaker) speaker = "";
            var ask = new WalkTalk { Speaker = speaker, Default = e.SafeOptionIndex };
            for (int i = 0; i < e.Options.Count; i++)
            {
                var o = e.Options[i];
                string full = Clean(o.Label), label = full;
                if (label.Length > MaxLabel && subject != null) label = label.Replace(subject.Name, Short(subject.Name));
                bool cut = label.Length > MaxLabel;
                label = Clip(label, MaxLabel);
                string detail = !cut ? o.ConsequencePreview : full + ". " + o.ConsequencePreview;
                ask.Add(Act(c, label, detail, CareerAction.Resolve(e.Id, i)));
            }
            ask.Add(onward);
            ask.Add(Leave("Let me think about it", "Answering uses the week."));
            var pages = Pages(Clean(e.Title).TrimEnd('.', '?', '!') + ". " + Clean(e.Text));
            ask.Text = pages[pages.Count - 1];
            var first = ask;
            for (int i = pages.Count - 2; i >= 0; i--)
            {
                var page = new WalkTalk { Speaker = speaker, Text = pages[i] };
                page.Add(new WalkChoice { Label = "Go on", Do = WalkDo.More, Next = first });
                page.Add(Leave("Let me think about it"));
                first = page;
            }
            return first;
        }

        // ------------------------------------------------------------------ gym

        /// <summary>The menu's training preview (UiFormat.TrainPreview) without the Unity parts.</summary>
        static int Gain(CareerSave s, StatType st, out int cap)
        {
            cap = CareerManager.TrainCap(s, st);
            int cur = s.Player.Stat(st);
            if (cur >= cap) return 0;
            int gain = CareerManager.TrainBase(s);
            if (s.Player.Money < TrainCost(s)) gain -= Balance.TrainBrokeGainPenalty;
            gain = Math.Max(Balance.TrainMinGain, (int)Math.Round(gain * Math.Min(1.0, (cap - cur) / Balance.TrainDiminishGap)));
            return Math.Min(gain, cap - cur);
        }

        static int TrainCost(CareerSave s) => Balance.TrainCost[Math.Max(0, Math.Min(Balance.TrainCost.Length - 1, s.Player.Tier))];

        static WalkChoice Train(CareerManager c, string label, StatType st)
        {
            var s = c.Save;
            int cur = s.Player.Stat(st), gain = Gain(s, st, out int cap), cost = TrainCost(s);
            string why = c.IsInjured ? "Injured: rest or rehab first."
                : cur >= cap ? st + " " + cur + " is at your cap here."
                : null;
            string detail = why ?? st + " " + cur + " -> " + (cur + gain) + ". " + (s.Player.Money < cost ? "Can't pay " + Money(cost) + ": smaller gain, " : cost > 0 ? Money(cost) + ", " : "Free, ") + "wear +" + Balance.TrainWear + "." + (cap - cur < Balance.TrainDiminishGap ? " Near your cap." : "") + ThenTheMatch(c);
            return Act(c, label, detail, CareerAction.Train(st), why == null);
        }

        static WalkTalk Training(CareerManager c, string speaker, string text, params StatType[] stats)
        {
            var t = new WalkTalk { Speaker = speaker, Text = c.IsInjured ? "Not like this. The body says rest or rehab." : text };
            foreach (var st in stats) t.Add(Train(c, "Train " + st, st));
            return t.Add(Leave("Not now"));
        }

        static WalkTalk SparringTalk(CareerManager c)
        {
            var mate = SparringPartner(c);
            var t = new WalkTalk
            {
                Speaker = mate?.Name ?? "",
                Text = mate == null ? "An empty mat and a mirror. Time to practise talking."
                    : Fill(c, mate, Line(c, c.Week, mate.Id, 4, SparLines)),
            };
            t.Add(Train(c, "Work on the act", StatType.Charisma));
            var promo = c.GetAvailableActions().Find(a => a.Type == CareerActionType.Presence);
            if (promo != null) t.Add(Act(c, "Cut a promo", promo.Description + ThenTheMatch(c), CareerAction.Presence()));
            return t.Add(Leave("Not now"));
        }

        static WalkTalk CoachTalk(CareerManager c)
        {
            var t = new WalkTalk { Speaker = "The coach", Text = Clip(Advice(c), MaxText) };
            string why = c.CoachWeeksLeft > 0 ? "Already hired: " + Weeks(c.CoachWeeksLeft) + " left."
                : c.Player.Money < c.CoachCost ? "Costs " + Money(c.CoachCost) + ". You have " + Money(c.Player.Money) + "."
                : !c.CanHireCoach ? "Not right now." : null;
            t.Add(new WalkChoice
            {
                Label = "Hire a private coach", Do = WalkDo.HireCoach, Enabled = why == null,
                Detail = why ?? Money(c.CoachCost) + " for " + Balance.CoachWeeks + " weeks: +" + Balance.CoachGain + " per session, caps +" + Balance.CoachCapBonus + ". No week used.",
            });
            t.Add(new WalkChoice
            {
                Label = "Work on my style", Do = WalkDo.OpenPage, Page = WalkPage.Moves,
                Detail = "Favored moves, how you fight ahead, hurt or late, and what each stat buys. No week used.",
            });
            var pupil = c.GetAvailableActions().Find(a => a.Type == CareerActionType.TakeProtege);
            if (pupil != null) t.Add(Act(c, "Take a protégé", pupil.Description + " Uses the week.", pupil));
            AddOffer(c, t, "The coach", Purchase.GymKit);
            AddSchool(c, t);
            return t.Add(Leave("Not now"));
        }

        /// <summary>One thing worth knowing, a different angle each week: weakest stat, next opponent, next level.</summary>
        static string Advice(CareerManager c)
        {
            var p = c.Player;
            var weak = StatType.Power;
            foreach (StatType st in Enum.GetValues(typeof(StatType))) if (p.Stat(st) < p.Stat(weak)) weak = st;
            var tips = new List<string> { "The soft spot is " + weak + ": " + p.Stat(weak) + ". Fix that before somebody else finds it." };
            var card = c.CardThisWeek();
            var foes = new List<string>();
            if (card != null) foes.Add(card.OpponentId);
            foreach (var o in c.Offers) if (!o.IsSafetyNet) foes.Add(o.OpponentId);
            foreach (string id in foes)
            {
                var n = c.World.Npc(id);
                if (n == null) continue;
                int[] v = { n.Power, n.Speed, n.Toughness, n.Charisma, n.Stamina };
                int best = 0;
                for (int i = 1; i < v.Length; i++) if (v[i] > v[best]) best = i;
                tips.Add((card != null && id == card.OpponentId ? "You have " : "There is an offer to face ") + Short(n.Name) + (card != null && id == card.OpponentId ? " this week" : "") + ". Watch the " + (StatType)best + ": that is where the trouble comes from.");
                break;
            }
            var next = c.GetTierProgress();
            if (!next.AtTop)
                tips.Add(next.Popularity < next.PopularityRequired
                    ? "The next level wants popularity " + next.PopularityRequired + ". You are on " + next.Popularity + ". Win, talk, be seen."
                    : "The crowd is ready for the next level. Now get the prestige: big matches, good ones.");
            var pupil = c.Save.Protege;
            if (pupil.Active) tips.Add(Short(pupil.Name) + " watches how you train. Every session you put in, the kid gets better too.");
            return tips[c.Week % tips.Count];
        }

        // ------------------------------------------------------------------ locker room: bench, physio, promoter

        static WalkTalk BenchTalk(CareerManager c)
        {
            var p = c.Player;
            var t = new WalkTalk
            {
                Text = c.IsInjured ? "A quiet bench. " + Clip(Clean(p.Injury.Description), 60) + ": " + Weeks(p.Injury.WeeksRemaining) + " to go."
                    : "Your bench. Wear " + p.Wear + " of " + Balance.WearMax + ", confidence " + p.Confidence + ".",
            };
            var actions = c.GetAvailableActions();
            foreach (var kind in new[] { CareerActionType.Rest, CareerActionType.Rehab })
            {
                bool rest = kind == CareerActionType.Rest;
                if (!rest && !c.NeedsRehab) continue;
                var a = actions.Find(x => x.Type == kind);
                int after = Math.Max(0, p.Wear - (rest ? Balance.RestWearRecovery + (c.Owns(Purchase.IceBath) ? Balance.IceBathRestBonus : 0) : Balance.RehabWearRecovery));
                t.Add(Act(c, rest ? "Rest" : "Rehab", (a?.Description ?? "Not right now.") + " Wear " + p.Wear + " -> " + after + ".",
                    rest ? CareerAction.Rest() : CareerAction.Rehab(), a != null));
            }
            return t.Add(Leave("Get up"));
        }

        static WalkTalk PhysioTalk(CareerManager c)
        {
            int wear = c.Player.Wear;
            string state = wear == 0 ? "Not a scratch. I have nothing to do and I resent it."
                : wear < 25 ? "Fresh enough. Keep it that way and we can stay friends."
                : wear < Balance.UiWearWarn ? "A bit stiff. Nothing a rest would not sort."
                : wear < Balance.UiWearDanger ? "Worn down. That knee is filing complaints."
                : "Running on fumes. Rest, or somebody carries you out.";
            var t = new WalkTalk { Speaker = "The physio", Text = "Wear " + wear + ". " + state };
            string why = wear == 0 ? "Nothing to fix."
                : c.PhysioWaitWeeks > 0 ? "Booked out for " + Weeks(c.PhysioWaitWeeks) + "."
                : c.Player.Money < c.PhysioCost ? "Costs " + Money(c.PhysioCost) + ". You have " + Money(c.Player.Money) + "."
                : !c.CanHirePhysio ? "Not right now." : null;
            t.Add(new WalkChoice
            {
                Label = "Book a session", Do = WalkDo.HirePhysio, Enabled = why == null,
                Detail = why ?? Money(c.PhysioCost) + ". Wear " + wear + " -> " + Math.Max(0, wear - Balance.PhysioWearRelief)
                    + ". Again in " + Weeks(Balance.PhysioEveryWeeks) + ". No week used.",
            });
            AddOffer(c, t, "The physio", Purchase.IceBath);
            return t.Add(Leave("Not now"));
        }

        // ------------------------------------------------------------------ the big things to buy

        /// <summary>Nobody brings up a price that is a dream away: from a third of it on, they do.</summary>
        static bool ForSale(CareerManager c, Purchase what) => !c.Owns(what) && c.Player.Money * 3 >= c.PurchaseCost(what);

        static void AddOffer(CareerManager c, WalkTalk t, string speaker, Purchase what)
        {
            if (!ForSale(c, what)) return;
            string cost = Money(c.PurchaseCost(what)), effect = c.PurchaseEffect(what);
            string label = what == Purchase.GymKit ? "New gym equipment" : what == Purchase.IceBath ? "An ice bath" : "A proper entrance";
            string pitch = what == Purchase.GymKit ? "A real power rack, plates that match, and a sign on the wall. This place would finally look like you mean it."
                : what == Purchase.IceBath ? "A steel tub, a chiller and a lot of ice. You will hate every minute in it, and you will wake up new."
                : "A gold robe, two towers of lamps and all the smoke the fire marshal allows. People pay to see somebody arrive.";
            var ask = new WalkTalk { Speaker = speaker, Text = pitch };
            string why = c.Player.Money < c.PurchaseCost(what) ? "Costs " + cost + ". You have " + Money(c.Player.Money) + "." : !c.CanBuy(what) ? "Not right now." : null;
            ask.Add(new WalkChoice { Label = "Buy it", Do = WalkDo.Buy, Buys = what, Enabled = why == null, Detail = why ?? cost + ". " + effect + " No week used." });
            ask.Add(Leave("Not now"));
            ask.Default = 1; // a lot of money: never on a careless press
            t.Add(new WalkChoice { Label = label, Do = WalkDo.More, Next = ask, Detail = cost + ". " + effect });
        }

        /// <summary>The coach has a dream too: a school, one step at a time, for a wrestler who has seen the top.</summary>
        static void AddSchool(CareerManager c, WalkTalk t)
        {
            if (!c.SchoolUnlocked || c.SchoolLevel >= CareerManager.SchoolSteps || c.Player.Money * 3 < c.SchoolStepCost) return;
            int step = c.SchoolLevel + 1;
            string cost = Money(c.SchoolStepCost), effect = CareerManager.SchoolStepEffect(step);
            var ask = new WalkTalk
            {
                Speaker = "The coach",
                Text = step == 1 ? "There is a hall behind this wall, empty for years. Knock through, lay some mats, and we teach kids to do this properly."
                    : step == 2 ? "They are queueing for one mat. Give them a ring of their own and I will give you wrestlers."
                    : "It is a real school now. It should carry a name, and the good ones should leave it with a contract.",
            };
            string why = c.Player.Money < c.SchoolStepCost ? "Costs " + cost + ". You have " + Money(c.Player.Money) + "." : !c.CanBuySchool ? "Not right now." : null;
            ask.Add(new WalkChoice { Label = "Do it", Do = WalkDo.BuySchool, Enabled = why == null, Detail = why ?? cost + ", then " + Money(step * Balance.SchoolUpkeepPerStep) + " a year. " + effect + " No week used." });
            ask.Add(Leave("Not now"));
            ask.Default = 1;
            t.Add(new WalkChoice { Label = step == 1 ? "Open a wrestling school" : step == 2 ? "The school: a second ring" : "The school: put a name on it", Do = WalkDo.More, Next = ask, Detail = cost + ". " + effect });
        }

        /// <summary>What is said once the money has changed hands.</summary>
        public static WalkTalk Paid(CareerManager c, WalkChoice bought, string speaker)
        {
            var t = new WalkTalk { Speaker = speaker };
            if (bought.Do == WalkDo.HirePhysio) t.Text = "There. Wear is down to " + c.Player.Wear + ". Try not to undo it all by Friday.";
            else if (bought.Do == WalkDo.HireCoach) t.Text = "Good. " + Weeks(c.CoachWeeksLeft) + ", every session with me watching. Do not be late.";
            else if (bought.Do == WalkDo.BuySchool)
            {
                t.Text = c.SchoolLevel <= 1 ? "Mind the dust. Two of them are in there already, and one of them can even fall. We have a school."
                    : c.SchoolLevel == 2 ? "Hear that? That is the sound of a ring being used wrong. Beautiful. Give me a year."
                    : "There it is, over the door. Long after your knees are gone, somebody will walk under that name and want to be you.";
                t.Add(new WalkChoice { Label = "Go and look", Do = WalkDo.GoSee, X = SpotX(WalkRooms.Gym, WalkSpotKind.Coach) + 165, Detail = CareerManager.SchoolStepEffect(c.SchoolLevel) });
            }
            else if (bought.Buys == Purchase.GymKit)
            {
                t.Text = "Look at that. New rack, new plates, and the sign is lit. Now go and earn it.";
                t.Add(new WalkChoice { Label = "Go and look", Do = WalkDo.GoSee, X = SpotX(WalkRooms.Gym, WalkSpotKind.Weights) + 60, Detail = c.PurchaseEffect(bought.Buys) });
            }
            else if (bought.Buys == Purchase.IceBath)
            {
                t.Text = "Bolted down, filled and freezing. Ten minutes after every match. I will be counting.";
                t.Add(new WalkChoice { Label = "Go and look", Do = WalkDo.GoSee, X = WalkRooms.LockerRoom.Standing[2] + 214, Detail = c.PurchaseEffect(bought.Buys) });
            }
            else t.Text = "Try it on. Look at you! The lamps and the smoke will be at the curtain on your next show night. " + c.PurchaseEffect(bought.Buys);
            return t.Add(Leave(bought.Do == WalkDo.Buy || bought.Do == WalkDo.BuySchool ? "Worth every cent" : "Thanks"));
        }

        /// <summary>Something on the promoter's desk worth the walk. The side job that is there when nothing else is doesn't count:
        /// a mark for it every week had players skip their own company's matches.</summary>
        static bool HasRealOffer(CareerManager c)
        {
            if (TakesBookings(c)) foreach (var o in c.Offers) if (!o.IsSafetyNet) return true;
            return false;
        }

        static bool TakesBookings(CareerManager c) => !c.IsYoungLion && !c.IsOnExcursion;

        static string PromoterName(CareerManager c)
        {
            var pd = PresetWrestlers.Promotion(c.Save.HomePromotionId);
            return pd == null ? "The promoter" : c.PromoterOf(pd);
        }

        static WalkTalk PromoterTalk(CareerManager c)
        {
            string name = PromoterName(c);
            var run = c.GetAvailableActions().Find(a => a.Type == CareerActionType.StartFinalRun);
            WalkTalk Say(string text)
            {
                var t = new WalkTalk { Speaker = name, Text = Clip(text, MaxText) }.Add(ContractChoice(c, name));
                if (run != null) t.Add(FinalRunChoice(c, run));
                AddOffer(c, t, name, Purchase.Entrance);
                t.Default = t.Choices.Count;
                return t.Add(Leave("Leave"));
            }

            if (c.IsYoungLion) return Say("Young Lions take no bookings. The dojo puts you on the card every week. Offers start when you graduate.");
            if (c.IsOnExcursion) return Say("The tour books your matches while you are away. Home offers start again when you return.");
            if (c.Offers.Count == 0)
            {
                if (c.IsInjured) return Say("Nothing on the desk, and nobody books the injured. Heal up. The week will pass.");
                return Say(OwnCard(c));
            }
            if (!HasRealOffer(c))
            {
                // Only the side job: the player's own match comes first, and the job waits behind an answer.
                var o = c.Offers[0];
                var job = new WalkTalk { Speaker = name };
                var own = Say(OwnCard(c));
                FillOffer(c, o, job, null, new WalkChoice { Label = "Back to my own card", Do = WalkDo.More, Next = own });
                own.Choices.Insert(0, new WalkChoice { Label = "Any side work?", Do = WalkDo.More, Next = job, Detail = "One night for " + Clean(o.PromotionName) + (c.CardThisWeek() != null ? ", instead of your own match." : ".") });
                own.Default = own.Choices.Count - 1;
                return own;
            }

            // With the farewell run or the entrance on the table too, the rarer business goes behind one answer.
            var business = ContractChoice(c, name);
            if (run != null || ForSale(c, Purchase.Entrance))
            {
                var other = new WalkTalk { Speaker = name, Text = "What else is on your mind?" };
                other.Add(business);
                if (run != null) other.Add(FinalRunChoice(c, run));
                AddOffer(c, other, name, Purchase.Entrance);
                other.Add(Leave("Leave"));
                business = new WalkChoice { Label = "Something else", Do = WalkDo.More, Next = other };
            }
            var talks = new List<WalkTalk>();
            foreach (var o in c.Offers) talks.Add(new WalkTalk { Speaker = name });
            for (int i = 0; i < talks.Count; i++) FillOffer(c, c.Offers[i], talks[i], talks.Count > 1 ? talks[(i + 1) % talks.Count] : null, business);
            return talks[0];
        }

        /// <summary>What the player's own company has for them this week, before anything else is said.</summary>
        static string OwnCard(CareerManager c)
        {
            var card = c.CardThisWeek();
            if (card != null) return "This week at " + Clean(card.PromotionName) + ": " + Bout(card) + ". Train or cut a promo first, then be there.";
            var tp = c.GetTierProgress();
            return (tp.AtTop ? "This is the top, and the desk is empty this week."
                : "No offers. Popularity " + tp.Popularity + " of " + tp.PopularityRequired + " for the next level.") + " Train, rest or cut a promo: the phone rings.";
        }

        /// <summary>"a title match against Grant Sterling".</summary>
        static string Bout(WeekCard card)
        {
            if (card.IsFinal)
                return "the last match of your career" + (card.IsTitle ? ", for the title" : "") + (string.IsNullOrEmpty(card.OpponentName) ? "" : ", against " + Clean(card.OpponentName));
            string what = card.IsDefence ? "a title defence" : card.IsTitle ? "a title match" : card.IsTournament ? "a tournament match" : card.IsGrudge ? "a grudge match"
                : card.IsTag ? "a tag match" : card.IsBigShow ? "a match on the big show" : "a match";
            if (string.IsNullOrEmpty(card.OpponentName)) return what + " nobody will tell you more about";
            return (card.IsTag && (card.IsTitle || card.IsDefence) ? what.Replace("title", "tag title") : what) + " against " + Clean(card.OpponentName) + AndPartner(card.IsTag, card.OpponentName);
        }

        /// <summary>A team is often booked under both names already ("Okafor & Vance").</summary>
        static string AndPartner(bool tag, string names) => tag && !names.Contains(" & ") ? " and partner" : "";

        /// <summary>"title match against Grant Sterling", to follow "your".</summary>
        static string OwnBout(WeekCard card) => card.IsFinal ? "last match ever" : string.IsNullOrEmpty(card.OpponentName) ? "match" : Bout(card).Substring(2);

        /// <summary>A week of work is not a week without a match, and nobody could know that from "uses the week".</summary>
        static string ThenTheMatch(CareerManager c)
        {
            var card = c.CardThisWeek();
            return card == null ? " Uses the week." : " Then your " + OwnBout(card) + " this week.";
        }

        static WalkChoice FinalRunChoice(CareerManager c, CareerAction run) => Act(c, run.Label, run.Description + " Uses the week.", run);

        static WalkChoice ContractChoice(CareerManager c, string speaker) =>
            new WalkChoice { Label = "My contract", Do = WalkDo.More, Next = Told(speaker, Standing(c)) };

        /// <summary>Contract, belts, tournament, the farewell run and who is out to get you, in words.</summary>
        static string Standing(CareerManager c)
        {
            var s = c.Save;
            var k = s.Contract;
            var said = new List<string>();
            if (!k.Active) said.Add(s.Player.Tier == 0 ? "No contract: the backyard has none." : "No contract. You are a free agent.");
            else
            {
                var pd = PresetWrestlers.Promotion(k.PromotionId);
                said.Add("Contract with " + (pd != null ? pd.Name : k.PromotionId) + ": " + Money(k.PayPerWeek) + " a week, " + k.WeeksRemaining + " of " + Weeks(k.WeeksTotal) + " left.");
            }
            string Belt(string id) => s.World.Title(id)?.Name ?? id;
            if (!string.IsNullOrEmpty(s.CurrentTitleId)) said.Add("Champion: " + Belt(s.CurrentTitleId) + ".");
            if (!string.IsNullOrEmpty(s.CurrentTagTitleId)) said.Add("Tag champion: " + Belt(s.CurrentTagTitleId) + ".");
            if (s.Tournament.Active) said.Add(s.Tournament.Name + ": " + s.Tournament.Wins + " won, " + s.Tournament.Losses + " lost" + (s.Tournament.InFinal ? ", and you are in the final." : "."));
            if (s.MarkedMan.Active) said.Add("Marked man: tougher opponents for " + s.MarkedMan.MatchesRemaining + " more matches.");
            if (s.FinalRun.Active) said.Add("The farewell run is on: " + Weeks(s.FinalRun.WeeksRemaining) + " left.");
            return Clean(string.Join(" ", said));
        }

        /// <summary>Something told over as many boxes as it needs.</summary>
        static WalkTalk Told(string speaker, string text)
        {
            var pages = Pages(text);
            WalkTalk after = null;
            for (int i = pages.Count - 1; i >= 0; i--)
            {
                var page = new WalkTalk { Speaker = speaker, Text = pages[i] };
                if (after != null) page.Add(new WalkChoice { Label = "Go on", Do = WalkDo.More, Next = after });
                page.Add(Leave("Leave"));
                after = page;
            }
            return after;
        }

        static void FillOffer(CareerManager c, Offer o, WalkTalk t, WalkTalk next, WalkChoice business)
        {
            bool contract = o.Kind == OfferKind.Contract, hurt = !contract && c.IsInjured;
            string head = Clean(o.Headline).Replace(" (" + Weeks(o.ContractWeeks) + ")", ""), opp = Clean(o.OpponentName);
            string terms = (opp.Length > 0 && !head.Contains(opp) ? " Against " + opp + AndPartner(o.IsTag, opp) + "." : "")
                + (contract ? " " + Money(o.Pay) + " a week for " + Weeks(o.ContractWeeks) + "." : " Pays " + Money(o.Pay) + ".");
            t.Text = Clip(head, MaxText - terms.Length - 1) + "." + terms;

            var facts = new List<string>();
            if (o.Earned) facts.Add("earned");
            if (!contract || opp.Length > 0)
            {
                facts.Add("Tier " + o.DifficultyTier + " opposition");
                if (o.IsTag) facts.Add("tag");
                if (o.Booking == BookingKind.DreamMatch) facts.Add("dream match");
                else if (o.Stakes == Stakes.Title) facts.Add("title match");
                else if (o.Stakes == Stakes.Grudge) facts.Add("grudge match");
                else if (o.Stakes != Stakes.Standard) facts.Add("tournament");
                else facts.Add("standard stakes");
                if (o.Stipulation == MatchStipulation.Hardcore) facts.Add("hardcore");
                else if (o.Stipulation == MatchStipulation.IronMan) facts.Add("iron man");
                else if (o.Stipulation != MatchStipulation.Standard) facts.Add("2 out of 3 falls");
            }
            int left = o.ExpiresWeek - c.Week;
            string expiry = left <= 1 ? "Expires this week." : "Expires in " + left + " weeks.";
            string listed = string.Join(", ", facts);
            if (listed.Length > 0) listed = char.ToUpperInvariant(listed[0]) + listed.Substring(1) + ". ";
            string detail = hurt ? "Injured: bookings wait until you're healed." : listed + expiry + (contract || c.CardThisWeek() == null ? " Uses the week." : " Instead of your " + OwnBout(c.CardThisWeek()) + ".");
            t.Add(Act(c, contract ? "Sign" : "Accept", detail, CareerAction.Accept(o.Id), !hurt));
            if (o.IsReSign) t.Add(new WalkChoice { Label = "Let the contract run out", Do = WalkDo.More, Next = LastWord(c, o, t), Detail = "Ends your time at " + Clean(o.PromotionName) + ". You will be asked again." });
            else t.Add(Act(c, "Not that one", "Turns it down." + ThenTheMatch(c), CareerAction.Decline(o.Id)));

            // The rest of the card: who, where, what kind, and the small print.
            string kind = contract ? (o.IsReSign ? "A re-signing" : "A contract") : Kind(o.Booking);
            string more = Clean(o.PromotionName) + ", Tier " + o.Tier + " (" + TierName(o.Tier) + "). " + kind + "."
                + (o.Earned ? " You earned this one." : "") + (o.IsSafetyNet ? " Side work, for a week with nothing better." : "") + " " + Clean(o.Description);
            if (!contract && o.Booking != BookingKind.TournamentSlot) more = more.Trim() + " " + CareerManager.ChosenBookingNote;
            var pages = Pages(more.Trim());
            WalkTalk after = t;
            for (int i = pages.Count - 1; i >= 0; i--)
            {
                var page = new WalkTalk { Speaker = t.Speaker, Text = pages[i] };
                page.Add(new WalkChoice { Label = i == pages.Count - 1 ? "Back to the offer" : "Go on", Do = WalkDo.More, Next = after });
                page.Add(Leave("Leave"));
                after = page;
            }
            t.Add(new WalkChoice { Label = "Tell me more", Do = WalkDo.More, Next = after });
            if (next != null) t.Add(new WalkChoice { Label = "Next offer", Do = WalkDo.More, Next = next });
            t.Add(business);
            t.Add(Leave("Leave"));
        }

        /// <summary>Walking away from a contract costs a level, the belts and most of the name: asked once more, with the way out
        /// never on the first answer nor on the one that led here.</summary>
        static WalkTalk LastWord(CareerManager c, Offer o, WalkTalk offer)
        {
            int tier = c.Player.Tier;
            string cost = "Are you sure? You would be released this week" + (tier > 0 ? ", down to " + TierName(tier - 1) : "")
                + (!string.IsNullOrEmpty(c.Save.CurrentTitleId) || !string.IsNullOrEmpty(c.Save.CurrentTagTitleId) ? ", without your belt" : "") + ", and people forget fast.";
            var sure = new WalkTalk { Speaker = offer.Speaker, Text = Clip(cost, MaxText) };
            sure.Add(new WalkChoice { Label = "Back to the offer", Do = WalkDo.More, Next = offer });
            sure.Add(Leave("I need to think"));
            sure.Add(Act(c, "Yes, let it run out", "Ends the contract. Uses the week.", CareerAction.Decline(o.Id)));
            return sure;
        }

        static string Kind(BookingKind b)
        {
            switch (b)
            {
                case BookingKind.IndieSpot: return "Indie spot";
                case BookingKind.TitleShot: return "Title shot";
                case BookingKind.TagTitleShot: return "Tag title shot";
                case BookingKind.TournamentSlot: return "Tournament slot";
                case BookingKind.Grudge: return "Grudge match";
                case BookingKind.OldRivalRematch: return "Old rival rematch";
                case BookingKind.ProveItTitleShot: return "Prove-it title shot";
                case BookingKind.LegendReturns: return "A legend returns";
                case BookingKind.DreamMatch: return "Dream match";
                default: return "Booking";
            }
        }

        static readonly string[] TierNames = { "Backyard", "Regional Indies", "Mid-size Promotion", "Big Promotion" };

        static string TierName(int tier) => TierNames[Math.Max(0, Math.Min(TierNames.Length - 1, tier))];

        // ------------------------------------------------------------------ locker room: the TV and the calendar

        static WalkTalk TvTalk(CareerManager c)
        {
            var w = c.Save.World;
            string headline = w.Marquee?.Headline;
            if (string.IsNullOrEmpty(headline) && w.News.Count > 0) headline = w.News[w.News.Count - 1].Headline;
            var t = new WalkTalk { Text = string.IsNullOrEmpty(headline) ? "A man selling knives. No wrestling news yet." : Clip(Clean(headline), MaxText) };
            t.Add(new WalkChoice { Label = "The news", Do = WalkDo.OpenPage, Page = WalkPage.World, Detail = "Companies, champions, the rival, headlines." });
            var matches = c.Save.MatchHistory;
            var last = matches.Count > 0 ? matches[matches.Count - 1] : null;
            t.Add(new WalkChoice
            {
                Label = "Your last match", Do = WalkDo.WatchTape, Enabled = last != null,
                Detail = last == null ? "No tape yet. Wrestle somebody first."
                    : Clip((last.Won ? "Won" : "Lost") + " against " + Clean(last.OpponentName) + ". The highlights again.", MaxText),
            });
            return t.Add(Leave("Switch it off"));
        }

        /// <summary>What is worth remembering about a week, most important first.</summary>
        static readonly string[] BigEntries =
        {
            "TITLE_WIN", "TITLE_LOSS", "TIER_UP", "TIER_DOWN", "FALL", "FALL_WARNING", "RELEASE", "INJURY", "TOURNAMENT_WIN", "GRADUATION",
            "SIGN", "GOAL_DONE", "SEASON_MET", "SEASON_MISSED", "TITLE_DEFENSE", "WARNING", "RECOVERED", "MATCH", "REHAB", "REST",
        };

        static WalkTalk CalendarTalk(CareerManager c)
        {
            var s = c.Save;
            string text = "Week " + c.Week + ".";

            CalendarEventDef show = null;
            int away = int.MaxValue;
            var pd = PresetWrestlers.Promotion(s.HomePromotionId);
            if (pd?.Calendar != null)
                foreach (var e in pd.Calendar)
                {
                    int n = World.Calendar.WeeksUntil(e, c.Week);
                    if (n < away) { show = e; away = n; }
                }
            string ahead = show == null ? "" : " Next big show: " + Clean(show.Name) + (away == 0 ? ", this week." : " in " + Weeks(away) + ".");

            CareerLogEntry big = null;
            int rank = BigEntries.Length;
            for (int i = s.History.Count - 1; i >= 0 && s.History[i].Week >= c.Week - 1; i--)
            {
                if (s.History[i].Week != c.Week - 1) continue;
                int r = Array.IndexOf(BigEntries, s.History[i].Type);
                if (r >= 0 && r < rank) { big = s.History[i]; rank = r; }
            }
            if (big != null && big.Detail.Length > 0)
            {
                string last = Clip(Clean(big.Detail), MaxText - text.Length - ahead.Length - 13);
                text += " Last week: " + last + (".!?".IndexOf(last[last.Length - 1]) < 0 ? "." : "");
            }
            if (text.Length + ahead.Length <= MaxText) text += ahead;
            if (big == null && ahead.Length == 0) text += " Nothing circled.";

            string why = c.PendingFall != null ? "Something has to be faced first." : c.PendingMatch != null ? "A match is booked. That comes first." : null;
            var t = new WalkTalk { Text = Clip(text, MaxText) };
            t.Add(new WalkChoice
            {
                Label = "Let the week go by", Do = WalkDo.QuickWeek, Enabled = why == null,
                Detail = why ?? "A sensible move is picked for you. Any match happens off-screen.",
            });
            foreach (int weeks in Balance.UiSkipWeekChoices)
                t.Add(new WalkChoice
                {
                    Label = "Take " + weeks + " weeks off", Do = WalkDo.SkipTime, Weeks = weeks, Enabled = why == null,
                    Detail = why ?? "No matches, wear recovers, the world keeps turning.",
                });
            t.Add(new WalkChoice { Label = "Look back", Do = WalkDo.OpenPage, Page = WalkPage.History, Detail = "Matches, timeline, record, rivalries, Hall of Fame." });
            return t.Add(Leave("Leave it"));
        }

        // ------------------------------------------------------------------ choices and words

        static WalkChoice Leave(string label, string detail = "") => new WalkChoice { Label = label, Detail = detail, Do = WalkDo.Leave };

        /// <summary>A week-spending choice. A booked match or a fall comes first, and the game opens those itself.</summary>
        static WalkChoice Act(CareerManager c, string label, string detail, CareerAction a, bool enabled = true)
        {
            bool free = c.PendingMatch == null && (c.PendingFall == null || a.EventId == c.PendingFall.Id);
            return new WalkChoice { Label = label, Detail = Clip(Clean(detail), MaxText), Enabled = enabled && free, Do = WalkDo.Act, Action = a };
        }

        static string Money(int m) => "$" + m.ToString("N0", CultureInfo.InvariantCulture);

        static string Weeks(int n) => n + (n == 1 ? " week" : " weeks");

        static string Clean(string s) => (s ?? "").Replace(" \u2014 ", ", ").Replace("\u2014", ", ").Replace('{', '(').Replace('}', ')').Trim();

        static string Clip(string s, int max)
        {
            if (s.Length <= max) return s;
            int cut = s.LastIndexOf(' ', max - 3);
            return s.Substring(0, cut > 0 ? cut : max - 3).TrimEnd(',', '.', ':', ';') + "...";
        }

        /// <summary>Long text as several boxes, broken after a sentence where possible.</summary>
        static List<string> Pages(string text)
        {
            var pages = new List<string>();
            while (text.Length > MaxText)
            {
                int cut = -1;
                for (int i = MaxText - 1; i > MaxText / 3 && cut < 0; i--)
                    if (text[i] == ' ' && ".!?".IndexOf(text[i - 1]) >= 0) cut = i;
                if (cut < 0) cut = text.LastIndexOf(' ', MaxText);
                if (cut <= 0) cut = MaxText;
                pages.Add(text.Substring(0, cut).Trim());
                text = text.Substring(cut).Trim();
            }
            pages.Add(text);
            return pages;
        }

        /// <summary>A wrestler's name as the room says it: no nickname, last word.</summary>
        static string Short(string name)
        {
            var parts = (name ?? "").Split(' ');
            return parts.Length == 0 ? "" : parts[parts.Length - 1].Trim('"');
        }

        static int Pick(CareerManager c, int week, string key, int salt)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (char ch in key) h = (h ^ ch) * 16777619u; // string.GetHashCode differs from run to run
                return CareerRng.Hash(c.Save.Seed, week, Stream, (int)h + salt * 7919);
            }
        }

        /// <summary>
        /// A line from the pools, only from those at places with the week's parity: so the same person never says the
        /// same line two weeks running, even when the pools change in between.
        /// </summary>
        static string Line(CareerManager c, int week, string key, int salt, params string[][] pools)
        {
            var open = new List<string>();
            foreach (var pool in pools)
                for (int i = week & 1; i < pool.Length; i += 2) open.Add(pool[i]);
            return open[Pick(c, week, key, salt) % open.Count];
        }

        // ------------------------------------------------------------------ greetings

        static string Greeting(CareerManager c, NpcWrestler n)
        {
            var pools = Relation(c, n);
            if (pools == null)
            {
                var manner = ArchetypeLines[(int)n.Archetype];
                int gap = n.Popularity - c.Player.CurrentPopularity();
                pools = gap >= 15 ? new[] { manner, AboveLines } : gap <= -15 ? new[] { manner, BelowLines }
                    : string.IsNullOrEmpty(c.Save.CurrentTitleId) ? new[] { manner, NeutralLines } : new[] { manner, YourBeltLines };
            }
            string text = Fill(c, n, Line(c, c.Week, n.Id, 5, pools));
            // Some weeks what they are doing shows too.
            int h = Pick(c, c.Week, n.Id, 6);
            var tics = Tics[(int)n.Archetype];
            string tic = " " + tics[h / 2 % tics.Length];
            if (h % 2 == 0 && text.Length + tic.Length <= MaxText) text += tic;
            return Clip(text, MaxText);
        }

        /// <summary>What stands between the two, strongest first. Null: nothing much.</summary>
        static string[][] Relation(CareerManager c, NpcWrestler n)
        {
            var s = c.Save;
            var f = s.Feud;
            if (c.InFeudWith(n.Id)) return new[] { f.Stage >= 3 ? FeudEndLines : FeudLines };
            if (s.Partner.Active && s.Partner.NpcId == n.Id) return new[] { s.Partner.Trust < Balance.PartnerTrustStart ? ShakyPartnerLines : PartnerLines };
            if (s.Stable.Active && s.Stable.MemberIds.Contains(n.Id)) return new[] { StableLines };
            if (s.Stable.Active && s.Stable.RivalIds.Contains(n.Id)) return new[] { RivalStableLines };
            if (s.Rival.NpcId == n.Id) return new[] { RivalLines };
            if (f != null && f.GrudgeId == n.Id) return new[] { GrudgeLines };
            if (f != null && f.FriendId == n.Id) return new[] { FavourLines };
            var r = c.Rivalry(n.Id);
            if (r != null && r.Meter >= 50) return new[] { HeatLines };
            if (s.YoungLion.Active && s.YoungLion.ClassmateId == n.Id) return new[] { ClassmateLines };
            if (r != null && r.Meetings > 0 && c.Week - r.LastWeek <= 4) return new[] { r.PlayerWonLast ? JustBeatenLines : JustWonLines };
            foreach (var name in c.SchoolGraduates) if (name == n.Name) return new[] { c.SchoolFounder == s.Player.Name ? PupilLines : GraduateLines };
            var title = c.World.TopTitle(s.HomePromotionId);
            if (title != null && !title.Vacant && !title.ChampionIsPlayer && title.ChampionId == n.Id) return new[] { ChampionLines };
            if (r != null && r.PlayerWins != r.PlayerLosses) return new[] { r.PlayerWins > r.PlayerLosses ? TrailingLines : LeadingLines };
            return null;
        }

        static string Fill(CareerManager c, NpcWrestler n, string line)
        {
            var r = c.Rivalry(n.Id);
            return line.Replace("{me}", c.Player.Name)
                .Replace("{founder}", c.SchoolFounder ?? "")
                .Replace("{theirs}", r == null ? "0" : r.PlayerLosses.ToString())
                .Replace("{yours}", r == null ? "0" : r.PlayerWins.ToString());
        }

        // ------------------------------------------------------------------ show night

        public static List<WalkPerson> ShowNightPeople(CareerManager c, PendingMatch pm)
        {
            var at = WalkRooms.Corridor.Standing;
            var list = new List<WalkPerson>();
            var friend = Friend(c, pm);
            if (friend != null)
            {
                var p = Person(c, friend, WalkPlace.Corridor, at[0]);
                p.FacesRight = false; p.Alert = true;
                list.Add(p);
            }
            var second = pm.IsTitleMatch || pm.IsBigShow || pm.IsShowdown || pm.IsFinalMatch
                ? Staff(Promoter, PromoterName(c), WalkPlace.Corridor, WalkSpotKind.Person, at[1], PixelOutfit.Suit, Archetype.Showman)
                : Staff(Stagehand, "The stagehand", WalkPlace.Corridor, WalkSpotKind.Person, at[1], PixelOutfit.Tracksuit, Archetype.Technician);
            second.Alert = true;
            list.Add(second);
            return list;
        }

        /// <summary>Tonight's partner, else a partner, stablemate or somebody owed a favour, else a colleague. Never the opponent.</summary>
        static NpcWrestler Friend(CareerManager c, PendingMatch pm)
        {
            var s = c.Save;
            bool Fits(NpcWrestler n) => Here(c, n) && n.Id != pm.OpponentId && !(pm.OpponentName ?? "").Contains(n.Name) && n.Id != s.Rival.NpcId && !c.InFeudWith(n.Id);
            var ids = new List<string>();
            var tonight = s.World.Roster.Find(n => n.Name == pm.PartnerName);
            if (tonight != null) ids.Add(tonight.Id);
            if (s.Partner.Active) ids.Add(s.Partner.NpcId);
            if (s.Stable.Active) ids.AddRange(s.Stable.MemberIds);
            if (s.Feud != null) ids.Add(s.Feud.FriendId);
            foreach (var id in ids)
            {
                var n = s.World.Npc(id);
                if (Fits(n)) return n;
            }
            var pool = s.World.Available(s.HomePromotionId);
            pool.RemoveAll(n => !Fits(n));
            return pool.Count == 0 ? null : pool[Pick(c, pm.Week, "corridor", 7) % pool.Count];
        }

        /// <summary>At the curtain: the corner's read on the opposition and one quick pick, in the order of
        /// <see cref="GamePlans.All"/>. Null when this match has no plans.</summary>
        public static WalkTalk Plans(PendingMatch pm)
        {
            var cfg = pm.Config;
            if (!Balance.GamePlanEnabled || cfg == null || cfg.Tutorial) return null;
            var t = new WalkTalk { Speaker = "Your corner", Text = GamePlans.Scouting(cfg.TeamA, cfg.TeamB) + " How do you want to fight tonight?" };
            foreach (var p in GamePlans.All) t.Add(new WalkChoice { Label = GamePlans.Name(p), Detail = GamePlans.Describe(p) });
            t.Default = Math.Max(0, Array.IndexOf(GamePlans.All, cfg.PlanA));
            return t;
        }

        public static WalkTalk ShowNight(CareerManager c, PendingMatch pm, string personId)
        {
            var who = ShowNightPeople(c, pm).Find(p => p.Id == personId);
            if (who == null) return null;
            var t = c.Rivalry(pm.OpponentId);
            bool staff = personId == Promoter || personId == Stagehand;
            string[] pool;
            if (staff)
                pool = pm.IsFinalMatch ? CrowdLastLines : pm.IsShowdown ? CrowdHugeLines : pm.IsTitleMatch ? CrowdTitleLines
                    : pm.IsBigShow || pm.IsTournament || pm.IsDreamMatch ? CrowdBigLines : CrowdLines;
            else
                pool = pm.IsFinalMatch ? TonightLastLines : pm.IsShowdown ? TonightShowdownLines : pm.IsTitleMatch ? (pm.PlayerIsChampion ? TonightDefenceLines : TonightTitleLines)
                    : pm.IsGrudge ? TonightGrudgeLines : pm.IsTag ? TonightTagLines
                    : t != null && t.Meetings > 0 ? (t.PlayerWins >= t.PlayerLosses ? TonightAheadLines : TonightBehindLines) : TonightLines;
            string text = Line(c, pm.Week, personId, 8, pool)
                .Replace("{me}", c.Player.Name)
                .Replace("{opp}", pm.OpponentName)
                .Replace("{arena}", string.IsNullOrEmpty(pm.ArenaName) ? "the building" : pm.ArenaName);
            return new WalkTalk { Speaker = who.Name, Text = Clip(Clean(text), MaxText) }.Add(Leave("See you after"));
        }
    }
}
