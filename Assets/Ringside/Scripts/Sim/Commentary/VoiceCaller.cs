using System;
using System.Collections.Generic;

namespace Ringside.Sim.Commentary
{
    /// <summary>A moment the voiced announcer can call. Each one has a pool of short generic clips (no names).</summary>
    public enum VoiceMoment
    {
        None, Bell, TitleOnTheLine, LockUp, Slam, Throw, BigStrike, Flying, Strikes, StrikesWon, TopRope,
        OutsideDive, OutsideBrawl, OutsideCount, Counter, CutOff, HopeSpot, Comeback, NoSell, DoubleTeam,
        Signature, FinisherTease, FinisherSetup, FinisherHit, Cover, Kickout, CountKickout, Hold, HotTag,
        PinCount, PinWin, SubmissionWin, NewChampion, Retain, Crowd,
    }

    /// <summary>Minor = an ordinary bump (voiced now and then at 1x only). Big = a highlight spot (1x and 2x).
    /// Key = near-falls, finishers, hot tags and the finish: always voiced, at any speed, and may cut off a minor call.</summary>
    public enum VoiceTier { Minor, Big, Key }

    /// <summary>One callout to play. Delay = real seconds after the call was issued. Next = a follow-up clip
    /// (e.g. "Cover!" then "He kicked out!"); it plays at Next.Delay after issue, but never before this clip
    /// has finished plus a short gap.</summary>
    public sealed class VoiceCall
    {
        public VoiceMoment Moment;
        public string Clip;
        public double Delay;
        public int Priority;
        public VoiceTier Tier;
        public VoiceCall Next;
        public override string ToString() => Moment + ":" + Clip + "@" + Delay.ToString("0.00") + (Next != null ? " -> " + Next : "");
    }

