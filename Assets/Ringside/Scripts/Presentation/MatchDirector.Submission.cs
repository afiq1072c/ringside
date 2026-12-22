using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// A submission on screen (afiq, 21 Dec: "submission should last longer for you to feel the struggle and pain of the submission").
    /// The hold stays on for about 2.5x what it used to: the referee gets down and asks, the man in the hold strains and claws toward
    /// the ropes (a one-pixel pained shake, the pair creeping toward the rope), the attacker cranks harder in pulses
    /// (ExtraMoves.StruggleHold), a "SUBMISSION" cue with a struggle meter and the commentary build the tension, and the outcome gets its
    /// own beat: the tap with the referee's call, or the rope break with relief. Presentation only: the sim already decided.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>The finish he goes for this tick: his own, or the hold a technician picks for the body part he has worked on.</summary>
        string FinishName(WrestlerView v)
        {
            if (_tickEvents != null && v != null)
                foreach (var e in _tickEvents)
                    if (e.Type == MatchEventType.Move && e.MoveName == MoveCatalog.FinisherMoveId && e.Actor == v.Slot && !string.IsNullOrEmpty(e.Detail)) return e.Detail;
            return v?.W?.FinisherName ?? "Finisher";
        }

        /// <summary>The hold the winner applies: his finisher's own, else his style's.</summary>
        MoveSequence SubmissionHoldFor(WrestlerView winner)
        {
            string name = MoveVariants.FinisherAnim(FinishName(winner));
            var hold = name != null ? Db.Moves.Move(name) : null;
            if (hold == null || hold.Sell != ExtraMoves.SellHold)
            {
                // A leg lock with no animation of its own uses the leg hold, not the style's neck hold.
                if (FinishName(winner).IndexOf("Ankle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return Db.Moves.Move("Sharpshooter");
                switch (winner.W != null ? winner.W.Archetype : Archetype.Showman)
                {
                    case Archetype.Technician: name = "Crossface"; break;
                    case Archetype.Powerhouse: name = "Boston Crab"; break;
                    case Archetype.HighFlyer: name = "Armbar"; break;
                    default: name = "Sharpshooter"; break;
                }
                hold = Db.Moves.Move(name);
            }
            return hold;
        }

        /// <summary>
        /// The held submission: <paramref name="tap"/> true ends in the tap (the caller goes on to the bell), false in a rope break.
        /// Time is in play-rate units (WaitScaled), so 2x and 3x run it faster and 1x at the slower play rate.
        /// </summary>
        IEnumerator SubmissionScene(WrestlerView winner, WrestlerView loser, bool tap)
        {
            _scripted = true;
            SetShot(FightShot.Medium);
            string a = winner.W?.Name ?? "He", t = loser.W?.Name ?? "He";
            if (_pixel && _ref != null) { _refAutoCheck = false; _ref.CheckHold(Sx(loser.Anim), Sy(loser.Anim), loser.Anim.Facing); }
            yield return WaitScaled(Balance.SubmissionLeadSeconds);
            if (_skipRequested) yield break;
            loser.Core.BlendTo(PoseNames.Down, 8);

            float seconds = tap ? Balance.SubmissionHoldSeconds : Balance.SubmissionRopeBreakSeconds;
            int frames = Mathf.RoundToInt(seconds * Balance.AnimFramesPerSecond);
            var hold = SubmissionHoldFor(winner);
            List<int> cranks = null;
            float baseX = winner.Anim.HomeX;
            int dir = baseX >= 0f ? 1 : -1; // the nearest rope
            float crawl = Balance.SubmissionCrawlPx / (float)Balance.PixelPPU;
            if (_pixel)
            {
                // the set-up before the hold bites comes out of the hold's time, so the tap beat still lands inside the scene
                int lead = hold.HitFrame;
                int struggle = Mathf.Max(1, frames - lead);
                cranks = ExtraMoves.StruggleCranks(struggle);
                for (int i = 0; i < cranks.Count; i++) cranks[i] += lead;
                winner.Core.Play(ExtraMoves.StruggleHold(hold, struggle, release: !tap));
                LockGrapple(new ImpactInfo { Atk = winner, Def = loser, Landed = true, SellName = SellNames.None });
                if (_lock != null) _lock.KeepUntilFrame = lead;
            }
            else
                winner.Core.Play(new MoveSequence { Name = "hold" }.Add(PoseNames.GrappleStart, 8, EaseType.EaseOut).Add(PoseNames.GrappleHold, frames + 12));

            _hud.AddCommentary(a + " cranks it on! " + t + " is in trouble.", UiKit.Gold);
            bool said1 = false, said2 = false, said3 = false;
            float time = 0f; int lastCrank = -1;
            while (time < seconds && !_skipRequested)
            {
                time += Time.deltaTime * PlayRate;
                float p = Mathf.Clamp01(time / seconds);
                float frame = time * Balance.AnimFramesPerSecond;
                // the meter: the man in the hold wears down; on a rope break it falls back when his hand finds the rope
                float tension = tap ? p : p < 0.8f ? p * 1.05f : Mathf.Lerp(0.84f, 0.3f, (p - 0.8f) / 0.2f);
                float pulse = 0f;
                if (cranks != null)
                    for (int i = cranks.Count - 1; i >= 0; i--)
                        if (cranks[i] <= frame)
                        {
                            pulse = Mathf.Clamp01(1f - (frame - cranks[i]) / 18f);
                            if (i != lastCrank) { lastCrank = i; OnSubmissionCrank(i, p); }
                            break;
                        }
                string line = p < 0.25f ? "Locked in tight" : p < 0.5f ? t + " fights for the ropes" : p < 0.78f ? "The referee asks: do you quit?" : tap ? t + " is fading..." : "A hand on the rope!";
                _hud.Submission.Set(tension, pulse, line);
                if (_lock != null) _lock.Strain = Mathf.Clamp01(0.4f + tension * 0.6f);
                if (_pixel)
                {
                    // the pair creeps toward the rope in the victim's strain, and is hauled back on each crank; a tap is dragged back to the middle
                    float reach = Mathf.Clamp01(p * 1.4f) * (0.78f + 0.22f * (1f - pulse));
                    if (tap && p > 0.8f) reach *= Mathf.Lerp(1f, 0.35f, (p - 0.8f) / 0.2f);
                    if (!tap && p > 0.85f) reach = 1f;
                    winner.Anim.HomeX = Mathf.Clamp(baseX + dir * crawl * reach, -RingHalf, RingHalf);
                }
                if (!said1 && p >= 0.28f) { said1 = true; _hud.AddCommentary(t + " claws toward the ropes!", Color.white); }
                if (!said2 && p >= 0.52f) { said2 = true; SetShot(FightShot.Close); _hud.AddCommentary("The referee gets down by " + t + ": \"Do you quit?\"", UiKit.Gold); }
                if (!said3 && p >= 0.78f) { said3 = true; _hud.AddCommentary(tap ? t + " is out of fight..." : t + " stretches for the bottom rope...", Color.white); }
                yield return null;
            }
            _hud.Submission.Hide();
            if (_lock != null) _lock.Strain = 0f;
            if (_skipRequested) yield break;

            if (tap)
            {
                _hud.Banner("HE TAPS!", t + " submits", new Color(1f, 0.45f, 0.3f), Real(1.2f));
                SayRest();
                _audio.Impact(true);
                _audio.Pop(1f);
                yield return WaitScaled(Balance.SubmissionTapBeatSeconds);
                yield break;
            }

            // Rope break: the referee calls it, the attacker lets go, relief.
            yield return WaitUntilIdle(winner.Core, 0.6f);
            SetShot(FightShot.Medium);
            _hud.Banner("ROPE BREAK!", t + " reaches the ropes", new Color(0.45f, 0.85f, 0.5f), Real(1.2f));
            _hud.AddCommentary("ROPE BREAK! " + a + " has to let go.", UiKit.Gold);
            _audio.Gasp();
            _arena.Pop(1f);
            _audio.Pop(1f);
            if (_ref != null && _ref.Mode == RefMode.Check) _ref.SignalKickout();
            winner.Anim.Rebase(); loser.Anim.Rebase();
            winner.Core.Play(Db.Moves.Sell(SellNames.Light));
            winner.Anim.Knockback(-winner.Anim.Facing * Balance.KnockbackMedium * KnockScale);
            loser.Core.Play(new MoveSequence { Name = "relief" }.Add(PoseNames.Down, 36, EaseType.EaseOut).Add(PoseNames.GetUp, 14, EaseType.EaseOut).Add(PoseNames.Idle, 12, EaseType.EaseInOut));
            _scripted = false;
            yield return WaitScaled(Balance.SubmissionReliefSeconds);
        }

        /// <summary>One crank of the hold: a grunt, now and then the crowd winces. No camera shake: the pain is in the pose.</summary>
        void OnSubmissionCrank(int index, float progress)
        {
            _audio.Impact(false);
            if (index % 3 == 2) { _audio.Pop(0.3f + 0.4f * progress); _arena.Pop(0.3f + 0.4f * progress); }
        }
    }
}
