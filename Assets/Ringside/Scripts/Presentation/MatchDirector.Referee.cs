using System.Collections;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The pixel referee (pixel matches only): a <see cref="PixelWrestlerView"/> with the referee's sprite set, driven by the
    /// pure <see cref="RefereeBrain"/> one tick per animation frame (so the speed bar scales him and hit-stop freezes him
    /// with everyone else). He watches from a clear spot, hops out of the way of runs and dives, slides in and slaps the
    /// mat for covers (the HUD count follows his slaps through <see cref="PinCount"/>), checks holds, calls for the bell,
    /// raises the winner's hand, leans on the ropes to count the wrestlers on the floor, and holds a hand out at tags.
    /// He never holds up the match: every wait on him is bounded and in scaled time, and a skip just places him.
    /// </summary>
    public sealed partial class MatchDirector
    {
        RefereeBrain _ref;
        PixelWrestlerView _refView;
        Transform _refRoot;
        PinCount _pinCount;
        int _holdFrames;
        bool _refAutoCheck;

        void BuildReferee()
        {
            _ref = null; _refView = null; _refRoot = null; _pinCount = null; _holdFrames = 0; _refAutoCheck = false;
            if (!_pixel) return;
            var go = new GameObject("Referee");
            go.transform.SetParent(_world, false);
            _refRoot = go.transform;
            _refView = PixelWrestlerView.Build(_refRoot, PixelRefereePoses.Look());
            _ref = new RefereeBrain();
            _ref.Place(Balance.PixelRingCenterX, Balance.PixelRingBackY + 24, 1);
            ApplyReferee();
        }

        /// <summary>Is <paramref name="v"/> a legal wrestler standing (or flying) over the mat? Those are the bodies the referee works around.</summary>
        bool OverMat(WrestlerView v)
        {
            if (v == null || _inEntrance || v.Slot != _legal[v.Team] || !v.Anim.Visible) return false;
            float x = Sx(v.Anim), y = Sy(v.Anim);
            return y >= Balance.PixelRingBackY && y <= Balance.PixelRingFrontY && Mathf.Abs(x - Balance.PixelRingCenterX) <= PixelLayout.MatHalfAt(y);
        }

        void FeedReferee()
        {
            for (int slot = 0; slot < 4; slot++)
            {
                var v = _views[slot];
                if (v == null) { _ref.SetBody(slot, false, 0f, 0f); continue; }
                _ref.SetBody(slot, OverMat(v), Sx(v.Anim), Sy(v.Anim), v.Anim.LiftPx);
            }
        }

        /// <summary>One animation frame (only frames the stage advanced).</summary>
        void TickReferee()
        {
            if (_ref == null) return;
            FeedReferee();
            _ref.Tick();
            _pinCount?.Tick();
            _refView?.FrameTick();
            UpdateHoldCheck();
        }

        /// <summary>A submission hold that lasts: he goes over and asks; back to watching when it breaks.</summary>
        void UpdateHoldCheck()
        {
            bool hold = _lock != null && _lock.Engaged && _lock.Info.SellName == ExtraMoves.SellHold && _lock.Info.Def != null;
            if (hold && _ref.Mode == RefMode.Watch && !_refAutoCheck)
            {
                if (++_holdFrames >= Balance.PixelRefHoldCheckAfterFrames)
                {
                    var d = _lock.Info.Def.Anim;
                    _ref.CheckHold(Sx(d), Sy(d), HoldHeadSide(d));
                    _refAutoCheck = true;
                }
            }
            if (_ref.Mode == RefMode.Check && _lock != null && _lock.Engaged && _lock.Info.Def != null)
            {
                var d = _lock.Info.Def.Anim;
                _ref.FollowHold(Sx(d), Sy(d), HoldHeadSide(d));
            }
            if (!hold)
            {
                _holdFrames = 0;
                if (_refAutoCheck) { _refAutoCheck = false; if (_ref.Mode == RefMode.Check) _ref.Watch(); }
            }
        }

        /// <summary>The side the head (and the reaching hand) of the man in a hold is on: on the mat it lies behind him, sitting in a sleeper it is in front.</summary>
        static int HoldHeadSide(PoseAnimator held)
        {
            bool sitting = held.SpriteOverride != null && held.SpriteOverride.StartsWith(PixelPosesExtra.Choked, System.StringComparison.Ordinal);
            return (held.Facing >= 0 ? 1 : -1) * (sitting ? 1 : -1);
        }

        /// <summary>Every frame after the wrestlers: put the sprite where the brain says (whole pixels), sorted by depth.</summary>
        void ApplyReferee()
        {
            if (_ref == null || _refRoot == null) return;
            _refRoot.localPosition = new Vector3(PixelLayout.Snap(PixelLayout.WorldX(_ref.X)), PixelLayout.Snap(PixelLayout.WorldY(_ref.Y)), 0f);
            _refView.SetVisible(true);
            _refView.Show(_ref.Sprite, _ref.Facing, _ref.Lift, 0, true);
            float sum = 0f; int n = 0;
            for (int slot = 0; slot < 4; slot++) if (OverMat(_views[slot])) { sum += Sy(_views[slot].Anim); n++; }
            int order = n > 0 && _ref.Y < sum / n - 0.5f ? Balance.PixelRefOrderBehind : Balance.PixelRefOrderFront;
            if (_ref.Y > Balance.PixelOutsideSortY) order += 550;
            _refView.SetSortingBase(order);
        }

        /// <summary>Camera: while he counts (or checks, or leans on the ropes), keep him in the frame too.</summary>
        Vector2 FrameReferee(Vector2 focus)
        {
            if (_ref == null || !_ref.WantsFraming) return focus;
            float fx = focus.x, fy = focus.y;
            _ref.KeepInView(ref fx, ref fy, _cam.View.ViewWidth, _cam.View.ViewHeight);
            return new Vector2(fx, fy);
        }

        /// <summary>Snap him to a sensible watching spot beside the legal pair (start, skips, highlight cuts, recovered errors).</summary>
        void PlaceReferee()
        {
            if (_ref == null) return;
            _pinCount = null; _refAutoCheck = false; _holdFrames = 0;
            var a = Legal(0); var b = Legal(1);
            float x = Balance.PixelRingCenterX, y = Balance.PixelFeetY - Balance.PixelRefBackPx;
            int facing = 1;
            if (a != null && b != null)
            {
                float ax = Sx(a.Anim), bx = Sx(b.Anim);
                float lo = Mathf.Min(ax, bx) - Balance.PixelRefSideGapPx, hi = Mathf.Max(ax, bx) + Balance.PixelRefSideGapPx;
                float cl = lo, cy = y; RefereeBrain.ClampInRing(ref cl, ref cy);
                bool leftFits = Mathf.Abs(cl - lo) < 1f;
                x = leftFits ? lo : hi;
                facing = leftFits ? 1 : -1;
            }
            _ref.Place(x, y, facing);
            FeedReferee();
            ApplyReferee();
        }

        /// <summary>After a skip: the final picture has him raising the winner's hand.</summary>
        void PlaceRefereeWithWinner(WrestlerView winner)
        {
            if (_ref == null || winner == null) return;
            PlaceReferee();
            _ref.RaiseHand(Sx(winner.Anim), Sy(winner.Anim), snap: true);
            ApplyReferee();
        }

        /// <summary>Where the wrestlers on the floor are (screen x), for the outside count.</summary>
        float OutsideX()
        {
            float sum = 0f; int n = 0;
            for (int t = 0; t < 2; t++)
            {
                var v = Legal(t);
                if (v == null || v.Loc == RingLocation.InRing) continue;
                sum += Sx(v.Anim); n++;
            }
            if (n == 0) for (int t = 0; t < 2; t++) { var v = Legal(t); if (v != null) { sum += Sx(v.Anim); n++; } }
            return n > 0 ? sum / n : Balance.PixelRingCenterX;
        }

        /// <summary>
        /// The count on a cover: the referee slaps the mat on the beat and the banner shows each number as his hand lands.
        /// Bounded: <see cref="PinCount.MaxFrames"/> of animation, plus half a second, in scaled time. Without a referee
        /// (box-rig matches) the banners run on the plain timer.
        /// </summary>
        /// <summary>One count of a cover: slower in the last stretch of a main event, whoever wins it.</summary>
        float CountStep => Balance.PinCountStepSeconds * (BigMatch && _sim.CurrentBeat >= MatchBeat.NearFall ? Balance.PinCountLateMainEvent : 1f);
        bool BigMatch => _sim != null && _sim.Result.Billing == MatchBilling.MainEvent;

        IEnumerator RefereeCount(PinCountEnd end)
        {
            float step = CountStep;
            if (_ref == null)
            {
                int last = end == PinCountEnd.Three ? 3 : end == PinCountEnd.KickoutAtOne ? 1 : 2;
                for (int k = 1; k <= last; k++)
                {
                    CountBanner(k, end);
                    yield return WaitScaled(k == last && end != PinCountEnd.Three ? step * 0.8f : k == 3 ? step * 0.6f : step);
                }
                yield break;
            }
            var pc = new PinCount(_ref, end, Mathf.RoundToInt(step * Balance.AnimFramesPerSecond));
            _pinCount = pc;
            float limit = pc.MaxFrames / (float)Balance.AnimFramesPerSecond + 0.5f, t = 0f;
            int shown = 0;
            while (!pc.Done && t < limit && !_skipRequested)
            {
                if (pc.Shown > shown) { shown = pc.Shown; CountBanner(shown, end); }
                t += Time.deltaTime * PlayRate;
                yield return null;
            }
            if (_pinCount == pc) _pinCount = null;
            if (_skipRequested) yield break;
            int final = pc.Done ? pc.Shown : pc.FinalCount;
            while (shown < final) { shown++; CountBanner(shown, end); }
            if (!pc.Done && end != PinCountEnd.Three) _ref.SignalKickout();
            if (end == PinCountEnd.Three) yield return WaitScaled(step * 0.5f); // the third slap sinks in
        }

        void CountBanner(int n, PinCountEnd end)
        {
            float step = CountStep;
            if (n >= 3) _hud.Banner("3!", "", UiKit.Gold, Real(step));
            else if (n == 2 && end == PinCountEnd.KickoutAtTwoNine) _hud.Banner("2 ...", "", Color.white, Real(step));
            else _hud.Banner(n.ToString(), "", Color.white, Real(step));
            _audio.Impact(false);
        }
    }
}
