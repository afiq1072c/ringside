using System.Collections;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Tag matches in the pixel presentation:
    /// - Waiting partners stand on the side apron by their own front corner, behind the side ropes, with a
    ///   hand on the top rope. They reach in for the tag when their man is in trouble and clap after his big hits.
    /// - A tag is a real hand-slap: the legal man walks (or staggers) to his corner, they slap hands across
    ///   the rope, the fresh man climbs in over the top rope and the old one steps out onto the apron.
    /// - A hot tag springs in fast with a crowd pop and runs straight into a clothesline on the opponent.
    /// - On the sim's DoubleTeam event the partner hops in, hits the victim and steps back out for the finisher.
    /// </summary>
    public sealed partial class MatchDirector
    {
        long _tagFrame;
        readonly int[] _cheer = new int[2];
        readonly bool[] _tagReach = new bool[2];

        static bool InTrouble(PoseAnimator a)
        {
            switch (a.ShownSprite)
            {
                case PoseNames.Down: case PoseNames.HitReact: case PoseNames.HitReactB: case PoseNames.Stagger:
                case PoseNames.StaggerB: case PoseNames.Thrown: case PoseNames.GetUp:
                case PixelPoseMap.Lifted: case PixelPoseMap.LiftedMid:
                    return true;
                default:
                    return false;
            }
        }

        void PutPartnerOnApron(WrestlerView v)
        {
            v.InRing = false; v.Loc = RingLocation.Apron; v.Path = null;
            float x = PixelLayout.WorldX(EntranceTimeline.PartnerX(v.Team));
            var a = v.Anim;
            a.MinX = x; a.MaxX = x;
            a.Scale = Balance.PixelMotionScale;
            a.Snap(x, PixelLayout.WorldY(Balance.PixelPartnerY));
            a.Facing = EntranceTimeline.CenterFacing(v.Team);
            a.LiftPx = 0;
            a.SpriteOverride = PixelPoseMap.ApronWait;
            a.SetSortingBase(Balance.PixelPartnerOrder);
        }

        /// <summary>Waiting partners react every frame: reach for the tag, clap, or wait with a hand on the rope.</summary>
        void UpdatePartners()
        {
            for (int slot = 0; slot < 4; slot++)
            {
                var v = _views[slot];
                if (v == null || slot == _legal[v.Team] || v.Loc != RingLocation.Apron || v.Path != null) continue;
                if (v.Core.IsPlaying) { v.Anim.SpriteOverride = null; continue; } // celebrating etc.
                var mate = Legal(v.Team);
                bool trouble = mate != null && (InTrouble(mate.Anim) || (_sim != null && _sim.Momentum(mate.Slot) < Balance.PixelPartnerReachMomentum));
                string spr;
                if (_tagReach[v.Team]) spr = PixelPoseMap.ApronReach;
                else if (trouble) spr = (_tagFrame / Balance.PixelPartnerReachStepFrames) % 2 == 0 ? PixelPoseMap.ApronReach : PixelPoseMap.ApronWait;
                else if (_cheer[v.Team] > 0) spr = (_tagFrame / Balance.PixelPartnerClapStepFrames) % 2 == 0 ? PixelPoseMap.ApronClap : PixelPoseMap.ApronClapB;
                else spr = PixelPoseMap.ApronWait;
                v.Anim.SpriteOverride = spr;
                v.Anim.Facing = EntranceTimeline.CenterFacing(v.Team);
            }
        }

        static int WalkFramesTo(PoseAnimator a, float x, float y, float pxPerFrame)
        {
            float dx = x - Sx(a), dy = y - Sy(a);
            return Mathf.Max(4, Mathf.CeilToInt(Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Max(0.1f, pxPerFrame)));
        }

        IEnumerator PixelTagSequence(MatchEvent tag, WrestlerView old, WrestlerView incoming, bool hot)
        {
            int team = old.Team;
            _scripted = true;
            float spotX = EntranceTimeline.TagSpotX(team), spotY = Balance.PixelTagSpotY;
            int toPartner = EntranceTimeline.PartnerX(team) < spotX ? -1 : 1;

            // 1) The legal man makes it to his corner (a hurt man staggers there), partner reaching in;
            //    the referee comes over with a hand out to see the tag.
            _tagReach[team] = true;
            _ref?.Enforce(spotX - toPartner * Balance.PixelRefTagStandPx, spotY + 4f);
            float speed = hot ? Balance.PixelTagCrawlPxPerFrame : Balance.PixelTagWalkPxPerFrame;
            old.Anim.Facing = toPartner;
            StartPath(old, new PixelPath(Sx(old.Anim), Sy(old.Anim)).To(spotX, spotY, WalkFramesTo(old.Anim, spotX, spotY, speed), hot ? PoseNames.Stagger : PixelPath.Walk), idlePose: true);
            yield return WaitPaths(old);

            // 2) Hand slap across the rope.
            old.Anim.Facing = toPartner;
            var tagMove = Db.Moves.Move("Tag");
            old.Core.Play(tagMove);
            float t = 0f, hitAt = tagMove.HitFrame / (float)Balance.AnimFramesPerSecond;
            while (t < hitAt && !_skipRequested) { t += Time.deltaTime * PlayRate; yield return null; }
            var hand = new Vector3((old.Anim.FeetPosition.x + incoming.Anim.FeetPosition.x) * 0.5f, old.Anim.FeetPosition.y + 30f / Balance.PixelPPU, 0f);
            _pfx.Spawn(PixelFxKind.Spark, hand);
            _audio.Impact(false);
            yield return WaitScaled(0.12f);

            // 3) Swap: the fresh man climbs in over the top rope, the old one steps out onto the apron.
            _legal[team] = tag.Target;
            _tagReach[team] = false;
            int side = team == 0 ? -1 : 1;
            float ringX = PixelLayout.ScreenX(side * (RingHalf - 0.8f));
            int climb = hot ? Balance.PixelHotTagClimbInFrames : Balance.PixelTagClimbInFrames;
            var inPath = new PixelPath(Sx(incoming.Anim), Sy(incoming.Anim))
                .To(spotX - toPartner * 6, spotY, climb, PixelPoseMap.Hop, 12);
            if (!hot) inPath.To(ringX, Balance.PixelFeetY, WalkFrames(spotX, ringX, Balance.PixelTagWalkPxPerFrame), PixelPath.Walk);
            incoming.Anim.Facing = -toPartner;
            StartPath(incoming, inPath, idlePose: true);
            incoming.Loc = RingLocation.InRing; incoming.InRing = true;
            old.Anim.Facing = toPartner;
            old.Loc = RingLocation.Apron; old.InRing = false;
            StartPath(old, new PixelPath(spotX, spotY, hot ? 0 : 6)
                .To(EntranceTimeline.PartnerX(team), Balance.PixelPartnerY, Balance.PixelTagStepOutFrames, PixelPoseMap.Hop, 6), idlePose: true);
            if (hot)
            {
                _hud.Banner("HOT TAG!", incoming.W.Name, new Color(1f, 0.45f, 0.2f), Real(1.1f));
                _cam.Shake(Balance.ShakeMedium * Juice());
                _arena.Pop(1f);
                _arena.Ovation(3f);
                _audio.Pop(1f);
                _audio.Roar(1f);
            }
            yield return WaitPaths(incoming, old);
            PutOnApron(old);
            // In the ring where the climb left him (a hot tag lands by the corner and keeps running).
            incoming.Loc = RingLocation.InRing; incoming.InRing = true;
            incoming.Anim.Scale = Balance.PixelMotionScale;
            SetBounds(incoming);
            incoming.Anim.SetSortingBase(team == 0 ? 100 : 160);
            incoming.Anim.Facing = -side;
            _scripted = false;

            _ref?.Watch();
            // 4) Hot tag: he springs straight at the opponent and runs through him with a clothesline.
            if (hot) yield return HotTagRun(incoming);
            else yield return WaitScaled(Balance.TagHoldSeconds * 0.5f);
        }

        /// <summary>
        /// The sim's NearTag: the man in peril staggers for his corner with the partner reaching, and the other man
        /// catches him and drags him back to the middle.
        /// </summary>
        IEnumerator NearTagSequence(MatchEvent e)
        {
            var victim = View(e.Actor); var heel = View(e.Target);
            if (!_pixel || victim == null || heel == null || victim.Loc != RingLocation.InRing || heel.Loc != RingLocation.InRing) yield break;
            if (victim.Core.IsPlaying) yield return WaitUntilIdle(victim.Core, 1f);
            _scripted = true;
            int team = victim.Team;
            float spotX = EntranceTimeline.TagSpotX(team), spotY = Balance.PixelTagSpotY;
            int toPartner = EntranceTimeline.PartnerX(team) < spotX ? -1 : 1;
            float shortX = spotX - toPartner * Balance.PixelNearTagShortPx;

            _tagReach[team] = true;
            victim.Anim.Facing = toPartner;
            StartPath(victim, new PixelPath(Sx(victim.Anim), Sy(victim.Anim))
                .To(shortX, spotY, WalkFramesTo(victim.Anim, shortX, spotY, Balance.PixelTagCrawlPxPerFrame), PoseNames.Stagger), idlePose: true);
            yield return WaitPaths(victim);
            _audio.Gasp();
            string call = e.Detail == "apron" ? "PARTNER DOWN!" : e.Detail == "referee" ? "REF MISSED IT!" : e.Detail == "hold" ? "TRAPPED!" : "SO CLOSE!";
            _hud.Banner(call, victim.W.Name, new Color(1f, 0.8f, 0.4f), Real(0.9f));
            var partner = View(team * 2 + (1 - victim.Slot % 2));
            if (e.Detail == "referee" && partner != null) // a clean slap, behind the referee's back
            {
                var hand = new Vector3((victim.Anim.FeetPosition.x + partner.Anim.FeetPosition.x) * 0.5f, victim.Anim.FeetPosition.y + 30f / Balance.PixelPPU, 0f);
                _pfx.Spawn(PixelFxKind.Spark, hand);
                _audio.Impact(false);
                _ref?.Enforce(shortX - toPartner * Balance.PixelRefTagStandPx * 3f, spotY + 4f);
            }
            else if (e.Detail == "apron" && partner != null) // he is knocked off his perch before the hand gets there
            {
                _tagReach[team] = false;
                _pfx.Spawn(PixelFxKind.Spark, new Vector3(partner.Anim.FeetPosition.x, partner.Anim.FeetPosition.y + 30f / Balance.PixelPPU, 0f));
                _audio.Impact(true);
                partner.Anim.SpriteOverride = PoseNames.HitReact;
                partner.Anim.LiftPx = -Balance.PixelNearTagKnockedPx;
            }
            yield return WaitScaled(Balance.NearTagReachSeconds);

            // the catch and the drag back
            float grabX = shortX - toPartner * 4f;
            heel.Anim.Facing = toPartner;
            StartPath(heel, new PixelPath(Sx(heel.Anim), Sy(heel.Anim))
                .To(shortX - toPartner * Spacing * Balance.PixelPPU, spotY, WalkFramesTo(heel.Anim, shortX, spotY, Balance.PixelHotTagRunPxPerFrame), PixelPath.Walk), idlePose: true);
            yield return WaitPaths(heel);
            _tagReach[team] = false;
            float midX = grabX - toPartner * Balance.PixelNearTagDragPx;
            StartPath(victim, new PixelPath(Sx(victim.Anim), Sy(victim.Anim))
                .To(midX, Balance.PixelFeetY, Balance.PixelNearTagDragFrames, PoseNames.Stagger), idlePose: true);
            StartPath(heel, new PixelPath(Sx(heel.Anim), Sy(heel.Anim))
                .To(midX - toPartner * Spacing * Balance.PixelPPU, Balance.PixelFeetY, Balance.PixelNearTagDragFrames, PixelPath.Walk), idlePose: true);
            _audio.Pop(0.4f);
            yield return WaitPaths(victim, heel);
            SetBounds(victim); SetBounds(heel);
            if (e.Detail == "apron" && partner != null) { partner.Anim.LiftPx = 0; PutOnApron(partner); }
            if (e.Detail == "referee") _ref?.Watch();
            heel.Anim.Facing = Sx(victim.Anim) >= Sx(heel.Anim) ? 1 : -1;
            victim.Anim.Facing = -heel.Anim.Facing;
            _scripted = false;
        }

        static int WalkFrames(float fromX, float toX, float pxPerFrame) => Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(toX - fromX) / Mathf.Max(0.1f, pxPerFrame)));

        IEnumerator HotTagRun(WrestlerView fresh)
        {
            var opp = Legal(1 - fresh.Team);
            if (opp == null || opp.Loc != RingLocation.InRing || fresh.Loc != RingLocation.InRing)
            {
                PutInRing(fresh, Mathf.Clamp(fresh.Anim.HomeX, -RingHalf, RingHalf));
                fresh.Core.Play(Db.Moves.Move("Taunt"));
                yield return WaitScaled(Balance.HotTagHoldSeconds);
                yield break;
            }
            if (opp.Core.IsPlaying) yield return WaitUntilIdle(opp.Core, 0.6f);
            _scripted = true;
            int dir = Sx(opp.Anim) >= Sx(fresh.Anim) ? 1 : -1;
            float stopX = Sx(opp.Anim) - dir * Spacing * Balance.PixelPPU;
            fresh.Anim.Facing = dir;
            StartPath(fresh, new PixelPath(Sx(fresh.Anim), Sy(fresh.Anim)).To(stopX, Balance.PixelFeetY, WalkFrames(Sx(fresh.Anim), stopX, Balance.PixelHotTagRunPxPerFrame), PixelPath.Walk), idlePose: true);
            yield return WaitPaths(fresh);
            fresh.Anim.Facing = dir;
            var seq = Db.Moves.Move(MoveCatalog.Clothesline.Name);
            Begin(fresh, opp);
            CaptionMove(fresh, opp, seq.Name, null, true);
            var ex = _stage.PlayExchange(fresh.Core, opp.Core, seq, Db.Moves.Sell(seq.Sell), true, Balance.HitStopFramesHeavy);
            ex.Tag = new ImpactInfo { Atk = fresh, Def = opp, Move = MoveCatalog.Clothesline, SellName = seq.Sell, Landed = true };
            yield return WaitUntilIdle(fresh.Core, 1.5f);
            SetBounds(fresh);
            _scripted = false;
        }

        /// <summary>The sim's DoubleTeam: the partner hops in, hits the victim from the far side, then goes back to the apron.</summary>
        IEnumerator DoubleTeamAssist(MatchEvent e)
        {
            var atk = View(e.Actor); var def = View(e.Target);
            if (atk == null || def == null) yield break;
            var partner = View(atk.Team * 2 + (1 - atk.Slot % 2));
            if (partner == null || partner.Loc != RingLocation.Apron || partner.Slot == _legal[partner.Team]) yield break;
            _scripted = true;
            int team = partner.Team;
            int dir = Sx(def.Anim) >= Sx(atk.Anim) ? 1 : -1;
            float lo = PixelLayout.ScreenX(-RingHalf), hi = PixelLayout.ScreenX(RingHalf);
            float x = Mathf.Clamp(Sx(def.Anim) + dir * Balance.PixelDoubleTeamOffsetPx, lo, hi);
            float spotX = EntranceTimeline.TagSpotX(team);
            StartPath(partner, new PixelPath(Sx(partner.Anim), Sy(partner.Anim))
                .To(spotX, Balance.PixelTagSpotY, Balance.PixelHotTagClimbInFrames, PixelPoseMap.Hop, 12)
                .To(x, Balance.PixelFeetY, WalkFrames(spotX, x, Balance.PixelHotTagRunPxPerFrame), PixelPath.Walk), idlePose: true);
            partner.Loc = RingLocation.InRing;
            _hud.Banner("DOUBLE TEAM!", TeamName(team), new Color(1f, 0.6f, 0.2f), Real(0.9f));
            yield return WaitPaths(partner);
            partner.Anim.Facing = -dir;
            var seq = Db.Moves.Move(MoveCatalog.Punch.Name);
            Begin(partner, def);
            var ex = _stage.PlayExchange(partner.Core, def.Core, seq, Db.Moves.Sell(seq.Sell), true, Balance.HitStopFrames);
            ex.Tag = new ImpactInfo { Atk = partner, Def = def, Move = MoveCatalog.Punch, SellName = seq.Sell, Landed = true };
            yield return WaitUntilIdle(partner.Core, 1f);
            _scripted = false;
            StartCoroutine(PartnerBackToApron(partner, 0.5f));
        }

        IEnumerator PartnerBackToApron(WrestlerView p, float delay1x)
        {
            yield return WaitScaled(delay1x);
            if (p == null || _stage == null || p.Slot == _legal[p.Team]) yield break;
            int team = p.Team;
            float spotX = EntranceTimeline.TagSpotX(team);
            p.Loc = RingLocation.Apron; p.InRing = false;
            p.Anim.Facing = EntranceTimeline.PartnerX(team) < Sx(p.Anim) ? -1 : 1;
            StartPath(p, new PixelPath(Sx(p.Anim), Sy(p.Anim))
                .To(spotX, Balance.PixelTagSpotY, WalkFrames(Sx(p.Anim), spotX, Balance.PixelTagWalkPxPerFrame), PixelPath.Walk)
                .To(EntranceTimeline.PartnerX(team), Balance.PixelPartnerY, Balance.PixelTagStepOutFrames, PixelPoseMap.Hop, 6), idlePose: true);
            yield return WaitPaths(p);
            if (p.Slot != _legal[p.Team]) PutOnApron(p);
        }
    }
}