    /// <summary>
    /// Decides WHEN the voiced announcer speaks and WHICH clip it says (Presentation/MatchVoice plays it).
    /// It never tries to read the text feed: one short callout for the biggest moment of a tick, at most one
    /// clip at a time, a cooldown between ordinary calls, and key moments (near-falls, finishers, the finish)
    /// that always get called and can cut off a lesser call. At 2x only big and key moments are voiced,
    /// at 3x only key moments. Pure C#: times are real seconds passed in by the caller.
    /// </summary>
    public sealed class VoiceCaller
    {
        /// <summary>Clip names per moment (Resources/Ringside/Voice/vo_*.ogg, see SOURCES.md for the text).</summary>
        static readonly Dictionary<VoiceMoment, string[]> Pools = new Dictionary<VoiceMoment, string[]>
        {
            { VoiceMoment.Bell,           new[] { "vo_bell_1", "vo_bell_2", "vo_bell_3" } },
            { VoiceMoment.TitleOnTheLine, new[] { "vo_title_1", "vo_title_2" } },
            { VoiceMoment.LockUp,         new[] { "vo_lockup_1", "vo_lockup_2", "vo_lockup_3" } },
            { VoiceMoment.Slam,           new[] { "vo_slam_1", "vo_slam_2", "vo_slam_3", "vo_slam_4" } },
            { VoiceMoment.Throw,          new[] { "vo_slam_4", "vo_slam_3" } },
            { VoiceMoment.BigStrike,      new[] { "vo_slam_3" } },
            { VoiceMoment.Flying,         new[] { "vo_top_4", "vo_slam_3" } },
            { VoiceMoment.Strikes,        new[] { "vo_strikes_1", "vo_strikes_2" } },
            { VoiceMoment.StrikesWon,     new[] { "vo_strikes_3" } },
            { VoiceMoment.TopRope,        new[] { "vo_top_1", "vo_top_2", "vo_top_3", "vo_top_4" } },
            { VoiceMoment.OutsideDive,    new[] { "vo_outdive_1", "vo_outdive_2", "vo_outdive_3" } },
            { VoiceMoment.OutsideBrawl,   new[] { "vo_outside_1", "vo_outside_2", "vo_outside_3" } },
            { VoiceMoment.OutsideCount,   new[] { "vo_count_1", "vo_count_2", "vo_count_3" } },
            { VoiceMoment.Counter,        new[] { "vo_counter_1", "vo_counter_2", "vo_counter_3", "vo_counter_4" } },
            { VoiceMoment.CutOff,         new[] { "vo_cutoff_1", "vo_cutoff_2" } },
            { VoiceMoment.HopeSpot,       new[] { "vo_comeback_4", "vo_nosell_2" } },
            { VoiceMoment.Comeback,       new[] { "vo_comeback_1", "vo_comeback_2", "vo_comeback_3", "vo_comeback_4" } },
            { VoiceMoment.NoSell,         new[] { "vo_nosell_1", "vo_nosell_2" } },
            { VoiceMoment.DoubleTeam,     new[] { "vo_double_1", "vo_double_2" } },
            { VoiceMoment.Signature,      new[] { "vo_signature_1", "vo_signature_2", "vo_signature_3" } },
            { VoiceMoment.FinisherTease,  new[] { "vo_tease_1", "vo_tease_2", "vo_counter_4" } },
            { VoiceMoment.FinisherSetup,  new[] { "vo_finisher_1", "vo_finisher_2" } },
            { VoiceMoment.FinisherHit,    new[] { "vo_finisher_3", "vo_finisher_4" } },
            { VoiceMoment.Cover,          new[] { "vo_cover_1", "vo_cover_2" } },
            { VoiceMoment.Kickout,        new[] { "vo_kickout_2", "vo_kickout_3", "vo_kickout_4" } },
            { VoiceMoment.CountKickout,   new[] { "vo_kickout_1" } },
            { VoiceMoment.Hold,           new[] { "vo_hold_1", "vo_hold_2", "vo_hold_3" } },
            { VoiceMoment.HotTag,         new[] { "vo_hottag_1", "vo_hottag_2", "vo_hottag_3" } },
            { VoiceMoment.PinCount,       new[] { "vo_pinwin_1" } },
            { VoiceMoment.PinWin,         new[] { "vo_pinwin_2", "vo_pinwin_3" } },
            { VoiceMoment.SubmissionWin,  new[] { "vo_subwin_1", "vo_subwin_2", "vo_subwin_3" } },
            { VoiceMoment.NewChampion,    new[] { "vo_newchamp_1", "vo_newchamp_2", "vo_newchamp_3" } },
            { VoiceMoment.Retain,         new[] { "vo_retain_1", "vo_retain_2" } },
            { VoiceMoment.Crowd,          new[] { "vo_crowd_1", "vo_crowd_2", "vo_crowd_3", "vo_crowd_4", "vo_crowd_5" } },
        };

        /// <summary>Signature moves that come off the top rope (called "He's going to the top!" rather than "signature").</summary>
        static readonly HashSet<string> TopRopeMoves = new HashSet<string> { "Moonsault", "Elbow Drop", "Crossbody", "Springboard", "Frog Splash", "Shooting Star" };

        readonly Random _rng;
        readonly Func<string, double> _clipSeconds;
        readonly Dictionary<VoiceMoment, double> _lastMoment = new Dictionary<VoiceMoment, double>();
        readonly Dictionary<VoiceMoment, string> _lastClip = new Dictionary<VoiceMoment, string>();
        double _busyUntil = double.NegativeInfinity;
        int _busyPriority;
        double _lastCrowd = double.NegativeInfinity;

        /// <summary>Title match: the bell gets "The gold is on the line!" and the finish names the champion.</summary>
        public bool IsTitle;
        /// <summary>Team (0/1) holding the title going in; -1 = vacant or unknown (the winner is the new champion).</summary>
        public int ChampionTeam = -1;
        /// <summary>Random roll 0..1 for the minor/big chances (tests replace it).</summary>
        public Func<double> Roll;

