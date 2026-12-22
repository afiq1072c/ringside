using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Animation
{
    /// <summary>One step of a move: blend to <see cref="PoseName"/> over <see cref="Frames"/> frames.</summary>
    [Serializable]
    public sealed class MoveKeyframe
    {
        public string PoseName = "idle";
        public int Frames = 1;
        public EaseType Ease = EaseType.Linear;
        /// <summary>The hit lands at the END of this keyframe.</summary>
        public bool IsHit;
        /// <summary>Anticipation: torso stretches while this keyframe plays.</summary>
        public bool Stretch;
        /// <summary>Forward root travel (rig units, along facing) spread over this keyframe.</summary>
        public float Lunge;
    }

    /// <summary>A move (or a selling sequence): ordered keyframes. Hit frame is computed, never authored.</summary>
    [Serializable]
    public sealed class MoveSequence
    {
        public string Name = "";
        /// <summary>Name of the defender's selling sequence ("light", "medium", "heavy", "knockdown", "none").</summary>
        public string Sell = "none";
        public readonly List<MoveKeyframe> Keys = new List<MoveKeyframe>();

        /// <summary>Frame (1-based, 60 fps) at which the hit lands = sum of frames through the first hit keyframe. 0 = no hit.</summary>
        public int HitFrame
        {
            get
            {
                int f = 0;
                foreach (var k in Keys) { f += k.Frames; if (k.IsHit) return f; }
                return 0;
            }
        }

        public int TotalFrames { get { int f = 0; foreach (var k in Keys) f += k.Frames; return f; } }
        public bool HasHit => HitFrame > 0;

        public MoveSequence Add(string pose, int frames, EaseType ease = EaseType.Linear, bool hit = false, float lunge = 0f)
        {
            Keys.Add(new MoveKeyframe { PoseName = pose, Frames = Math.Max(1, frames), Ease = ease, IsHit = hit, Lunge = lunge, Stretch = pose == PoseNames.Windup });
            return this;
        }

        /// <summary>A copy with key <paramref name="index"/> held <paramref name="frames"/> longer.</summary>
        public MoveSequence Longer(int index, int frames)
        {
            var s = new MoveSequence { Name = Name, Sell = Sell };
            s.Keys.AddRange(Keys);
            var k = s.Keys[index];
            s.Keys[index] = new MoveKeyframe { PoseName = k.PoseName, Frames = k.Frames + Math.Max(0, frames), Ease = k.Ease, IsHit = k.IsHit, Lunge = k.Lunge, Stretch = k.Stretch };
            return s;
        }

        public static MoveSequence Single(string pose, int frames, EaseType ease = EaseType.EaseInOut) =>
            new MoveSequence { Name = "blend:" + pose }.Add(pose, frames, ease);
    }

    public static class PoseNames
    {
        public const string Idle = "idle", Windup = "windup", Strike = "strike", Kick = "kick", Aerial = "aerial",
            HitReact = "hit-react", Stagger = "stagger", GrappleStart = "grapple-start", GrappleHold = "grapple-hold",
            Thrown = "thrown", Down = "down", GetUp = "get-up", Celebrate = "celebrate", Taunt = "taunt";
        /// <summary>In-between poses (anticipation, follow-through, recovery, grapple lift/slam, cover). Optional in pose
        /// libraries: the box rig falls back to idle, the pixel sprites draw each one.</summary>
        public const string Ready = "ready", Follow = "follow", Recover = "recover", KickChamber = "kick-chamber", Jump = "jump",
            Lift = "lift", Slam = "slam", Cover = "cover", CelebrateB = "celebrate-b", HitReactB = "hit-react-b", StaggerB = "stagger-b";
        /// <summary>Collar-and-elbow tie-up (lock-up) and its jockeying frame; the defender is locked to the same pose, mirrored.</summary>
        public const string Lockup = "lockup", LockupB = "lockup-b";

        /// <summary>The poses every archetype library must define.</summary>
        public static readonly string[] Required =
            { Idle, Windup, Strike, HitReact, GrappleStart, GrappleHold, Thrown, Down, GetUp, Celebrate, Taunt };
    }

    public static class SellNames
    {
        public const string None = "none", Light = "light", Medium = "medium", Heavy = "heavy", Knockdown = "knockdown";
        /// <summary>Grapple slams: the defender is locked to the attacker until it lands, then stays down (no knockback).</summary>
        public const string Slammed = "slammed", SlammedLong = "slammed-long";
    }

    /// <summary>Named poses for one archetype. Unknown names fall back to idle (never throws mid-match).</summary>
    public sealed class PoseLibrary
    {
        public string Archetype = "";
        readonly Dictionary<string, Pose> _poses = new Dictionary<string, Pose>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<string> Names => _poses.Keys;
        public int Count => _poses.Count;
        public bool Has(string name) => name != null && _poses.ContainsKey(name);
        public void Set(Pose p) => _poses[p.Name] = p;

        readonly Dictionary<string, Pose> _derived = new Dictionary<string, Pose>(StringComparer.OrdinalIgnoreCase);

        public Pose Get(string name)
        {
            if (name != null && _poses.TryGetValue(name, out var p)) return p;
            _poses.TryGetValue(PoseNames.Idle, out var idle);
            // The pixel set's sell and floor poses have simple box stand-ins (BoxPoses) instead of falling back to idle.
            if (name != null && _derived.TryGetValue(name, out p)) return p;
            if (name != null && idle != null && BoxPoses.TryBuild(name, this, idle, out p)) { _derived[name] = p; return p; }
            if (idle != null) return idle;
            return new Pose(PoseNames.Idle);
        }

        /// <summary>
        /// Format: { "archetype": "Powerhouse", "poses": { "idle": { "head": [x, y, rot, sx, sy], "torso": [...], ... }, ... } }.
        /// Scale entries are optional (default 1). Missing parts keep identity.
        /// </summary>
        public static PoseLibrary FromJson(string json)
        {
            var root = MiniJson.Obj(MiniJson.Parse(json)) ?? throw new FormatException("Pose library root must be an object");
            var lib = new PoseLibrary { Archetype = MiniJson.Str(root, "archetype") };
            var poses = root.TryGetValue("poses", out var po) ? MiniJson.Obj(po) : null;
            if (poses == null) throw new FormatException("Pose library needs a 'poses' object");
            foreach (var kv in poses)
            {
                var pose = new Pose(kv.Key);
                var parts = MiniJson.Obj(kv.Value) ?? throw new FormatException("Pose '" + kv.Key + "' must be an object");
                foreach (var part in parts)
                {
                    int idx = RigLayout.IndexOf(part.Key);
                    if (idx < 0) throw new FormatException("Pose '" + kv.Key + "': unknown part '" + part.Key + "'");
                    var a = MiniJson.Arr(part.Value);
                    if (a == null || a.Count < 3) throw new FormatException("Pose '" + kv.Key + "." + part.Key + "' needs [x, y, rot(, sx, sy)]");
                    float F(int i, float d) => i < a.Count && a[i] is double v ? (float)v : d;
                    pose.Parts[idx] = new PartPose(F(0, 0), F(1, 0), F(2, 0), F(3, 1), F(4, 1));
                }
                lib.Set(pose);
            }
            return lib;
        }
    }

    /// <summary>All moves + selling sequences, by name.</summary>
    public sealed class MoveLibrary
    {
        readonly Dictionary<string, MoveSequence> _moves = new Dictionary<string, MoveSequence>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, MoveSequence> _sells = new Dictionary<string, MoveSequence>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<MoveSequence> Moves => _moves.Values;
        public IEnumerable<MoveSequence> Sells => _sells.Values;
        public bool HasMove(string name) => name != null && _moves.ContainsKey(name);
        public void AddMove(MoveSequence m) => _moves[m.Name] = m;
        public void AddSell(MoveSequence s) => _sells[s.Name] = s;

        /// <summary>The move, or a generic strike if unknown (presentation never throws on a new sim move).</summary>
        public MoveSequence Move(string name)
        {
            if (name != null && _moves.TryGetValue(name, out var m)) return m;
            // Chain-wrestling links (Lock-Up, Arm Drag, Clean Break...) borrow the closest existing sequence.
            var fb = MoveCatalog.FallbackSequence(name);
            if (fb != null && fb != name && _moves.TryGetValue(fb, out var f)) return f;
            if (_moves.TryGetValue(MoveCatalog.Punch.Name, out var p)) return p;
            return new MoveSequence { Name = name ?? "?", Sell = SellNames.Light }
                .Add(PoseNames.Windup, 4, EaseType.EaseOut).Add(PoseNames.Strike, 2, EaseType.EaseIn, hit: true).Add(PoseNames.Idle, 8, EaseType.EaseInOut);
        }

        /// <summary>The selling sequence, or null for "none"/unknown.</summary>
        public MoveSequence Sell(string name)
        {
            if (string.IsNullOrEmpty(name) || name == SellNames.None) return null;
            return _sells.TryGetValue(name, out var s) ? s : null;
        }

        /// <summary>
        /// Format: { "moves": [ { "name": "Clothesline", "sell": "medium", "keys": [ { "pose": "windup", "frames": 6, "ease": "easeOut",
        /// "hit": false, "lunge": 0, "stretch": true }, ... ] } ], "sells": [ { "name": "light", "keys": [ ... ] } ] }.
        /// </summary>
        public static MoveLibrary FromJson(string json)
        {
            var root = MiniJson.Obj(MiniJson.Parse(json)) ?? throw new FormatException("Move library root must be an object");
            var lib = new MoveLibrary();
            if (root.TryGetValue("moves", out var mv)) foreach (var o in MiniJson.Arr(mv) ?? new List<object>()) lib.AddMove(ParseSequence(o));
            if (root.TryGetValue("sells", out var sv)) foreach (var o in MiniJson.Arr(sv) ?? new List<object>()) lib.AddSell(ParseSequence(o));
            return lib;
        }

        static MoveSequence ParseSequence(object o)
        {
            var d = MiniJson.Obj(o) ?? throw new FormatException("Move entries must be objects");
            var seq = new MoveSequence { Name = MiniJson.Str(d, "name"), Sell = MiniJson.Str(d, "sell", SellNames.None) };
            if (seq.Name.Length == 0) throw new FormatException("Move without a name");
            var keys = d.TryGetValue("keys", out var k) ? MiniJson.Arr(k) : null;
            if (keys == null || keys.Count == 0) throw new FormatException("Move '" + seq.Name + "' has no keys");
            foreach (var ko in keys)
            {
                var kd = MiniJson.Obj(ko) ?? throw new FormatException("Move '" + seq.Name + "': key must be an object");
                string pose = MiniJson.Str(kd, "pose", PoseNames.Idle);
                seq.Keys.Add(new MoveKeyframe
                {
                    PoseName = pose,
                    Frames = Math.Max(1, (int)MiniJson.Num(kd, "frames", 1)),
                    Ease = Easing.Parse(MiniJson.Str(kd, "ease", "linear")),
                    IsHit = MiniJson.Bool(kd, "hit"),
                    Lunge = (float)MiniJson.Num(kd, "lunge", 0),
                    Stretch = MiniJson.Bool(kd, "stretch", pose == PoseNames.Windup),
                });
            }
            return seq;
        }
    }

    /// <summary>Everything the animators need: one pose library per archetype + the shared move library.</summary>
    public sealed class AnimationDatabase
    {
        public readonly Dictionary<Archetype, PoseLibrary> Poses = new Dictionary<Archetype, PoseLibrary>();
        public MoveLibrary Moves = new MoveLibrary();

        public PoseLibrary For(Archetype a)
        {
            if (Poses.TryGetValue(a, out var p)) return p;
            foreach (var v in Poses.Values) return v;
            return new PoseLibrary();
        }

        /// <summary>
        /// Build from JSON strings. Any null/invalid entry falls back to the embedded defaults so a missing
        /// or broken Resources file never breaks a match. <paramref name="errors"/> collects what fell back.
        /// </summary>
        public static AnimationDatabase Load(Func<Archetype, string> poseJson, string movesJson, List<string> errors = null)
        {
            var db = new AnimationDatabase();
            foreach (Archetype a in Enum.GetValues(typeof(Archetype)))
            {
                PoseLibrary lib = null;
                string json = poseJson?.Invoke(a);
                if (!string.IsNullOrEmpty(json))
                {
                    try { lib = PoseLibrary.FromJson(json); }
                    catch (Exception e) { errors?.Add("Poses/" + a + ": " + e.Message); }
                }
                if (lib == null || !HasRequired(lib)) lib = PoseLibrary.FromJson(DefaultAnimationData.PosesFor(a));
                db.Poses[a] = lib;
            }
            MoveLibrary moves = null;
            if (!string.IsNullOrEmpty(movesJson))
            {
                try { moves = MoveLibrary.FromJson(movesJson); }
                catch (Exception e) { errors?.Add("Moves: " + e.Message); }
            }
            db.Moves = moves ?? MoveLibrary.FromJson(DefaultAnimationData.Moves);
            ExtraMoves.AddMissing(db.Moves); // own sequences for chain links, signatures and variants (JSON entries win)
            return db;
        }

        /// <summary>The embedded fallback data only.</summary>
        public static AnimationDatabase Default() => Load(null, null);

        static bool HasRequired(PoseLibrary lib)
        {
            foreach (var n in PoseNames.Required) if (!lib.Has(n)) return false;
            return true;
        }
    }
}
