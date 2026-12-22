using System.Collections;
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

        /// <summary>The score the audience has SEEN (the sim is a tick ahead of the screen, so it is not read every frame).</summary>
        void ShowFallScore(int a, int b)
        {
            _shownFallsA = a; _shownFallsB = b;
            if (_sim != null && _sim.FallsToWin > 1) _hud.SetFalls(a + " - " + b);
            else _hud.SetFalls("");
        }

        /// <summary>The score as of the sim's current tick (after a skip or a highlight seek).</summary>
        void SyncFallScore() => ShowFallScore(_sim.FallsWon(0), _sim.FallsWon(1));

        IEnumerator FallSequence(MatchEvent fall)
        {
            var winner = View(fall.Actor); var loser = View(fall.Target);
            if (winner == null || loser == null) { SyncFallScore(); yield break; }
            if (fall.Detail == "submission")
            {
                yield return SubmissionScene(winner, loser, true);
            }
            else
            {
                yield return CoverSequence(winner, loser);
                _audio.Gasp();
                yield return RefereeCount(PinCountEnd.Three);
            }
            _audio.RingBell();
            _arena.Pop(1f);
            _audio.Pop(1f);
            SyncFallScore();
            string ordinal = (int)fall.Value == 1 ? "FIRST FALL" : "SECOND FALL";
            _hud.Banner(ordinal + "!", TeamName(winner.Team) + "  |  " + _shownFallsA + " - " + _shownFallsB, UiKit.Gold, Real(Balance.FallHoldSeconds));
            loser.Core.SetPose(PoseNames.Down);
            winner.Anim.Rebase();
            winner.Core.Play(Db.Moves.Move("Taunt"));
            yield return WaitScaled(Balance.FallHoldSeconds);
        }

        IEnumerator FallStartSequence(MatchEvent start)
        {
            _ref?.Watch();
            _refCount?.Hide();
            _legal[0] = _sim.LegalSlot(0); _legal[1] = _sim.LegalSlot(1);
            _scripted = false;
            ReleaseAllLazy();
            PlaceAll(spread: true);
            string title = (int)start.Value >= 3 ? "DECIDING FALL" : "SECOND FALL";
            _hud.Banner(title, _shownFallsA + " - " + _shownFallsB, Color.white, Real(Balance.FallStartSeconds));
            _audio.RingBell();
            _arena.Pop(0.6f);
            yield return WaitScaled(Balance.FallStartSeconds);
        }
    }
}
