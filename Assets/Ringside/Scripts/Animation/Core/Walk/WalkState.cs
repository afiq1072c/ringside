using System;
using System.Collections.Generic;

namespace Ringside.Walk
{
    /// <summary>
    /// Where the player's wrestler is in a room and what the button would do there. Pure logic: the screen feeds it
    /// the arrow keys (or a click) every frame and <see cref="WalkRenderer"/> draws it.
    /// </summary>
    public sealed class WalkState
    {
        public const float WalkSpeed = 190f, RunSpeed = 370f, StartSeconds = 0.12f, StopSeconds = 0.1f;
        /// <summary>A click further off than this is run to.</summary>
        public const int RunFrom = 260;
        /// <summary>Ground covered by one drawn walk frame: the feet stand about 44 px apart and two frames make a step.
        /// Running has a moment off the floor, so it covers a little more.</summary>
        public const float WalkFramePx = 22f, RunFramePx = 28f;
        /// <summary>A spot with somebody at it is where the player stands to talk: they stand this far to the right, so
        /// neither covers the other, and a click on them still reaches.</summary>
        const int Beside = 90, PersonReach = 94;
        /// <summary>How far the view looks ahead, and how fast it gets there (slower than walking, so it never scrolls back).</summary>
        const int LookAhead = 48;
        const float LookRate = 60f;
        const float CreepSpeed = 40f;

        readonly List<WalkSpot> _spots = new List<WalkSpot>();
        readonly List<WalkPerson> _people = new List<WalkPerson>();
        /// <summary>Where each of <see cref="People"/> stands.</summary>
        internal readonly List<int> Stands = new List<int>();

        float _speed, _top = WalkSpeed, _look;
        int _way = 1;
        int? _target;
        bool _targetRun;
        double _frames;

        public WalkRoom Room { get; private set; }
        public float X { get; private set; }
        public bool FacingRight { get; private set; } = true;
        public float Speed => _speed;
        public bool Moving => _speed > 0f;
        public IReadOnlyList<WalkPerson> People => _people;
        /// <summary>Everywhere to stop in this room, the people's places included.</summary>
        public IReadOnlyList<WalkSpot> Spots => _spots;
        /// <summary>While an acted animation plays: no walking.</summary>
        public bool Act;
        public bool Arrived { get; private set; }
        public string Pose => !Moving ? "idle" : _speed > WalkSpeed * 1.1f ? "run" : "walk";
        /// <summary>60ths of a second into the walk cycle, counted from the ground covered so the feet don't slide.</summary>
        public long Held => (long)(_frames * (Pose == "run" ? 5 : 10) + 0.001);

        /// <summary>The wrestler's column in room pixels; the view is measured from this whole number so the sprite never jitters.</summary>
        internal int PixelX => (int)Math.Round((double)X);

        public int CameraX => Math.Max(0, Math.Min(Room.Width - WalkRooms.ViewWidth,
            PixelX - WalkRooms.ViewWidth / 2 + (int)Math.Round((double)_look)));

        public WalkSpot Near
        {
            get
            {
                if (Act) return null;
                WalkSpot best = null;
                float near = float.MaxValue;
                for (int i = 0; i < _spots.Count; i++)
                {
                    float d = Math.Abs(_spots[i].X - X);
                    if (d <= _spots[i].Reach && d < near) { best = _spots[i]; near = d; }
                }
                return best;
            }
        }

        public WalkSpot SpotAt(int roomX)
        {
            WalkSpot best = null;
            int near = int.MaxValue;
            foreach (var s in _spots)
            {
                int d = Math.Abs(s.X - roomX);
                if (d <= s.Reach && d < near) { best = s; near = d; }
            }
            return best;
        }

        public void Enter(WalkRoom room, IEnumerable<WalkPerson> people, int? x = null, bool facingRight = true)
        {
            Room = room;
            X = Math.Max(room.MinX, Math.Min(room.MaxX, x ?? room.EntryX));
            FacingRight = facingRight;
            _way = facingRight ? 1 : -1;
            _look = _way * LookAhead;
            _speed = 0f; _frames = 0; _target = null; Arrived = false; Act = false;
            SetPeople(people);
        }

        /// <summary>Puts a "!" over a thing in the room (the locker), or takes it away.</summary>
        public void Mark(WalkSpotKind kind, bool on)
        {
            foreach (var s in _spots) if (s.Kind == kind) s.Alert = on;
        }

