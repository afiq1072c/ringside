using System;
using System.Collections.Generic;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// Factions: the player can be invited into a stable, lead it, and be thrown out of it. A stable is the player plus two
    /// wrestlers, feuding with a two-man faction of its own. Stablemates are the tag partners; the other faction turns up
    /// across the ring more often. Uses its own RNG stream, so nothing else in the week changes its rolls.
    /// </summary>
    public sealed partial class CareerManager
    {
        static readonly string[] StableNames =
        {
            "The Night Shift", "Iron Society", "Los Vagabundos", "The Backroom", "Crown and Anchor",
            "Southside Union", "The Quiet Men", "Bad Weather", "Dead Letter Office", "The Lantern Club",
        };

        Random StableRng(int salt) => CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamEvents, salt);

        public bool InStable => _s.Stable.Active;

        /// <summary>Swap the tag partner. Tag belts belong to the team, so a new partner means they are given up.</summary>
        void SetPartner(TagPartnerState next)
        {
            string belt = _s.CurrentTagTitleId;
            if (!string.IsNullOrEmpty(belt) && next.NpcId != _s.Partner.NpcId)
            {
                var t = _s.World.Title(belt);
                if (t != null && t.ChampionIsPlayer)
                {
                    _s.World.VacateTitle(t);
                    var reign = CurrentReign(belt);
                    if (reign != null) reign.EndWeek = _s.Week;
                    Log("TITLE_VACATED", t.Name + " vacated (the team split)");
                }
                _s.CurrentTagTitleId = "";
            }
            _s.Partner = next;
        }

        bool Stablemate(string npcId) => _s.Stable.Active && _s.Stable.MemberIds.Contains(npcId);

        public string WrestlerName(string npcId) => _s.World.Npc(npcId)?.Name ?? "";

        /// <summary>The stablemate who speaks for the group: the leader, or the first member when the player leads.</summary>
        string StableFront()
        {
            var st = _s.Stable;
            if (!st.PlayerLeads && st.LeaderId != "") return WrestlerName(st.LeaderId);
            return st.MemberIds.Count > 0 ? WrestlerName(st.MemberIds[0]) : "";
        }

        Dictionary<string, string> StableSlots()
        {
            var st = _s.Stable;
            var d = CareerSlots();
            d["stable"] = st.Name;
            d["rivalStable"] = st.RivalName;
            d["leader"] = StableFront();
            d["member"] = "";
            foreach (var id in st.MemberIds) if (id != st.LeaderId) { d["member"] = WrestlerName(id); break; }
            if (d["member"] == "") d["member"] = d["leader"];
            return d;
        }

        void StableNews(string headline) => _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = _s.Player.Tier, Kind = "stable", Headline = headline });

        List<NpcWrestler> StableRecruits()
        {
            var st = _s.Stable;
            var l = _s.World.Available(_s.HomePromotionId);
            l.RemoveAll(n => n.IsRival || n.IsLegend || st.MemberIds.Contains(n.Id) || st.RivalIds.Contains(n.Id)
                             || (Rivalry(n.Id) != null && (Rivalry(n.Id).FromBetrayal || Rivalry(n.Id).GrudgeAvailable)));
            return l;
        }

        // ------------------------------------------------------------------ the week

        void StableWeek()
        {
            var st = _s.Stable;
            if (_s.YoungLion.Active || _s.Excursion.Active)
            {
                if (st.Active) EndStable("Time abroad. " + st.Name + " carries on without you.", null, "STABLE"); // parted friends: no break-up scene
                return;
            }
            if (!st.Active) { OfferStable(); return; }
            if (!KeepStableTogether()) return;

            var rng = StableRng(57);
            int weeks = _s.Week - st.JoinedWeek;
            if (st.Standing <= Balance.StableKickAt) { StableTurnsOnYou(); return; }
            // Jealousy: a member who outshines the leader is a problem.
            var leader = _s.World.Npc(st.LeaderId);
            if (!st.PlayerLeads && leader != null && weeks >= Balance.StableJealousyAfterWeeks
                && _s.Player.TierPopularity[_s.Player.Tier] >= leader.Popularity + Balance.StableJealousyGap && rng.NextDouble() < Balance.StableJealousyChance)
            { StableTurnsOnYou(); return; }
            if (weeks >= Balance.StableSourAfterWeeks && rng.NextDouble() < Balance.StableSourChance) { StableTurnsOnYou(); return; }
            if (!st.PlayerLeads && weeks >= Balance.StableLeadAfterWeeks && st.Standing >= Balance.StableLeadStanding
                && !HasEventOfKind(CareerEventKind.StableChallenge) && _s.Events.Count < Balance.MaxPendingEvents && rng.NextDouble() < Balance.StableLeadChance)
                AddEvent(CareerEventKind.StableChallenge, st.Name + ": Who Leads?", Flavor.Compose("stable.challenge", StableSlots()),
                    new[] { Opt("Take the lead", "You run " + st.Name + ". " + StableFront() + " may not take it well."), Opt("Stay loyal", "+" + Balance.StableLoyalStanding + " standing.") }, 1, st.LeaderId);
        }

        void OfferStable()
        {
            var st = _s.Stable;
            var p = _s.Player;
            if (p.Tier < 1 || p.Matches < Balance.StableMinMatches || _s.FinalRun.Active || IsInjured) return;
            if (_s.Week - st.LastWeek < Balance.StableCooldownWeeks || HasEventOfKind(CareerEventKind.StableInvite) || _s.Events.Count >= Balance.MaxPendingEvents) return;
            var rng = StableRng(53);
            if (rng.NextDouble() >= Balance.StableInviteChance) return;

            st.MemberIds.Clear(); st.RivalIds.Clear();
            var pool = StableRecruits();
            if (pool.Count < 4) return;
            pool.Sort((a, b) => b.Popularity.CompareTo(a.Popularity));
            var leader = pool[rng.Next(2)];
            pool.Remove(leader);
            st.LeaderId = leader.Id;
            st.MemberIds.Add(leader.Id);
            NpcWrestler Take() { var n = pool[rng.Next(pool.Count)]; pool.Remove(n); return n; }
            st.MemberIds.Add(Take().Id);
            st.RivalIds.Add(Take().Id);
            st.RivalIds.Add(Take().Id);
            int name = rng.Next(StableNames.Length);
            st.Name = StableNames[name];
            st.RivalName = StableNames[(name + 1 + rng.Next(StableNames.Length - 1)) % StableNames.Length];
            st.PlayerLeads = false;
            AddEvent(CareerEventKind.StableInvite, "An Invitation: " + st.Name, Flavor.Compose("stable.invite", StableSlots()),
                new[] { Opt("Join " + st.Name, "Stablemates as tag partners, and a feud with " + st.RivalName + "."), Opt("Stay on your own", "They will take it personally.") }, 1, leader.Id);
        }

        void JoinStable()
        {
            var st = _s.Stable;
            if (st.Active || st.MemberIds.Count == 0) return;
            st.Active = true;
            st.Standing = Balance.StableStandingStart;
            st.JoinedWeek = _s.Week;
            TeamWithStable();
            // You don't settle grudges with your own people.
            _s.Offers.RemoveAll(o => st.MemberIds.Contains(o.OpponentId));
            Log("STABLE_JOIN", Flavor.Compose("stable.join", StableSlots()));
            StableNews(_s.Player.Name + " joins " + st.Name);
        }

        void TakeStableLead(CareerEvent e)
        {
            var st = _s.Stable;
            if (!st.Active || st.PlayerLeads || e.SubjectId != st.LeaderId) return;
            var old = _s.World.Npc(st.LeaderId);
            var slots = StableSlots();
            st.PlayerLeads = true;
            st.LeaderId = "";
            st.Standing = Balance.StableStandingStart + 10;
            AddPopularity(Balance.StableLeadPopularity);
            _s.Player.Legacy += Balance.StableLeadLegacy;
            AddNotable("stable:" + st.Name);
            Log("STABLE_LEAD", Flavor.Compose("stable.lead", slots));
            StableNews(_s.Player.Name + " now leads " + st.Name);
            if (old != null && StableRng(59).NextDouble() < 0.5)
            {
                // The old leader will not stand in line.
                st.MemberIds.Remove(old.Id);
                if (_s.Partner.NpcId == old.Id) SetPartner(new TagPartnerState { Betrayals = _s.Partner.Betrayals });
                st.LastTurnName = old.Name;
                BadBlood(old.Id, Balance.StableLeaveRivalry * 2);
                Log("STABLE", Flavor.Compose("stable.walkout", slots));
                KeepStableTogether();
            }
        }

        void BadBlood(string npcId, int heat)
        {
            var n = _s.World.Npc(npcId);
            if (n == null) return;
            var r = GetOrCreateRivalry(n.Id, n.Name);
            r.FromBetrayal = true; r.HasHistory = true;
            AddRivalry(r, heat);
        }

        void StableTurnsOnYou()
        {
            var st = _s.Stable;
            string attackerId = !st.PlayerLeads && st.LeaderId != "" ? st.LeaderId : st.MemberIds.Count > 0 ? st.MemberIds[0] : "";
            var slots = StableSlots();
            st.LastTurnName = WrestlerName(attackerId);
            st.Betrayals++;
            BadBlood(attackerId, Balance.BetrayalRivalryHeat);
            AddConfidence(-Balance.StableKickConfidence);
            EndStable(Flavor.Compose(st.PlayerLeads ? "stable.overthrown" : "stable.kicked", slots), "Thrown out of " + st.Name);
        }

        /// <summary>Walk out on your own terms. The group remembers.</summary>
        public void LeaveStable()
        {
            var st = _s.Stable;
            if (!st.Active || _pending != null) return;
            var slots = StableSlots();
            string front = !st.PlayerLeads && st.LeaderId != "" ? st.LeaderId : st.MemberIds.Count > 0 ? st.MemberIds[0] : "";
            st.LastTurnName = WrestlerName(front);
            BadBlood(front, Balance.StableLeaveRivalry);
            EndStable(Flavor.Compose("stable.leave", slots), _s.Player.Name + " walks out on " + st.Name);
        }

        void EndStable(string logLine, string headline, string logType = "STABLE_OUT")
        {
            var st = _s.Stable;
            st.Active = false;
            st.PlayerLeads = false;
            st.LastWeek = _s.Week;
            if (_s.Partner.Active && st.MemberIds.Contains(_s.Partner.NpcId)) SetPartner(new TagPartnerState { Betrayals = _s.Partner.Betrayals });
            CancelStableGoal();
            _s.Events.RemoveAll(e => e.Kind == CareerEventKind.StableChallenge || e.Kind == CareerEventKind.StableInvite);
            Log(logType, logLine);
            if (headline != null) StableNews(headline);
        }

        /// <summary>Replace members who retired, and bring both factions along when the player changes promotion.
        /// False (and the stable is over) when nobody is left.</summary>
        bool KeepStableTogether()
        {
            var st = _s.Stable;
            bool Gone(string id) { var n = _s.World.Npc(id); return n == null || n.Retired || n.IsRival; }
            st.MemberIds.RemoveAll(Gone);
            st.RivalIds.RemoveAll(Gone);
            if (!st.PlayerLeads && !st.MemberIds.Contains(st.LeaderId)) st.LeaderId = st.MemberIds.Count > 0 ? st.MemberIds[0] : "";
            var pool = StableRecruits();
            var rng = StableRng(61);
            void Fill(List<string> ids)
            {
                while (ids.Count < 2 && pool.Count > 0)
                {
                    var n = pool[rng.Next(pool.Count)];
                    pool.Remove(n);
                    ids.Add(n.Id);
                    if (ids == st.MemberIds) Log("STABLE", n.Name + " joins " + st.Name);
                }
            }
            Fill(st.MemberIds);
            Fill(st.RivalIds);
            if (st.MemberIds.Count == 0) { EndStable(st.Name + " is finished. Nobody is left.", null); return false; }
            if (!st.PlayerLeads && st.LeaderId == "") st.LeaderId = st.MemberIds[0];

            var pd = PresetWrestlers.Promotion(_s.HomePromotionId);
            if (pd == null) return true;
            foreach (var ids in new[] { st.MemberIds, st.RivalIds })
                foreach (var id in ids)
                {
                    var n = _s.World.Npc(id);
                    if (n.PromotionId == pd.Id || HoldsTitle(id)) continue;
                    BringAlong(n, pd);
                }
            return true;
        }

        /// <summary>Move somebody to the player's company. Coming up with you, they train to keep pace.</summary>
        void BringAlong(NpcWrestler n, PromotionDef pd)
        {
            n.PromotionId = pd.Id;
            if (pd.Tier <= n.Tier) { n.Tier = pd.Tier; return; }
            n.Tier = pd.Tier;
            int lift = Math.Max(0, Balance.OpponentStatBase[pd.Tier] - (int)Math.Round(n.StatAverage()));
            int Up(int v) => Math.Min(Balance.StatMax, v + lift);
            n.Power = Up(n.Power); n.Speed = Up(n.Speed); n.Toughness = Up(n.Toughness); n.Charisma = Up(n.Charisma); n.Stamina = Up(n.Stamina);
        }

        bool HoldsTitle(string npcId)
        {
            foreach (var t in _s.World.Titles) if (!t.Vacant && (t.ChampionId == npcId || t.PartnerId == npcId)) return true;
            return false;
        }

        // ------------------------------------------------------------------ matches

        /// <summary>Point the tag-partner slot at a stablemate (keeping the current one if already a member).</summary>
        void TeamWithStable()
        {
            var st = _s.Stable;
            if (!st.Active || (_s.Partner.Active && st.MemberIds.Contains(_s.Partner.NpcId))) return;
            for (int i = st.MemberIds.Count - 1; i >= 0; i--) // the leader is first: partner with the other one when possible
            {
                var n = _s.World.Npc(st.MemberIds[i]);
                if (n == null || n.Retired || n.InjuredWeeks > 0) continue;
                SetPartner(new TagPartnerState { Active = true, NpcId = n.Id, Name = n.Name, Trust = Balance.PartnerTrustStart, Betrayals = _s.Partner.Betrayals });
                Log("PARTNER", "Teaming with " + n.Name);
                return;
            }
        }

        /// <summary>Healthy members of the enemy faction among <paramref name="available"/>.</summary>
        List<NpcWrestler> EnemiesIn(List<NpcWrestler> available)
            => _s.Stable.Active ? available.FindAll(n => _s.Stable.RivalIds.Contains(n.Id)) : new List<NpcWrestler>();

        void StableAfterMatch(PendingMatch pm, bool won)
        {
            var st = _s.Stable;
            if (!st.Active) return;
            int delta = won ? Balance.StableStandingWin : -Balance.StableStandingLoss;
            if (pm.IsTag && st.MemberIds.Contains(_s.Partner.NpcId)) delta *= 2;
            if (won && st.RivalIds.Contains(pm.OpponentId)) delta += Balance.StableStandingFeudWin;
            st.Standing = Math.Max(0, Math.Min(100, st.Standing + delta));
            if (!pm.IsTag) AfterTheBell(pm);
        }

        /// <summary>Now and then the other faction jumps you after a match against one of theirs, and your own come running.</summary>
        void AfterTheBell(PendingMatch pm)
        {
            var st = _s.Stable;
            if (!st.RivalIds.Contains(pm.OpponentId) || _s.Week - st.LastAttackWeek < Balance.StableAttackGapWeeks) return;
            var rng = StableRng(67);
            if (rng.NextDouble() >= Balance.StableAttackChance) return;
            st.LastAttackWeek = _s.Week;
            var slots = StableSlots();
            slots["attacker"] = pm.OpponentName;
            // A stable that has gone cold on you takes its time.
            bool saved = st.Standing >= Balance.StableSaveStanding;
            Log("STABLE_WAR", Flavor.Compose(saved ? "stable.save" : "stable.nosave", slots));
            var opponent = _s.World.Npc(pm.OpponentId);
            if (opponent != null) AddRivalry(GetOrCreateRivalry(opponent.Id, opponent.Name), Balance.StableAttackHeat);
            if (!saved) AddConfidence(-Balance.StableNoSaveConfidence);
            StableNews(st.RivalName + " jump " + _s.Player.Name + " after the bell");
        }
    }
}
