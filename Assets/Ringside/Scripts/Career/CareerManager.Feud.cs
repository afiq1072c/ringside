using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// Something to care about between the big nights: one feud at a time with somebody from the locker room. It opens
    /// with words, turns ugly after the first match, and ends in a match whose stakes the player sets. Winning it teaches
    /// something that stays. The story's own people (Crane and his client) are never drawn into it. Tunables:
    /// Balance.Feud.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        const int FeudStakesPride = 0, FeudStakesHardcore = 1, FeudStakesExile = 2;
        const string FeudBlowOffLabel = "Feud blow-off", FeudMatchLabel = "Feud match";

        FeudState Feud => _s.Feud ?? (_s.Feud = new FeudState()); // saves from before feuds

        /// <summary>One line on the running feud for the hub; empty when there is none.</summary>
        public string FeudLine
        {
            get
            {
                var f = Feud;
                if (!f.Active) return "";
                string next = f.Stage == 1 ? "Words so far. You have not met over it yet." : f.Stage == 2 ? "It has turned ugly. One more match, then you settle it."
                    : "The next time you meet, it ends" + (f.Stakes == FeudStakesExile ? ": win, and " + f.Name + " leaves the company." : f.Stakes == FeudStakesHardcore ? " in a hardcore match." : ".");
                return "Feud with " + f.Name + " (" + f.Wins + "-" + f.Losses + "). " + next;
            }
        }

        public bool InFeudWith(string npcId) => Feud.Active && Feud.OpponentId == npcId;

        NpcWrestler FeudFoe()
        {
            var n = _s.World.Npc(Feud.OpponentId);
            return n == null || n.Retired || n.IsLegend || n.PromotionId != _s.HomePromotionId ? null : n;
        }

        bool FeudPaused => _s.YoungLion.Active || _s.Excursion.Active || _s.FinalRun.Active || PendingFall != null || _s.Fall.Stage != FallStage.None;

        /// <summary>The story's last weeks are its own: no feud opens or ends between The Phone Call and the Showdown.</summary>
        bool FeudHeldByStory => StoryRunning && StorySeen(StoryChapter.PhoneCall) && !_s.ShowdownPlayed;

        /// <summary>A week with a story scene gets no feud scene on top of it.</summary>
        bool StorySceneThisWeek => StoryRunning && (StoryAfterWeek().Count > 0 || StoryBeatNow() != null);

        /// <summary>At the start of a week: start a feud when things are quiet, show what comes next, and drop one that has
        /// nowhere left to go.</summary>
        void FeudWeek()
        {
            var f = Feud;
            FavourWeek();
            if (f.Active) FeudFollows();
            // (a scene already held back three weeks no longer waits)
            if (StorySceneThisWeek && !(f.Active && f.Waiting && _s.Week - f.LastBeatWeek >= 3)) return;
            if (f.Active)
            {
                if (FeudFoe() == null || _s.Week - f.LastBeatWeek >= Balance.FeudGivesUpWeeks)
                    EndFeud("The thing with " + f.Name + " goes cold: your paths have stopped crossing.");
                else ShowNextFeudScene();
                return;
            }
            if (FeudPaused || FeudHeldByStory || _s.Week < Balance.FeudFirstWeek || _s.Week - f.EndedWeek < Balance.FeudRestWeeks || _s.Events.Count >= Balance.MaxPendingEvents) return;
            var foe = FeudCandidate(out var record);
            if (foe == null) return;
            f.Active = true;
            f.OpponentId = foe.Id; f.Name = foe.Name; f.Stage = 1; f.Wins = f.Losses = 0; f.Stakes = FeudStakesPride; 
            f.LastBeatWeek = _s.Week; f.LastMatchWeek = _s.Week; f.Count++; f.Waiting = false;
            if (f.Rematch) f.RematchId = "";
            string title, text;
            FeudOpeningWords(foe, record, out title, out text);
            Log("FEUD", title + ": " + foe.Name + " wants a fight.");
            AddEvent(CareerEventKind.FeudOpening, title, text, new[]
            {
                Opt("Answer on the mic", "+" + Balance.FeudLoudPopularity + " popularity, more heat."),
                Opt("Let the ring talk", "+" + Balance.FeudQuietConfidence + " confidence."),
            }, 1, foe.Id);
        }

        /// <summary>Moving up does not end a feud: the other side signs with your new company to finish it.</summary>
        void FeudFollows()
        {
            var n = _s.World.Npc(Feud.OpponentId);
            var pd = PresetWrestlers.Promotion(_s.HomePromotionId);
            // (not down: nobody follows a released wrestler to a smaller company)
            if (n == null || pd == null || n.Retired || n.IsLegend || n.PromotionId == pd.Id || n.Tier > pd.Tier) return;
            foreach (var t in _s.World.Titles)
                if (!t.Vacant && !t.ChampionIsPlayer && (t.ChampionId == n.Id || t.PartnerId == n.Id)) _s.World.VacateTitle(t);
            BringAlong(n, pd);
            Log("FEUD", n.Name + " signs with " + pd.Name + " too. This is not finished.");
        }

        /// <summary>Why it starts. The same opening never comes twice running.</summary>
        void FeudOpeningWords(NpcWrestler foe, RivalryRecord record, out string title, out string text)
        {
            var f = Feud;
            string me = _s.Player.Name, them = foe.Name;
            if (!f.Rematch && foe.Id == f.GrudgeId) { f.GrudgeId = ""; title = "You said no"; text = them + " offered " + me + " a hand and got nothing back. Tonight " + them + " says so, into a live microphone."; f.LastOpening = title; return; }
            if (f.Rematch) { title = "Unfinished business"; text = them + " still wears the win over " + me + " like a medal. It is time to take it back."; return; }
            var open = new List<(string, string)>
            {
                ("A stolen move", them + " wins with " + me + "'s favourite move, then bows to the camera."),
                ("Bad blood", them + " says on the mic that this locker room was better before " + me + " walked into it."),
                ("The spot on the card", them + " was promised a big night. The office gave it to " + me + " instead, and " + them + " has not stopped talking about it."),
                ("A cheap shot", them + " sends a chair sliding into " + me + " during an entrance, then shrugs as if it slipped."),
                ("Carrying tales", them + " has been telling the office that " + me + " is hurt and hiding it."),
                ("Your crowd", them + " comes out to " + me + "'s music and asks the front row who they really came to see."),
            };
            // Once each for the record between them, so it colours some feuds and not most.
            if (record != null && record.PlayerWins > record.PlayerLosses)
                open.Add(("A sore loser", them + " tells a camera that " + me + " got lucky, and will not get lucky twice."));
            if (record != null && record.PlayerLosses > record.PlayerWins)
                open.Add(("Rubbing it in", them + " walks past in the corridor wearing a shirt with the finish of your last match printed on it."));
            open.RemoveAll(o => o.Item1 == f.LastOpening);
            (title, text) = open[CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamEvents, 61) % open.Count];
            f.LastOpening = title;
        }

        NpcWrestler FeudCandidate(out RivalryRecord record)
        {
            record = null;
            string partnerId = _s.Partner.Active ? _s.Partner.NpcId : "";
            // A rematch that was asked for comes first, whatever was settled before.
            var again = string.IsNullOrEmpty(Feud.RematchId) ? null : _s.World.Npc(Feud.RematchId);
            Feud.Rematch = again != null && !again.Retired && !again.IsLegend && again.InjuredWeeks <= 0 && again.PromotionId == _s.HomePromotionId && again.Id != partnerId && !Stablemate(again.Id);
            if (Feud.Rematch) { record = Rivalry(again.Id); return again; }
            // Somebody turned down comes looking.
            var sore = string.IsNullOrEmpty(Feud.GrudgeId) ? null : _s.World.Npc(Feud.GrudgeId);
            if (sore != null && !sore.Retired && !sore.IsLegend && sore.InjuredWeeks <= 0 && sore.PromotionId == _s.HomePromotionId && sore.Id != partnerId && sore.Id != _s.Rival.NpcId && !Stablemate(sore.Id))
            {
                record = Rivalry(sore.Id);
                return sore;
            }
            NpcWrestler best = null; int heat = -1;
            for (int i = _s.MatchHistory.Count - 1; i >= 0; i--)
            {
                var m = _s.MatchHistory[i];
                if (_s.Week - m.Week > Balance.FeudRecentWeeks) break;
                if (m.Kind == MatchKind.Tag || m.OpponentId == partnerId || m.OpponentId == _s.Rival.NpcId || m.OpponentId == Feud.OpponentId || Stablemate(m.OpponentId)) continue;
                var n = _s.World.Npc(m.OpponentId);
                if (n == null || n.Retired || n.IsLegend || n.InjuredWeeks > 0 || n.PromotionId != _s.HomePromotionId) continue;
                // At the top a feud (three or four more matches) is not opened with somebody already seen this often.
                if (_s.Player.Tier >= Balance.MaxTier && SeenEnough(n.Id, Balance.FeudSeenAlready)) continue;
                var r = Rivalry(n.Id);
                if (r != null && (r.GrudgeAvailable || r.GrudgesResolved > 0)) continue; // that one has had its night
                int h = r == null ? 0 : r.Meter;
                if (h > heat) { heat = h; best = n; record = r; }
            }
            return best;
        }

        bool FeudSceneDue => Feud.Waiting || _s.Events.Exists(e => e.Kind == CareerEventKind.FeudAttack || e.Kind == CareerEventKind.FeudStakes);

        /// <summary>This week's feud match, if one is due.</summary>
        PendingMatch PlanFeud(Random rng, PromotionDef pd)
        {
            var f = Feud;
            if (!f.Active || FeudPaused || IsInjured || (f.Stage >= 3 && FeudHeldByStory) || _s.Week - f.LastMatchWeek < Balance.FeudMatchEveryWeeks) return null;
            if (FeudSceneDue) return null; // the card comes first: the stakes are the player's to name
            var foe = FeudFoe();
            if (foe == null || foe.InjuredWeeks > 0) return null;
            bool last = f.Stage >= 3;
            var pm = PlanSingles(rng, pd, foe, last ? Stakes.Grudge : Stakes.Standard, last ? MatchKind.Grudge : MatchKind.Singles, last ? FeudBlowOffLabel : FeudMatchLabel);
            if (last)
            {
                pm.IsGrudge = true; pm.Booking = BookingKind.Grudge;
                if (f.Stakes == FeudStakesHardcore) SetStipulation(pm, MatchStipulation.Hardcore);
            }
            Log("FEUD", last ? "Tonight it ends: " + _s.Player.Name + " against " + foe.Name + "." : _s.Player.Name + " and " + foe.Name + " are booked against each other.");
            return pm;
        }

        void FeudAfterMatch(PendingMatch pm, bool won)
        {
            var f = Feud;
            if (!f.Active || pm.IsTag || pm.OpponentId != f.OpponentId) return;
            f.LastMatchWeek = f.LastBeatWeek = _s.Week;
            if (won)
            {
                f.Wins++;
                if (!pm.IsQuick) { AddPopularity(Balance.FeudMatchWinPopularity); AddPrestige(Balance.FeudMatchWinPrestige); } // people pay to see it
            }
            else f.Losses++;
            if (f.Stage >= 3) { if (!FeudSceneDue) SettleFeud(won); return; }
            f.Stage++;
            f.Waiting = true; // the next scene comes when the week has room for it
        }

        void ShowNextFeudScene()
        {
            var f = Feud;
            if (!f.Waiting || _s.Events.Count >= Balance.MaxPendingEvents) return;
            f.Waiting = false;
            bool won = f.Wins > f.Losses;
            if (f.Stage == 2)
                AddEvent(CareerEventKind.FeudAttack, "After the bell", f.Name + (won ? " cannot take the loss and jumps you" : " is not finished and keeps swinging") + " after the bell. Officials pull you apart.", new[]
                {
                    Opt("Go after " + f.Name + " backstage", "+" + Balance.FeudStrikePopularity + " popularity, +" + Balance.FeudStrikeWear + " wear, much more heat."),
                    Opt("Walk away and heal", "-" + Balance.FeudWaitWear + " wear, +" + Balance.FeudWaitConfidence + " confidence."),
                }, 1, f.OpponentId);
            else
            {
                var stakes = new List<EventOption>
                {
                    Opt("Just the two of us", "A straight grudge match."),
                    Opt("Hardcore", "+" + Balance.FeudHardcorePopularity + " popularity if you win, +" + Balance.FeudHardcoreWear + " wear either way."),
                    Opt("Run them out", "Win: +" + Balance.FeudExilePopularity + " popularity and " + f.Name + " leaves the company. Lose: -" + Balance.FeudExileLossPopularity + " popularity."),
                };
                // Nobody can be run out of the only company there is (the backyard).
                if (ExileDestinations(_s.World.Npc(f.OpponentId)).Count == 0) stakes.RemoveAt(FeudStakesExile);
                AddEvent(CareerEventKind.FeudStakes, "Name the stakes", "The office asks how " + _s.Player.Name + " wants to finish it with " + f.Name + ".", stakes.ToArray(), 0, f.OpponentId);
            }
        }

        void SettleFeud(bool won)
        {
            var f = Feud;
            var p = _s.Player;
            var foe = _s.World.Npc(f.OpponentId);
            if (f.Stakes == FeudStakesHardcore) p.Wear = Math.Min(Balance.WearMax, p.Wear + Balance.FeudHardcoreWear);
            if (won)
            {
                double pop = Balance.FeudWinPopularity;
                if (f.Stakes == FeudStakesHardcore) pop += Balance.FeudHardcorePopularity;
                if (f.Stakes == FeudStakesExile)
                {
                    pop += Balance.FeudExilePopularity;
                    AddPrestige(Balance.FeudExilePrestige);
                    SendAway(foe);
                }
                if (f.Rematch) pop += Balance.FeudRematchPopularity;
                AddPopularity(pop);
                AddPrestige(Balance.FeudWinPrestige);
                AddNotable("feud:" + f.OpponentId);
                OfferLesson(foe);
            }
            else
            {
                if (f.Stakes == FeudStakesExile) AddPopularity(-Balance.FeudExileLossPopularity);
                AddConfidence(-Balance.FeudLossConfidence);
                Log("FEUD", f.Name + " wins the last one, and will be telling people about it for years.");
                AddEvent(CareerEventKind.FeudAftermath, "What now?", f.Name + " has the last word, for now. What do you do with it?", new[]
                {
                    Opt("Ask for a rematch", "It comes round again. Win it: +" + Balance.FeudRematchPopularity + " extra popularity."),
                    Opt("Let it go", "+" + Balance.FeudLetGoConfidence + " confidence."),
                }, 1, f.OpponentId);
            }
            EndFeud(won ? "The feud with " + f.Name + " is over, and it is yours." : "The feud with " + f.Name + " is over.");
        }

        /// <summary>Where a beaten wrestler could go: another company at their level, or one below.</summary>
        List<PromotionDef> ExileDestinations(NpcWrestler foe)
        {
            var places = new List<PromotionDef>();
            if (foe == null) return places;
            foreach (var pd in PresetWrestlers.PromotionsAt(foe.Tier))
                if (pd.Id != _s.HomePromotionId) places.Add(pd);
            if (places.Count == 0 && foe.Tier > 0)
                foreach (var pd in PresetWrestlers.PromotionsAt(foe.Tier - 1)) places.Add(pd);
            return places;
        }

        /// <summary>A loser-leaves match means it: the beaten wrestler moves to another company.</summary>
        void SendAway(NpcWrestler foe)
        {
            var places = ExileDestinations(foe);
            // The stakes were named before a move left no company below: they go wherever will have them.
            if (places.Count == 0 && foe != null) places = PresetWrestlers.PromotionsAt(foe.Tier + 1);
            if (places.Count == 0) return;
            var to = places[CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamEvents, 47) % places.Count];
            foe.PromotionId = to.Id; foe.Tier = to.Tier;
            // Gone means gone: no stable brings them back with it, and nothing already on the table stays.
            _s.Stable.RivalIds.Remove(foe.Id);
            _s.Stable.MemberIds.Remove(foe.Id);
            _s.Offers.RemoveAll(o => o.OpponentId == foe.Id);
            foreach (var t in _s.World.Titles)
                if (!t.Vacant && !t.ChampionIsPlayer && t.ChampionId == foe.Id) _s.World.VacateTitle(t);
            _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = _s.Player.Tier, Kind = "player_tier", Headline = foe.Name + " is gone: beaten by " + _s.Player.Name + " with a job on the line" });
        }

        static readonly Trait[] LessonTraits = { Trait.IronWill, Trait.CounterWrestler, Trait.CrowdFavorite, Trait.ComebackKid, Trait.MicWorker, Trait.Showman, Trait.SubmissionSpecialist, Trait.Daredevil, Trait.Juggernaut, Trait.BruteForce, Trait.SpringboardArtist };

        /// <summary>Winning a feud teaches one thing that stays, picked by the player: no two careers end up the same.</summary>
        void OfferLesson(NpcWrestler foe)
        {
            var p = _s.Player;
            var pool = new List<Trait>();
            if (Feud.LessonsTaken < Balance.FeudMaxTraits)
                foreach (var t in LessonTraits) if (!p.Has(t)) pool.Add(t);
            var opts = new List<EventOption>();
            var keys = new List<string>();
            if (pool.Count >= 2)
            {
                int a = CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamEvents, 53) % pool.Count;
                var first = pool[a]; pool.RemoveAt(a);
                var second = pool[CareerRng.Hash(_s.Seed, _s.Week, CareerRng.StreamEvents, 59) % pool.Count];
                foreach (var t in new[] { first, second })
                {
                    opts.Add(Opt(StartingTraits.Name(t), StartingTraits.Blurb(t)));
                    keys.Add(t.ToString());
                }
            }
            else
            {
                foreach (var st in new[] { StrongestStat(), WeakestStat() })
                {
                    opts.Add(Opt("Sharpen " + st.ToString().ToLowerInvariant(), "+" + Balance.FeudWinStat + " " + st.ToString().ToLowerInvariant() + "."));
                    keys.Add(st.ToString());
                }
            }
            AddEvent(CareerEventKind.FeudLesson, "What it taught you", "Beating " + (foe?.Name ?? Feud.Name) + " leaves something behind. What do you keep?", opts.ToArray(), 0, string.Join(",", keys));
        }

        StatType WeakestStat()
        {
            var best = StatType.Power;
            foreach (StatType s in Enum.GetValues(typeof(StatType))) if (_s.Player.Stat(s) < _s.Player.Stat(best)) best = s;
            return best;
        }

        StatType StrongestStat()
        {
            var best = StatType.Power;
            foreach (StatType s in Enum.GetValues(typeof(StatType))) if (_s.Player.Stat(s) > _s.Player.Stat(best)) best = s;
            return best;
        }

        void ResolveFeudEvent(CareerEvent e, int idx)
        {
            var f = Feud;
            var p = _s.Player;
            if (e.Kind == CareerEventKind.FeudLesson)
            {
                var keys = e.SubjectId.Split(',');
                if (idx >= keys.Length) return;
                if (Enum.TryParse(keys[idx], out StatType st))
                {
                    int gain = Math.Max(0, Math.Min(Balance.FeudWinStat, TrainCap(_s, st) - p.Stat(st)));
                    p.SetStat(st, p.Stat(st) + gain);
                }
                else if (Enum.TryParse(keys[idx], out Trait t) && !p.Has(t))
                {
                    p.Traits.Add(t);
                    f.LessonsTaken++;
                    Log("TRAIT", p.Name + " comes out of it a different wrestler: " + StartingTraits.Name(t) + ".");
                }
                return;
            }
            if (e.Kind == CareerEventKind.FeudAftermath)
            {
                if (idx == 0) f.RematchId = e.SubjectId;
                else AddConfidence(Balance.FeudLetGoConfidence);
                return;
            }
            if (!InFeudWith(e.SubjectId)) return; // the moment passed
            var rivalry = GetOrCreateRivalry(f.OpponentId, f.Name);
            switch (e.Kind)
            {
                case CareerEventKind.FeudOpening:
                    if (idx == 0) { AddPopularity(Balance.FeudLoudPopularity); AddRivalry(rivalry, Balance.FeudLoudHeat); }
                    else AddConfidence(Balance.FeudQuietConfidence);
                    break;
                case CareerEventKind.FeudAttack:
                    if (idx == 0) { AddPopularity(Balance.FeudStrikePopularity); p.Wear = Math.Min(Balance.WearMax, p.Wear + Balance.FeudStrikeWear); AddRivalry(rivalry, Balance.FeudStrikeHeat); }
                    else { p.Wear = Math.Max(0, p.Wear - Balance.FeudWaitWear); AddConfidence(Balance.FeudWaitConfidence); }
                    break;
                case CareerEventKind.FeudStakes:
                    f.Stakes = idx == 1 ? FeudStakesHardcore : idx == 2 ? FeudStakesExile : FeudStakesPride;
                    break;
            }
            f.LastBeatWeek = _s.Week;
        }

        void EndFeud(string why)
        {
            var f = Feud;
            f.Active = false; f.EndedWeek = _s.Week;
            _s.Events.RemoveAll(e => e.Kind == CareerEventKind.FeudOpening || e.Kind == CareerEventKind.FeudAttack || e.Kind == CareerEventKind.FeudStakes);
            Log("FEUD", why);
        }
    }
}
