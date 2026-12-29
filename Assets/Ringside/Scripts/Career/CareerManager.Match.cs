using System;
using System.Collections.Generic;
using Ringside.Quality;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    public sealed partial class CareerManager
    {
        // ------------------------------------------------------------------ world output

        void HandleWorldOutput(WorldTickOutput o)
        {
            foreach (var n in o.News) Missed("news", n.Headline);
            foreach (var line in o.RivalNews) { Log("RIVAL_NEWS", line); Missed("rival", line); }

            var m = o.Marquee;
            bool away = _s.YoungLion.Active || _s.Excursion.Active; // no offers reach the dojo or the tour
            if (!away && ProvenForBelt && m.CrossesIntoCareer && m.Kind == MarqueeKind.ChampionInjured)
            {
                var t = _s.World.Title(m.TitleId);
                if (t != null && _s.Offers.Count < Balance.MaxConcurrentOffers && !HasOfferFrom(t.PromotionId, BookingKind.TitleShot))
                {
                    Log("MARQUEE", m.Headline + " A title shot opens up.");
                    MakeTitleShotOffer(t, BookingKind.TitleShot, "Title shot: the " + t.Name + " is vacant");
                }
            }
            else if (!away && m.CrossesIntoCareer && m.Kind == MarqueeKind.TournamentSlotOpens && !_s.FinalRun.Active)
            {
                var pd = PresetWrestlers.Promotion(m.PromotionId);
                if (pd != null && _s.Offers.Count < Balance.MaxConcurrentOffers && !HasOfferFrom(pd.Id, BookingKind.TournamentSlot))
                {
                    Log("MARQUEE", m.Headline + " A tournament slot opens up.");
                    AddOffer(new Offer
                    {
                        Kind = OfferKind.Booking, Booking = BookingKind.TournamentSlot, PromotionId = pd.Id, PromotionName = pd.Name, Tier = pd.Tier,
                        DifficultyTier = pd.Tier, Headline = "Tournament slot: " + m.TitleId, Description = "Sign up for the " + m.TitleId + ". Matches start when the tournament does.",
                    }, CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamOffers, 77));
                }
            }
            else if (!string.IsNullOrEmpty(m.Headline)) Missed("marquee", m.Headline);
        }

        // ------------------------------------------------------------------ booking a match

        /// <summary>Test hook: the regular weekly match is always against this NPC.</summary>
        internal string ForcedOpponentId;
        /// <summary>Test hook: no in-ring injuries (keeps scripted scenarios deterministic).</summary>
        internal bool DisableInjuries;

        PendingMatch PlanMatch()
        {
            var pm = PlanMatchCore();
            if (pm != null) MarkShowdown(pm);
            // The Showdown and the Final Match are scripted around one fall.
            if (pm != null && (pm.IsShowdown || pm.IsFinalMatch)) SetStipulation(pm, MatchStipulation.Standard);
            if (pm != null) LeanRules(pm);
            if (pm != null && OddFinishTooSoon(pm.OpponentId)) pm.Config.CleanFinish = true;
            return pm;
        }

        /// <summary>A count-out or a disqualification is only a surprise when it is rare.</summary>
        bool OddFinishTooSoon(string opponentId)
        {
            foreach (var m in _s.MatchHistory)
                if ((m.Finish == FinishType.CountOut || m.Finish == FinishType.Disqualification)
                    && (_s.Week - m.Week < Balance.IrregularGapWeeks || m.OpponentId == opponentId)) return true;
            return false;
        }

        PendingMatch PlanMatchCore()
        {
            var p = _s.Player;
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamMatch);
            var pd = PresetWrestlers.Promotion(_s.HomePromotionId);

            // Calendar (recurring forever)
            foreach (var e in Calendar.EventsOn(pd, _s.Week))
            {
                switch (e.Kind)
                {
                    case CalendarKind.BigShow: _ctx.BigShow = true; _ctx.BigShowName = e.Name; break;
                    case CalendarKind.RoadToTitle: _ctx.RoadToTitle = true; break;
                    default:
                        if (!_s.YoungLion.Active && !_s.Excursion.Active && !_s.FinalRun.Active && !_s.Tournament.Active && (p.TierPopularity[p.Tier] >= Balance.ContenderPopularity[p.Tier] || _s.TournamentInvite == pd.Id) && !IsInjured)
                        {
                            _s.Tournament = new TournamentState { Active = true, Name = e.Name, PromotionId = pd.Id, Tier = pd.Tier, RoundRobin = e.Kind == CalendarKind.RoundRobinTournament };
                            _s.TournamentInvite = "";
                            Log("TOURNAMENT", "Entered " + The(e.Name));
                        }
                        break;
                }
            }

            if (!_ctx.CanWrestle) return null;

            if (!_s.TutorialDone && Balance.TutorialFirstMatch) return PlanTutorial(rng, pd);
            CountShowdownWeek();
            if (_s.YoungLion.Active) return PlanYoungLion(rng, pd);
            if (_s.Excursion.Active) return PlanExcursion(rng, pd);

            var farewell = PlanFarewell(rng);
            if (farewell != null) return farewell;

            var b = _ctx.Booking;
            if (b != null && b.Kind == OfferKind.Booking && b.Booking != BookingKind.TournamentSlot)
            {
                var chosen = PlanBooking(b, rng);
                if (chosen != null) chosen.PlayerChose = !_quick;
                return chosen;
            }

            if (b == null && !_s.Tournament.Active && (!_s.FinalRun.Active || _s.FinalRun.WeeksRemaining > 0))
            {
                var dm = PlanDreamMatch(rng, pd);
                if (dm != null) return dm;
            }

            if (!string.IsNullOrEmpty(ForcedOpponentId))
            {
                var forced = _s.World.Npc(ForcedOpponentId);
                if (forced != null) return PlanSingles(rng, pd, forced, Stakes.Standard, MatchKind.Singles, "");
            }

            if (_s.FinalRun.Active && _s.FinalRun.WeeksRemaining <= 0) return PlanFinalMatch(rng, pd);

            // The last night of the story does not wait for a tournament: that goes on the week after.
            if (ShowdownDue()) { var sd = PlanShowdown(rng, pd); if (sd != null) return sd; }

            if (_s.Tournament.Active && _s.Tournament.PromotionId == pd.Id) return PlanTournamentMatch(rng, pd);

            if (!string.IsNullOrEmpty(_s.CurrentTitleId))
            {
                var t = _s.World.Title(_s.CurrentTitleId);
                if (t != null && t.ChampionIsPlayer && _s.Week - t.LastTitleMatchWeek >= Balance.TitleDefenseIntervalWeeks)
                    return PlanTitleMatch(t, rng, true, "Title defense");
            }
            if (_ctx.RoadToTitle && IsContender())
            {
                var t = _s.World.TopTitle(pd.Id);
                if (t != null && !t.ChampionIsPlayer && !Stablemate(t.ChampionId) && !HeldBack(t.ChampionId, true)) return PlanTitleMatch(t, rng, false, "Road to the Title");
            }
            var feud = PlanFeud(rng, pd);
            if (feud != null) return feud;
            var booked = PlanBooker(rng, pd);
            if (booked != null) return booked;

            if (p.Tier >= 1 && rng.NextDouble() < Balance.TagMatchChance[p.Tier] + (_s.Stable.Active ? Balance.StableTagBonus : 0) + (Chasing("tag") ? Balance.GoalTagBonus : 0))
            {
                var tag = PlanTagMatch(rng, pd, null);
                if (tag != null) return tag;
            }
            return _s.FinalRun.Active ? PlanSingles(rng, pd, PickOpponent(rng, pd.Id), Stakes.Standard, MatchKind.Singles, "Farewell tour") : PlanWeekly(rng, pd);
        }

        PendingMatch PlanTutorial(Random rng, PromotionDef pd)
        {
            NpcWrestler weakest = null;
            foreach (var n in _s.World.Available(pd.Id))
                if (!n.IsRival && (weakest == null || n.StatAverage() < weakest.StatAverage())) weakest = n;
            var pm = PlanSingles(rng, pd, weakest ?? PickOpponent(rng, pd.Id), Stakes.Standard, MatchKind.Singles, "Tutorial");
            pm.IsTutorialMatch = true;
            // A Young Lion learns in the dojo, and this first loss is as free as the others.
            if (_s.YoungLion.Active) { pm.IsYoungLion = true; pm.Config.Venue = ArenaVenue.Dojo; pm.ArenaName = pm.Config.ArenaName = Balance.YoungLionArena; }
            return pm;
        }

        PendingMatch PlanBooking(Offer b, Random rng)
        {
            var pd = PresetWrestlers.Promotion(b.PromotionId);
            switch (b.Booking)
            {
                case BookingKind.TitleShot:
                case BookingKind.ProveItTitleShot:
                {
                    var t = _s.World.TopTitle(b.PromotionId);
                    if (t != null && !t.ChampionIsPlayer)
                    {
                        var pm = PlanTitleMatch(t, rng, false, b.Booking == BookingKind.ProveItTitleShot ? "Prove-it title shot" : b.Earned ? "Earned title shot" : "Title shot");
                        if (pm != null) { pm.OfferId = b.Id; pm.Booking = b.Booking; SetStipulation(pm, b.Stipulation); return pm; }
                    }
                    break;
                }
                case BookingKind.TagTitleShot:
                {
                    var t = _s.World.TagTitle(b.PromotionId);
                    if (t != null && !t.ChampionIsPlayer)
                    {
                        var pm = PlanTagMatch(rng, pd, t);
                        if (pm != null) { pm.OfferId = b.Id; pm.Booking = b.Booking; return pm; }
                    }
                    break;
                }
                case BookingKind.Grudge:
                case BookingKind.OldRivalRematch:
                {
                    var opp = _s.World.Npc(b.OpponentId);
                    if (opp != null)
                    {
                        var pm = PlanSingles(rng, pd, opp, Stakes.Grudge, MatchKind.Grudge, b.Booking == BookingKind.Grudge ? "Grudge Match" : "Old rival rematch");
                        pm.Tier = b.Tier; pm.Config.Tier = b.Tier;
                        pm.OfferId = b.Id; pm.Booking = b.Booking; pm.IsGrudge = true; SetStipulation(pm, b.Stipulation);
                        if (b.Booking == BookingKind.OldRivalRematch) SetMoment(pm, "Rival returns");
                        return pm;
                    }
                    break;
                }
                case BookingKind.LegendReturns:
                {
                    var legend = _s.World.Npc(b.OpponentId);
                    if (legend != null)
                    {
                        var pm = PlanSingles(rng, pd, legend, Stakes.Standard, MatchKind.Singles, "The legend returns");
                        pm.OfferId = b.Id; pm.Booking = b.Booking; pm.LegendMatch = true;
                        SetMoment(pm, "Rival returns");
                        return pm;
                    }
                    break;
                }
            }
            // Indie spot (safety net) and any fallback: one-off singles at the offer's tier.
            var opp2 = PickOpponent(rng, b.PromotionId);
            // The offer named somebody: that is who turns up (older saves only kept the name).
            var named = b.Booking != BookingKind.IndieSpot ? null
                : _s.World.Npc(b.OpponentId) ?? _s.World.Available(b.PromotionId).Find(n => n.Name == b.OpponentName);
            if (named != null && named.InjuredWeeks <= 0) opp2 = named;
            var spm = PlanSingles(rng, pd, opp2, Stakes.Standard, MatchKind.Singles, b.IsSafetyNet ? "Indie spot show" : "Booking");
            spm.OfferId = b.Id; spm.Booking = b.Booking;
            return spm;
        }

        /// <summary>The career's last night: its main rival, grudge stakes (or the belt they hold) and told as an epic.</summary>
        PendingMatch PlanFinalMatch(Random rng, PromotionDef pd)
        {
            var opp = MainRival();
            var t = _s.World.TopTitle(pd.Id);
            PendingMatch pm = null;
            if (opp != null)
            {
                if (t != null && !t.ChampionIsPlayer && t.ChampionId == opp.Id) pm = PlanTitleMatch(t, rng, false, "The Final Match");
                if (pm == null)
                {
                    pm = PlanSingles(rng, pd, opp, Stakes.Grudge, MatchKind.Grudge, "The Final Match");
                    pm.IsGrudge = true;
                }
            }
            else if (t != null && !t.ChampionIsPlayer) pm = PlanTitleMatch(t, rng, false, "The Final Match");
            if (pm == null) pm = PlanSingles(rng, pd, PickOpponent(rng, pd.Id), Stakes.Grudge, MatchKind.Singles, "The Final Match");
            pm.IsFinalMatch = true;
            pm.Config.Showdown = true;
            SetMoment(pm, "Final match");
            return pm;
        }

        /// <summary>The story's rival while they are still around; otherwise whoever the career keeps coming back to.</summary>
        NpcWrestler MainRival()
        {
            var rival = _s.World.Npc(_s.Rival.NpcId);
            if (rival != null && !rival.Retired && !RivalWentHome) return rival;
            NpcWrestler best = null;
            double most = 0;
            foreach (var r in _s.Rivalries)
            {
                var n = _s.World.Npc(r.OpponentId);
                if (n == null || n.Retired || n.IsRival || Stablemate(n.Id) || (_s.Partner.Active && n.Id == _s.Partner.NpcId)) continue;
                double weight = r.PlayerWins + r.PlayerLosses + r.BestStars + r.GrudgesResolved * 3;
                if (weight > most) { most = weight; best = n; }
            }
            return best;
        }

        PendingMatch PlanTournamentMatch(Random rng, PromotionDef pd)
        {
            var ts = _s.Tournament;
            bool late = ts.RoundRobin ? ts.InFinal : ts.Round >= 1;
            string label = ts.Name + (ts.RoundRobin ? (ts.InFinal ? " Final" : " block match " + (ts.MatchesPlayed + 1)) : (ts.Round == 0 ? " quarterfinal" : ts.Round == 1 ? " semifinal" : " final"));
            var pm = PlanSingles(rng, pd, PickOpponent(rng, pd.Id), late ? Stakes.TournamentLate : Stakes.TournamentEarly, MatchKind.Tournament, label);
            pm.IsTournament = true;
            return pm;
        }

        PendingMatch PlanTitleMatch(TitleState t, Random rng, bool defense, string label)
        {
            var pd = PresetWrestlers.Promotion(t.PromotionId);
            NpcWrestler opp;
            if (defense)
            {
                _s.World.RefreshContenders(t);
                // A contender met twice this year waits: somebody else on the card gets the shot.
                string first = t.Contenders.Find(id => !Stablemate(id) && !SeenEnough(id, 2))
                    ?? (pd.Tier < Balance.MaxTier ? t.Contenders.Find(id => !Stablemate(id)) : null);
                opp = first != null ? _s.World.Npc(first) : PickOpponent(rng, pd.Id);
                // The rival in the same promotion always wants the belt.
                var r = _s.World.Npc(_s.Rival.NpcId);
                if (r != null && !RivalHeldBack() && r.PromotionId == pd.Id && r.InjuredWeeks <= 0 && rng.NextDouble() < Balance.RivalTitleChallengeChance) opp = r;
            }
            else
            {
                if (t.Vacant) { _s.World.RefreshContenders(t); opp = t.Contenders.Count > 0 ? _s.World.Npc(t.Contenders[0]) : PickOpponent(rng, pd.Id); }
                else opp = _s.World.Npc(t.ChampionId) ?? PickOpponent(rng, pd.Id);
                if (opp != null && opp.InjuredWeeks > 0) opp = PickOpponent(rng, pd.Id);
            }
            if (opp == null) return null;
            var pm = PlanSingles(rng, pd, opp, Stakes.Title, MatchKind.Title, label + ": " + t.Name);
            pm.IsTitleMatch = true;
            pm.TitleId = t.Id;
            pm.PlayerIsChampion = defense;
            if (defense) SetStipulation(pm, TitleRules(pm.Config.Tier, Balance.IronManDefenceChance, Balance.TwoFallsDefenceChance, 63));
            t.LastTitleMatchWeek = _s.Week;
            if (!defense) _s.LastTitleShotWeek = _s.Week;
            if (!defense && _s.TitleReigns.Count == 0 && !_s.FirstTitleShotTaken) { _s.FirstTitleShotTaken = true; SetMoment(pm, "First title shot"); }
            return pm;
        }

        PendingMatch PlanTagMatch(Random rng, PromotionDef pd, TitleState tagTitle)
        {
            TeamWithStable();
            var partnerNpc = EnsurePartner(pd);
            if (partnerNpc == null || _s.Partner.InjuredWeeks > 0) return null;
            var avail = _s.World.Available(pd.Id);
            avail.RemoveAll(n => n.Id == partnerNpc.Id || n.IsRival || Stablemate(n.Id));
            if (avail.Count < 2) return null;
            // Your own partner can't also be across the ring as half of the champions.
            if (tagTitle != null && (tagTitle.ChampionId == partnerNpc.Id || tagTitle.PartnerId == partnerNpc.Id)) return null;
            NpcWrestler o1, o2;
            if (tagTitle != null && !tagTitle.Vacant && _s.World.Npc(tagTitle.ChampionId) != null)
            {
                o1 = _s.World.Npc(tagTitle.ChampionId);
                avail.Remove(o1);
                o2 = avail[rng.Next(avail.Count)];
            }
            else
            {
                var enemies = EnemiesIn(avail);
                if (enemies.Count == 2 && !SeenEnough(enemies[0].Id) && !SeenEnough(enemies[1].Id)) { o1 = enemies[0]; o2 = enemies[1]; }
                else
                {
                    // The other faction sits out for a while once you have had your fill of them.
                    if (avail.Count - enemies.Count >= 2) avail.RemoveAll(enemies.Contains);
                    if (avail.FindAll(n => !SeenEnough(n.Id)).Count >= 2) avail.RemoveAll(n => SeenEnough(n.Id));
                    int i = rng.Next(avail.Count); o1 = avail[i]; avail.RemoveAt(i);
                    o2 = avail[rng.Next(avail.Count)];
                }
            }
            var me = PlayerSnapshot();
            var cfg = MatchConfig.Tag(me, partnerNpc.ToSnapshot(), OpponentSnapshot(o1, false), OpponentSnapshot(o2, false), _s.Player.Tier, MatchSeed());
            cfg.CareerMatches = _s.MatchHistory.Count;
            cfg.OwnWear = _s.Player.Wear;
            cfg.ArenaName = ArenaName(pd);
            // A tag match carries the heat of the hotter rivalry across the ring (it used to be flat: no rivalry, no history).
            foreach (var foe in new[] { o1, o2 })
            {
                var fr = Rivalry(foe.Id);
                if (fr == null) continue;
                cfg.RivalryMeter = Math.Max(cfg.RivalryMeter, fr.Meter);
                cfg.HasHistory |= fr.HasHistory || fr.Meetings > 0;
            }
            var pm = NewPending(cfg, pd, o1, MatchKind.Tag, tagTitle != null ? "Tag title shot: " + tagTitle.Name : "Tag match with " + partnerNpc.Name);
            pm.IsTag = true;
            pm.PartnerName = partnerNpc.Name;
            pm.OpponentName = o1.Name + " & " + o2.Name;
            if (tagTitle != null)
            {
                cfg.Stakes = Stakes.Title; pm.Stakes = Stakes.Title; pm.IsTitleMatch = true; pm.TitleId = tagTitle.Id;
            }
            FinishPending(pm);
            return pm;
        }

        PendingMatch PlanSingles(Random rng, PromotionDef pd, NpcWrestler opp, Stakes stakes, MatchKind kind, string label)
        {
            var mm = _s.MarkedMan;
            bool marked = mm.Active && mm.MatchesRemaining > 0 && stakes != Stakes.Grudge;
            var oppSnap = OpponentSnapshot(opp, marked);
            var cfg = MatchConfig.Singles(PlayerSnapshot(), oppSnap, _s.Player.Tier, MatchSeed(), stakes);
            cfg.CareerMatches = _s.MatchHistory.Count;
            cfg.OwnWear = _s.Player.Wear;
            cfg.ArenaName = ArenaName(pd);
            var pm = NewPending(cfg, pd, opp, kind, string.IsNullOrEmpty(label) ? (_ctx.BigShow ? _ctx.BigShowName : ShowReason(opp)) : label);
            pm.IsMarkedManMatch = marked;
            pm.IsGrudge = stakes == Stakes.Grudge;
            var r = Rivalry(opp.Id);
            if (r != null)
            {
                cfg.RivalryMeter = r.Meter;
                cfg.HasHistory = r.HasHistory || r.Meetings > 0;
                if (stakes == Stakes.Grudge) cfg.RivalryMeter = Math.Max(cfg.RivalryMeter, Balance.RivalryGrudgeAt);
                if (r.Meetings > 0 && !string.IsNullOrEmpty(r.LastFinish))
                {
                    cfg.LastStoryBetween = r.LastStory; cfg.LastFinishName = r.LastFinish; cfg.LastWinnerTeam = r.PlayerWonLast ? 0 : 1;
                }
            }
            cfg.Story = MatchStory.Auto;
            if (_s.MatchHistory.Count > 0) cfg.LastStorySeen = _s.MatchHistory[_s.MatchHistory.Count - 1].Story;
            if (opp.IsRival && r != null && _s.Week - r.LastWeek > Balance.RivalReturnGapWeeks) SetMoment(pm, "Rival returns");
            FinishPending(pm);
            return pm;
        }

        PendingMatch NewPending(MatchConfig cfg, PromotionDef pd, NpcWrestler opp, MatchKind kind, string label)
        {
            return new PendingMatch
            {
                Config = cfg, Week = _s.Week, Tier = cfg.Tier, PromotionId = pd.Id, ArenaName = cfg.ArenaName,
                OpponentId = opp.Id, OpponentName = opp.Name, OpponentPopularity = opp.Popularity,
                Kind = kind, Stakes = cfg.Stakes, Label = label, IsBigShow = _ctx.BigShow,
            };
        }

        void FinishPending(PendingMatch pm)
        {
            // Career moment: only ONE counts. Priority: final match > first title shot > tier debut > post-injury return > rival returns.
            if (string.IsNullOrEmpty(pm.CareerMomentLabel))
            {
                if (_ctx.TierDebut) SetMoment(pm, "Tier debut");
                else if (_s.PostInjuryReturn) SetMoment(pm, "Post-injury comeback");
            }
            if (_s.PostInjuryReturn) _s.PostInjuryReturn = false;
            pm.Config.CareerMomentFlag = !string.IsNullOrEmpty(pm.CareerMomentLabel);
            pm.Config.CareerMomentLabel = pm.CareerMomentLabel;
            if (pm.Stakes == Stakes.Standard && !string.IsNullOrEmpty(pm.Label) && pm.Label != "Weekly show" && !pm.IsTutorialMatch)
                pm.Config.Occasion = pm.Label == Balance.LabelContender ? Balance.HypeContender : Balance.HypeOccasion;
            for (int i = _s.MatchHistory.Count - 1; i >= 0 && _s.MatchHistory[i].Week > _s.Week - Balance.StoleTheShowEveryWeeks; i--) pm.Config.StoleOneLately |= _s.MatchHistory[i].StoleTheShow;
            pm.AvgPopularity = (_s.Player.TierPopularity[_s.Player.Tier] + pm.OpponentPopularity) / 2.0;
            pm.Hype = MatchQualityScorer.ComputeHype(pm.Config, pm.AvgPopularity) ?? new HypeReport();
        }

        static void SetMoment(PendingMatch pm, string label)
        {
            if (string.IsNullOrEmpty(pm.CareerMomentLabel) || label == "Final match") pm.CareerMomentLabel = label;
            pm.Config.CareerMomentFlag = true;
            pm.Config.CareerMomentLabel = pm.CareerMomentLabel;
        }

        string ArenaName(PromotionDef pd) => _ctx.BigShow ? _ctx.BigShowName + " at " + pd.Arena : pd.Arena;

        int MatchSeed() => CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamMatch, 99);

        NpcWrestler PickOpponent(Random rng, string promotionId)
        {
            var avail = _s.World.Available(promotionId);
            string partnerId = _s.Partner.Active ? _s.Partner.NpcId : "";
            avail.RemoveAll(n => n.Id == partnerId || Stablemate(n.Id) || HeldBack(n.Id));
            if (avail.FindAll(n => !SeenEnough(n.Id)).Count >= Balance.OpponentChoiceFloor) avail.RemoveAll(n => SeenEnough(n.Id));
            if (avail.Count == 0)
            {
                // Never a dead end: an implied roster always has someone.
                var pd = PresetWrestlers.Promotion(promotionId);
                return _s.World.AddNpc(WorldState.FromTemplate(PresetWrestlers.Generate(rng, pd.Tier), pd.Tier, pd.Id, false), rng);
            }
            // Variety: the last few opponents sit out (never leaving the pool empty); the Rival and hot rivalries skip only the last one.
            var recent = RecentOpponentIds(Balance.OpponentRecentAvoid);
            string lastId = recent.Count > 0 ? recent[0] : "";
            var fresh = avail.FindAll(n => !recent.Contains(n.Id));
            var rnpc = _s.World.Npc(_s.Rival.NpcId);
            if (rnpc != null && avail.Contains(rnpc) && rnpc.Id != lastId && rng.NextDouble() < Balance.RivalMeetChance + (Chasing("feud") ? Balance.GoalRivalMeetBonus : 0)) return rnpc;
            // The feud between the factions: their members keep ending up across the ring.
            var foes = EnemiesIn(avail);
            foes.RemoveAll(n => n.Id == lastId || SeenEnough(n.Id));
            if (foes.Count > 0 && rng.NextDouble() < Balance.StableFeudMeetChance + (Chasing("stable") ? Balance.GoalStableFeudBonus : 0)) return foes[rng.Next(foes.Count)];
            if (rng.NextDouble() < Balance.RivalryOpponentBias + (Chasing("feud") || Chasing("classics") ? Balance.GoalRivalryBias : 0))
            {
                var hot = new List<NpcWrestler>();
                foreach (var r in _s.Rivalries)
                {
                    if (r.GrudgeAvailable || r.Meter <= 0) continue;
                    var n = _s.World.Npc(r.OpponentId);
                    if (n != null && avail.Contains(n) && n.Id != lastId) hot.Add(n);
                }
                if (hot.Count > 0) return hot[rng.Next(hot.Count)];
            }
            avail.Remove(rnpc);
            fresh.Remove(rnpc);
            if (fresh.Count > 0) return fresh[rng.Next(fresh.Count)];
            if (avail.Count == 0) return rnpc;
            return avail[rng.Next(avail.Count)];
        }

        /// <summary>Met so often lately that somebody else should have the night (the Rival's own rules are elsewhere).</summary>
        bool SeenEnough(string id, int limit = Balance.OpponentMeetingsLimit)
        {
            if (id == _s.Rival.NpcId) return false;
            int met = 0;
            for (int i = _s.MatchHistory.Count - 1; i >= 0 && _s.MatchHistory[i].Week >= _s.Week - Balance.OpponentMeetingsWindow; i--)
                if (_s.MatchHistory[i].OpponentId == id) met++;
            return met >= limit;
        }

        /// <summary>Opponent ids of the last <paramref name="n"/> matches, most recent first.</summary>
        List<string> RecentOpponentIds(int n)
        {
            var l = new List<string>();
            for (int i = _s.MatchHistory.Count - 1; i >= 0 && l.Count < n; i--)
                if (!string.IsNullOrEmpty(_s.MatchHistory[i].OpponentId)) l.Add(_s.MatchHistory[i].OpponentId);
            return l;
        }

        NpcWrestler EnsurePartner(PromotionDef pd)
        {
            if (_s.Partner.Active)
            {
                var n = _s.World.Npc(_s.Partner.NpcId);
                if (n != null && !n.Retired) return n;
                _s.Partner.Active = false;
            }
            NpcWrestler best = null;
            foreach (var n in _s.World.Available(pd.Id))
            {
                if (n.IsRival || Rivalry(n.Id) != null && Rivalry(n.Id).FromBetrayal) continue;
                if (best == null || n.Chemistry > best.Chemistry) best = n;
            }
            if (best == null) return null;
            SetPartner(new TagPartnerState { Active = true, NpcId = best.Id, Name = best.Name, Trust = Balance.PartnerTrustStart, Betrayals = _s.Partner.Betrayals });
            Log("PARTNER", "Teaming with " + best.Name);
            return best;
        }

        public WrestlerSnapshot PlayerSnapshot()
        {
            var p = _s.Player;
            int mod = (int)Math.Round((p.Confidence - 50) / 10.0 * Balance.ConfidenceStatPer10) - p.Injury.StatPenalty - WornPenalty;
            int S(int v) => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, v + mod));
            return new WrestlerSnapshot
            {
                Name = p.Name, Archetype = p.Archetype, Power = S(p.Power), Speed = S(p.Speed), Toughness = S(p.Toughness), Charisma = S(p.Charisma), Stamina = S(p.Stamina),
                Traits = new List<Trait>(p.Traits), FinisherName = p.FinisherName, FinisherType = p.FinisherType, SignatureName = p.SignatureName,
                Favorites = p.Favorites == null || p.Favorites.Count == 0 ? null : new List<string>(p.Favorites), Habits = HabitPicks(p), Popularity = p.TierPopularity[p.Tier],
                Chemistry = p.Chemistry, Hometown = p.Hometown, Dream = p.Dream, Taunt = p.Taunt,
            };
        }

        /// <summary>Opponent snapshot with Marked Man (+1 tier difficulty) and the career streak-breaker (softer opponents after a losing run).</summary>
        WrestlerSnapshot OpponentSnapshot(NpcWrestler n, bool marked)
        {
            // Nobody on the other side of the ring borrows the player's finisher.
            if (n.Finisher == _s.Player.FinisherName) n.Finisher = PresetWrestlers.OtherFinisher(n.Finisher, n.FinisherType, n.Id);
            var s = n.ToSnapshot();
            // (not while still learning: the dojo and the first night have their own shape)
            int shift = _s.YoungLion.Active || !_s.TutorialDone ? 0 : Balance.OpponentEdge[_s.Player.Tier];
            if (marked)
            {
                int target = _s.Player.Tier + Balance.MarkedManTierBonus <= Balance.MaxTier
                    ? Balance.OpponentStatBase[_s.Player.Tier + Balance.MarkedManTierBonus]
                    : Balance.OpponentStatBase[Balance.MaxTier] + Balance.MarkedManTopTierStatBonus;
                shift += Math.Max(0, target - (int)Math.Round(n.StatAverage()));
            }
            int streak = _s.Player.LosingStreak;
            if (streak >= Balance.CareerStreakBreakerAt)
                // (a losing run takes the level's extra bite away too)
                shift -= Math.Min((_s.Player.Tier == 0 ? Balance.CareerStreakBreakerMaxDrop : Balance.CareerStreakBreakerMaxDropPro) + Balance.OpponentEdge[_s.Player.Tier], (streak - Balance.CareerStreakBreakerAt + 1) * Balance.CareerStreakBreakerStatDrop);
            if (shift != 0)
            {
                int Adj(int v) => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, v + shift));
                s.Power = Adj(s.Power); s.Speed = Adj(s.Speed); s.Toughness = Adj(s.Toughness); s.Charisma = Adj(s.Charisma); s.Stamina = Adj(s.Stamina);
            }
            return s;
        }

        // ------------------------------------------------------------------ resolving a match

        void ResolveMatch(PendingMatch pm, MatchResult result)
        {
            var p = _s.Player;
            bool won = result.WinningTeam == 0;
            var q = _o.QualityOverride != null ? _o.QualityOverride(pm.Config, result) : MatchQualityScorer.Score(pm.Config, result, pm.AvgPopularity);
            q = q ?? new QualityReport { Stars = Balance.StarsPivot, DisplayStars = Balance.StarsPivot };
            if (pm.IsYoungLion && _o.QualityOverride == null)
            {
                // The dojo crowd warms to a rookie it has watched: each night lands a little better than the last.
                q.Stars = Math.Min(Balance.QualityMax, q.Stars + Balance.YoungLionStarsPerMatch * _s.YoungLion.Matches);
                q.DisplayStars = MatchQualityScorer.RoundToHalf(q.Stars);
            }
            double stars = q.Stars;
            // Read before this match adds to the history between them.
            var past = Rivalry(pm.OpponentId);
            bool badBlood = pm.OpponentId == _s.Rival.NpcId || (past != null && (past.Meter > 0 || past.FromBetrayal));
            var rec = new MatchRecord
            {
                Index = _s.MatchHistory.Count, Week = _s.Week, Tier = pm.Tier, PromotionId = pm.PromotionId, OpponentName = pm.OpponentName, OpponentId = pm.OpponentId,
                Kind = pm.Kind, Stakes = pm.Stakes, Label = pm.Label, Won = won, Stars = stars, DisplayStars = q.DisplayStars, Seed = pm.Config.Seed,
                Finish = result.FinishType, FinishName = result.FinishName ?? "", Story = result.Story, Ticks = result.Ticks, Config = pm.Config, Tutorial = pm.IsTutorialMatch, PlayerName = p.Name, StoleTheShow = q.StoleTheShow,
                HasPlayerLook = true, PlayerLook = (p.Look ?? new LookChoice()).Copy(), PlayerLookVariant = p.LookVariant,
            };
            if (result.Events != null && result.Events.Count > 0)
            {
                var hl = HighlightSelector.Select(result, Balance.HighlightCount);
                if (hl != null) rec.Highlights.AddRange(hl);
            }
            foreach (var e in result.Events)
                if (e.Type == MatchEventType.Intervention)
                    rec.Interventions.Add(new InterventionRecord { Tick = e.Tick, Team = MatchSimulator.TeamOf(e.Actor), Kind = e.Detail, Arg = (int)e.Value });
            _s.MatchHistory.Add(rec);
            _ctx.Match = rec;
            if (pm.IsTutorialMatch) _s.TutorialDone = true;
            if (!string.IsNullOrEmpty(pm.OfferId)) { var o = FindOffer(pm.OfferId); if (o != null) _s.Offers.Remove(o); }

            // Record
            p.Matches++;
            if (won) { p.Wins++; p.WinStreak++; p.LosingStreak = 0; p.TierWinStreak++; if (_s.Contract.Active) _s.Contract.WinsUnderContract++; }
            else { p.Losses++; p.LosingStreak++; p.WinStreak = 0; p.TierWinStreak = 0; }
            bool learning = pm.IsYoungLion || pm.IsExcursion; // losses are expected: they cost nothing
            if (learning) p.LosingStreak = 0; // no slump, no streak-breaker
            if (stars > p.BestStars) p.BestStars = stars;
            var opp = _s.World.Npc(pm.OpponentId);
            if (opp != null && !pm.IsTag)
            {
                if (won) { opp.Losses++; opp.Popularity = Math.Max(Balance.PopularityFloor, opp.Popularity - Balance.NpcPopularityLoss); }
                else { opp.Wins++; opp.Popularity = Math.Min(Balance.PopularityMax, opp.Popularity + Balance.NpcPopularityWin); }
            }

            // Popularity / prestige / confidence
            double mult = GainMultiplier() * (pm.IsBigShow ? Balance.BigShowMultiplier : 1.0) * (pm.IsDreamMatch ? Balance.DreamMatchGainMultiplier : 1.0);
            double quick = pm.IsQuick ? Balance.QuickWeekGain : 1.0; // nobody was minding the details
            double starBonus = (stars - Balance.StarsPivot) * Balance.PopPerStar;
            double pop;
            bool streakCapped = p.LosingStreak > Balance.LosingStreakPenaltyCap;
            if (won) pop = Balance.PopWin + starBonus;
            else pop = Balance.PopLoss + Math.Max(0, starBonus) - (streakCapped ? 0 : Balance.PopLossPenalty[p.Tier] + (ComebackUnlocked ? Balance.VeteranExpectationLossPenalty : 0));
            if (learning && !won) pop = Math.Max(0, starBonus);
            if (p.Tier == 2)
            {
                // Tier 2: sponsors and scrutiny: TV ratings matter.
                var ps = _s.World.Promotion(pm.PromotionId);
                if (stars <= Balance.TvRatingsBadStars) { if (!streakCapped) pop -= Balance.TvRatingsPopSwing; if (ps != null) ps.Rating = Math.Max(0, ps.Rating - Balance.TvRatingStep); }
                else if (stars >= Balance.TvRatingsGoodStars) { pop += Balance.TvRatingsPopSwing; if (ps != null) ps.Rating = Math.Min(100, ps.Rating + Balance.TvRatingStep); }
            }
            if (won && _s.Partner.CarryArc && !pm.IsTag) pop += Balance.CarryArcPopularityBonus;
            double draw = CharismaDraw(p.Charisma, pm.Tier);
            AddPopularity(pop > 0 ? pop * mult * draw * quick : pop);
            if (_s.OwnsEntrance) AddPopularity(Balance.EntrancePopularity);
            double prest = (won ? Balance.PrestigeWin[pm.Tier] : Balance.PrestigeLoss[pm.Tier]) + Math.Max(0, stars - Balance.StarsPivot) * Balance.PrestigePerStar;
            if (learning && !won) prest = Math.Max(0, stars - Balance.StarsPivot) * Balance.PrestigePerStar;
            AddPrestige(prest > 0 ? prest * mult * quick : prest * mult);
            if (won) AddConfidence(Balance.ConfidenceWin);
            else if (!streakCapped && !learning) AddConfidence(-Balance.ConfidenceLoss + StoryComfort);
            int pay = Balance.TierPay[pm.Tier];
            if (ComebackUnlocked && _s.NotableHistory.Count > 0) pay = (int)(pay * Balance.VeteranPayMultiplier);
            pay = (int)(pay * draw);
            p.Money += pay;

            Log("MATCH", (won ? "W" : "L") + " vs " + pm.OpponentName + (pm.IsTag ? " (tag w/ " + pm.PartnerName + ")" : "") + " | " + pm.Label + " | " + StarText(stars)
                + (string.IsNullOrEmpty(pm.CareerMomentLabel) ? "" : " | moment: " + pm.CareerMomentLabel) + (pm.IsMarkedManMatch ? " | marked man" : ""));

            if (q.StoleTheShow)
            {
                AddConfidence(Balance.ConfidenceStoleTheShow);
                Log("SHOW_STOLEN", p.Name + " and " + pm.OpponentName + " stole the show. Nobody came to see them, and nobody talked about anything else after.");
            }

            if (!pm.IsTag && opp != null && !learning) UpdateRivalry(opp, pm, rec, won, stars);
            if (pm.IsTitleMatch) ResolveTitle(pm, rec, won, stars);
            if (won && pm.Label == Balance.LabelContender) EarnTitleShot(pm);
            ChosenBookingReward(pm, result); // judged on how fresh the wrestler went in
            WearAndInjury(pm);
            if (pm.IsTournament) ResolveTournament(pm, won);
            BookerAfterMatch(pm, won);
            StableAfterMatch(pm, won);
            GoalAfterMatch(pm, won, stars, badBlood);
            FeudAfterMatch(pm, won);
            ReasonAfterMatch(pm, won);
            if (pm.IsTag) ResolvePartner(pm, result, won);
            MarkedManAfterMatch(pm, won);
            if (pm.LegendMatch) _milestones.TryAward(MilestoneType.ComebackFromRetirement, pm.OpponentName + " came out of retirement to face " + p.Name);
            if (pm.IsFinalMatch) AfterFinalMatch(won);
            if (pm.IsShowdown) AfterShowdown(pm, won);
            if (pm.IsDreamMatch) AfterDreamMatch(pm, won);
            if (pm.IsYoungLion) AfterYoungLionMatch(pm, won, stars);
            if (pm.IsExcursion) AfterExcursionMatch(won, stars);
            _milestones.OnMatch(rec, p.Matches);
            if (won && pm.Kind == MatchKind.Grudge) { /* resolution handled in UpdateRivalry */ }
        }

        /// <summary>A charismatic player draws: purse and popularity gains scale with Charisma above the tier's usual.</summary>
        public static double CharismaDraw(int charisma, int tier) =>
            1.0 + Math.Max(0, Math.Min(Balance.CharismaPayMax, (charisma - Balance.OpponentStatBase[tier]) * Balance.CharismaPayPerPoint));

        /// <summary>"the Cup", but never "the The Circuit Invitational".</summary>
        static string The(string name) => name.StartsWith("The ", StringComparison.Ordinal) ? name : "the " + name;

        static string StarText(double stars) => MatchQualityScorer.RoundToHalf(stars).ToString("0.0") + "★"; // as on the match card

        void WearAndInjury(PendingMatch pm)
        {
            var p = _s.Player;
            bool hard = pm.IsTitleMatch || pm.IsGrudge || pm.IsTournament || pm.IsFinalMatch || pm.IsDreamMatch || pm.Config.Stipulation != MatchStipulation.Standard;
            double w = Balance.WearPerMatch + (hard ? Balance.WearPerHardMatch : 0);
            w *= 1 + p.StubbornLevel * Balance.StubbornWearPerLevel;
            int plan = (int)pm.Config.PlanA;
            p.Wear = Math.Max(0, Math.Min(Balance.WearMax, p.Wear + (int)Math.Round(w) + Balance.PlanWear[plan]));
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamMatch, 5);
            double chance = (Balance.InjuryBaseChance + p.Wear * Balance.InjuryPerWear) * Balance.DifficultyInjury[(int)_s.Difficulty];
            chance *= Balance.PlanInjuryMultiplier[plan];
            if (pm.Tier == 0) chance *= Balance.InjuryLawlessMultiplier;
            if (p.SurgeryProtectWeeks > 0) chance *= Balance.FallSurgeryInjuryMultiplier;
            bool spared = _s.Week - _s.LastInjuryWeek < Balance.InjuryGapWeeks && p.Wear < Balance.WornInjuryFrom;
            if (!DisableInjuries && _s.Week > Balance.InjuryFreeWeeks && !spared && rng.NextDouble() < chance)
            {
                if (_s.BadRollStreak >= Balance.CareerRngBadRollBreaker) { _s.BadRollStreak = 0; return; } // career streak-breaker
                _s.BadRollStreak++;
                int weeks = rng.Next(Balance.InjuryWeeksMin, Balance.InjuryWeeksMax + 1);
                if (p.Wear >= Balance.WornInjuryFrom) Injure(weeks + Balance.WornInjuryExtraWeeks, Balance.InjuryStatPenalty, "A worn-out body gave way");
                else Injure(weeks, Balance.InjuryStatPenalty, "Injured in the ring");
            }
            else _s.BadRollStreak = 0;
        }

        void Injure(int weeks, int statPenalty, string desc)
        {
            var p = _s.Player;
            if (_s.OwnsIceBath) weeks = Math.Max(1, weeks - Balance.IceBathWeeksOff);
            p.Injury.WeeksRemaining = Math.Max(p.Injury.WeeksRemaining, weeks);
            p.Injury.StatPenalty = Math.Max(p.Injury.StatPenalty, statPenalty);
            p.Injury.Description = desc;
            _s.LastInjuryWeek = _s.Week;
            Log("INJURY", desc + ": out " + weeks + " weeks" + (statPenalty > 0 ? ", -" + statPenalty + " stats until rehab" : ""));
            // Injured champions vacate (the world moves on).
            if (weeks >= Balance.InjuryVacateWeeks) VacatePlayerTitles("injury"); // a short one and the office waits
            if (_s.Tournament.Active) { _s.Tournament.Active = false; Log("TOURNAMENT", "Withdrew from the " + _s.Tournament.Name + " (injury)"); }
        }

        // ------------------------------------------------------------------ rivalries

        internal RivalryRecord GetOrCreateRivalry(string id, string name)
        {
            var r = Rivalry(id);
            if (r != null) return r;
            r = new RivalryRecord { OpponentId = id, OpponentName = name };
            _s.Rivalries.Add(r);
            return r;
        }

        internal void AddRivalry(RivalryRecord r, int amount)
        {
            int before = r.Meter;
            r.Meter = Math.Max(0, Math.Min(Balance.RivalryMax, r.Meter + amount));
            if (r.Meter >= Balance.RivalryGrudgeAt && !r.GrudgeAvailable && r.GrudgesResolved == 0)
            {
                r.GrudgeAvailable = true;
                r.HasHistory = true;
                Log("GRUDGE", "Rivalry with " + r.OpponentName + " hits 100: a one-time GRUDGE MATCH is available");
            }
        }

        void UpdateRivalry(NpcWrestler opp, PendingMatch pm, MatchRecord rec, bool won, double stars)
        {
            var r = GetOrCreateRivalry(opp.Id, opp.Name);
            r.Meetings++;
            if (won) r.PlayerWins++; else r.PlayerLosses++;
            r.History.Add(new HeadToHeadEntry { Week = _s.Week, MatchIndex = rec.Index, PlayerWon = won, Stars = stars, Stakes = pm.Stakes });
            if (stars > r.BestStars || r.BestMatchIndex < 0) { r.BestStars = stars; r.BestMatchIndex = rec.Index; }
            r.LastMatchIndex = rec.Index;
            r.LastWeek = _s.Week;
            r.LastStory = rec.Story; r.LastFinish = rec.FinishName; r.PlayerWonLast = won;
            if (r.Meetings >= Balance.RivalryHistoryMeetings) r.HasHistory = true;

            if (pm.IsGrudge && (pm.Booking == BookingKind.Grudge || r.GrudgeAvailable || pm.IsShowdown))
            {
                // One-time blow-off: permanent resolution, meter resets, history flag.
                r.GrudgeAvailable = false;
                r.GrudgesResolved++;
                _s.Offers.RemoveAll(o => o.Booking == BookingKind.Grudge && o.OpponentId == opp.Id);
                r.Meter = 0;
                r.HasHistory = true;
                AddNotable("grudge:" + opp.Id);
                _s.Player.Legacy += Balance.LegacyPerGrudge;
                Log("GRUDGE", "Grudge Match " + (won ? "won" : "lost") + " vs " + opp.Name + " (" + StarText(stars) + "). The rivalry is settled.");
                return;
            }
            int add = Balance.RivalryPerMeeting + (pm.IsTitleMatch ? Balance.RivalryTitleBonus : 0);
            int before = r.Meter;
            AddRivalry(r, add);
            bool crossed = before / Balance.RivalryLogStep != r.Meter / Balance.RivalryLogStep;
            if (crossed && r.Meter < Balance.RivalryGrudgeAt) // every second meeting would be noise
                Log("RIVALRY", Flavor.Compose("career.rivalry", new Dictionary<string, string> { ["name"] = _s.Player.Name, ["opponent"] = opp.Name }) + " Rivalry heat: " + r.Meter + " of " + Balance.RivalryMax + ".");
            AddNotable("rivalry:" + opp.Id);

            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamEvents, 31);
            if (r.Meter >= Balance.HandshakeEventMinMeter && !r.GrudgeAvailable && rng.NextDouble() < Balance.HandshakeEventChance && _s.Events.Count < Balance.MaxPendingEvents
                && EventAllowed("handshake", Balance.HandshakeCooldownWeeks, Balance.HandshakeLifetime) && EventAllowed("handshake:" + opp.Id, 0, 1))
            {
                NoteEvent("handshake");
                NoteEvent("handshake:" + opp.Id);
                AddEvent(CareerEventKind.RivalHandshake, "A Hand Extended", Flavor.Compose("event.handshake", new Dictionary<string, string> { ["opponent"] = opp.Name }),
                    new[] { Opt("Shake it", "-" + Balance.RivalryHandshake + " rivalry. Respect earned."), Opt("Walk away", "The heat stays.") }, 1, opp.Id);
            }
        }

        // ------------------------------------------------------------------ titles

        void ResolveTitle(PendingMatch pm, MatchRecord rec, bool won, double stars)
        {
            var t = _s.World.Title(pm.TitleId);
            if (t == null) return;
            var p = _s.Player;
            if (pm.PlayerIsChampion)
            {
                var reign = CurrentReign(t.Id);
                bool farewell = t.Id == _s.FarewellTitleId || t.Id == _s.FarewellTagTitleId;
                if (t.Id == _s.FarewellTitleId) _s.FarewellTitleId = "";
                if (t.Id == _s.FarewellTagTitleId) _s.FarewellTagTitleId = "";
                if (won && farewell)
                {
                    if (reign != null) { reign.Defenses++; reign.EndWeek = _s.Week; }
                    _s.World.VacateTitle(t);
                    t.Vacated = false; // handed over in the ring, not dropped in a drawer
                    rec.TitleChanged = true;
                    AddPrestige(Balance.PrestigeTitleDefense + Balance.FarewellPrestige);
                    AddPopularity(Balance.FarewellPopularity);
                    Log("TITLE_HANDOVER", "One last defence against " + pm.OpponentName + " (" + StarText(stars) + "), then " + p.Name + " lays the " + t.Name + " down in the ring and leaves as champion");
                }
                else if (won)
                {
                    int delta = TitleLogic.ApplyDefense(t, stars, pm.OpponentPopularity);
                    if (reign != null) { reign.Defenses++; reign.PeakPrestige = Math.Max(reign.PeakPrestige, t.Prestige); }
                    AddPrestige(Balance.PrestigeTitleDefense);
                    Log("TITLE_DEFENSE", "Retained the " + t.Name + " vs " + pm.OpponentName + " (" + StarText(stars) + ") | title prestige " + t.Prestige + " (" + (delta >= 0 ? "+" : "") + delta + ")");
                }
                else
                {
                    if (reign != null) reign.EndWeek = _s.Week;
                    rec.TitleChanged = true;
                    if (t.IsTag) _s.LastTagTitleShotWeek = _s.Week; else _s.LastTitleShotWeek = _s.Week; // no instant rematch
                    t.ChampionIsPlayer = false;
                    t.Vacated = true; // losing sets the vacated flag: the next reign starts lower
                    if (t.IsTag) { if (_s.CurrentTagTitleId == t.Id) _s.CurrentTagTitleId = ""; } else if (_s.CurrentTitleId == t.Id) _s.CurrentTitleId = "";
                    var opp = _s.World.Npc(pm.OpponentId);
                    if (opp != null) _s.World.CrownNpc(t, _s.Week, opp.Id); else _s.World.VacateTitle(t);
                    Log("TITLE_LOSS", "Lost the " + t.Name + " to " + pm.OpponentName + " (" + StarText(stars) + ")");
                }
                return;
            }
            if (!won) { Log("TITLE_SHOT", "Fell short against " + pm.OpponentName + " for the " + t.Name + " (" + StarText(stars) + ")"); return; }

            // New champion
            if (!t.Vacant && !t.ChampionIsPlayer) t.Vacated = false;
            TitleLogic.CrownPlayer(t, t.IsTag ? p.Name + " & " + _s.Partner.Name : p.Name, _s.Week);
            if (!t.IsTag) _s.Offers.RemoveAll(o => o.Kind == OfferKind.Contract && o.Tier > p.Tier);
            rec.TitleChanged = true;
            if (t.IsTag) _s.CurrentTagTitleId = t.Id; else _s.CurrentTitleId = t.Id;
            _s.TitleReigns.Add(new TitleReign { TitleId = t.Id, TitleName = t.Name, Tier = t.Tier, StartWeek = _s.Week, StartPrestige = t.Prestige, PeakPrestige = t.Prestige, IsTag = t.IsTag });
            p.TitlesWon++;
            p.Legacy += Balance.LegacyPerTitle;
            AddPopularity(Balance.TitleWinPopularity);
            AddPrestige(Balance.PrestigeTitleWin);
            AddNotable("champion:T" + t.Tier + ":" + t.Id);
            var slots = CareerSlots(); slots["title"] = t.Name;
            Log("TITLE_WIN", "Won the " + t.Name + " vs " + pm.OpponentName + " (" + StarText(stars) + ") | " + Flavor.Compose("career.title_win", slots));
            _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = t.Tier, Kind = "player_title", Headline = News.Compose("news.player_title", slots) });
            _milestones.TryAward(MilestoneType.FirstTitle, t.Name);
        }

        TitleReign CurrentReign(string titleId)
        {
            for (int i = _s.TitleReigns.Count - 1; i >= 0; i--)
                if (_s.TitleReigns[i].TitleId == titleId && _s.TitleReigns[i].EndWeek < 0) return _s.TitleReigns[i];
            return null;
        }

        /// <summary>Relinquish all player-held titles (tier change, injury, fall, retirement). Sets the vacated flag.</summary>
        /// <summary>Signing somewhere bigger as champion: the belt is not dropped, it gets one last defence.</summary>
        void KeepBeltForFarewell()
        {
            foreach (bool tag in new[] { false, true })
            {
                string id = tag ? _s.CurrentTagTitleId : _s.CurrentTitleId;
                var t = string.IsNullOrEmpty(id) ? null : _s.World.Title(id);
                if (t == null || !t.ChampionIsPlayer) continue;
                if (tag) { _s.FarewellTagTitleId = t.Id; _s.CurrentTagTitleId = ""; }
                else { _s.FarewellTitleId = t.Id; _s.CurrentTitleId = ""; }
                Log("FAREWELL", "Before you go: " + PresetWrestlers.Promotion(t.PromotionId).Name + " wants the " + t.Name + " defended one last time.");
            }
        }

        PendingMatch PlanFarewell(Random rng)
        {
            var t = string.IsNullOrEmpty(_s.FarewellTitleId) ? null : _s.World.Title(_s.FarewellTitleId);
            if (t != null && t.ChampionIsPlayer)
            {
                var pm = PlanTitleMatch(t, rng, true, "Farewell defence");
                if (pm == null) VacatePlayerTitles("moved on");
                return pm;
            }
            _s.FarewellTitleId = "";
            var team = string.IsNullOrEmpty(_s.FarewellTagTitleId) ? null : _s.World.Title(_s.FarewellTagTitleId);
            if (team == null || !team.ChampionIsPlayer) { _s.FarewellTagTitleId = ""; return null; }
            var tag = PlanTagMatch(rng, PresetWrestlers.Promotion(team.PromotionId), team);
            // (a team that has split up, or a partner who is hurt, cannot defend anything)
            if (tag == null || !team.ChampionIsPlayer) { VacatePlayerTitles("moved on"); return null; }
            tag.PlayerIsChampion = true;
            return tag;
        }

        void VacatePlayerTitles(string why, bool keepFarewell = false)
        {
            foreach (var id in new[] { _s.CurrentTitleId, _s.CurrentTagTitleId, keepFarewell ? "" : _s.FarewellTitleId, keepFarewell ? "" : _s.FarewellTagTitleId })
            {
                if (string.IsNullOrEmpty(id)) continue;
                var t = _s.World.Title(id);
                if (t != null && t.ChampionIsPlayer)
                {
                    _s.World.VacateTitle(t);
                    var reign = CurrentReign(id);
                    if (reign != null) reign.EndWeek = _s.Week;
                    Log("TITLE_VACATED", t.Name + " vacated (" + why + ")");
                }
            }
            _s.CurrentTitleId = ""; _s.CurrentTagTitleId = "";
            if (!keepFarewell) { _s.FarewellTitleId = ""; _s.FarewellTagTitleId = ""; }
        }

        // ------------------------------------------------------------------ tournaments

        void ResolveTournament(PendingMatch pm, bool won)
        {
            var ts = _s.Tournament;
            ts.MatchesPlayed++;
            bool champion = false, out_ = false;
            if (ts.RoundRobin)
            {
                if (ts.InFinal) { if (won) champion = true; else out_ = true; }
                else
                {
                    if (won) ts.Wins++; else ts.Losses++;
                    if (ts.MatchesPlayed >= Balance.RoundRobinBlockMatches)
                    {
                        if (ts.Wins >= Balance.RoundRobinFinalWins) { ts.InFinal = true; Log("TOURNAMENT", "Won the block in " + The(ts.Name) + " (" + ts.Wins + "-" + ts.Losses + "): on to the final"); }
                        else out_ = true;
                    }
                }
            }
            else
            {
                if (!won) out_ = true;
                else { ts.Round++; if (ts.Round >= Balance.BracketRounds) champion = true; }
            }
            if (out_)
            {
                ts.Active = false;
                Log("TOURNAMENT", "Eliminated from " + The(ts.Name) + " by " + pm.OpponentName);
            }
            if (champion)
            {
                ts.Active = false;
                var p = _s.Player;
                AddNotable("tournament:T" + ts.Tier + ":" + ts.Name);
                AddPrestige(Balance.PrestigeTournamentWin);
                AddPopularity(Balance.TournamentWinPopularity);
                p.Legacy += Balance.LegacyPerTournament;
                var promo = _s.World.Promotion(ts.PromotionId);
                if (promo != null) promo.LastTournamentWinner = p.Name;
                Log("TOURNAMENT_WIN", "Won " + The(ts.Name) + "! Final vs " + pm.OpponentName);
                var t = _s.World.TopTitle(ts.PromotionId);
                if (t != null && !t.ChampionIsPlayer && _s.Offers.Count < Balance.MaxConcurrentOffers)
                    MakeTitleShotOffer(t, BookingKind.TitleShot, "Tournament winner's title shot: " + t.Name);
            }
        }

        // ------------------------------------------------------------------ tag partner

        void ResolvePartner(PendingMatch pm, MatchResult result, bool won)
        {
            var pt = _s.Partner;
            if (!pt.Active) return;
            bool taggedIn = false;
            foreach (var e in result.Events)
                if ((e.Type == MatchEventType.Tag || e.Type == MatchEventType.HotTag) && e.Actor == 0) { taggedIn = true; break; }
            if (won) { pt.Trust = Math.Min(100, pt.Trust + Balance.PartnerTrustWin); pt.SharedWins++; }
            else { pt.Trust = Math.Max(0, pt.Trust - (taggedIn ? Balance.PartnerTrustLoss : Balance.PartnerTrustLossNoTag)); pt.SharedLosses++; }

            if (pt.Trust <= Balance.PartnerBetrayalTrust)
            {
                // Betrayal becomes a rivalry.
                var npc = _s.World.Npc(pt.NpcId);
                Log("BETRAYAL", pt.Name + " turns on you after the bell! A new rivalry begins.");
                if (npc != null)
                {
                    var r = GetOrCreateRivalry(npc.Id, npc.Name);
                    r.FromBetrayal = true; r.HasHistory = true;
                    AddRivalry(r, Balance.BetrayalRivalryHeat);
                }
                int b = pt.Betrayals + 1;
                SetPartner(new TagPartnerState { Betrayals = b });
                if (_s.Stable.Active && _s.Stable.MemberIds.Contains(pt.NpcId))
                {
                    _s.Stable.LastTurnName = pt.Name;
                    _s.Stable.Betrayals++;
                    EndStable(pt.Name + " takes " + _s.Stable.Name + " with them. You're out.", "Thrown out of " + _s.Stable.Name);
                }
                return;
            }
            if (pt.Trust >= Balance.PartnerLoyalTrust && !pt.LoyalRunOffered)
            {
                pt.LoyalRunOffered = true;
                Log("PARTNER", pt.Name + " is all in: a tag-title run is on the table");
            }
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamMatch, 17);
            if (rng.NextDouble() < Balance.PartnerInjuryChance)
            {
                pt.InjuredWeeks = Balance.PartnerInjuryWeeks;
                pt.CarryArc = true;
                Log("PARTNER", pt.Name + " is injured: time to carry the team (" + Balance.PartnerInjuryWeeks + " weeks)");
            }
            if (pm.IsTitleMatch) { _s.LastTagTitleShotWeek = _s.Week; if (!won) pt.LoyalRunOffered = false; }
        }

        // ------------------------------------------------------------------ marked man

        void MarkedManAfterMatch(PendingMatch pm, bool won)
        {
            var mm = _s.MarkedMan;
            var p = _s.Player;
            if (pm.IsMarkedManMatch && mm.MatchesRemaining > 0) mm.MatchesRemaining--;
            if (!won)
            {
                if (mm.Active) { ClearMarkedMan("lost a match"); }
                return;
            }
            if (!mm.Active && !mm.TriggeredThisStint && p.TierWinStreak >= Balance.MarkedManStreak && pm.Tier == p.Tier)
            {
                mm.Active = true;
                mm.TriggeredThisStint = true;
                mm.Tier = p.Tier;
                mm.StartWeek = _s.Week;
                mm.MatchesRemaining = Balance.MarkedManMatches;
                mm.OfferBlocksRemaining = Balance.MarkedManOfferBlocks;
                Log("MARKED_MAN", Balance.MarkedManStreak + " straight wins: you're a marked man. Tougher opponents for " + Balance.MarkedManMatches + " matches.");
            }
        }

        void ClearMarkedMan(string why)
        {
            var mm = _s.MarkedMan;
            mm.Active = false;
            mm.MatchesRemaining = 0;
            mm.OfferBlocksRemaining = 0;
            Log("MARKED_MAN", "No longer a marked man (" + why + ")");
        }

        /// <summary>Rebuild a match for Career History replay: same config + seed + recorded interventions.</summary>
        public MatchSimulator BuildReplay(int matchIndex)
        {
            var rec = _s.MatchHistory[matchIndex];
            var sim = new MatchSimulator(rec.Config);
            foreach (var iv in rec.Interventions) sim.ScheduleIntervention(iv.Tick, iv.Team, iv.Kind, iv.Arg);
            return sim;
        }
    }
}
