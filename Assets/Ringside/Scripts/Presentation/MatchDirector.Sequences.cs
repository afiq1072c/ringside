using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Sequential wrestling on screen (docs/sequential_wrestling_research.md): the links of an exchange flow into each
    /// other. A countered link is cut off before its hit frame (a short hit-stop sells the interrupt) and the counter
    /// plays straight out of it; a man sent into the ropes runs on, rebounds and comes back into the next link (the
    /// rope-run hub); links after the first skip the lock-up circling. Every wait is in match time with a timeout.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>A link after the first of its exchange: the pair are already engaged (no approach, no circling).</summary>
        static bool SeqContinuing(MatchEvent main) => main != null && main.Exchange > 0 && main.Link > 0;

        /// <summary>The first attempted move of the tick (depth 0).</summary>
        static MatchEvent SeqFirstMove(List<MatchEvent> events)
        {
            foreach (var e in events) if (e.Type == MatchEventType.Move && e.Depth == 0) return e;
            return null;
        }

        /// <summary>The named counters of this tick, in order (finisher blocks excluded: the finisher path shows those).</summary>
        static List<MatchEvent> SeqCounters(List<MatchEvent> events)
        {
            var list = new List<MatchEvent>();
            foreach (var e in events)
                if (e.Type == MatchEventType.Move && e.Depth > 0 && e.CounterOf != MoveCatalog.FinisherMoveId) list.Add(e);
            return list;
        }

        /// <summary>True when this tick is shown by <see cref="PresentSequenceMove"/> (pixel mode, a named counter or a rope-run link).</summary>
        bool SeqHandles(List<MatchEvent> events, MatchEvent main)
        {
            if (!_pixel || main == null || main.MoveName == MoveCatalog.FinisherMoveId) return false;
            var first = SeqFirstMove(events);
            if (first == null) return false;
            return SeqCounters(events).Count > 0 || first.From == RingPosition.RopeRun;
        }

        /// <summary>
        /// The tick's link(s): the runner comes back off the ropes, then each attempt that gets countered is cut off
        /// before it lands, and the move that finally lands (the tick's Interaction) plays as a normal exchange.
        /// </summary>
        IEnumerator PresentSequenceMove(List<MatchEvent> events, MatchEvent main)
        {
            var first = SeqFirstMove(events);
            var counters = SeqCounters(events);
            if (first != null && first.From == RingPosition.RopeRun) yield return RopeRunIn(first);
            if (counters.Count > 0)
            {
                // The attempt and every counter but the last are interrupted; the last one is `main`.
                yield return Interrupted(first);
                for (int i = 0; i < counters.Count - 1; i++) yield return Interrupted(counters[i]);
            }
            if (_skipRequested) yield break;
            StartExchange(main, null, PickSequence(main)); // no set-up: the pair are already where the link needs them
        }

        /// <summary>The man sent into the ropes by the last link runs on, rebounds and comes back into this one.</summary>
        IEnumerator RopeRunIn(MatchEvent m)
        {
            var atk = View(m.Actor); var runner = View(m.Target);
            if (atk == null || runner == null || atk.Loc != RingLocation.InRing || runner.Loc != RingLocation.InRing || atk.Path != null || runner.Path != null) yield break;
            var seq = Db.Moves.Move(m.MoveName);
            if (seq == null) yield break;
            float ax = Sx(atk.Anim), dx = Sx(runner.Anim);
            int dir = dx >= ax ? 1 : -1;
            var plan = MoveChoreo.RopeRunIn(seq, ax, Sy(atk.Anim), dx, dir);
            _scripted = true;
            StartPath(atk, plan.AtkSetup, idlePose: true);
            StartPath(runner, plan.DefSetup, idlePose: false);
            var path = runner.Path;
            float guard = 0f;
            while (path != null && runner.Path == path && runner.PathFrame < plan.ExchangeAt && guard < Balance.SeqWaitTimeout && !_skipRequested)
            {
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            _scripted = false;
            atk.Anim.Facing = plan.Facing;
        }

        /// <summary>An attempt that gets countered: it plays up to just before its hit frame, then a short hit-stop.</summary>
        IEnumerator Interrupted(MatchEvent m)
        {
            if (m == null) yield break;
            var atk = View(m.Actor); var def = View(m.Target);
            if (atk == null || def == null) yield break;
            var seq = Db.Moves.Move(m.MoveName);
            if (seq == null) yield break;
            Begin(atk, def);
            _stage.PlayExchange(atk.Core, def.Core, seq, null, false, 0); // no Tag: the impact handler ignores it
            int cut = Mathf.Max(1, seq.HitFrame - Balance.SeqInterruptLeadFrames);
            float guard = 0f;
            while (atk.Core.Current == seq && atk.Core.SequenceFrame < cut && guard < Balance.SeqWaitTimeout && !_skipRequested)
            {
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            if (_skipRequested || _stage == null) yield break;
            _stage.TriggerHitStop(Balance.SeqCounterHitStopFrames);
            _cam.PunchZoom(Balance.PunchZoomLight * Juice());
            _audio.Impact(false);
            // Wait out the hit-stop (frames only advance after it), then the counter takes over from this pose.
            guard = 0f;
            while (_stage.HitStopLeft > 0 && guard < 1f && !_skipRequested)
            {
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            atk.Core.Stop();
        }
    }
}
