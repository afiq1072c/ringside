using System;
using System.Collections.Generic;
using Ringside.World;

namespace Ringside.Career
{
    public sealed partial class CareerManager
    {
        // ------------------------------------------------------------------ offers

        bool HasOfferFrom(string promotionId, BookingKind? kind = null)
        {
            foreach (var o in _s.Offers)
                if (o.PromotionId == promotionId && (kind == null || o.Booking == kind.Value)) return true;
            return false;
        }

        bool OnCooldown(string promotionId)
        {
            foreach (var c in _s.Cooldowns) if (c.PromotionId == promotionId && c.UntilWeek > _s.Week) return true;
            return false;
        }

        /// <summary>Adds an offer with a 1–2 week expiry. Enforces the max-3 cap. Returns null when full.</summary>
        Offer AddOffer(Offer o, Random rng)
        {
            if (_s.YoungLion.Active || _s.Excursion.Active) return null; // the dojo (or the tour) books its own
            if (_s.Offers.Count >= Balance.MaxConcurrentOffers) return null;
            o.Id = NextId("offer");
            o.CreatedWeek = _s.Week;
            if (o.ExpiresWeek <= 0) o.ExpiresWeek = _s.Week + rng.Next(Balance.OfferExpiryMinWeeks, Balance.OfferExpiryMaxWeeks + 1);
            _s.Offers.Add(o);
            if (!o.IsSafetyNet) Log("OFFER", o.Headline + " (" + o.PromotionName + ")"); // the spot show is nearly always there
            return o;
        }

        static readonly string[] IndiePitches =
        {
            "A one-off date. Gas money and reps.",
            "Somebody cancelled. The spot is yours if you can drive tonight.",
            "Folding chairs, a raffle and a real ring.",
            "The promoter pays in cash and hot dogs.",
            "A small crowd that will remember a good one.",
            "Bring your own gear. Bring your own tape.",
            "A school gym fundraiser. Keep it loud and clean.",
        };

        Offer MakeTitleShotOffer(TitleState t, BookingKind kind, string headline)
        {
            if (Stablemate(t.ChampionId) || HeldBack(t.ChampionId, true)) return null;
            var pd = PresetWrestlers.Promotion(t.PromotionId);
            return AddOffer(new Offer
            {
                Kind = OfferKind.Booking, Booking = kind, PromotionId = pd.Id, PromotionName = pd.Name, Tier = pd.Tier, DifficultyTier = pd.Tier,
                Stakes = Ringside.Sim.Stakes.Title, OpponentId = t.ChampionId, OpponentName = t.Vacant ? "Top contender" : t.ChampionName,
                Pay = Balance.TierPay[pd.Tier] * 2, Stipulation = t.ChampionId == _s.Rival.NpcId ? Ringside.Sim.MatchStipulation.Standard : TitleRules(pd.Tier, Balance.IronManTitleShotChance, Balance.TwoFallsTitleShotChance, 61), Headline = headline, Description = "A shot at the " + t.Name + ". Winner walks out champion.",
            }, CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamOffers, 13));
        }

        void ExpireOffers()
        {
            // An earned shot lapses if you leave the promotion or win a title some other way, and waits while you are hurt.
            _s.Offers.RemoveAll(x => x.Earned && (x.PromotionId != _s.HomePromotionId || !string.IsNullOrEmpty(_s.CurrentTitleId)));
            if (IsInjured) foreach (var x in _s.Offers) if (x.Earned && x.ExpiresWeek <= _s.Week) x.ExpiresWeek = _s.Week + 1;
            var expired = _s.Offers.FindAll(x => x.ExpiresWeek <= _s.Week);
            foreach (var o in expired)
            {
                if (!_s.Offers.Remove(o)) continue;
                if (!o.IsSafetyNet) Log("OFFER_EXPIRED", o.Headline);
                Missed("offer", "Offer expired: " + o.Headline);
                if (o.IsReSign) Release("let the " + o.PromotionName + " deal lapse");
            }
            RefreshTitleOffers();
        }

