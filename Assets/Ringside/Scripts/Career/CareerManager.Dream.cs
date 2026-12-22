using System;
using System.Collections.Generic;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// DREAM MATCH: at Tier 3, late in a career, an occasional marquee booking against a Hall of Fame legend or one of the
    /// top names. Accepting it starts a build-up (hype, popularity); the match is booked one week later as the week's
    /// match, with a bigger payoff (gain multiplier, pay, legacy). Tunables: Balance.Dream.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        void MaybeOfferDreamMatch(Random rng, PromotionDef home)
        {
            var p = _s.Player;
            var d = _s.Dream;
            if (p.Tier < Balance.MaxTier || d.Active || IsInjured || HasBooking(BookingKind.DreamMatch, null)) return;
            if (_s.Week - p.WeekEnteredTier < Balance.DreamMatchMinWeeksAtTier3) return;
            if (_s.Week - d.LastWeek < Balance.DreamMatchCooldownWeeks) return;
            if (_s.Fall.Stage != FallStage.None || _s.FinalRun.Active || _s.Tournament.Active) return;
            if (rng.NextDouble() >= Balance.DreamMatchOfferRate) return;
            var opp = PickDreamOpponent(rng, home);
            if (opp == null) return;
            bool legend = opp.IsLegend;
            AddOffer(new Offer
            {
                Kind = OfferKind.Booking, Booking = BookingKind.DreamMatch, PromotionId = home.Id, PromotionName = home.Name, Tier = p.Tier, DifficultyTier = Math.Max(p.Tier, opp.Tier),
                OpponentId = opp.Id, OpponentName = opp.Name, Pay = Balance.TierPay[p.Tier] * Balance.DreamMatchPayMultiplier, Stakes = Ringside.Sim.Stakes.Grudge,
                Headline = "DREAM MATCH vs " + opp.Name,
                Description = legend ? opp.Name + " has been waiting for this. One week of build-up, then the biggest night of the year."
                                     : "The fans have asked for it for years: " + opp.Name + ". One week of build-up, then the match.",
                ExpiresWeek = _s.Week + Balance.OfferExpiryMaxWeeks,
            }, rng);
        }

        NpcWrestler PickDreamOpponent(Random rng, PromotionDef home)
        {
            var pool = new List<NpcWrestler>();
            string partner = _s.Partner.Active ? _s.Partner.NpcId : "";
            foreach (var h in _s.HallOfFame)
            {
                if (h.NpcId == partner || Stablemate(h.NpcId)) continue;
                var n = _s.World.Npc(h.NpcId);
                if (n != null && n.InjuredWeeks <= 0) pool.Add(n);
            }
            if (pool.Count > 0 && rng.NextDouble() < 0.6) return pool[rng.Next(pool.Count)];
            var top = new List<NpcWrestler>();
            foreach (var n in _s.World.Available(home.Id)) if (!n.Retired && n.InjuredWeeks <= 0 && n.Id != _s.Rival.NpcId && n.Id != partner && !Stablemate(n.Id)) top.Add(n);
            top.Sort((a, b) => b.Popularity.CompareTo(a.Popularity));
            if (top.Count > 3) top.RemoveRange(3, top.Count - 3);
            if (top.Count > 0) return top[rng.Next(top.Count)];
            return pool.Count > 0 ? pool[rng.Next(pool.Count)] : null;
        }

        void StartDreamMatch(Offer o)
        {
            var d = _s.Dream;
            d.Active = true; d.OpponentId = o.OpponentId; d.OpponentName = o.OpponentName;
            d.MatchWeek = _s.Week + Balance.DreamMatchBuildUpWeeks;
            AddPopularity(Balance.DreamMatchBuildUpPopularity);
            var r = Rivalry(o.OpponentId);
            if (r != null) AddRivalry(r, 10);
            Log("DREAM_BUILDUP", "The build-up begins: dream match vs " + o.OpponentName + " in " + Balance.DreamMatchBuildUpWeeks + " week(s)");
        }

        /// <summary>The dream match as this week's match, or null (not due yet, or cancelled).</summary>
        PendingMatch PlanDreamMatch(Random rng, PromotionDef pd)
        {
            var d = _s.Dream;
            if (!d.Active || _s.Week < d.MatchWeek) return null;
            var opp = _s.World.Npc(d.OpponentId);
            if (opp == null || opp.Retired && !opp.IsLegend || _s.Week > d.MatchWeek + Balance.DreamMatchGiveUpWeeks || _s.Player.Tier < Balance.MaxTier)
            {
                Log("DREAM_MATCH", "The dream match fell through.");
                d.Active = false; d.LastWeek = _s.Week;
                return null;
            }
            if (opp.InjuredWeeks > 0) return null; // wait for the opponent to heal
            var pm = PlanSingles(rng, pd, opp, Ringside.Sim.Stakes.Grudge, MatchKind.Singles, "Dream match");
            pm.IsDreamMatch = true; pm.LegendMatch = opp.IsLegend;
            pm.IsGrudge = false; // grudge-sized stakes, but not a grudge: it must not be billed as one or settle a feud
            SetMoment(pm, "Dream match");
            return pm;
        }

        void AfterDreamMatch(PendingMatch pm, bool won)
        {
            var p = _s.Player;
            var d = _s.Dream;
            d.Active = false; d.LastWeek = _s.Week; d.Count++;
            p.Money += Balance.TierPay[p.Tier] * Balance.DreamMatchPayMultiplier;
            p.Legacy += Balance.DreamMatchLegacy + (won ? Balance.DreamMatchLegacyWin : 0);
            AddNotable("dream:" + pm.OpponentId + (won ? ":won" : ":lost"));
            Log("DREAM_MATCH", "Dream match " + (won ? "won" : "lost") + " vs " + pm.OpponentName + ". The payoff: money and legacy either way.");
        }
    }
}