        /// <summary>Somebody of a fixed spot's kind (coach, physio, promoter, sparring partner) is that spot; anybody
        /// else adds one. The room's own spots are copied, never changed.</summary>
        public void SetPeople(IEnumerable<WalkPerson> people)
        {
            _spots.Clear(); _people.Clear(); Stands.Clear();
            foreach (var s in Room.Spots)
                _spots.Add(new WalkSpot { Kind = s.Kind, X = s.X, Reach = s.Reach, Label = s.Label, To = s.To, ToX = s.ToX, PersonId = s.PersonId, Alert = s.Alert });
            if (people == null) return;
            foreach (var p in people)
            {
                WalkSpot spot = null;
                if (p.Kind != WalkSpotKind.Person)
                    spot = _spots.Find(s => s.Kind == p.Kind && s.PersonId.Length == 0);
                if (spot == null)
                    _spots.Add(spot = new WalkSpot { Kind = p.Kind, X = p.X, Label = "Talk to " + (p.Name.StartsWith("The ", StringComparison.Ordinal) ? "the " + p.Name.Substring(4) : p.Name) });
                spot.Reach = Math.Max(spot.Reach, PersonReach);
                spot.PersonId = p.Id;
                spot.Alert = p.Alert;
                _people.Add(p);
                Stands.Add(spot.X + (p.OnTheLeft ? -Beside : Beside));
            }
        }

        /// <summary>Turn toward the person of this spot (to the right when nobody is there).</summary>
        public void Face(WalkSpot spot)
        {
            var p = string.IsNullOrEmpty(spot?.PersonId) ? null : _people.Find(x => x.Id == spot.PersonId);
            Face(p == null || !p.OnTheLeft);
        }

        /// <summary>Turn on the spot, toward somebody.</summary>
        public void Face(bool right)
        {
            FacingRight = right;
            _way = right ? 1 : -1;
        }

        public void WalkTo(int x)
        {
            x = Math.Max(Room.MinX, Math.Min(Room.MaxX, x));
            _target = x;
            _targetRun = Math.Abs(x - X) > RunFrom;
            Arrived = false;
        }

        public void Step(float dt, float dir, bool run)
        {
            if (Act) { _speed = 0f; _frames = 0; _target = null; return; }
            if (dt <= 0f) return;
            if (dir != 0f) { _target = null; Arrived = false; }

            float want;
            if (_target.HasValue)
            {
                float left = _target.Value - X;
                if (left == 0f) { Halt(); return; }
                float max = _targetRun ? RunSpeed : WalkSpeed;
                // Brake into the spot, but never so slowly that it takes for ever.
                float brake = (float)Math.Sqrt(2f * max / StopSeconds * Math.Abs(left));
                want = Math.Sign(left) * Math.Max(CreepSpeed, Math.Min(max, brake));
                _top = max;
            }
            else
            {
                want = Math.Max(-1f, Math.Min(1f, dir)) * (run ? RunSpeed : WalkSpeed);
                if (want != 0f) _top = run ? RunSpeed : WalkSpeed;
            }

            // Turning is instant: only how fast eases, never which way.
            if (want != 0f) { _way = Math.Sign(want); FacingRight = _way > 0; }
            float goal = Math.Abs(want);
            _speed = _speed < goal
                ? Math.Min(goal, _speed + _top / StartSeconds * dt)
                : Math.Max(goal, _speed - _top / StopSeconds * dt);

            float from = X, to = X + _way * _speed * dt;
            if (_target.HasValue && Math.Abs(to - from) >= Math.Abs(_target.Value - from))
            {
                X = _target.Value;
                Halt();
            }
            else
            {
                X = Math.Max(Room.MinX, Math.Min(Room.MaxX, to));
                if (X != to) _speed = 0f; // against the wall
            }

            float moved = Math.Abs(X - from);
            if (moved > 0f)
            {
                float ahead = _way * LookAhead, turn = LookRate * dt;
                _look += Math.Max(-turn, Math.Min(turn, ahead - _look));
            }
            if (!Moving) _frames = 0;
            else _frames += moved / (Pose == "run" ? RunFramePx : WalkFramePx);
        }

        void Halt()
        {
            _speed = 0f; _frames = 0; _target = null; Arrived = true;
        }
    }
}