        /// <summary>A title shot is at the belt, not the man who held it when it was offered.</summary>
        internal void RefreshTitleOffers()
        {
            for (int i = _s.Offers.Count - 1; i >= 0; i--)
            {
                var o = _s.Offers[i];
                if (o.Booking != BookingKind.TitleShot && o.Booking != BookingKind.ProveItTitleShot && o.Booking != BookingKind.TagTitleShot) continue;
                var t = o.Booking == BookingKind.TagTitleShot ? _s.World.TagTitle(o.PromotionId) : _s.World.TopTitle(o.PromotionId);
                if (t == null) continue;
                if (t.ChampionIsPlayer || Stablemate(t.ChampionId)) { _s.Offers.RemoveAt(i); continue; }
                if (!o.IsTag) o.OpponentId = t.ChampionId;
                o.OpponentName = t.Vacant ? "Top contender" : t.ChampionName;
            }
        }

        /// <summary>
        /// Offers: (a) qualified AND (b) per-tier roll AND (c) no pending offer from that promotion. Max 3, 1–2 week expiry.
        /// The SAFETY NET fires ONLY when zero offers exist.
        /// </summary>
        void GenerateOffers(Random rng)
        {
            var p = _s.Player;
            var prog = GetTierProgress();

            // Next-tier contracts (higher tiers send offers when you qualify).
            if (prog.Qualified && !prog.AtTop && InForm && !ReignJustStarted())
            {
                foreach (var pd in PresetWrestlers.PromotionsAt(p.Tier + 1))
                {
                    if (_s.Offers.Count >= Balance.MaxConcurrentOffers) break;
                    if (!pd.OffersContracts || HasOfferFrom(pd.Id) || OnCooldown(pd.Id)) continue;
                    if (rng.NextDouble() >= Balance.OfferRate[pd.Tier]) continue;
                    if (_s.MarkedMan.Active && _s.MarkedMan.OfferBlocksRemaining > 0)
                    {
                        _s.MarkedMan.OfferBlocksRemaining--;
                        Log("MARKED_MAN", pd.Name + "'s offer was blocked: the locker room wants you humbled first");
                        continue;
                    }
                    AddContractOffer(pd, rng, false);
                }
            }
            // Lateral move at the same tier (rare).
            if (p.Tier >= 1 && rng.NextDouble() < Balance.LateralOfferRate)
                foreach (var pd in PresetWrestlers.PromotionsAt(p.Tier))
                    if (pd.Id != _s.HomePromotionId && pd.OffersContracts && !HasOfferFrom(pd.Id) && !OnCooldown(pd.Id)) { AddContractOffer(pd, rng, false); break; }

            var home = PresetWrestlers.Promotion(_s.HomePromotionId);
            if (!IsInjured)
            {
                // Grudge: unlocked at 100, one-time.
                foreach (var r in _s.Rivalries)
                {
                    if (!r.GrudgeAvailable || InFeudWith(r.OpponentId) || Stablemate(r.OpponentId) || HasBooking(BookingKind.Grudge, r.OpponentId)) continue;
                    var npc = _s.World.Npc(r.OpponentId);
                    if (npc == null || npc.Retired || (StoryRunning && npc.Id == _s.Rival.NpcId)) continue; // that one is settled on the last night
                    var pd = PresetWrestlers.Promotion(npc.PromotionId) ?? home;
                    AddOffer(new Offer
                    {
                        Kind = OfferKind.Booking, Booking = BookingKind.Grudge, PromotionId = home.Id, PromotionName = home.Name, Tier = p.Tier, DifficultyTier = npc.Tier,
                        Stakes = Ringside.Sim.Stakes.Grudge, OpponentId = npc.Id, OpponentName = npc.Name, Pay = Balance.TierPay[p.Tier] * 2,
                        Stipulation = npc.Id == _s.Rival.NpcId ? Ringside.Sim.MatchStipulation.Standard : GrudgeRules(p.Tier, 62), Headline = "GRUDGE MATCH vs " + npc.Name, Description = "One time only. Settle it for good.", ExpiresWeek = _s.Week + Balance.OfferExpiryMaxWeeks,
                    }, rng);
                }
                // Title shot when #1 contender.
                if (IsContender() && _s.Week - _s.LastTitleShotWeek >= Balance.TitleShotCooldownWeeks && !HasBooking(BookingKind.TitleShot, null) && rng.NextDouble() < Balance.TitleShotOfferRate)
                {
                    var t = _s.World.TopTitle(home.Id);
                    if (t != null && !t.ChampionIsPlayer) MakeTitleShotOffer(t, BookingKind.TitleShot, "Title shot: " + t.Name);
                }
                // Loyal partner: tag-title run.
                if (_s.Partner.Active && _s.Partner.LoyalRunOffered && _s.Partner.InjuredWeeks <= 0 && _s.Week - _s.LastTagTitleShotWeek >= Balance.TitleShotCooldownWeeks && string.IsNullOrEmpty(_s.CurrentTagTitleId) && !HasBooking(BookingKind.TagTitleShot, null) && rng.NextDouble() < Balance.TagTitleShotOfferRate)
                {
                    var t = _s.World.TagTitle(home.Id);
                    if (t != null && t.ChampionId != _s.Partner.NpcId && t.PartnerId != _s.Partner.NpcId && !Stablemate(t.ChampionId) && !Stablemate(t.PartnerId))
                        AddOffer(new Offer
                        {
                            Kind = OfferKind.Booking, Booking = BookingKind.TagTitleShot, PromotionId = home.Id, PromotionName = home.Name, Tier = home.Tier, DifficultyTier = home.Tier,
                            Stakes = Ringside.Sim.Stakes.Title, IsTag = true, OpponentName = t.ChampionName, Pay = Balance.TierPay[home.Tier] * 2,
                            Headline = "Tag title shot with " + _s.Partner.Name, Description = "You and " + _s.Partner.Name + " vs the " + t.Name + " champions.",
                        }, rng);
                }
                // THE COMEBACK IS A DIFFERENT GAME: old rivals resurface (second climb only).
                if (ComebackUnlocked)
                {
                    if (rng.NextDouble() < Balance.OldRivalOfferRate && _s.Week - _s.LastOldRivalWeek >= Balance.OldRivalGapWeeks && !HasBooking(BookingKind.OldRivalRematch, null))
                    {
                        var old = new List<RivalryRecord>();
                        foreach (var r in _s.Rivalries)
                        {
                            var npc = _s.World.Npc(r.OpponentId);
                            if (r.HasHistory && npc != null && _s.Week - r.LastWeek >= Balance.OldRivalAbsenceWeeks && !HeldBack(npc.Id) && !Stablemate(npc.Id) && !npc.Retired && npc.InjuredWeeks <= 0 && !npc.IsLegend) old.Add(r);
                        }
                        if (old.Count > 0)
                        {
                            var r = old[rng.Next(old.Count)];
                            var npc = _s.World.Npc(r.OpponentId);
                            _s.LastOldRivalWeek = _s.Week;
                            AddOffer(new Offer
                            {
                                Kind = OfferKind.Booking, Booking = BookingKind.OldRivalRematch, PromotionId = home.Id, PromotionName = home.Name, Tier = p.Tier, DifficultyTier = npc.Tier,
                                Stakes = Ringside.Sim.Stakes.Grudge, OpponentId = npc.Id, OpponentName = npc.Name, Pay = Balance.TierPay[p.Tier] * 2,
                                Headline = "Old rival resurfaces: " + npc.Name, Description = npc.Name + " remembers. A grudge rematch, " + r.PlayerWins + "-" + r.PlayerLosses + " all-time.",
                            }, rng);
                        }
                    }
                    if (rng.NextDouble() < Balance.ProveItOfferRate && string.IsNullOrEmpty(_s.CurrentTitleId) && !HasBooking(BookingKind.ProveItTitleShot, null) && _s.Week - _s.LastTitleShotWeek >= Balance.TitleShotCooldownWeeks)
                    {
                        var t = _s.World.TopTitle(home.Id);
                        if (t != null && !t.ChampionIsPlayer) MakeTitleShotOffer(t, BookingKind.ProveItTitleShot, "\"Prove it\" title shot: " + t.Name);
                    }
                }
                MaybeOfferDreamMatch(rng, home);
                // A retired legend of yours can come back as a rival.
                if (_s.HallOfFame.Count > 0 && p.Tier >= 1 && rng.NextDouble() < Balance.LegendReturnsOfferRate && !HasBooking(BookingKind.LegendReturns, null))
                {
                    var hof = _s.HallOfFame[rng.Next(_s.HallOfFame.Count)];
                    var legend = _s.World.Npc(hof.NpcId);
                    if (legend != null)
                        AddOffer(new Offer
                        {
                            Kind = OfferKind.Booking, Booking = BookingKind.LegendReturns, PromotionId = home.Id, PromotionName = home.Name, Tier = p.Tier, DifficultyTier = legend.Tier,
                            OpponentId = legend.Id, OpponentName = legend.Name, Pay = Balance.TierPay[p.Tier] * 3,
                            Headline = "The legend returns: " + legend.Name, Description = legend.Name + " laces up one more time, against you.",
                        }, rng);
                }
            }

            SafetyNet(rng);
        }

