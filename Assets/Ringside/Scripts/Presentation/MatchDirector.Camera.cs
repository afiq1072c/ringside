using System.Collections.Generic;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Which shot the fight is seen in. The two of them fill the picture for most of a match (Medium) and the camera goes right
    /// in for what matters: a finisher called for, a long hold, a strike exchange, a count, a submission about to end it (Close).
    /// It opens up by itself for a whip or a run across the ring, and shows the whole house (Wide) for the bell, a tag, a fight
    /// on the floor, both men down and the celebration. The story's last fight is seen one step closer all the way, down to a
    /// Tight shot for the counts, with the house lights down until somebody has won.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>The story's last fight, until the bell.</summary>
        bool _bigNight;

        void SetShot(FightShot shot)
        {
            if (!_pixel || _cam == null) return;
            _cam.Shot = _bigNight && shot < FightShot.Tight ? shot + 1 : shot;
        }

        void StartBigNight()
        {
            _bigNight = _pixel && _cfg.Showdown;
            if (_bigNight) _pixArena.HouseLights(false);
        }

        void EndBigNight()
        {
            if (!_bigNight) return;
            _bigNight = false;
            _pixArena.HouseLights(true);
        }

        /// <summary>The shot a tick starts in. Moments inside it (the call, the count, the tap) change it as they come.</summary>
        void FrameTickShot(List<MatchEvent> events)
        {
            var main = FightCut.MainOf(events);
            bool strikes = false, away = false, leaving = false;
            foreach (var e in events)
            {
                if (e.Type == MatchEventType.StrikeExchange) strikes = true;
                if (e.Type == MatchEventType.RollOut || (e.Type == MatchEventType.RefCount && e.Value <= 1)) leaving = true;
                if (e.Type == MatchEventType.Tag || e.Type == MatchEventType.HotTag || e.Type == MatchEventType.NearTag || MatchEventTypes.IsOutside(e.Type) || e.Type == MatchEventType.FallStart) away = true;
            }
            var mv = main != null ? MoveCatalog.ByName(main.MoveName) : null;
            bool restHold = mv == MoveCatalog.Grapple && main.Hit && _sim.CurrentBeat == MatchBeat.Heat;
            if (main == null && !away) return; // nothing new to look at
            if (leaving && _pixel && _cam != null) { _cam.Shot = FightShot.Wide; return; } // first see where they are going, also in the last fight
            SetShot(away ? FightShot.Wide : strikes || restHold || main.MoveName == MoveCatalog.FinisherMoveId ? FightShot.Close : FightShot.Medium);
        }

        /// <summary>Every frame: the pair (and the referee while he counts or checks) stay in the picture.</summary>
        void FrameFight(WrestlerView a, WrestlerView b)
        {
            var focus = FocusBetween(a, b);
            float ax = Sx(a.Anim), bx = Sx(b.Anim), ay = Sy(a.Anim), by = Sy(b.Anim);
            float lo = Mathf.Min(ax, bx), hi = Mathf.Max(ax, bx);
            if (_ref != null && _ref.WantsFraming && _cam.Shot != FightShot.Wide)
            {
                lo = Mathf.Min(lo, _ref.X); hi = Mathf.Max(hi, _ref.X);
                focus.x = (lo + hi) * 0.5f;
            }
            _cam.SpanPx = new Vector2(hi - lo, Mathf.Abs(ay - by));
            _cam.FocusPx = FrameReferee(focus);
        }
    }
}
