// Balance.Pacing.cs: how long a match takes to WATCH (presentation only; the sim never reads these).
//
// The sim's tick count is untouched (SPEC 150-210 ticks, about 168 on average). The on-screen clock and
// the 1x beat per tick are stretched so a normal singles match reads about 7:00 at the bell and takes
// about 7 real minutes to watch at 1x (Tools/MatchLogHarness "pace" estimates it). 2x and 3x divide
// every wait, animation, camera move and crowd loop; Skip runs the sim to the end.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // ON-SCREEN MATCH CLOCK
        // =====================================================================
        /// <summary>Match-clock seconds per sim tick (HUD clock, results panel, interstitials). The sim's own
        /// <see cref="SecondsPerTick"/> stays 2.0 (5-7 minutes of sim time); the broadcast clock runs at 2.5 s
        /// per tick so the average match (~168 ticks) finishes at about 7:00.</summary>
        public const double ClockSecondsPerTick = 2.5;
        /// <summary>afiq (20 Dec): title matches average about 7:00 to watch at 1x and normal matches about 5:00.
        /// Title matches use the full beats and clock above; every other match scales both by this.</summary>
        public const double PaceScaleNormal = 0.70;
        public const double PaceScaleTitle = 1.0;

        // =====================================================================
        // BEAT LENGTH PER TICK (seconds at 1x, from the tick starting to the next one)
        // MatchPacing.BeatSeconds picks one by what happened; MatchPacer pays back overruns from
        // scripted sequences (pins, near-falls, outside spots) so the total stays on the clock.
        // =====================================================================
        /// <summary>A plain exchange (slams, kicks, dropkicks that miss...).</summary>
        public const double BeatDefault = 2.3;
        /// <summary>Quick strikes (punch, forearm, kick).</summary>
        public const double BeatStrike = 1.9;
        /// <summary>Rest holds and lock-up chain holds (Grapple, Lock-Up, Side Headlock, Wristlock): the crowd
        /// claps along, the man in the hold fights out.</summary>
        public const double BeatHold = 3.1;
        /// <summary>Clean Break / Standoff: the wrestlers reset, play to the crowd.</summary>
        public const double BeatReset = 2.7;
        /// <summary>Arm drags, hip tosses, shoulder blocks.</summary>
        public const double BeatTakedown = 2.3;
        /// <summary>Taunts: time to soak in the reaction.</summary>
        public const double BeatTaunt = 2.7;
        /// <summary>A landed big move (value 5+): selling time.</summary>
        public const double BeatBigMove = 2.6;
        /// <summary>A tick with no in-ring exchange (outside counts, recovery).</summary>
        public const double BeatQuiet = 1.8;
        /// <summary>Added for a signature move, a finisher, and a structural turn (cut-off, fire-up, hot tag).</summary>
        public const double BeatSignatureBonus = 0.7;
        public const double BeatFinisherBonus = 1.0;
        public const double BeatTurnBonus = 0.4;
        /// <summary>Shortest wait after a tick's scripted sequence (so a beat always lands).</summary>
        public const double BeatMinHold = 0.6;
        /// <summary>At most this fraction of a beat is skipped to pay back an earlier overrun.</summary>
        public const double BeatMaxRepayFraction = 0.3;

        // =====================================================================
        // ESTIMATES of the director's scripted sequences (seconds at 1x): only the headless
        // estimator uses these; the live director measures the real time it spent.
        // =====================================================================
        public const double EstNearFallSeconds = 2.6;
        public const double EstPinSeconds = 4.6;
        public const double EstSubmissionSeconds = 3.6;
        public const double EstFinisherSeconds = 1.2;
        public const double EstTagSeconds = 1.4;
        public const double EstHotTagSeconds = 2.6;
        public const double EstOutsideSpotSeconds = 1.6;
        public const double EstLocationChangeSeconds = 0.9;
        public const double EstLockupApproachSeconds = 0.5;
    }
}
