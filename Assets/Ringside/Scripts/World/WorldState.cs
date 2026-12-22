using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.World
{
    /// <summary>What the world needs to know about the player this week.</summary>
    public sealed class WorldTickInput
    {
        public int PlayerTier;
        public string PlayerName = "";
        public string PlayerHometown = "";
        public string HomePromotionId = "";
        /// <summary>The player is in an active tournament (no slot needed).</summary>
        public bool PlayerInTournament;
        public bool PlayerQualifiesForTournament;
        public bool PlayerIsContender;
    }

    public sealed class WorldTickOutput
    {
        public List<NewsItem> News = new List<NewsItem>();
        public MarqueeEvent Marquee = new MarqueeEvent();
        public List<string> RivalNews = new List<string>();
        public bool RivalClimbed;
        public bool RivalWonTitle;
        public bool RivalTaunt;
    }

    /// <summary>Calendar lookups: events recur forever every Period weeks from Offset.</summary>
    public static class Calendar
    {
        public static bool IsOn(CalendarEventDef e, int week) => week >= e.Offset && (week - e.Offset) % e.Period == 0;

        public static int WeeksUntil(CalendarEventDef e, int week)
        {
            if (week <= e.Offset) return e.Offset - week;
            int r = (week - e.Offset) % e.Period;
            return r == 0 ? 0 : e.Period - r;
        }

        public static List<CalendarEventDef> EventsOn(PromotionDef p, int week)
        {
            var l = new List<CalendarEventDef>();
            if (p == null) return l;
            foreach (var e in p.Calendar) if (IsOn(e, week)) l.Add(e);
            return l;
        }
    }

    public sealed partial class WorldState
    {
        // ------------------------------------------------------------------ construction

        public static WorldState Create(Random rng, RivalState rival, double varianceMultiplier)
        {
            var w = new WorldState();
            foreach (var p in PresetWrestlers.Promotions)
                w.Promotions.Add(new PromotionState { Id = p.Id, Name = p.Name, Tier = p.Tier });

            // The 8 presets are spread across the tiers (two per tier), stats re-centred on the tier band.
            string[][] presetTiers = { new[] { "mulligan", "harlan" }, new[] { "reyes", "valentine" }, new[] { "vance", "arata" }, new[] { "kowalski", "lindqvist" } };
            for (int tier = 0; tier < Balance.TierCount; tier++)
            {
                var promos = PresetWrestlers.PromotionsAt(tier);
                for (int i = 0; i < presetTiers[tier].Length; i++)
                {
                    var t = FindPreset(presetTiers[tier][i]);
                    w.AddNpc(FromTemplate(t, tier, promos[i % promos.Count].Id, true), rng);
                }
            }
            foreach (var p in PresetWrestlers.Promotions)
            {
                while (w.RosterOf(p.Id).Count < Balance.RosterPerPromotion)
                    w.AddNpc(FromTemplate(PresetWrestlers.Generate(rng, p.Tier, varianceMultiplier), p.Tier, p.Id, false), rng);
            }

            // The Rival starts in the backyard too.
            // (Nobody generated above may share a first name, last name or nickname with them.)
            var rt = PresetWrestlers.Rival;
            var rnpc = FromTemplate(rt, 0, "backyard", false);
            rnpc.Id = rival.NpcId; rnpc.IsRival = true; rnpc.Popularity = Balance.RivalStartPopularity;
            w.Roster.Add(rnpc);
            foreach (var other in w.Roster) if (other != rnpc && string.IsNullOrEmpty(other.TemplateId)) w.MakeNameUnique(other);
            rival.Name = rt.Name;
            rival.ManagerName = PresetWrestlers.RivalManagerName;
            rival.Tier = 0;
            rival.TierHistory.Add(0);

            foreach (var p in PresetWrestlers.Promotions)
                foreach (var td in p.Titles)
                {
                    var ts = new TitleState { Id = td.Id, Name = td.Name, PromotionId = p.Id, Tier = p.Tier, IsTag = td.IsTag, IsTop = td.IsTop };
                    w.Titles.Add(ts);
                    w.RefreshContenders(ts);
                    w.CrownNpc(ts, 0);
                }
            return w;
        }

        static WrestlerTemplate FindPreset(string id)
        {
            foreach (var t in PresetWrestlers.Opponents) if (t.Id == id) return t;
            throw new ArgumentException(id);
        }

        public static NpcWrestler FromTemplate(WrestlerTemplate t, int tier, string promotionId, bool recentre)
        {
            var n = new NpcWrestler
            {
                TemplateId = t.Id ?? "", Name = t.Name, Archetype = t.Archetype,
                Power = t.Power, Speed = t.Speed, Toughness = t.Toughness, Charisma = t.Charisma, Stamina = t.Stamina,
                Age = t.Age, Traits = new List<Trait>(t.Traits), Finisher = t.Finisher, FinisherType = t.FinisherType,
                Signature = string.IsNullOrWhiteSpace(t.Signature) ? SignatureMoves.DefaultName(t.Name, t.Archetype, t.Finisher) : t.Signature,
                Hometown = t.Hometown, Dream = t.Dream, Fear = t.Fear, Taunt = t.Taunt, Chemistry = t.Chemistry,
                Tier = tier, PromotionId = promotionId, Popularity = Balance.NpcPopularityBase + (int)(t.Charisma * Balance.NpcPopularityPerCharisma),
            };
            if (recentre) RecentreStats(n, Balance.OpponentStatBase[tier]);
            return n;
        }

        public static void RecentreStats(NpcWrestler n, int target)
        {
            int d = target - (int)Math.Round(n.StatAverage());
            n.Power = Clamp(n.Power + d); n.Speed = Clamp(n.Speed + d); n.Toughness = Clamp(n.Toughness + d);
            n.Charisma = Clamp(n.Charisma + d); n.Stamina = Clamp(n.Stamina + d);
        }

        static int Clamp(int v) => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, v));

        public NpcWrestler AddNpc(NpcWrestler n, Random rng)
        {
            if (string.IsNullOrEmpty(n.Id)) n.Id = "npc" + (NextNpcId++);
            if (string.IsNullOrEmpty(n.TemplateId)) MakeNameUnique(n);
            Roster.Add(n);
            return n;
        }

        // ------------------------------------------------------------------ names

        /// <summary>
        /// No two characters in a career share a first name, a last name or a nickname. A clash moves along the pool to
        /// the next free one, so no dice are rolled and the rest of the world comes out as it would have.
        /// </summary>
        public void MakeNameUnique(NpcWrestler n)
        {
            var parts = SplitName(n.Name);
            if (parts == null) return;
            var firsts = new HashSet<string>(); var nicks = new HashSet<string>(); var lasts = new HashSet<string>();
            void Take(string name)
            {
                var p = SplitName(name);
                if (p != null) { firsts.Add(p[0]); if (p[1].Length > 0) nicks.Add(p[1]); lasts.Add(p[2]); }
            }
            Take(PlayerName);
            foreach (var o in Roster) if (o != n) Take(o.Name);
            string first = Free(parts[0], PresetWrestlers.FirstNames, firsts), last = Free(parts[2], PresetWrestlers.LastNames, lasts);
            string nick = parts[1].Length == 0 ? "" : Free(parts[1], PresetWrestlers.Nicknames, nicks);
            if (first == parts[0] && last == parts[2] && nick == parts[1]) return;
            string name2 = first + (nick.Length > 0 ? " \"" + nick + "\" " : " ") + last;
            if (n.Signature == SignatureMoves.DefaultName(n.Name, n.Archetype, n.Finisher)) n.Signature = SignatureMoves.DefaultName(name2, n.Archetype, n.Finisher);
            n.Name = name2;
        }

        static string Free(string have, string[] pool, HashSet<string> taken)
        {
            if (!taken.Contains(have)) return have;
            int at = System.Array.IndexOf(pool, have);
            for (int i = 1; i <= pool.Length; i++)
            {
                string c = pool[(at + i) % pool.Length];
                if (!taken.Contains(c)) return c;
            }
            return have;
        }

        /// <summary>{ first, nickname or "", last }, or null for a one-word name.</summary>
        static string[] SplitName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            int a = name.IndexOf('"'), b = name.LastIndexOf('"');
            if (a >= 0 && b > a) return new[] { name.Substring(0, a).Trim(), name.Substring(a + 1, b - a - 1), name.Substring(b + 1).Trim() };
            var w = name.Split(' ');
            return w.Length < 2 ? null : new[] { w[0], "", w[w.Length - 1] };
        }

        // ------------------------------------------------------------------ queries

        public NpcWrestler Npc(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var n in Roster) if (n.Id == id) return n;
            return null;
        }

        public List<NpcWrestler> RosterOf(string promotionId, bool activeOnly = true)
        {
            var l = new List<NpcWrestler>();
            foreach (var n in Roster)
                if (n.PromotionId == promotionId && !n.IsLegend && (!activeOnly || (!n.Retired)))
                    l.Add(n);
            return l;
        }

        public List<NpcWrestler> Available(string promotionId)
        {
            var l = new List<NpcWrestler>();
            foreach (var n in RosterOf(promotionId)) if (n.InjuredWeeks <= 0) l.Add(n);
            return l;
        }

        public TitleState Title(string id)
        {
            foreach (var t in Titles) if (t.Id == id) return t;
            return null;
        }

        public TitleState TopTitle(string promotionId)
        {
            foreach (var t in Titles) if (t.PromotionId == promotionId && t.IsTop) return t;
            return null;
        }

        public TitleState TagTitle(string promotionId)
        {
            foreach (var t in Titles) if (t.PromotionId == promotionId && t.IsTag) return t;
            return null;
        }

        public PromotionState Promotion(string id)
        {
            foreach (var p in Promotions) if (p.Id == id) return p;
            return null;
        }

        public void AddNews(NewsItem item)
        {
            News.Add(item);
            while (News.Count > Balance.MaxNewsItems) News.RemoveAt(0);
        }

        // ------------------------------------------------------------------ titles

        /// <summary>The story keeps The Rival back (Career/ShowdownRules.HeldBack): he defends a belt he has, but goes after no other.</summary>
        public bool RivalWaits;

        public void RefreshContenders(TitleState t)
        {
            var pool = RosterOf(t.PromotionId);
            pool.Sort((a, b) => b.Popularity != a.Popularity ? b.Popularity.CompareTo(a.Popularity) : string.CompareOrdinal(a.Id, b.Id));
            t.Contenders.Clear();
            foreach (var n in pool)
            {
                if (t.Contenders.Count >= Balance.ContenderListSize) break;
                if (n.Id == t.ChampionId || n.InjuredWeeks > 0 || (RivalWaits && n.IsRival)) continue;
                t.Contenders.Add(n.Id);
            }
        }

        /// <summary>Crown the top contender (or a given NPC). Vacated titles start lower for the next champion.</summary>
        public void CrownNpc(TitleState t, int week, string npcId = null, string partnerId = null)
        {
            if (npcId == null)
            {
                RefreshContenders(t);
                if (t.Contenders.Count == 0) { t.Vacant = true; return; }
                npcId = t.Contenders[0];
            }
            var n = Npc(npcId);
            t.ChampionId = npcId;
            t.ChampionIsPlayer = false;
            t.ChampionName = n != null ? n.Name : npcId;
            t.PartnerId = "";
            if (t.IsTag)
            {
                var partner = Npc(partnerId) ?? TagPartnerFor(t.PromotionId, npcId);
                t.PartnerId = partner?.Id ?? "";
                if (partner != null) t.ChampionName = t.ChampionName + " & " + partner.Name;
            }
            t.Vacant = false;
            t.Prestige = TitleLogic.StartPrestige(t.Vacated);
            t.Vacated = false;
            t.ReignStartWeek = week;
            t.Defenses = 0;
            t.LastTitleMatchWeek = week;
        }

        NpcWrestler TagPartnerFor(string promotionId, string npcId, string not1 = null, string not2 = null)
        {
            NpcWrestler best = null;
            foreach (var n in RosterOf(promotionId))
                if (n.Id != npcId && n.Id != not1 && n.Id != not2 && (best == null || n.Chemistry > best.Chemistry)) best = n;
            return best;
        }

        public void VacateTitle(TitleState t)
        {
            t.ChampionId = "";
            t.ChampionName = "";
            t.ChampionIsPlayer = false;
            t.Vacant = true;
            t.Vacated = true;
        }

        // ------------------------------------------------------------------ weekly tick

        /// <summary>
        /// One world week: abstract NPC matches (single FormulaWinProb roll each: fine for off-screen),
        /// NPC title matches, injuries/retirements, the Rival's abstract climb, news, and ONE marquee event.
        /// </summary>
        public WorldTickOutput Tick(Random rng, int week, WorldTickInput input, RivalState rival, NewsBank news)
        {
            Week = week;
            var o = new WorldTickOutput();
            NpcWrestler upsetWinner = null, upsetLoser = null; string upsetPromo = "";
            NewsItem titleChange = null;

            foreach (var n in Roster) if (n.InjuredWeeks > 0) n.InjuredWeeks--;

            foreach (var p in Promotions)
            {
                var avail = Available(p.Id);
                for (int m = 0; m < Balance.NpcMatchesPerPromotionPerWeek && avail.Count >= 2; m++)
                {
                    int ia = rng.Next(avail.Count);
                    int ib = rng.Next(avail.Count - 1); if (ib >= ia) ib++;
                    var a = avail[ia]; var b = avail[ib];
                    bool aWins = rng.NextDouble() < MatchSimulator.FormulaWinProb(a.StatAverage(), b.StatAverage(), p.Tier);
                    var win = aWins ? a : b; var lose = aWins ? b : a;
                    ApplyNpcResult(win, lose);
                    if (win.StatAverage() + Balance.UpsetStatMargin < lose.StatAverage() && upsetWinner == null) { upsetWinner = win; upsetLoser = lose; upsetPromo = p.Name; }
                }
            }

            // NPC title matches
            foreach (var t in Titles)
            {
                if (t.ChampionIsPlayer) continue;
                var pd = PresetWrestlers.Promotion(t.PromotionId);
                if (t.Vacant)
                {
                    CrownNpc(t, week);
                    if (!t.Vacant)
                    {
                        var ni = new NewsItem { Week = week, Tier = t.Tier, Kind = "title_change", Headline = news.Compose(t.IsTag ? "news.title_filled.tag" : "news.title_filled", NewsBank.Slots("winner", t.ChampionName, "title", t.Name, "promotion", pd.Name)) };
                        o.News.Add(ni); titleChange = titleChange ?? ni;
                    }
                    continue;
                }
                if (week - t.LastTitleMatchWeek < Balance.NpcTitleMatchIntervalWeeks) continue;
                RefreshContenders(t);
                var champ = Npc(t.ChampionId);
                if (champ == null || t.Contenders.Count == 0) continue;
                // A tag champion's partner cannot also be on the challenging team.
                var champMate = t.IsTag ? Npc(t.PartnerId) ?? TagPartnerFor(t.PromotionId, champ.Id) : null;
                NpcWrestler chal = null, chalMate = null;
                foreach (var id in t.Contenders)
                {
                    var c = Npc(id);
                    if (c == null || c == champMate) continue;
                    if (t.IsTag) chalMate = TagPartnerFor(t.PromotionId, c.Id, champ.Id, champMate?.Id);
                    chal = c;
                    break;
                }
                if (chal == null) continue;
                string chalName = chalMate != null ? chal.Name + " & " + chalMate.Name : chal.Name;
                t.LastTitleMatchWeek = week;
                bool champWins = rng.NextDouble() < MatchSimulator.FormulaWinProb(champ.StatAverage(), chal.StatAverage(), t.Tier);
                if (champWins)
                {
                    ApplyNpcResult(champ, chal);
                    t.Defenses++;
                    t.Prestige = Math.Min(Balance.TitlePrestigeMax, t.Prestige + Balance.TitleDefenseGain);
                    o.News.Add(new NewsItem { Week = week, Tier = t.Tier, Kind = "title_defense", Headline = news.Compose(t.IsTag ? "news.title_defense.tag" : "news.title_defense", NewsBank.Slots("winner", t.ChampionName, "loser", chalName, "title", t.Name, "promotion", pd.Name)) });
                }
                else
                {
                    ApplyNpcResult(chal, champ);
                    string old = t.ChampionName;
                    t.Vacated = true;
                    CrownNpc(t, week, chal.Id, chalMate?.Id);
                    var ni = new NewsItem { Week = week, Tier = t.Tier, Kind = "title_change", Headline = news.Compose(t.IsTag ? "news.title_change.tag" : "news.title_change", NewsBank.Slots("winner", t.ChampionName, "loser", old, "title", t.Name, "promotion", pd.Name)) };
                    o.News.Add(ni); titleChange = titleChange ?? ni;
                    if (rival.CurrentTitleId == t.Id) rival.CurrentTitleId = "";
                }
            }

            // Retirements (replaced by debuts so rosters stay full)
            for (int i = 0; i < Roster.Count; i++)
            {
                var n = Roster[i];
                if (n.Retired || n.IsLegend || n.IsRival || n.Age < Balance.AgeDeclineStart) continue;
                if (rng.NextDouble() >= Balance.NpcRetireChance) continue;
                if (IsChampion(n.Id)) continue;
                n.Retired = true;
                var pd = PresetWrestlers.Promotion(n.PromotionId);
                o.News.Add(new NewsItem { Week = week, Tier = n.Tier, Kind = "retirement", Headline = news.Compose("news.retirement", NewsBank.Slots("name", n.Name, "promotion", pd.Name)) });
                var fresh = AddNpc(FromTemplate(PresetWrestlers.Generate(rng, n.Tier), n.Tier, n.PromotionId, false), rng);
                o.News.Add(new NewsItem { Week = week, Tier = n.Tier, Kind = "debut", Headline = news.Compose("news.debut", NewsBank.Slots("name", fresh.Name, "promotion", pd.Name, "hometown", fresh.Hometown)) });
            }
            // Age NPCs yearly
            if (week > 0 && week % Balance.WeeksPerYear == 0) foreach (var n in Roster) n.Age++;

            TickRival(rng, week, input, rival, news, o);

            // ONE marquee event per week
            o.Marquee = PickMarquee(rng, week, input, news, upsetWinner, upsetLoser, upsetPromo, titleChange, o);
            if (!string.IsNullOrEmpty(o.Marquee.Headline))
                o.News.Add(new NewsItem { Week = week, Tier = o.Marquee.Tier, Kind = "marquee", Headline = o.Marquee.Headline });
            Marquee = o.Marquee;

            foreach (var t in Titles) if (!t.ChampionIsPlayer) RefreshContenders(t);
            foreach (var ni in o.News) AddNews(ni);
            return o;
        }

        bool IsChampion(string npcId)
        {
            foreach (var t in Titles) if (t.ChampionId == npcId) return true;
            return false;
        }

        static void ApplyNpcResult(NpcWrestler win, NpcWrestler lose)
        {
            win.Wins++; lose.Losses++;
            win.Popularity = Math.Min(Balance.PopularityMax, win.Popularity + Balance.NpcPopularityWin);
            lose.Popularity = Math.Max(Balance.PopularityFloor, lose.Popularity - Balance.NpcPopularityLoss);
        }

        MarqueeEvent PickMarquee(Random rng, int week, WorldTickInput input, NewsBank news, NpcWrestler upW, NpcWrestler upL, string upPromo, NewsItem titleChange, WorldTickOutput o)
        {
            // 1) Champion injured: title vacated. At the player's tier, with the player a contender, it crosses into the career.
            if (rng.NextDouble() < Balance.MarqueeChampionInjuredChance)
            {
                var candidates = new List<TitleState>();
                foreach (var t in Titles) if (!t.ChampionIsPlayer && !t.Vacant && !t.IsTag && Npc(t.ChampionId) != null && !Npc(t.ChampionId).IsRival) candidates.Add(t);
                if (candidates.Count > 0)
                {
                    // Prefer the player's home promotion so the world visibly touches the career.
                    TitleState pick = null;
                    foreach (var t in candidates) if (t.PromotionId == input.HomePromotionId) pick = t;
                    if (pick == null || rng.NextDouble() < Balance.MarqueeAnyPromotionChance) pick = candidates[rng.Next(candidates.Count)];
                    var champ = Npc(pick.ChampionId);
                    champ.InjuredWeeks = Balance.InjuryWeeksMax + rng.Next(Balance.ChampionInjuryExtraWeeks + 1);
                    string champName = pick.ChampionName;
                    VacateTitle(pick);
                    var pd = PresetWrestlers.Promotion(pick.PromotionId);
                    return new MarqueeEvent
                    {
                        Week = week, Kind = MarqueeKind.ChampionInjured, PromotionId = pick.PromotionId, TitleId = pick.Id, Tier = pick.Tier,
                        CrossesIntoCareer = pick.PromotionId == input.HomePromotionId && input.PlayerIsContender,
                        Headline = news.Compose("news.champion_injured", NewsBank.Slots("champion", champName, "title", pick.Name, "promotion", pd.Name)),
                    };
                }
            }
            // 2) Tournament slot opens at the player's home promotion.
            if (rng.NextDouble() < Balance.MarqueeTournamentSlotChance && !input.PlayerInTournament)
            {
                var pd = PresetWrestlers.Promotion(input.HomePromotionId);
                if (pd != null)
                    foreach (var e in pd.Calendar)
                    {
                        if (e.Kind != CalendarKind.Tournament && e.Kind != CalendarKind.RoundRobinTournament) continue;
                        int until = Calendar.WeeksUntil(e, week + 1);
                        if (until > Balance.TournamentSlotLookaheadWeeks) continue;
                        var roster = RosterOf(pd.Id);
                        string who = roster.Count > 0 ? roster[rng.Next(roster.Count)].Name : "A competitor";
                        return new MarqueeEvent
                        {
                            Week = week, Kind = MarqueeKind.TournamentSlotOpens, PromotionId = pd.Id, Tier = pd.Tier,
                            CrossesIntoCareer = !input.PlayerQualifiesForTournament, TitleId = e.Name,
                            Headline = news.Compose("news.tournament_slot", NewsBank.Slots("event", e.Name, "name", who, "promotion", pd.Name)),
                        };
                    }
            }
            if (o.RivalWonTitle || o.RivalClimbed)
                return new MarqueeEvent { Week = week, Kind = MarqueeKind.RivalMoves, Tier = 0, Headline = "" };
            if (titleChange != null)
                return new MarqueeEvent { Week = week, Kind = MarqueeKind.TitleChange, Tier = titleChange.Tier, Headline = "" };
            if (upW != null)
                return new MarqueeEvent
                {
                    Week = week, Kind = MarqueeKind.BigUpset, Tier = upW.Tier, PromotionId = upW.PromotionId,
                    Headline = news.Compose("news.upset", NewsBank.Slots("winner", upW.Name, "loser", upL.Name, "promotion", upPromo)),
                };
            return new MarqueeEvent { Week = week, Kind = MarqueeKind.None };
        }

        // ------------------------------------------------------------------ the Rival

        /// <summary>
        /// Abstract climb, loosely coupled to the player (stays within ±1 tier of the player as the player climbs).
        /// A player fall NEVER drops the rival.
        /// </summary>
        void TickRival(Random rng, int week, WorldTickInput input, RivalState rival, NewsBank news, WorldTickOutput o)
        {
            var npc = Npc(rival.NpcId);
            if (npc == null || npc.Retired) return;
            rival.Progress += Balance.RivalProgressPerWeekMin + rng.NextDouble() * (Balance.RivalProgressPerWeekMax - Balance.RivalProgressPerWeekMin);
            bool catchUp = rival.Tier < input.PlayerTier - 1;
            bool earned = rival.Progress >= Balance.RivalClimbThreshold && rival.Tier < Balance.MaxTier && rival.Tier + 1 <= input.PlayerTier + 1;
            if (catchUp || earned)
            {
                rival.Tier++;
                rival.Climbs++;
                rival.Progress = 0;
                rival.TierHistory.Add(rival.Tier);
                if (!string.IsNullOrEmpty(rival.CurrentTitleId))
                {
                    var held = Title(rival.CurrentTitleId);
                    if (held != null && held.ChampionId == rival.NpcId) VacateTitle(held);
                    rival.CurrentTitleId = "";
                }
                var promos = PresetWrestlers.PromotionsAt(rival.Tier);
                PromotionDef dest = promos[0];
                foreach (var p in promos) if (p.IsAntagonist) dest = p;
                npc.Tier = rival.Tier;
                npc.PromotionId = dest.Id;
                RecentreStats(npc, Balance.OpponentStatBase[rival.Tier] + Balance.RivalStatBonus);
                o.RivalClimbed = true;
                string line = news.Compose("news.rival_climb", NewsBank.Slots("rival", rival.Name, "manager", rival.ManagerName, "promotion", dest.Name, "player", input.PlayerName));
                o.RivalNews.Add(line);
                o.News.Add(new NewsItem { Week = week, Tier = rival.Tier, Kind = "rival", Headline = line });
                return;
            }

            if (!RivalWaits && string.IsNullOrEmpty(rival.CurrentTitleId) && rng.NextDouble() < Balance.RivalTitleChance)
            {
                var t = TopTitle(npc.PromotionId);
                if (t != null && !t.ChampionIsPlayer)
                {
                    t.Vacated = !t.Vacant;
                    CrownNpc(t, week, rival.NpcId);
                    rival.CurrentTitleId = t.Id;
                    rival.Titles++;
                    o.RivalWonTitle = true;
                    string line = news.Compose("news.rival_title", NewsBank.Slots("rival", rival.Name, "manager", rival.ManagerName, "title", t.Name, "player", input.PlayerName));
                    o.RivalNews.Add(line);
                    o.News.Add(new NewsItem { Week = week, Tier = rival.Tier, Kind = "rival", Headline = line });
                    return;
                }
            }

            if (rng.NextDouble() < Balance.RivalManagerTauntChance)
            {
                o.RivalTaunt = true;
                string line = news.Compose(rival.ManagerName == PresetWrestlers.RivalManagerName ? "news.rival_taunt" : "news.rival_taunt.later", NewsBank.Slots("rival", rival.Name, "manager", rival.ManagerName, "player", input.PlayerName, "hometown", input.PlayerHometown));
                o.News.Add(new NewsItem { Week = week, Tier = rival.Tier, Kind = "rival", Headline = line });
            }
        }
    }
}
