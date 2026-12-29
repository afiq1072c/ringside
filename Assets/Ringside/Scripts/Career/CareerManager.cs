using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// The career loop. 100% pure C#. One week-tick per player action (Train, Rest, Rehab, Presence,
    /// Accept/Decline offer, Resolve event, Skip time, plus comeback-only Take protégé and the optional
    /// Final Run). Every action advances the week: WorldState.Tick, booked match, clocks, offers, events,
    /// fall cycle. Deterministic: per-week seeded RNG streams (same seed + same actions = same career).
    /// </summary>
    public sealed partial class CareerManager
    {
        readonly CareerSave _s;
        readonly CareerOptions _o;
        readonly MilestoneTracker _milestones;
        readonly List<MissedEvent> _missed = new List<MissedEvent>();
        bool _collectMissed;

        // Week in progress (interactive matches pause between BeginWeek and FinishWeek)
        PendingMatch _pending;
        WeekContext _ctx;
        WeekReport _report;

        /// <summary>Raised before every week-tick (SaveStore auto-backup hook).</summary>
        public event Action<CareerSave> BeforeWeekTick;
        /// <summary>Every career log line (Week N | Tier T | TYPE | Detail).</summary>
        public event Action<CareerLogEntry> OnLog;
        public event Action<MilestoneRecord> OnMilestone;

        public CareerSave Save => _s;
        public CareerOptions Options => _o;
        public WrestlerState Player => _s.Player;
        public WorldState World => _s.World;
        public int Week => _s.Week;
        public MilestoneTracker Milestones => _milestones;
        public PendingMatch PendingMatch => _pending;
        public IReadOnlyList<MissedEvent> MissedEvents => _missed;
        public void ClearMissedEvents() => _missed.Clear();

        sealed class WeekContext
        {
            public CareerAction Action;
            public int Week;
            public bool CanWrestle;
            public Offer Booking;
            public bool TierDebut;
            public bool BigShow;
            public string BigShowName = "";
            public bool RoadToTitle;
            public MatchRecord Match;
            public WorldTickOutput World;
            public bool FallResolvedThisWeek;
            public bool Retired;
        }

        // ------------------------------------------------------------------ construction

        CareerManager(CareerSave save, CareerOptions o)
        {
            _s = save;
            _o = o ?? new CareerOptions();
            _milestones = new MilestoneTracker(_s);
            _milestones.OnMilestone += m =>
            {
                Log("MILESTONE", MilestoneTracker.Label(m.Type) + ": " + m.Detail);
                OnMilestone?.Invoke(m);
            };
        }

        public static CareerManager NewCareer(CareerOptions o)
        {
            o = o ?? new CareerOptions();
            var s = new CareerSave
            {
                CareerId = "career-" + o.Seed.ToString("x8"),
                Seed = o.Seed,
                Difficulty = o.Difficulty,
                SimpleMode = o.SimpleMode,
                Framing = o.Framing,
            };
            var rng = CareerRng.For(o.Seed, 0, CareerRng.StreamSetup);
            s.World = WorldState.Create(rng, s.Rival, Balance.DifficultyVariance[(int)o.Difficulty]);
            s.Player = MakeRookie(rng, o.Name, o.Archetype, o.Hometown, o.Dream, o.Fear, o.Taunt, o.FinisherName, 0, null, o.StartingTrait);
            s.Player.LookVariant = o.LookVariant;
            if (o.Look != null) s.Player.Look = o.Look;
            s.Player.Nickname = (o.Nickname ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(o.SignatureName)) s.Player.SignatureName = o.SignatureName.Trim();
            s.HomePromotionId = "backyard";
            s.YoungLion.Active = o.YoungLion;
            s.Story.Version = 1;
            s.Story.Seen.Add((int)StoryChapter.Prologue); // played before the wrestler had a name
            s.World.PlayerName = s.Player.Name;
            foreach (var n in s.World.Roster) if (string.IsNullOrEmpty(n.TemplateId)) s.World.MakeNameUnique(n);
            var cm = new CareerManager(s, o);
            cm.QueueTierIntro(0);
            cm.Log("CAREER_START", s.Player.Name + " (" + s.Player.Archetype + ") from " + s.Player.Hometown + ".");
            if (o.YoungLion) cm.Log("DOJO", s.Player.Name + " starts as a Young Lion. Losses are expected; match quality is what counts.");
            cm.GenerateOffers(CareerRng.For(o.Seed, 0, CareerRng.StreamOffers));
            cm.StartSeason();
            return cm;
        }

        /// <summary>Resume a loaded save. Runtime hooks come from options (not saved).</summary>
        public static CareerManager Load(CareerSave save, CareerOptions runtime = null)
        {
            var o = runtime ?? new CareerOptions();
            o.Seed = save.Seed; o.Difficulty = save.Difficulty; o.SimpleMode = save.SimpleMode; o.Framing = save.Framing;
            FillMissingSignatures(save);
            BringUpToStory(save);
            // Older saves may hold "decisions" with one button; those are only news now.
            save.Events.RemoveAll(e => e.Kind == CareerEventKind.Flavor || e.Kind == CareerEventKind.PromoterDinner || e.Kind == CareerEventKind.PartnerBetrayal);
            return new CareerManager(save, o);
        }

        /// <summary>Saves from before named signatures: give the player and every NPC their archetype default (no RNG).</summary>
        public static void FillMissingSignatures(CareerSave save)
        {
            if (save == null) return;
            var p = save.Player;
            if (p != null) p.FinisherType = PresetWrestlers.TypeFor(p.FinisherName, p.FinisherType);
            if (save.World?.Roster != null)
                foreach (var n in save.World.Roster)
                    if (n != null) n.FinisherType = PresetWrestlers.TypeFor(n.Finisher, n.FinisherType);
            if (p != null && string.IsNullOrWhiteSpace(p.SignatureName)) p.SignatureName = SignatureMoves.DefaultName(p.Name, p.Archetype, p.FinisherName);
            if (save.World?.Roster == null) return;
            foreach (var n in save.World.Roster)
                if (n != null && string.IsNullOrWhiteSpace(n.Signature)) n.Signature = SignatureMoves.DefaultName(n.Name, n.Archetype, n.Finisher);
        }

        internal static WrestlerState MakeRookie(Random rng, string name, Archetype arch, string hometown, string dream, string fear, string taunt, string finisher, int statFloor, List<Trait> legacyTraits, Trait startingTrait = Trait.None)
        {
            var finishType = arch == Archetype.Technician ? FinishType.Submission : FinishType.Pinfall;
            var listed = PresetWrestlers.FinishersFor(finishType);
            var p = new WrestlerState
            {
                Name = string.IsNullOrEmpty(name) ? PresetWrestlers.RookieName(rng) : name,
                Archetype = arch,
                Hometown = hometown ?? "", Dream = dream ?? "", Fear = fear ?? "", Taunt = taunt ?? "",
                FinisherName = string.IsNullOrEmpty(finisher) ? listed[rng.Next(listed.Length)] : finisher,
            };
            int b = Balance.RookieStatBase, bias = Balance.RookieArchetypeBias;
            p.Power = p.Speed = p.Toughness = p.Charisma = p.Stamina = b;
            switch (arch)
            {
                case Archetype.Powerhouse: p.Power += bias; p.Toughness += bias / 2; p.Speed -= bias / 2; break;
                case Archetype.Technician: p.Stamina += bias; p.Toughness += bias / 2; p.Charisma -= bias / 2; break;
                case Archetype.HighFlyer: p.Speed += bias; p.Charisma += bias / 2; p.Power -= bias / 2; break;
                default: p.Charisma += bias; p.Speed += bias / 2; p.Toughness -= bias / 2; break;
            }
            p.Traits.Add(StartingTraits.Resolve(arch, startingTrait));
            if (statFloor > 0)
                foreach (StatType st in Enum.GetValues(typeof(StatType)))
                    if (p.Stat(st) < statFloor) p.SetStat(st, statFloor);
            if (legacyTraits != null)
                foreach (var t in legacyTraits) if (!p.Traits.Contains(t)) p.Traits.Add(t);
            p.FinisherType = PresetWrestlers.TypeFor(p.FinisherName, finishType);
            p.SignatureName = SignatureMoves.DefaultName(p.Name, arch, p.FinisherName); // no RNG: the career streams stay as they were
            return p;
        }

        // ------------------------------------------------------------------ public state queries

        public FallEvent PendingFall => _s.Fall.Stage == FallStage.Presented && _s.Fall.Presented.Count > 0 ? _s.Fall.Presented[_s.Fall.Presented.Count - 1] : null;
        /// <summary>Telegraph text shown before the fall event arrives ("" when none).</summary>
        public string FallForeshadow => _s.Fall.Stage == FallStage.Foreshadowed ? _s.Fall.ForeshadowLine : "";
        public IReadOnlyList<Offer> Offers => _s.Offers;
        public IReadOnlyList<CareerEvent> Events => _s.Events;
        public bool IsInjured => _s.Player.Injury.WeeksRemaining > 0;

        /// <summary>Rehab is for the hurt. Offered to everybody it was simply a better rest, for free.</summary>
        public bool NeedsRehab => IsInjured || _s.Player.Injury.StatPenalty > 0;
        /// <summary>Comeback-is-a-different-game content is unlocked (second climb onward).</summary>
        public bool ComebackUnlocked => _s.Player.FallsThisWrestler >= 1;
        public bool VeteransResolve => _s.IsComebackClimb;
        public RivalState Rival => _s.Rival;

        /// <summary>
        /// The player's look for a replay of this match: as recorded, or (older saves) the current wrestler's when it
        /// is the same person. False: nothing is known, so the name decides like any other wrestler.
        /// </summary>
        public bool TryReplayLook(MatchRecord rec, out LookChoice look, out int variant)
        {
            bool recorded = rec != null && rec.HasPlayerLook;
            bool same = rec != null && rec.PlayerName == _s.Player.Name;
            look = recorded ? rec.PlayerLook : same ? _s.Player.Look : null;
            variant = recorded ? rec.PlayerLookVariant : same ? _s.Player.LookVariant : 0;
            return recorded || same;
        }

        public RivalryRecord Rivalry(string opponentId)
        {
            foreach (var r in _s.Rivalries) if (r.OpponentId == opponentId) return r;
            return null;
        }

        public TierProgress GetTierProgress()
        {
            var p = _s.Player;
            int t = p.Tier;
            var tp = new TierProgress { CurrentTier = t, NextTier = Math.Min(Balance.MaxTier, t + 1), Popularity = p.TierPopularity[t], Prestige = p.Prestige, VeteransResolve = _s.IsComebackClimb, GainMultiplier = GainMultiplier() };
            if (t >= Balance.MaxTier) { tp.AtTop = true; tp.Fraction = 1; return tp; }
            tp.BeenThere = p.BeenThere[t + 1];
            tp.PopularityRequiredFirstClimb = Balance.AdvancePopularity[t];
            tp.PopularityRequired = PopularityRequired(t);
            tp.PrestigeRequired = Balance.AdvancePrestige[t + 1];
            tp.NeedsHonor = t + 1 == Balance.MaxTier && Balance.Tier3NeedsTier2Honor;
            tp.HasHonor = HasTier2Honor();
            double f = Math.Min((double)tp.Popularity / tp.PopularityRequired, tp.PrestigeRequired <= 0 ? 1 : tp.Prestige / tp.PrestigeRequired);
            if (tp.NeedsHonor && !tp.HasHonor) f = Math.Min(f, Balance.ProgressCapWithoutHonor);
            tp.Fraction = Math.Max(0, Math.Min(1, f));
            tp.Qualified = tp.Popularity >= tp.PopularityRequired && tp.Prestige >= tp.PrestigeRequired && (!tp.NeedsHonor || tp.HasHonor);
            return tp;
        }

        int PopularityRequired(int tier)
        {
            int req = Balance.AdvancePopularity[tier];
            if (tier < Balance.MaxTier && _s.Player.BeenThere[tier + 1]) req = (int)Math.Round(req * Balance.BeenThereRequirementMultiplier);
            return req;
        }

        bool HasTier2Honor()
        {
            foreach (var f in _s.NotableHistory)
                if (f.StartsWith("champion:T2:") || f.StartsWith("tournament:T2:")) return true;
            return false;
        }

        /// <summary>Been There: +50% gains while re-climbing a tier already reached (scaled by difficulty).</summary>
        double GainMultiplier()
        {
            var p = _s.Player;
            double diff = Balance.DifficultyGain[(int)_s.Difficulty];
            if (p.Tier < Balance.MaxTier && p.BeenThere[p.Tier + 1])
                return diff * (1 + (Balance.BeenThereGainMultiplier - 1) * Balance.DifficultyComebackBonus[(int)_s.Difficulty]);
            return diff;
        }

        // ------------------------------------------------------------------ available actions

        /// <summary>Everything the player can do this week. Never empty (safety net: indie booking, training, rest, flavor).</summary>
        public List<CareerAction> GetAvailableActions()
        {
            var l = new List<CareerAction>();
            if (_pending != null) return l; // the UI must finish the match first (CompleteMatch)
            var fall = PendingFall;
            if (fall != null)
            {
                for (int i = 0; i < fall.Options.Count; i++)
                    l.Add(new CareerAction { Type = CareerActionType.ResolveEvent, EventId = fall.Id, OptionIndex = i, Label = fall.Options[i].Label, Description = fall.Options[i].ConsequencePreview });
                return l;
            }
            var p = _s.Player;
            foreach (var o in _s.Offers)
            {
                if (o.Kind == OfferKind.Contract || !IsInjured)
                    l.Add(new CareerAction { Type = CareerActionType.AcceptOffer, OfferId = o.Id, Label = "Accept: " + o.Headline, Description = o.Kind == OfferKind.Booking ? o.Description + " " + ChosenBookingNote : o.Description });
            }
            if (!IsInjured)
                foreach (StatType st in Enum.GetValues(typeof(StatType)))
                    l.Add(new CareerAction { Type = CareerActionType.Train, Stat = st, Label = "Train " + st, Description = p.Stat(st) + " (cap " + TrainCap(_s, st) + ")" });
            l.Add(new CareerAction { Type = CareerActionType.Rest, Label = "Rest", Description = "Recover wear and some confidence, no match this week." });
            if (NeedsRehab) l.Add(new CareerAction { Type = CareerActionType.Rehab, Label = "Rehab", Description = "Heal injuries faster, clears injury stat penalty." });
            l.Add(new CareerAction { Type = CareerActionType.Presence, Label = "Presence", Description = "Promo work: a little Charisma and popularity." });
            foreach (var e in _s.Events)
                for (int i = 0; i < e.Options.Count; i++)
                    l.Add(new CareerAction { Type = CareerActionType.ResolveEvent, EventId = e.Id, OptionIndex = i, Label = e.Title + ": " + e.Options[i].Label, Description = e.Options[i].ConsequencePreview });
            foreach (var o in _s.Offers)
                l.Add(new CareerAction { Type = CareerActionType.DeclineOffer, OfferId = o.Id, Label = "Decline: " + o.Headline });
            l.Add(new CareerAction { Type = CareerActionType.SkipTime, Weeks = Balance.SkipTimeDefaultWeeks, Label = "Skip " + Balance.SkipTimeDefaultWeeks + " weeks", Description = "Time off. No matches; the world keeps turning." });
            if (CanTakeProtege()) l.Add(new CareerAction { Type = CareerActionType.TakeProtege, Label = "Take a protégé", Description = "Mentor a young wrestler. They grow every week you train." });
            if (CanStartFinalRun()) l.Add(new CareerAction { Type = CareerActionType.StartFinalRun, Label = "Start the farewell run", Description = "A farewell tour and a final match. You decide what comes after." });
            return l;
        }

        bool CanTakeProtege() => ComebackUnlocked && !_s.Protege.Active && !IsInjured;

        bool CanStartFinalRun() => CanStartFinalRun(_s);

        internal static bool CanStartFinalRun(CareerSave s) =>
            !s.FinalRun.Active && (s.Player.Age >= Balance.FinalRunMinAge || s.Player.Legacy >= Balance.FinalRunMinLegacy || s.Player.FallsThisWrestler >= 1);

        // ------------------------------------------------------------------ action conveniences

        public WeekReport Train(StatType s) => Perform(CareerAction.Train(s));
        public WeekReport Rest() => Perform(CareerAction.Rest());
        public WeekReport Rehab() => Perform(CareerAction.Rehab());
        public WeekReport Presence() => Perform(CareerAction.Presence());
        public WeekReport AcceptOffer(string id) => Perform(CareerAction.Accept(id));
        public WeekReport DeclineOffer(string id) => Perform(CareerAction.Decline(id));
        public WeekReport ResolveEvent(string id, int option) => Perform(CareerAction.Resolve(id, option));
        public WeekReport SkipTime(int weeks) => Perform(CareerAction.Skip(weeks));
        public WeekReport TakeProtege() => Perform(CareerAction.TakeProtege());
        public WeekReport StartFinalRun() => Perform(CareerAction.StartFinalRun());

        /// <summary>Tier intro card waiting to be shown (debut at a new tier, shown once).</summary>
        public TierIntroCard PendingTierIntro { get; private set; }
        public void AcknowledgeTierIntro() => PendingTierIntro = null;

        void QueueTierIntro(int tier)
        {
            if (_s.TierIntroShown[tier]) return;
            _s.TierIntroShown[tier] = true;
            var pd = PresetWrestlers.Promotion(_s.HomePromotionId) ?? PresetWrestlers.PromotionsAt(tier)[0];
            var title = _s.World.TopTitle(pd.Id);
            PendingTierIntro = new TierIntroCard
            {
                Tier = tier, PromotionName = pd.Name, Vibe = VibeOf(pd), WhyItMatters = pd.WhyItMatters,
                Champion = title != null ? (title.Vacant ? "Vacant" : title.ChampionName) : "",
            };
            Log("TIER_INTRO", pd.Name + ": " + VibeOf(pd));
        }

        // ------------------------------------------------------------------ the week loop

        /// <summary>Do one action. Advances the week (SkipTime advances several).</summary>
        public WeekReport Perform(CareerAction a)
        {
            if (_pending != null) throw new InvalidOperationException("A match is pending: call CompleteMatch first.");
            if (a == null) throw new ArgumentNullException(nameof(a));
            ValidateAction(a);

            if (a.Type == CareerActionType.SkipTime)
            {
                int n = Math.Max(1, Math.Min(Balance.SkipTimeMaxWeeks, a.Weeks <= 0 ? Balance.SkipTimeDefaultWeeks : a.Weeks));
                bool prev = _collectMissed; _collectMissed = true;
                WeekReport last = null;
                for (int i = 0; i < n; i++)
                {
                    if (PendingFall != null) break; // the fall is a choice: stop skipping
                    last = RunWeek(new CareerAction { Type = CareerActionType.SkipTime, Weeks = 1, Label = "Skip" });
                }
                _collectMissed = prev;
                return last ?? new WeekReport { Week = _s.Week, Action = a };
            }
            return RunWeek(a);
        }

        void ValidateAction(CareerAction a)
        {
            var fall = PendingFall;
            if (fall != null && !(a.Type == CareerActionType.ResolveEvent && a.EventId == fall.Id))
                throw new InvalidOperationException("A fall event is waiting: resolve it first (it is this week's action).");
            switch (a.Type)
            {
                case CareerActionType.AcceptOffer:
                case CareerActionType.DeclineOffer:
                    var o = FindOffer(a.OfferId);
                    if (o == null) throw new ArgumentException("No such offer: " + a.OfferId);
                    if (a.Type == CareerActionType.AcceptOffer && o.Kind == OfferKind.Booking && IsInjured) throw new InvalidOperationException("Injured: can't take a booking.");
                    break;
                case CareerActionType.ResolveEvent:
                    if (fall != null)
                    {
                        if (a.OptionIndex < 0 || a.OptionIndex >= fall.Options.Count) throw new ArgumentOutOfRangeException(nameof(a.OptionIndex));
                    }
                    else
                    {
                        var e = FindEvent(a.EventId);
                        if (e == null) throw new ArgumentException("No such event: " + a.EventId);
                        if (a.OptionIndex < 0 || a.OptionIndex >= e.Options.Count) throw new ArgumentOutOfRangeException(nameof(a.OptionIndex));
                    }
                    break;
                case CareerActionType.Train:
                    if (IsInjured) throw new InvalidOperationException("Injured: rest or rehab.");
                    break;
                case CareerActionType.TakeProtege:
                    if (!CanTakeProtege()) throw new InvalidOperationException("No protégé opportunity right now.");
                    break;
                case CareerActionType.StartFinalRun:
                    if (!CanStartFinalRun()) throw new InvalidOperationException("The final run isn't available.");
                    break;
            }
        }

        WeekReport RunWeek(CareerAction a)
        {
            BeforeWeekTick?.Invoke(_s);
            _report = new WeekReport { Week = _s.Week, Action = a };
            _ctx = new WeekContext { Action = a, Week = _s.Week };
            var arng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamAction);

            // A promo lands after the card is made: what it does to the crowd never changes tonight's match, so the
            // card shown before the week (CardThisWeek) holds.
            bool promo = a.Type == CareerActionType.Presence;
            if (!promo) ApplyAction(a, arng);
            _ctx.CanWrestle = CanWrestleThisWeek(a);

            // World ticks on the same clock as the player.
            var wrng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamWorld);
            SendRivalHome(); // saves from before he did
            _s.World.RivalWaits = RivalHeldBack();
            using (new TextSeed(this, _s.Week))
            {
                _ctx.World = _s.World.Tick(wrng, _s.Week, WorldInput(), _s.Rival, News);
            }
            HandleWorldOutput(_ctx.World);

            var pm = PlanMatch();
            if (promo) ApplyAction(a, arng);
            if (pm != null)
            {
                pm.IsQuick = _quick;
                if (_o.InteractiveMatches && !_s.SimpleMode)
                {
                    _pending = pm;
                    _report.AwaitingMatch = true;
                    return _report;
                }
                ResolveMatch(pm, RunSim(pm.Config));
            }
            return FinishWeek();
        }

        /// <summary>The UI played <see cref="PendingMatch"/> (same config + seed); hand the result back to finish the week.</summary>
        public WeekReport CompleteMatch(MatchResult result)
        {
            if (_pending == null) throw new InvalidOperationException("No pending match.");
            var pm = _pending;
            _pending = null;
            ResolveMatch(pm, result ?? RunSim(pm.Config));
            return FinishWeek();
        }

        /// <summary>Headless resolution of the pending match (skip to result).</summary>
        public WeekReport SimulatePendingMatch() => CompleteMatch(null);

        MatchResult RunSim(MatchConfig cfg) => _o.SimOverride != null ? _o.SimOverride(cfg) : new MatchSimulator(cfg).RunToEnd();

        bool CanWrestleThisWeek(CareerAction a)
        {
            if (IsInjured || _ctx.Retired) return false;
            switch (a.Type)
            {
                case CareerActionType.Rest:
                case CareerActionType.Rehab:
                case CareerActionType.SkipTime:
                    return false;
                case CareerActionType.ResolveEvent:
                    return !_ctx.FallResolvedThisWeek;
                default:
                    return true;
            }
        }

        WorldTickInput WorldInput()
        {
            var p = _s.Player;
            return new WorldTickInput
            {
                PlayerTier = p.Tier, PlayerName = p.Name, PlayerHometown = p.Hometown, HomePromotionId = _s.HomePromotionId,
                PlayerInTournament = _s.Tournament.Active,
                PlayerQualifiesForTournament = p.TierPopularity[p.Tier] >= Balance.ContenderPopularity[p.Tier],
                PlayerIsContender = IsContender(),
            };
        }

        bool IsContender()
        {
            var p = _s.Player;
            return p.TierPopularity[p.Tier] >= Balance.ContenderPopularity[p.Tier] && ProvenForBelt && string.IsNullOrEmpty(_s.CurrentTitleId);
        }

        /// <summary>A newcomer earns a winning record before anyone talks about the belt.</summary>
        bool ProvenForBelt => _s.Player.Tier > 0 || (_s.Player.Matches >= Balance.ProvenMatches && _s.Player.Wins + 1 >= _s.Player.Losses);

        WeekReport FinishWeek()
        {
            int week = _s.Week;
            var rng = CareerRng.For(_s.Seed, week, CareerRng.StreamEvents);
            WeeklyClocks(rng);
            YoungLionClock();
            ExcursionClock();
            ContractTick();
            ExpireOffers();
            GenerateOffers(CareerRng.For(_s.Seed, week, CareerRng.StreamOffers));
            GenerateEvents(rng);
            StableWeek();
            GoalWeek();
            SchoolWeek();
            TurnoverWeek();
            // A crowd that could not love you more is noticed upstairs: the wait for the call does not drag.
            if (_s.Player.Tier < Balance.MaxTier && _s.Player.TierPopularity[_s.Player.Tier] >= Balance.MaxedPopularity) AddPrestige(Balance.MaxedPrestigePerWeek);
            FormWeek();
            SeasonWeek();
            FallClock(CareerRng.For(_s.Seed, week, CareerRng.StreamFall));
            if (PendingFall == null) SafetyNet(CareerRng.For(_s.Seed, week, CareerRng.StreamOffers));

            _s.Week++;
            _s.World.Week = _s.Week;
            StartOfWeek();
            var r = _report;
            r.Match = _ctx.Match;
            _ctx = null; _report = null;
            return r;
        }

        /// <summary>Things that happen at the START of the new week (fall events are presented here: telegraphed, then a choice).</summary>
        void StartOfWeek()
        {
            if (_s.Fall.Stage == FallStage.Foreshadowed && _s.Week >= _s.Fall.DueWeek) PresentFall();
            FeudWeek();
        }

        // ------------------------------------------------------------------ quick week / simple mode

        /// <summary>
        /// Auto-resolve one week: answer pending events with their safe option, rehab/rest if hurt or worn,
        /// accept the best offer, otherwise train the weakest stat. Simple mode = this every week.
        /// </summary>
        public WeekReport QuickWeek()
        {
            if (_pending != null) { return SimulatePendingMatch(); }
            bool prev = _collectMissed; _collectMissed = true;
            try
            {
                var fall = PendingFall;
                if (fall != null)
                {
                    int opt = _o.FallPolicy != null ? _o.FallPolicy(fall) : fall.SafeOptionIndex;
                    opt = Math.Max(0, Math.Min(fall.Options.Count - 1, opt));
                    return Perform(CareerAction.Resolve(fall.Id, opt));
                }
                // Non-fall events: resolve inline (free) with the safe option.
                // The excursion choices are the player's own: a quick week leaves them waiting (tests and harnesses
                // with an EventPolicy still answer them).
                while (true)
                {
                    var e = _s.Events.Find(x => _o.EventPolicy != null || !IsPersonalChoice(x.Kind));
                    if (e == null) break;
                    int opt = _o.EventPolicy != null ? _o.EventPolicy(e) : e.SafeOptionIndex;
                    ApplyEventOption(e, Math.Max(0, Math.Min(e.Options.Count - 1, opt)), true);
                }
                QuickSpend();
                _quick = true;
                return Perform(ChooseQuickAction());
            }
            finally { _collectMissed = prev; _quick = false; }
        }

        static bool IsPersonalChoice(CareerEventKind k) => k == CareerEventKind.ExcursionOffer || k == CareerEventKind.ExcursionReturn || k == CareerEventKind.YearGoal
            || k == CareerEventKind.FeudOpening || k == CareerEventKind.FeudStakes || k == CareerEventKind.FeudLesson || k == CareerEventKind.FeudAftermath;

        CareerAction ChooseQuickAction()
        {
            var p = _s.Player;
            // A new deal from your own company is not left to lapse while you rest.
            var lapsing = _s.Offers.Find(o => o.IsReSign && o.ExpiresWeek <= _s.Week + 1 && OfferScore(o) > 0);
            if (lapsing != null) return CareerAction.Accept(lapsing.Id);
            if (NeedsRehab) return CareerAction.Rehab();
            if (p.Wear >= Balance.QuickWeekRestWear) return CareerAction.Rest();
            var best = BestOffer();
            if (best != null) return CareerAction.Accept(best.Id);
            if (_s.Player.FallsThisWrestler >= 1 && CanTakeProtege()) return CareerAction.TakeProtege();
            StatType weakest = StatType.Power; int lo = int.MaxValue;
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
                if (p.Stat(st) < TrainCap(_s, st) && p.Stat(st) < lo) { lo = p.Stat(st); weakest = st; }
            if (lo == int.MaxValue) return CareerAction.Presence();
            return CareerAction.Train(weakest);
        }

        Offer BestOffer()
        {
            Offer best = null; int bestScore = 0;
            foreach (var o in _s.Offers)
            {
                int score = OfferScore(o);
                if (score > bestScore) { best = o; bestScore = score; }
            }
            return best;
        }

        int OfferScore(Offer o)
        {
            var p = _s.Player;
            if (o.Kind == OfferKind.Contract)
            {
                if (o.IsReSign) return o.PromotionId == _s.Contract.PromotionId ? 90 : 0;
                if (o.Tier > p.Tier) return 100 + o.Tier;
                if (o.Tier == p.Tier && !_s.Contract.Active && p.Tier > 0) return 80;
                return 0;
            }
            switch (o.Booking)
            {
                case BookingKind.Grudge: return 70;
                case BookingKind.TitleShot: return o.Earned ? 85 : 65;
                case BookingKind.ProveItTitleShot: return 64;
                case BookingKind.TagTitleShot: return 60;
                case BookingKind.TournamentSlot: return 55;
                case BookingKind.OldRivalRematch: return 50;
                case BookingKind.LegendReturns: return 45;
                case BookingKind.DreamMatch: return 62;
                case BookingKind.IndieSpot: return 0; // the safety net is there when needed; quick-week prefers training
            }
            return 0;
        }

        // ------------------------------------------------------------------ actions

        void ApplyAction(CareerAction a, Random rng)
        {
            var p = _s.Player;
            switch (a.Type)
            {
                case CareerActionType.Train: DoTrain(a.Stat); break;
                case CareerActionType.Rest:
                    p.Wear = Math.Max(0, p.Wear - Balance.RestWearRecovery - (_s.OwnsIceBath ? Balance.IceBathRestBonus : 0));
                    p.Confidence = Math.Min(Balance.ConfidenceMax, p.Confidence + Balance.RestConfidenceGain);
                    Log("REST", "Time off. Body wear is down to " + p.Wear + ".");
                    break;
                case CareerActionType.SkipTime:
                    p.Wear = Math.Max(0, p.Wear - Balance.RestWearRecovery);
                    break;
                case CareerActionType.Rehab:
                    p.Wear = Math.Max(0, p.Wear - Balance.RehabWearRecovery);
                    if (p.Injury.WeeksRemaining > 0) p.Injury.WeeksRemaining = Math.Max(0, p.Injury.WeeksRemaining - Balance.RehabInjuryWeeksReduction);
                    if (p.Injury.StatPenalty > 0) { p.Injury.StatPenalty = 0; Log("REHAB", "Injury penalty cleared"); }
                    break;
                case CareerActionType.Presence: DoPresence(rng); break;
                case CareerActionType.AcceptOffer: DoAccept(FindOffer(a.OfferId)); break;
                case CareerActionType.DeclineOffer:
                    var o = FindOffer(a.OfferId);
                    _s.Offers.Remove(o);
                    p.Wear = Math.Max(0, p.Wear - Balance.DeclineWearRecovery);
                    Log("OFFER_DECLINED", o.Headline);
                    if (o.IsReSign) Release("walked away from " + o.PromotionName);
                    break;
                case CareerActionType.ResolveEvent:
                    var fall = PendingFall;
                    if (fall != null && fall.Id == a.EventId) { _ctx.FallResolvedThisWeek = true; ResolveFall(fall, a.OptionIndex); }
                    else ApplyEventOption(FindEvent(a.EventId), a.OptionIndex, false);
                    break;
                case CareerActionType.TakeProtege: DoTakeProtege(rng); break;
                case CareerActionType.StartFinalRun: BeginFinalRun(); break;
            }
        }

        void DoTrain(StatType st)
        {
            var p = _s.Player;
            int cap = TrainCap(_s, st);
            int cur = p.Stat(st);
            int cost = Balance.TrainCost[p.Tier];
            int gain = TrainBase(_s);
            if (p.Money < cost) gain -= Balance.TrainBrokeGainPenalty; else p.Money -= cost;
            // Diminishing returns toward the tier cap.
            if (cur >= cap) gain = 0;
            else gain = Math.Max(Balance.TrainMinGain, (int)Math.Round(gain * Math.Min(1.0, (cap - cur) / Balance.TrainDiminishGap)));
            gain = Math.Min(gain, Math.Max(0, cap - cur));
            p.SetStat(st, cur + gain);
            p.Wear = Math.Min(Balance.WearMax, p.Wear + Balance.TrainWear);
            _s.LastTrainedWeek = _s.Week;
            if (_s.Protege.Active) GrowProtege(Balance.ProtegeTrainBonus);
        }

        void DoPresence(Random rng)
        {
            var p = _s.Player;
            p.Charisma = Math.Min(Math.Max(p.Charisma, Balance.ArchetypeCap(p.Tier, (int)p.Archetype, (int)StatType.Charisma)), p.Charisma + Balance.PresenceCharismaGain);
            int heard = Balance.PresencePopularityGain + rng.Next(Balance.PresencePopularityRng + 1);
            if (_s.Week - _s.LastPromoWeek < Balance.PromoFreshWeeks) heard = (int)Math.Round(heard * Balance.PromoStaleShare);
            _s.LastPromoWeek = _s.Week;
            AddPopularity(heard);
            // Promo callout: heat on the hottest rivalry.
            RivalryRecord hot = null;
            foreach (var r in _s.Rivalries) if (!r.GrudgeAvailable && r.Meter > 0 && r.Meter < Balance.RivalryMax && (hot == null || r.Meter > hot.Meter)) hot = r;
            if (hot != null)
            {
                AddRivalry(hot, Balance.PromoCalloutRivalry);
                // Training weeks cut promos every time; it is only worth telling now and then, or when the heat boils over.
                string said = "You called out " + hot.OpponentName + " on the mic";
                if (hot.Meter >= Balance.RivalryMax || !_s.History.Exists(e => e.Week > _s.Week - Balance.CalloutLogWeeks && e.Type == "RIVALRY" && e.Detail.StartsWith(said, StringComparison.Ordinal)))
                    Log("RIVALRY", said + ". Rivalry heat: " + hot.Meter + " of " + Balance.RivalryMax + ".");
            }
        }

        // ------------------------------------------------------------------ helpers

        internal Offer FindOffer(string id)
        {
            foreach (var o in _s.Offers) if (o.Id == id) return o;
            return null;
        }

        internal CareerEvent FindEvent(string id)
        {
            foreach (var e in _s.Events) if (e.Id == id) return e;
            return null;
        }

        string NextId(string prefix) => prefix + (_s.NextId++);

        void AddPopularity(double amount)
        {
            var p = _s.Player;
            int t = p.Tier;
            int v = (int)Math.Round(p.TierPopularity[t] + amount);
            p.TierPopularity[t] = Math.Max(Balance.PopularityFloor, Math.Min(Balance.PopularityMax, v));
        }

        void AddPrestige(double amount)
        {
            _s.Player.Prestige = Math.Max(Balance.PrestigeFloor, _s.Player.Prestige + amount);
        }

        void AddConfidence(int amount)
        {
            var p = _s.Player;
            p.Confidence = Math.Max(Balance.ConfidenceFloor, Math.Min(Balance.ConfidenceMax, p.Confidence + amount));
        }

        void AddNotable(string flag)
        {
            if (!_s.NotableHistory.Contains(flag)) _s.NotableHistory.Add(flag);
        }

        internal void Log(string type, string detail)
        {
            var e = new CareerLogEntry { Week = _s.Week, Tier = _s.Player.Tier, Type = type, Detail = detail };
            _s.History.Add(e);
            NoteBigNight(type, detail);
            _report?.Log.Add(e);
            OnLog?.Invoke(e);
        }

        void Missed(string kind, string text)
        {
            if (!_collectMissed) return;
            _missed.Add(new MissedEvent { Week = _s.Week, Kind = kind, Text = text });
            while (_missed.Count > Balance.MaxMissedEvents) _missed.RemoveAt(0);
        }

        // Text generation: composers re-seeded per week so loaded saves read the same.
        NewsBank _news; FlavorBank _flavor; int _textWeek = -1;
        NewsBank News { get { EnsureText(_s.Week); return _news; } }
        FlavorBank Flavor { get { EnsureText(_s.Week); return _flavor; } }

        void EnsureText(int week)
        {
            if (_textWeek == week && _news != null) return;
            _textWeek = week;
            _news = new NewsBank(CareerRng.Hash(_s.Seed, week, CareerRng.StreamText, 1));
            _flavor = new FlavorBank(CareerRng.Hash(_s.Seed, week, CareerRng.StreamText, 2));
            if (_s.RecentText == null) _s.RecentText = new List<string>(); // saves from before the history
            _news.Composer.History = _flavor.Composer.History = _s.RecentText;
        }

        readonly struct TextSeed : IDisposable
        {
            public TextSeed(CareerManager m, int week) { m.EnsureText(week); }
            public void Dispose() { }
        }

        /// <summary>Slots for news/commentary/flavor: narrative traits + world-remembers-you lines.</summary>
        public Dictionary<string, string> CareerSlots()
        {
            var p = _s.Player;
            var d = new Dictionary<string, string>
            {
                ["name"] = p.Name, ["player"] = p.Name, ["hometown"] = p.Hometown, ["dream"] = p.Dream, ["fear"] = p.Fear, ["taunt"] = p.Taunt,
                ["manager"] = CraneIsGone ? PresetWrestlers.LaterManagerName : _s.Rival.ManagerName, ["rival"] = _s.Rival.Name,
                ["formerChampionLine"] = FormerChampionLine(), ["returningLine"] = ReturningLine(),
            };
            var pd = PresetWrestlers.Promotion(_s.HomePromotionId);
            d["promoter"] = pd != null ? PromoterOf(pd) : "The promoter";
            d["promotion"] = pd != null ? pd.Name : "";
            return d;
        }

        /// <summary>{formerChampionLine}: only once the world has something to remember (second climb / title history).</summary>
        public string FormerChampionLine()
        {
            if (!ComebackUnlocked) return "";
            foreach (var f in _s.NotableHistory)
                if (f.StartsWith("champion:"))
                {
                    var parts = f.Split(':');
                    var td = PresetWrestlers.Title(parts[2], out _);
                    if (td != null) return Flavor.Compose("career.former_champion", new Dictionary<string, string> { ["title"] = td.Name });
                }
            return "";
        }

        /// <summary>{returningLine}: only on a comeback climb.</summary>
        public string ReturningLine()
        {
            if (!ComebackUnlocked) return "";
            return Flavor.Compose("career.returning", new Dictionary<string, string> { ["name"] = _s.Player.Name });
        }
    }
}