        public VoiceCaller(int seed, Func<string, double> clipSeconds = null)
        {
            _rng = new Random(seed);
            _clipSeconds = clipSeconds;
            Roll = () => _rng.NextDouble();
        }

        public static IEnumerable<string> AllClips
        {
            get
            {
                var seen = new HashSet<string>();
                foreach (var kv in Pools) foreach (var c in kv.Value) if (seen.Add(c)) yield return c;
            }
        }

        public static string[] PoolOf(VoiceMoment m) => Pools.TryGetValue(m, out var p) ? p : Array.Empty<string>();

        public static VoiceTier TierOf(VoiceMoment m)
        {
            switch (m)
            {
                case VoiceMoment.Bell: case VoiceMoment.FinisherSetup: case VoiceMoment.FinisherHit: case VoiceMoment.Cover:
                case VoiceMoment.Kickout: case VoiceMoment.CountKickout: case VoiceMoment.Hold: case VoiceMoment.HotTag:
                case VoiceMoment.PinCount: case VoiceMoment.PinWin: case VoiceMoment.SubmissionWin:
                case VoiceMoment.NewChampion: case VoiceMoment.Retain: case VoiceMoment.TitleOnTheLine:
                    return VoiceTier.Key;
                case VoiceMoment.TopRope: case VoiceMoment.OutsideDive: case VoiceMoment.Comeback: case VoiceMoment.NoSell:
                case VoiceMoment.Signature: case VoiceMoment.FinisherTease: case VoiceMoment.DoubleTeam:
                    return VoiceTier.Big;
                default:
                    return VoiceTier.Minor;
            }
        }

        /// <summary>True while a call (and its follow-up) is still playing or waiting to play.</summary>
        public bool IsBusy(double now) => now < _busyUntil;

        /// <summary>Forget anything in flight (Skip, teardown).</summary>
        public void Stop() { _busyUntil = double.NegativeInfinity; _busyPriority = 0; }

        /// <summary>The bell: "Here we go!" (and, in a title match, "The gold is on the line!").</summary>
        public VoiceCall Bell(double now, float speed = 1f)
        {
            var c = Make(VoiceMoment.Bell, 0.15, 95);
            if (IsTitle) c.Next = Make(VoiceMoment.TitleOnTheLine, 0.0, 95);
            return Commit(c, now, speed);
        }

        /// <summary>One tick's events. Returns the call to play, or null to stay quiet.</summary>
        public VoiceCall OnEvents(IList<MatchEvent> events, double crowd, double now, float speed)
        {
            if (events == null) return null;
            if (speed <= 0f) speed = 1f;
            VoiceCall best = null;
            foreach (var e in events)
            {
                var c = Candidate(e, events);
                if (c != null && (best == null || c.Priority > best.Priority)) best = c;
            }
            if (best == null)
            {
                if (crowd >= Balance.VoiceCrowdThreshold && Allowed(VoiceTier.Minor, speed) && !IsBusy(now)
                    && now - _busyUntil >= Cooldown(speed) && now - _lastCrowd >= Balance.VoiceCrowdCooldownSeconds
                    && Roll() < Balance.VoiceCrowdChance)
                {
                    _lastCrowd = now;
                    return Commit(Make(VoiceMoment.Crowd, 0.3, 10), now, speed);
                }
                return null;
            }
            if (!Allowed(best.Tier, speed)) return null;
            if (IsBusy(now))
            {
                // Something is on the air: only a key moment that outranks it cuts in.
                if (best.Tier != VoiceTier.Key || best.Priority <= _busyPriority) return null;
            }
            else if (best.Tier != VoiceTier.Key)
            {
                if (now - _busyUntil < Cooldown(speed)) return null;
                if (_lastMoment.TryGetValue(best.Moment, out var last) && now - last < Balance.VoiceSameMomentSeconds) return null;
                double chance = best.Tier == VoiceTier.Big ? Balance.VoiceBigChance : Balance.VoiceMinorChance;
                if (Roll() >= chance) return null;
            }
            return Commit(best, now, speed);
        }

