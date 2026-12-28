using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Quality
{
    /// <summary>
    /// THE 5-STAR FORMULA (exact, see docs/SPEC.md).
    ///   Match Quality = clamp(PreMatchHype + InMatchPerformance, 1.0, 5.0), display rounded to nearest 0.5.
    ///   PreMatchHype (0..2)        = rivalry heat + stakes + crowd investment + career moment
    ///   InMatchPerformance (0..3)  = internal logic + shape + crowd investment + finish payoff + novelty
    /// Reads ONLY the config, the event log and MatchResult.CrowdSeries (the sim's crowd channel:
    /// crowd is never recomputed here). Every number is a named const in Balance.
    /// Pure C#.
    /// </summary>
    public static class MatchQualityScorer
    {
        /// <summary>The event types that count toward Novelty/execution VARIETY.</summary>
        public static readonly MatchEventType[] VarietyTypes =
        {
            MatchEventType.Tag, MatchEventType.HotTag, MatchEventType.Finisher, MatchEventType.NearFall,
            MatchEventType.Counter, MatchEventType.Reversal, MatchEventType.Comeback, MatchEventType.Signature, MatchEventType.PinSave,
        };

        // ================================================================== pre-match hype

        /// <summary>Pre-match hype (0..2), shown on the Tale of the Tape before the bell.</summary>
        public static HypeReport ComputeHype(MatchConfig cfg, double avgPopularity)
        {
            var h = new HypeReport();
            h.Rivalry = Balance.HypeRivalryWeight * Clamp01(cfg.RivalryMeter / 100.0);
            h.Stakes = Math.Max(StakesValue(cfg.Stakes), cfg.Occasion);
            double tierCrowd = Balance.BaseCrowd[ClampTier(cfg.Tier)];
            h.Crowd = Balance.HypeCrowdWeight * Clamp01(tierCrowd / 100.0) * Clamp01(avgPopularity / 100.0);
            h.CareerMoment = cfg.CareerMomentFlag ? Balance.HypeCareerMoment : 0.0; // only ONE moment counts
            h.Total = Clamp(h.Rivalry + h.Stakes + h.Crowd + h.CareerMoment, 0, Balance.HypeMax);
            return h;
        }

        public static double StakesValue(Stakes s)
        {
            switch (s)
            {
                case Stakes.Title: return Balance.HypeStakesTitle;
                case Stakes.Grudge: return Balance.HypeStakesGrudge;
                case Stakes.TournamentLate: return Balance.HypeStakesTournamentLate;
                case Stakes.TournamentEarly: return Balance.HypeStakesTournamentEarly;
                default: return Balance.HypeStakesStandard;
            }
        }

        // ================================================================== full score

        /// <summary>Full score from the event log (reads the sim's crowd channel; never recomputes crowd).</summary>
        public static QualityReport Score(MatchConfig cfg, MatchResult result, double avgPopularity)
        {
            var r = new QualityReport { Hype = ComputeHype(cfg, avgPopularity) };
            var notes = new List<string>();
            var log = new LogView(cfg, result);

            r.InternalLogic = InternalLogic(cfg, result, log, notes);
            r.Shape = Shape(log, notes);
            r.CrowdInvestment = CrowdInvestment(result, notes);
            r.FinishPayoff = FinishPayoff(log, notes);
            r.Novelty = Novelty(cfg, log, notes);

            r.Performance = Clamp(r.InternalLogic + r.Shape + r.CrowdInvestment + r.FinishPayoff + r.Novelty, 0, Balance.PerformanceMax);
            double plan = Balance.PlanStars[(int)cfg.PlanA]; // the player's plan trades the show for safety, or back
            if (plan != 0) notes.Add($"game plan {plan:+0.00;-0.00}");
            double charisma = CharismaStars(cfg);
            if (Math.Abs(charisma) >= 0.05) notes.Add($"charisma {charisma:+0.00;-0.00}");
            r.Beyond = Beyond(cfg, result, r, log); r.Quiet = cfg.StoleOneLately;
            if (r.Beyond > 0) notes.Add($"better than its billing +{r.Beyond:0.00}");
            r.Stars = Clamp(r.Hype.Total + r.Performance + r.Beyond + plan + charisma, Balance.QualityMin, Balance.QualityMax);
            r.DisplayStars = RoundToHalf(r.Stars);
            r.Notes = string.Join("; ", notes);
            r.Tier = ClampTier(cfg.Tier);
            r.NearFalls = log.NearFallsBeforeFinish;
            r.FinisherEnding = log.FinishedWithFinisher;
            r.SurpriseEnding = log.SurprisePin;
            r.NobodyPinnedEnding = result.FinishType == FinishType.CountOut || result.FinishType == FinishType.Disqualification;
            return r;
        }

        /// <summary>An ordinary match that tells a story, springs a surprise or is simply wrestled well beats what the house came for.</summary>
        static double Beyond(MatchConfig cfg, MatchResult result, QualityReport r, LogView log)
        {
            if (log.NoFall || log.FinishTick < 0 || result.Story == MatchStory.Squash) return 0;
            double room = Clamp01(1.0 - (r.Hype.Total - cfg.Occasion) / Balance.BeyondNoSurpriseHype);
            double v = Balance.BeyondPerPoint * Math.Max(0, r.Performance - Balance.BeyondParByTier[ClampTier(cfg.Tier)]);
            if (result.Story > MatchStory.Classic) v += Balance.BeyondStory;
            if (result.Surprise != MatchSurprise.None) v += Balance.BeyondSurprise;
            return Clamp(v * room, 0, Balance.BeyondMax);
        }

        /// <summary>Stars the wrestlers' presence adds: their average Charisma against what is usual on this tier.</summary>
        public static double CharismaStars(MatchConfig cfg)
        {
            double sum = 0; int n = 0;
            foreach (var w in cfg.TeamA) { sum += w.Charisma; n++; }
            foreach (var w in cfg.TeamB) { sum += w.Charisma; n++; }
            double x = (sum / n - Balance.OpponentStatBase[cfg.Tier] - Balance.CharismaStarsUsualAbove) * Balance.CharismaStarsPerPoint;
            return Math.Max(-Balance.CharismaStarsMax, Math.Min(Balance.CharismaStarsMax, x));
        }

        public static double RoundToHalf(double stars) => Math.Round(stars * 2.0, MidpointRounding.AwayFromZero) / 2.0;

        // ================================================================== internal logic (0..0.6)

        static double InternalLogic(MatchConfig cfg, MatchResult result, LogView log, List<string> notes)
        {
            double debt = RecomputeSellingDebt(cfg, result.Events);
            double score = Balance.InternalLogicDebtWeight * (1.0 - Clamp01(debt / Balance.DebtNormalizer));
            notes.Add($"selling debt {debt:0.#} (logic {score:0.00})");

            // CALLBACK BONUS: an established trait fired and mattered.
            string paidOff = null;
            foreach (var e in result.Events)
            {
                if (e.Type != MatchEventType.TraitFired || e.Tick > log.FinishTick) continue;
                bool ownerWon = e.Actor >= 0 && MatchSimulator.TeamOf(e.Actor) == log.WinningTeam;
                if (e.Value >= 1 || ownerWon) { paidOff = e.Detail; break; }
            }
            if (paidOff != null) { score += Balance.CallbackBonus; notes.Add($"trait callback ({paidOff}) +{Balance.CallbackBonus:0.0}"); }

            // TRAIT IGNORED: a Glass Cannon in a long brawl with no payoff.
            if (log.FinishTick >= Balance.GlassCannonExpectedPayoffTicks)
            {
                for (int s = 0; s < 4; s++)
                {
                    var w = log.Wrestler(s);
                    if (w == null || !w.Has(Trait.GlassCannon)) continue;
                    if (!log.TraitFiredFor(s, Trait.GlassCannon))
                    {
                        score -= Balance.TraitIgnoredPenalty;
                        notes.Add($"trait ignored (Glass Cannon {w.Name}) -{Balance.TraitIgnoredPenalty:0.0}");
                        break;
                    }
                }
            }
            return Clamp(score, 0, Balance.InternalLogicMax);
        }

        /// <summary>
        /// Selling debt at the finish, rebuilt from Interaction events: big hits add MoveDef.Debt (Veteran
        /// attackers less), rest holds relieve it, misses and quiet hits bleed it off, a countered finisher
        /// changes nothing. Mirrors MatchSimulator.ApplyDebt exactly (a test asserts they agree).
        /// </summary>
        public static double RecomputeSellingDebt(MatchConfig cfg, List<MatchEvent> events)
        {
            double debt = 0;
            foreach (var e in events)
            {
                if (e.Type == MatchEventType.FallStart) { debt *= Balance.FallRestDebtFactor; continue; }
                if (e.Type != MatchEventType.Interaction) continue;
                var move = MoveCatalog.ByName(e.MoveName);
                if (move == null) continue;
                if (move.Kind == MoveKind.Finisher && !e.Hit) continue;
                bool vet = WrestlerAt(cfg, e.Actor)?.Has(Trait.Veteran) ?? false;
                if (e.Hit && move.Kind == MoveKind.RestHold) debt = Math.Max(0, debt - Balance.RestHoldDebtRelief);
                else if (e.Hit && move.Debt > 0) debt += move.Debt * (vet ? Balance.VeteranDebtMultiplier : 1.0);
                else debt = Math.Max(0, debt - Balance.DebtDecayPerQuietTick);
            }
            return debt;
        }

        // ================================================================== shape (0..0.8)

        static double Shape(LogView log, List<string> notes)
        {
            // VARIANCE SLOPE: momentum volatility per phase; ideal = low early, rising mid, peak in the finish window.
            log.PhaseVolatility(out double open, out double mid, out double fin);
            double rise = fin - open;
            double slope = Balance.ShapeSlopeWeight * Clamp01(rise / Balance.ShapeSlopeFull);
            bool monotonic = open <= mid && mid <= fin;
            if (!monotonic) slope *= Balance.ShapeNonMonotonicFactor;
            notes.Add($"volatility open {open:0.0} / mid {mid:0.0} / finish {fin:0.0}{(monotonic ? "" : " (uneven build)")} slope {slope:0.00}");

            // NEAR-FALL COUNT: each +0.15, diminishing after 3, capped at 4, spam beyond that costs.
            int n = log.NearFallsBeforeFinish;
            double nf = NearFallScore(n);
            notes.Add($"{n} near-fall{(n == 1 ? "" : "s")} {nf:+0.00;-0.00}" + (n > Balance.NearFallCap ? " (kickout spam)" : ""));
            return Clamp(slope + nf, 0, Balance.ShapeMax);
        }

        public static double NearFallScore(int n)
        {
            int full = Math.Min(n, Balance.NearFallFullValueCount);
            int diminished = Math.Max(0, Math.Min(n, Balance.NearFallCap) - Balance.NearFallFullValueCount);
            int spam = Math.Max(0, n - Balance.NearFallCap);
            return full * Balance.NearFallValue
                 + diminished * Balance.NearFallValue * Balance.NearFallDiminishedFactor
                 - spam * Balance.NearFallSpamPenalty;
        }

        // ================================================================== crowd investment (0..0.5)

        static double CrowdInvestment(MatchResult result, List<string> notes)
        {
            var series = result.CrowdSeries;
            if (series == null || series.Count == 0) { notes.Add("no crowd channel"); return 0; }
            double sum = 0, peak = 0;
            foreach (var c in series) { sum += c; if (c > peak) peak = c; }
            double mean = sum / series.Count;
            double v = Balance.CrowdInvestmentMax * (Balance.CrowdInvestmentMeanWeight * Clamp01(mean / 100.0)
                                                    + Balance.CrowdInvestmentPeakWeight * Clamp01(peak / 100.0));
            notes.Add($"crowd mean {mean:0} peak {peak:0}");
            return Clamp(v, 0, Balance.CrowdInvestmentMax);
        }

        // ================================================================== finish payoff (0..0.7)

        static double FinishPayoff(LogView log, List<string> notes)
        {
            if (log.FinishTick < 0) { notes.Add("no finish"); return 0; }
            double v = 0;
            if (log.FinishedWithFinisher) { v += Balance.FinishFinisherBonus; notes.Add($"finisher +{Balance.FinishFinisherBonus:0.0}"); }

            else if (log.SurprisePin) { v += Balance.FinishSurpriseBonus; notes.Add($"out of nowhere +{Balance.FinishSurpriseBonus:0.0}"); }

            bool exchange = false;
            foreach (var t in log.NearFallTicks)
                if (t < log.FinishTick && t >= log.FinishTick - Balance.FinishNearFallLookback) exchange = true;
            if (exchange) { v += Balance.FinishFromNearFallBonus; notes.Add($"finish out of a near-fall exchange +{Balance.FinishFromNearFallBonus:0.0}"); }

            if (log.WinnerTrailedBeforeFinish(Balance.FinishComebackLookback))
            { v += Balance.FinishComebackBonus; notes.Add($"comeback finish +{Balance.FinishComebackBonus:0.0}"); }

            if (log.CallbackFinisher && !log.NoFall) { v += Balance.FinishCallbackBonus; notes.Add($"callback finisher +{Balance.FinishCallbackBonus:0.0}"); }

            if (log.NearFallsBeforeFinish == 0 && !log.NoFall) { v -= Balance.FinishSquashPenalty; notes.Add($"squash -{Balance.FinishSquashPenalty:0.0}"); }
            return Clamp(v, 0, Balance.FinishPayoffMax);
        }

        // ================================================================== novelty (0..0.4)

        static double Novelty(MatchConfig cfg, LogView log, List<string> notes)
        {
            int distinct = 0;
            foreach (var t in VarietyTypes) if (log.Seen(t)) distinct++;
            double v = Balance.NoveltyMax * Math.Min(1.0, distinct / Balance.NoveltyDistinctTypesForFull);
            notes.Add($"variety {distinct}/{Balance.NoveltyDistinctTypesForFull:0}");
            if (cfg.HasHistory || cfg.RivalryMeter > 0) { v += Balance.ChemistryBonus; notes.Add($"chemistry +{Balance.ChemistryBonus:0.0}"); }
            return Clamp(v, 0, Balance.NoveltyMax);
        }

        // ================================================================== helpers

        static WrestlerSnapshot WrestlerAt(MatchConfig cfg, int slot)
        {
            if (cfg == null || slot < 0 || slot > 3) return null;
            var team = slot < 2 ? cfg.TeamA : cfg.TeamB;
            int i = slot % 2;
            return i < team.Count ? team[i] : null;
        }

        static int ClampTier(int t) => t < 0 ? 0 : t > 3 ? 3 : t;
        static double Clamp01(double x) => x < 0 ? 0 : x > 1 ? 1 : x;
        static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>One pass over the event log: finish, near-falls, per-tick legal momentum, phases.</summary>
        sealed class LogView
        {
            readonly MatchConfig _cfg;
            readonly HashSet<MatchEventType> _seen = new HashSet<MatchEventType>();
            readonly HashSet<long> _traits = new HashSet<long>();
            public readonly List<int> NearFallTicks = new List<int>();
            public int FinishTick = -1, WinnerSlot = -1, LoserSlot = -1, WinningTeam;
            public int NearFallsBeforeFinish;
            public bool SurprisePin, FinishedWithFinisher, CallbackFinisher;
            /// <summary>Over without a pin or a submission: no finisher to reward, and no squash either.</summary>
            public bool NoFall;
            int _lastTick;
            int _openingEnd = -1, _finishStart = -1;
            /// <summary>[slot][tick] momentum at the end of each tick (tick 0 = start).</summary>
            readonly double[][] _m = new double[4][];
            /// <summary>[team][tick] legal slot at the end of each tick.</summary>
            readonly int[][] _legal = new int[2][];

            public LogView(MatchConfig cfg, MatchResult result)
            {
                _cfg = cfg;
                var ev = result.Events;
                WinningTeam = result.WinningTeam;
                WinnerSlot = result.WinnerSlot; LoserSlot = result.LoserSlot;
                foreach (var e in ev) if (e.Tick > _lastTick) _lastTick = e.Tick;
                if (result.Ticks > _lastTick) _lastTick = result.Ticks;

                var finisherKickouts = new HashSet<long>();
                foreach (var e in ev)
                {
                    if (MatchEventTypes.IsFinish(e.Type))
                    {
                        if (FinishTick < 0)
                        {
                            SurprisePin = e.Detail == MatchSimulator.SurprisePin;
                            NoFall = e.Type == MatchEventType.TimeLimit || MatchEventTypes.IsIrregularFinish(e.Type);
                            FinishTick = e.Tick; WinnerSlot = e.Actor; LoserSlot = e.Target; WinningTeam = MatchSimulator.TeamOf(e.Actor);
                            CallbackFinisher = finisherKickouts.Contains(e.Actor * 10L + e.Target) || e.Detail == "callback";
                        }
                        continue;
                    }
                    if (FinishTick >= 0) continue;
                    _seen.Add(e.Type);
                    switch (e.Type)
                    {
                        case MatchEventType.FallStart:
                            NearFallsBeforeFinish = 0; // each fall builds its own near-falls: kickout spam is judged per fall
                            break;
                        case MatchEventType.NearFall:
                            NearFallTicks.Add(e.Tick); NearFallsBeforeFinish++;
                            if (e.Value >= 1) finisherKickouts.Add(e.Actor * 10L + e.Target);
                            break;
                        case MatchEventType.TraitFired:
                            if (Enum.TryParse(e.Detail, out Trait t)) _traits.Add(e.Actor * 100L + (int)t);
                            break;
                        case MatchEventType.PhaseChange:
                            if (_openingEnd < 0 && e.Detail != nameof(Phase.Opening)) _openingEnd = e.Tick;
                            if (_finishStart < 0 && e.Detail == nameof(Phase.FinishWindow)) _finishStart = e.Tick;
                            break;
                    }
                }
                // The finishing Finisher may share the Pin's tick; it was recorded as "seen" above.
                if (FinishTick >= 0)
                {
                    foreach (var e in ev)
                        if (e.Type == MatchEventType.Finisher && e.Tick == FinishTick && e.Actor == WinnerSlot) FinishedWithFinisher = true;
                    // A finisher NearFall on the finish tick can't happen (pins end it), so near-falls are all prior.
                }
                int end = FinishTick >= 0 ? FinishTick : _lastTick;
                BuildMomentum(ev, end);
            }

            void BuildMomentum(List<MatchEvent> ev, int end)
            {
                for (int s = 0; s < 4; s++) _m[s] = new double[end + 1];
                for (int t = 0; t < 2; t++) _legal[t] = new int[end + 1];
                var cur = new double[4];
                for (int s = 0; s < 4; s++) cur[s] = Balance.MomentumStart;
                int[] legal = { 0, 2 };
                int k = 0;
                for (int tick = 0; tick <= end; tick++)
                {
                    while (k < ev.Count && ev[k].Tick <= tick)
                    {
                        var e = ev[k++];
                        if (e.Type == MatchEventType.MomentumChange && e.Actor >= 0 && e.Actor < 4) cur[e.Actor] = e.Value;
                        else if (e.Type == MatchEventType.Tag && e.Target >= 0) legal[MatchSimulator.TeamOf(e.Target)] = e.Target;
                    }
                    for (int s = 0; s < 4; s++) _m[s][tick] = cur[s];
                    _legal[0][tick] = legal[0]; _legal[1][tick] = legal[1];
                }
            }

            public bool Seen(MatchEventType t) => _seen.Contains(t);
            public bool TraitFiredFor(int slot, Trait t) => _traits.Contains(slot * 100L + (int)t);
            public WrestlerSnapshot Wrestler(int slot) => WrestlerAt(_cfg, slot);

            int End => _m[0].Length - 1;

            /// <summary>Mean |momentum change| per tick of the two legal wrestlers, per phase segment.</summary>
            public void PhaseVolatility(out double open, out double mid, out double fin)
            {
                int end = End;
                int openEnd = _openingEnd > 0 ? _openingEnd : (int)(end * Balance.OpeningEndFraction);
                int finStart = _finishStart > 0 ? _finishStart : (int)(end * Balance.FinishWindowStartFraction);
                if (finStart < openEnd) finStart = openEnd;
                open = MeanVol(1, openEnd - 1);
                mid = MeanVol(openEnd, finStart - 1);
                fin = MeanVol(finStart, end);
            }

            double MeanVol(int from, int to)
            {
                if (from < 1) from = 1;
                if (to > End) to = End;
                if (to < from) return 0;
                double sum = 0;
                for (int t = from; t <= to; t++)
                {
                    double v = 0;
                    for (int team = 0; team < 2; team++)
                    {
                        int s = _legal[team][t];
                        v += Math.Abs(_m[s][t] - _m[s][t - 1]);
                    }
                    sum += v / 2.0;
                }
                return sum / (to - from + 1);
            }

            /// <summary>Comeback finish: the winner had LOWER average momentum than the loser over the prior ticks.</summary>
            public bool WinnerTrailedBeforeFinish(int lookback)
            {
                if (FinishTick < 1 || WinnerSlot < 0 || LoserSlot < 0) return false;
                double w = 0, l = 0; int n = 0;
                for (int t = Math.Max(0, FinishTick - lookback); t < FinishTick; t++) { w += _m[WinnerSlot][t]; l += _m[LoserSlot][t]; n++; }
                return n > 0 && w < l;
            }
        }
    }
}
