using System.Collections;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The two rare finishes that are not a pin or a submission: one man lying on the floor while the referee counts to ten,
    /// and a chair shot the referee will not let go. Presentation only: MatchSimulator.Irregular.cs decided it.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>Let the fall play out, and leave him on the ground instead of letting him up.</summary>
        IEnumerator StayDown(WrestlerView v)
        {
            float t = 0f;
            while (!(v.Anim.ShownSprite ?? "").StartsWith(PoseNames.Down) && t < 3f && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            v.Core.SetPose(PoseNames.Down);
        }

        /// <summary>The referee sends him away from the man he hit.</summary>
        void BackOff(WrestlerView v, WrestlerView from)
        {
            if (!_pixel) return;
            float half = PixelLayout.MatHalfAt(Sy(v.Anim)) - 12f, x = Sx(v.Anim), mid = Balance.PixelRingCenterX;
            int dir = x >= Sx(from.Anim) ? 1 : -1;
            float tx = Mathf.Clamp(x + dir * Balance.IrregularBackOffPx, mid - half, mid + half);
            var path = new PixelPath(x, Sy(v.Anim));
            path.To(tx, Sy(v.Anim), WalkFrames(x, tx, Balance.PixelTagWalkPxPerFrame), PixelPath.Walk);
            StartPath(v, path, idlePose: true);
        }

        /// <summary>One count with a single man outside: he stirs, gets as far as his knees, and falls back.</summary>
        IEnumerator CountedAlone(WrestlerView v, int count)
        {
            if (v == null || !_pixel) yield break;
            _scripted = true;
            var other = Legal(1 - v.Team);
            if (count == Balance.CountOutLimit - 3) v.Core.SetPose(PixelPosesExtra.Seated);
            else if (count == Balance.CountOutLimit - 2)
            {
                v.Core.SetPose(PixelPosesExtra.Kneel);
                _arena.Pop(0.8f); // they will him up
                _audio.Roar(0.7f);
            }
            else
            {
                v.Core.SetPose(PoseNames.Down);
                if (count == Balance.CountOutLimit - 1) { _audio.Gasp(); if (!_highlightMode) Music.DropOut(); } // silence for the ten
            }
            if (count == Balance.CountOutLimit - 3 && other != null && !other.Core.IsPlaying) other.Core.Play(Db.Moves.Move("Taunt"));
            yield return WaitScaled(count >= Balance.CountOutLimit ? Balance.CountOutTenSeconds : Balance.CountOutBeatSeconds);
            _scripted = false;
        }

        IEnumerator IrregularSequence(MatchEvent end)
        {
            var winner = View(end.Actor); var loser = View(end.Target);
            if (winner == null || loser == null) yield break;
            bool countOut = end.Type == MatchEventType.CountOut;
            _scripted = true;
            if (countOut) loser.Core.SetPose(PoseNames.Down);
            else yield return StayDown(winner); // the chair lands first, and he does not get up from it
            _refCount?.Hide();
            _hud.EndCommentaryBefore(_tickFrom);
            _hud.HideCaption();
            SayRest();
            _ref?.CallForBell();
            _audio.RingBell();
            _audio.Gasp();
            _arena.Pop(1f);
            SetShot(FightShot.Medium);
            var red = new Color(1f, 0.38f, 0.3f);
            _hud.Banner(countOut ? "COUNTED OUT!" : "DISQUALIFIED!", loser.W?.Name ?? "", red, Real(Balance.IrregularCallSeconds));
            yield return WaitScaled(Balance.IrregularCallSeconds * 0.4f);
            if (!countOut) { yield return WaitUntilIdle(loser.Core, 1f); BackOff(loser, winner); }
            yield return WaitScaled(Balance.IrregularCallSeconds * 0.6f);

            _hud.Banner("WINNER!", TeamName(winner.Team) + (countOut ? " by count-out" : " by disqualification"), UiKit.Gold, Real(Balance.PinHoldSeconds));
            winner.Anim.Rebase();
            // the man who took the chair is in no state to celebrate: he gets to his feet and the referee does it for him
            if (countOut) winner.Core.Play(Db.Moves.Move("Celebrate"));
            else winner.Core.Play(new MoveSequence { Name = "up from the chair" }.Add(PoseNames.GetUp, 14, EaseType.EaseOut).Add(PoseNames.Idle, 12, EaseType.EaseInOut));
            _ref?.RaiseHand(Sx(winner.Anim), Sy(winner.Anim));
            yield return WaitScaled(Balance.PinHoldSeconds * 0.6f);
            SetShot(FightShot.Wide);
            yield return WaitScaled(Balance.PinHoldSeconds * 0.4f);
            _scripted = false;
        }

        /// <summary>The last picture after a skip: the counted-out man lies on the floor, a disqualified man is on his feet.</summary>
        void PlaceIrregularLoser(MatchResult r, WrestlerView loser)
        {
            if (loser == null) return;
            if (r.FinishType == FinishType.Disqualification) { loser.Core.SetPose(PoseNames.Idle); return; }
            if (_pixel && r.FinishType == FinishType.CountOut) PutOnFloor(loser, loser.Anim.HomeX);
        }
    }
}
