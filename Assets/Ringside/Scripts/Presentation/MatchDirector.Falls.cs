using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Two out of three falls on screen: the score on the HUD, a fall that is counted or tapped out like a finish (but
    /// with no celebration), and the bell for the next one. Presentation only: the sim already decided.
    /// </summary>
    public sealed partial class MatchDirector
    {
        int _shownFallsA, _shownFallsB;
        int _lastTickSecond = -1;

        /// <summary>Iron man: one tick for each new second on the clock as the time limit runs down.</summary>
        /// <summary>The sim's Urgency: the man behind is told to the crowd and the screen.</summary>
        void UrgencyCall(MatchEvent e)
        {
            var v = View(e.Actor);
            _hud.Banner("TIME IS RUNNING OUT!", v?.W?.Name ?? "", new Color(1f, 0.55f, 0.25f), Real(1.4f));
            _arena.Pop(1f);
            _audio.Roar(0.8f);
        }

        void TickIronManClock(double secondsLeft)
        {
            if (_cfg.Stipulation != MatchStipulation.IronMan || _skipRequested || _sim.InOvertime) return;
            int s = (int)secondsLeft;
            if (s == _lastTickSecond) return;
            _lastTickSecond = s;
            if (s > 0 && s <= Balance.IronManTickFromSeconds) _audio?.Tick();
        }

        /// <summary>The score the audience has SEEN (the sim is a tick ahead of the screen, so it is not read every frame).</summary>
        void ShowFallScore(int a, int b)
        {
            _shownFallsA = a; _shownFallsB = b;
            if (_sim != null && (_sim.FallsToWin > 1 || _cfg.Stipulation == MatchStipulation.IronMan)) _hud.SetFalls(a + " - " + b);
            else _hud.SetFalls("");
        }

        /// <summary>The score as of the sim's current tick (after a skip or a highlight seek).</summary>
        void SyncFallScore() => ShowFallScore(_sim.FallsWon(0), _sim.FallsWon(1));

        IEnumerator FallSequence(MatchEvent fall)
        {
            var winner = View(fall.Actor); var loser = View(fall.Target);
            if (winner == null || loser == null) { SyncFallScore(); yield break; }
            var cutOff = _pinSave;
            if (fall.Detail == "submission")
            {
                if (_pinSave != null) yield return PinSaveCutOffRun(_pinSave);
                yield return SubmissionScene(winner, loser, true);
            }
            else
            {
                yield return CoverSequence(winner, loser);
                _audio.Gasp();
                if (_pinSave != null) yield return PinSaveCutOffRun(_pinSave);
                SetShot(FightShot.Close);
                if (!_highlightMode) Music.DropOut(); // silent through the count, like any cover
                yield return RefereeCount(PinCountEnd.Three);
            }
            if (cutOff != null) // the match goes on: both intruders go back to their corners
                foreach (int slot in new[] { cutOff.Actor, (int)cutOff.Value })
                {
                    var p = View(slot);
                    if (p != null && p.Loc == RingLocation.InRing) StartCoroutine(PartnerBackToApron(p, 0.5f));
                }
            SayRest();
            SetShot(FightShot.Medium);
            _audio.RingBell();
            Music.SlamBack(); // the match goes on: back in on the bell
            _arena.Pop(1f);
            _audio.Pop(1f);
            SyncFallScore();
            string ordinal = _cfg.Stipulation == MatchStipulation.IronMan ? "FALL" : (int)fall.Value == 1 ? "FIRST FALL" : "SECOND FALL";
            _hud.Banner(ordinal + "!", TeamName(winner.Team) + "  |  " + _shownFallsA + " - " + _shownFallsB, UiKit.Gold, Real(Balance.FallHoldSeconds));
            loser.Core.SetPose(PoseNames.Down);
            winner.Anim.Rebase();
            winner.Core.Play(Db.Moves.Move("Taunt"));
            yield return WaitScaled(Balance.FallHoldSeconds);
        }

        /// <summary>Iron man: the clock runs out with one side ahead.</summary>
        IEnumerator TimeLimitSequence(MatchEvent end)
        {
            var winner = View(end.Actor); var loser = View(end.Target);
            SyncFallScore();
            _refCount?.Hide();
            _ref?.CallForBell();
            _audio.Horn();
            _audio.RingBell();
            _arena.Pop(1f);
            _audio.Pop(1f);
            if (winner == null) yield break;
            _hud.Banner("TIME!", TeamName(winner.Team) + " wins  " + _shownFallsA + " - " + _shownFallsB, UiKit.Gold, Real(Balance.PinHoldSeconds));
            _scripted = true;
            winner.Anim.Rebase();
            winner.Core.Play(Db.Moves.Move("Celebrate"));
            for (int i = 0; i < 4; i++)
                if (_views[i] != null && _views[i] != winner && _views[i].Team == winner.Team) _views[i].Core.Play(Db.Moves.Move("Celebrate"));
            loser?.Core.SetPose(PoseNames.Down);
            yield return WaitScaled(Balance.PinHoldSeconds);
            _scripted = false;
        }

        void OvertimeCall()
        {
            _hud.Banner("SUDDEN DEATH", "the next fall wins", new Color(1f, 0.45f, 0.3f), Real(1.6f));
            _audio.RingBell();
            _arena.Pop(1f);
            _audio.Pop(1f);
        }

        /// <summary>Between falls everyone gets up and walks back to where a fall starts, inside the pause for the bell.</summary>
        void ResetForFall()
        {
            for (int slot = 0; slot < 4; slot++)
            {
                var v = _views[slot];
                if (v == null) continue;
                if (slot != _legal[v.Team])
                {
                    if (v.Loc != RingLocation.Apron) StartCoroutine(PartnerBackToApron(v, 0f));
                    continue;
                }
                StartCoroutine(WalkToStart(v));
            }
        }

        IEnumerator WalkToStart(WrestlerView v)
        {
            if (v.Loc != RingLocation.InRing)
            {
                yield return SlideBackIn(new List<WrestlerView> { v });
                yield break;
            }
            int side = v.Team == 0 ? -1 : 1;
            float x = Sx(v.Anim), y = Sy(v.Anim), tx = PixelLayout.ScreenX(side * Spacing);
            string shown = v.Anim.ShownSprite;
            bool down = shown != null && shown.StartsWith(PoseNames.Down);
            int rise = down ? Balance.PixelSlideInGetUpFrames : 0;
            int walk = Mathf.Min(WalkFrames(x, tx, Balance.PixelTagWalkPxPerFrame), Mathf.RoundToInt(Balance.FallStartSeconds * Balance.AnimFramesPerSecond) - rise);
            var path = new PixelPath(x, y);
            if (down) path.Hold(rise, PoseNames.GetUp);
            path.To(tx, Balance.PixelFeetY, walk, PixelPath.Walk);
            v.Anim.Facing = tx >= x ? 1 : -1;
            StartPath(v, path, idlePose: true);
            yield return WaitPaths(v);
            v.Anim.Facing = -side;
        }

        IEnumerator FallStartSequence(MatchEvent start)
        {
            _ref?.Watch();
            _refCount?.Hide();
            _scripted = false;
            ReleaseAllLazy();
            if (_pixel) ReleaseGrapple();
            // A tag in this tick swaps its own side when it is played; otherwise take the sim's legal man.
            for (int team = 0; team < 2; team++)
                if (_tickEvents == null || !_tickEvents.Exists(e => (e.Type == MatchEventType.Tag) && e.Actor / 2 == team))
                    _legal[team] = _sim.LegalSlot(team);
            if (_pixel) ResetForFall(); else PlaceAll(spread: true);
            string title = _cfg.Stipulation == MatchStipulation.IronMan ? (_sim.InOvertime ? "SUDDEN DEATH" : "NEXT FALL")
                         : (int)start.Value >= 3 ? "DECIDING FALL" : "SECOND FALL";
            _hud.Banner(title, _shownFallsA + " - " + _shownFallsB, Color.white, Real(Balance.FallStartSeconds));
            _audio.RingBell();
            _arena.Pop(0.6f);
            yield return WaitScaled(Balance.FallStartSeconds);
        }
    }
}