        static bool Allowed(VoiceTier t, float speed) =>
            speed >= 2.5f ? t == VoiceTier.Key : speed >= 1.5f ? t != VoiceTier.Minor : true;

        static double Cooldown(float speed) => speed >= 1.5f ? Balance.VoiceCooldownFastSeconds : Balance.VoiceCooldownSeconds;

        double ClipSeconds(string clip)
        {
            double s = _clipSeconds != null ? _clipSeconds(clip) : 0;
            return s > 0 ? s : Balance.VoiceDefaultClipSeconds;
        }

        /// <summary>Scales the 1x delays to real time, marks the voice busy until the last clip ends.</summary>
        VoiceCall Commit(VoiceCall c, double now, float speed)
        {
            if (speed <= 0f) speed = 1f;
            double end = 0;
            for (var x = c; x != null; x = x.Next)
            {
                if (string.IsNullOrEmpty(x.Clip)) x.Clip = PickClip(x.Moment);
                x.Delay /= speed;
                double start = x == c ? x.Delay : Math.Max(x.Delay, end + Balance.VoiceFollowUpGap / speed);
                x.Delay = start;
                end = start + ClipSeconds(x.Clip);
                _lastMoment[x.Moment] = now;
            }
            _busyUntil = now + end;
            _busyPriority = c.Priority;
            return c;
        }

        static VoiceCall Make(VoiceMoment m, double delay1x, int priority) =>
            new VoiceCall { Moment = m, Delay = delay1x, Priority = priority, Tier = TierOf(m) };

        /// <summary>A random clip from the moment's pool, never the same one twice in a row.</summary>
        string PickClip(VoiceMoment m)
        {
            var pool = PoolOf(m);
            if (pool.Length == 0) return "";
            string clip = pool[_rng.Next(pool.Length)];
            if (pool.Length > 1 && _lastClip.TryGetValue(m, out var prev) && prev == clip)
                clip = pool[(Array.IndexOf(pool, clip) + 1 + _rng.Next(pool.Length - 1)) % pool.Length];
            _lastClip[m] = clip;
            return clip;
        }

        static bool Has(IList<MatchEvent> events, MatchEventType t)
        {
            foreach (var e in events) if (e.Type == t) return true;
            return false;
        }

        static int TeamOf(int slot) => slot < 0 ? -1 : slot < 2 ? 0 : 1;

        VoiceCall TitleFollowUp(MatchEvent end)
        {
            if (!IsTitle) return null;
            int winner = TeamOf(end.Actor);
            bool retained = ChampionTeam >= 0 && winner == ChampionTeam;
            return Make(retained ? VoiceMoment.Retain : VoiceMoment.NewChampion, 0.0, 100);
        }

