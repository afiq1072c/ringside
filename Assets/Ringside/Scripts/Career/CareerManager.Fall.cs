using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    public sealed partial class CareerManager
    {
        // ------------------------------------------------------------------ weekly clocks (age + wear are the only two career clocks)

        void WeeklyClocks(Random rng)
        {
            var p = _s.Player;
            if (p.Injury.WeeksRemaining > 0)
            {
                p.Injury.WeeksRemaining--;
                if (p.Injury.WeeksRemaining == 0)
                {
                    _s.PostInjuryReturn = true;
                    Log("RECOVERED", "Cleared to wrestle" + (p.Injury.StatPenalty > 0 ? " (rehab to clear the -" + p.Injury.StatPenalty + " penalty)" : ""));
                }
            }
            if (p.SurgeryProtectWeeks > 0) p.SurgeryProtectWeeks--;

            p.AgeWeeks++;
            if (p.AgeWeeks >= Balance.WeeksPerYear)
            {
                p.AgeWeeks = 0;
                p.Age++;
                if (p.Age > Balance.AgeDeclineStart)
                {
                    int pts = p.Age > Balance.AgeDeclineFastStart ? Balance.AgeDeclineFastPerYear : Balance.AgeDeclinePerYear;
                    pts = (int)Math.Round(pts * (1 + p.StubbornLevel * Balance.StubbornAgeDeclinePerLevel));
                    for (int i = 0; i < pts; i++)
                    {
                        var st = (StatType)rng.Next(5);
                        if (p.Stat(st) > Balance.AgeDeclineStatFloor) p.SetStat(st, p.Stat(st) - 1);
                    }
                    Log("AGE", "Turned " + p.Age + ": -" + pts + " stat points");
                }
            }

            var mm = _s.MarkedMan;
            if (mm.Active && _s.Week - mm.StartWeek >= Balance.MarkedManWeeks) ClearMarkedMan(Balance.MarkedManWeeks + " weeks passed");

            var pt = _s.Partner;
            if (pt.Active && pt.InjuredWeeks > 0)
            {
                pt.InjuredWeeks--;
                if (pt.InjuredWeeks == 0 && pt.CarryArc)
                {
                    pt.CarryArc = false;
                    pt.Trust = Math.Min(100, pt.Trust + Balance.PartnerCarryReturnTrust);
                    Log("PARTNER", pt.Name + " is back. You carried the team; trust " + pt.Trust);
                }
            }

            if (_s.Protege.Active) GrowProtege(Balance.ProtegeGrowthPerWeek);
            if (_s.FinalRun.Active && _s.FinalRun.WeeksRemaining > 0) _s.FinalRun.WeeksRemaining--;
            _s.Cooldowns.RemoveAll(c => c.UntilWeek <= _s.Week);
        }

        // ------------------------------------------------------------------ events

        static EventOption Opt(string label, string preview) => new EventOption { Label = label, ConsequencePreview = preview };

        CareerEvent AddEvent(CareerEventKind kind, string title, string text, EventOption[] options, int safe, string subject)
        {
            var e = new CareerEvent
            {
                Id = NextId("event"), Kind = kind, Title = title, Text = text, SafeOptionIndex = safe, CreatedWeek = _s.Week,
                ExpiresWeek = _s.Week + Balance.EventExpiryWeeks, SubjectId = subject ?? "",
            };
            e.Options.AddRange(options);
            _s.Events.Add(e);
            Log("EVENT", title + ": " + text);
            return e;
        }

        void GenerateEvents(Random rng)
        {
            // Expired choice events resolve with their safe option (never a trap).
            for (int i = _s.Events.Count - 1; i >= 0; i--)
            {
                var e = _s.Events[i];
                if (e.ExpiresWeek > _s.Week || e.Kind == CareerEventKind.ExcursionReturn) continue;
                Missed("event", e.Title + ": " + e.Options[e.SafeOptionIndex].Label + " (auto)");
                ApplyEventOption(e, e.SafeOptionIndex, true);
            }
            if (_s.Events.Count >= Balance.MaxPendingEvents) return;
            var p = _s.Player;
            double roll = rng.NextDouble();
            if (roll < Balance.FlavorEventChance)
            {
                // Only the moments that have not come round lately.
                var fresh = new List<int>();
                for (int i = 0; i < FlavorBank.FlavorKeys.Length; i++)
                    if (EventAllowed(FlavorBank.FlavorKeys[i], Balance.FlavorCooldownWeeks, Balance.FlavorLifetime)) fresh.Add(i);
                if (fresh.Count == 0) return;
                int k = fresh[rng.Next(fresh.Count)];
                NoteEvent(FlavorBank.FlavorKeys[k]);
                string text = Flavor.Compose(FlavorBank.FlavorKeys[k], CareerSlots());
                Log("MOMENT", FlavorBank.FlavorTitles[k] + ": " + text); // nothing to decide: it is news
            }
            else if (p.Tier == 2 && roll < Balance.FlavorEventChance + Balance.SponsorEventChance && EventAllowed("sponsor", Balance.SponsorCooldownWeeks, Balance.SponsorLifetime))
            {
                NoteEvent("sponsor");
                AddEvent(CareerEventKind.Sponsor, "Sponsor Deal", Flavor.Compose("event.sponsor_deal", CareerSlots()),
                    new[] { Opt("Take the money", "+" + Balance.SponsorMoney + " money, -" + Balance.SponsorScrutinyConfidence + " confidence (scrutiny)."), Opt("Pass", "+" + Balance.SponsorPassConfidence + " confidence: you answer to nobody.") }, 1, "");
            }
            else if (p.Tier == 3 && roll < Balance.FlavorEventChance + Balance.MediaEventChance && EventAllowed("media", Balance.MediaCooldownWeeks, Balance.MediaLifetime))
            {
                NoteEvent("media");
                AddEvent(CareerEventKind.Media, "Press Conference", Flavor.Compose("event.press", CareerSlots()),
                    new[] { Opt("Talk big", "+" + Balance.MediaPopularity + " popularity" + (RivalWentHome ? "." : ", more heat with " + _s.Rival.Name + ".")), Opt("Stay humble", "+" + Balance.MediaConfidence + " confidence.") }, 1, "");
            }
            // Comeback-only: veteran traits.
            if (ComebackUnlocked && _s.VeteranTraitOffered < p.FallsThisWrestler && !HasEventOfKind(CareerEventKind.VeteranTrait))
            {
                var opts = new List<EventOption>();
                var names = new List<string>();
                foreach (var t in new[] { Trait.OldLion, Trait.RingGeneral })
                {
                    if (p.Has(t)) continue;
                    names.Add(t.ToString());
                    opts.Add(Opt(t == Trait.OldLion ? "Old Lion" : "Ring General", t == Trait.OldLion ? "+10% momentum gains when below 20 momentum." : "Opponents land finishers less often."));
                }
                _s.VeteranTraitOffered = p.FallsThisWrestler;
                if (opts.Count > 0)
                {
                    opts.Add(Opt("Not now", "Keep your current traits."));
                    AddEvent(CareerEventKind.VeteranTrait, "The Old Dog Learns", "The fall taught you something the rookies don't know yet.", opts.ToArray(), 0, string.Join(",", names));
                }
            }
        }

        bool HasEventOfKind(CareerEventKind k)
        {
            foreach (var e in _s.Events) if (e.Kind == k) return true;
            return false;
        }

        void ApplyEventOption(CareerEvent e, int idx, bool auto)
        {
            _s.Events.Remove(e);
            var p = _s.Player;
            switch (e.Kind)
            {
                case CareerEventKind.RivalHandshake:
                    if (idx == 0) RememberKindness(e.SubjectId); else RememberSlight(e.SubjectId);
                    if (idx == 0) { var r = Rivalry(e.SubjectId); if (r != null) { AddRivalry(r, -Balance.RivalryHandshake); Log("RIVALRY", "You shook hands with " + r.OpponentName + ". Rivalry heat: " + r.Meter + " of " + Balance.RivalryMax + "."); } }
                    break;
                case CareerEventKind.RivalManagerTaunt:
                case CareerEventKind.Media:
                    if (idx == 0)
                    {
                        var rnpc = _s.World.Npc(_s.Rival.NpcId);
                        if (rnpc != null) { var r = GetOrCreateRivalry(rnpc.Id, rnpc.Name); AddRivalry(r, Balance.PromoCalloutRivalry); }
                        AddPopularity(e.Kind == CareerEventKind.Media ? Balance.MediaPopularity : 1);
                    }
                    else if (e.Kind == CareerEventKind.Media) AddConfidence(Balance.MediaConfidence);
                    break;
                case CareerEventKind.Sponsor:
                    if (idx == 0) { p.Money += Balance.SponsorMoney; AddConfidence(-Balance.SponsorScrutinyConfidence); }
                    else AddConfidence(Balance.SponsorPassConfidence);
                    break;
                case CareerEventKind.VeteranTrait:
                    var names = e.SubjectId.Split(',');
                    if (idx < names.Length && Enum.TryParse(names[idx], out Trait t) && !p.Has(t))
                    {
                        p.Traits.Add(t);
                        Log("TRAIT", "Veteran trait unlocked: " + t);
                    }
                    break;
                case CareerEventKind.ExcursionOffer:
                    if (idx == 0) StartExcursion();
                    else Log("EXCURSION", "Stayed home.");
                    break;
                case CareerEventKind.FeudOpening:
                case CareerEventKind.FeudAttack:
                case CareerEventKind.FeudStakes:
                case CareerEventKind.FeudLesson:
                case CareerEventKind.FeudAftermath:
                    ResolveFeudEvent(e, idx);
                    break;
                case CareerEventKind.YearGoal:
                    ChooseGoal(e, idx);
                    break;
                case CareerEventKind.StableInvite:
                    if (idx == 0) JoinStable();
                    else { RememberSlight(e.SubjectId); _s.Stable.LastWeek = _s.Week; _s.Stable.MemberIds.Clear(); _s.Stable.RivalIds.Clear(); }
                    break;
                case CareerEventKind.StableChallenge:
                    if (idx == 0) TakeStableLead(e);
                    else _s.Stable.Standing = Math.Min(100, _s.Stable.Standing + Balance.StableLoyalStanding);
                    break;
                case CareerEventKind.ExcursionReturn:
                    TakeNewIdentity(e, idx);
                    break;
                case CareerEventKind.FinalMatchDecision:
                    if (idx == 0) RetireToMentor("hung up the boots after the Final Match");
                    else Log("FINAL_RUN", "\"Not done yet.\" The boots stay on.");
                    break;
            }
            if (!auto) Log("EVENT_CHOICE", e.Title + ": " + e.Options[idx].Label);
        }

        // ------------------------------------------------------------------ the Fall cycle

        static FallCycleType TypeForCycle(int fallsSoFar)
        {
            if (fallsSoFar <= 0) return FallCycleType.Injury;
            if (fallsSoFar == 1) return FallCycleType.Scandal;
            return FallCycleType.TorchPass;
        }

        void FallClock(Random rng)
        {
            if (_s.YoungLion.Active || _s.Excursion.Active) return;
            var f = _s.Fall;
            var p = _s.Player;
            if (f.DelayedDropActive && _s.Week >= f.DelayedDropWeek)
            {
                // A delayed drop never lands the same week the player just climbed to a new tier (the debut card and the
                // fall at once read as a bug): it waits one more week.
                if (p.WeekEnteredTier == _s.Week && p.Tier > 0) { f.DelayedDropWeek = _s.Week + 1; return; }
                f.DelayedDropActive = false;
                if (f.DelayedDropType == FallCycleType.Injury) Injure(Balance.FallFightThroughInjuryWeeks, Balance.InjuryStatPenalty, "The knee finally gives out");
                else Log("FALL", "The story breaks. " + p.Name + " is out of " + (PresetWrestlers.Promotion(_s.HomePromotionId)?.Name ?? "the promotion") + ".");
                // Max one tier drop per fall: if a release already knocked the player off the peak tier
                // while the drop was delayed, that release WAS this fall's drop.
                FallDrop("the drop you chose to delay", dropTier: p.Tier >= p.HighestTier);
                return;
            }
            if (f.Stage != FallStage.None || f.DelayedDropActive || _s.FinalRun.Active) return;
            bool atPeak = p.Tier >= Balance.FallMinTier && p.Tier == p.HighestTier;
            if (!atPeak) return;
            f.WeeksAtPeak++;
            if (_s.Week - f.LastFallWeek < Balance.FallMinSpacingWeeks) return;
            if (f.WeeksAtPeak < Balance.FallMinWeeksAtPeak) return;
            double diff = Balance.DifficultyFallChance[(int)_s.Difficulty];
            double chance = Balance.FallChancePerWeek * diff * (1 + p.Wear / 100.0 * Balance.FallWearChanceScale);
            int maxWeeks = (int)Math.Round(Balance.FallMaxWeeksAtPeak / diff);
            if (rng.NextDouble() < chance || f.WeeksAtPeak >= maxWeeks) Foreshadow(TypeForCycle(p.FallsThisWrestler));
        }

        void Foreshadow(FallCycleType type)
        {
            var f = _s.Fall;
            f.Stage = FallStage.Foreshadowed;
            f.PendingType = type;
            f.DueWeek = _s.Week + Balance.FallForeshadowWeeks;
            switch (type)
            {
                case FallCycleType.Injury: f.ForeshadowLine = "Your knee has been clicking on every bump. The trainer keeps looking at it a beat too long."; break;
                case FallCycleType.Scandal: f.ForeshadowLine = "Rumors are moving backstage. A reporter keeps calling your phone."; break;
                default: f.ForeshadowLine = "The young guys in the locker room call you \"sir\" now. You've noticed."; break;
            }
            Log("FALL_WARNING", f.ForeshadowLine + " (A decision is coming in " + Balance.FallForeshadowWeeks + " weeks.)");
            Missed("fall", f.ForeshadowLine);
        }

        void PresentFall()
        {
            var f = _s.Fall;
            var p = _s.Player;
            int t = p.Tier, down = Math.Max(0, t - 1);
            var fe = new FallEvent
            {
                Id = NextId("fall"), Type = f.PendingType, Cycle = p.FallsThisWrestler + 1, WeekPresented = _s.Week, FromTier = t,
                IsFirstFall = _s.FallCycleCount == 0, RequiresConfirmation = true,
                FramingLine = "This is where legends are made.",
            };
            if (fe.IsFirstFall)
                fe.FirstFallLine = "Every career falls. This one is the point, not a punishment: the climb back is faster, different, and yours. Nothing you've built is lost.";
            switch (f.PendingType)
            {
                case FallCycleType.Injury:
                    fe.Title = "THE KNEE";
                    fe.Prose = "It went on a routine bump. You heard it before you felt it. The doctor's face says the rest: you can't keep working like this at the top of the card.";
                    fe.Options.Add(Opt("Rest", "Lose " + Balance.FallRestWeeks + " weeks, keep stats. Drop to Tier " + down + "."));
                    fe.Options.Add(Opt("Surgery", "Out " + Balance.FallSurgeryWeeks + " weeks, wear fully healed, fewer injuries for " + Balance.FallSurgeryProtectWeeks + " weeks. Drop to Tier " + down + "."));
                    fe.Options.Add(Opt("Fight through it", "Stay at Tier " + t + " for now. +" + Balance.FallFightThroughWear + " wear; in " + Balance.FallFightThroughWeeks + " weeks the knee gives out (worse injury) and you drop anyway."));
                    fe.SafeOptionIndex = 0;
                    break;
                case FallCycleType.Scandal:
                    fe.Title = "THE HEADLINE";
                    fe.Prose = "A photo, a quote out of context, and a promoter who needs someone to blame. The office wants you gone from the top of the card by Monday.";
                    fe.Options.Add(Opt("Own it", "Drop to Tier " + down + ". -" + Balance.FallScandalConfidenceHit + " confidence, but fans respect it: +" + Balance.FallScandalPopularityBonus + " popularity there."));
                    fe.Options.Add(Opt("Lay low", "Suspended " + Balance.FallScandalSuspensionWeeks + " weeks, then drop to Tier " + down + "."));
                    fe.Options.Add(Opt("Deny everything", "Stay at Tier " + t + " for now, -" + Balance.FallScandalPrestigeHit + " prestige. The story breaks in " + Balance.FallScandalDenyWeeks + " weeks and you drop anyway."));
                    fe.SafeOptionIndex = 0;
                    break;
                default:
                    fe.Title = "THE TORCH";
                    fe.Prose = "There's a kid in the back who moves the way you used to. Everyone sees it. The question is whether you hand them the torch or make them take it.";
                    fe.Options.Add(Opt("Pass the torch", "Retire into the Hall of Fame. " + (_s.Protege.Active ? _s.Protege.Name : "A new rookie") + " carries your legacy: a little extra on every stat, a trait, a popularity head start."));
                    fe.Options.Add(Opt("Not yet", "Drop to Tier " + down + " as a stubborn veteran. Age and wear hit harder every time you refuse."));
                    fe.Options.Add(Opt("One last run", "Stay at Tier " + t + " for a " + Balance.FinalRunWeeks + "-week farewell run and a Final Match. Then decide."));
                    fe.SafeOptionIndex = 1;
                    break;
            }
            f.Stage = FallStage.Presented;
            f.Presented.Add(fe);
            Log("FALL_WARNING", fe.Title + ". Your choices: " + string.Join(" / ", OptionLabels(fe)));
        }

        static List<string> OptionLabels(FallEvent fe)
        {
            var l = new List<string>();
            foreach (var o in fe.Options) l.Add(o.Label);
            return l;
        }

        void ResolveFall(FallEvent fe, int idx)
        {
            var f = _s.Fall;
            var p = _s.Player;
            f.Stage = FallStage.None;
            f.LastFallWeek = _s.Week;
            f.WeeksAtPeak = 0;
            f.CycleHistory.Add(fe.Type);
            _s.FallCycleCount++;
            p.FallsThisWrestler++;
            p.Legacy += Balance.LegacyPerFall;
            AddNotable("fall:" + _s.FallCycleCount);
            Log("FALL_CHOICE", fe.Title + ": chose \"" + fe.Options[idx].Label + "\" | " + fe.Options[idx].ConsequencePreview);

            switch (fe.Type)
            {
                case FallCycleType.Injury:
                    if (idx == 0)
                    {
                        p.Wear = (int)Math.Round(p.Wear * Balance.FallRestWearKeep);
                        SetOut(Balance.FallRestWeeks, "Resting the knee");
                        FallDrop("THE KNEE: rest");
                    }
                    else if (idx == 1)
                    {
                        p.Wear = 0;
                        p.SurgeryProtectWeeks = Balance.FallSurgeryProtectWeeks;
                        SetOut(Balance.FallSurgeryWeeks, "Surgery and rehab");
                        FallDrop("THE KNEE: surgery");
                    }
                    else
                    {
                        p.Wear = Math.Min(Balance.WearMax, p.Wear + Balance.FallFightThroughWear);
                        Delay(FallCycleType.Injury, Balance.FallFightThroughWeeks);
                    }
                    break;
                case FallCycleType.Scandal:
                    if (idx == 0)
                    {
                        AddConfidence(-Balance.FallScandalConfidenceHit);
                        FallDrop("THE HEADLINE: owned it");
                        AddPopularity(Balance.FallScandalPopularityBonus);
                    }
                    else if (idx == 1)
                    {
                        SetOut(Balance.FallScandalSuspensionWeeks, "Suspended");
                        FallDrop("THE HEADLINE: laid low");
                    }
                    else
                    {
                        AddPrestige(-Balance.FallScandalPrestigeHit);
                        Delay(FallCycleType.Scandal, Balance.FallScandalDenyWeeks);
                    }
                    break;
                default:
                    if (idx == 0) RetireToMentor("passed the torch");
                    else if (idx == 1)
                    {
                        p.StubbornLevel++;
                        Log("FALL", "Stubborn veteran (level " + p.StubbornLevel + "): \"I'll leave when I'm ready.\"");
                        FallDrop("THE TORCH: not yet");
                    }
                    else BeginFinalRun();
                    break;
            }
        }

        void SetOut(int weeks, string why)
        {
            var p = _s.Player;
            p.Injury.WeeksRemaining = Math.Max(p.Injury.WeeksRemaining, weeks);
            p.Injury.Description = why;
            if (_s.Tournament.Active) _s.Tournament.Active = false;
        }

        void Delay(FallCycleType type, int weeks)
        {
            var f = _s.Fall;
            f.DelayedDropActive = true;
            f.DelayedDropType = type;
            f.DelayedDropWeek = _s.Week + weeks;
            Log("FALL", "Delayed: the drop arrives in week " + f.DelayedDropWeek);
        }

        /// <summary>Soft floor: max one tier drop; stats, name and legacy are kept.</summary>
        void FallDrop(string why, bool dropTier = true)
        {
            var p = _s.Player;
            _s.IsComebackClimb = true;
            _s.ComebackTargetTier = p.HighestTier;
            var slots = CareerSlots();
            Log("FALL", Flavor.Compose("career.fall", slots));
            _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = p.Tier, Kind = "player_fall", Headline = News.Compose("news.player_fall", slots) });
            if (dropTier && p.Tier > 0) ChangeTier(p.Tier - 1, why);
        }

        // ------------------------------------------------------------------ comeback: protégé, final run

        void DoTakeProtege(Random rng)
        {
            var t = PresetWrestlers.Generate(rng, 0);
            _s.Protege = new ProtegeState
            {
                Active = true, Name = PresetWrestlers.RookieName(rng), Archetype = t.Archetype, StartWeek = _s.Week, Hometown = t.Hometown,
                Power = Balance.ProtegeStatStart, Speed = Balance.ProtegeStatStart, Toughness = Balance.ProtegeStatStart, Charisma = Balance.ProtegeStatStart, Stamina = Balance.ProtegeStatStart,
            };
            if (!_s.Player.Has(Trait.Mentor)) _s.Player.Traits.Add(Trait.Mentor);
            Log("MENTOR", "Took " + _s.Protege.Name + " from " + _s.Protege.Hometown + " under your wing");
        }

        void GrowProtege(double perStat)
        {
            var pr = _s.Protege;
            double cap = Balance.ProtegeMaxStat;
            pr.Power = Math.Min(cap, pr.Power + perStat); pr.Speed = Math.Min(cap, pr.Speed + perStat); pr.Toughness = Math.Min(cap, pr.Toughness + perStat);
            pr.Charisma = Math.Min(cap, pr.Charisma + perStat); pr.Stamina = Math.Min(cap, pr.Stamina + perStat);
        }

        void BeginFinalRun()
        {
            _s.FinalRun.Active = true;
            _s.FinalRun.WeeksRemaining = Balance.FinalRunWeeks;
            _s.FinalRun.TimesStarted++;
            // The farewell is for its own matches: no cup to get through first.
            _s.Tournament = new TournamentState();
            _s.TournamentInvite = "";
            _s.Offers.RemoveAll(o => o.Booking == BookingKind.TournamentSlot);
            Log("FINAL_RUN", "The farewell run begins: " + Balance.FinalRunWeeks + " weeks, then the Final Match" + (_s.FinalRun.TimesStarted > 1 ? " (again)" : ""));
        }

        void AfterFinalMatch(bool won)
        {
            _s.FinalRun.Active = false;
            Log("FINAL_MATCH", (won ? "Won" : "Lost") + " the Final Match. The building is on its feet either way.");
            AddEvent(CareerEventKind.FinalMatchDecision, "After the Final Match", "The music hits. Do you leave the boots in the ring?",
                new[] { Opt("Hang up the boots", "Retire into the Hall of Fame; your protégé or a rookie carries your legacy."), Opt("Not done yet", "Keep wrestling. The farewell run can be started again later.") }, 1, "");
        }

        /// <summary>The question after the final match while it is still open, or null. The game asks it in the ring; if that was
        /// missed (the game was closed, a career played without pictures) the promoter still asks it in the office.</summary>
        public CareerEvent FinalMatchQuestion => _s.Events.Find(e => e.Kind == CareerEventKind.FinalMatchDecision);

        /// <summary>The answer given in the ring, on the night itself: it costs no week. 0 = the boots stay in the ring.</summary>
        public void AnswerFinalMatch(int option)
        {
            var e = FinalMatchQuestion;
            if (e != null) ApplyEventOption(e, Math.Max(0, Math.Min(e.Options.Count - 1, option)), false);
        }

        // ------------------------------------------------------------------ mentor / legacy mode

        /// <summary>A new person, not the old one again: another face and other colours (the player can change them).</summary>
        static void DealNewLook(WrestlerState rookie, WrestlerState old, Random rng)
        {
            var was = old.Look != null && old.Look.Custom ? old.Look : null;
            int oldPrimary = was != null ? was.Primary : ((old.LookVariant % 6) + 6) % 6;
            var look = new LookChoice { Custom = true, Skin = rng.Next(6), Hair = rng.Next(9), Head = rng.Next(5) };
            look.Primary = (oldPrimary + 1 + rng.Next(14)) % 15;
            look.Secondary = (look.Primary + 1 + rng.Next(14)) % 15;
            if (was != null && look.Head == was.Head) look.Head = (look.Head + 1) % 5;
            if (rookie.Archetype == Archetype.HighFlyer && look.Head == 0) look.Head = 4;
            if (rookie.Archetype == Archetype.Powerhouse && look.Head == 4) look.Head = 0;
            rookie.Look = look;
            rookie.LookVariant = rng.Next(6);
        }

        /// <summary>A new generation picks their look before their first match.</summary>
        public bool CanChangeLook => _s.Generation > 0 && _s.Player.Matches == 0;

        public void SetLook(LookChoice look)
        {
            if (look != null) _s.Player.Look = look.Copy();
        }

        /// <summary>Retire the wrestler (Hall of Fame + legend NPC) and start a new rookie with a LEGACY BONUS.</summary>
        void RetireToMentor(string why)
        {
            var old = _s.Player;
            if (_ctx != null) _ctx.Retired = true; // the new one starts next week, not on the night of the goodbye
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamFall, 3);
            VacatePlayerTitles("retired");
            var home = PresetWrestlers.Promotion(_s.HomePromotionId);
            var legend = new NpcWrestler
            {
                Id = "legend" + _s.Generation, Name = old.Name, Archetype = old.Archetype, Power = old.Power, Speed = old.Speed, Toughness = old.Toughness,
                Charisma = old.Charisma, Stamina = old.Stamina, Age = old.Age, Traits = new List<Trait>(old.Traits), Finisher = old.FinisherName, FinisherType = old.FinisherType,
                Signature = SignatureMoves.NameFor(new WrestlerSnapshot { Name = old.Name, Archetype = old.Archetype, FinisherName = old.FinisherName, SignatureName = old.SignatureName }),
                Hometown = old.Hometown, Dream = old.Dream, Fear = old.Fear, Taunt = old.Taunt, Chemistry = old.Chemistry, Tier = old.Tier,
                PromotionId = home != null ? home.Id : "backyard", Popularity = old.TierPopularity[old.Tier], IsLegend = true, Legacy = old.Legacy,
            };
            _s.World.Roster.Add(legend);
            var hof = new HallOfFameEntry
            {
                Name = old.Name, NpcId = legend.Id, Archetype = old.Archetype, Generation = _s.Generation, RetiredWeek = _s.Week, Age = old.Age, PeakTier = old.HighestTier,
                Legacy = old.Legacy, Matches = old.Matches, Wins = old.Wins, Titles = old.TitlesWon, BestStars = old.BestStars,
                NotableHistory = new List<string>(_s.NotableHistory), Traits = new List<Trait>(old.Traits),
                HasLook = true, Look = (old.Look ?? new LookChoice()).Copy(), LookVariant = old.LookVariant,
            };
            _s.HallOfFame.Add(hof);
            Log("RETIRE", old.Name + " " + why + ". Hall of Fame: " + old.Wins + "-" + old.Losses + ", " + old.TitlesWon + " titles, legacy " + old.Legacy + ".");

            // Legacy bonus: a trait, a few points on every stat, a small popularity head start (and the legend as a trainer).
            int bonus = Math.Min(Balance.LegacyStatBonusMax, (int)Math.Round(old.Legacy * Balance.LegacyStatBonusPerLegacy))
                + _s.SchoolLevel * Balance.SchoolRookieStats;
            Trait legacyTrait = Trait.ComebackKid;
            foreach (var t in old.Traits) if (t != Trait.OldLion && t != Trait.RingGeneral && t != Trait.Mentor) { legacyTrait = t; break; }
            var pr = _s.Protege;
            string name = pr.Active ? pr.Name : "";
            var arch = pr.Active ? pr.Archetype : old.Archetype;
            var rookie = MakeRookie(rng, name, arch, pr.Active ? pr.Hometown : old.Hometown, "live up to " + old.Name, "never stepping out of the shadow", "points to the rafters for " + old.Name, "", 0, new List<Trait> { legacyTrait });
            // Added on top, so the type keeps its highs and lows; always under the backyard cap, with room to train.
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
            {
                int taught = 0;
                if (pr.Active)
                {
                    double trained = st == StatType.Power ? pr.Power : st == StatType.Speed ? pr.Speed : st == StatType.Toughness ? pr.Toughness : st == StatType.Charisma ? pr.Charisma : pr.Stamina;
                    taught = Math.Max(0, Math.Min(Balance.ProtegeStatBonusMax, (int)((trained - Balance.RookieStatBase) / Balance.ProtegePerStatBonus)));
                }
                int most = Balance.ArchetypeCap(0, (int)arch, (int)st) - Balance.RookieRoomToTrain;
                rookie.SetStat(st, Math.Min(most, rookie.Stat(st) + bonus + taught));
            }
            rookie.TierPopularity[0] = Math.Min(Balance.LegacyPopularityHeadStartMax, (int)Math.Round(old.Legacy * Balance.LegacyPopularityPerLegacy));
            DealNewLook(rookie, old, rng);
            // The legend keeps theirs: the next one finds a finish of their own.
            if (rookie.FinisherName == old.FinisherName)
            {
                rookie.FinisherName = PresetWrestlers.OtherFinisher(old.FinisherName, rookie.FinisherType, rookie.Name);
                rookie.SignatureName = SignatureMoves.DefaultName(rookie.Name, arch, rookie.FinisherName);
            }
            rookie.Id = "player" + (_s.Generation + 1);
            rookie.WeekEnteredTier = _s.Week;
            _s.Generation++;
            _s.Player = rookie;

            _s.Contract = new Contract();
            _s.HomePromotionId = "backyard";
            _s.Offers.Clear();
            _s.Events.Clear();
            _s.Tournament = new TournamentState();
            _s.FinalRun = new FinalRunState { TimesStarted = 0 };
            _s.MarkedMan = new MarkedManState();
            _s.Dream = new DreamMatchState();
            _s.YoungLion = new YoungLionState();
            _s.Excursion = new ExcursionState();
            _s.Partner = new TagPartnerState();
            _s.Stable = new StableState();
            _s.Goal = new GoalState();
            _s.Protege = new ProtegeState();
            _s.Rivalries.Clear();
            _s.NotableHistory.Clear();
            _s.IsComebackClimb = false;
            _s.VeteranTraitOffered = 0;
            _s.Fall = new FallState { LastFallWeek = _s.Week };
            _s.CurrentTitleId = ""; _s.CurrentTagTitleId = ""; _s.FarewellTitleId = ""; _s.FarewellTagTitleId = ""; _s.LastChance = false;
            StartHeir();
            _s.OwnsEntrance = false; // the robe retires with the one who wore it

            // A new generation gets a new rival and somebody new behind them; Silas Crane is gone.
            var oldRival = _s.World.Npc(_s.Rival.NpcId);
            if (oldRival != null) oldRival.IsRival = false;
            var tmpl = PresetWrestlers.Generate(rng, 0);
            var rnpc = WorldState.FromTemplate(tmpl, 0, "backyard", false);
            rnpc.Id = "rival" + _s.Generation; rnpc.IsRival = true;
            _s.World.Roster.Add(rnpc);
            _s.Rival = new RivalState { NpcId = rnpc.Id, Name = rnpc.Name, ManagerName = PresetWrestlers.LaterManagerName, Tier = 0 };
            _s.Rival.TierHistory.Add(0);
            _s.ShowdownPlayed = false; _s.ShowdownWeeksReady = 0; _s.ShowdownResult = 0; // a new Rival gets their own Showdown

            Log("MENTOR", "Legacy mode: " + rookie.Name + " begins in the backyard (+" + bonus + " to every stat, trait " + legacyTrait + ", popularity head start " + rookie.TierPopularity[0] + "). "
                + old.Name + " is now a trainer. New rival: " + rnpc.Name + ".");
        }
    }
}
