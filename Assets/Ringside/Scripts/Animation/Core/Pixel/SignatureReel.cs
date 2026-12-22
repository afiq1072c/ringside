using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>One wrestler's signature move for the video screen: who does it, to whom, and what it is called.</summary>
    public sealed class SignatureShot
    {
        public PixelLook Attacker, Defender;
        /// <summary>Animation sequence id (<see cref="SignatureMoves.AnimFor(WrestlerSnapshot)"/>), the same one the match plays.</summary>
        public string Sequence;
        public string Wrestler, MoveName;
        /// <summary>From the blue corner: he works from the right.</summary>
        public bool Right;
    }

    /// <summary>
    /// A signature move acted by the match wrestlers in the match arena, seen by a camera close enough for a small video
    /// screen. It runs the same pieces as the match (PoseAnimatorCore, AnimationStage, MoveChoreo, PixelGrapplePairs) on
    /// the 60 fps frame clock, so what plays here is what the move looks like in the fight. Pure C#; sprites are painted
    /// when first shown.
    /// </summary>
    public sealed class SignatureClip
    {
        /// <summary>The picture at most, and for moves that stay low and close together (shown larger, on the same screen).</summary>
        public const int Width = 176, Height = 88, CloseWidth = 132, CloseHeight = 66;
        static readonly HashSet<string> CloseMoves = new HashSet<string>
        {
            SignatureMoves.AnimSlam, SignatureMoves.AnimSubmission, SignatureMoves.AnimDropkick, SignatureMoves.AnimLariat, SignatureMoves.AnimSuperkick, SignatureMoves.AnimElbow,
        };
        /// <summary>The size of this clip's picture: the top-left part of the canvas it renders into.</summary>
        public readonly int ViewWidth, ViewHeight;
        /// <summary>Frames of standing off before the move, and of aftermath after it lands.</summary>
        public const int LeadFrames = 26, TailFrames = 100;
        /// <summary>Nothing runs longer than this, whatever the move data says.</summary>
        public const int MaxFrames = 900;

        sealed class Body
        {
            public PoseAnimatorCore Core;
            public PixelLook Look;
            public readonly Dictionary<string, PixelCanvas> Sprites = new Dictionary<string, PixelCanvas>(StringComparer.OrdinalIgnoreCase);
            public float HomeX, FeetY = Balance.PixelFeetY;
            public int Facing = 1, Lift, Flash, Order, KnockFrames, PathFrame;
            public float Knock;
            public string Override, LastBase;
            public long Held;
            public bool Shadow = true;
            public PixelDepth Depth;
            public PixelPath Path;
            public float X => HomeX + Core.RootX * Facing * Balance.PixelMotionScale * Balance.PixelPPU;
        }

        sealed class Fx { public PixelCanvas[] Frames; public int Hold, Age; public float X, Y; }

        static HashSet<string> _names;
        static PixelMotionLibrary _namesFor;
        static PixelCanvas _shadow;

        readonly AnimationDatabase _db;
        readonly AnimationStage _stage = new AnimationStage();
        readonly Body _atk, _def;
        readonly MoveSequence _seq;
        readonly string _name;
        readonly MovePlan _plan;
        readonly List<Fx> _fx = new List<Fx>();
        readonly List<RopeFlex> _ropes = new List<RopeFlex>();
        PixelCanvas _ropesBack, _ropesFront;
        bool _ropesBent = true, _lock, _started, _exchanged;
        int _setup;
        float _camX, _camY; bool _camSet;

        public int Frame { get; private set; }
        /// <summary>The frame the move landed on, or -1 before that.</summary>
        public int ImpactFrame { get; private set; } = -1;
        public bool Done => ImpactFrame >= 0 ? Frame >= ImpactFrame + TailFrames : Frame >= MaxFrames;

        /// <summary>Feet positions in arena pixels (tests and the camera).</summary>
        public float AttackerX => _atk.X;
        public float DefenderX => _def.X;
        /// <summary>Top-left corner of the picture in arena pixels.</summary>
        public int CameraX => (int)Math.Round(_camX);
        public int CameraY => (int)Math.Round(_camY);

        public SignatureClip(SignatureShot shot, AnimationDatabase db)
        {
            _db = db ?? AnimationDatabase.Default();
            _name = shot.Sequence ?? SignatureMoves.AnimSlam;
            _seq = _db.Moves.Move(_name);
            bool close = CloseMoves.Contains(_name);
            ViewWidth = close ? CloseWidth : Width; ViewHeight = close ? CloseHeight : Height;
            int dir = shot.Right ? -1 : 1;
            _atk = Make(shot.Attacker, Balance.PixelRingCenterX - dir * 24, dir);
            _def = Make(shot.Defender, Balance.PixelRingCenterX + dir * 24, -dir);
            _plan = MoveChoreo.Plan(ExtraMoves.SetupFor(_name), _seq, _atk.X, _atk.FeetY, _def.X, _def.FeetY, true, ExtraMoves.TargetDown(_name));
            _stage.OnImpact += _ => Impact();
            Follow(true);
        }

        Body Make(PixelLook look, float x, int facing)
        {
            look = look ?? new PixelLook();
            var b = new Body { Look = look, Core = new PoseAnimatorCore(_db.For(look.Archetype)), HomeX = x, Facing = facing };
            _stage.Add(b.Core);
            return b;
        }

        // ------------------------------------------------------------------ the action

        /// <summary>Advance one 60 fps frame.</summary>
        public void Step()
        {
            Frame++;
            if (!_started && Frame >= LeadFrames)
            {
                _started = true;
                if (_plan.DefPose != null) _def.Core.SetPose(_plan.DefPose);
                if (_plan.AtkSetup != null) Go(_atk, _plan.AtkSetup);
                if (_plan.DefSetup != null) Go(_def, _plan.DefSetup);
            }
            if (_started && !_exchanged && _setup++ >= _plan.ExchangeAt) Exchange();

            if (_stage.Step()) // false: frozen on the hit
            {
                foreach (var b in new[] { _atk, _def })
                {
                    if (b.KnockFrames > 0)
                    {
                        float st = b.Knock * (2f / (b.KnockFrames + 1));
                        b.HomeX += st; b.Knock -= st;
                        if (--b.KnockFrames == 0) { b.HomeX += b.Knock; b.Knock = 0; }
                    }
                    b.Held++;
                    if (b.Flash > 0) b.Flash--;
                    if (b.Path != null) b.PathFrame++;
                }
                for (int i = _fx.Count - 1; i >= 0; i--) if (++_fx[i].Age / _fx[i].Hold >= _fx[i].Frames.Length) _fx.RemoveAt(i);
            }
            Hold();
            _ropes.Clear();
            Travel(_atk); Travel(_def);
            Follow(false);
        }

        static void Go(Body b, PixelPath p) { b.Path = p; b.PathFrame = 0; b.KnockFrames = 0; b.Knock = 0; }

        void Exchange()
        {
            _exchanged = true;
            if (_plan.Setup == MoveSetup.None || _plan.AtkDuring != null || _plan.Setup == MoveSetup.Grounded) _atk.Facing = _plan.Facing;
            if (_plan.Setup == MoveSetup.None) _def.Facing = -_plan.Facing;
            _atk.HomeX = _atk.X; _atk.Core.RootX = 0;
            var sell = _db.Moves.Sell(_seq.Sell);
            if (ExtraMoves.TargetDown(_name)) sell = GroundSell.ForDowned(sell);
            _stage.PlayExchange(_atk.Core, _def.Core, _seq, sell, true, Balance.HitStopFramesHeavy);
            _lock = PixelGrapplePairs.IsGrappleMove(_seq);
            if (_plan.AtkDuring != null) Go(_atk, _plan.AtkDuring);
            if (_plan.DefDuring != null) Go(_def, _plan.DefDuring);
        }

        void Impact()
        {
            ImpactFrame = Frame;
            if (_seq.Sell == ExtraMoves.SellHold) return; // a hold goes on, nothing hits
            bool slam = _seq.Sell == SellNames.Slammed || _seq.Sell == SellNames.SlammedLong;
            if (slam)
            {
                Spawn(PixelFxKind.Dust, _def.X, _def.FeetY - 2);
                Spawn(PixelFxKind.BigSpark, _def.X, _def.FeetY - 8);
            }
            else
            {
                Spawn(PixelFxKind.BigSpark, _def.X - _atk.Facing * 5, _def.FeetY - 26);
                Spawn(PixelFxKind.Sweat, _def.X, _def.FeetY - 32);
                float kb = _seq.Sell == SellNames.Light ? Balance.KnockbackLight : _seq.Sell == SellNames.Medium ? Balance.KnockbackMedium : _seq.Sell == SellNames.Heavy ? Balance.KnockbackHeavy : 0;
                _def.Knock = _atk.Facing * kb * Balance.PixelKnockbackScale * Balance.PixelPPU;
                _def.KnockFrames = Balance.KnockbackFrames;
            }
            _def.Flash = Balance.PixelWhiteFlashFrames;
        }

        void Spawn(PixelFxKind k, float x, float y) => _fx.Add(new Fx { Frames = PixelFxPainter.Frames(k), Hold = Math.Max(1, PixelFxPainter.HoldFrames(k)), X = x, Y = y });

        /// <summary>While the attacker shows a grapple sprite the other man is pinned to its paired frame.</summary>
        void Hold()
        {
            if (!_lock) return;
            if (!_atk.Core.IsPlaying || !PixelGrapplePairs.TryGet(SpriteOf(_atk), out var pair))
            {
                if (_def.Override != null || !_atk.Core.IsPlaying) { _lock = false; _def.Override = null; _def.Lift = 0; _def.Shadow = true; _def.Order = 0; }
                return;
            }
            PixelGrapplePairs.Place(pair, (float)Math.Round(_atk.X), _atk.Facing, out float x, out int facing);
            _def.KnockFrames = 0; _def.HomeX = x; _def.Core.RootX = 0; _def.Facing = facing;
            _def.Override = pair.Defender; _def.Lift = pair.Lift + _atk.Lift; _def.Shadow = pair.Lift <= 0 && !pair.Carried;
            _def.Order = pair.DefenderInFront ? 2 : 0; _atk.Order = 1;
        }

        void Travel(Body b)
        {
            if (b.Path == null) return;
            var s = b.Path.Sample(b.PathFrame);
            if (!s.Active) return;
            b.KnockFrames = 0; b.Core.RootX = 0;
            b.HomeX = s.X; b.FeetY = s.Y; b.Lift = s.Lift; b.Shadow = true;
            b.Override = s.Done ? null : s.Sprite;
            b.Depth = s.Depth;
            if (s.Face != 0) b.Facing = s.Face;
            if (s.Rope != null && !s.Done) _ropes.Add(new RopeFlex(s.Rope, s.Rope.Side == RopeSide.Front || s.Rope.Side == RopeSide.Back ? s.X : s.Y, s.RopeAmount));
            if (s.Done) { b.Path = null; b.Lift = 0; }
        }

        static string SpriteOf(Body b)
        {
            if (b.Override != null) return b.Override;
            string pose = b.Core.DisplayPoseName;
            if (pose != b.LastBase) { b.LastBase = pose; b.Held = 0; }
            return PixelPoseMap.Animate(PixelPoseMap.SpriteFor(pose), b.Held);
        }

        // ------------------------------------------------------------------ the picture

        /// <summary>Keep both bodies in the picture, feet to the top of a lift; when they are too far apart the attacker stays in.</summary>
        void Follow(bool snap)
        {
            const float side = 24f, head = 50f, below = 5f;
            float l = Math.Min(_atk.X, _def.X) - side, r = Math.Max(_atk.X, _def.X) + side;
            float x = (l + r) / 2f - ViewWidth / 2f;
            x = Math.Max(_atk.X + side - ViewWidth, Math.Min(_atk.X - side, x));
            float top = Math.Min(_atk.FeetY - _atk.Lift, _def.FeetY - _def.Lift) - head, bottom = Math.Max(_atk.FeetY, _def.FeetY) + below;
            float y = bottom - ViewHeight;
            if (y > top) y = Math.Max(top, _atk.FeetY - _atk.Lift + 4f - ViewHeight); // a climb or a flight: look up, but keep his boots in
            const int mx = Balance.PixelArenaMarginX, my = Balance.PixelArenaMarginY;
            x = Math.Max(-mx, Math.Min(Balance.PixelRefWidth + mx - ViewWidth, x));
            y = Math.Max(-my, Math.Min(Balance.PixelRefHeight + my - ViewHeight, y));
            if (snap || !_camSet) { _camX = x; _camY = y; _camSet = true; return; }
            _camX += (x - _camX) * 0.14f; _camY += (y - _camY) * 0.14f;
        }

        /// <summary>Draw the current frame into <paramref name="c"/> (<see cref="Width"/> x <see cref="Height"/>; only <see cref="ViewWidth"/> x <see cref="ViewHeight"/> of it is the picture).</summary>
        public void Render(PixelCanvas c, PixelArenaLayers L)
        {
            int ox = -CameraX, oy = -CameraY, lx = ox - Balance.PixelArenaMarginX, ly = oy - Balance.PixelArenaMarginY;
            c.Clear(L.Sky);
            Put(c, L.Background, lx, ly, false, false);
            var mood = ImpactFrame >= 0 ? CrowdMood.Cheer : CrowdMood.Calm;
            if (L.Crowd != null && L.Crowd.Length > 0) Put(c, L.Crowd[Math.Min(L.Crowd.Length - 1, CrowdReactions.FrameIndex(mood, Frame / (ImpactFrame >= 0 ? 12 : 30)))], lx, ly, false, false);
            Put(c, L.RingBack, lx, ly, false, false);
            // Own rope canvases: the arena's are the match's.
            if (_ropesBack == null) { _ropesBack = new PixelCanvas(PixelRopes.Width, PixelRopes.Height); _ropesFront = new PixelCanvas(PixelRopes.Width, PixelRopes.Height); }
            if (_ropesBent || _ropes.Count > 0) PixelRopes.Paint(_ropesBack, _ropesFront, L.RopeColor, L.RopeShade, _ropes);
            _ropesBent = _ropes.Count > 0;
            int rx = PixelRopes.OriginX + ox, ry = PixelRopes.OriginY + oy;
            Put(c, _ropesBack, rx, ry, false, false);
            var under = _shadow ?? (_shadow = PixelWrestlerPainter.Shadow());
            foreach (var b in new[] { _def, _atk }) if (b.Shadow) Put(c, under, (int)Math.Round(b.X) - 11 + ox, (int)b.FeetY - 3 + oy, false, false);
            Body first = _def.Order <= _atk.Order ? _def : _atk, second = first == _def ? _atk : _def;
            Draw(c, first, ox, oy); Draw(c, second, ox, oy);
            Put(c, _ropesFront, rx, ry, false, false);
            Put(c, L.RingFront, lx, ly, false, false);
            if (L.Barricade != null) Put(c, L.Barricade, lx, ly, false, false);
            Put(c, L.Lights, lx, ly, false, false);
            foreach (var f in _fx)
            {
                var s = f.Frames[Math.Min(f.Frames.Length - 1, f.Age / f.Hold)];
                Put(c, s, (int)f.X - s.Width / 2 + ox, (int)f.Y - s.Height / 2 + oy, false, false);
            }
        }

        static void Draw(PixelCanvas c, Body b, int ox, int oy)
        {
            var s = Sprite(b);
            int shake = (int)Math.Max(-Balance.PixelDefenderShakeMaxPx, Math.Min(Balance.PixelDefenderShakeMaxPx, Math.Round(b.Core.ShakeOffset * Balance.PixelDefenderShakePxPerUnit)));
            bool flip = b.Facing < 0;
            Put(c, s, (int)Math.Round(b.X) + shake - (flip ? s.Width - s.OriginX : s.OriginX) + ox, (int)b.FeetY - b.Lift - (s.OriginY + 1) + oy, flip, b.Flash > 0);
        }

        static PixelCanvas Sprite(Body b)
        {
            if (_names == null || _namesFor != PixelMotionLibrary.Active) { _names = PixelWrestlerPainter.AllSpriteNames(); _namesFor = PixelMotionLibrary.Active; }
            string side = SpriteOf(b), name = PixelDirections.Directional(side, b.Depth);
            if (!_names.Contains(name)) name = _names.Contains(side) ? side : PoseNames.Idle;
            if (!b.Sprites.TryGetValue(name, out var s)) b.Sprites[name] = s = PixelWrestlerPainter.Paint(b.Look, name);
            return s;
        }

        /// <summary>Like <see cref="PixelCanvas.Draw"/>, but visits only the part inside the picture: the arena layers are ten times its size.</summary>
        internal static void Put(PixelCanvas c, PixelCanvas s, int x, int y, bool flip, bool white)
        {
            int x0 = Math.Max(0, x), x1 = Math.Min(c.Width, x + s.Width), y0 = Math.Max(0, y), y1 = Math.Min(c.Height, y + s.Height);
            for (int j = y0; j < y1; j++)
            {
                int row = (j - y) * s.Width, to = j * c.Width;
                for (int i = x0; i < x1; i++)
                {
                    var p = s.Pixels[row + (flip ? s.Width - 1 - (i - x) : i - x)];
                    if (p.A == 0) continue;
                    if (white) p = Rgba.White.WithAlpha(p.A);
                    if (p.A == 255) c.Pixels[to + i] = p; else c.Blend(i, j, p);
                }
            }
        }
    }

    /// <summary>
    /// What plays on the video screen: a title card, then each wrestler's signature move in turn (red corner, blue
    /// corner, then their partners), one at a time, for ever.
    /// </summary>
    public sealed class SignatureReel
    {
        public const int Width = SignatureClip.Width, Height = SignatureClip.Height;
        /// <summary>Frames the card holds, and of the coloured wipe that opens each clip.</summary>
        public const int CardFrames = 40, WipeFrames = 14;

        readonly List<SignatureShot> _shots;
        readonly AnimationDatabase _db;
        readonly PixelCanvas _card;
        SignatureClip _clip;
        int _cardLeft = CardFrames;

        /// <summary>The part of the canvas to show, from its top-left corner.</summary>
        public int ViewWidth => _clip != null ? _clip.ViewWidth : Width;
        public int ViewHeight => _clip != null ? _clip.ViewHeight : Height;

        /// <summary>Index of the shot on screen, or -1 for the card.</summary>
        public int Current { get; private set; } = -1;
        public SignatureShot Shot => Current >= 0 ? _shots[Current] : null;
        public IReadOnlyList<SignatureShot> Shots => _shots;
        public SignatureClip Clip => _clip;

        public SignatureReel(List<SignatureShot> shots, AnimationDatabase db, Stakes stakes, MatchStipulation rules)
        {
            _shots = shots; _db = db;
            _card = Card(stakes, rules);
        }

        /// <summary>The playing order: the two leads, then their partners, each against the man opposite.</summary>
        public static List<SignatureShot> ShotsFor(MatchConfig cfg, IList<PixelLook> a, IList<PixelLook> b)
        {
            var shots = new List<SignatureShot>();
            for (int i = 0; i < Math.Max(cfg.TeamA.Count, cfg.TeamB.Count); i++)
            {
                if (i < cfg.TeamA.Count) shots.Add(Make(cfg.TeamA[i], a[i], b[Math.Min(i, b.Count - 1)], false));
                if (i < cfg.TeamB.Count) shots.Add(Make(cfg.TeamB[i], b[i], a[Math.Min(i, a.Count - 1)], true));
            }
            return shots;
        }

        static SignatureShot Make(WrestlerSnapshot w, PixelLook me, PixelLook other, bool right) => new SignatureShot
        { Attacker = me, Defender = other, Sequence = SignatureMoves.AnimFor(w), Wrestler = w.Name, MoveName = SignatureMoves.NameFor(w), Right = right };

        /// <summary>Advance by 60 fps frames.</summary>
        public void Step(int frames = 1)
        {
            for (int i = 0; i < frames && _shots.Count > 0; i++)
            {
                if (_clip == null) { if (--_cardLeft <= 0) Next(); continue; }
                _clip.Step();
                if (_clip.Done) Next();
            }
        }

        /// <summary>Cut to the next clip (after the last one, back to the first).</summary>
        public void Next()
        {
            if (_shots.Count == 0) return;
            Current = (Current + 1) % _shots.Count;
            _clip = new SignatureClip(_shots[Current], _db);
        }

        /// <summary>For Reduce motion: cut to the next clip and stop it just after the move lands.</summary>
        public void NextStill()
        {
            Next();
            while (_clip != null && !_clip.Done && (_clip.ImpactFrame < 0 || _clip.Frame < _clip.ImpactFrame + Balance.HitStopFramesHeavy + 4)) _clip.Step();
        }

        /// <summary>Draw the current frame. <paramref name="arena"/> is asked for only once a clip is on.</summary>
        public void Render(PixelCanvas c, Func<PixelArenaLayers> arena)
        {
            if (_clip == null) { SignatureClip.Put(c, _card, 0, 0, false, false); return; }
            _clip.Render(c, arena());
            if (_clip.Frame >= WipeFrames) return;
            // A slanted band in the corner's colour sweeps off toward the other side.
            var ink = Shot.Right ? Rgba.Hex(0x408CFA) : Rgba.Hex(0xF24D40);
            int w = ViewWidth, h = ViewHeight;
            float edge = _clip.Frame / (float)WipeFrames * (w + h / 2 + 8);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = (Shot.Right ? w - 1 - x : x) + y / 2 - edge;
                    if (d > 0) c.Set(x, y, d < 7 ? Rgba.Hex(0xFFF7EB) : ink);
                }
        }

        /// <summary>The card before the clips: the two corners' colours meeting, with the belt, the clock or a plain "VS" over them.</summary>
        public static PixelCanvas Card(Stakes stakes, MatchStipulation rules)
        {
            var c = new PixelCanvas(Width, Height);
            Rgba ink = Rgba.Hex(0x140E1C), paper = Rgba.Hex(0xFFF7EB), red = Rgba.Hex(0xA32222), blue = Rgba.Hex(0x1F4AA0);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int d = x - (Width / 2 + (Height / 2 - y) / 3);
                    c.Set(x, y, Math.Abs(d) < 2 ? paper : ((x + (d < 0 ? y : -y)) & 15) < 2 ? (d < 0 ? red : blue).Shade(0.82f) : d < 0 ? red : blue);
                }
            int mid = Width / 2, my = Height / 2;
            if (stakes == Stakes.Title)
            {
                var belt = PixelLargeScenery.Belt();
                c.FillRect(0, my - 13, Width, 26, ink);
                c.FillRect(0, my - 12, Width, 24, Rgba.Hex(0x5A1420));
                c.FillRect(0, my - 12, Width, 2, Rgba.Hex(0x8E2A36));
                c.Draw(belt, mid - belt.OriginX, my - belt.OriginY + 1);
                return c;
            }
            if (rules == MatchStipulation.IronMan)
            {
                c.FillEllipse(mid, my, 38, 38, ink); c.FillEllipse(mid, my, 36, 36, paper);
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6;
                    int s = i % 3 == 0 ? 4 : 2;
                    c.FillRect((int)Math.Round(mid + Math.Sin(a) * 31 - s / 2), (int)Math.Round(my - Math.Cos(a) * 31 - s / 2), s, s, ink);
                }
                Versus(c, mid, my, 26, ink, paper);
                return c;
            }
            Versus(c, mid, my, 44, paper, ink);
            if (rules == MatchStipulation.Hardcore) // barbed wire across the picture
                foreach (int row in new[] { 9, Height - 10 })
                    for (int x = 0; x < Width; x++)
                    {
                        int y = row + (int)Math.Round(Math.Sin(x * 0.22) * 1.6);
                        c.Set(x, y + 1, ink); c.Set(x, y, Rgba.Hex(0xC8C4D4));
                        if (x % 16 == 8) { c.Line(x - 3, y - 3, x + 3, y + 3, paper); c.Line(x - 3, y + 3, x + 3, y - 3, paper); }
                    }
            return c;
        }

        /// <summary>"VS" in block letters, <paramref name="h"/> pixels tall, with an outline.</summary>
        static void Versus(PixelCanvas c, int cx, int cy, int h, Rgba fill, Rgba outline)
        {
            float w = h * 0.62f, t = h * 0.2f, top = cy - h / 2f, gap = h * 0.08f;
            void V(float g, Rgba k)
            {
                float x = cx - gap - w;
                c.FillPolygon(new[] { x - g, x + t * 1.15f + g, x + w / 2 + t * 0.6f + g, x + w / 2 - t * 0.6f - g }, new[] { top - g, top - g, top + h + g, top + h + g }, k);
                c.FillPolygon(new[] { x + w - t * 1.15f - g, x + w + g, x + w / 2 + t * 0.6f + g, x + w / 2 - t * 0.6f - g }, new[] { top - g, top - g, top + h + g, top + h + g }, k);
            }
            void S(float g, Rgba k)
            {
                float x = cx + gap;
                void R(float rx, float ry, float rw, float rh) => c.FillRect((int)Math.Round(x + rx - g), (int)Math.Round(top + ry - g), (int)Math.Round(rw + 2 * g), (int)Math.Round(rh + 2 * g), k);
                R(0, 0, w, t); R(0, (h - t) / 2, w, t); R(0, h - t, w, t);
                R(0, 0, t * 1.1f, h / 2f); R(w - t * 1.1f, h / 2f, t * 1.1f, h / 2f);
            }
            V(2, outline); S(2, outline); V(0, fill); S(0, fill);
        }
    }
}
