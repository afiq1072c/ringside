using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// The biggest company does not keep the same faces for ever: every so often somebody leaves and somebody arrives,
    /// best of all somebody the player beat on the way up. Tunables: Balance.Turnover.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        static readonly string[] SendOffs =
        {
            "{0} takes off the boots in the middle of the ring and leaves them there.",
            "{0} has one last match, shakes every hand and walks out to a standing house.",
            "{0} retires: \"I wanted to go while it still hurt to leave.\"",
        };

        void TurnoverWeek()
        {
            if (_s.Week < Balance.TurnoverFromWeek || _s.Week - _s.LastTurnoverWeek < Balance.TurnoverEveryWeeks || _s.Tournament.Active) return;
            var top = PresetWrestlers.PromotionsAt(Balance.MaxTier)[0];
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamEvents, 89);
            _s.LastTurnoverWeek = _s.Week;

            var roster = _s.World.RosterOf(top.Id);
            var leaving = roster.FindAll(CanLeave);
            if (leaving.Count > 0 && roster.Count >= Balance.RosterPerPromotion) Leave(Stalest(leaving, rng), top, rng);

            // One in for the one out, and two while the card is still too thin to go round.
            int room = Balance.TopRosterSize - _s.World.RosterOf(top.Id).Count;
            for (int i = 0; i < Math.Min(2, room); i++) Arrive(top, rng);
        }

        /// <summary>Nobody the story, a belt, the player's own life or a booking still needs.</summary>
        bool CanLeave(NpcWrestler n)
        {
            if (n.IsRival || n.IsLegend || n.Retired || n.Id == Feud.GrudgeId || n.Id == Feud.FriendId) return false;
            if (_s.Partner.Active && n.Id == _s.Partner.NpcId) return false;
            if (Feud.Active && n.Id == Feud.OpponentId) return false;
            if (_s.Stable.Active && (_s.Stable.MemberIds.Contains(n.Id) || _s.Stable.RivalIds.Contains(n.Id) || _s.Stable.LeaderId == n.Id)) return false;
            foreach (var t in _s.World.Titles) if (t.ChampionId == n.Id || t.PartnerId == n.Id) return false;
            foreach (var o in _s.Offers) if (o.OpponentId == n.Id) return false;
            return true;
        }

        /// <summary>The one the player has seen most of, with some chance for anybody.</summary>
        NpcWrestler Stalest(List<NpcWrestler> from, Random rng)
        {
            NpcWrestler pick = null;
            int best = -1;
            foreach (var n in from)
            {
                var r = Rivalry(n.Id);
                int score = (r == null ? 0 : r.PlayerWins + r.PlayerLosses) + Math.Max(0, n.Age - Balance.AgeDeclineStart) + rng.Next(Balance.TurnoverChanceSpread);
                if (score > best) { best = score; pick = n; }
            }
            return pick;
        }

        void Leave(NpcWrestler n, PromotionDef top, Random rng)
        {
            if (n.Age >= Balance.TurnoverRetireAge)
            {
                n.Retired = true;
                TurnoverNews(string.Format(SendOffs[rng.Next(SendOffs.Length)], n.Name), "retirement");
                return;
            }
            var below = PresetWrestlers.PromotionsAt(Balance.MaxTier - 1);
            var to = below[rng.Next(below.Count)];
            n.Tier = to.Tier; n.PromotionId = to.Id;
            WorldState.RecentreStats(n, Balance.OpponentStatBase[to.Tier]);
            TurnoverNews(n.Name + " leaves " + top.Name + " for " + to.Name + ".", "transfer");
        }

        void Arrive(PromotionDef top, Random rng)
        {
            // Every other arrival is somebody the player already beat lower down, when there is one.
            var known = (_s.Turnovers++ % 2 == 0) ? SomeoneBeaten(rng) : null;
            if (known != null)
            {
                var from = PresetWrestlers.Promotion(known.PromotionId);
                known.Tier = top.Tier; known.PromotionId = top.Id;
                known.Popularity = Math.Max(known.Popularity, Balance.TurnoverArrivalPopularity);
                WorldState.RecentreStats(known, Balance.OpponentStatBase[top.Tier]);
                // Somebody else fills the place left behind.
                if (_s.World.RosterOf(from.Id).Count < Balance.RosterPerPromotion)
                    _s.World.AddNpc(WorldState.FromTemplate(PresetWrestlers.Generate(rng, from.Tier), from.Tier, from.Id, false), rng);
                string line = known.Name + " made it: you beat them in " + from.Name + ", and now " + top.Name + " has signed them.";
                Log("WORLD", line);
                TurnoverNews(line, "debut");
                return;
            }
            var kid = WorldState.FromTemplate(PresetWrestlers.Generate(rng, top.Tier), top.Tier, top.Id, false);
            kid.Age = Balance.TurnoverYoungMinAge + rng.Next(Balance.YoungNameMaxAge - Balance.TurnoverYoungMinAge + 1);
            _s.World.AddNpc(kid, rng);
            TurnoverNews(kid.Name + ", " + kid.Age + ", signs with " + top.Name + ".", "debut");
        }

        /// <summary>Somebody from a smaller company the player has beaten: the longest ago first, roughly.</summary>
        NpcWrestler SomeoneBeaten(Random rng)
        {
            var found = new List<NpcWrestler>();
            foreach (var m in _s.MatchHistory)
            {
                if (!m.Won || m.Tier >= Balance.MaxTier) continue;
                var n = _s.World.Npc(m.OpponentId);
                if (n == null || n.Retired || n.IsLegend || n.IsRival || n.Tier >= Balance.MaxTier || n.Age >= Balance.TurnoverRetireAge || found.Contains(n) || !CanLeave(n)) continue;
                found.Add(n);
                if (found.Count >= Balance.TurnoverChanceSpread) break;
            }
            return found.Count > 0 ? found[rng.Next(found.Count)] : null;
        }

        void TurnoverNews(string headline, string kind) =>
            _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = Balance.MaxTier, Kind = kind, Headline = headline });
    }
}
