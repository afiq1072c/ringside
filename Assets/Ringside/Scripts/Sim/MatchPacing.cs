using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// On-screen pacing of a match (presentation only: nothing here touches the sim or its RNG).
    /// The director asks <see cref="MatchPacer.HoldAfter"/> how long to wait after presenting a tick;
    /// the headless estimator (Tools/MatchLogHarness pace) uses the same numbers to measure a match's 1x length.
    /// </summary>
    public static class MatchPacing
    {
        /// <summary>Pace scale for a match: big matches (title, grudge, tournament) ~5:00, everything else ~3:00.</summary>
        public static double ScaleFor(bool big) => big ? Balance.PaceScaleTitle : Balance.PaceScaleNormal;

        /// <summary>
        /// Pace scale for a specific match. afiq (20 Dec): tag matches run longer than singles (about 5:00 normal,
        /// 7:00 big), and the length grows with the number of wrestlers: each extra wrestler per side beyond one adds
        /// PaceTagExtraPerPartnerNormal/Big of the singles scale, each extra team beyond two adds
        /// <see cref="Balance.PaceExtraPerTeam"/>. The tick counts of tag matches are taken into account by the
        /// calibration of those two numbers (see TagMatchLength_AtOneX_AndOnTheClock).
        /// </summary>
        public static double ScaleFor(bool big, MatchConfig cfg)
        {
            double s = ScaleFor(big);
            if (cfg == null) return s;
            int perSide = Math.Max(cfg.TeamA?.Count ?? 1, cfg.TeamB?.Count ?? 1);
            int teams = 2; // the sim only runs two sides today; more teams would extend this
            double perPartner = big ? Balance.PaceTagExtraPerPartnerBig : Balance.PaceTagExtraPerPartnerNormal;
            double factor = 1.0 + perPartner * Math.Max(0, perSide - 1) + Balance.PaceExtraPerTeam * Math.Max(0, teams - 2);
            return s * factor;
        }

        /// <summary>Beat multiplier for the match phase (hot in the comeback and the stretch).</summary>
        public static double PhaseFactor(Phase p)
        {
            switch (p)
            {
                case Phase.Comeback: return Balance.PhaseBeatComeback;
                case Phase.NearFallWindow: case Phase.FinishWindow: return Balance.PhaseBeatStretch;
                case Phase.Control: return Balance.PhaseBeatControl;
                default: return Balance.PhaseBeatOpening;
            }
        }

        /// <summary>Scale for the on-screen CLOCK of a match: the beat scale, trimmed for tag matches (their extra length
        /// is partly fixed-time tag sequences, which the per-tick clock would otherwise overcount).</summary>
        public static double ClockScaleFor(bool big, MatchConfig cfg)
        {
            double s = ScaleFor(big, cfg);
            int perSide = cfg == null ? 1 : Math.Max(cfg.TeamA?.Count ?? 1, cfg.TeamB?.Count ?? 1);
            return perSide > 1 ? s * Balance.PaceTagClockTrim : s;
        }

        /// <summary>The clock scale of the match on screen now (set by the director at the bell; results and interstitials read it).</summary>
        public static double CurrentScale { get; set; } = Balance.PaceScaleNormal;

        /// <summary>The match clock shown on screen after <paramref name="ticks"/> ticks (at the current match's scale).</summary>
        public static double ClockSeconds(int ticks) => ClockSeconds(ticks, CurrentScale);
        public static double ClockSeconds(int ticks, double scale) => ticks * Balance.ClockSecondsPerTick * scale;

        /// <summary>"7:02" style clock text.</summary>
        public static string FormatClock(double seconds)
        {
            int s = Math.Max(0, (int)seconds);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        /// <summary>Seconds at 1x one tick should take on screen, by what happened in it.</summary>
        public static double BeatSeconds(IList<MatchEvent> events)
        {
            if (events == null || events.Count == 0) return Balance.BeatQuiet;
            MatchEvent main = null;
            bool signature = false, finisher = false, turn = false;
            foreach (var e in events)
            {
                switch (e.Type)
                {
                    case MatchEventType.Interaction: if (main == null) main = e; break;
                    case MatchEventType.Signature: signature = true; break;
                    case MatchEventType.Finisher: finisher = true; break;
                    case MatchEventType.CutOff: case MatchEventType.FireUp: case MatchEventType.HotTag: case MatchEventType.Comeback: case MatchEventType.NearTag: turn = true; break;
                }
            }
            double beat = main == null ? Balance.BeatQuiet : BaseBeat(main);
            // Sequential wrestling: a link that flows straight into the next one (the exchange goes on) is a short beat,
            // a link that brings the exchange to a full stop gets a slight breath.
            if (main != null && main.Exchange > 0) beat *= main.EndsExchange ? Balance.BeatFullStopFactor : Balance.BeatMidLinkFactor;
            if (signature) beat += Balance.BeatSignatureBonus;
            if (finisher || (main != null && main.MoveName == MoveCatalog.FinisherMoveId)) beat += Balance.BeatFinisherBonus;
            if (turn) beat += Balance.BeatTurnBonus;
            return beat;
        }

        /// <summary>True when the tick's main link is a middle link of an exchange: the next link follows at once, so the
        /// wait after it is only a heartbeat (<see cref="Balance.BeatMinHoldMidLink"/>).</summary>
        public static bool IsMidLink(IList<MatchEvent> events)
        {
            if (events == null) return false;
            foreach (var e in events)
            {
                if (e.Type == MatchEventType.NearFall || e.Type == MatchEventType.Pin || e.Type == MatchEventType.Submission || e.Type == MatchEventType.Fall || e.Type == MatchEventType.Finisher || e.Type == MatchEventType.PinSave) return false;
                if (e.Type == MatchEventType.Interaction) return e.Exchange > 0 && !e.EndsExchange && e.MoveName != MoveCatalog.FinisherMoveId;
            }
            return false;
        }

        static double BaseBeat(MatchEvent main)
        {
            var mv = MoveCatalog.ByName(main.MoveName);
            if (mv == null) return Balance.BeatDefault;
            if (mv == MoveCatalog.Grapple || mv == MoveCatalog.LockUp || mv == MoveCatalog.SideHeadlock || mv == MoveCatalog.Wristlock)
                return Balance.BeatHold;
            if (mv == MoveCatalog.CleanBreak || mv == MoveCatalog.Standoff) return Balance.BeatReset;
            if (mv.Kind == MoveKind.Chain) return Balance.BeatTakedown;
            if (mv.Kind == MoveKind.Taunt) return Balance.BeatTaunt;
            if (mv.Kind == MoveKind.Strike && !mv.IsBig) return Balance.BeatStrike;
            if (main.Hit && mv.IsBig) return Balance.BeatBigMove;
            return Balance.BeatDefault;
        }

        /// <summary>
        /// ESTIMATE of the seconds (1x) the director spends inside a tick's scripted sequences (near-falls,
        /// pins, tags, outside spots). The live director measures this instead; only the estimator uses it.
        /// </summary>
        public static double EstimatedSequenceSeconds(IList<MatchEvent> events, bool mainEvent = false)
        {
            double s = 0;
            if (events == null) return s;
            bool hot = false, ropes = false;
            foreach (var e in events)
            {
                if (e.Type == MatchEventType.HotTag) hot = true;
                if (e.Type == MatchEventType.Kickout && e.Detail == "ropes") ropes = true;
            }
            foreach (var e in events)
            {
                switch (e.Type)
                {
                    case MatchEventType.NearFall: s += ropes ? (mainEvent ? Balance.EstRopeBreakMainEventSeconds : Balance.EstRopeBreakSeconds) : Balance.EstNearFallSeconds; break;
                    case MatchEventType.Pin: s += Balance.EstPinSeconds; break;
                    case MatchEventType.CountOut: case MatchEventType.Disqualification: s += Balance.EstPinSeconds; break;
                    case MatchEventType.Submission: s += mainEvent ? Balance.EstSubmissionMainEventSeconds : Balance.EstSubmissionSeconds; break;
                    case MatchEventType.Fall: s += Balance.EstFallSeconds; break;
                    case MatchEventType.Surprise:
                        if (e.Detail == MatchSimulator.SurpriseDoubleDown) s += Balance.EstDoubleDownSeconds;
                        else if (e.Detail == MatchSimulator.SurpriseLimb) s += Balance.EstLimbGivesSeconds;
                        break;
                    case MatchEventType.PinSave: s += e.Detail == MatchSimulator.PinSaveCutOff ? Balance.EstTagSeconds : Balance.EstPinSaveSeconds; break;
                    case MatchEventType.NearTag: s += Balance.EstNearTagSeconds; break;
                    case MatchEventType.Tag: s += hot ? Balance.EstHotTagSeconds : Balance.EstTagSeconds; break;
                    case MatchEventType.Dive: case MatchEventType.FloorBrawl: case MatchEventType.BarricadeWhip: case MatchEventType.ApronSpot:
                        s += Balance.EstOutsideSpotSeconds; break;
                    case MatchEventType.LocationChange: s += Balance.EstLocationChangeSeconds; break;
                    case MatchEventType.Interaction:
                        if (e.MoveName == MoveCatalog.FinisherMoveId) s += Balance.EstFinisherSeconds;
                        else if (e.MoveName == MoveCatalog.LockUp.Name) s += Balance.EstLockupApproachSeconds;
                        break;
                }
            }
            return s;
        }

        /// <summary>Headless estimate of a whole match at 1x: (before = the old fixed 2 s gap + sequences, in old-1x units; after = paced, in real seconds at 1x).</summary>
        public static (double before, double after) EstimateMatchSeconds(MatchResult r) => EstimateMatchSeconds(r, Balance.PaceScaleTitle);

        public static (double before, double after) EstimateMatchSeconds(MatchResult r, double scale)
        {
            var byTick = new List<List<MatchEvent>>();
            foreach (var e in r.Events)
            {
                while (byTick.Count <= e.Tick) byTick.Add(new List<MatchEvent>());
                byTick[e.Tick].Add(e);
            }
            double before = 0, after = 0;
            var pacer = new MatchPacer(scale);
            for (int t = 1; t < byTick.Count; t++)
            {
                var ev = byTick[t];
                double spent = EstimatedSequenceSeconds(ev);
                bool last = t == byTick.Count - 1;
                before += spent + (last ? 0 : Balance.SecondsPerTick);
                after += spent + (last ? 0 : pacer.HoldAfter(ev, spent));
            }
            // beats and Est* are in old-1x units; the real 1x watch time is stretched by the play rate
            return (before, after / Balance.PlayRate1x);
        }
    }

    /// <summary>
    /// Per-match pacing state: after each tick, how long to hold (seconds at 1x) so the tick lasts its beat.
    /// A scripted sequence that overruns its beat (a pin, an outside spot) is paid back over the next ticks,
    /// up to <see cref="Balance.BeatMaxRepayFraction"/> of each, so real time stays in step with the clock.
    /// </summary>
    public sealed class MatchPacer
    {
        double _debt;
        readonly double _scale;
        Phase _phase = Phase.Opening;
        public double Debt => _debt;
        public Phase Phase => _phase;

        public MatchPacer() : this(1.0) { }
        /// <param name="scale">Beat scale (MatchPacing.ScaleFor): 1 for title matches, less for normal ones.</param>
        public MatchPacer(double scale) { _scale = scale; }

        public double HoldAfter(IList<MatchEvent> events, double spentSeconds)
        {
            if (events != null)
                foreach (var e in events)
                    if (e.Type == MatchEventType.PhaseChange && Enum.TryParse(e.Detail, out Phase p)) _phase = p;
            double beat = MatchPacing.BeatSeconds(events) * _scale * MatchPacing.PhaseFactor(_phase);
            double hold = beat - Math.Max(0, spentSeconds);
            double min = MatchPacing.IsMidLink(events) ? Balance.BeatMinHoldMidLink : Balance.BeatMinHold;
            if (hold < min)
            {
                _debt += min - hold;
                return min;
            }
            double repay = Math.Min(_debt, Math.Min(hold - min, beat * Balance.BeatMaxRepayFraction));
            _debt -= repay;
            return hold - repay;
        }
    }

    /// <summary>The match speed choices (1x, 2x, 3x) and how a saved setting maps onto them.</summary>
    public static class MatchSpeeds
    {
        public static readonly float[] Options = { Balance.SpeedSlow, Balance.SpeedNormal, Balance.SpeedFast };

        /// <summary>A saved speed (older saves used 0 = Auto and 4x) as one of <see cref="Options"/>.</summary>
        public static float Normalize(float saved)
        {
            if (saved <= 0f || float.IsNaN(saved)) return Balance.DefaultMatchSpeed;
            float best = Options[0];
            foreach (var o in Options) if (Math.Abs(o - saved) < Math.Abs(best - saved)) best = o;
            if (saved > Options[Options.Length - 1]) best = Options[Options.Length - 1];
            return best;
        }

        /// <summary>Keyboard digit 1/2/3 to a speed (0 for any other digit).</summary>
        public static float FromDigit(int digit) => digit >= 1 && digit <= Options.Length ? Options[digit - 1] : 0f;

        public static string Label(float speed) => Normalize(speed).ToString("0") + "x";
    }
}
