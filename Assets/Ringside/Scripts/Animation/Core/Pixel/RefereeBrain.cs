using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>What the referee is doing.</summary>
    public enum RefMode { Watch = 0, Count = 1, Signal = 2, Check = 3, Bell = 4, Raise = 5, Outside = 6, Enforce = 7 }

    /// <summary>
    /// The pixel referee's behaviour, pure C# (the Unity director and the headless preview drive the same brain): one
    /// <see cref="Tick"/> per animation frame (60 fps x match speed) moves him in whole-frame steps around the ring
    /// (screen px, y down) and picks his sprite. The director tells him where the legal wrestlers are every frame
    /// (<see cref="SetBody"/>) and what happened (cover, kick-out, hold, bell, winner, outside count, tag).
    ///
    /// Watching he keeps a clear view: to the side of the pair and a step behind them, never on top of a wrestler,
    /// re-picking his spot only when it gets blocked or the action moves away. A body coming at him fast (running,
    /// flying) makes him hop out of the way. On a cover he slides in, gets down by the shoulders and slaps the mat
    /// on each <see cref="Slap"/>; a kick-out gets two fingers. Nothing here ever waits on anything: every state ends
    /// on its own frame count, and the director's waits on him are bounded too (see <see cref="PinCount"/>).
    /// </summary>
    public sealed class RefereeBrain
    {
        // ------------------------------------------------------------------ output (screen px of the home frame)

        public float X { get; private set; }
        public float Y { get; private set; }
        /// <summary>+1 faces right, -1 left (flip).</summary>
        public int Facing { get; private set; } = 1;
        public PixelDepth Depth { get; private set; }
        /// <summary>The sprite to draw (already the facing view when there is one).</summary>
        public string Sprite { get; private set; } = PixelRefereePoses.Idle;
        /// <summary>Body raised off the floor (the hop), px.</summary>
        public int Lift { get; private set; }
        public RefMode Mode { get; private set; }
        public bool Hopping => _hopLeft > 0;
        /// <summary>Slaps that hit the mat in the current count.</summary>
        public int Slaps { get; private set; }
        /// <summary>Down by the shoulders, ready for the first slap.</summary>
        public bool ReadyToCount => Mode == RefMode.Count && _arrived && _downLeft <= 0;
        /// <summary>A slap is on its way down (the hand is up).</summary>
        public bool Slapping => _slapFrame >= 0;
        /// <summary>The camera should keep him in the frame (counting, checking, at the ropes).</summary>
        public bool WantsFraming => Mode == RefMode.Count || Mode == RefMode.Check || Mode == RefMode.Outside || Mode == RefMode.Signal;
        public int OutsideCountShown { get; private set; }
        public long Frame { get; private set; }

        // ------------------------------------------------------------------ bodies (the legal wrestlers)

        struct Body { public bool Present; public float X, Y, PrevX, PrevY; public int Lift; public bool Seen; }
        readonly Body[] _b = new Body[4];

        /// <summary>
        /// Where wrestler <paramref name="i"/> (0..3) is this frame: feet in screen px, raised <paramref name="lift"/> px.
        /// Not present: not in the ring (apron, floor, not legal). Call before <see cref="Tick"/>.
        /// </summary>
        public void SetBody(int i, bool present, float x, float y, int lift = 0)
        {
            if (i < 0 || i >= _b.Length) return;
            var b = _b[i];
            if (!b.Seen || !b.Present) { b.PrevX = x; b.PrevY = y; }
            else { b.PrevX = b.X; b.PrevY = b.Y; }
            b.X = x; b.Y = y; b.Lift = lift; b.Present = present; b.Seen = true;
            _b[i] = b;
        }

        /// <summary>Is body <paramref name="i"/> a threat: in the air or moving faster than a walk?</summary>
        bool Fast(in Body b)
        {
            if (!b.Present) return false;
            float dx = b.X - b.PrevX, dy = b.Y - b.PrevY;
            return b.Lift > 0 || dx * dx + dy * dy > Balance.PixelRefFastPxPerFrame * Balance.PixelRefFastPxPerFrame;
        }

        // ------------------------------------------------------------------ internal state

        float _tx, _ty, _wx, _wy, _speed = Balance.PixelRefWalkPxPerFrame;
        bool _hasTarget, _arrived, _sliding, _hasWay;
        long _walkFrames, _held;
        string _lastBase;
        int _downLeft, _slapFrame = -1, _slapHold, _stateFrames, _countShowLeft, _hopLeft, _hopCooldown, _signalLeft, _riseLeft;
        float _hopFromX, _hopFromY, _hopToX, _hopToY;
        bool _stopped;
        bool _checkFromFeet;
        float _focusX = Balance.PixelRingCenterX, _focusY = Balance.PixelFeetY;
        int _bodyFacing = 1;

        // ------------------------------------------------------------------ commands

        /// <summary>Snap to a spot (after a skip, a highlight cut, a recovered error) and go back to watching.</summary>
        public void Place(float x, float y, int facing = 1)
        {
            ClampInRing(ref x, ref y);
            X = x; Y = y; Facing = facing >= 0 ? 1 : -1; Depth = PixelDepth.Side; Lift = 0;
            _hopLeft = 0; _hopCooldown = 0; _slapFrame = -1; _slapHold = 0; _downLeft = 0; _signalLeft = 0; _riseLeft = 0;
            _hasTarget = false; _arrived = true; _hasWay = false; _sliding = false; _stopped = false;
            Slaps = 0; OutsideCountShown = 0;
            Mode = RefMode.Watch; _stateFrames = 0;
            Sprite = PixelRefereePoses.Idle;
        }

        /// <summary>Back to watching the action (from anything).</summary>
        public void Watch()
        {
            if (Mode == RefMode.Watch) return;
            bool down = Mode == RefMode.Count || Mode == RefMode.Check || Mode == RefMode.Signal;
            Mode = RefMode.Watch; _stateFrames = 0;
            _slapFrame = -1; _slapHold = 0; _signalLeft = 0; _hasTarget = false; _sliding = false; _stopped = false;
            _riseLeft = down ? Balance.PixelRefRiseFrames : 0;
            OutsideCountShown = 0;
        }

        /// <summary>A cover: slide / run to the pinned man's shoulders and get down. <paramref name="bodyFacing"/> = the way the
        /// downed man's sprite faces (his head lies behind it).</summary>
        public void BeginCount(float x, float y, int bodyFacing)
        {
            _bodyFacing = bodyFacing >= 0 ? 1 : -1;
            float headX = x - _bodyFacing * Balance.PixelRefCoverHeadPx;
            float tx = headX - _bodyFacing * Balance.PixelRefCoverBeyondPx, ty = y - Balance.PixelRefCoverBackPx;
            ClampInRing(ref tx, ref ty);
            Mode = RefMode.Count; _stateFrames = 0; Slaps = 0; _slapFrame = -1; _slapHold = 0; _stopped = false; _riseLeft = 0; _signalLeft = 0;
            _focusX = x; _focusY = y;
            GoTo(tx, ty, true);
            _downLeft = Balance.PixelRefDownFrames;
        }

        /// <summary>He is late: put him down by the shoulders now (the count never waits longer than its bound).</summary>
        public void ForceReady()
        {
            if (Mode != RefMode.Count) return;
            X = _tx; Y = _ty; _arrived = true; _hasWay = false; _downLeft = 0; _hopLeft = 0; Lift = 0;
            Facing = _focusX >= X ? 1 : -1;
        }

        /// <summary>One count: the hand goes up and slaps the mat <see cref="Balance.PixelRefSlapRaiseFrames"/> later.</summary>
        public void Slap()
        {
            if (Mode != RefMode.Count) return;
            if (!ReadyToCount) ForceReady();
            _slapFrame = 0; _slapHold = 0; _stopped = false;
        }

        /// <summary>The slap that is on its way lands now (a dropped frame must never lose a count).</summary>
        public void ForceLand()
        {
            if (_slapFrame < 0) return;
            _slapFrame = -1; Slaps++; _slapHold = Balance.PixelRefSlapHoldFrames;
        }

        /// <summary>2.9: the shoulder came up; the hand stops just above the mat.</summary>
        public void StopSlap()
        {
            if (_slapFrame < 0) return;
            _slapFrame = -1; _stopped = true; _slapHold = Balance.PixelRefSlapHoldFrames;
        }

        /// <summary>The kick-out: two fingers up (still on his knees), then he gets up and watches again.</summary>
        public void SignalKickout()
        {
            if (Mode != RefMode.Count && Mode != RefMode.Signal) { Mode = RefMode.Signal; _arrived = true; }
            Mode = RefMode.Signal; _stateFrames = 0;
            _signalLeft = Balance.PixelRefSignalFrames + (_stopped ? Balance.PixelRefSlapHoldFrames : 0);
            _slapFrame = -1;
            Sprite = _stopped ? PixelRefereePoses.SlapNear : PixelRefereePoses.Two;
        }

        /// <summary>A submission hold on a man at <paramref name="x"/>, <paramref name="y"/> whose head lies to <paramref name="headSide"/>: get down behind their heads
        /// (never on top of the hold) and ask him.</summary>
        public void CheckHold(float x, float y, int headSide)
        {
            // By the back ropes there is no room behind them, and they crawl head first: they would come right through him. He takes the side of the feet.
            float feet = x - (headSide >= 0 ? 1 : -1) * Balance.PixelRefCheckHeadPx * 0.5f; // little room is enough, they crawl away from him
            _checkFromFeet = y - Balance.PixelRefCheckBackPx < MinY && InRingX(feet, y);
            if (_checkFromFeet) headSide = -headSide;
            CheckSpot(x, y, headSide, out float tx, out float ty);
            _bodyFacing = headSide >= 0 ? -1 : 1;
            Mode = RefMode.Check; _stateFrames = 0; _slapFrame = -1; _riseLeft = 0;
            _focusX = x; _focusY = y;
            GoTo(tx, ty, true);
            _downLeft = Balance.PixelRefDownFrames;
        }

        static void CheckSpot(float x, float y, int headSide, out float tx, out float ty)
        {
            float want = x + (headSide >= 0 ? 1 : -1) * Balance.PixelRefCheckHeadPx;
            tx = want; ty = y - Balance.PixelRefCheckBackPx;
            ClampInRing(ref tx, ref ty);
            if (Math.Abs(tx - want) < 0.5f) return;
            // no room beside their heads at the ropes: he stands further back instead, so he is still clear of them
            ty = y - Balance.PixelRefCheckBackPx - Math.Min(Balance.PixelRefCheckRopesBackPx, Math.Abs(tx - want));
            tx = want;
            ClampInRing(ref tx, ref ty);
        }

        /// <summary>The pair crawl for the ropes (or turn over): he goes along, still behind their heads.</summary>
        public void FollowHold(float x, float y, int headSide)
        {
            if (Mode != RefMode.Check) return;
            _focusX = x; _focusY = y;
            CheckSpot(x, y, _checkFromFeet ? -headSide : headSide, out float tx, out float ty);
            if (!_arrived) { _tx = tx; _ty = ty; return; } // still on his way over
            float dx = tx - X, dy = ty - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            float step = Math.Min(d, Balance.PixelRefCheckShufflePx);
            if (d > 0.01f) { X += dx / d * step; Y += dy / d * step; }
            _tx = X; _ty = Y;
        }

        /// <summary>It's over: on his feet, an arm up waving for the bell.</summary>
        public void CallForBell()
        {
            Mode = RefMode.Bell; _stateFrames = 0; _slapFrame = -1; _hasTarget = false; _sliding = false;
            _riseLeft = 0;
        }

        /// <summary>Walk to the winner (feet at <paramref name="wx"/>, <paramref name="wy"/>) and raise his hand.</summary>
        public void RaiseHand(float wx, float wy, bool snap = false)
        {
            // Stand on the far side from whoever else is in the ring (the loser on the mat), else the side he is on.
            int side = X <= wx ? -1 : 1;
            float near = float.MaxValue;
            foreach (var b in _b)
            {
                if (!b.Present || (Math.Abs(b.X - wx) < 2f && Math.Abs(b.Y - wy) < 2f)) continue;
                float d = Dist(b.X, b.Y, wx, wy);
                if (d < near && d < Balance.PixelRefRaiseDx * 4f) { near = d; side = b.X <= wx ? 1 : -1; }
            }
            float tx = wx + side * Balance.PixelRefRaiseDx, ty = wy - 2f;
            if (!InRingX(tx, ty)) { side = -side; tx = wx + side * Balance.PixelRefRaiseDx; }
            ClampInRing(ref tx, ref ty);
            Mode = RefMode.Raise; _stateFrames = 0; _slapFrame = -1; _riseLeft = 0;
            _focusX = wx; _focusY = wy;
            if (snap) { X = tx; Y = ty; _arrived = true; _hasWay = false; _hasTarget = true; _tx = tx; _ty = ty; Lift = 0; _hopLeft = 0; }
            else GoTo(tx, ty, false);
        }

        /// <summary>The outside count: lean on the front ropes in line with the wrestlers on the floor and count <paramref name="n"/>.</summary>
        public void OutsideCount(int n, float x)
        {
            if (Mode != RefMode.Outside) { Mode = RefMode.Outside; _stateFrames = 0; _slapFrame = -1; _riseLeft = 0; }
            float tx = x, ty = Balance.PixelRefRopesY;
            ClampInRing(ref tx, ref ty);
            if (!_hasTarget || Math.Abs(tx - _tx) > 8f || Math.Abs(ty - _ty) > 2f) GoTo(tx, ty, false);
            if (n != OutsideCountShown) { OutsideCountShown = n; _countShowLeft = n > 0 ? Balance.PixelRefCountShowFrames : 0; }
            _focusX = x; _focusY = Balance.PixelFloorY;
        }

        /// <summary>A tag: stand near the corner (<paramref name="x"/>, <paramref name="y"/>) with a hand out.</summary>
        public void Enforce(float x, float y)
        {
            Mode = RefMode.Enforce; _stateFrames = 0; _slapFrame = -1; _riseLeft = 0;
            _focusX = x; _focusY = y;
            float tx = x, ty = y;
            ClampInRing(ref tx, ref ty);
            GoTo(tx, ty, true);
        }

        void GoTo(float x, float y, bool hurry)
        {
            _tx = x; _ty = y; _hasTarget = true;
            _hasWay = WayAround(X, Y, x, y, out _wx, out _wy);
            float d = Dist(X, Y, x, y);
            _arrived = d <= Balance.PixelRefArrivePx;
            _sliding = hurry && (Mode == RefMode.Count || Mode == RefMode.Check) && d > Balance.PixelRefSlideFromPx;
            _speed = _sliding ? Balance.PixelRefSlidePxPerFrame : hurry ? Balance.PixelRefHurryPxPerFrame : Balance.PixelRefWalkPxPerFrame;
        }

        // ------------------------------------------------------------------ the frame

        /// <summary>One animation frame.</summary>
        public void Tick()
        {
            Frame++; _stateFrames++; _held++;
            if (_hopCooldown > 0) _hopCooldown--;
            if (_countShowLeft > 0) _countShowLeft--;

            if (_hopLeft > 0) { StepHop(); return; }
            if (CanDodge() && TryDodge()) { StepHop(); return; }

            if (Mode == RefMode.Watch) PickWatchSpot();
            bool moved = _riseLeft <= 0 && Move(); // getting up off his knees first
            if (_riseLeft > 0) _riseLeft--;
            if (_arrived && (Mode == RefMode.Count || Mode == RefMode.Check) && _downLeft > 0) _downLeft--;

            switch (Mode)
            {
                case RefMode.Count: StepCount(); break;
                case RefMode.Signal:
                    if (_signalLeft > 0) _signalLeft--;
                    if (_signalLeft <= 0) Watch();
                    break;
            }
            Sprite = PickSprite(moved);
        }

        bool CanDodge() => _hopCooldown <= 0 && (Mode == RefMode.Watch || Mode == RefMode.Outside || Mode == RefMode.Enforce || Mode == RefMode.Bell || Mode == RefMode.Raise);

        bool TryDodge()
        {
            for (int i = 0; i < _b.Length; i++)
            {
                var b = _b[i];
                if (!Fast(b)) continue;
                float dx = X - b.X, dy = Y - b.Y;
                if (Math.Abs(dx) > Balance.PixelRefDodgeRadiusPx || Math.Abs(dy) > Balance.PixelRefDodgeDepthPx) continue;
                // Coming toward him (or already on top of him)?
                float vx = b.X - b.PrevX, vy = b.Y - b.PrevY;
                if (vx * dx + vy * dy < 0f && Math.Abs(dx) > 6f) continue;
                int awayX = dx > 0f ? 1 : dx < 0f ? -1 : (X >= Balance.PixelRingCenterX ? -1 : 1);
                float hx = X + awayX * Balance.PixelRefHopDx, hy = Y + (dy <= 0f ? -Balance.PixelRefHopDy : Balance.PixelRefHopDy);
                if (!InRingX(hx, hy)) hx = X - awayX * Balance.PixelRefHopDx * 0.5f;
                ClampInRing(ref hx, ref hy);
                _hopFromX = X; _hopFromY = Y; _hopToX = hx; _hopToY = hy;
                _hopLeft = Balance.PixelRefHopFrames; _hopCooldown = Balance.PixelRefHopCooldownFrames;
                Facing = b.X >= X ? 1 : -1;
                _hasTarget = false; // re-pick the watching spot after landing
                return true;
            }
            return false;
        }

        void StepHop()
        {
            int total = Balance.PixelRefHopFrames;
            _hopLeft--;
            float t = 1f - _hopLeft / (float)total;
            X = _hopFromX + (_hopToX - _hopFromX) * t;
            Y = _hopFromY + (_hopToY - _hopFromY) * t;
            Lift = (int)Math.Round(Math.Sin(Math.PI * t) * Balance.PixelRefHopArcPx);
            Depth = PixelDepth.Side;
            Sprite = PixelRefereePoses.Hop;
            if (_hopLeft <= 0) { Lift = 0; Sprite = PixelRefereePoses.Idle; if (Mode != RefMode.Watch && _hasTarget) GoTo(_tx, _ty, true); }
        }

        /// <summary>A straight line from (fx, fy) to (tx, ty) through a wrestler: a waypoint that goes round behind him (or in front, by the back ropes).</summary>
        bool WayAround(float fx, float fy, float tx, float ty, out float wx, out float wy)
        {
            wx = wy = 0f;
            float sx = tx - fx, sy = ty - fy, len2 = sx * sx + sy * sy;
            if (len2 < 16f) return false;
            float sumX = 0f, minBy = float.MaxValue, maxBy = float.MinValue; int n = 0;
            foreach (var b in _b)
            {
                if (!b.Present) continue;
                float t = ((b.X - fx) * sx + (b.Y - fy) * sy) / len2;
                if (t <= 0.05f || t >= 1f) continue;
                float cx = fx + sx * t, cy = fy + sy * t;
                if (Math.Abs(cx - b.X) > Balance.PixelRefClearPx * 0.6f || Math.Abs(cy - b.Y) > Balance.PixelRefWayDepthPx) continue;
                sumX += b.X; n++; minBy = Math.Min(minBy, b.Y); maxBy = Math.Max(maxBy, b.Y);
            }
            if (n == 0) return false;
            wx = sumX / n; wy = minBy - Balance.PixelRefWayDepthPx;
            if (wy < MinY) wy = maxBy + Balance.PixelRefWayDepthPx;
            ClampInRing(ref wx, ref wy);
            return true;
        }

        bool Move()
        {
            if (!_hasTarget || _arrived) return false;
            if (_hasWay)
            {
                float wdx = _wx - X, wdy = _wy - Y, wd = (float)Math.Sqrt(wdx * wdx + wdy * wdy);
                if (wd <= Math.Max(Balance.PixelRefArrivePx, _speed)) { X = _wx; Y = _wy; _hasWay = false; }
                else
                {
                    X += wdx / wd * _speed; Y += wdy / wd * _speed;
                    if (Math.Abs(wdx) > 0.3f) Facing = wdx > 0 ? 1 : -1;
                    Depth = _sliding ? PixelDepth.Side : PixelDirections.FromDirection(wdx, wdy, Depth);
                    _walkFrames++;
                    return true;
                }
            }
            float dx = _tx - X, dy = _ty - Y;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d <= Math.Max(Balance.PixelRefArrivePx, _speed)) { X = _tx; Y = _ty; _arrived = true; _sliding = false; return d > 0.01f; }
            X += dx / d * _speed; Y += dy / d * _speed;
            if (Math.Abs(dx) > 0.3f) Facing = dx > 0 ? 1 : -1;
            Depth = _sliding ? PixelDepth.Side : PixelDirections.FromDirection(dx, dy, Depth);
            _walkFrames++;
            return true;
        }

        void StepCount()
        {
            if (!_arrived || _downLeft > 0) return;
            Facing = _focusX >= X ? 1 : -1;
            Depth = PixelDepth.Side;
            if (_slapFrame >= 0)
            {
                _slapFrame++;
                if (_slapFrame >= Balance.PixelRefSlapRaiseFrames) ForceLand();
            }
            else if (_slapHold > 0) _slapHold--;
        }

        // ------------------------------------------------------------------ watching

        /// <summary>The pair's centre and spread (present bodies only); false when nobody is in the ring.</summary>
        bool Action(out float cx, out float cy, out float minX, out float maxX)
        {
            cx = cy = 0f; minX = float.MaxValue; maxX = float.MinValue;
            int n = 0;
            foreach (var b in _b)
            {
                if (!b.Present) continue;
                cx += b.X; cy += b.Y; n++;
                minX = Math.Min(minX, b.X); maxX = Math.Max(maxX, b.X);
            }
            if (n == 0) return false;
            cx /= n; cy /= n;
            return true;
        }

        /// <summary>Clearance of a spot from the nearest present body (0 = on top of one, larger = clearer).</summary>
        float Clearance(float x, float y)
        {
            float best = float.MaxValue;
            foreach (var b in _b)
            {
                if (!b.Present) continue;
                float ax = Math.Abs(x - b.X) / Balance.PixelRefClearPx, ay = Math.Abs(y - b.Y) / Balance.PixelRefClearDepthPx;
                best = Math.Min(best, Math.Max(ax, ay));
            }
            return best;
        }

        public bool Blocked(float x, float y) => Clearance(x, y) < 1f;

        void PickWatchSpot()
        {
            if (!Action(out float cx, out float cy, out float minX, out float maxX)) return; // nobody in the ring: stay put
            _focusX = cx; _focusY = cy;
            float gap = Balance.PixelRefSideGapPx;
            // Candidates: beside the pair (left / right), a step behind; then in front.
            Span<float> xs = stackalloc float[4];
            Span<float> ys = stackalloc float[4];
            xs[0] = minX - gap; ys[0] = cy - Balance.PixelRefBackPx;
            xs[1] = maxX + gap; ys[1] = cy - Balance.PixelRefBackPx;
            xs[2] = minX - gap; ys[2] = cy + Balance.PixelRefFrontPx;
            xs[3] = maxX + gap; ys[3] = cy + Balance.PixelRefFrontPx;
            for (int i = 0; i < 4; i++) { float x = xs[i], y = ys[i]; ClampInRing(ref x, ref y); xs[i] = x; ys[i] = y; }

            if (_hasTarget)
            {
                bool blocked = Blocked(_tx, _ty);
                float ideal = float.MaxValue;
                for (int i = 0; i < 4; i++) ideal = Math.Min(ideal, Dist(_tx, _ty, xs[i], ys[i]));
                if (!blocked && ideal <= Balance.PixelRefDriftPx) return; // still a good spot: no jitter
            }

            int pick = -1; float pickScore = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (Blocked(xs[i], ys[i])) continue;
                // Prefer behind the pair, then the nearer side.
                float score = Dist(X, Y, xs[i], ys[i]) + (i >= 2 ? 40f : 0f);
                if (score < pickScore) { pickScore = score; pick = i; }
            }
            if (pick < 0)
            {
                // Everything is crowded (they are by the ropes): the clearest spot.
                float best = -1f;
                for (int i = 0; i < 4; i++) { float c = Clearance(xs[i], ys[i]); if (c > best) { best = c; pick = i; } }
            }
            GoTo(xs[pick], ys[pick], Blocked(X, Y));
        }

        // ------------------------------------------------------------------ sprites

        string PickSprite(bool moved)
        {
            string s;
            if (moved && !_arrived)
            {
                if (_sliding) s = PixelRefereePoses.Slide;
                else if (_speed > Balance.PixelRefWalkPxPerFrame + 0.01f) s = PixelPosesExtra.RunFrame(_walkFrames);
                else s = PixelPoseMap.WalkFrame(_walkFrames);
                return PixelRefereePoses.Directed(s, Depth);
            }
            switch (Mode)
            {
                case RefMode.Count:
                    if (_downLeft > 0) s = PixelRefereePoses.Crouch;
                    else if (_slapFrame >= 0) s = _slapFrame < Balance.PixelRefSlapRaiseFrames / 4 ? PixelRefereePoses.Kneel : PixelRefereePoses.SlapUp;
                    else if (_slapHold > 0) s = _stopped ? PixelRefereePoses.SlapNear : PixelRefereePoses.Slap;
                    else s = PixelRefereePoses.Kneel;
                    Depth = PixelDepth.Side;
                    return s;
                case RefMode.Signal:
                    Depth = PixelDepth.Side;
                    if (_stopped && _signalLeft > Balance.PixelRefSignalFrames) return PixelRefereePoses.SlapNear;
                    return PixelRefereePoses.Two;
                case RefMode.Check:
                    Depth = PixelDepth.Side;
                    Facing = _focusX >= X ? 1 : -1;
                    if (_downLeft > 0) return PixelRefereePoses.Crouch;
                    if (_stateFrames % Balance.PixelRefArmCheckEvery > Balance.PixelRefArmCheckEvery - Balance.PixelRefArmCheckFrames) return PixelRefereePoses.ArmCheck;
                    return (_stateFrames / Balance.PixelRefCheckStepFrames) % 2 == 0 ? PixelRefereePoses.Check : PixelRefereePoses.CheckB;
                case RefMode.Bell:
                    Depth = PixelDepth.Side;
                    return (_stateFrames / Balance.PixelRefBellStepFrames) % 2 == 0 ? PixelRefereePoses.Bell : PixelRefereePoses.BellB;
                case RefMode.Raise:
                    Depth = PixelDepth.Side;
                    Facing = _focusX >= X ? 1 : -1;
                    return PixelRefereePoses.Raise;
                case RefMode.Outside:
                    Depth = PixelDepth.Down;
                    if (!_arrived) return PixelRefereePoses.Directed(PixelRefereePoses.Idle, Depth);
                    return _countShowLeft > 0 && OutsideCountShown > 0 ? PixelRefereePoses.CountSprite(OutsideCountShown) : PixelRefereePoses.Lean;
                case RefMode.Enforce:
                    Depth = PixelDepth.Side;
                    Facing = _focusX >= X ? 1 : -1;
                    return PixelRefereePoses.TagHand;
            }
            // Watching.
            if (_riseLeft > 0) { Depth = PixelDepth.Side; return PixelRefereePoses.Crouch; }
            Action(out float cx, out float cy, out _, out _);
            bool any = _b[0].Present || _b[1].Present || _b[2].Present || _b[3].Present;
            if (!any) { cx = _focusX; cy = _focusY; }
            float dxF = cx - X, dyF = cy - Y;
            if (Math.Abs(dxF) > 2f) Facing = dxF > 0 ? 1 : -1;
            Depth = PixelDirections.Toward(dxF, dyF);
            if (Depth == PixelDepth.Side && any && Math.Abs(dxF) < Balance.PixelRefCrouchWithinPx) return PixelRefereePoses.Watch;
            string idle = PixelRefereePoses.Idle;
            if (idle != _lastBase) { _lastBase = idle; _held = 0; }
            s = (_held / Balance.PixelIdleShiftFrames) % 2 == 0 ? PixelRefereePoses.Idle : PixelRefereePoses.IdleB;
            return PixelRefereePoses.Directed(s, Depth);
        }

        // ------------------------------------------------------------------ geometry

        static float Dist(float ax, float ay, float bx, float by) { float dx = ax - bx, dy = ay - by; return (float)Math.Sqrt(dx * dx + dy * dy); }

        static float MinY => Balance.PixelRingBackY + Balance.PixelRefInsetBack;
        static float MaxY => Balance.PixelRingFrontY - Balance.PixelRefInsetFront;

        static bool InRingX(float x, float y)
        {
            float half = PixelLayout.MatHalfAt(Math.Max(MinY, Math.Min(MaxY, y))) - Balance.PixelApronInset - Balance.PixelRefInsetSide;
            return Math.Abs(x - Balance.PixelRingCenterX) <= half;
        }

        /// <summary>Keep a spot inside the ropes.</summary>
        public static void ClampInRing(ref float x, ref float y)
        {
            y = Math.Max(MinY, Math.Min(MaxY, y));
            float half = PixelLayout.MatHalfAt(y) - Balance.PixelApronInset - Balance.PixelRefInsetSide;
            x = Math.Max(Balance.PixelRingCenterX - half, Math.Min(Balance.PixelRingCenterX + half, x));
        }

        /// <summary>
        /// Camera help: move <paramref name="fx"/>, <paramref name="fy"/> (the follow point, screen px) just enough that the referee
        /// stays inside the frame with a margin (he is counting); unchanged when he already is.
        /// </summary>
        public void KeepInView(ref float fx, ref float fy, float viewW = Balance.PixelViewWidth, float viewH = Balance.PixelViewHeight)
        {
            float hw = Math.Max(0f, viewW / 2f - Balance.PixelRefFrameMarginX), hh = Math.Max(0f, viewH / 2f - Balance.PixelRefFrameMarginY);
            float headY = Y - 30f; // keep the body, not just the feet
            fx = Math.Max(X - hw, Math.Min(X + hw, fx));
            fy = Math.Max(Math.Max(Y, headY) - hh, Math.Min(Math.Min(Y, headY) + hh, fy));
        }
    }

    /// <summary>How a cover ends.</summary>
    public enum PinCountEnd { Three = 0, KickoutAtOne = 1, KickoutAtTwo = 2, KickoutAtTwoNine = 3 }

    /// <summary>
    /// The pin count, pure: ticks with the referee (one animation frame each) and drives his slaps on a fixed beat so the
    /// HUD banner can follow <see cref="Shown"/>. It always finishes: the approach is capped (he is placed when late), a slap
    /// that has not landed by the end of its beat is forced down, and the whole count is bounded by <see cref="MaxFrames"/>.
    /// </summary>
    public sealed class PinCount
    {
        readonly RefereeBrain _ref;
        readonly int _step;
        int _stepStart = -1, _landedAt = -1, _calls;

        public PinCountEnd End { get; }
        public int Frame { get; private set; }
        /// <summary>Counts that hit the mat so far (the banner shows this).</summary>
        public int Shown { get; private set; }
        public bool KickedOut { get; private set; }
        public bool Done { get; private set; }
        /// <summary>Upper bound on frames from start to done.</summary>
        public int MaxFrames => Balance.PixelRefMaxApproachFrames + 3 * _step + Balance.PixelRefKickoutDelayFrames + 2;

        public PinCount(RefereeBrain referee, PinCountEnd end, int stepFrames)
        {
            _ref = referee;
            End = end;
            _step = Math.Max(Balance.PixelRefSlapRaiseFrames + 2, stepFrames);
        }

        /// <summary>The slap after which the shoulder comes up (2.9: none lands, the third is stopped).</summary>
        int Target => End == PinCountEnd.Three ? 3 : End == PinCountEnd.KickoutAtOne ? 1 : End == PinCountEnd.KickoutAtTwo ? 2 : 3;
        /// <summary>The count the banner ends on.</summary>
        public int FinalCount => End == PinCountEnd.Three ? 3 : End == PinCountEnd.KickoutAtOne ? 1 : 2;

        /// <summary>One animation frame (after the referee's own tick).</summary>
        public void Tick()
        {
            if (Done) return;
            Frame++;
            if (_ref == null || Frame >= MaxFrames) { Finish(); return; }

            if (_stepStart < 0)
            {
                if (_ref.Mode != RefMode.Count) { Finish(); return; }
                if (!_ref.ReadyToCount && Frame < Balance.PixelRefMaxApproachFrames) return;
                if (!_ref.ReadyToCount) _ref.ForceReady();
                NextSlap();
                return;
            }

            Shown = Math.Max(Shown, Math.Min(_ref.Slaps, 3));
            if (Shown >= _calls && _landedAt < 0) _landedAt = Frame;
            int inStep = Frame - _stepStart;

            if (End == PinCountEnd.KickoutAtTwoNine && _calls == 3)
            {
                if (inStep >= Balance.PixelRefCloseKickoutFrames) { _ref.StopSlap(); Kickout(); }
                return;
            }
            if (Shown >= Target && _landedAt >= 0)
            {
                if (End == PinCountEnd.Three) { Done = true; return; }
                if (Frame - _landedAt >= Balance.PixelRefKickoutDelayFrames) Kickout();
                return;
            }
            if (inStep >= _step)
            {
                if (_ref.Slapping) _ref.ForceLand();
                Shown = Math.Max(Shown, Math.Min(_ref.Slaps, 3));
                if (Shown < _calls) Shown = _calls; // the banner never skips a number
                NextSlap();
            }
        }

        void NextSlap()
        {
            _stepStart = Frame; _landedAt = -1; _calls++;
            _ref.Slap();
        }

        void Kickout()
        {
            KickedOut = true; Done = true;
            _ref.SignalKickout();
        }

        /// <summary>Out of time: settle the count where it must end.</summary>
        void Finish()
        {
            if (Done) return;
            if (End == PinCountEnd.Three) { Shown = 3; Done = true; return; }
            Shown = Math.Max(Shown, FinalCount);
            if (_ref != null) Kickout(); else { KickedOut = true; Done = true; }
        }

        /// <summary>The count a near-fall event asks for (its Detail: "1", "2" or "2.9").</summary>
        public static PinCountEnd ForNearFall(string detail) =>
            detail == Balance.CountOne ? PinCountEnd.KickoutAtOne : detail == Balance.CountClose ? PinCountEnd.KickoutAtTwoNine : PinCountEnd.KickoutAtTwo;
    }
}
