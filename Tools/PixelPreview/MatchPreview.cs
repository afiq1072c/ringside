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
        int _nudge, _shakePx, _crowdFrame; long _frame;
        W _lockAtk, _lockDef; bool _lockEngaged;
        readonly Random _rng = new Random(5);

        public W Add(PixelLook look, float x, int facing)
        {
            var w = new W { Core = new PoseAnimatorCore(Db.For(look.Archetype)), Sprites = PixelWrestlerPainter.PaintAll(look), HomePx = x, Facing = facing };
            Stage.Add(w.Core); Ws.Add(w);
            return w;
        }

        public void Exchange(W atk, W def, string move, bool lockGrapple)
        {
            atk.HomePx = atk.FeetPx; atk.Core.RootX = 0;
            var seq = Db.Moves.Move(move);
            int hs = move == "Finisher" ? Balance.HitStopFramesFinisher : move == "Slam" || move == "Dropkick" ? Balance.HitStopFramesHeavy : move == "Punch" ? Balance.HitStopFramesLight : Balance.HitStopFrames;
            var ex = Stage.PlayExchange(atk.Core, def.Core, seq, Db.Moves.Sell(seq.Sell), true, hs);
            ex.Tag = (atk, def, seq);
            if (lockGrapple) { _lockAtk = atk; _lockDef = def; _lockEngaged = false; }
        }

        public MatchPreview()
        {
            Stage.OnImpact += ex =>
            {
                var (atk, def, seq) = ((W, W, MoveSequence))ex.Tag;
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
                    }
                    for (int k = _fx.Count - 1; k >= 0; k--) { _fx[k].Age++; if (_fx[k].Age / _fx[k].Hold >= _fx[k].Frames.Length) _fx.RemoveAt(k); }
                }
                UpdateLock();
                if (_frame % 20 == 0) _crowdFrame++;
                if (_frame % every == 0) Frames.Add(Render());
                if (_shakePx > 0 && _frame % 3 == 0) _shakePx--;
                if (_nudge > 0 && _frame % 2 == 0) _nudge = 0;
            }
        }

        void UpdateLock()
        {
            if (_lockAtk == null) return;
            string shown = PixelPoseMap.SpriteFor(_lockAtk.Core.DisplayPoseName);
            if (!_lockAtk.Core.IsPlaying || !PixelGrapplePairs.TryGet(shown, out var pair))
            {
                if (_lockEngaged || !_lockAtk.Core.IsPlaying) { _lockDef.Override = null; _lockDef.Lift = 0; _lockDef.Shadow = true; _lockAtk = null; }
                return;
            }
            _lockEngaged = true;
            PixelGrapplePairs.Place(pair, (float)Math.Round(_lockAtk.FeetPx), _lockAtk.Facing, out float dx, out int df);
            _lockDef.KnockFrames = 0; _lockDef.HomePx = dx; _lockDef.Core.RootX = 0; _lockDef.Facing = df;
            _lockDef.Override = pair.Defender; _lockDef.Lift = pair.Lift; _lockDef.Shadow = pair.Lift <= 0;
            _lockDef.Order = pair.DefenderInFront ? 2 : 0; _lockAtk.Order = 1;
        }

        public string SpriteOf(W w)
        {
            if (w.Override != null) return w.Override;
            string b = w.Core.DisplayPoseName;
            if (b != w.LastBase) { w.LastBase = b; w.Held = 0; }
            return PixelPoseMap.Animate(PixelPoseMap.SpriteFor(b), w.Held);
        }

        public PixelCanvas Render(Vector2Focus? focus = null)
        {
            var vis = Ws.FindAll(w => w.Visible);
            float fx = Balance.PixelRingCenterX, fy = Balance.PixelFeetY - Balance.PixelCameraFeetBias;
            if (focus.HasValue) { fx = focus.Value.X; fy = focus.Value.Y; }
            else if (vis.Count >= 2) { fx = (vis[0].FeetPx + vis[1].FeetPx) / 2f; fy = (vis[0].FeetY + vis[1].FeetY) / 2f - Balance.PixelCameraFeetBias; }
            Cam.Update(fx, fy, 1f / 60f);
            var sc = new Scene { Arena = Arena, CrowdFrame = _crowdFrame, TitantronTint = Titan };
            sc.CamX = Cam.X + (_shakePx > 0 ? _rng.Next(-_shakePx, _shakePx + 1) : 0);
            sc.CamY = Cam.Y + _nudge;
            sc.CamX = Math.Max(-Balance.PixelArenaMarginX, Math.Min(Balance.PixelArenaMarginX, sc.CamX));
            sc.CamY = Math.Max(-Balance.PixelArenaMarginY, Math.Min(Balance.PixelArenaMarginY, sc.CamY));
            foreach (var w in vis)
            {
                string spr = SpriteOf(w);
                var canvas = w.Sprites[spr];
                if (w.FlashLeft > 0) { if (!w.Flash.TryGetValue(spr, out var f)) w.Flash[spr] = f = PixelWrestlerPainter.WhiteSilhouette(canvas); canvas = f; }
                int shake = (int)Math.Max(-3, Math.Min(3, Math.Round(w.Core.ShakeOffset * Balance.PixelDefenderShakePxPerUnit)));
                if (shake == 0 && Math.Abs(w.Core.ShakeOffset) > 1e-4f) shake = w.Core.ShakeOffset > 0 ? 1 : -1;
                sc.Actors.Add(new Scene.Actor { Sprite = canvas, Sx = (float)Math.Round(w.FeetPx) + shake, Sy = w.FeetY - w.Lift, Flip = w.Facing < 0, Shadow = w.Shadow, ShadowY = w.FeetY, Order = w.Order });
            }
            foreach (var f in _fx) sc.Fx.Add(new Scene.Actor { Sprite = f.Frames[Math.Min(f.Frames.Length - 1, f.Age / f.Hold)], Sx = f.X, Sy = f.Y });
            return sc.Render();
        }
    }

    struct Vector2Focus { public float X, Y; public Vector2Focus(float x, float y) { X = x; Y = y; } }
}
