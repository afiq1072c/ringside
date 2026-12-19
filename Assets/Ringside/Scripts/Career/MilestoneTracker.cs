using System;
using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>
    /// Career milestones (first title, 100th match, first 5 stars, first Grudge Match, comeback from retirement,
    /// the comeback): each fires ONCE per save, becomes a toast and a career-history entry.
    /// </summary>
    public sealed class MilestoneTracker
    {
        public const int MatchMilestone = 100;
        public const double FiveStars = 5.0;

        readonly CareerSave _save;
        readonly List<MilestoneRecord> _toasts = new List<MilestoneRecord>();

        public event Action<MilestoneRecord> OnMilestone;

        public MilestoneTracker(CareerSave save) { _save = save; }

        /// <summary>Toasts not yet shown by the UI.</summary>
        public IReadOnlyList<MilestoneRecord> PendingToasts => _toasts;
        public void ClearToasts() => _toasts.Clear();

        public bool Has(MilestoneType t)
        {
            foreach (var m in _save.Milestones) if (m.Type == t) return true;
            return false;
        }

        /// <summary>Record a milestone if it hasn't fired yet. Returns true when it fires now.</summary>
        public bool TryAward(MilestoneType t, string detail)
        {
            if (Has(t)) return false;
            var rec = new MilestoneRecord { Type = t, Week = _save.Week, Detail = detail };
            _save.Milestones.Add(rec);
            _toasts.Add(rec);
            OnMilestone?.Invoke(rec);
            return true;
        }

        public void OnMatch(MatchRecord m, int totalMatches)
        {
            if (totalMatches >= MatchMilestone) TryAward(MilestoneType.HundredthMatch, "Match #" + MatchMilestone + " vs " + m.OpponentName);
            if (m.DisplayStars >= FiveStars) TryAward(MilestoneType.FirstFiveStar, "First 5-star match vs " + m.OpponentName);
            if (m.Kind == MatchKind.Grudge) TryAward(MilestoneType.FirstGrudgeMatch, "First Grudge Match vs " + m.OpponentName);
        }

        public static string Label(MilestoneType t)
        {
            switch (t)
            {
                case MilestoneType.FirstTitle: return "First Title";
                case MilestoneType.HundredthMatch: return "100th Match";
                case MilestoneType.FirstFiveStar: return "First 5-Star Match";
                case MilestoneType.FirstGrudgeMatch: return "First Grudge Match";
                case MilestoneType.ComebackFromRetirement: return "Comeback from Retirement";
                default: return "The Comeback";
            }
        }
    }
}