        /// <summary>
        /// The backup spot show: a side job, offered only when the desk is otherwise empty and not more than once in a few
        /// weeks, with a reason to take it (money when short, or somebody you have never met). Most weeks the answer is the
        /// company's own card. Also run at the end of the week, since a release can clear the list.
        /// </summary>
        void SafetyNet(Random rng)
        {
            var p = _s.Player;
            if (p.Tier > Balance.SpotShowMaxPlayerTier || _s.Offers.Count > 0 || IsInjured || _s.Week - _s.LastSpotShowWeek < Balance.SpotShowGapWeeks) return;
            int tier = Math.Min(Balance.SafetyNetMaxTier, p.Tier + 1);
            var pds = PresetWrestlers.PromotionsAt(tier);
            var pd = pds[rng.Next(pds.Count)];
            var opp = _s.World.Available(pd.Id);
            opp.RemoveAll(n => Stablemate(n.Id) || (_s.Partner.Active && n.Id == _s.Partner.NpcId));
            var strangers = opp.FindAll(n => Rivalry(n.Id) == null);
            bool broke = p.Money < Balance.TrainCost[p.Tier] * Balance.SpotShowBrokeWeeks;
            var pool = !broke && strangers.Count > 0 ? strangers : opp;
            var who = pool.Count > 0 ? pool[rng.Next(pool.Count)] : null;
            string reason = broke ? "Money is short, and this one pays double."
                : who != null && Rivalry(who.Id) == null ? "A new face: you have never met " + who.Name + "."
                : IndiePitches[_s.Week % IndiePitches.Length];
            var offer = AddOffer(new Offer
            {
                Kind = OfferKind.Booking, Booking = BookingKind.IndieSpot, IsSafetyNet = true, PromotionId = pd.Id, PromotionName = pd.Name, Tier = tier, DifficultyTier = tier,
                OpponentId = who != null ? who.Id : "", OpponentName = who != null ? who.Name : "a local hand", Pay = Balance.TierPay[tier] * (broke ? 2 : 1),
                Headline = "Indie spot show: " + pd.Name, Description = reason,
            }, rng);
            if (offer != null) _s.LastSpotShowWeek = _s.Week;
        }

