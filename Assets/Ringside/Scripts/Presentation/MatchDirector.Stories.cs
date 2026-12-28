using System.Collections;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The surprises of a match on screen (MatchStories.cs decided them): both men down with the referee counting, a limb that
    /// gives out before the cover, a kick-out at one, a man back in at nine, and the attack at the bell.
    /// </summary>
    public sealed partial class MatchDirector
    {
        static readonly Color SurpriseRed = new Color(1f, 0.45f, 0.3f);

        MatchEvent SurpriseOf(string what) => _tickEvents?.Find(e => e.Type == MatchEventType.Surprise && e.Detail == what);

        /// <summary>The opening of an ambush: no fight card and no wait for the bell.</summary>
        bool OpensWithAmbush() => _cut != null && !_highlightMode && AmbushIn(_cut.EventsAt(1)) != null;
        static MatchEvent AmbushIn(System.Collections.Generic.IList<MatchEvent> events)
        {
            foreach (var e in events) if (e.Type == MatchEventType.StoryBeat && e.Detail == MatchSimulator.BeatAmbush) return e;
            return null;
        }

        void AmbushCall(MatchEvent e)
        {
            _hud.Banner("ATTACKED BEFORE THE BELL!", View(e.Actor)?.W?.Name + " doesn't wait", SurpriseRed, Real(1.5f));
            _audio.Pop(1f);
            _audio.Roar(0.8f);
            _arena.Pop(1f);
        }

        /// <summary>
        /// The attack before the bell: one man is still playing to the crowd with his back turned when the other runs across the
        /// ring and clubs him down, and keeps on him. Only then does the bell ring, with the fight already on.
        /// </summary>
        IEnumerator AmbushSequence(MatchEvent e)
        {
            var atk = View(e.Actor); var def = View(e.Target);
            if (atk == null || def == null) yield break;
            _scripted = true;
            _hud.HideCaption();
            float ax = Sx(atk.Anim), dx = Sx(def.Anim), y = Sy(def.Anim);
            int dir = dx >= ax ? 1 : -1; // the way the attacker runs
            float hit = dx - dir * Balance.AmbushReachPx;
            var run = new PixelPath(ax, Sy(atk.Anim)).Hold(Balance.AmbushTauntFrames, PoseNames.Ready).Face(dir);
            int frames = Mathf.Max(Balance.AmbushStrideFrames, Mathf.RoundToInt(Mathf.Abs(hit - ax) / Balance.AmbushRunPxPerFrame)), strides = Mathf.Max(1, Mathf.RoundToInt(frames / (float)Balance.AmbushStrideFrames));
            for (int i = 1; i <= strides; i++)
                run.To(Mathf.Lerp(ax, hit, i / (float)strides), Mathf.Lerp(Sy(atk.Anim), y, i / (float)strides), Balance.AmbushStrideFrames, i % 2 == 1 ? PixelPosesExtra.AmbushRunA : PixelPosesExtra.AmbushRunB);
            run.Hold(Balance.AmbushRaiseFrames, PixelPosesExtra.AmbushRaise);
            var unaware = new PixelPath(dx, y).Hold(run.TotalFrames + 30, PoseNames.Taunt).Face(dir); // his back to it
            StartPath(def, unaware, idlePose: true);
            StartPath(atk, run, idlePose: true);
            SetShot(FightShot.Medium);
            _audio.Gasp();
            yield return WaitPaths(atk);
            float down = dx;
            for (int blow = 0; blow < Balance.AmbushBlows && !_skipRequested; blow++)
            {
                float ax2 = Sx(atk.Anim), slid = down + (blow == 0 ? dir * Balance.AmbushSlidePx : 0);
                var club = new PixelPath(ax2, y).To(slid - dir * Balance.AmbushReachPx, y, Balance.AmbushStrikeFrames, PixelPosesExtra.AmbushStrike).Face(dir);
                if (blow < Balance.AmbushBlows - 1) club.Hold(Balance.AmbushRaiseFrames * 2, PixelPosesExtra.AmbushRaise);
                var fall = new PixelPath(down, y);
                if (blow == 0) fall.To(slid, y, Balance.AmbushStrikeFrames, PixelPosesExtra.HurtBack).Face(dir);
                fall.Hold(club.TotalFrames, blow % 2 == 0 ? PixelPosesExtra.AmbushDown : PixelPosesExtra.AmbushDownB).Face(dir);
                StartPath(atk, club, idlePose: true); StartPath(def, fall, idlePose: true);
                _audio.Impact(blow == 0);
                _pfx?.Spawn(blow == 0 ? PixelFxKind.BigSpark : PixelFxKind.Spark, def.Anim.ChestPosition);
                if (blow == 0) AmbushCall(e);
                down = slid;
                yield return WaitPaths(atk);
            }
            // The bell, with one of them on his knees: he gets up into the first move of the match.
            if (!_bellRung) { _bellRung = true; _audio.RingBell(); }
            StartPath(def, new PixelPath(Sx(def.Anim), y).Hold(Balance.AmbushRiseFrames, PixelPosesExtra.Kneel), idlePose: true);
            StartPath(atk, new PixelPath(Sx(atk.Anim), y).Hold(Balance.AmbushRiseFrames, PoseNames.Ready).Face(dir), idlePose: true);
            yield return WaitPaths(atk, def);
            _scripted = false;
        }

        /// <summary>Both landed. The attacker goes down too, and the referee counts over the pair of them.</summary>
        IEnumerator DoubleDownSequence(MatchEvent e)
        {
            var a = View(e.Actor); var b = View(e.Target);
            if (a == null || b == null) yield break;
            _scripted = true;
            float t = 0f;
            while (a.Core.IsPlaying && !(b.Anim.ShownSprite ?? "").StartsWith(PoseNames.Down) && t < 3f && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            if (a.Path != null || b.Path != null) yield return WaitPaths(a, b);
            a.Anim.Rebase();
            a.Core.Play(Db.Moves.Sell(SellNames.Knockdown));
            _audio.Impact(true);
            _audio.Gasp();
            _hud.HideCaption();
            _hud.Banner("BOTH DOWN!", a.W?.Name + "  and  " + b.W?.Name, SurpriseRed, Real(1.4f));
            yield return StayDown(a);
            b.Core.SetPose(PoseNames.Down);
            SetShot(FightShot.Wide); // both men, the referee and the count
            // rolled apart, so each can be seen
            var paths = new[] { a, b };
            foreach (var v in paths)
            {
                var o = v == a ? b : a;
                int dir = Sx(v.Anim) < Sx(o.Anim) || (Sx(v.Anim) == Sx(o.Anim) && v == a) ? -1 : 1;
                float x = Sx(v.Anim), half = PixelLayout.MatHalfAt(Sy(v.Anim)) - 16f, mx = Balance.PixelRingCenterX;
                float apart = Mathf.Max(0f, Balance.DoubleDownApartPx - Mathf.Abs(x - Sx(o.Anim))) * 0.5f;
                float tx = Mathf.Clamp(x + dir * apart, mx - half, mx + half);
                var path = new PixelPath(x, Sy(v.Anim));
                path.To(tx, Sy(v.Anim), 26, PixelPosesExtra.Roll);
                StartPath(v, path, idlePose: false);
            }
            yield return WaitPaths(paths);
            a.Core.SetPose(PoseNames.Down); b.Core.SetPose(PoseNames.Down);
            yield return WaitScaled(0.9f); // the banner goes before the numbers come
            int up = Mathf.Max(5, (int)e.Value);
            float mid = (Sx(a.Anim) + Sx(b.Anim)) * 0.5f; // the referee counts between them
            for (int n = 1; n <= up && !_skipRequested; n++)
            {
                _refCount?.Show(n);
                _ref?.OutsideCount(n, mid);
                if (n == up - 3) b.Core.SetPose(PixelPosesExtra.AllFours);
                if (n == up - 2) { a.Core.SetPose(PixelPosesExtra.AllFours); _arena.Pop(0.7f); }
                if (n == up - 1) { a.Core.SetPose(PixelPosesExtra.Kneel); b.Core.SetPose(PixelPosesExtra.Kneel); _audio.Roar(0.7f); _arena.Pop(1f); }
                yield return WaitScaled(Balance.DoubleDownBeatSeconds);
            }
            _refCount?.Show(0);
            _ref?.Watch();
            foreach (var v in new[] { a, b })
                v.Core.Play(new MoveSequence { Name = "up together" }.Add(PoseNames.GetUp, 14, EaseType.EaseOut).Add(PoseNames.Idle, 12, EaseType.EaseInOut));
            _arena.Ovation(2.5f);
            _audio.Pop(1f);
            _scripted = false;
            yield return WaitUntilIdle(a.Core, 1f);
        }

        /// <summary>The finisher landed, and then the body that was worked on all night will not carry him to the cover.</summary>
        IEnumerator LimbGivesOut(MatchEvent e)
        {
            var atk = View(e.Actor); var def = View(e.Target);
            if (atk == null || def == null) yield break;
            _scripted = true;
            if (atk.Path != null || def.Path != null) yield return WaitPaths(atk, def);
            float t = 0f;
            while (_lock != null && t < 1.5f && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            if (_lock != null) ReleaseGrapple();
            yield return StayDown(def);
            yield return WaitUntilIdle(atk.Core, 1f);
            SayFor(MatchEventType.Surprise);
            string part = e.BodyPart == BodyPart.Leg ? "KNEE" : e.BodyPart == BodyPart.Arm ? "ARM" : "BACK";
            _hud.Banner("THE " + part + " GIVES OUT!", (atk.W?.Name ?? "") + " can't make the cover", SurpriseRed, Real(1.6f));
            _audio.Gasp();
            SetShot(FightShot.Medium);
            atk.Anim.Rebase();
            atk.Core.SetPose(e.BodyPart == BodyPart.Leg ? PixelPosesExtra.Seated : e.BodyPart == BodyPart.Arm ? PixelPosesExtra.HurtGut : PixelPosesExtra.HurtBack);
            yield return WaitScaled(1.2f);
            atk.Core.SetPose(PixelPosesExtra.AllFours);
            _arena.Pop(0.8f);
            yield return WaitScaled(0.8f);
        }

        /// <summary>Out at one and straight back up: the other man has nothing left to believe in.</summary>
        IEnumerator DefiantKickout(WrestlerView atk, WrestlerView def)
        {
            _hud.Banner("KICKOUT AT ONE!", def.W?.Name ?? "", UiKit.Gold, Real(1.4f));
            Music.SlamBack();
            _arena.SettleCrowd();
            _arena.Pop(1f);
            _arena.Ovation(2.5f);
            _audio.Pop(1f);
            _audio.Roar(1f);
            atk.Anim.Rebase(); def.Anim.Rebase();
            atk.Core.Play(GroundSell.Disbelief(Balance.KickoutDownClose));
            atk.Anim.Knockback(-atk.Anim.Facing * Balance.KnockbackMedium * KnockScale);
            def.Core.Play(new MoveSequence { Name = "defiant" }.Add(PoseNames.GetUp, 8, EaseType.EaseOut).Add(PixelPosesExtra.Kneel, 16, EaseType.Snap)
                .Add(PixelPosesExtra.Flex, 46, EaseType.Snap).Add(PoseNames.Idle, 10, EaseType.EaseInOut));
            if (_ref != null && _ref.Mode == RefMode.Count) _ref.SignalKickout();
            _scripted = false;
            yield return WaitScaled(80f / Balance.AnimFramesPerSecond);
        }

        void BackAtNine(MatchEvent e)
        {
            SayFor(MatchEventType.Surprise);
            _hud.Banner("BACK IN AT NINE!", View(e.Actor)?.W?.Name ?? "", UiKit.Gold, Real(1.4f));
            Music.SlamBack();
            _arena.Pop(1f);
            _arena.Ovation(2.5f);
            _audio.Pop(1f);
            _audio.Roar(1f);
        }
    }
}
