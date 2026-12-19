// Balance.cs: THE single home for every tuning constant in Ringside.
//
// Process rule: "Tuning happens via logs, not vibes." Every balance number
// (tick rate, momentum decay, near-fall thresholds, tier caps, streak-breaker
// N/M, fall frequency, comeback bonus, offer rates, title prestige deltas,
// marked-man durations, rivalry deltas, pose/move durations, hit-stop length)
// lives here as a named const, grouped by system. Logic files never hardcode
// a tuning number.
//
// Milestone 0: skeleton only. Sections are filled in at the milestone that
// introduces each system.
//
// This file is part of the Ringside.Core assembly (noEngineReferences = true),
// so it must never reference UnityEngine.

namespace Ringside
{
    public static class Balance
    {
        /// <summary>Bumped whenever constants change meaningfully, so logs record which tuning produced them.</summary>
        public const int Version = 0;

        // ---- Match simulation (Milestone 1) ----
        // ---- Match Quality / 5-Star Formula (Milestone 1) ----
        // ---- Crowd intensity channel (Milestone 1) ----
        // ---- Career clocks, Fall cycle, offers, contracts (Milestone 2) ----
        // ---- Rivalries, title reigns, marked man (Milestone 2) ----
        // ---- Pose animation, hit-stop (Milestone 3) ----
    }
}
