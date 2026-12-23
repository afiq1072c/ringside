using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Fire Pro-style OUTSIDE action for the pixel match: roll-outs under the bottom rope, following them
    /// out, the plancha over the top rope (and the crash when it misses), floor strikes, the barricade
    /// whip (the guard rail rattles), the apron suplex, sliding back in, and the ref count overlay.
    /// Travel is scripted with pure <see cref="PixelPath"/>s (whole pixels); the moves themselves come
    /// from moves.json and play through the AnimationStage like any exchange, so hit-stop, the grapple
    /// lock and the impact juice all work outside too. The follow camera frames both wrestlers.
    /// The sim's tick order outside: RefCount, (LocationChange follow), Move, spot, (ReturnToRing x2).
    /// Outside spots have no Interaction event: the spot event carries Hit and Value.
    /// </summary>
    public sealed partial class MatchDirector
    {
        PixelRefCount _refCount;

        // ------------------------------------------------------------------ helpers

        static float Sx(PoseAnimator a) => PixelLayout.ScreenX(PixelLayout.Snap(a.FeetX));
        static float Sy(PoseAnimator a) => PixelLayout.ScreenY(PixelLayout.Snap(a.BaseY));

        /// <summary>Bodies outside the front ropes draw in front of them (and the ring skirt).</summary>
        static int SortFor(PoseAnimator a, int order) => Sy(a) > Balance.PixelOutsideSortY ? order + 550 : order;

        static bool HasOutside(List<MatchEvent> events, int from, int to)
        {
            for (int i = Mathf.Max(0, from); i < Mathf.Min(to, events.Count); i++)
                if (MatchEventTypes.IsOutside(events[i].Type)) return true;
            return false;
        }

        void StartPath(WrestlerView v, PixelPath path, bool idlePose)
        {
            if (v == null || path == null) return;
            if (_lock != null && (_lock.Info.Def == v || _lock.Info.Atk == v)) ReleaseGrapple();
            v.Path = path; v.PathFrame = -1; // the next animation frame is the path's first, not its second
            v.Anim.MinX = float.NegativeInfinity; v.Anim.MaxX = float.PositiveInfinity;
            v.Anim.CancelKnockback(); v.Anim.WalkTarget = null;
            if (idlePose) v.Core.SetPose(PoseNames.Idle);
        }

        /// <summary>Drive a wrestler from its path this frame (position, lift, sprite, draw order).</summary>
        void ApplyPath(WrestlerView v)
        {
            if (v?.Path == null) return;
            var a = v.Anim;
            // A path starts from where the body is now: it may have moved since the path was planned (a delayed
            // path, or a plan that assumed both stood on one line).
            if (v.PathFrame >= v.Path.Delay && !v.Path.Started) v.Path.StartFrom(Sx(a), Sy(a));
            var s = v.Path.Sample(v.PathFrame);
            if (!s.Active) return;
            a.CancelKnockback(); a.WalkTarget = null; a.Core.HoldRoot();
            a.HomeX = PixelLayout.WorldX(s.X); a.BaseY = PixelLayout.WorldY(s.Y);
            a.LiftPx = s.Lift;
            a.ShowShadow = true;
            a.SpriteOverride = s.Done ? null : s.Sprite;
            a.Depth = s.Depth;
            if (s.Face != 0) a.Facing = s.Face;
            if (s.Rope != null && !s.Done) _ropeFlex.Add(new RopeFlex(s.Rope, s.Rope.Side == RopeSide.Front || s.Rope.Side == RopeSide.Back ? s.X : s.Y, s.RopeAmount));
            a.SetSortingBase(SortFor(a, v.Team == 0 ? 120 : 140));
            if (s.Done) { v.Path = null; a.LiftPx = 0; SetBounds(v); }
        }

        /// <summary>Movement bounds and feet line for the wrestler's current location.</summary>
        void SetBounds(WrestlerView v)
        {
            var a = v.Anim;
            switch (v.Loc)
            {
                case RingLocation.Floor:
                    a.MinX = PixelLayout.WorldX(Balance.PixelFloorMinX); a.MaxX = PixelLayout.WorldX(Balance.PixelFloorMaxX);
                    v.InRing = false;
                    break;
                case RingLocation.Apron:
                    if (v.Slot != _legal[v.Team]) { a.MinX = a.HomeX; a.MaxX = a.HomeX; } // a waiting tag partner stays on his spot
                    else { a.MinX = PixelLayout.WorldX(OutsideChoreo.ClampApronX(-9999)); a.MaxX = PixelLayout.WorldX(OutsideChoreo.ClampApronX(9999)); }
                    v.InRing = false;
                    break;
                default:
                {
                    // Inside the ropes: the usual fighting width, or the mat's width at this depth (the tag corner).
                    float half = Mathf.Max(RingHalf, (PixelLayout.MatHalfAt(Sy(a)) - 12f) / Balance.PixelPPU);
                    a.MinX = -half; a.MaxX = half;
                    v.InRing = true;
                    break;
                }
            }
            // no clamp here: a body outside the new bounds walks back in (PoseAnimator.FrameTick)
        }

        void PutOnFloor(WrestlerView v, float x)
        {
            v.Loc = RingLocation.Floor; v.Path = null;
            v.Anim.SpriteOverride = null; v.Anim.LiftPx = 0;
            v.Anim.Scale = Balance.PixelMotionScale;
            v.Anim.Snap(x, PixelLayout.WorldY(Balance.PixelFloorY));
            SetBounds(v);
            v.Anim.SetSortingBase(SortFor(v.Anim, v.Team == 0 ? 100 : 160));
        }

        void PutOnFrontApron(WrestlerView v, float x)
        {
            v.Loc = RingLocation.Apron; v.Path = null;
            v.Anim.SpriteOverride = null; v.Anim.LiftPx = 0;
            v.Anim.Scale = Balance.PixelMotionScale;
            v.Anim.Snap(PixelLayout.WorldX(OutsideChoreo.ClampApronX(PixelLayout.ScreenX(x))), PixelLayout.WorldY(Balance.PixelApronFeetY));
            SetBounds(v);
            v.Anim.SetSortingBase(SortFor(v.Anim, v.Team == 0 ? 100 : 160));
        }

        IEnumerator WaitPaths(params WrestlerView[] views)
        {
            float t = 0f;
            while (t < 4f && !_skipRequested)
            {
                bool any = false;
                foreach (var v in views) if (v?.Path != null) any = true;
                if (!any) yield break;
                t += Time.deltaTime * PlayRate;
                yield return null;
            }
            foreach (var v in views) if (v?.Path != null) { var e = v.Path.End; v.Path = null; v.Anim.HomeX = PixelLayout.WorldX(e.x); v.Anim.BaseY = PixelLayout.WorldY(e.y); v.Anim.SpriteOverride = null; v.Anim.LiftPx = 0; SetBounds(v); }
        }

        /// <summary>Snap a body to a location if the screen disagrees with the sim (highlights, skipped sequences).</summary>
        void EnsureAt(WrestlerView v, RingLocation loc, WrestlerView near)
        {
            if (v == null || v.Loc == loc) return;
            float x = near != null ? near.Anim.HomeX + (v.Anim.HomeX >= near.Anim.HomeX ? 1 : -1) * Spacing : v.Anim.HomeX;
            if (loc == RingLocation.Floor) PutOnFloor(v, x);
            else if (loc == RingLocation.Apron) PutOnFrontApron(v, x);
            else PutInRing(v, Mathf.Clamp(x, -RingHalf, RingHalf));
        }

        /// <summary>Before an in-ring exchange: anyone still outside slides back in first.</summary>
        IEnumerator EnsureInRing(MatchEvent main)
        {
            var a = View(main.Actor); var b = View(main.Target);
            var outside = new List<WrestlerView>();
            if (a != null && a.Loc != RingLocation.InRing && a.InRing == false && a.Slot == _legal[a.Team]) outside.Add(a);
            if (b != null && b.Loc != RingLocation.InRing && b.InRing == false && b.Slot == _legal[b.Team]) outside.Add(b);
            if (outside.Count == 0) yield break;
            yield return SlideBackIn(outside);
        }

        // ------------------------------------------------------------------ the outside part of one tick

        IEnumerator PresentOutside(List<MatchEvent> events, int from, int to)
        {
            if (!_pixel)
            {
                // Box-rig fallback: play the spots in place.
                for (int i = from; i < to && i < events.Count; i++)
                    if (MatchEventTypes.IsOutsideSpot(events[i].Type))
                    {
                        var e = events[i];
                        StartExchange(new MatchEvent { Type = MatchEventType.Interaction, Actor = e.Actor, Target = e.Target, MoveName = e.MoveName, Hit = e.Hit }, null);
                        var v = View(e.Actor);
                        if (v != null) yield return WaitUntilIdle(v.Core, 2f);
                    }
                yield break;
            }

            var apron = new List<WrestlerView>();
            var returners = new List<WrestlerView>();
            MatchEvent lastMove = null;
            for (int i = from; i < to && i < events.Count; i++)
            {
                if (_skipRequested) yield break;
                var e = events[i];
                switch (e.Type)
                {
                    case MatchEventType.RefCount:
                        _refCount?.Show((int)e.Value);
                        if (_cfg.Stipulation == MatchStipulation.Hardcore) break; // no count-outs: nothing to count
                        _ref?.OutsideCount((int)e.Value, OutsideX());
                        if (e.Value >= Balance.PixelRefCountHotFrom) _audio.Pop(0.3f);
                        if (e.Detail == MatchSimulator.CountedAlone) yield return CountedAlone(View(e.Actor), (int)e.Value); // MatchDirector.Irregular
                        break;
                    case MatchEventType.RollOut:
                        yield return RollOut(View(e.Actor));
                        break;
                    case MatchEventType.LocationChange:
                        if (e.Detail == "follow") yield return FollowOut(View(e.Actor));
                        else if (e.Detail == "apron")
                        {
                            var v = View(e.Actor);
                            if (v != null && !apron.Contains(v)) apron.Add(v);
                            if (apron.Count == 2) { yield return ClimbToApron(apron); apron.Clear(); }
                        }
                        break;
                    case MatchEventType.Move:
                        lastMove = e;
                        break;
                    case MatchEventType.Dive:
                    case MatchEventType.FloorBrawl:
                    case MatchEventType.BarricadeWhip:
                    case MatchEventType.ApronSpot:
                        if (apron.Count > 0) { yield return ClimbToApron(apron); apron.Clear(); }
                        yield return Spot(e, lastMove);
                        break;
                    case MatchEventType.Surprise:
                        if (e.Detail == MatchSimulator.SurpriseNine) BackAtNine(e);
                        break;
                    case MatchEventType.ReturnToRing:
                    {
                        var v = View(e.Actor);
                        if (v != null && !returners.Contains(v)) returners.Add(v);
                        break;
                    }
                }
            }
            if (returners.Count > 0)
            {
                yield return SlideBackIn(returners);
                if (events.Exists(e => e.Type == MatchEventType.ReturnToRing && e.Detail == MatchSimulator.CountedAlone)) yield break; // the count goes on for the other man
                _refCount?.Show(0);
                _ref?.Watch();
            }
        }

        // ------------------------------------------------------------------ sequences

        IEnumerator RollOut(WrestlerView v)
        {
            if (v == null) yield break;
            // Let the hit sell first (down on the mat), then roll under the bottom rope toward the camera.
            float t = 0f;
            // (and is put down first: he does not drop out of a hold in mid-air)
            while (((v.Core.IsPlaying && v.Anim.ShownSprite != PoseNames.Down && t < 1.2f) || (_lock != null && _lock.Info.Def == v && t < 2.5f)) && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            StartPath(v, OutsideChoreo.RollOut(Sx(v.Anim), Sy(v.Anim)), idlePose: true);
            v.Loc = RingLocation.Floor; v.InRing = false;
            _audio.Pop(0.3f);
            yield return WaitPaths(v);
        }

        IEnumerator FollowOut(WrestlerView v)
        {
            if (v == null) yield break;
            var other = Legal(1 - v.Team);
            float ox = other != null ? Sx(other.Anim) : Sx(v.Anim);
            int side = Sx(v.Anim) <= ox ? -1 : 1;
            float landX = OutsideChoreo.ClampFloorX(ox + side * Balance.PixelFloorSpacingPx);
            if (Mathf.Abs(landX - ox) < Balance.PixelFloorSpacingPx * 0.5f) landX = OutsideChoreo.ClampFloorX(ox - side * Balance.PixelFloorSpacingPx);
            StartPath(v, OutsideChoreo.ClimbOut(Sx(v.Anim), Sy(v.Anim), landX), idlePose: true);
            v.Loc = RingLocation.Floor; v.InRing = false;
            yield return WaitPaths(v);
            if (other != null) v.Anim.Facing = Sx(other.Anim) >= Sx(v.Anim) ? 1 : -1;
        }

        IEnumerator ClimbToApron(List<WrestlerView> views)
        {
            var list = views.ToArray();
            // Keep their order along the apron with exchange spacing.
            System.Array.Sort(list, (p, q) => Sx(p.Anim).CompareTo(Sx(q.Anim)));
            float mid = OutsideChoreo.ClampApronX((Sx(list[0].Anim) + Sx(list[list.Length - 1].Anim)) * 0.5f);
            float gap = Spacing * Balance.PixelPPU;
            for (int k = 0; k < list.Length; k++)
            {
                var v = list[k];
                if (v.Loc == RingLocation.Apron) continue;
                float tx = OutsideChoreo.ClampApronX(mid + (k - (list.Length - 1) * 0.5f) * gap);
                StartPath(v, OutsideChoreo.ToApron(Sx(v.Anim), Sy(v.Anim), tx, k * 6), idlePose: true);
                v.Loc = RingLocation.Apron; v.InRing = false;
            }
            yield return WaitPaths(list);
            if (list.Length == 2) { list[0].Anim.Facing = 1; list[1].Anim.Facing = -1; }
        }

        IEnumerator SlideBackIn(List<WrestlerView> views)
        {
            var list = new List<WrestlerView>();
            foreach (var v in views) if (v != null && v.Loc != RingLocation.InRing) list.Add(v);
            if (list.Count == 0) yield break;
            float lo = PixelLayout.ScreenX(-RingHalf + 0.5f), hi = PixelLayout.ScreenX(RingHalf - 0.5f);
            float gap = Spacing * Balance.PixelPPU;
            float? prev = null;
            for (int k = 0; k < list.Count; k++)
            {
                var v = list[k];
                float rx = Mathf.Clamp(Sx(v.Anim), lo, hi);
                if (prev.HasValue && Mathf.Abs(rx - prev.Value) < gap) rx = Mathf.Clamp(prev.Value + (rx >= prev.Value ? gap : -gap), lo, hi);
                if (prev.HasValue && Mathf.Abs(rx - prev.Value) < gap) rx = Mathf.Clamp(prev.Value - (rx >= prev.Value ? gap : -gap), lo, hi);
                prev = rx;
                bool fromApron = v.Loc == RingLocation.Apron;
                StartPath(v, OutsideChoreo.Return(Sx(v.Anim), Sy(v.Anim), fromApron, Mathf.Round(rx), k * Balance.PixelReturnLagFrames), idlePose: true);
                v.Loc = RingLocation.InRing;
            }
            yield return WaitPaths(list.ToArray());
            foreach (var v in list) { v.InRing = true; SetBounds(v); v.Anim.SetSortingBase(v.Team == 0 ? 100 : 160); }
        }

        /// <summary>One outside exchange: the Move plus its spot event (Hit, Value). Misses read as reversals.</summary>
        IEnumerator Spot(MatchEvent spot, MatchEvent move)
        {
            var actor = View(spot.Actor); var target = View(spot.Target);
            if (actor == null || target == null) yield break;
            if (move != null && move.Actor == spot.Actor)
            {
                EnsureAt(actor, move.ActorLocation, target);
                EnsureAt(target, move.TargetLocation, actor);
            }
            var seq = Db.Moves.Move(spot.MoveName);
            var def = OutsideCatalog.ByName(spot.MoveName);
            bool dive = spot.Type == MatchEventType.Dive;
            // Strikes, whips and suplexes that "miss" were blocked or reversed: the other wrestler does it.
            bool swap = !spot.Hit && !dive;
            var a = swap ? target : actor; var d = swap ? actor : target;
            bool landed = spot.Hit || swap;

            Begin(a, d);
            int dir = Sx(d.Anim) >= Sx(a.Anim) ? 1 : -1;
            a.Anim.Facing = dir;
            if (!d.Core.IsPlaying) d.Anim.Facing = -dir;

            int hitStop = def != null && def.Value >= Balance.HeavyHitValue ? Balance.HitStopFramesHeavy : Balance.HitStopFrames;
            if (dive)
            {
                float tx = Sx(d.Anim), landX = landed ? tx - dir * 8 : tx;
                StartPath(a, OutsideChoreo.Dive(Sx(a.Anim), Sy(a.Anim), landX, seq.HitFrame), idlePose: false);
                if (!landed) StartPath(d, OutsideChoreo.Dodge(tx, Sy(d.Anim), dir, Mathf.Max(0, seq.HitFrame - 12)), idlePose: false);
                a.Loc = RingLocation.Floor; a.InRing = false;
                _arena.Pop(0.5f);
                _audio.Roar(0.6f);
            }
            else if (spot.Type == MatchEventType.BarricadeWhip && landed)
            {
                int lockFrames = seq.Keys.Count > 0 ? seq.Keys[0].Frames : 8;
                StartPathLater(d, OutsideChoreo.WhipIntoBarricade(Sx(d.Anim), Sy(d.Anim), dir, seq.HitFrame, lockFrames));
            }

            CaptionMove(a, d, seq.Name, MoveCaptions.Sub(landed, reversal: swap, aerial: dive), def != null && def.Value >= Balance.HeavyHitValue);
            var ex = _stage.PlayExchange(a.Core, d.Core, seq, landed ? Db.Moves.Sell(seq.Sell) : null, landed, hitStop);
            var info = new ImpactInfo { Atk = a, Def = d, Move = def, SellName = seq.Sell, Spot = spot.Type, Landed = landed };
            ex.Tag = info;
            if (landed && PixelGrapplePairs.IsGrappleMove(seq)) LockGrapple(info);

            bool stays = spot.Detail == MatchSimulator.CountedAlone;
            if (stays) yield return StayDown(d); // he does not get up from this one
            yield return WaitUntilIdle(a.Core, 3f);
            yield return WaitPaths(a, d);
            if (stays) yield break;
            if (landed) yield return WaitUntilIdle(d.Core, 1.2f);
            if (dive) { SetBounds(a); if (!landed) SetBounds(d); }

            if (spot.Type == MatchEventType.BarricadeWhip && landed)
            {
                // Peel off the rail and walk back to the floor line beside the attacker.
                yield return WaitUntilIdle(d.Core, 1.5f);
                float back = OutsideChoreo.ClampFloorX(Sx(a.Anim) + dir * Balance.PixelFloorSpacingPx);
                StartPath(d, OutsideChoreo.Regroup(Sx(d.Anim), Sy(d.Anim), back), idlePose: false);
                yield return WaitPaths(d);
            }
        }

        /// <summary>A path that waits for its Delay while the pose animator and the grapple lock keep the body.</summary>
        void StartPathLater(WrestlerView v, PixelPath path)
        {
            v.Path = path; v.PathFrame = 0;
            v.Anim.MinX = float.NegativeInfinity; v.Anim.MaxX = float.PositiveInfinity;
        }

        void OutsideImpact(ImpactInfo info, bool landed, int dir)
        {
            var d = info.Def.Anim; var a = info.Atk.Anim;
            float juice = Juice();
            switch (info.Spot)
            {
                case MatchEventType.Dive:
                {
                    var spot = landed ? d.FeetPosition : a.FeetPosition;
                    _pfx.Spawn(PixelFxKind.Dust, spot + new Vector3(0f, 2f / Balance.PixelPPU, 0f));
                    _cam.Nudge(Balance.PixelSlamNudgePx);
                    _cam.Shake(Balance.ShakeHeavy * juice);
                    if (landed)
                    {
                        _pfx.Spawn(PixelFxKind.BigSpark, d.ChestPosition);
                        if (d.Pixel != null) d.Pixel.FlashWhite(Balance.PixelWhiteFlashFrames);
                        _arena.Pop(1f);
                        _audio.Pop(1f);
                        _audio.Roar(1f);
                    }
                    else
                    {
                        // Crash and burn: the diver eats the floor.
                        a.Core.Play(Db.Moves.Sell(SellNames.Knockdown));
                        if (a.Pixel != null) a.Pixel.FlashWhite(Balance.PixelWhiteFlashFrames);
                        _audio.Gasp();
                        _arena.Pop(0.7f);
                    }
                    _audio.Impact(true);
                    break;
                }
                case MatchEventType.BarricadeWhip:
                    _pixArena?.ShakeBarricade();
                    _pfx.Spawn(PixelFxKind.BigSpark, d.ChestPosition + new Vector3(0f, -6f / Balance.PixelPPU, 0f));
                    _pfx.Spawn(PixelFxKind.Sweat, d.ChestPosition, dir < 0);
                    _cam.Shake(Balance.ShakeHeavy * juice);
                    _cam.Nudge(1);
                    if (d.Pixel != null) d.Pixel.FlashWhite(Balance.PixelWhiteFlashFrames);
                    _audio.Impact(true);
                    _arena.Pop(0.8f);
                    break;
                case MatchEventType.ApronSpot:
                    _pfx.Spawn(PixelFxKind.Dust, d.FeetPosition + new Vector3(0f, 2f / Balance.PixelPPU, 0f));
                    _pfx.Spawn(PixelFxKind.BigSpark, d.FeetPosition + new Vector3(0f, 8f / Balance.PixelPPU, 0f));
                    _cam.Nudge(Balance.PixelSlamNudgePx + 1);
                    _cam.Shake(Balance.ShakeHeavy * juice);
                    if (d.Pixel != null) d.Pixel.FlashWhite(Balance.PixelWhiteFlashFrames);
                    _audio.Impact(true);
                    _arena.Pop(1f);
                    _audio.Pop(0.8f);
                    break;
                default: // FloorBrawl: a normal strike, knockback kept on the floor.
                    PixelImpact(info, false, juice, dir);
                    break;
            }
        }

        // ------------------------------------------------------------------ the lock-up

        /// <summary>
        /// Collar-and-elbow approach before the Grapple move: both back off a step while circling a few
        /// pixels in depth (one toward the camera, one away), then step in to tie up.
        /// </summary>
        IEnumerator LockupApproach(WrestlerView atk, WrestlerView def)
        {
            if (atk == null || def == null || atk.Loc != RingLocation.InRing || def.Loc != RingLocation.InRing) yield break;
            if (atk.Core.IsPlaying || def.Core.IsPlaying) yield return WaitUntilIdle(def.Core, 0.8f);
            _scripted = true;
            float ax = Sx(atk.Anim), dx = Sx(def.Anim), y = Balance.PixelFeetY;
            float lo = PixelLayout.ScreenX(-RingHalf) + 20, hi = PixelLayout.ScreenX(RingHalf) - 20;
            float meet = Mathf.Round(Mathf.Clamp((ax + dx) * 0.5f, lo, hi));
            int aSide = ax <= dx ? -1 : 1;
            atk.Anim.Facing = -aSide; def.Anim.Facing = aSide;
            StartPath(atk, OutsideChoreo.Circle(ax, y, aSide, 1, meet), idlePose: true);
            StartPath(def, OutsideChoreo.Circle(dx, y, -aSide, -1, meet), idlePose: true);
            yield return WaitPaths(atk, def);
            atk.Anim.Facing = -aSide; def.Anim.Facing = aSide;
            _scripted = false;
        }
    }
}