        /// <summary>The callout one event would get (null = not worth a voice), before any gating.</summary>
        VoiceCall Candidate(MatchEvent e, IList<MatchEvent> tick)
        {
            switch (e.Type)
            {
                case MatchEventType.Pin:
                {
                    var c = _rng.NextDouble() < 0.5 ? Make(VoiceMoment.PinCount, Balance.VoicePinCountDelay, 100)
                                                    : Make(VoiceMoment.PinWin, Balance.VoicePinWinDelay, 100);
                    c.Next = TitleFollowUp(e);
                    return c;
                }
                case MatchEventType.Submission:
                {
                    var c = Make(VoiceMoment.Hold, 0.2, 100);
                    c.Next = Make(VoiceMoment.SubmissionWin, 1.2, 100);
                    c.Next.Next = TitleFollowUp(e);
                    return c;
                }
                case MatchEventType.Kickout:
                case MatchEventType.NearFall:
                {
                    if (e.Type == MatchEventType.NearFall && Has(tick, MatchEventType.Kickout)) return null; // the kickout calls it
                    if (Has(tick, MatchEventType.Pin)) return null;
                    if (_rng.NextDouble() < 0.4) return Make(VoiceMoment.CountKickout, Balance.VoiceCountCallDelay, 85);
                    var c = Make(VoiceMoment.Cover, Balance.VoiceCoverDelay, 85);
                    c.Next = Make(VoiceMoment.Kickout, Balance.VoiceKickoutDelay, 85);
                    return c;
                }
                case MatchEventType.Finisher:
                    return _rng.NextDouble() < 0.5 ? Make(VoiceMoment.FinisherSetup, Balance.VoiceFinisherSetupDelay, 90)
                                                   : Make(VoiceMoment.FinisherHit, Balance.VoiceFinisherHitDelay, 90);
                case MatchEventType.HotTag: return Make(VoiceMoment.HotTag, 0.3, 75);
                case MatchEventType.Dive: return Make(VoiceMoment.OutsideDive, 0.2, 70);
                case MatchEventType.Signature:
                {
                    string mv = !string.IsNullOrEmpty(e.Detail) ? e.Detail : e.MoveName;
                    return TopRopeMoves.Contains(mv ?? "") ? Make(VoiceMoment.TopRope, 0.0, 66) : Make(VoiceMoment.Signature, 0.0, 65);
                }
                case MatchEventType.FinisherTease: return Make(VoiceMoment.FinisherTease, 0.8, 62);
                case MatchEventType.FireUp: case MatchEventType.Comeback: return Make(VoiceMoment.Comeback, 0.2, 60);
                case MatchEventType.FightingSpirit: return Make(VoiceMoment.NoSell, 0.4, 58);
                case MatchEventType.DoubleTeam: return Make(VoiceMoment.DoubleTeam, 0.2, 55);
                case MatchEventType.Reversal: return Make(VoiceMoment.Counter, 0.3, 50);
                case MatchEventType.Counter: return e.Detail == "chain" ? null : Make(VoiceMoment.Counter, 0.3, 45);
                case MatchEventType.BarricadeWhip: case MatchEventType.ApronSpot: case MatchEventType.FloorBrawl:
                    return Make(VoiceMoment.OutsideBrawl, 0.3, 45);
                case MatchEventType.HopeSpot: return Make(VoiceMoment.HopeSpot, 0.2, 44);
                case MatchEventType.StrikeExchange:
                    return e.Detail == "won" ? Make(VoiceMoment.StrikesWon, 0.2, 42) : Make(VoiceMoment.Strikes, 0.2, 40);
                case MatchEventType.RefCount: return e.Value >= 4 ? Make(VoiceMoment.OutsideCount, 0.2, 40) : null;
                case MatchEventType.CutOff: return Make(VoiceMoment.CutOff, 0.3, 30);
                case MatchEventType.Interaction:
                case MatchEventType.Move:
                {
                    if (e.MoveName == MoveCatalog.LockUp.Name) return Make(VoiceMoment.LockUp, 0.2, 20);
                    if (!e.Hit) return null;
                    var d = MoveCatalog.ByName(e.MoveName);
                    if (d == null) return null;
                    if (d.Kind == MoveKind.Slam) return Make(VoiceMoment.Slam, 0.5, 38);
                    if (d.Kind == MoveKind.Aerial)
                        return TopRopeMoves.Contains(d.Name) ? Make(VoiceMoment.TopRope, 0.0, 48) : Make(VoiceMoment.Flying, 0.3, 35);
                    if (d.Name == "Hip Toss" || d.Name == "Arm Drag" || d.Name == "Snapmare" || d.Name == "Headscissors")
                        return Make(VoiceMoment.Throw, 0.4, 25);
                    if (d.Kind == MoveKind.Strike && d.IsBig) return Make(VoiceMoment.BigStrike, 0.3, 30);
                    return null;
                }
                default: return null;
            }
        }
    }
}
