using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// Highlights Reel cut: rank finishers > near-falls > hot tags > big momentum swings > opening,
    /// take the top N by priority, then sort chronologically. Returns event indices into MatchResult.Events.
    /// STUB: implementation pending.
    /// </summary>
    public static class HighlightSelector
    {
        public static List<int> Select(MatchResult result, int max = 8) => new List<int>();
    }
}
