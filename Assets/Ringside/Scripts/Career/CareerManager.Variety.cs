using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>
    /// Small events keep their welcome: each kind has a long cooldown and a limit for the whole career, so the same
    /// card does not come round every few weeks. Tunables: Balance.Booker.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        EventTally Tally(string key)
        {
            if (_s.Tallies == null) _s.Tallies = new List<EventTally>(); // saves from before the tallies
            foreach (var t in _s.Tallies) if (t.Key == key) return t;
            return null;
        }

        /// <summary>Has this kind of event rested long enough, and has it not had its say already?</summary>
        bool EventAllowed(string key, int cooldownWeeks, int lifetime)
        {
            var t = Tally(key);
            return t == null || (t.Count < lifetime && _s.Week - t.LastWeek >= cooldownWeeks);
        }

        void NoteEvent(string key)
        {
            var t = Tally(key);
            if (t == null) _s.Tallies.Add(t = new EventTally { Key = key });
            t.Count++;
            t.LastWeek = _s.Week;
        }
    }
}
