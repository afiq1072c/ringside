using System.Collections;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// Fire Pro-style pixel presentation for <see cref="MatchDirector"/>: world metrics for the small sprites,
    /// the follow camera focus, pixel impact juice (sparks, dust, sweat, white flash, whole-pixel shake),
    /// the grapple lock (defender pinned to paired frames on the attacker) and the pre-match ENTRANCES
    /// (sampled from the pure <see cref="EntranceTimeline"/>; skippable by button, Space/Enter or a click).
    /// </summary>
    public sealed partial class MatchDirector
    {
        bool _pixel, _inEntrance, _skipEntrance, _bellRung, _comebackMusic;
        PixelArenaView _pixArena;
        PixelFx _pfx;
        float _entranceCrowd = 50f;

        sealed class GrappleLock
        {
            public ImpactInfo Info;
            public bool Engaged;
            /// <summary>0..1: the man in the hold shakes one pixel (a submission).</summary>
            public float Strain;
            /// <summary>Do not let go before this sequence frame (a hold whose set-up passes through unpaired poses).</summary>
            public int KeepUntilFrame;
            /// <summary>The animation frame the man in the hold was last placed on.</summary>
            public long At;
        }
        GrappleLock _lock;

        // ------------------------------------------------------------------ metrics

        float RingHalf => _pixel ? Balance.PixelRingHalfWidth : Balance.RingHalfWidth;
        float Spacing => _pixel ? Balance.PixelExchangeSpacing : Balance.ExchangeSpacing;
        float FloorY => _pixel ? PixelLayout.FeetWorldY : Balance.RingFloorY;
        float KnockScale => _pixel ? Balance.PixelKnockbackScale : 1f;

        public bool InEntrance => _inEntrance;

        /// <summary>Skip the entrances (button, Space/Enter, click). Nothing else is skipped.</summary>
        public void SkipEntrance() { if (_inEntrance) _skipEntrance = true; }

        static Vector2 ScreenPx(Vector3 world) => new Vector2(PixelLayout.ScreenX(world.x), PixelLayout.ScreenY(world.y));

        /// <summary>Camera focus: midpoint of both wrestlers' bodies (screen px of the home frame).</summary>
        static Vector2 FocusBetween(WrestlerView a, WrestlerView b)
        {
            var pa = ScreenPx(a.Anim.FeetPosition); var pb = ScreenPx(b.Anim.FeetPosition);
            return new Vector2((pa.x + pb.x) * 0.5f, (pa.y + pb.y) * 0.5f - Balance.PixelCameraFeetBias);
        }

        // ------------------------------------------------------------------ impacts

        void PixelImpact(ImpactInfo info, bool heavy, float juice, int dir)
        {
            bool slam = info.SellName == SellNames.Slammed || info.SellName == SellNames.SlammedLong;
            float shake = info.Finisher ? Balance.ShakeFinisher : heavy ? Balance.ShakeHeavy : (info.Move != null && info.Move.Value >= 3 ? Balance.ShakeMedium : Balance.ShakeLight);
            _cam.Shake(shake * juice);
            var def = info.Def.Anim;
            var chest = def.ChestPosition;
            if (slam)
            {
                // The locked body hits the mat: dust on the floor at the landing spot, a short camera drop.
                var land = new Vector3(def.FeetPosition.x, def.FeetPosition.y + 2f / Balance.PixelPPU, 0f);
                _pfx.Spawn(PixelFxKind.Dust, land);
                _pfx.Spawn(PixelFxKind.BigSpark, land + new Vector3(0f, 6f / Balance.PixelPPU, 0f));
                _cam.Nudge(Balance.PixelSlamNudgePx);
            }
            else
            {
                _pfx.Spawn(heavy ? PixelFxKind.BigSpark : PixelFxKind.Spark, chest + new Vector3(-dir * 5f / Balance.PixelPPU, 0f, 0f));
                if (info.Move != null && info.Move.Value >= 3) _pfx.Spawn(PixelFxKind.Sweat, chest + new Vector3(0f, 6f / Balance.PixelPPU, 0f), dir < 0);
                def.Knockback(dir * KnockbackFor(info.SellName) * KnockScale);
                if (info.SellName == SellNames.Heavy || info.SellName == SellNames.Knockdown) StartCoroutine(DustWhenDown(info.Def));
            }
            if (heavy && def.Pixel != null) def.Pixel.FlashWhite(Balance.PixelWhiteFlashFrames);
            if (heavy || info.Finisher) _cheer[info.Atk.Team] = Balance.PixelPartnerClapFrames;
            if (info.Finisher) _hud.Flash(Balance.ImpactFlashAlpha * 0.6f, 2f / Balance.AnimFramesPerSecond);
            _audio.Impact(heavy);
            if (heavy) _arena.Pop(info.Finisher ? 1f : 0.5f);
        }

        IEnumerator DustWhenDown(WrestlerView v)
        {
            float t = 0f;
            while (t < 0.6f && v != null && v.Anim != null && v.Anim.ShownSprite != PoseNames.Down) { t += Time.deltaTime * PlayRate; yield return null; }
            if (v?.Anim != null && _pfx != null && v.Anim.ShownSprite == PoseNames.Down)
            {
                _pfx.Spawn(PixelFxKind.Dust, v.Anim.FeetPosition + new Vector3(0f, 2f / Balance.PixelPPU, 0f));
                _cam.Nudge(1);
            }
        }

        // ------------------------------------------------------------------ grapple lock

        void LockGrapple(ImpactInfo info)
        {
            ReleaseGrapple();
            _lock = new GrappleLock { Info = info, At = _tagFrame };
        }

        void ReleaseGrapple()
        {
            if (_lock == null) return;
            var info = _lock.Info;
            var d = info.Def.Anim;
            d.SpriteOverride = null; d.LiftPx = 0; d.ShowShadow = true;
            _lock = null;
            // A lock-up breaks with a shove: whoever lost the jockeying is pushed off a step and staggers.
            if (info.Move != null && info.Move.Kind == MoveKind.RestHold && info.Atk.Anim != null)
            {
                var loser = info.Landed ? info.Def : info.Atk;
                var winner = loser == info.Def ? info.Atk : info.Def;
                int away = loser.Anim.HomeX >= winner.Anim.HomeX ? 1 : -1;
                loser.Anim.Knockback(away * Balance.PixelLockupShove);
                loser.Core.Play(Db.Moves.Sell(SellNames.Light));
            }
        }

        /// <summary>
        /// While the attacker shows a grapple sprite, the defender is pinned to its paired frame: same anchor
        /// every frame (feet x from the attacker's snapped feet + pair offset), lift, facing, draw order;
        /// no knockback, no walking, no gap. Released when the attacker leaves the grapple poses.
        /// </summary>
        void UpdateGrappleLock()
        {
            if (_lock == null) return;
            var atk = _lock.Info.Atk.Anim; var def = _lock.Info.Def.Anim;
            if (atk == null || def == null) { _lock = null; return; }
            string shown = PixelMotionLibrary.Active != null ? atk.PixelSpriteNow : PixelPoseMap.SpriteFor(atk.Core.DisplayPoseName);
            if (!atk.Core.IsPlaying || !PixelGrapplePairs.TryGet(shown, out var pair))
            {
                if (atk.Core.IsPlaying && atk.Core.SequenceFrame < _lock.KeepUntilFrame)
                {
                    def.SpriteOverride = null; def.LiftPx = 0; def.ShowShadow = true;
                    _lock.At = _tagFrame;
                    return;
                }
                if (_lock.Engaged || !atk.Core.IsPlaying) ReleaseGrapple();
                else StepIntoGrapple();
                return;
            }
            _lock.Engaged = true;
            float atkPx = PixelLayout.ScreenX(PixelLayout.Snap(atk.FeetX));
            PixelGrapplePairs.Place(pair, atkPx, atk.Facing, out float defPx, out int defFacing);
            defPx = PullToward(defPx, Balance.PixelGrapplePullPxPerFrame);
            if (_lock.Strain > 0.01f && ((_stage.Frame / Balance.SubmissionShakeFrames) & 1) == 0) defPx += atk.Facing; // pained: one pixel, never more
            def.CancelKnockback();
            def.WalkTarget = null;
            def.HomeX = Mathf.Clamp(PixelLayout.WorldX(defPx), -RingHalf - 1f, RingHalf + 1f);
            def.Core.HoldRoot();
            def.Facing = defFacing;
            def.SpriteOverride = pair.Defender;
            def.LiftPx = pair.Lift + atk.LiftPx; // a carried body rides with the man carrying him (a superplex falls from the top)
            def.ShowShadow = pair.Lift <= 0 && !pair.Carried; // a carried body shares the carrier's shadow
            def.SetSortingBase(SortFor(def, pair.DefenderInFront ? 200 : 100));
            atk.SetSortingBase(SortFor(atk, pair.DefenderInFront ? 150 : 160));
        }

        /// <summary>The man in the hold closes on <paramref name="targetPx"/> at no more than <paramref name="maxPerFrame"/>
        /// px for every animation frame since he was last placed (none during hit-stop).</summary>
        float PullToward(float targetPx, float maxPerFrame)
        {
            long frames = _tagFrame - _lock.At;
            _lock.At = _tagFrame;
            // from where he really is: a path may have carried him since (the same frames never move him twice)
            return Mathf.MoveTowards(Sx(_lock.Info.Def.Anim), targetPx, maxPerFrame * frames);
        }

        /// <summary>Before the attacker's first paired frame: the defender steps to where the hold will take him,
        /// timed to arrive on that frame.</summary>
        void StepIntoGrapple()
        {
            var atk = _lock.Info.Atk.Anim; var def = _lock.Info.Def.Anim;
            var seq = atk.Core.Current;
            if (seq == null || _lock.Info.Def.Path != null) { _lock.At = _tagFrame; return; }
            int f = 0;
            foreach (var k in seq.Keys)
            {
                if (PixelGrapplePairs.TryGet(PixelPoseMap.SpriteFor(k.PoseName), out var first))
                {
                    PixelGrapplePairs.Place(first, Sx(atk), atk.Facing, out float target, out _);
                    int left = Mathf.Max(1, f - atk.Core.SequenceFrame);
                    float speed = Mathf.Min(Balance.PixelGrapplePullPxPerFrame, Mathf.Abs(target - Sx(def)) / left);
                    def.HomeX = PixelLayout.WorldX(PullToward(target, speed));
                    def.Core.HoldRoot();
                    return;
                }
                f += k.Frames;
            }
            _lock = null; // he is doing something else by now (cut off before the hold went on): nothing left to step into
        }

        // ------------------------------------------------------------------ entrances

        void UpdateEntranceInput()
        {
            if (MatchPauseMenu.IsOpen || Ringside.UI.PadNav.ConsumedFrame == Time.frameCount) return;
            var pad = Gamepad.current;
            if (pad != null && pad.buttonSouth.wasPressedThisFrame) SkipEntrance();
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) SkipEntrance();
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOverButton(mouse.position.ReadValue())) SkipEntrance();
        }

        /// <summary>True when a click at <paramref name="screen"/> lands on a HUD button (those handle themselves).</summary>
        static bool PointerOverButton(Vector2 screen)
        {
            try
            {
                var panel = UiKit.Root?.panel;
                if (panel == null) return false;
                var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
                for (var e = panel.Pick(p); e != null; e = e.parent) if (e is Button) return true;
            }
            catch (System.Exception) { }
            return false;
        }

        string EntranceLine2(WrestlerView v)
        {
            string arch = Ringside.UI.UiFormat.ArchetypeName(v.W.Archetype).ToUpperInvariant();
            return string.IsNullOrEmpty(v.W.Hometown) ? arch : arch + "  ·  from " + v.W.Hometown;
        }

        string EntranceLine3(WrestlerView v)
        {
            var tags = _opts.EntranceTaglines;
            if (tags != null && v.Slot < tags.Length && !string.IsNullOrEmpty(tags[v.Slot])) return tags[v.Slot];
            return "Popularity " + v.W.Popularity + "  ·  Finisher: " + v.W.FinisherName;
        }

        void Announce(int team)
        {
            var lead = View(team * 2); var partner = View(team * 2 + 1);
            if (lead == null) return;
            bool tag = partner != null;
            string name = tag ? lead.W.Name + " & " + partner.W.Name : lead.W.Name;
            float pop = tag ? (lead.W.Popularity + partner.W.Popularity) * 0.5f : lead.W.Popularity;
            float pop01 = Mathf.Clamp01(pop / 100f);
            var accent = lead.Look != null ? lead.Look.Primary : (team == 0 ? UiKit.TeamA : UiKit.TeamB);
            _hud.ShowEntranceCard(name.ToUpperInvariant(), EntranceLine2(lead), tag ? "Tag team  ·  " + EntranceLine3(lead) : EntranceLine3(lead), accent);
            if (!_opts.KeepMusicThroughEntrances)
            {
                if (team == _opts.RivalTeam) Music.PlayRivalEntrance(); // The Rival: the Showdown song's climax, heard again at the end
                else Music.PlayEntrance(lead.W.Archetype); // their own entrance song (procedural sting: _audio.Theme)
            }
            float strength = Mathf.Lerp(Balance.EntrancePopMin, Balance.EntrancePopMax, pop01);
            _audio.Roar(strength);
            _arena.Pop(strength);
            _entranceCrowd = Mathf.Lerp(Balance.EntranceCrowdMin, Balance.EntranceCrowdMax, pop01);
            _pixArena?.SetTitantron(accent);
            if (_cfg.Tier >= 3 && _pfx != null)
            {
                // Pyro at the stage.
                foreach (int dx in new[] { -34, -12, 12, 34 })
                    _pfx.Spawn(PixelFxKind.BigSpark, new Vector3(PixelLayout.WorldX(Balance.PixelCurtainX + dx), PixelLayout.WorldY(Balance.PixelCurtainY - 4), 0f));
                _cam.Shake(Balance.ShakeLight);
            }
            string from = string.IsNullOrEmpty(lead.W.Hometown) ? "" : ", from " + lead.W.Hometown;
            _hud.AddCommentary((team == _opts.PlayerTeam ? "And now" : "Making their way to the ring") + from + ": " + name + "!", team == _opts.PlayerTeam ? UiKit.Gold : (Color?)null);
        }

        /// <summary>Tonight nobody waits for the bell: the entrances stop short of it and the attack comes first.</summary>
        bool _ambushFirst;

        IEnumerator EntranceSequence()
        {
            var tl = EntranceTimeline.Build(_opts.PlayerTeam, _cfg.IsTag);
            _inEntrance = true; _skipEntrance = false;
            _hud.SetEntranceMode(true);
            _hud.ShowControls(true);
            var announced = new bool[2];
            float frame = 0f;
            for (int i = 0; i < 4; i++) if (_views[i] != null) { _views[i].Anim.Visible = false; _views[i].Anim.WalkTarget = null; }
            DressLead(true);
            ApplyEntranceFrame(tl, 0);

            while (frame < (_ambushFirst ? tl.BellFrame : tl.TotalFrames) && !_skipEntrance && !_skipRequested)
            {
                frame += Time.deltaTime * Balance.AnimFramesPerSecond * PlayRate;
                int f = Mathf.Min((int)frame, tl.TotalFrames);
                for (int k = 0; k < 2; k++)
                {
                    int team = tl.Order[k];
                    if (!announced[team] && f >= tl.TeamStart[team]) { announced[team] = true; Announce(team); }
                }
                ApplyEntranceFrame(tl, f);
                if (!_bellRung && !_ambushFirst && f >= tl.BellFrame)
                {
                    _bellRung = true;
                    DressLead(false);
                    _hud.HideEntranceCard();
                    _audio.RingBell();
                }
                yield return null;
            }
            EndEntrance(tl);
        }

        void ApplyEntranceFrame(EntranceTimeline tl, int f)
        {
            Vector2? focus = null;
            int focusStart = -1;
            _entranceRopes.Clear();
            for (int slot = 0; slot < 4; slot++)
            {
                var v = _views[slot];
                if (v == null) continue;
                var s = tl.Sample(f, v.Team, slot % 2);
                var a = v.Anim;
                a.Visible = s.Visible;
                a.SpriteOverride = s.Sprite;
                a.Facing = s.Facing;
                a.Depth = s.Depth;
                if (s.Rope != null) _entranceRopes.Add(new RopeFlex(s.Rope, s.RopeAt, s.RopeAmount));
                a.HomeX = PixelLayout.WorldX(s.Sx); a.BaseY = PixelLayout.WorldY(s.Sy);
                a.Core.RootX = 0f;
                a.MinX = float.NegativeInfinity; a.MaxX = float.PositiveInfinity;
                bool onApron = slot % 2 == 1 && (s.Step == EntranceStep.StepOut || s.Step == EntranceStep.CornerPose || s.Done);
                a.SetSortingBase(onApron ? Balance.PixelPartnerOrder : s.Sy > Balance.PixelRingFrontY ? 700 : 120 + slot * 10);
                // Follow whoever entered most recently and is still walking.
                if (s.Visible && !s.Done && tl.TeamStart[v.Team] >= focusStart)
                {
                    focusStart = tl.TeamStart[v.Team];
                    focus = new Vector2(s.Sx, s.Sy - Balance.PixelCameraFeetBias);
                }
            }
            _pixArena?.SetRopes(_entranceRopes);
            if (_pixel) _cam.FocusPx = focus ?? new Vector2(Balance.PixelRingCenterX, Balance.PixelFeetY - Balance.PixelCameraFeetBias);
        }

        /// <summary>The robe on for the walk, off for the bell.</summary>
        void DressLead(bool robe)
        {
            var v = _opts.Robe ? _views[_opts.PlayerTeam * 2] : null;
            if (v?.Anim.Pixel == null) return;
            var look = PixelSprites.LookFrom(v.Look, v.W.Archetype, v.W.Name);
            v.Anim.Pixel.Wear(robe ? look.InRobe() : look);
        }

        void EndEntrance(EntranceTimeline tl)
        {
            DressLead(false);
            for (int slot = 0; slot < 4; slot++)
            {
                var v = _views[slot];
                if (v == null) continue;
                var a = v.Anim;
                a.SpriteOverride = null; a.Visible = true; a.LiftPx = 0; a.ShowShadow = true;
                if (slot == _legal[v.Team])
                {
                    PutInRing(v, PixelLayout.WorldX(EntranceTimeline.FinalX(v.Team, 0)));
                    a.Facing = EntranceTimeline.CenterFacing(v.Team);
                }
                else PutOnApron(v);
                v.Core.SetPose(PoseNames.Idle);
            }
            _hud.HideEntranceCard();
            _hud.SetEntranceMode(false);
            _hud.ShowControls(true);
            if (!_bellRung && !_ambushFirst) { _bellRung = true; _audio.RingBell(); }
            _inEntrance = false;
            // Skipped, everything is put where the bell finds it; watched to the end, he walks there himself.
            if (_skipEntrance || _skipRequested || _ambushFirst) PlaceReferee();
            _skipEntrance = false;
        }
    }
}
