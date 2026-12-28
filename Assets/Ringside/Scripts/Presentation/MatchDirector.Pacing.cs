using System;
using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Match pacing on screen (MatchPacing / Balance.Pacing.cs), the speed bar's player picks, and the
    /// wrestler's named signature move (SignatureMoves): its banner and the animation it plays.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>Fires when the player picks a speed on the speed bar or with keys 1/2/3 (the UI remembers it).</summary>
        public static event Action<float> SpeedPicked;

        /// <summary>Which ticks are on screen, and how long each of them gets.</summary>
        FightCut _cut;
        FightPacer _pacer;
        /// <summary>How long the tick on screen lasts in all (animation frames; 0 = not paced, a highlight).</summary>
        int _beatFrames;
        float _tickStart1x;
        /// <summary>What is left of this tick's time (animation frames).</summary>
        int FramesLeft() => _beatFrames - Mathf.RoundToInt((_watched1x - _tickStart1x) * (float)Balance.PlayRate1x * Balance.AnimFramesPerSecond);
        /// <summary>0..1: the two have backed off and circle between exchanges.</summary>
        float _breath;
        /// <summary>The match clock on screen (sim-clock seconds); -1 = take the sim's at once.</summary>
        double _shownClock;
        double _clockScale = Balance.PaceScaleTitle;
        /// <summary>Animation id of the named signature landing this tick (null when none).</summary>
        string _signatureAnim;
        int _signatureActor = -1;

        /// <summary>The play rate: the speed bar's pick times Balance.PlayRate1x. Every animation, hold and wait that follows the
        /// match speed multiplies its time by this, so 1x is a single factor slower while 2x and 3x keep their ratios.</summary>
        float PlayRate => _speed * (float)Balance.PlayRate1x;

        /// <summary>Speed bar / keyboard: set the speed and remember it.</summary>
        void PickSpeed(float speed)
        {
            SetSpeed(speed);
            try { SpeedPicked?.Invoke(_speed); } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Run the match ahead of the audience and cut it for the screen.</summary>
        void PrepareCut(List<RecordedIntervention> interventions)
        {
            _cut = FightCut.Build(_cfg, ticks => MatchPacing.ClockSeconds(ticks, _clockScale), sim =>
            {
                if (interventions != null) foreach (var iv in interventions) sim.ScheduleIntervention(iv.Tick, iv.Team, iv.Kind, iv.Arg);
            });
            _pacer = new FightPacer(_cut, MatchPacing.ClockSeconds(_cut.Ticks, _clockScale) * Balance.PlayRate1x);
            _shownClock = 0;
        }

        /// <summary>Wait out the rest of this tick's beat after its scripted sequences took <paramref name="spent1x"/> seconds (1x).
        /// A longer wait between exchanges is spent backing off and circling, then closing in for the next one.</summary>
        IEnumerator HoldBeat(List<MatchEvent> events, float spent1x)
        {
            float hold = (float)_pacer.HoldAfter(_sim.CurrentTick, spent1x);
            if (!_pixel || hold < Balance.BreathCloseSeconds * 2f || MatchPacing.IsMidLink(events)) { yield return WaitScaled(hold); yield break; }
            var main = FightCut.MainOf(events);
            float left = hold;
            if (main != null && main.Hit && main.To == RingPosition.Down) StartCoroutine(Business(View(main.Actor), View(main.Target), hold));
            _breath = 1f;
            float still = 0f;
            while (left > Balance.BreathCloseSeconds && !_skipRequested)
            {
                left -= Time.deltaTime * PlayRate;
                still = Standing() ? still + Time.deltaTime * PlayRate : 0f;
                if (still > Balance.StandMaxSeconds)
                {
                    // both are up and ready: no staring, on with it. The time goes to the rest of the match.
                    _pacer.GiveBack(left - Balance.BreathCloseSeconds);
                    left = Balance.BreathCloseSeconds;
                }
                yield return null;
            }
            _breath = 0f;
            yield return WaitScaled(left);
        }

        /// <summary>The two legal men are both on their feet with nothing left to play.</summary>
        bool Standing()
        {
            var a = View(_legal[0]); var b = View(_legal[1]);
            return a != null && b != null && !a.Core.IsPlaying && !b.Core.IsPlaying && a.Path == null && b.Path == null;
        }

        /// <summary>
        /// He has put the other man down and has time: he works the crowd over him (a big move), or stands over him getting
        /// his breath back. Which one depends on the move and the man; the next link simply takes over.
        /// </summary>
        IEnumerator Business(WrestlerView atk, WrestlerView def, float hold)
        {
            if (atk == null || def == null) yield break;
            float t = 0f;
            while ((atk.Core.IsPlaying || atk.Path != null || _lock != null) && t < hold && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            if (_skipRequested || _scripted || _sim == null || hold - t < Balance.BusinessMinSeconds || atk.Loc != RingLocation.InRing) yield break;
            if (atk.Anim.Hurts != BodyPart.None) yield break; // no showing off: he holds what hurts
            int pick = (_sim.CurrentTick * 7 + atk.Slot * 3) % 4;
            var arch = atk.W != null ? atk.W.Archetype : Archetype.Showman;
            string name = arch == Archetype.Showman ? (pick < 2 ? "Crowd Taunt" : "Taunt")
                        : arch == Archetype.Powerhouse ? (pick < 2 ? "Flex" : "Point")
                        : arch == Archetype.HighFlyer ? (pick < 2 ? "Crowd Taunt" : null)
                        : pick == 0 ? "Point" : null; // a technician mostly just keeps his eyes on him
            var seq = name != null ? Db.Moves.Move(name) : null;
            if (seq != null) atk.Core.Play(seq);
        }

        /// <summary>
        /// Calling for the signature or the finisher: he signals to the crowd while the other man sways on his feet, and the
        /// camera comes in. Only from a standing start; a move out of a rope run or a counter comes out of nowhere instead.
        /// </summary>
        IEnumerator SignalMove(MatchEvent main, bool finisher)
        {
            bool signature = !finisher && main.Hit && _signatureAnim != null && main.Actor == _signatureActor;
            var atk = View(main.Actor); var def = View(main.Target);
            if ((!finisher && !signature) || atk == null || def == null || atk.Loc != RingLocation.InRing || def.Loc != RingLocation.InRing) yield break;
            SetShot(finisher ? FightShot.Close : FightShot.Medium);
            if (SeqContinuing(main) || _lock != null || atk.Path != null || def.Path != null) yield break;
            if (atk.Core.IsPlaying) yield return WaitUntilIdle(atk.Core, 0.6f);
            Begin(atk, def);
            atk.Core.Play(Db.Moves.Move(finisher ? "Crowd Taunt" : "Point"));
            float seconds = finisher ? Balance.SignalFinisherSeconds : Balance.SignalSeconds;
            if (!def.Core.IsPlaying)
            {
                var sway = new MoveSequence { Name = "sway" };
                for (int f = 0, i = 0; f < seconds * Balance.AnimFramesPerSecond; f += 9, i++) sway.Add(i % 2 == 0 ? PoseNames.Stagger : PoseNames.StaggerB, 9, EaseType.Snap);
                def.Core.Play(sway);
            }
            yield return WaitScaled(seconds);
        }

        /// <summary>The move is held a moment before it lands, so the eye is ready for it. Staged moves (a whip, a dive, the corner) are timed to their path and stay as they are.</summary>
        MoveSequence WindUp(MoveSequence seq, MoveDef move, MatchEvent main)
        {
            if (seq == null || !seq.HasHit || move == null || move.Kind == MoveKind.Chain || move.Kind == MoveKind.RestHold || move.Kind == MoveKind.Taunt || _highlightMode) return seq;
            if (ExtraMoves.SetupFor(seq.Name) != MoveSetup.None || seq.Name.StartsWith("Corner") || main.From == RingPosition.RopeRun) return seq;
            int at = -1;
            for (int i = 0; i < seq.Keys.Count && !seq.Keys[i].IsHit; i++) if (seq.Keys[i].PoseName != PoseNames.Ready) { at = i; break; }
            return at < 0 ? seq : seq.Longer(at, move.IsBig ? Balance.WindUpFramesHeavy : Balance.WindUpFrames);
        }

        /// <summary>A hold stays on, both of them straining, for as long as the beat lasts. Unchanged when the tick goes on into something else.</summary>
        MoveSequence HoldOn(MoveSequence seq)
        {
            if (seq == null || _beatFrames <= 0 || TickBreaksAway()) return seq;
            return ExtraMoves.KeptOn(seq, Mathf.Min(_cut != null && _cut.Clinic ? Balance.HoldKeepClinicFrames : Balance.HoldKeepFrames, _beatFrames - Balance.HoldLeadFrames - seq.TotalFrames));
        }

        /// <summary>
        /// He sells it for as long as the beat lasts: longer flat on the mat, then up in stages (sitting, one knee, his feet)
        /// just before the next exchange. Unchanged when the tick goes on into a cover or a tag, or the next link starts at once.
        /// </summary>
        MoveSequence SellOut(MoveSequence sell, MoveSequence seq, MatchEvent main, int hitStop)
        {
            if (sell == null || _beatFrames <= 0 || TickBreaksAway()) return sell;
            int extra = Mathf.Min(Balance.SellStretchMaxFrames, _beatFrames - Balance.SellLeadFrames - seq.HitFrame - hitStop - sell.TotalFrames);
            if (main.Exchange > 0 && !main.EndsExchange) extra = Mathf.Max(extra, main.To == RingPosition.Down ? 45 : 0); // he is down for the next link
            return extra <= 4 ? sell : GroundSell.Longer(sell, extra);
        }

        /// <summary>The clock runs smoothly toward the sim's, which jumps over what was resolved off screen. Iron man counts down to its limit.</summary>
        void UpdateClock()
        {
            double now = MatchPacing.ClockSeconds(_sim.CurrentTick, _clockScale);
            if (_shownClock < 0 || _highlightMode || !_running) _shownClock = now;
            else if (_shownClock < now)
            {
                double step = Time.deltaTime * _speed, gap = now - _shownClock;
                _shownClock = System.Math.Min(now, _shownClock + step * System.Math.Max(1.0, System.Math.Min(Balance.ClockCatchUp, gap / 4.0)));
            }
            if (_cfg.Stipulation != MatchStipulation.IronMan) { _hud.SetClock(_shownClock); return; }
            double left = System.Math.Max(0, now + MatchPacing.ClockSeconds(_sim.TicksRemaining, _clockScale) - _shownClock);
            _hud.SetClock(left);
            TickIronManClock(left);
        }

        /// <summary>Signature event: banner with the wrestler's own move name, and remember which animation it plays.</summary>
        void ShowSignature(MatchEvent e)
        {
            var w = View(e.Actor)?.W;
            string name = !string.IsNullOrEmpty(e.Detail) ? e.Detail : SignatureMoves.NameFor(w);
            _signatureActor = e.Actor;
            _signatureName = name;
            _signatureAnim = SignatureMoves.AnimFor(name, w != null ? w.Archetype : Archetype.Powerhouse);
            _hud.HideCaption(); // the last move's label goes: this is the picture now
            _hud.Banner(name.ToUpperInvariant() + "!", "SIGNATURE  ·  " + (w?.Name ?? _commentator.Context.NameOf(e.Actor)), new Color(1f, 0.6f, 0.2f), Real(1.1f));
        }

        /// <summary>The sequence the main move plays: the named signature's animation when it is the signature, else the move's own.</summary>
        string SequenceFor(MatchEvent main)
        {
            if (main.Hit && _signatureAnim != null && main.Actor == _signatureActor) return _signatureAnim;
            return main.MoveName;
        }
    }
}