        bool HasBooking(BookingKind kind, string opponentId)
        {
            foreach (var o in _s.Offers)
                if (o.Kind == OfferKind.Booking && o.Booking == kind && (opponentId == null || o.OpponentId == opponentId)) return true;
            return false;
        }

        /// <summary>A new champion is left alone to be one before anybody bigger calls (the belt is given up on leaving).</summary>
        bool ReignJustStarted()
        {
            if (string.IsNullOrEmpty(_s.CurrentTitleId)) return false;
            var reign = CurrentReign(_s.CurrentTitleId);
            if (reign == null) return false;
            // Nothing left to prove here: the calls come after a short reign.
            bool maxed = _s.Player.TierPopularity[_s.Player.Tier] >= Balance.MaxedPopularity;
            return _s.Week - reign.StartWeek < (maxed ? Balance.ReignBeforeCallsMaxedWeeks : Balance.ReignBeforeCallsWeeks)
                && reign.Defenses < (maxed ? 1 : Balance.ReignBeforeCallsDefenses);
        }

        void AddContractOffer(PromotionDef pd, Random rng, bool resign)
        {
            int weeks = rng.Next(Balance.ContractWeeksMin[pd.Tier], Balance.ContractWeeksMax[pd.Tier] + 1);
            int pay = Balance.TierPay[pd.Tier];
            if (ComebackUnlocked && _s.NotableHistory.Count > 0) pay = (int)(pay * Balance.VeteranPayMultiplier); // promoters pay better, expect more
            AddOffer(new Offer
            {
                Kind = OfferKind.Contract, PromotionId = pd.Id, PromotionName = pd.Name, Tier = pd.Tier, DifficultyTier = pd.Tier, ContractWeeks = weeks, Pay = pay, IsReSign = resign,
                Headline = (resign ? "Re-sign with " : "Contract: ") + pd.Name + " (" + weeks + " weeks)",
                Description = pd.Tier == 1 ? PromoterOf(pd) + " wants you on the card. Personally." : pd.Tier == 2 ? "TV exposure, sponsors and scrutiny." : "The big stage: media, politics, expectations.",
                ExpiresWeek = resign ? _s.Week + Balance.ReSignOfferWeeks : 0,
            }, rng);
        }

