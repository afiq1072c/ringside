using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// Highlights Reel cut: rank finishers (incl. the Pin/Submission) > near-falls/kickouts (2.9s first) > hot tags >
    /// structure drama (finisher teases, fighting spirit, fire-ups, strike exchanges, the first cut-off) >
    /// big outside spots (dives, barricade whips, apron spots) > big momentum swings (largest single-tick momentum changes) > opening, take the top N by priority,
    /// then sort chronologically. At most one highlight per tick (the moment, not every event in it).
    /// Returns event indices into MatchResult.Events. Pure C#, deterministic.
    /// </summary>
    public static class HighlightSelector
    {
        public enum Category { Finisher = 0, NearFall = 1, HotTag = 2, Drama = 3, Sequence = 4, OutsideSpot = 5, Swing = 6, Opening = 7 }

        public struct Candidate
        {
            public int EventIndex;
            public int Tick;
            public Category Category;
            /// <summary>Within-category weight (higher first).</summary>
            public double Weight;
        }

        public static List<int> Select(MatchResult result, int max = Balance.HighlightMax)
        {
            var picked = new List<int>();
            foreach (var c in Rank(result))
            {
                if (picked.Count >= max) break;
                picked.Add(c.EventIndex);
            }
            picked.Sort();
            return picked;
        }

        /// <summary>All candidates in priority order (one per tick). Exposed for the reel UI and tests.</summary>
        public static List<Candidate> Rank(MatchResult result)
        {
            var byTick = new Dictionary<int, Candidate>();
            var events = result.Events;
            var last = new double[4];
            for (int s = 0; s < 4; s++) last[s] = Balance.MomentumStart;
            var swingThisTick = new Dictionary<int, (int idx, double mag)>();
            int firstMove = -1;
            bool firstCutOff = false;
            var moveOfTick = new Dictionary<int, int>();

            foreach (var e in events)
            {
                switch (e.Type)
                {
                    case MatchEventType.Finisher:
                        Offer(byTick, e, Category.Finisher, 1.0);
                        break;
                    case MatchEventType.Pin:
                    case MatchEventType.Submission:
                    case MatchEventType.TimeLimit:
                    case MatchEventType.CountOut:
                    case MatchEventType.Disqualification:
                        Offer(byTick, e, Category.Finisher, 2.0);
                        break;
                    case MatchEventType.Weapon:
                        if (e.Detail == "table broken") Offer(byTick, e, Category.Drama, 3.0);
                        break;
                    case MatchEventType.Fall:
                        Offer(byTick, e, Category.Finisher, 1.5);
                        break;
                    case MatchEventType.PinSave:
                        if (e.Detail != MatchSimulator.PinSaveCutOff) Offer(byTick, e, Category.NearFall, 2.0);
                        break;
                    case MatchEventType.NearFall:
                        // Finisher kickouts first, then the 2.9s, clear twos, roll-up one-counts.
                        Offer(byTick, e, Category.NearFall, e.Value >= 1 ? 2.0 : e.Detail == Balance.CountClose ? Balance.HighlightNearFallCloseWeight
                              : e.Detail == Balance.CountOne ? Balance.HighlightNearFallOneWeight : Balance.HighlightNearFallTwoWeight);
                        break;
                    case MatchEventType.Kickout:
                        Offer(byTick, e, Category.NearFall, 0.5);
                        break;
                    case MatchEventType.HotTag:
                        Offer(byTick, e, Category.HotTag, e.Value);
                        break;
                    case MatchEventType.Dive:
                        // Dives make the reel even when they miss (the crash is the highlight).
                        Offer(byTick, e, Category.OutsideSpot, e.Hit ? Balance.HighlightDiveWeight : Balance.HighlightDiveMissWeight);
                        break;
                    case MatchEventType.BarricadeWhip:
                        if (e.Hit) Offer(byTick, e, Category.OutsideSpot, Balance.HighlightBarricadeWeight);
                        break;
                    case MatchEventType.ApronSpot:
                        if (e.Hit) Offer(byTick, e, Category.OutsideSpot, Balance.HighlightApronWeight);
                        break;
                    case MatchEventType.FinisherTease:
                        Offer(byTick, e, Category.Drama, Balance.HighlightTeaseWeight);
                        break;
                    case MatchEventType.Surprise:
                        Offer(byTick, e, Category.Drama, Balance.HighlightSurpriseWeight);
                        break;
                    case MatchEventType.FightingSpirit:
                        Offer(byTick, e, Category.Drama, Balance.HighlightFightingSpiritWeight);
                        break;
                    case MatchEventType.FireUp:
                        Offer(byTick, e, Category.Drama, Balance.HighlightFireUpWeight);
                        break;
                    case MatchEventType.StrikeExchange:
                        if (e.Detail == "won") Offer(byTick, e, Category.Drama, Balance.HighlightStrikeExchangeWeight);
                        break;
                    case MatchEventType.CutOff:
                        if (!firstCutOff) { firstCutOff = true; Offer(byTick, e, Category.Drama, Balance.HighlightFirstCutOffWeight); }
                        break;
                    case MatchEventType.MomentumChange:
                        if (e.Actor >= 0 && e.Actor < 4)
                        {
                            double mag = Math.Abs(e.Value - last[e.Actor]);
                            last[e.Actor] = e.Value;
                            if (!swingThisTick.TryGetValue(e.Tick, out var cur) || mag > cur.mag) swingThisTick[e.Tick] = (e.Index, mag);
                        }
                        break;
                    case MatchEventType.Move:
                        if (firstMove < 0) firstMove = e.Index;
                        if (!moveOfTick.ContainsKey(e.Tick)) moveOfTick[e.Tick] = e.Index;
                        break;
                    case MatchEventType.Tag:
                        if (!moveOfTick.ContainsKey(e.Tick)) moveOfTick[e.Tick] = e.Index;
                        break;
                }
            }
            // Great sequences (docs/sequential_wrestling_research.md): long exchanges, counters of counters, whole recipes.
            // The reel starts at the exchange's first link.
            var exFirst = new Dictionary<int, MatchEvent>();
            var exTicks = new Dictionary<int, HashSet<int>>();
            var exDepth = new Dictionary<int, int>();
            var exRecipe = new HashSet<int>();
            foreach (var e in events)
            {
                if (e.Exchange <= 0 || e.Type != MatchEventType.Move) continue;
                if (!exFirst.ContainsKey(e.Exchange)) { exFirst[e.Exchange] = e; exTicks[e.Exchange] = new HashSet<int>(); exDepth[e.Exchange] = 0; }
                exTicks[e.Exchange].Add(e.Tick);
                if (e.Depth > exDepth[e.Exchange]) exDepth[e.Exchange] = e.Depth;
                if (e.Recipe > 0) exRecipe.Add(e.Exchange);
            }
            foreach (var kv in exFirst)
            {
                int links = exTicks[kv.Key].Count, depth = exDepth[kv.Key];
                double score = links + depth * Balance.HighlightSequenceDepthWeight + (exRecipe.Contains(kv.Key) ? Balance.HighlightSequenceRecipeBonus : 0);
                if (score >= Balance.HighlightSequenceMinScore) Offer(byTick, kv.Value, Category.Sequence, score);
            }

            foreach (var kv in swingThisTick)
                if (kv.Value.mag >= Balance.HighlightMinSwing)
                    // The reel shows the move that caused the swing, not the bar update.
                    Offer(byTick, events[moveOfTick.TryGetValue(kv.Key, out int mi) ? mi : kv.Value.idx], Category.Swing, kv.Value.mag);
            if (firstMove >= 0) Offer(byTick, events[firstMove], Category.Opening, 0);

            var list = new List<Candidate>(byTick.Values);
            list.Sort((a, b) =>
            {
                int c = a.Category.CompareTo(b.Category);
                if (c != 0) return c;
                c = b.Weight.CompareTo(a.Weight);
                if (c != 0) return c;
                c = b.Tick.CompareTo(a.Tick); // later moments matter more (closer to the finish)
                return c != 0 ? c : a.EventIndex.CompareTo(b.EventIndex);
            });
            return list;
        }

        static void Offer(Dictionary<int, Candidate> byTick, MatchEvent e, Category cat, double weight)
        {
            var cand = new Candidate { EventIndex = e.Index, Tick = e.Tick, Category = cat, Weight = weight };
            if (!byTick.TryGetValue(e.Tick, out var cur)) { byTick[e.Tick] = cand; return; }
            // Keep the better category; inside the same category keep the FIRST event of the moment (replay starts there).
            if (cat < cur.Category) byTick[e.Tick] = cand;
            else if (cat == cur.Category && weight > cur.Weight) { cur.Weight = weight; byTick[e.Tick] = cur; }
        }
    }
}
