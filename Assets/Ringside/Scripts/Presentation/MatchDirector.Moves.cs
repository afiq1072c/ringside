using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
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
                if (v == null) continue;
                v.Anim.Hurts = _sim != null && !_highlightMode ? _sim.HurtPart(slot) : BodyPart.None; // seen while he stands and walks
                if (v.Path != null) continue; // a path sets its own facing
                var a = v.Anim;
                bool locked = _lock != null && (_lock.Info.Atk == v || _lock.Info.Def == v);
                var o = slot == _legal[v.Team] ? Legal(1 - v.Team) : null;
                if (locked || o == null || a.IsWalking) { a.Depth = PixelDepth.Side; continue; }
                a.Depth = PixelDirections.Toward(Sx(o.Anim) - Sx(a), Sy(o.Anim) - Sy(a));
            }
        }

        // ------------------------------------------------------------------ move variants and set-ups

        /// <summary>The sequence the main move is shown as: the named signature / finisher animation, else an archetype-weighted variant.</summary>
        string PickSequence(MatchEvent main)
        {
            string s = SequenceFor(main);
            if (!_pixel || s != main.MoveName) return s;
            var w = View(main.Actor)?.W;
            if (main.MoveName == MoveCatalog.FinisherMoveId)
            {
                string f = MoveVariants.FinisherAnim(FinishName(View(main.Actor)));
                return f != null && Db.Moves.HasMove(f) ? f : s;
            }
            string v = _shownMoves.Pick(main.MoveName, w != null ? w.Archetype : Archetype.Showman, _sim != null ? _sim.CurrentTick : 0, main.Actor, setup => CanShow(setup, main), main.BodyPart);
            return v != null && Db.Moves.HasMove(v) ? v : s;
        }

        ShownMoves _shownMoves = new ShownMoves();
        /// <summary>What each wrestler has shown so far (the checks read it).</summary>
        public ShownMoves Shown => _shownMoves;

        /// <summary>Is there room for this set-up? A link of an exchange starts where the last one left the pair, so it only takes the set-up that put them there.</summary>
        bool CanShow(MoveSetup setup, MatchEvent main)
        {
            if (setup == MoveSetup.None) return true;
            if (_tickEvents != null && SeqHandles(_tickEvents, main))
            {
                var first = SeqFirstMove(_tickEvents);
                if (setup == MoveSetup.Superplex) return true; // stages itself
                if (SeqCounters(_tickEvents).Count > 0 || first == null) return ExtraMoves.TargetDown(main.MoveName) && setup == MoveSetup.Grounded;
                return first.From == RingPosition.RopeRun ? setup == MoveSetup.IrishWhip : first.From == RingPosition.Corner && setup == MoveSetup.CornerWhip;
            }
            var atk = View(main.Actor); var def = View(main.Target);
            return atk != null && def != null && atk.Loc == RingLocation.InRing && def.Loc == RingLocation.InRing && !Busy(atk) && !Busy(def);
        }

        /// <summary>
        /// Stage the main move: pick its sequence, run its set-up (Irish whip, corner whip, climbing the turnbuckle,
        /// springboard, running start, taking the victim down), then start the exchange with any flight paths.
        /// Set-ups only run with both wrestlers inside the ring; otherwise the plain move plays.
        /// </summary>
        IEnumerator PresentMove(MatchEvent main, MatchEvent counter)
        {
            string seqName = PickSequence(main);
            var atk = View(main.Actor); var def = View(main.Target);
            ReleaseLazy(atk); ReleaseLazy(def); // a corner hold from the last link ends where it stands
            var setup = _pixel ? ExtraMoves.SetupFor(seqName) : MoveSetup.None;
            bool canStage = atk != null && def != null && atk.Loc == RingLocation.InRing && def.Loc == RingLocation.InRing && atk.Path == null && def.Path == null;
            if (setup == MoveSetup.None || !canStage)
            {
                if (setup != MoveSetup.None) seqName = SequenceFor(main); // no room to stage it: the plain move
                StartExchange(main, counter, seqName);
                yield break;
            }

            var seq = Db.Moves.Move(seqName);
            var plan = MoveChoreo.Plan(setup, seq, Sx(atk.Anim), Sy(atk.Anim), Sx(def.Anim), Sy(def.Anim), main.Hit, ExtraMoves.TargetDown(seqName));
            _scripted = true;
            if (plan.AtkSetup != null) StartPath(atk, plan.AtkSetup, idlePose: true);
            if (plan.DefSetup != null) StartPath(def, plan.DefSetup, idlePose: plan.DefPose == null);
            if (plan.DefPose != null) def.Core.SetPose(plan.DefPose);
            var clock = plan.AtkSetup != null ? atk : def;
            var clockPath = clock.Path;
            float guard = 0f;
            while (clockPath != null && clock.Path == clockPath && clock.PathFrame < plan.ExchangeAt && guard < 6f && !_skipRequested)
            {
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            _scripted = false;
            StartExchange(main, counter, seqName);
            atk.Anim.Facing = plan.Facing;
            if (plan.AtkDuring != null) StartPathLater(atk, plan.AtkDuring);
            if (plan.DefDuring != null) StartPathLater(def, plan.DefDuring);
            StartCoroutine(Regather(atk, def));
        }

        /// <summary>After a staged move (the corner, the turnbuckle) the pair drift back to the fighting line once both are idle.</summary>
        IEnumerator Regather(WrestlerView a, WrestlerView b)
        {
            float t = 0f;
            while ((a.Core.IsPlaying || b.Core.IsPlaying || a.Path != null || b.Path != null || _lock != null) && t < 6f && !_skipRequested)
            {
                t += MatchTime.DeltaTime;
                yield return null;
            }
            if (_skipRequested || _scripted || a.Loc != RingLocation.InRing || b.Loc != RingLocation.InRing || a.Path != null || b.Path != null) yield break;
            foreach (var v in new[] { a, b })
            {
                float y = Sy(v.Anim), x = Sx(v.Anim);
                if (Mathf.Abs(y - Balance.PixelFeetY) <= 2f) continue;
                int frames = Mathf.Max(6, Mathf.RoundToInt(Mathf.Abs(y - Balance.PixelFeetY) / Balance.PixelWalkPxPerFrame));
                StartPath(v, new PixelPath(x, y).To(x, Balance.PixelFeetY, frames, PixelPath.Walk), idlePose: false);
            }
        }
    }
}
