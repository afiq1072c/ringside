using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// The cut of a match for the screen. The sim resolves about one move a tick, which is far more than anyone can follow.
    /// This runs the same match ahead of the audience (same config, seed and interventions, so the same match) and picks the
    /// exchanges worth watching: everything that turns the match is always shown, routine exchanges only while the beat's
    /// budget of moves lasts, the least interesting left out whole. An exchange left out simply is not shown: the sim still
    /// plays it, so the winner, the score and the replay never change. Pure C#, no effect on the sim or its dice.
    /// </summary>
    public sealed class FightCut
    {
        readonly List<List<MatchEvent>> _events = new List<List<MatchEvent>>();
        readonly List<MatchBeat> _beats = new List<MatchBeat>();
        readonly WrestlerStyle[] _styles = new WrestlerStyle[4];
        bool[] _shown = new bool[1];

        /// <summary>A title, grudge or late tournament match: its finish takes longer on screen.</summary>
        public bool MainEvent { get; private set; }
        /// <summary>How the match is told.</summary>
        public MatchStory Story { get; private set; }
        /// <summary>A wrestling clinic: holds come first, and they last.</summary>
        public bool Clinic => Story == MatchStory.Clinic;
        /// <summary>Ticks of the whole match.</summary>
        public int Ticks => _events.Count - 1;
        /// <summary>Is this tick on screen? (Anything past the end is.)</summary>
        public bool Shows(int tick) => tick < 1 || tick >= _shown.Length || _shown[tick];
        public MatchBeat BeatAt(int tick) => tick >= 0 && tick < _beats.Count ? _beats[tick] : MatchBeat.Finish;
        public IList<MatchEvent> EventsAt(int tick) => tick >= 0 && tick < _events.Count ? _events[tick] : new List<MatchEvent>();

        /// <summary>The first shown tick after <paramref name="tick"/> (the last tick if none).</summary>
        public int NextShown(int tick)
        {
            for (int t = tick + 1; t < _shown.Length; t++) if (_shown[t]) return t;
            return Ticks;
        }

        FightCut() { }

        /// <summary>The style of the man whose move decided this tick (null = nobody's).</summary>
        public WrestlerStyle StyleAt(int tick)
        {
            var main = MainOf(EventsAt(tick));
            return main == null || main.Actor < 0 || main.Actor > 3 ? null : _styles[main.Actor];
        }

        /// <summary>Moves a minute in this stretch compared to normal: the men on top set the pace.</summary>
        double TempoOf(int from, int to)
        {
            double sum = 0; int n = 0;
            for (int t = from; t <= to; t++) { var s = StyleAt(t); if (s != null) { sum += s.Tempo; n++; } }
            return n > 0 ? sum / n : 1.0;
        }

        /// <param name="realSeconds">How long the match lasts on screen at 1x (its clock).</param>
        public static FightCut Build(MatchConfig cfg, Func<int, double> realSeconds, Action<MatchSimulator> prepare = null)
        {
            var sim = new MatchSimulator(cfg);
            prepare?.Invoke(sim);
            var cut = new FightCut { MainEvent = MatchBillingRules.Infer(cfg) == MatchBilling.MainEvent, Story = sim.Story };
            List<MatchEvent> tick = new List<MatchEvent>();
            sim.OnEvent += e => tick.Add(e);
            cut._events.Add(new List<MatchEvent>()); cut._beats.Add(MatchBeat.FeelingOut);
            while (!sim.IsOver)
            {
                tick = new List<MatchEvent>();
                sim.Step();
                cut._events.Add(tick); cut._beats.Add(sim.CurrentBeat);
            }
            for (int s = 0; s < 4; s++) { var team = s < 2 ? cfg.TeamA : cfg.TeamB; if (s % 2 < team.Count) cut._styles[s] = WrestlerStyle.For(team[s % 2]); }
            cut._shown = new bool[cut._events.Count];
            cut.Pick(realSeconds(cut.Ticks));
            return cut;
        }

        // ------------------------------------------------------------------ what a tick is

        /// <summary>The move of the tick (null when nothing was tried).</summary>
        public static MatchEvent MainOf(IList<MatchEvent> events)
        {
            foreach (var e in events) if (e.Type == MatchEventType.Interaction) return e;
            return null;
        }

        static MatchEvent Attempt(IList<MatchEvent> events)
        {
            foreach (var e in events) if (e.Type == MatchEventType.Move && e.Depth == 0) return e;
            return null;
        }

        public static bool IsWhip(string move) => move == MoveCatalog.IrishWhip.Name || move == MoveCatalog.CornerWhip.Name;

        /// <summary>Anything that turns the match, scores, or changes who is where: never left out.</summary>
        public static bool MustShow(IList<MatchEvent> events)
        {
            foreach (var e in events)
            {
                if (MatchEventTypes.IsOutside(e.Type)) return true;
                if ((e.Type == MatchEventType.Move || e.Type == MatchEventType.Interaction) && (e.ActorLocation != RingLocation.InRing || e.TargetLocation != RingLocation.InRing)) return true;
                switch (e.Type)
                {
                    case MatchEventType.NearFall: case MatchEventType.Kickout: case MatchEventType.Pin: case MatchEventType.Submission:
                    case MatchEventType.Fall: case MatchEventType.FallStart: case MatchEventType.TimeLimit: case MatchEventType.Overtime:
                    case MatchEventType.PinSave: case MatchEventType.MatchEnd: case MatchEventType.CountOut: case MatchEventType.Disqualification:
                    case MatchEventType.Finisher: case MatchEventType.FinisherTease: case MatchEventType.Signature:
                    case MatchEventType.Tag: case MatchEventType.HotTag: case MatchEventType.NearTag: case MatchEventType.DoubleTeam:
                    case MatchEventType.CutOff: case MatchEventType.FireUp: case MatchEventType.HopeSpot: case MatchEventType.FightingSpirit:
                    case MatchEventType.Urgency: // iron man: the man behind goes all out
                    case MatchEventType.StrikeExchange: case MatchEventType.Weapon: case MatchEventType.Blood: case MatchEventType.Intervention:
                    case MatchEventType.StoryBeat: case MatchEventType.Surprise:
                        return true;
                }
                if (e.MoveName == MoveCatalog.FinisherMoveId) return true;
            }
            return false;
        }

        /// <summary>An exchange can be picked up here: the two are on their feet and not already flying off the ropes or stuck in a corner.</summary>
        static bool CanStart(IList<MatchEvent> events)
        {
            var a = Attempt(events);
            return a == null || (a.From != RingPosition.RopeRun && a.From != RingPosition.Corner && a.From != RingPosition.Down);
        }

        /// <summary>How many moves the audience counts in this tick.</summary>
        static double Cost(IList<MatchEvent> events) => Attempt(events) != null || MainOf(events) != null ? 1.0 : 0.3;

        // ------------------------------------------------------------------ the pick

        struct Unit { public int From, To; public bool Must; }

        void Pick(double seconds)
        {
            var units = Units();
            foreach (var u in units) if (u.Must) for (int t = u.From; t <= u.To; t++) _shown[t] = true;

            for (int from = 1; from <= Ticks;)
            {
                // one stretch: the same beat, at most CutStretchTicks
                int to = from;
                while (to < Ticks && _beats[to + 1] == _beats[from] && to - from + 1 < Balance.CutStretchTicks) to++;
                double budget = Balance.CutMovesPerMinute[(int)_beats[from]] * TempoOf(from, to) * (Clinic && _beats[from] < MatchBeat.Comeback ? Balance.CutClinicMoves : 1.0) * seconds * (to - from + 1) / Ticks / 60.0;
                var open = new List<Unit>();
                foreach (var u in units)
                {
                    if (u.From < from || u.From > to) continue;
                    if (u.Must) for (int t = u.From; t <= u.To; t++) budget -= Cost(_events[t]);
                    else open.Add(u);
                }
                while (open.Count > 0)
                {
                    int best = -1; double bestScore = double.NegativeInfinity;
                    for (int i = 0; i < open.Count; i++)
                    {
                        double s = Score(open[i]);
                        if (s > bestScore) { bestScore = s; best = i; }
                    }
                    double cost = 0;
                    for (int t = open[best].From; t <= open[best].To; t++) cost += Cost(_events[t]);
                    if (cost <= budget + 0.5) // (half a move over is closer than half a move under)
                    {
                        budget -= cost;
                        for (int t = open[best].From; t <= open[best].To; t++) _shown[t] = true;
                    }
                    open.RemoveAt(best);
                    if (budget < 0.5) break;
                }
                from = to + 1;
            }
            LetCountersBreathe(units);
        }

        static bool IsFinisherTry(IList<MatchEvent> events)
        {
            foreach (var e in events) if (e.Type == MatchEventType.Move && e.MoveName == MoveCatalog.FinisherMoveId) return true;
            return false;
        }

        /// <summary>A finisher never follows a failed one straight away on screen: something of what the two did in between is always shown.</summary>
        void LetCountersBreathe(List<Unit> units)
        {
            int last = -1;
            for (int t = 1; t <= Ticks; t++)
            {
                if (!IsFinisherTry(_events[t])) continue;
                if (last > 0)
                {
                    int moves = 0;
                    for (int k = last + 1; k < t; k++) if (_shown[k] && MainOf(_events[k]) != null) moves++;
                    for (int i = units.Count - 1; i >= 0 && moves < Balance.CutMovesBetweenFinishers; i--)
                    {
                        var u = units[i];
                        if (u.From <= last || u.To > t || _shown[u.From]) continue;
                        for (int k = u.From; k <= u.To; k++) { _shown[k] = true; if (MainOf(_events[k]) != null) moves++; }
                    }
                }
                last = t;
            }
        }

        List<Unit> Units()
        {
            var units = new List<Unit>();
            for (int t = 1; t <= Ticks;)
            {
                int ex = ExchangeOf(t), end = t;
                if (ex > 0) while (end < Ticks && ExchangeOf(end + 1) == ex) end++;
                int first = -1;
                for (int k = t; k <= end && first < 0; k++) if (MustShow(_events[k]) || k == 1 || k == Ticks) first = k;
                bool must = first >= 0;
                // pick the exchange up late: two links before the moment that matters, or its last few links
                int want = must ? Math.Max(t, first - Balance.CutLeadLinks) : Math.Max(t, end - Balance.CutMaxLinks + 1);
                int start = want;
                while (start > t && !CanStart(_events[start])) start--;
                units.Add(new Unit { From = start, To = end, Must = must });
                t = end + 1;
            }
            return units;
        }

        int ExchangeOf(int tick)
        {
            foreach (var e in _events[tick]) if (e.Exchange > 0) return e.Exchange;
            return 0;
        }

        double Score(Unit u)
        {
            double score = 0, cost = 0;
            for (int t = u.From; t <= u.To; t++)
            {
                cost += Cost(_events[t]);
                foreach (var e in _events[t])
                {
                    if (e.Type == MatchEventType.TraitFired) score += 1;
                    if (e.Type != MatchEventType.Move) continue;
                    var mv = MoveCatalog.ByName(e.MoveName);
                    if (e.Depth > 0) score += Balance.CutCounterScore;
                    if (e.Depth == 0 && e.Recipe > 0 && t == u.From) score += Balance.CutRecipeScore;
                    if (e.Hit && mv != null) score += mv.Value;
                    if (Clinic && e.Hit && mv != null && mv.Kind == MoveKind.RestHold) score += Balance.CutClinicHoldScore;
                    if (IsWhip(e.MoveName)) score -= Balance.CutWhipPenalty;
                    if (SeenNear(e.MoveName, t)) score -= Balance.CutRepeatPenalty;
                }
                var main = MainOf(_events[t]);
                if (t == u.To && main != null && main.Hit && main.To == RingPosition.Down) score += Balance.CutKnockdownScore;
            }
            int gap = 0;
            while (gap < Balance.CutGapMaxTicks && !ShownAt(u.From - 1 - gap) && !ShownAt(u.To + 1 + gap)) gap++;
            return score / Math.Max(1.0, cost) + gap * Balance.CutGapScore;
        }

        bool ShownAt(int tick) => tick >= 1 && tick < _shown.Length && _shown[tick];

        bool SeenNear(string move, int tick)
        {
            for (int t = Math.Max(1, tick - Balance.CutRepeatTicks); t <= Math.Min(Ticks, tick + Balance.CutRepeatTicks); t++)
            {
                if (!_shown[t]) continue;
                var m = MainOf(_events[t]);
                if (m != null && m.MoveName == move) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Gives every shown tick its time (seconds in play-rate units, like every wait of the director). Each tick has a weight
    /// (how much it deserves) plus the time its scripted sequences take; after every tick what is left of the match's time is
    /// shared out again over what is left to show, so slow and fast stretches keep their shape and the match still ends on its clock.
    /// </summary>
    public sealed class FightPacer
    {
        readonly FightCut _cut;
        readonly double[] _restWeight, _restFixed;
        readonly double _target;
        double _spent;

        /// <param name="targetUnits">Length of the match in play-rate units (real seconds at 1x times Balance.PlayRate1x).</param>
        public FightPacer(FightCut cut, double targetUnits)
        {
            _cut = cut; _target = targetUnits;
            int n = cut.Ticks;
            _restWeight = new double[n + 2]; _restFixed = new double[n + 2];
            for (int t = n; t >= 1; t--)
            {
                bool on = cut.Shows(t);
                _restWeight[t] = _restWeight[t + 1] + (on ? WeightAt(t) : 0);
                _restFixed[t] = _restFixed[t + 1] + (on ? MatchPacing.EstimatedSequenceSeconds(cut.EventsAt(t), cut.MainEvent) : 0);
            }
        }

        /// <summary>How long this tick lasts in all, given what has been spent so far.</summary>
        public double BeatFor(int tick)
        {
            if (tick < 1 || tick > _cut.Ticks) return Balance.PaceQuiet;
            var ev = _cut.EventsAt(tick);
            double left = _target - _spent - _restFixed[tick];
            double k = Math.Max(Balance.PaceStretchMin, Math.Min(Balance.PaceStretchMax, left / Math.Max(0.1, _restWeight[tick])));
            return WeightAt(tick) * k + MatchPacing.EstimatedSequenceSeconds(ev, _cut.MainEvent);
        }

        /// <summary>The wait after presenting <paramref name="tick"/>, which took <paramref name="spent"/>. Call once per shown tick.</summary>
        public double HoldAfter(int tick, double spent)
        {
            double min = MatchPacing.IsMidLink(_cut.EventsAt(tick)) ? Balance.PaceHoldMid : Balance.PaceHoldEnd;
            double hold = Math.Max(min, BeatFor(tick) - Math.Max(0, spent));
            _spent += Math.Max(0, spent) + hold;
            return hold;
        }

        /// <summary>Part of the last hold was not used: it is shared out over the rest of the match.</summary>
        public void GiveBack(double seconds) => _spent -= Math.Max(0, seconds);

        /// <summary>The tick's weight in the hands of the man whose move it is: a quick style hurries its links, a heavy one lets the big ones sink in.</summary>
        double WeightAt(int tick)
        {
            var ev = _cut.EventsAt(tick);
            double w = Weight(ev, _cut.BeatAt(tick)) * ClinicHold(ev);
            var style = _cut.StyleAt(tick);
            if (style == null) return w;
            var main = FightCut.MainOf(ev);
            var mv = MoveCatalog.ByName(main.MoveName);
            return main.Hit && mv != null && mv.IsBig ? w * style.Linger : w / style.Tempo;
        }

        /// <summary>In a clinic a hold stays on much longer.</summary>
        double ClinicHold(IList<MatchEvent> events)
        {
            var main = _cut.Clinic ? FightCut.MainOf(events) : null;
            var mv = main != null && main.Hit ? MoveCatalog.ByName(main.MoveName) : null;
            return mv == null ? 1.0 : mv.Kind == MoveKind.RestHold ? Balance.PaceClinicHold : IsChainHold(mv) ? Balance.PaceClinicChainHold : 1.0;
        }

        static bool IsChainHold(MoveDef mv) => mv == MoveCatalog.LockUp || mv == MoveCatalog.SideHeadlock || mv == MoveCatalog.Wristlock || mv == MoveCatalog.ArmWringer || mv == MoveCatalog.Waistlock;

        /// <summary>What a tick deserves on screen (before the pacer scales it).</summary>
        public static double Weight(IList<MatchEvent> events, MatchBeat beat)
        {
            var main = FightCut.MainOf(events);
            double w = Base(main);
            foreach (var e in events)
            {
                if (e.Type == MatchEventType.Signature) w += Balance.PaceSignatureBonus;
                else if (e.Type == MatchEventType.CutOff || e.Type == MatchEventType.FireUp || e.Type == MatchEventType.Comeback || e.Type == MatchEventType.HotTag || e.Type == MatchEventType.NearTag) w += Balance.PaceTurnBonus;
            }
            if (main != null && main.MoveName == MoveCatalog.FinisherMoveId) w += Balance.PaceFinisherBonus;
            return w * Balance.PaceBeatFactor[(int)beat];
        }

        static double Base(MatchEvent main)
        {
            if (main == null) return Balance.PaceQuiet;
            var mv = MoveCatalog.ByName(main.MoveName);
            bool hold = IsChainHold(mv);
            if (main.Exchange > 0 && !main.EndsExchange) return FightCut.IsWhip(main.MoveName) ? Balance.PaceMidWhip : hold ? Balance.PaceMidHold : Balance.PaceMidLink;
            if (mv == null) return Balance.PaceEndStrike;
            if (main.Hit && mv.Kind == MoveKind.RestHold) return Balance.PaceEndRest;
            if (mv.Kind == MoveKind.Taunt || mv == MoveCatalog.CleanBreak || mv == MoveCatalog.Standoff) return Balance.PaceEndReset;
            if (main.Hit && mv.IsBig) return Balance.PaceEndBig;
            return main.Hit && main.To == RingPosition.Down ? Balance.PaceEndTakedown : Balance.PaceEndStrike;
        }
    }
}
