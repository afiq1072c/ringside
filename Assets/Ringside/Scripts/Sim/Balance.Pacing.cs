// Balance.Pacing.cs: how long a match takes to WATCH (presentation only; the sim never reads these).
//
// The sim's tick count is untouched (SPEC 150-210 ticks, about 168 on average). The on-screen clock and
// the 1x beat per tick are set so a normal match reads about 3:45 at the bell and a big match about 6:15 (afiq, 21 Dec: 25% slower),
// and each takes that long to watch at 1x (Tools/MatchLogHarness "pace" estimates it). 2x and 3x divide
// every wait, animation, camera move and crowd loop; Skip runs the sim to the end.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // PLAY RATE (afiq, 21 Dec: "the fight is too fast paced even at 1x, make it slower")
        // =====================================================================
        /// <summary>How fast 1x plays compared with the old 1x (0.80 = 25% slower). The director multiplies it into the
        /// speed (animation frames, holds, waits, camera and FX time), so 2x and 3x keep their ratios to 1x. Every
        /// "seconds at 1x" constant in the beat and Est* tables is in old-1x units; the real watch time is units / PlayRate1x.</summary>
        public const double PlayRate1x = 0.80;

        // =====================================================================
        // ON-SCREEN MATCH CLOCK
        // =====================================================================
        /// <summary>Match-clock seconds per sim tick (HUD clock, results panel, interstitials). The sim's own
        /// <see cref="SecondsPerTick"/> stays 2.0 (5-7 minutes of sim time); the broadcast clock runs at 2.1 s
        /// per tick (old 2.1 stretched by the play rate) times the match's pace scale (3:45 normal, 6:15 big).</summary>
        public const double ClockSecondsPerTick = 2.1 / PlayRate1x;
        /// <summary>afiq (20 Dec): title matches average about 7:00 to watch at 1x and normal matches about 5:00.
        /// Title matches use the full beats and clock above; every other match scales both by this.</summary>
        /// <summary>Changed again (20 Dec, later): normal matches about 3:00, big matches (title, grudge,
        /// tournament) about 5:00, both at 1x.</summary>
        public const double PaceScaleNormal = 0.50;
        public const double PaceScaleTitle = 0.85;
        /// <summary>Tag matches (afiq, 20 Dec): ~5:00 normal and ~7:00 big. Added scale per extra wrestler per side.</summary>
        public const double PaceTagExtraPerPartnerNormal = 0.85;
        public const double PaceTagExtraPerPartnerBig = 0.55;
        /// <summary>Tag clock correction so the broadcast clock at the bell matches the watch time.</summary>
        public const double PaceTagClockTrim = 0.875;
        /// <summary>Added scale per team beyond two (multi-team matches, if they arrive).</summary>
        public const double PaceExtraPerTeam = 0.35;

        // =====================================================================
        // PHASE FEEL (afiq, 20 Dec: "slower the pace but pick it up when it matters")
        // The beat is multiplied by the phase: the opening and the heat breathe, the comeback and the
        // near-fall stretch run hot.
        // =====================================================================
        public const double PhaseBeatOpening = 1.0;
        public const double PhaseBeatControl = 1.0;
        public const double PhaseBeatComeback = 0.8;
        public const double PhaseBeatStretch = 0.72;

        // =====================================================================
        // BEAT LENGTH PER TICK (seconds at 1x, from the tick starting to the next one)
        // MatchPacing.BeatSeconds picks one by what happened; MatchPacer pays back overruns from
        // scripted sequences (pins, near-falls, outside spots) so the total stays on the clock.
        // =====================================================================
        /// <summary>A plain exchange (slams, kicks, dropkicks that miss...).</summary>
        public const double BeatDefault = 1.9;
        /// <summary>Quick strikes (punch, forearm, kick).</summary>
        public const double BeatStrike = 1.3;
        /// <summary>Rest holds and lock-up chain holds (Grapple, Lock-Up, Side Headlock, Wristlock): the crowd
        /// claps along, the man in the hold fights out.</summary>
        public const double BeatHold = 2.6;
        /// <summary>Clean Break / Standoff: the wrestlers reset, play to the crowd.</summary>
        public const double BeatReset = 1.6;
        /// <summary>Arm drags, hip tosses, shoulder blocks.</summary>
        public const double BeatTakedown = 1.8;
        /// <summary>Taunts: time to soak in the reaction.</summary>
        public const double BeatTaunt = 2.0;
        /// <summary>A landed big move (value 5+): selling time. Longest of the plain beats so the man who took it
        /// stays down and gets up slowly (afiq: "they got up too fast").</summary>
        public const double BeatBigMove = 3.4;
        /// <summary>A tick with no in-ring exchange (outside counts, recovery).</summary>
        public const double BeatQuiet = 1.2;
        /// <summary>Added for a signature move, a finisher, and a structural turn (cut-off, fire-up, hot tag).</summary>
        public const double BeatSignatureBonus = 0.7;
        public const double BeatFinisherBonus = 1.0;
        public const double BeatTurnBonus = 0.4;
        /// <summary>Shortest wait after a tick's scripted sequence (so a beat always lands).</summary>
        public const double BeatMinHold = 0.35;
        /// <summary>Sequential wrestling (afiq: "they stare at each other for 3 seconds between moves"). A link that flows into
        /// the next one is shortened to this fraction of its beat and only waits a heartbeat after its animation; a link that
        /// ends the exchange (a knockdown, a standoff) breathes a little longer. Scales are calibrated so a match keeps its length.</summary>
        public const double BeatMidLinkFactor = 0.70, BeatFullStopFactor = 1.25, BeatMinHoldMidLink = 0.10;
        /// <summary>At most this fraction of a beat is skipped to pay back an earlier overrun.</summary>
        public const double BeatMaxRepayFraction = 0.3;

        // =====================================================================
        // ESTIMATES of the director's scripted sequences (seconds at 1x): only the headless
        // estimator uses these; the live director measures the real time it spent.
        // =====================================================================
        /// <summary>Near-fall: the cover, the referee's slower count (PinCountStepSeconds), the kickout and its breath.</summary>
        public const double EstNearFallSeconds = 3.2;
        /// <summary>A pinfall finish: cover, the slower count to three, the bell and the raised hand.</summary>
        public const double EstPinSeconds = 5.6;
        /// <summary>A submission finish: the held struggle and the tap, then the bell and the raised hand.</summary>
        public const double EstSubmissionSeconds = SubmissionHoldSeconds + SubmissionTapBeatSeconds + 2.25, EstSubmissionMainEventSeconds = SubmissionHoldMainEventSeconds + SubmissionTapBeatSeconds + 2.25;
        /// <summary>A submission finisher the man escapes: the held struggle, then the rope break and relief.</summary>
        public const double EstRopeBreakSeconds = SubmissionRopeBreakSeconds + SubmissionReliefSeconds + 0.6, EstRopeBreakMainEventSeconds = SubmissionRopeBreakMainEventSeconds + SubmissionReliefSeconds + 0.6;
        public const double EstFinisherSeconds = 1.2;
        public const double EstTagSeconds = 1.4;
        /// <summary>The cover, the partner's run-in and the referee sending him back.</summary>
        public const double EstPinSaveSeconds = 5.0;
        public const double EstHotTagSeconds = 2.6;
        public const double EstOutsideSpotSeconds = 1.6;
        public const double EstLocationChangeSeconds = 0.9;
        public const double EstLockupApproachSeconds = 0.5;
    }
}
