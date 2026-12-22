using System;
using System.Collections.Generic;
using Ringside;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace PixelPreview
{
    /// <summary>
    /// Headless stand-in for MatchDirector's pixel path: real PoseAnimatorCore + AnimationStage + move data,
    /// the same grapple lock, sprite choice (DisplayPoseName + secondary motion), whole-pixel positions,
    /// hit-stop shake, follow camera and fx. Captures frames for the preview GIF.
    /// </summary>
    sealed class MatchPreview
    {
        public sealed class W
        {
            public PoseAnimatorCore Core;
            public Dictionary<string, PixelCanvas> Sprites, Flash = new Dictionary<string, PixelCanvas>();
            public float HomePx; public float FeetY = Balance.PixelFeetY;
            public int Facing = 1, Lift, FlashLeft;
            public string Override; public bool Shadow = true, Visible = true;
            public string LastBase; public long Held; public int Order;
            public float KnockLeft; public int KnockFrames;
            public PixelPath Path; public int PathFrame;
            /// <summary>Waiting tag partner on the apron: 0 = hand on the rope, 1 = reaching for the tag, 2 = clapping.</summary>
            public bool Partner; public int Mood;
            /// <summary>Facing in depth (front / back view).</summary>
            public PixelDepth Depth;
            public float FeetPx => HomePx + Core.RootX * Facing * Balance.PixelMotionScale * Balance.PixelPPU;
        }

        sealed class Fx { public PixelCanvas[] Frames; public int Hold, Age; public float X, Y; }

        public readonly AnimationDatabase Db = AnimationDatabase.Default();
        public readonly AnimationStage Stage = new AnimationStage();
        public readonly List<W> Ws = new List<W>();
        readonly List<Fx> _fx = new List<Fx>();
        public PixelArenaLayers Arena;
        public readonly PixelFollowCamera Cam = new PixelFollowCamera();
        public readonly List<PixelCanvas> Frames = new List<PixelCanvas>();
        public Rgba Titan = Rgba.Hex(0x9C1420);
        int _nudge, _shakePx, _crowdFrame, _barShake; long _frame;
        W _lockAtk, _lockDef; bool _lockEngaged; string _lockMove; bool _lockLanded;
        public int RefCount;
        /// <summary>Rope contacts this frame (paths add theirs; scripts may add more before a Step).</summary>
        public readonly List<RopeFlex> Ropes = new List<RopeFlex>();
        /// <summary>Extra rope contacts held by a script (kept across frames until cleared).</summary>
        public readonly List<RopeFlex> ExtraRopes = new List<RopeFlex>();
        readonly Random _rng = new Random(5);
        /// <summary>The referee (null: none), his sprites, a running pin count and the count banner at the top.</summary>
        public RefereeBrain Ref;
        Dictionary<string, PixelCanvas> _refSprites;
        public PinCount Count;
        public string Banner; public int BannerLeft;

        public void AddReferee(float x, float y, int facing = 1)
        {
            Ref = new RefereeBrain();
            _refSprites = PixelRefereePoses.PaintAll();
            Ref.Place(x, y, facing);
        }

        static bool OverMat(W w) => w.Visible && !w.Partner && w.FeetY >= Balance.PixelRingBackY && w.FeetY <= Balance.PixelRingFrontY
                                    && Math.Abs(w.FeetPx - Balance.PixelRingCenterX) <= PixelLayout.MatHalfAt(w.FeetY);

        void TickReferee()
        {
            if (Ref == null) return;
            for (int i = 0; i < 4; i++)
            {
                if (i >= Ws.Count) { Ref.SetBody(i, false, 0, 0); continue; }
                var w = Ws[i];
                Ref.SetBody(i, OverMat(w), (float)Math.Round(w.FeetPx), w.FeetY, w.Lift);
            }
            Ref.Tick();
            if (Count != null)
            {
                int before = Count.Shown;
                Count.Tick();
                if (Count.Shown != before) { Banner = Count.Shown >= 3 ? "3!" : Count.Shown == 2 && Count.End == PinCountEnd.KickoutAtTwoNine ? "2..." : Count.Shown.ToString(); BannerLeft = 27; }
            }
        }

        public W Add(PixelLook look, float x, int facing)
        {
            var w = new W { Core = new PoseAnimatorCore(Db.For(look.Archetype)), Sprites = PixelWrestlerPainter.PaintAll(look), HomePx = x, Facing = facing };
            Stage.Add(w.Core); Ws.Add(w);
            return w;
        }

        public void Exchange(W atk, W def, string move, bool lockGrapple, bool landed = true, MoveSequence seqOverride = null)
        {
            atk.HomePx = atk.FeetPx; atk.Core.RootX = 0;
            var seq = seqOverride ?? Db.Moves.Move(move);
            int hs = move == "Finisher" ? Balance.HitStopFramesFinisher : move == "Slam" || move == "Dropkick" || move == "Plancha" || move == "Apron Suplex" ? Balance.HitStopFramesHeavy : move == "Punch" ? Balance.HitStopFramesLight : Balance.HitStopFrames;
            var sell = landed ? Db.Moves.Sell(seq.Sell) : null;
            if (ExtraMoves.TargetDown(move)) sell = GroundSell.ForDowned(sell);
            var ex = Stage.PlayExchange(atk.Core, def.Core, seq, sell, landed, hs);
            ex.Tag = (atk, def, seq);
            if (lockGrapple) { _lockAtk = atk; _lockDef = def; _lockEngaged = false; _lockMove = move; _lockLanded = landed; }
        }

        /// <summary>Stage a move like the director: its set-up (whip, climb, run...), then the exchange with its flight paths.</summary>
        public void PlayMove(W atk, W def, string sequence, bool landed = true)
        {
            atk.HomePx = atk.FeetPx; atk.Core.RootX = 0; def.HomePx = def.FeetPx; def.Core.RootX = 0;
            var seq = Db.Moves.Move(sequence);
            var plan = MoveChoreo.Plan(ExtraMoves.SetupFor(sequence), seq, atk.FeetPx, atk.FeetY, def.FeetPx, def.FeetY, landed, ExtraMoves.TargetDown(sequence));
            if (plan.DefPose != null) def.Core.SetPose(plan.DefPose);
            if (plan.AtkSetup != null) Go(atk, plan.AtkSetup);
            if (plan.DefSetup != null) Go(def, plan.DefSetup);
            Step(plan.ExchangeAt);
            if (plan.Setup == MoveSetup.None || plan.AtkDuring != null || plan.Setup == MoveSetup.Grounded) atk.Facing = plan.Facing;
            if (plan.Setup == MoveSetup.None) def.Facing = -plan.Facing;
            bool rest = sequence == "Grapple" || MoveVariants.Options("Grapple").Contains(sequence);
            Exchange(atk, def, sequence, (landed || rest) && PixelGrapplePairs.IsGrappleMove(seq), landed);
            if (plan.AtkDuring != null) Go(atk, plan.AtkDuring);
            if (plan.DefDuring != null) Go(def, plan.DefDuring);
        }

        /// <summary>A link of an exchange (MatchDirector.Sequences): the runner comes back off the ropes first when
        /// <paramref name="ropeRunIn"/>, then the move plays with no other set-up and no reset to neutral.</summary>
        public void PlayLink(W atk, W def, string sequence, bool landed = true, bool ropeRunIn = false, bool sustain = false)
        {
            atk.HomePx = atk.FeetPx; atk.Core.RootX = 0; def.HomePx = def.FeetPx; def.Core.RootX = 0;
            var seq = Db.Moves.Move(sequence);
            int dir = def.FeetPx >= atk.FeetPx ? 1 : -1;
            if (ropeRunIn)
            {
                var plan = MoveChoreo.RopeRunIn(seq, atk.FeetPx, atk.FeetY, def.FeetPx, dir);
                Go(atk, plan.AtkSetup); Go(def, plan.DefSetup);
                Step(plan.ExchangeAt);
            }
            atk.Facing = dir; def.Facing = -dir;
            // sustain: a hold that is not the end of its exchange stays on until the next link (MatchDirector.SeqSustain)
            if (sustain) seq = ExtraMoves.HoldLoop(seq, Balance.SeqHoldLoopFrames);
            Exchange(atk, def, sequence, landed && PixelGrapplePairs.IsGrappleMove(seq), landed, seq);
        }

        /// <summary>Drop a lazy path where its body stands now (the next link starts from there).</summary>
        public void Release(W w)
        {
            if (w.Path == null) return;
            var s = w.Path.Sample(w.PathFrame);
            if (s.Active && !s.Done) { w.HomePx = s.X; w.FeetY = s.Y; }
            w.Path = null; w.Override = null; w.Lift = 0;
        }

        /// <summary>The rope-run hub alone: the runner rebounds and comes back toward the man waiting with <paramref name="sequence"/>.</summary>
        public void RunIn(W atk, W runner, string sequence)
        {
            var seq = Db.Moves.Move(sequence);
            int dir = runner.FeetPx >= atk.FeetPx ? 1 : -1;
            var plan = MoveChoreo.RopeRunIn(seq, atk.FeetPx, atk.FeetY, runner.FeetPx, dir);
            Go(atk, plan.AtkSetup); Go(runner, plan.DefSetup);
            Step(plan.ExchangeAt);
            atk.Facing = dir;
        }

        /// <summary>A countered attempt: plays to just before its hit frame, then the hit-stop freeze.</summary>
        public void Interrupt(W atk, W def, string sequence)
        {
            atk.HomePx = atk.FeetPx; atk.Core.RootX = 0;
            var seq = Db.Moves.Move(sequence);
            int dir = def.FeetPx >= atk.FeetPx ? 1 : -1;
            atk.Facing = dir;
            Stage.PlayExchange(atk.Core, def.Core, seq, null, false, 0);
            int cut = Math.Max(1, seq.HitFrame - Balance.SeqInterruptLeadFrames);
            for (int i = 0; i < 120 && atk.Core.Current == seq && atk.Core.SequenceFrame < cut; i++) Step(1);
            Stage.TriggerHitStop(Balance.SeqCounterHitStopFrames);
            Step(Balance.SeqCounterHitStopFrames + 1);
            atk.Core.Stop();
        }

        /// <summary>Step until <paramref name="w"/> is done playing (or max frames), without waiting for the other man.</summary>
        public void Until(W w, int max = 200)
        {
            for (int i = 0; i < max && (w.Core.IsPlaying || w.Path != null); i++) Step(1);
        }

        public void Go(W w, PixelPath p) { w.Path = p; w.PathFrame = 0; w.KnockFrames = 0; w.KnockLeft = 0; }

        /// <summary>Step until nobody is playing or travelling (or <paramref name="max"/> frames).</summary>
        public void Settle(int max = 240)
        {
            for (int i = 0; i < max; i++)
            {
                bool busy = false;
                foreach (var w in Ws) if (w.Core.IsPlaying || w.Path != null) busy = true;
                if (!busy) return;
                Step(1);
            }
        }

        void ApplyPaths()
        {
            foreach (var w in Ws)
            {
                if (w.Path == null) continue;
                var s = w.Path.Sample(w.PathFrame);
                if (!s.Active) continue;
                w.KnockFrames = 0; w.Core.RootX = 0;
                w.HomePx = s.X; w.FeetY = s.Y; w.Lift = s.Lift; w.Shadow = true;
                w.Override = s.Done ? null : s.Sprite;
                w.Depth = s.Depth;
                if (s.Face != 0) w.Facing = s.Face;
                if (s.Rope != null && !s.Done) Ropes.Add(new RopeFlex(s.Rope, s.Rope.Side == RopeSide.Front || s.Rope.Side == RopeSide.Back ? s.X : s.Y, s.RopeAmount));
                if (s.Done) { w.Path = null; w.Lift = 0; }
            }
        }

        public MatchPreview()
        {
            MovesPreview.UseMotionAssets();
            Stage.OnImpact += ex =>
            {
                var (atk, def, seq) = ((W, W, MoveSequence))ex.Tag;
                if (!ex.Landed)
                {
                    if (seq.Name == "Plancha") { Spawn(PixelFxKind.Dust, atk.FeetPx, atk.FeetY - 2); atk.Core.Play(Db.Moves.Sell(SellNames.Knockdown)); atk.FlashLeft = 2; _shakePx = 3; _nudge = 2; }
                    return;
                }
                if (seq.Name == "Grapple") return; // lock-up: hands on, no strike fx
                if (seq.Name == "Barricade Whip")
                {
                    _barShake = Balance.PixelBarricadeShakeFrames;
                    Spawn(PixelFxKind.BigSpark, def.FeetPx, def.FeetY - 20);
                    Spawn(PixelFxKind.Sweat, def.FeetPx, def.FeetY - 26);
                    def.FlashLeft = Balance.PixelWhiteFlashFrames; _shakePx = 3; _nudge = 1;
                    return;
                }
                bool slam = seq.Sell == SellNames.Slammed || seq.Sell == SellNames.SlammedLong;
                bool heavy = seq.Sell != SellNames.Light;
                if (slam)
                {
                    Spawn(PixelFxKind.Dust, def.FeetPx, def.FeetY - 2);
                    Spawn(PixelFxKind.BigSpark, def.FeetPx, def.FeetY - 8);
                    _nudge = 2;
                }
                else
                {
                    Spawn(heavy ? PixelFxKind.BigSpark : PixelFxKind.Spark, def.FeetPx - atk.Facing * 5, def.FeetY - 26);
                    if (heavy) Spawn(PixelFxKind.Sweat, def.FeetPx, def.FeetY - 32);
                    float kb = seq.Sell == SellNames.Light ? Balance.KnockbackLight : seq.Sell == SellNames.Medium ? Balance.KnockbackMedium : seq.Sell == SellNames.Heavy ? Balance.KnockbackHeavy : 0;
                    def.KnockLeft = atk.Facing * kb * Balance.PixelKnockbackScale * Balance.PixelPPU; def.KnockFrames = Balance.KnockbackFrames;
                }
                if (heavy) def.FlashLeft = Balance.PixelWhiteFlashFrames;
                _shakePx = heavy ? 3 : 1;
            };
        }

        public void SpawnFx(PixelFxKind k, float x, float y) => Spawn(k, x, y);

        void Spawn(PixelFxKind k, float x, float y) => _fx.Add(new Fx { Frames = PixelFxPainter.Frames(k), Hold = PixelFxPainter.HoldFrames(k), X = x, Y = y });

        /// <summary>Advance one 60 fps frame; capture every <paramref name="every"/>th.</summary>
        public void Step(int frames, int every = 2)
        {
            for (int i = 0; i < frames; i++)
            {
                _frame++;
                bool moved = Stage.Step();
                if (moved)
                {
                    foreach (var w in Ws)
                    {
                        if (w.KnockFrames > 0)
                        {
                            float st = w.KnockLeft * (2f / (w.KnockFrames + 1)); w.HomePx += st; w.KnockLeft -= st; w.KnockFrames--;
                            if (w.KnockFrames == 0) { w.HomePx += w.KnockLeft; w.KnockLeft = 0; }
                        }
                        w.Held++;
                        if (w.FlashLeft > 0) w.FlashLeft--;
                        if (w.Path != null) w.PathFrame++;
                    }
                    if (_barShake > 0) _barShake--;
                    TickReferee();
                    if (BannerLeft > 0) BannerLeft--;
                    for (int k = _fx.Count - 1; k >= 0; k--) { _fx[k].Age++; if (_fx[k].Age / _fx[k].Hold >= _fx[k].Frames.Length) _fx.RemoveAt(k); }
                }
                UpdateLock();
                Ropes.Clear();
                ApplyPaths();
                if (_frame % 20 == 0) _crowdFrame++;
                if (_frame % every == 0) Frames.Add(Render());
                if (_shakePx > 0 && _frame % 3 == 0) _shakePx--;
                if (_nudge > 0 && _frame % 2 == 0) _nudge = 0;
            }
        }

        void UpdateLock()
        {
            if (_lockAtk == null) return;
            string shown = PixelMotionLibrary.Active != null ? SpriteOf(_lockAtk) : PixelPoseMap.SpriteFor(_lockAtk.Core.DisplayPoseName);
            if (!_lockAtk.Core.IsPlaying || !PixelGrapplePairs.TryGet(shown, out var pair))
            {
                if (_lockEngaged || !_lockAtk.Core.IsPlaying)
                {
                    _lockDef.Override = null; _lockDef.Lift = 0; _lockDef.Shadow = true;
                    if (_lockMove == "Grapple")
                    {
                        // The lock-up breaks with a shove: the loser is pushed off and staggers.
                        var loser = _lockLanded ? _lockDef : _lockAtk; var winner = loser == _lockDef ? _lockAtk : _lockDef;
                        int away = loser.HomePx >= winner.HomePx ? 1 : -1;
                        loser.KnockLeft = away * Balance.PixelLockupShove * Balance.PixelPPU; loser.KnockFrames = Balance.KnockbackFrames;
                        loser.Core.Play(Db.Moves.Sell(SellNames.Light));
                    }
                    _lockAtk = null;
                }
                return;
            }
            _lockEngaged = true;
            PixelGrapplePairs.Place(pair, (float)Math.Round(_lockAtk.FeetPx), _lockAtk.Facing, out float dx, out int df);
            _lockDef.KnockFrames = 0; _lockDef.HomePx = dx; _lockDef.Core.RootX = 0; _lockDef.Facing = df;
            _lockDef.Override = pair.Defender; _lockDef.Lift = pair.Lift + _lockAtk.Lift; _lockDef.Shadow = pair.Lift <= 0 && !pair.Carried;
            _lockDef.Order = pair.DefenderInFront ? 2 : 0; _lockAtk.Order = 1;
        }

        public string SpriteOf(W w)
        {
            if (w.Override != null) return w.Override;
            if (w.Partner && !w.Core.IsPlaying)
                return w.Mood == 1 ? ((_frame / Balance.PixelPartnerReachStepFrames) % 2 == 0 ? PixelPoseMap.ApronReach : PixelPoseMap.ApronWait)
                     : w.Mood == 2 ? ((_frame / Balance.PixelPartnerClapStepFrames) % 2 == 0 ? PixelPoseMap.ApronClap : PixelPoseMap.ApronClapB)
                     : PixelPoseMap.ApronWait;
            string b = w.Core.DisplayPoseName;
            if (b != w.LastBase) { w.LastBase = b; w.Held = 0; }
            return PixelPoseMap.Animate(PixelPoseMap.SpriteFor(b), w.Held);
        }

        public PixelCanvas Render(Vector2Focus? focus = null)
        {
            var vis = Ws.FindAll(w => w.Visible && !w.Partner);
            if (vis.Count == 0) vis = Ws.FindAll(w => w.Visible);
            float fx = Balance.PixelRingCenterX, fy = Balance.PixelFeetY - Balance.PixelCameraFeetBias;
            if (focus.HasValue) { fx = focus.Value.X; fy = focus.Value.Y; }
            else if (vis.Count >= 2) { fx = (vis[0].FeetPx + vis[1].FeetPx) / 2f; fy = (vis[0].FeetY + vis[1].FeetY) / 2f - Balance.PixelCameraFeetBias; }
            if (!focus.HasValue && Ref != null && Ref.WantsFraming) Ref.KeepInView(ref fx, ref fy);
            Cam.Update(fx, fy, 1f / 60f);
            int bdy = _barShake > 0 ? ((_barShake / 2) % 2 == 0 ? (_barShake > Balance.PixelBarricadeShakeFrames / 2 ? Balance.PixelBarricadeShakePx : 1) : -1) : 0;
            var sc = new Scene { Arena = Arena, CrowdFrame = _crowdFrame, TitantronTint = Titan, BarricadeDy = bdy, RefCount = RefCount };
            sc.Ropes = new List<RopeFlex>(Ropes); sc.Ropes.AddRange(ExtraRopes);
            sc.CamX = Cam.X + (_shakePx > 0 ? _rng.Next(-_shakePx, _shakePx + 1) : 0);
            sc.CamY = Cam.Y + _nudge;
            sc.CamX = Math.Max(-Balance.PixelViewPanX, Math.Min(Balance.PixelViewPanX, sc.CamX));
            sc.CamY = Math.Max(-Balance.PixelViewPanY, Math.Min(Balance.PixelViewPanY, sc.CamY));
            foreach (var w in Ws.FindAll(x => x.Visible))
            {
                string spr = PixelDirections.Directional(SpriteOf(w), w.Depth);
                if (!w.Sprites.ContainsKey(spr)) spr = SpriteOf(w);
                var canvas = w.Sprites[spr];
                if (w.FlashLeft > 0) { if (!w.Flash.TryGetValue(spr, out var f)) w.Flash[spr] = f = PixelWrestlerPainter.WhiteSilhouette(canvas); canvas = f; }
                int shake = (int)Math.Max(-3, Math.Min(3, Math.Round(w.Core.ShakeOffset * Balance.PixelDefenderShakePxPerUnit)));
                if (shake == 0 && Math.Abs(w.Core.ShakeOffset) > 1e-4f) shake = w.Core.ShakeOffset > 0 ? 1 : -1;
                sc.Actors.Add(new Scene.Actor { Sprite = canvas, Sx = (float)Math.Round(w.FeetPx) + shake, Sy = w.FeetY - w.Lift, Flip = w.Facing < 0, Shadow = w.Shadow, ShadowY = w.FeetY, Order = w.Partner ? 5 : w.Order, Front = w.FeetY > Balance.PixelOutsideSortY });
            }
            if (Ref != null)
            {
                float sum = 0; int n = 0;
                foreach (var w in Ws) if (OverMat(w)) { sum += w.FeetY; n++; }
                int order = n > 0 && Ref.Y < sum / n - 0.5f ? -1 : 4;
                var spr = _refSprites.TryGetValue(Ref.Sprite, out var rc) ? rc : _refSprites[PixelRefereePoses.Idle];
                sc.Actors.Add(new Scene.Actor { Sprite = spr, Sx = (float)Math.Round(Ref.X), Sy = (float)Math.Round(Ref.Y) - Ref.Lift, ShadowY = (float)Math.Round(Ref.Y), Flip = Ref.Facing < 0, Shadow = true, Order = order, Front = Ref.Y > Balance.PixelOutsideSortY });
            }
            foreach (var f in _fx) sc.Fx.Add(new Scene.Actor { Sprite = f.Frames[Math.Min(f.Frames.Length - 1, f.Age / f.Hold)], Sx = f.X, Sy = f.Y });
            var frame = sc.Render();
            if (BannerLeft > 0 && Banner != null)
            {
                var g = PixelGlyphs.Paint(Banner, 3, Banner.StartsWith("3") ? Rgba.Hex(0xF2C230) : Rgba.Hex(0xF4F4F8), Rgba.Hex(0x140E1C));
                frame.Draw(g, Balance.PixelViewWidth / 2 - g.Width / 2, 30);
            }
            return frame;
        }
    }

    struct Vector2Focus { public float X, Y; public Vector2Focus(float x, float y) { X = x; Y = y; } }
}