        // ------------------------------------------------------------------ accepting

        void DoAccept(Offer o)
        {
            _s.Offers.Remove(o);
            Log("ACCEPT", o.Headline);
            if (o.Kind == OfferKind.Booking)
            {
                if (o.Booking == BookingKind.TournamentSlot) { _s.TournamentInvite = o.PromotionId; return; }
                if (o.Booking == BookingKind.DreamMatch) { StartDreamMatch(o); return; }
                _ctx.Booking = o;
                _s.Player.Money += o.Pay;
                return;
            }
            var p = _s.Player;
            var c = _s.Contract;
            if (c.Active && c.WeeksRemaining > 0 && c.PromotionId != o.PromotionId)
            {
                // Breaking early: prestige hit + cooldown with that promotion.
                AddPrestige(-Balance.ContractBreakPrestigeHit);
                _s.Cooldowns.Add(new PromotionCooldown { PromotionId = c.PromotionId, UntilWeek = _s.Week + Balance.ContractBreakCooldownWeeks });
                Log("CONTRACT_BREAK", "Broke the " + PresetWrestlers.Promotion(c.PromotionId).Name + " deal with " + c.WeeksRemaining + " weeks left: -" + Balance.ContractBreakPrestigeHit + " prestige, " + Balance.ContractBreakCooldownWeeks + "-week cooldown");
            }
            Sign(PresetWrestlers.Promotion(o.PromotionId), o.ContractWeeks, o.Pay, false);
            Log("SIGN", "Signed with " + o.PromotionName + " for " + o.ContractWeeks + " weeks");
            if (o.Tier != p.Tier) ChangeTier(o.Tier, "signed with " + o.PromotionName);
        }

        void Sign(PromotionDef pd, int weeks, int pay, bool softLanding)
        {
            if (pd == null || !pd.OffersContracts)
            {
                _s.Contract = new Contract();
                _s.HomePromotionId = pd != null ? pd.Id : "backyard";
                return;
            }
            _s.Contract = new Contract { Active = true, PromotionId = pd.Id, Tier = pd.Tier, WeeksTotal = weeks, WeeksRemaining = weeks, PayPerWeek = pay, StartWeek = _s.Week, SoftLanding = softLanding };
            _s.HomePromotionId = pd.Id;
            // Offers from your own promotion, stale re-sign offers and lower-tier deals are moot now.
            _s.Offers.RemoveAll(x => x.Kind == OfferKind.Contract && (x.PromotionId == pd.Id || x.IsReSign || x.Tier < pd.Tier));
        }

