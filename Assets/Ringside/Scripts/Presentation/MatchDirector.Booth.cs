using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// What the booth says about the tick on screen, and when: a line about a move comes as the move lands (never before), the
    /// call of a cover as the count starts, the kickout on the kickout, the finish after the three. The words name the
    /// animation that plays (<see cref="MoveCaptions"/>), so the line, the label and the picture are always the same move.
    /// </summary>
    public sealed partial class MatchDirector
    {
        readonly List<SpokenLine> _lines = new List<SpokenLine>();

        void PlanLines(List<MatchEvent> spoken, MatchEvent main)
        {
            SayRest();
            var shown = new Dictionary<string, string>();
            if (main != null)
            {
                string seq = PickSequence(main);
                shown[main.MoveName] = seq;
                if (main.MoveName == MoveCatalog.FinisherMoveId) shown.Remove(main.MoveName); // the finisher is called by its name
                CheckRoom(main, shown);
            }
            _lines.AddRange(_commentator.LinesFor(spoken, _sim.CurrentCrowd, shown));
            // before anything moves: the chair comes out, a new fall starts, the count outside (a roll-out waits for the hit that caused it)
            bool move = main != null;
            Say(l => (l.When == MatchEventType.Weapon && !(move && LandsOnIt(l.Detail))) || l.When == MatchEventType.FallStart || l.When == MatchEventType.RefCount || (l.When == MatchEventType.RollOut && !move) || l.When == MatchEventType.NearTag);
        }

        /// <summary>Weapon moments that are the landing itself (through the table, down onto the chair), not the threat of one.</summary>
        static bool LandsOnIt(string weapon) => weapon == "table broken" || weapon == "onto chair" || weapon == "disarm";

        /// <summary>A variant that needs room the pair does not have is shown as the plain move (PresentMove): name that one.</summary>
        void CheckRoom(MatchEvent main, Dictionary<string, string> shown)
        {
            var atk = View(main.Actor); var def = View(main.Target);
            bool seqLink = _pixel && _tickEvents != null && SeqHandles(_tickEvents, main);
            bool canStage = atk != null && def != null && atk.Loc == RingLocation.InRing && def.Loc == RingLocation.InRing && !Busy(atk) && !Busy(def);
            if (_pixel && !seqLink && !canStage && shown.TryGetValue(main.MoveName, out var s) && ExtraMoves.SetupFor(s) != MoveSetup.None) shown[main.MoveName] = SequenceFor(main);
        }

        /// <summary>On a path that a new move cannot just drop (a corner hold is let go first).</summary>
        bool Busy(WrestlerView v) => v.Path != null && !_lazyPaths.Contains(v.Path);

        void Say(System.Predicate<SpokenLine> which)
        {
            for (int i = 0; i < _lines.Count;)
            {
                if (!which(_lines[i])) { i++; continue; }
                _hud?.AddCommentary(_lines[i].Text);
                _lines.RemoveAt(i);
            }
        }

        static bool IsCount(MatchEventType t) => t == MatchEventType.NearFall || t == MatchEventType.Kickout;
        static bool IsEnd(MatchEventType t) => MatchEventTypes.IsFinish(t) || t == MatchEventType.Fall || t == MatchEventType.MatchEnd || t == MatchEventType.PinSave;

        /// <summary>The move just landed (or was blocked): the lines about it.</summary>
        void SayAtImpact() => Say(l => !IsCount(l.When) && !IsEnd(l.When) && !(l.When == MatchEventType.Surprise && l.Detail == MatchSimulator.SurpriseLimb));
        void SayFor(MatchEventType t) => Say(l => l.When == t);
        void SayRest() => Say(l => true);
    }
}
