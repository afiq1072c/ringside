using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Pixel presentation of the extra animation set: facing in depth (front / back views picked from movement and
    /// from where the opponent is), the flexing ropes (every path leg that touches them), and the presentation-level
    /// move variants (Irish whip, turnbuckle dives, suplexes, slams, submissions) chosen per sim move without touching
    /// the sim. Sim events are unchanged: a variant only decides which sequence and which set-up play on screen.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>Rope contacts collected from this frame's paths.</summary>
        readonly List<RopeFlex> _ropeFlex = new List<RopeFlex>();
        /// <summary>Rope contacts of the entrance frame (stepping through the side ropes).</summary>
        readonly List<RopeFlex> _entranceRopes = new List<RopeFlex>();

        void BeginMovesFrame() => _ropeFlex.Clear();

        /// <summary>After the paths: bend the ropes, and turn idle bodies toward / away from the camera when the opponent is mostly in depth.</summary>
        void EndMovesFrame()
        {
            if (!_pixel || _inEntrance) return; // the entrance sets its own rope bend
            _pixArena?.SetRopes(_ropeFlex);
            for (int slot = 0; slot < 4; slot++)
            {
                var v = _views[slot];
                if (v == null || v.Path != null) continue; // a path sets its own facing
                var a = v.Anim;
                bool locked = _lock != null && (_lock.Info.Atk == v || _lock.Info.Def == v);
                var o = slot == _legal[v.Team] ? Legal(1 - v.Team) : null;
                if (locked || o == null || a.IsWalking) { a.Depth = PixelDepth.Side; continue; }
                a.Depth = PixelDirections.Toward(Sx(o.Anim) - Sx(a), Sy(o.Anim) - Sy(a));
            }
        }
    }
}
