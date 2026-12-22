using System.Collections;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The tag partner's pin save (the sim's PinSave event). Saved: the cover or hold goes on, the partner climbs in and
    /// stomps it apart, and the referee orders them back to the apron. Cut off: the other partner meets them on the way
    /// and the finish goes through.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>A cut-off save waiting to be played in the middle of this tick's pin or submission.</summary>
        MatchEvent _pinSave;

        bool OnApronWaiting(WrestlerView v) => v != null && v.Loc == RingLocation.Apron && v.Slot != _legal[v.Team];

        /// <summary>The partner comes over the ropes and runs to <paramref name="x"/> (screen px).</summary>
        void StartRunIn(WrestlerView p, float x)
        {
            float spotX = EntranceTimeline.TagSpotX(p.Team);
            x = Mathf.Clamp(x, PixelLayout.ScreenX(-RingHalf), PixelLayout.ScreenX(RingHalf));
            StartPath(p, new PixelPath(Sx(p.Anim), Sy(p.Anim))
                .To(spotX, Balance.PixelTagSpotY, Balance.PixelHotTagClimbInFrames, PixelPoseMap.Hop, 12)
                .To(x, Balance.PixelFeetY, WalkFrames(spotX, x, Balance.PixelHotTagRunPxPerFrame), PixelPath.Walk), idlePose: true);
            p.Loc = RingLocation.InRing; p.InRing = true;
        }

        IEnumerator RunInStrike(WrestlerView from, WrestlerView to, MoveDef move)
        {
            if (to.Anim.HomeX != from.Anim.HomeX) from.Anim.Facing = to.Anim.HomeX > from.Anim.HomeX ? 1 : -1;
            var seq = Db.Moves.Move(move.Name);
            var ex = _stage.PlayExchange(from.Core, to.Core, seq, Db.Moves.Sell(seq.Sell), true, Balance.HitStopFramesHeavy);
            ex.Tag = new ImpactInfo { Atk = from, Def = to, Move = move, SellName = seq.Sell, Landed = true };
            yield return WaitUntilIdle(from.Core, 1.2f);
        }

        /// <summary>The save works: the finish is broken up and the match goes on.</summary>
        IEnumerator PinSaveSequence(MatchEvent save)
        {
            var saver = View(save.Actor); var pinner = View(save.Target);
            var pinned = pinner != null ? Legal(1 - pinner.Team) : null;
            if (saver == null || pinner == null || pinned == null) yield break;
            bool submission = save.Detail == "submission";
            bool visible = _pixel && OnApronWaiting(saver);

            if (submission) yield return CoverSaveHold(pinner, pinned);
            else yield return CoverSequence(pinner, pinned);
            _scripted = true;
            if (!_highlightMode) Music.DropOut(); // hold its breath, like any cover
            _audio.Gasp();
            _arena.Pop(0.8f);
            if (visible)
            {
                int dir = Sx(saver.Anim) >= Sx(pinner.Anim) ? 1 : -1;
                StartRunIn(saver, Sx(pinner.Anim) + dir * Balance.PixelDoubleTeamOffsetPx);
            }
            // the count gets to two while the partner is on the way
            if (!submission) yield return RefereeCount(PinCountEnd.KickoutAtTwoNine);
            if (visible)
            {
                yield return WaitPaths(saver);
                if (_lock != null) ReleaseGrapple();
                pinner.Core.Stop();
                yield return RunInStrike(saver, pinner, MoveCatalog.Stomp);
            }
            if (_lock != null) ReleaseGrapple();
            Music.SlamBack();
            _hud.Banner("BROKEN UP!", saver.W.Name + " makes the save", new Color(1f, 0.6f, 0.2f), Real(1.3f));
            _cam.Shake(Balance.ShakeMedium * Juice());
            _arena.Pop(1f);
            _arena.Ovation(2.5f);
            _audio.Pop(1f);
            _audio.Roar(1f);
            pinner.Anim.Rebase(); pinned.Anim.Rebase();
            pinner.Anim.Knockback(-pinner.Anim.Facing * Balance.KnockbackMedium * KnockScale);
            pinned.Core.Play(new MoveSequence { Name = "saved" }.Add(PoseNames.Down, 40, EaseType.EaseOut).Add(PoseNames.GetUp, 14, EaseType.EaseOut).Add(PoseNames.Idle, 12, EaseType.EaseInOut));
            // the referee turns on the intruder and orders them out
            _ref?.Enforce(Sx(saver.Anim), Sy(saver.Anim) + 4f);
            _hud.AddCommentary("The referee orders " + saver.W.Name + " back to the apron.", Color.white);
            _scripted = false;
            yield return WaitScaled(Balance.PinSaveArgueSeconds);
            if (visible) yield return PartnerBackToApron(saver, 0f);
            _ref?.Watch();
        }

        /// <summary>A hold that is about to be broken: it goes on just long enough for the partner to see the danger.</summary>
        IEnumerator CoverSaveHold(WrestlerView winner, WrestlerView loser)
        {
            _scripted = true;
            ReleaseLazy(winner); ReleaseLazy(loser);
            if (_pixel && _ref != null) { _refAutoCheck = false; _ref.CheckHold(Sx(loser.Anim), Sy(loser.Anim), HoldHeadSide(loser.Anim)); }
            loser.Core.BlendTo(PoseNames.Down, 8);
            var hold = SubmissionHoldFor(winner);
            winner.Core.Play(ExtraMoves.StruggleHold(hold, Mathf.RoundToInt(Balance.PinSaveHoldSeconds * 2f * Balance.AnimFramesPerSecond), release: false));
            if (_pixel)
            {
                LockGrapple(new ImpactInfo { Atk = winner, Def = loser, Landed = true, SellName = SellNames.None });
                if (_lock != null) _lock.KeepUntilFrame = hold.HitFrame;
            }
            _hud.AddCommentary(winner.W.Name + " has the hold locked in!", UiKit.Gold);
            yield return WaitScaled(Balance.PinSaveHoldSeconds);
        }

        /// <summary>The save that never arrives: the other partner climbs in and clotheslines the runner.</summary>
        IEnumerator PinSaveCutOffRun(MatchEvent save)
        {
            _pinSave = null;
            var saver = View(save.Actor); var stopper = View((int)save.Value);
            if (!_pixel || saver == null || stopper == null || !OnApronWaiting(saver) || !OnApronWaiting(stopper)) yield break;
            _scripted = true;
            float meet = (EntranceTimeline.TagSpotX(saver.Team) + Balance.PixelRingCenterX) * 0.5f;
            int dir = EntranceTimeline.TagSpotX(saver.Team) < Balance.PixelRingCenterX ? 1 : -1;
            StartRunIn(saver, meet);
            StartRunIn(stopper, meet + dir * Balance.PixelDoubleTeamOffsetPx);
            yield return WaitPaths(saver, stopper);
            yield return RunInStrike(stopper, saver, MoveCatalog.Clothesline);
            _hud.Banner("CUT OFF!", stopper.W.Name + " stops the save", new Color(1f, 0.6f, 0.2f), Real(0.9f));
            _audio.Pop(1f);
        }
    }
}