        void ContractTick()
        {
            var c = _s.Contract;
            if (!c.Active) return;
            _s.Player.Money += c.PayPerWeek;
            if (c.WeeksRemaining <= 0) return; // waiting on a re-sign decision
            c.WeeksRemaining--;
            if (c.WeeksRemaining > 0) return;
            var pd = PresetWrestlers.Promotion(c.PromotionId);
            bool performing = _s.Player.TierPopularity[c.Tier] >= Balance.ReSignPopularity || c.WinsUnderContract >= Balance.ReSignMinWins;
            if (performing && _s.Player.Tier == c.Tier)
            {
                // Re-offer always gets a slot: drop the weakest offer if full.
                if (_s.Offers.Count >= Balance.MaxConcurrentOffers)
                {
                    Offer worst = null;
                    foreach (var o in _s.Offers) if (worst == null || OfferScore(o) < OfferScore(worst)) worst = o;
                    _s.Offers.Remove(worst);
                }
                Log("CONTRACT_EXPIRY", pd.Name + " deal is up. They want you back.");
                AddContractOffer(pd, CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamOffers, 21), true);
            }
            else Release(pd.Name + " didn't re-sign you");
        }

        /// <summary>Release = SOFT FALL: drop a tier with a "released" narrative beat. Not a full Fall.</summary>
        void Release(string why)
        {
            var p = _s.Player;
            Log("RELEASE", "Released: " + why + ".");
            _s.Contract = new Contract();
            int target = Math.Max(0, p.Tier - 1);
            if (target != p.Tier) ChangeTier(target, "released");
            else SoftLand(target);
        }

        // ------------------------------------------------------------------ tiers

        /// <summary>Move to a tier (up via contracts; down via falls/releases: never more than one tier at a time).</summary>
        void ChangeTier(int newTier, string why)
        {
            var p = _s.Player;
            int old = p.Tier;
            if (newTier == old) return;
            if (newTier < old - 1) newTier = old - 1; // the floor is soft: max one tier drop
            if (newTier > old) KeepBeltForFarewell();
            VacatePlayerTitles("left Tier " + old, keepFarewell: newTier > old);
            if (_s.Tournament.Active) _s.Tournament.Active = false;
            if (_s.MarkedMan.Active) ClearMarkedMan("changed tiers");
            _s.MarkedMan.TriggeredThisStint = false;
            p.TierWinStreak = 0;
            _s.Fall.WeeksAtPeak = 0;
            int weeksAtOld = _s.Week - p.WeekEnteredTier;
            _s.LastChance = false;
            p.WeekEnteredTier = _s.Week;
            p.Tier = newTier;

            if (newTier > old)
            {
                bool first = !p.BeenThere[newTier];
                if (first) { p.FirstClimbWeeks[newTier] = weeksAtOld; p.BeenThere[newTier] = true; }
                else p.ReClimbWeeks[newTier] = weeksAtOld;
                p.HighestTier = Math.Max(p.HighestTier, newTier);
                p.TierPopularity[newTier] = first ? Balance.TierDebutPopularity : Math.Max(Balance.TierDebutPopularityBeenThere, Math.Min(p.TierPopularity[newTier], Balance.TierDebutPopularityBeenThere));
                _ctx.TierDebut = true;
                Log("TIER_UP", "Tier " + old + " -> " + newTier + " (" + why + ") after " + weeksAtOld + " weeks" + (first ? " [first climb]" : " [re-climb, Been There]"));
                var slots = CareerSlots();
                slots["promotion"] = PresetWrestlers.Promotion(_s.HomePromotionId)?.Name ?? "";
                _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = newTier, Kind = "player_tier", Headline = News.Compose("news.player_tier", slots) });
                QueueTierIntro(newTier);
                if (_s.IsComebackClimb && newTier >= _s.ComebackTargetTier)
                {
                    _s.IsComebackClimb = false;
                    Log("COMEBACK", Flavor.Compose("career.comeback", CareerSlots()));
                    _milestones.TryAward(MilestoneType.Comeback, p.Name + " is back at Tier " + newTier);
                }
                // The rival never falls behind by more than a tier when you climb.
            }
            else
            {
                Log("TIER_DOWN", "Tier " + old + " -> " + newTier + " (" + why + ")");
                p.TierPopularity[newTier] = Balance.FallLandingPopularity;
                SoftLand(newTier);
                // Offers above the next rung are void.
                _s.Offers.RemoveAll(o => o.Kind == OfferKind.Contract && o.Tier > newTier + 1);
            }
            // Bookings at the old tier are void.
            _s.Offers.RemoveAll(o => o.Kind == OfferKind.Booking && !o.IsSafetyNet && o.Tier != newTier && _ctx?.Booking != o);
        }

        /// <summary>After a drop/release: a promotion at the landing tier picks you up on a short deal (backyard needs no deal).</summary>
        void SoftLand(int tier)
        {
            var c = _s.Contract;
            if (c.Active && c.Tier == tier) return;
            var pds = PresetWrestlers.PromotionsAt(tier);
            PromotionDef pick = null;
            foreach (var pd in pds) if (!OnCooldown(pd.Id) && !pd.IsAntagonist) { pick = pd; break; }
            if (pick == null) pick = pds[0];
            Sign(pick, Balance.SoftLandingContractWeeks, Balance.TierPay[tier], true);
            if (pick.OffersContracts) Log("SIGN", pick.Name + " picks you up on a " + Balance.SoftLandingContractWeeks + "-week deal");
        }
    }
}
