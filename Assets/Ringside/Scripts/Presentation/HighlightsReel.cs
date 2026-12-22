using System;
using System.Collections.Generic;
using Ringside.Data;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Presentation
{
    /// <summary>
    /// Highlights Reel: re-runs the sim deterministically from config + seed (+ recorded interventions) and
    /// replays only the highlight moments (event indices from HighlightSelector.Select, saved with the career)
    /// in ~30 s with camera juice and commentary, then shows the Match Quality stars.
    /// </summary>
    public static class HighlightsReel
    {
        public static void Play(MatchConfig cfg, List<int> eventIndices, QualityReport report, Action onDone) =>
            Play(cfg, eventIndices, report, onDone, null);

        /// <summary>Use this overload if the player intervened (indices refer to the log WITH those interventions).</summary>
        public static void Play(MatchConfig cfg, List<int> eventIndices, QualityReport report, Action onDone, List<RecordedIntervention> interventions,
            WrestlerLook[] looks = null) =>
            MatchDirector.Ensure().PlayHighlights(cfg, eventIndices ?? new List<int>(), report, interventions, onDone, looks);
    }
}
