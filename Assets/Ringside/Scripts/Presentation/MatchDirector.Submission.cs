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
    /// The hold goes on once and stays on, longest in a main event, where the man in it nearly makes the ropes: the referee gets down and asks, the man in the hold strains and claws toward
    /// the ropes (a one-pixel pained shake, the pair crawling toward the rope), the attacker cranks harder in pulses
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

        /// <summary>The hold the winner applies: the one his finisher is named after, else his style's.</summary>
        MoveSequence SubmissionHoldFor(WrestlerView winner)
        {
            string finish = FinishName(winner), name = ExtraMoves.HoldNamed(finish) ?? MoveVariants.FinisherAnim(finish);
            var hold = name != null ? Db.Moves.Move(name) : null;
            if (hold != null && hold.Sell == ExtraMoves.SellHold) return hold;
            switch (winner.W != null ? winner.W.Archetype : Archetype.Showman)
            {
                case Archetype.Technician: return Db.Moves.Move("Crossface");
                case Archetype.Powerhouse: return Db.Moves.Move("Boston Crab");
                case Archetype.HighFlyer: return Db.Moves.Move("Armbar");
                default: return Db.Moves.Move("Sharpshooter");
            }
        }

        /// <summary>
        /// The held submission: <paramref name="tap"/> true ends in the tap (the caller goes on to the bell), false in a rope break.
        /// Time is in play-rate units (WaitScaled), so 2x and 3x run it faster and 1x at the slower play rate.
        /// </summary>
        IEnumerator SubmissionScene(WrestlerView winner, WrestlerView loser, bool tap)
        {
            _scripted = true;
            SetShot(FightShot.Medium); // and Close as the end nears
            string a = winner.W?.Name ?? "He", t = loser.W?.Name ?? "He";
            bool fresh = _intoHold, big = BigMatch; // fresh: the takedown into the hold is still to come (it is the finisher itself)
            _intoHold = false;
            if (fresh) { Begin(winner, loser); loser.Core.BlendTo(PoseNames.Down, 8); }
            else
            {
                if (_pixel && _ref != null) { _refAutoCheck = false; _ref.CheckHold(Sx(loser.Anim), Sy(loser.Anim), HoldHeadSide(loser.Anim)); }
                loser.Core.BlendTo(PoseNames.Down, 8);
                yield return WaitScaled(Balance.SubmissionLeadSeconds);
                if (_skipRequested) yield break;
                loser.Core.BlendTo(PoseNames.Down, 8);
            }

            float seconds = tap ? (big ? Balance.SubmissionHoldMainEventSeconds : Balance.SubmissionHoldSeconds) : big ? Balance.SubmissionRopeBreakMainEventSeconds : Balance.SubmissionRopeBreakSeconds;
            if (fresh) seconds += Balance.SubmissionLeadSeconds;
            bool nearEscape = tap && big && _pixel;
            int frames = Mathf.RoundToInt(seconds * Balance.AnimFramesPerSecond), lead = 0;
            var hold = SubmissionHoldFor(winner);
            List<int> cranks = null;
            if (_pixel)
            {
                // the set-up before the hold bites comes out of the hold's time, so the tap beat still lands inside the scene
                lead = hold.HitFrame;
                int struggle = Mathf.Max(1, frames - lead);
                cranks = ExtraMoves.StruggleCranks(struggle);
                for (int i = 0; i < cranks.Count; i++) cranks[i] += lead;
                winner.Core.Play(ExtraMoves.StruggleHold(hold, struggle, release: !tap, nearEscape: nearEscape));
                LockGrapple(new ImpactInfo { Atk = winner, Def = loser, Landed = true, SellName = SellNames.None });
                if (_lock != null && !fresh) _lock.KeepUntilFrame = lead;
            }
            else
                winner.Core.Play(new MoveSequence { Name = "hold" }.Add(PoseNames.GrappleStart, 8, EaseType.EaseOut).Add(PoseNames.GrappleHold, frames + 12));

            bool bitten = false, said1 = false, said2 = false, said3 = false, ropes = false, dragged = false;
            float time = 0f, homeX = winner.Anim.HomeX, crawled = 0f, toRope = 0f, ropesAt = 0f; int lastCrank = -1, dir = 1;
            while (time < seconds && !_skipRequested)
            {
                float dt = Time.deltaTime * PlayRate;
                time += dt;
                float frame = time * Balance.AnimFramesPerSecond;
                float p = Mathf.Clamp01((frame - lead) / Mathf.Max(1f, frames - lead));
                if (!bitten && frame >= lead && (!_pixel || (_lock != null && _lock.Engaged)))
                {
                    bitten = true;
                    if (fresh)
                    {
                        SayAtImpact();
                        _audio.Impact(true); _arena.Pop(1f); _cam.PunchZoom(Balance.PunchZoomLight);
                        if (_pixel && _ref != null) { _refAutoCheck = false; _ref.CheckHold(Sx(loser.Anim), Sy(loser.Anim), HoldHeadSide(loser.Anim)); }
                    }
                    else _hud.AddCommentary(a + " cranks it on! " + t + " is in trouble.", UiKit.Gold);
                    homeX = winner.Anim.HomeX;
                    if (_pixel) toRope = PxToRope(loser, out dir);
                }
                // the meter: the man in the hold wears down; it falls back when the ropes are close
                float tension = nearEscape ? NearEscapeTension(p) : tap ? p : p < 0.8f ? p * 1.05f : Mathf.Lerp(0.84f, 0.3f, (p - 0.8f) / 0.2f);
                float pulse = 0f;
                if (cranks != null)
                    for (int i = cranks.Count - 1; i >= 0; i--)
                        if (cranks[i] <= frame)
                        {
                            pulse = Mathf.Clamp01(1f - (frame - cranks[i]) / 18f);
                            if (i != lastCrank) { lastCrank = i; if (!ropes || dragged) OnSubmissionCrank(i, p); }
                            break;
                        }
                bool atRopes = nearEscape && p >= Balance.SubmissionRopesAt && p < Balance.SubmissionDraggedFrom;
                string line = p < 0.2f ? "Locked in tight" : atRopes ? "Inches from the ropes!" : p < 0.5f ? t + " fights for the ropes"
                    : nearEscape && p < Balance.SubmissionDraggedBy ? "Dragged back!" : p < 0.78f ? "The referee asks: do you quit?" : tap ? t + " is fading..." : "A hand on the rope!";
                if (bitten || p > 0.1f)
                {
                    // once the hold is on, the move banner and label go: the cue tells the story from here
                    if (!_hud.Submission.Visible) { _hud.HideBanner(); _hud.HideCaption(); }
                    _hud.Submission.Set(tension, pulse, line);
                }
                if (_lock != null) _lock.Strain = Mathf.Clamp01(0.4f + tension * 0.6f);
                if (_pixel && bitten)
                {
                    // he drags the pair toward the rope between the cranks: all the way for a rope break, all but the last inches
                    // for a near-escape (then he is hauled back), a little way in a routine finish
                    if (p < Balance.SubmissionDraggedFrom) ropesAt = crawled;
                    float goal, from = Balance.SubmissionReachFrom, until, duty = Balance.SubmissionCrawlDuty;
                    if (!tap) { goal = toRope; until = 0.86f; }
                    else if (!nearEscape) { goal = p < 0.8f ? Mathf.Min(toRope, Balance.SubmissionCrawlPx) : 0f; until = p < 0.8f ? 0.7f : 1f; }
                    else if (p < Balance.SubmissionDraggedFrom) { goal = Mathf.Max(0f, toRope - Balance.SubmissionShortPx); until = Balance.SubmissionRopesAt; }
                    else { goal = Mathf.Min(toRope * 0.35f, ropesAt - Balance.SubmissionDragPx); until = Balance.SubmissionDraggedBy; duty = 1f; }
                    goal = Mathf.Min(goal, (RingHalf - dir * homeX) * Balance.PixelPPU); // no further than he can be seen to go, or the drag back starts late
                    if (p >= from && (duty >= 1f || pulse < 0.3f || p > until))
                    {
                        float left = Mathf.Max(0.02f, until - p) * (seconds - lead / (float)Balance.AnimFramesPerSecond) * duty;
                        crawled = Mathf.MoveTowards(crawled, goal, Mathf.Max(8f, Mathf.Abs(goal - crawled) / left) * dt);
                    }
                    winner.Anim.HomeX = Mathf.Clamp(homeX + dir * crawled / Balance.PixelPPU, -RingHalf, RingHalf);
                }
                if (!said1 && p >= 0.24f) { said1 = true; _hud.AddCommentary(t + " claws toward the ropes!", Color.white); }
                if (!said2 && p >= (nearEscape ? 0.38f : 0.52f)) { said2 = true; SetShot(FightShot.Close); _hud.AddCommentary("The referee gets down by " + t + ": \"Do you quit?\"", UiKit.Gold); }
                if (atRopes && !ropes)
                {
                    ropes = true;
                    _hud.AddCommentary(t + " is inches from the bottom rope!", UiKit.Gold);
                    _audio.Gasp(); _arena.Pop(1f); _audio.Pop(0.8f);
                }
                if (nearEscape && !dragged && p >= Balance.SubmissionDraggedFrom)
                {
                    dragged = true;
                    _hud.AddCommentary("No! " + a + " drags " + t + " back to the middle!", Color.white);
                    _audio.Impact(true); _arena.SettleCrowd();
                }
                if (!said3 && p >= 0.8f) { said3 = true; _hud.AddCommentary(tap ? t + " is out of fight..." : t + " stretches for the bottom rope...", Color.white); }
                yield return null;
            }
            _hud.Submission.Hide();
            if (_lock != null) _lock.Strain = 0f;
            if (_skipRequested) yield break;

            if (tap)
            {
                _hud.Banner("TAPPED OUT!", t + " submits", new Color(1f, 0.45f, 0.3f), Real(1.2f));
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

        /// <summary>How far (px) the man in the hold has to crawl before his hand is on the side rope he is reaching for, and which way that is.</summary>
        float PxToRope(WrestlerView held, out int dir)
        {
            dir = HoldHeadSide(held.Anim);
            float rope = Balance.PixelRingCenterX + dir * PixelLayout.MatHalfAt(Sy(held.Anim));
            return Mathf.Clamp((rope - Sx(held.Anim)) * dir - Balance.SubmissionHandPx, 0f, Balance.SubmissionEscapeCrawlPx);
        }

        /// <summary>The meter of a hold he nearly gets out of: up, down as the ropes come closer, then all the way.</summary>
        static float NearEscapeTension(float p)
        {
            if (p < 0.3f) return p * 1.6f;
            if (p < Balance.SubmissionDraggedFrom) return Mathf.Lerp(0.48f, 0.22f, (p - 0.3f) / (Balance.SubmissionDraggedFrom - 0.3f));
            return Mathf.Lerp(0.22f, 1f, (p - Balance.SubmissionDraggedFrom) / (1f - Balance.SubmissionDraggedFrom));
        }

        /// <summary>The finisher of this tick is a hold on screen too (a hold with no animation of its own counts: it uses the nearest one).</summary>
        bool FinishIsHold(MatchEvent main)
        {
            if (!_pixel) return false;
            string finish = FinishName(View(main.Actor)), anim = MoveVariants.FinisherAnim(finish);
            return anim == null || ExtraMoves.HoldNamed(finish) != null || Db.Moves.Move(anim)?.Sell == ExtraMoves.SellHold;
        }

        bool _intoHold;

        /// <summary>One crank of the hold: a grunt, now and then the crowd winces. No camera shake: the pain is in the pose.</summary>
        void OnSubmissionCrank(int index, float progress)
        {
            _audio.Impact(false);
            if (index % 3 == 2) { _audio.Pop(0.3f + 0.4f * progress); _arena.Pop(0.3f + 0.4f * progress); }
        }
    }
}
