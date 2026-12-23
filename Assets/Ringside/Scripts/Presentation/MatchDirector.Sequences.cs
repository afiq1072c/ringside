using System.Collections;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Sequential wrestling on screen (docs/sequential_wrestling_research.md): the links of an exchange flow into each
    /// other. A countered link is cut off before its hit frame (a short hit-stop sells the interrupt) and the counter
    /// plays straight out of it; a man sent into the ropes runs on, rebounds and comes back into the next link (the
    /// rope-run hub); links after the first skip the lock-up circling. Every wait is in match time with a timeout.
    /// </summary>
    public sealed partial class MatchDirector
    {
        /// <summary>A link after the first of its exchange: the pair are already engaged (no approach, no circling).</summary>
        static bool SeqContinuing(MatchEvent main) => main != null && main.Exchange > 0 && main.Link > 0;

        /// <summary>The first attempted move of the tick (depth 0).</summary>
        static MatchEvent SeqFirstMove(List<MatchEvent> events)
        {
            foreach (var e in events) if (e.Type == MatchEventType.Move && e.Depth == 0) return e;
            return null;
        }

        /// <summary>The named counters of this tick, in order (finisher blocks excluded: the finisher path shows those).</summary>
        static List<MatchEvent> SeqCounters(List<MatchEvent> events)
        {
            var list = new List<MatchEvent>();
            foreach (var e in events)
                if (e.Type == MatchEventType.Move && e.Depth > 0 && e.CounterOf != MoveCatalog.FinisherMoveId) list.Add(e);
            return list;
        }

        /// <summary>True when this tick is shown by <see cref="PresentSequenceMove"/> (pixel mode, a named counter or a rope-run link).</summary>
        bool SeqHandles(List<MatchEvent> events, MatchEvent main)
        {
            if (!_pixel || main == null || main.MoveName == MoveCatalog.FinisherMoveId) return false;
            var first = SeqFirstMove(events);
            if (first == null) return false;
            return SeqCounters(events).Count > 0 || first.From == RingPosition.RopeRun || first.From == RingPosition.Corner || IsCornerSend(main);
        }

        /// <summary>The corner whip link: the victim is sent into the nearest corner (staged by <see cref="CornerSendLink"/>).</summary>
        static bool IsCornerSend(MatchEvent main) => main != null && main.Exchange > 0 && main.MoveName == MoveCatalog.CornerWhip.Name;

        /// <summary>
        /// The tick's link(s): the runner comes back off the ropes, then each attempt that gets countered is cut off
        /// before it lands, and the move that finally lands (the tick's Interaction) plays as a normal exchange.
        /// </summary>
        IEnumerator PresentSequenceMove(List<MatchEvent> events, MatchEvent main)
        {
            var first = SeqFirstMove(events);
            var counters = SeqCounters(events);
            string mainSeq = PickSequence(main);
            bool superplex = counters.Count == 0 && ExtraMoves.SetupFor(mainSeq) == MoveSetup.Superplex;
            if (first != null && first.From == RingPosition.RopeRun) yield return RopeRunIn(first);
            if (first != null && first.From == RingPosition.Corner && !superplex) yield return CornerApproach(first, PickSequence(first));
            if (counters.Count > 0)
            {
                // The attempt and every counter but the last are interrupted; the last one is `main`.
                yield return Interrupted(first);
                for (int i = 0; i < counters.Count - 1; i++) yield return Interrupted(counters[i]);
            }
            if (_skipRequested) yield break;
            if (IsCornerSend(main)) { yield return CornerSendLink(main); yield break; }
            if (superplex) { yield return PresentMove(main, null); yield break; } // the climb and the lift are its own staging
            StartExchange(main, null, mainSeq); // no set-up: the pair are already where the link needs them
            if (first != null && first.From == RingPosition.Corner) CornerAfter(main, mainSeq);
        }

        /// <summary>The man sent into the ropes by the last link runs on, rebounds and comes back into this one.</summary>
        IEnumerator RopeRunIn(MatchEvent m)
        {
            var atk = View(m.Actor); var runner = View(m.Target);
            if (atk == null || runner == null || atk.Loc != RingLocation.InRing || runner.Loc != RingLocation.InRing || atk.Path != null || runner.Path != null) yield break;
            var seq = Db.Moves.Move(m.MoveName);
            if (seq == null) yield break;
            float ax = Sx(atk.Anim), dx = Sx(runner.Anim);
            int dir = dx >= ax ? 1 : -1;
            var plan = MoveChoreo.RopeRunIn(seq, ax, Sy(atk.Anim), dx, dir);
            _scripted = true;
            StartPath(atk, plan.AtkSetup, idlePose: true);
            StartPath(runner, plan.DefSetup, idlePose: false);
            var path = runner.Path;
            float guard = 0f;
            while (path != null && runner.Path == path && runner.PathFrame < plan.ExchangeAt && guard < Balance.SeqWaitTimeout && !_skipRequested)
            {
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            _scripted = false;
            atk.Anim.Facing = plan.Facing;
        }

        /// <summary>An attempt that gets countered: it plays up to just before its hit frame, then a short hit-stop.</summary>
        IEnumerator Interrupted(MatchEvent m)
        {
            if (m == null) yield break;
            var atk = View(m.Actor); var def = View(m.Target);
            if (atk == null || def == null) yield break;
            var seq = Db.Moves.Move(m.MoveName);
            if (seq == null) yield break;
            Begin(atk, def);
            _stage.PlayExchange(atk.Core, def.Core, seq, null, false, 0); // no Tag: the impact handler ignores it
            int cut = Mathf.Max(1, seq.HitFrame - Balance.SeqInterruptLeadFrames);
            float guard = 0f;
            while (atk.Core.Current == seq && atk.Core.SequenceFrame < cut && guard < Balance.SeqWaitTimeout && !_skipRequested)
            {
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            if (_skipRequested || _stage == null) yield break;
            _stage.TriggerHitStop(Balance.SeqCounterHitStopFrames);
            _cam.PunchZoom(Balance.PunchZoomLight * Juice());
            _audio.Impact(false);
            // Wait out the hit-stop (frames only advance after it), then the counter takes over from this pose.
            guard = 0f;
            while (_stage.HitStopLeft > 0 && guard < 1f && !_skipRequested)
            {
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            atk.Core.Stop();
        }

        // ------------------------------------------------------------------ held holds

        /// <summary>
        /// A hold that is not the end of its exchange (a headlock into a whip, a wristlock into an arm wringer) stays on until the next
        /// link takes over, its struggle frames looping: no "release and reset" between links.
        /// </summary>
        MoveSequence SeqSustain(MatchEvent main, MoveSequence seq)
        {
            if (!_pixel || main == null || seq == null || !main.Hit || main.Exchange <= 0 || main.EndsExchange) return seq;
            switch (main.To)
            {
                case RingPosition.Tied: case RingPosition.Headlock: case RingPosition.Wristlock: case RingPosition.Behind: break;
                default: return seq;
            }
            return ExtraMoves.IsHoldLink(seq.Name) ? ExtraMoves.HoldLoop(seq, Balance.SeqHoldLoopFrames) : seq;
        }

        // ------------------------------------------------------------------ lazy paths

        /// <summary>Paths that only pin or walk a man after a link (the corner hold, the stagger out): the next link drops them.</summary>
        readonly List<PixelPath> _lazyPaths = new List<PixelPath>();
        /// <summary>Events of the tick being presented (the finisher's answer and the corner follow-up read them).</summary>
        List<MatchEvent> _tickEvents;

        void StartLazyPath(WrestlerView v, PixelPath path)
        {
            if (v == null || path == null) return;
            StartPathLater(v, path);
            _lazyPaths.Add(path);
        }

        /// <summary>Drop a lazy path where its body stands now (the next link, a cover and a new exchange start from there).</summary>
        void ReleaseLazy(WrestlerView v)
        {
            if (v?.Path == null || !_lazyPaths.Remove(v.Path)) return;
            var s = v.Path.Sample(v.PathFrame);
            var a = v.Anim;
            if (s.Active && !s.Done) { a.HomeX = PixelLayout.WorldX(s.X); a.BaseY = PixelLayout.WorldY(s.Y); }
            v.Path = null;
            a.SpriteOverride = null; a.LiftPx = 0;
            SetBounds(v);
        }

        void ReleaseAllLazy()
        {
            if (_lazyPaths.Count == 0) return;
            foreach (var v in _views) ReleaseLazy(v);
            _lazyPaths.Clear();
        }

        /// <summary>True when this tick goes on into a cover, a tag or a roll-out: no corner follow-up walks over it.</summary>
        bool TickBreaksAway()
        {
            if (_tickEvents == null) return false;
            foreach (var e in _tickEvents)
                switch (e.Type)
                {
                    case MatchEventType.NearFall: case MatchEventType.Pin: case MatchEventType.Submission: case MatchEventType.CountOut: case MatchEventType.Disqualification: case MatchEventType.RollOut:
                    case MatchEventType.Tag: case MatchEventType.HotTag: case MatchEventType.Finisher: return true;
                }
            return false;
        }

        // ------------------------------------------------------------------ the corner

        bool CanStage(WrestlerView atk, WrestlerView def) =>
            _pixel && atk != null && def != null && atk.Loc == RingLocation.InRing && def.Loc == RingLocation.InRing;

        /// <summary>
        /// The corner whip link: he is whipped to the nearest corner, runs in and hits the turnbuckle (the ropes shake), and is left
        /// slumped against it, pinned there until the next link (chops, a splash, a superplex) takes over.
        /// </summary>
        IEnumerator CornerSendLink(MatchEvent m)
        {
            var atk = View(m.Actor); var def = View(m.Target);
            if (!CanStage(atk, def)) { StartExchange(m, null, "Corner Whip"); yield break; }
            ReleaseLazy(atk); ReleaseLazy(def);
            if (atk.Path != null || def.Path != null) yield return WaitPaths(atk, def);
            float ax = Sx(atk.Anim), ay = Sy(atk.Anim), dx = Sx(def.Anim);
            int dir = dx >= ax ? 1 : -1;
            var plan = MoveChoreo.CornerSend(ax, ay, dx, dir, Sy(def.Anim));
            Begin(atk, def);
            CaptionMove(atk, def, MoveCatalog.CornerWhip.Name, null, false);
            _scripted = true;
            StartPath(atk, plan.AtkSetup, idlePose: true);
            StartPath(def, plan.DefSetup, idlePose: false);
            def.Core.SetPose(plan.DefPose);
            var path = def.Path;
            float guard = 0f;
            bool hit = false;
            while (path != null && def.Path == path && def.PathFrame < plan.ExchangeAt && guard < 6f && !_skipRequested)
            {
                if (!hit && def.PathFrame >= plan.ImpactAt) { hit = true; CornerImpact(def); }
                guard += MatchTime.DeltaTime;
                yield return null;
            }
            _scripted = false;
            if (def.Path == path) _lazyPaths.Add(path); // he stays pinned in the buckle until the next link
            atk.Anim.Facing = dir;
        }

        void CornerImpact(WrestlerView def)
        {
            var a = def.Anim;
            _pfx?.Spawn(PixelFxKind.Dust, a.FeetPosition + new Vector3(0f, 2f / Balance.PixelPPU, 0f));
            _pfx?.Spawn(PixelFxKind.BigSpark, a.ChestPosition);
            _cam.Nudge(Balance.PixelSlamNudgePx);
            _cam.Shake(Balance.ShakeMedium * Juice());
            _audio.Impact(true);
            if (a.Pixel != null) a.Pixel.FlashWhite(Balance.PixelWhiteFlashFrames);
        }

        /// <summary>
        /// Before a link worked from the corner: the attacker walks up to the man in the buckle (or backs off for a run at him).
        /// If the screen lost him (a skipped link), he is put in the corner first.
        /// </summary>
        IEnumerator CornerApproach(MatchEvent first, string seqName)
        {
            var atk = View(first.Actor); var def = View(first.Target);
            if (!CanStage(atk, def)) yield break;
            ReleaseLazy(atk); ReleaseLazy(def);
            if (atk.Path != null || def.Path != null) yield return WaitPaths(atk, def); // or he charges from across the ring
            float vx = Sx(def.Anim), vy = Sy(def.Anim);
            if (!MoveChoreo.InCorner(vx, vy, out int corner))
            {
                MoveChoreo.CornerSpot(corner, out float sx, out float sy);
                StartPath(def, new PixelPath(vx, vy).To(sx, sy, Mathf.Max(6, Mathf.RoundToInt(Mathf.Abs(sx - vx) / Balance.PixelWalkPxPerFrame)), PoseNames.Stagger), idlePose: false);
                yield return WaitPaths(def);
                vx = sx; vy = sy;
            }
            def.Core.SetPose(PixelPosesExtra.CornerHit);
            float ax = Sx(atk.Anim), ay = Sy(atk.Anim);
            bool charge = seqName == "Corner Splash" || seqName == "Corner Clothesline";
            var path = charge ? MoveChoreo.CornerBackOff(ax, ay, vx, vy) : MoveChoreo.CornerApproach(ax, ay, vx, vy);
            StartPath(atk, path, idlePose: true);
            yield return WaitPaths(atk);
            atk.Anim.Facing = vx >= Sx(atk.Anim) ? 1 : -1;
            ReleaseLazy(def); // he leaves the pinned pose now: the strike starts from the buckle
        }

        /// <summary>
        /// After a link worked from the corner starts: a charge runs in on the hit frame; a link that leaves the man in the corner pins him
        /// there once the hit has played (dazed against the buckle); one that ends the exchange lets him stagger out, and the attacker
        /// walk out, after their moves.
        /// </summary>
        void CornerAfter(MatchEvent main, string seqName)
        {
            var atk = View(main.Actor); var def = View(main.Target);
            var seq = Db.Moves.Move(seqName);
            if (!CanStage(atk, def) || seq == null) return;
            float vx = Sx(def.Anim), vy = Sy(def.Anim), ax = Sx(atk.Anim), ay = Sy(atk.Anim);
            if (!MoveChoreo.InCorner(vx, vy, out int corner)) return;
            if (seqName == "Corner Splash" || seqName == "Corner Clothesline") StartPathLater(atk, MoveChoreo.CornerCharge(seq, ax, ay, vx, vy));
            if (!main.Hit || TickBreaksAway()) return;
            int hit = seq.HitFrame + Balance.HitStopFramesHeavy;
            if (main.To == RingPosition.Corner)
            {
                var pin = new PixelPath(vx, vy, hit + 14).Hold(Balance.PixelCornerHoldFrames, PixelPosesExtra.CornerHit).Face(MoveChoreo.InwardOf(corner));
                MoveChoreo.AppendStaggerOut(pin, corner, vx, vy);
                StartLazyPath(def, pin);
            }
            else
            {
                var sell = Db.Moves.Sell(seq.Sell);
                StartLazyPath(def, MoveChoreo.CornerExit(vx, vy, corner, hit + (sell != null ? sell.TotalFrames : 30)));
                StartLazyPath(atk, MoveChoreo.WalkOut(ax, ay, corner, seq.TotalFrames, 26));
            }
        }

        // ------------------------------------------------------------------ a blocked finisher

        /// <summary>The named move that answers a finisher the sim says was blocked (a duck, a switch, a quick strike), or null.</summary>
        MatchEvent SeqAnswerFor(MatchEvent main)
        {
            if (main == null || main.MoveName != MoveCatalog.FinisherMoveId || _tickEvents == null) return null;
            foreach (var e in _tickEvents)
                if (e.Type == MatchEventType.Move && e.Depth > 0 && e.CounterOf == MoveCatalog.FinisherMoveId) return e;
            return null;
        }

        /// <summary>The defender's actual answer to the finisher plays out of the whiff: the duck, the waistlock switch or the quick strike the sim named.</summary>
        IEnumerator AnswerAfterWhiff(ImpactInfo info)
        {
            yield return WaitScaled(0.12f);
            float guard = 0f;
            while (_lock != null && guard < 2f && !_skipRequested) { guard += Time.deltaTime * PlayRate; yield return null; }
            if (_stage == null || _skipRequested || TickIsOver(info)) yield break;
            var answer = info.Answer;
            var move = MoveCatalog.ByName(answer.MoveName);
            var seq = Db.Moves.Move(answer.MoveName) ?? Db.Moves.Move(MoveCatalog.Punch.Name);
            bool quick = answer.Detail == "quick strike";
            Begin(info.Def, info.Atk);
            CaptionMove(info.Def, info.Atk, seq.Name, MoveCaptions.Sub(true, reversal: quick, counter: !quick), quick);
            var ex = _stage.PlayExchange(info.Def.Core, info.Atk.Core, seq, Db.Moves.Sell(seq.Sell), true,
                                         move != null && move.Value >= 5 ? Balance.HitStopFramesHeavy : Balance.HitStopFramesLight);
            var aInfo = new ImpactInfo { Atk = info.Def, Def = info.Atk, Move = move, SellName = seq.Sell, Landed = true, Tick = info.Tick };
            ex.Tag = aInfo;
            if (_pixel && PixelGrapplePairs.IsGrappleMove(seq)) LockGrapple(aInfo); // the waistlock switch takes hold
        }
    }
}
